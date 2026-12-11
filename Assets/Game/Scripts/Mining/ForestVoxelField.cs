using System;
using System.Collections.Generic;
using UnityEngine;

// Positive density is solid. Every chunk reads the same world lattice, including shared faces.
public sealed class ForestVoxelField
{
    public readonly int Seed;
    public readonly Vector3Int Size;
    public readonly float Spacing;
    private readonly float[] baseline;
    private readonly float[] untrimmedBaseline;
    private readonly float[,] surfaceHeights;
    private readonly Vector4[] openings;
    public readonly Dictionary<int, float> Changes = new Dictionary<int, float>();
    private readonly float ceiling,front;
    /// <summary>Local xz area where digging may reach the surface (the mine chamber floor). Outside it the top
    /// RoofThickness of soil stays, so nobody digs up and out under the village terrain. Empty = everywhere.</summary>
    public readonly Rect OpenRoof; public const float RoofThickness = 3f;
    private bool Roof(int x,int y,int z)=>OpenRoof.width>0&&y*Spacing>ceiling-RoofThickness&&!OpenRoof.Contains(new Vector2(x*Spacing,z*Spacing));
    public ForestVoxelField(int seed,Vector3Int size,float spacing,Vector4[] initialAir=null):this(seed,size,spacing,initialAir,float.PositiveInfinity,float.NegativeInfinity){}
    public ForestVoxelField(int seed, Vector3Int size, float spacing,Vector4[] initialAir,float ceiling,float front,Rect openRoof=default)
    {
        this.ceiling=ceiling;this.front=front;OpenRoof=openRoof;
        if (size.x < 8 || size.y < 8 || size.z < 8 || size.x > 256 || size.y > 256 || size.z > 256 || !Finite(spacing) || spacing < .2f || spacing > 2)
            throw new ArgumentException("Invalid voxel dimensions");
        Seed = seed; Size = size; Spacing = spacing;openings=initialAir==null?new Vector4[0]:(Vector4[])initialAir.Clone();
        surfaceHeights=new float[size.x+1,size.z+1];
        for(int z=0;z<=size.z;z++)for(int x=0;x<=size.x;x++)surfaceHeights[x,z]=Surface(x*spacing,z*spacing);
        baseline=new float[(size.x+1)*(size.y+1)*(size.z+1)];
        for(int z=0;z<=size.z;z++)for(int y=0;y<=size.y;y++)for(int x=0;x<=size.x;x++)
        {var p=new Vector3Int(x,y,z);baseline[Key(p)]=BaseDensity(p);}
        foreach(var opening in openings)
        {
            var center=new Vector3(opening.x,opening.y,opening.z);float margin=opening.w+Spacing*2;
            var min=Vector3Int.Max(Vector3Int.zero,Vector3Int.FloorToInt((center-Vector3.one*margin)/Spacing));
            var max=Vector3Int.Min(Size,Vector3Int.CeilToInt((center+Vector3.one*margin)/Spacing));
            for(int z=min.z;z<=max.z;z++)for(int y=min.y;y<=max.y;y++)for(int x=min.x;x<=max.x;x++)
            {var p=new Vector3Int(x,y,z);var delta=(Vector3)p*Spacing-center;if(Mathf.Abs(delta.x)<margin&&Mathf.Abs(delta.y)<margin&&Mathf.Abs(delta.z)<margin){int key=Key(p);baseline[key]=Mathf.Min(baseline[key],delta.magnitude-opening.w);}}
        }
        if(!float.IsPositiveInfinity(ceiling)||!float.IsNegativeInfinity(front))
        {
            untrimmedBaseline=(float[])baseline.Clone();
            for(int z=0;z<=Size.z;z++)for(int y=0;y<=Size.y;y++)for(int x=0;x<=Size.x;x++)
            {
                int key=Key(new Vector3Int(x,y,z));
                // The 3 m slab in front of the entrance is only cut under the chamber floor, never under open ground.
                float slab=OpenRoof.width>0&&!OpenRoof.Contains(new Vector2(x*Spacing,z*Spacing))?float.PositiveInfinity:Mathf.Max(z*Spacing-front,ceiling-3f-y*Spacing);
                baseline[key]=Mathf.Min(baseline[key],Mathf.Min(ceiling-y*Spacing,slab));
            }
        }
    }
    /// <summary>Fresh copy of a generated field (no edits, zone or opened room): copying the arrays takes a few ms,
    /// generating them ~1 s, so the main mine generates once in the background and every run starts from a copy.</summary>
    public ForestVoxelField(ForestVoxelField source)
    {
        Seed=source.Seed;Size=source.Size;Spacing=source.Spacing;ceiling=source.ceiling;front=source.front;OpenRoof=source.OpenRoof;
        openings=source.openings;surfaceHeights=source.surfaceHeights;   // never written after generation
        baseline=(float[])source.baseline.Clone();untrimmedBaseline=source.untrimmedBaseline;   // OpenBox only writes baseline
    }
    public bool SameGeneration(int seed,Vector3Int size,float spacing,Vector4[] air,float ceiling,float front,Rect openRoof)
    {
        if(seed!=Seed||size!=Size||spacing!=Spacing||ceiling!=this.ceiling||front!=this.front||openRoof!=OpenRoof||(air==null?0:air.Length)!=openings.Length)return false;
        for(int i=0;i<openings.Length;i++)if(openings[i]!=air[i])return false;
        return true;
    }
        // Keep the original generation samples so existing ore IDs and saves remain stable.
    public float GenerationOriginal(Vector3Int p)=>untrimmedBaseline==null?Original(p):untrimmedBaseline[Key(p)];
    public static bool Finite(float v) => !float.IsNaN(v) && !float.IsInfinity(v);
    public int Key(Vector3Int p) => p.x + (Size.x + 1) * (p.y + (Size.y + 1) * p.z);
    public Vector3Int Point(int key)
    {
        int x = key % (Size.x + 1); key /= Size.x + 1;
        return new Vector3Int(x, key % (Size.y + 1), key / (Size.y + 1));
    }
    public bool Interior(Vector3Int p) => p.x > 0 && p.y > 0 && p.z > 0 && p.x < Size.x && p.y < Size.y && p.z < Size.z;
    public float Surface(float x, float z) => Size.y * Spacing - 2f + Noise(new Vector3(x * .18f, 0, z * .18f)) * .65f;
    private float Hash(int x, int y, int z)
    {
        unchecked { uint n = (uint)(x * 73856093 ^ y * 19349663 ^ z * 83492791 ^ Seed); n ^= n >> 16; n *= 0x7feb352d; n ^= n >> 15; return (n & 65535) / 65535f; }
    }
    public float Noise(Vector3 p)
    {
        var a = Vector3Int.FloorToInt(p); var t = p - (Vector3)a;
        t = new Vector3(t.x*t.x*(3-2*t.x), t.y*t.y*(3-2*t.y), t.z*t.z*(3-2*t.z));
        return Mathf.Lerp(Mathf.Lerp(Mathf.Lerp(Hash(a.x,a.y,a.z),Hash(a.x+1,a.y,a.z),t.x),Mathf.Lerp(Hash(a.x,a.y+1,a.z),Hash(a.x+1,a.y+1,a.z),t.x),t.y),
            Mathf.Lerp(Mathf.Lerp(Hash(a.x,a.y,a.z+1),Hash(a.x+1,a.y,a.z+1),t.x),Mathf.Lerp(Hash(a.x,a.y+1,a.z+1),Hash(a.x+1,a.y+1,a.z+1),t.x),t.y),t.z);
    }
    public float Original(Vector3Int p)=>baseline[Key(p)];
    /// <summary>Main mine: signed distance (local metres, &lt;= 0 inside) to the diggable tube around the route.
    /// Only soil inside can be dug; null = everywhere.</summary>
    public Func<Vector3,float> ZoneDistance;
    public bool InDigZone(Vector3Int p)=>ZoneDistance==null||ZoneDistance((Vector3)p*Spacing)<=0;
    /// <summary>Surfaces farther than this from the tube are never seen from inside the mine: the mesher drops them.</summary>
    public const float ZoneSurfaceMargin = 1f;
    /// <summary>Main mine: true on the stone path's top surface (third submesh). Null = no path.</summary>
    public Func<Vector3,bool> PathSurface;
    public bool NearDigZone(Vector3 local)=>ZoneDistance==null||ZoneDistance(local)<=ZoneSurfaceMargin;
    /// <summary>Opens an authored room (local box) after generation. Generation samples are untouched, so ores and saves keep their IDs.</summary>
    public void OpenBox(Bounds box)
    {
        var min=Vector3Int.Max(Vector3Int.zero,Vector3Int.FloorToInt((box.min-Vector3.one*Spacing*2)/Spacing));
        var max=Vector3Int.Min(Size,Vector3Int.CeilToInt((box.max+Vector3.one*Spacing*2)/Spacing));
        for(int z=min.z;z<=max.z;z++)for(int y=min.y;y<=max.y;y++)for(int x=min.x;x<=max.x;x++)
        {
            var p=new Vector3Int(x,y,z);var q=Vector3.Max(Vector3.zero,Abs((Vector3)p*Spacing-box.center)-box.extents);
            var inside=Abs((Vector3)p*Spacing-box.center)-box.extents;
            float d=q.magnitude+Mathf.Min(Mathf.Max(inside.x,Mathf.Max(inside.y,inside.z)),0f);   // box signed distance
            int key=Key(p);baseline[key]=Mathf.Min(baseline[key],d);
        }
    }
    private static Vector3 Abs(Vector3 v)=>new Vector3(Mathf.Abs(v.x),Mathf.Abs(v.y),Mathf.Abs(v.z));
    public bool IsExteriorTrim(Vector3Int p)=>p.y*Spacing>=ceiling||p.z*Spacing<=front&&p.y*Spacing>ceiling-3f;
    private float BaseDensity(Vector3Int p)
    {
        Vector3 v = (Vector3)p * Spacing;
        float density = surfaceHeights[p.x,p.z] - v.y + (Noise(v * .55f) - .5f) * .3f;
        // Closed outer skin protects players from leaving the finite test volume.
        return Mathf.Min(density, Mathf.Min(Mathf.Min(v.x, Size.x*Spacing-v.x), Mathf.Min(v.z, Size.z*Spacing-v.z)) - .1f);
    }
    public float At(Vector3Int p)
    {
        p = Vector3Int.Max(Vector3Int.zero, Vector3Int.Min(Size, p));
        int key=Key(p);
        // Old saves can contain edge edits; retain their data without reopening the finite side wall.
        if (SideSkin(p)) return baseline[key];
        return Changes.TryGetValue(key, out float d) ? d : baseline[key];
    }
    private bool SideSkin(Vector3Int p) => p.x <= 1 || p.z <= 1 || p.x >= Size.x - 1 || p.z >= Size.z - 1;
    public float Sample(Vector3 local)=>Interpolate(local,false);
    public float SampleForGeneration(Vector3 local)=>Interpolate(local,true);
    public float SampleOriginal(Vector3 local)=>Interpolate(local,false,true);
    private float Interpolate(Vector3 local,bool generation,bool original=false)
    {
        float Value(Vector3Int p)
        {
            if(!original&&!generation)return At(p);
            p=Vector3Int.Max(Vector3Int.zero,Vector3Int.Min(Size,p));
            return original?Original(p):GenerationOriginal(p);
        }
        var p = local / Spacing; var a = Vector3Int.FloorToInt(p); var t = p - (Vector3)a;
        return Mathf.Lerp(Mathf.Lerp(Mathf.Lerp(Value(a),Value(a+Vector3Int.right),t.x),Mathf.Lerp(Value(a+Vector3Int.up),Value(a+Vector3Int.right+Vector3Int.up),t.x),t.y),
            Mathf.Lerp(Mathf.Lerp(Value(a+new Vector3Int(0,0,1)),Value(a+new Vector3Int(1,0,1)),t.x),Mathf.Lerp(Value(a+new Vector3Int(0,1,1)),Value(a+Vector3Int.one),t.x),t.y),t.z);
    }
    public Vector3 Normal(Vector3 p)
    {
        const float e = .03f;
        return -new Vector3(Sample(p+Vector3.right*e)-Sample(p-Vector3.right*e),Sample(p+Vector3.up*e)-Sample(p-Vector3.up*e),Sample(p+Vector3.forward*e)-Sample(p-Vector3.forward*e)).normalized;
    }
    /// <summary>Exit cone (local space): voxels below apex.y - floorDepth - horizontalDistance*tan are kept, so a
    /// dug pit always leaves a walkable slope back to where the player stands. tan &lt;= 0 disables it.</summary>
    public Vector3 ExitApex; public float ExitTan, ExitFloorDepth = .2f;   // below the player step offset (0.3 m)
    /// <summary>Chunks from the last Carve whose geometry changed (subset of the returned dirty set, which also holds
    /// neighbours that only need shading refreshed).</summary>
    public readonly HashSet<Vector3Int> LastPrimary = new HashSet<Vector3Int>();
    private byte[] editChunkFlags;
    public HashSet<Vector3Int> Carve(Vector3 center, float radius, int chunkSize,float minimumY=float.NegativeInfinity)
    {
        LastPrimary.Clear();
        var dirty = new HashSet<Vector3Int>();
        if (!Finite(center.x) || !Finite(center.y) || !Finite(center.z) || !Finite(radius) || radius < Spacing || radius > 4 || chunkSize < 1) return dirty;
        var min = Vector3Int.Max(Vector3Int.one, Vector3Int.FloorToInt((center-Vector3.one*radius)/Spacing));
        var max = Vector3Int.Min(Size-Vector3Int.one, Vector3Int.CeilToInt((center+Vector3.one*radius)/Spacing));
        int chunksX=(Size.x-1)/chunkSize+1,chunksY=(Size.y-1)/chunkSize+1,chunksZ=(Size.z-1)/chunkSize+1;
        int chunkCount=chunksX*chunksY*chunksZ;
        if(editChunkFlags==null||editChunkFlags.Length!=chunkCount)editChunkFlags=new byte[chunkCount];
        else System.Array.Clear(editChunkFlags,0,editChunkFlags.Length);
        for (int z=min.z;z<=max.z;z++) for(int y=min.y;y<=max.y;y++) for(int x=min.x;x<=max.x;x++)
        {
            if(y*Spacing<minimumY)continue;
            var p = new Vector3Int(x,y,z); if (SideSkin(p) || Roof(x,y,z)) continue;
            float d = ((Vector3)p*Spacing-center).magnitude-radius;
            if (ZoneDistance != null)
            {
                // Signed distance to the dig tube on both sides of its wall, so the mesher puts the wall (and the path
                // floor) exactly on the boundary. With the raw far-solid values it sat up to one cell inside and the
                // floor rose 0.5 m (user 2026-11-26).
                float zone = ZoneDistance((Vector3)p*Spacing);
                if (zone > 0) { if (zone > Spacing * 2 || d > Spacing * 2) continue; d = zone; }   // outside: stays solid, only shaped
                else d = Mathf.Max(d, zone);
            }
            if(ExitTan>0)
            {
                // Intersect the brush with the solid below the exit cone using signed distances, so the mesher
                // interpolates a smooth ramp instead of voxel-sized terraces.
                float hx=x*Spacing-ExitApex.x,hz=z*Spacing-ExitApex.z;
                // In front of the feet the floor falls away at the exit slope (cone); behind the feet it rises at
                // the same slope, matching the ramp the player walked down, so big brushes (blast drill) never
                // leave a ledge behind the player.
                float r=Mathf.Sqrt(hx*hx+hz*hz);
                float fx=center.x-ExitApex.x,fz=center.z-ExitApex.z,fl=Mathf.Sqrt(fx*fx+fz*fz);
                float along=fl>.1f?(hx*fx+hz*fz)/fl:r;
                float floorY=along>=0?ExitApex.y-ExitFloorDepth-r*ExitTan:ExitApex.y-ExitFloorDepth+(-along)*ExitTan;
                d=Mathf.Max(d,(floorY-y*Spacing)/Mathf.Sqrt(1+ExitTan*ExitTan));
            }
            if (d >= At(p)) continue;
            Changes[Key(p)] = d;
            // Mark dense chunk flags once per voxel; materialize sets once per chunk afterward.
            // The cube mesher also samples one sub-cell across each seam to decide whether to draw its face.
            int minX=Mathf.Max(0,x-2)/chunkSize,minY=Mathf.Max(0,y-2)/chunkSize,minZ=Mathf.Max(0,z-2)/chunkSize;
            int maxX=Mathf.Min(chunksX-1,(x+1)/chunkSize),maxY=Mathf.Min(chunksY-1,(y+1)/chunkSize),maxZ=Mathf.Min(chunksZ-1,(z+1)/chunkSize);
            for(int cz=minZ;cz<=maxZ;cz++)
            for(int cy=minY;cy<=maxY;cy++)
            for(int cx=minX;cx<=maxX;cx++)
                editChunkFlags[cx+chunksX*(cy+chunksY*cz)]|=1;
            int ax=Mathf.Max(0,(x-3)/chunkSize),ay=Mathf.Max(0,(y-3)/chunkSize),az=Mathf.Max(0,(z-3)/chunkSize);
            int bx=Mathf.Min(chunksX-1,(x+2)/chunkSize),by=Mathf.Min(chunksY-1,(y+2)/chunkSize),bz=Mathf.Min(chunksZ-1,(z+2)/chunkSize);
            for(int cz=az;cz<=bz;cz++)for(int cy=ay;cy<=by;cy++)for(int cx=ax;cx<=bx;cx++)
                editChunkFlags[cx+chunksX*(cy+chunksY*cz)]|=2;
        }
        for(int z=0;z<chunksZ;z++)for(int y=0;y<chunksY;y++)for(int x=0;x<chunksX;x++)
        {
            byte flags=editChunkFlags[x+chunksX*(y+chunksY*z)];
            if(flags==0)continue;var key=new Vector3Int(x,y,z);
            if((flags&1)!=0)LastPrimary.Add(key);
            if((flags&2)!=0)dirty.Add(key);
        }
        return dirty;
    }
}
