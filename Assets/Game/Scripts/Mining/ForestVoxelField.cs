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
    public ForestVoxelField(int seed,Vector3Int size,float spacing,Vector4[] initialAir=null):this(seed,size,spacing,initialAir,float.PositiveInfinity,float.NegativeInfinity){}
    public ForestVoxelField(int seed, Vector3Int size, float spacing,Vector4[] initialAir,float ceiling,float front)
    {
        this.ceiling=ceiling;this.front=front;
        if (size.x < 8 || size.y < 8 || size.z < 8 || size.x > 128 || size.y > 128 || size.z > 128 || !Finite(spacing) || spacing < .2f || spacing > 2)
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
            {int key=Key(new Vector3Int(x,y,z));baseline[key]=Mathf.Min(baseline[key],Mathf.Min(ceiling-y*Spacing,Mathf.Max(z*Spacing-front,ceiling-3f-y*Spacing)));}
        }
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
    private float Interpolate(Vector3 local,bool generation)
    {
        float Value(Vector3Int p)=>generation?GenerationOriginal(Vector3Int.Max(Vector3Int.zero,Vector3Int.Min(Size,p))):At(p);
        var p = local / Spacing; var a = Vector3Int.FloorToInt(p); var t = p - (Vector3)a;
        return Mathf.Lerp(Mathf.Lerp(Mathf.Lerp(Value(a),Value(a+Vector3Int.right),t.x),Mathf.Lerp(Value(a+Vector3Int.up),Value(a+Vector3Int.right+Vector3Int.up),t.x),t.y),
            Mathf.Lerp(Mathf.Lerp(Value(a+new Vector3Int(0,0,1)),Value(a+new Vector3Int(1,0,1)),t.x),Mathf.Lerp(Value(a+new Vector3Int(0,1,1)),Value(a+Vector3Int.one),t.x),t.y),t.z);
    }
    public Vector3 Normal(Vector3 p)
    {
        const float e = .03f;
        return -new Vector3(Sample(p+Vector3.right*e)-Sample(p-Vector3.right*e),Sample(p+Vector3.up*e)-Sample(p-Vector3.up*e),Sample(p+Vector3.forward*e)-Sample(p-Vector3.forward*e)).normalized;
    }
    public HashSet<Vector3Int> Carve(Vector3 center, float radius, int chunkSize,float minimumY=float.NegativeInfinity)
    {
        var dirty = new HashSet<Vector3Int>();
        if (!Finite(center.x) || !Finite(center.y) || !Finite(center.z) || !Finite(radius) || radius < Spacing || radius > 3 || chunkSize < 1) return dirty;
        var min = Vector3Int.Max(Vector3Int.one, Vector3Int.FloorToInt((center-Vector3.one*radius)/Spacing));
        var max = Vector3Int.Min(Size-Vector3Int.one, Vector3Int.CeilToInt((center+Vector3.one*radius)/Spacing));
        for (int z=min.z;z<=max.z;z++) for(int y=min.y;y<=max.y;y++) for(int x=min.x;x<=max.x;x++)
        {
            if(y*Spacing<minimumY)continue;
            var p = new Vector3Int(x,y,z); if (SideSkin(p)) continue;
            float d = ((Vector3)p*Spacing-center).magnitude-radius;
            if (d >= At(p)) continue;
            Changes[Key(p)] = d;
            // Normals and cavity shading sample nearby density, including adjacent chunk faces.
            for(int dz=-3;dz<=2;dz++) for(int dy=-3;dy<=2;dy++) for(int dx=-3;dx<=2;dx++)
            {
                var c = new Vector3Int(Mathf.FloorToInt((x+dx)/(float)chunkSize),Mathf.FloorToInt((y+dy)/(float)chunkSize),Mathf.FloorToInt((z+dz)/(float)chunkSize));
                if(c.x>=0&&c.y>=0&&c.z>=0&&c.x*chunkSize<Size.x&&c.y*chunkSize<Size.y&&c.z*chunkSize<Size.z) dirty.Add(c);
            }
        }
        return dirty;
    }
}
