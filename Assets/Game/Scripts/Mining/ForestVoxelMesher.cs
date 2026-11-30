using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public static class ForestVoxelMesher
{
    private static readonly Vector3Int[] Corners = {new Vector3Int(0,0,0),new Vector3Int(1,0,0),new Vector3Int(1,1,0),new Vector3Int(0,1,0),new Vector3Int(0,0,1),new Vector3Int(1,0,1),new Vector3Int(1,1,1),new Vector3Int(0,1,1)};
    private static readonly Vector2[] CavityRing=System.Array.ConvertAll(new[]{0,1,2,3,4,5,6,7},i=>new Vector2(Mathf.Cos(i*Mathf.PI*.25f),Mathf.Sin(i*Mathf.PI*.25f)));
    private static readonly int[,] Tets = {{0,5,1,6},{0,1,2,6},{0,2,3,6},{0,3,7,6},{0,7,4,6},{0,4,5,6}};
    public static Color SurfaceColor(ForestVoxelField field,Vector3 point,Vector3 normal)=>SurfaceColor(field,point,normal,field.Sample,field.SampleOriginal);
    private static Color SurfaceColor(ForestVoxelField field,Vector3 point,Vector3 normal,System.Func<Vector3,float> sampleDensity,System.Func<Vector3,float> sampleOriginal)
    {
        var tangent=Vector3.Cross(normal,Mathf.Abs(normal.y)>.8f?Vector3.right:Vector3.up).normalized;
        var side=Vector3.Cross(normal,tangent);float blocked=0;
        // Sample the open hemisphere so flat soil stays bright and concave cuts darken.
        for(int sample=0;sample<8;sample++)
        {
            var ring=CavityRing[sample];
            var direction=normal*.35f+(tangent*ring.x+side*ring.y)*.93675f;
            if(sampleDensity(point+direction*.4f)>0)blocked+=.35f;
            if(sampleDensity(point+direction*.95f)>0)blocked+=.65f;
        }
        float shade=1-blocked*(.75f/8);
        float cut=Mathf.Clamp01(sampleOriginal(point)/(.5f*field.Spacing));
        return new Color(shade,cut,0,1);
    }
    private static readonly Vector3Int[] FaceDirs = {Vector3Int.right,Vector3Int.left,Vector3Int.up,Vector3Int.down,new Vector3Int(0,0,1),new Vector3Int(0,0,-1)};
    /// <summary>Visual-only mesh: the same density field drawn as small cubes (Spacing/sub). Collision keeps the smooth mesh.</summary>
    public static Mesh BuildCubes(ForestVoxelField field, Vector3Int chunk, int size, int sub = 2)
    {
        float cell = field.Spacing / sub, half = cell * .5f;
        Vector3Int start = chunk * size, end = Vector3Int.Min(start + Vector3Int.one * size, field.Size);
        int margin = Mathf.CeilToInt(.95f / field.Spacing) + 3;
        var sampleStart = start - Vector3Int.one * margin; var sampleSize = end - start + Vector3Int.one * (margin * 2 + 1);
        var samples = new float[sampleSize.x * sampleSize.y * sampleSize.z]; var originals = new float[samples.Length];
        for (int z = 0; z < sampleSize.z; z++) for (int y = 0; y < sampleSize.y; y++) for (int x = 0; x < sampleSize.x; x++)
        {
            var q = sampleStart + new Vector3Int(x, y, z); int index = x + sampleSize.x * (y + sampleSize.y * z);
            samples[index] = field.At(q); originals[index] = field.Original(Vector3Int.Max(Vector3Int.zero, Vector3Int.Min(field.Size, q)));
        }
        float Sample(float[] volume, Vector3 point)
        {
            var q = point / field.Spacing; int x = Mathf.FloorToInt(q.x), y = Mathf.FloorToInt(q.y), z = Mathf.FloorToInt(q.z);
            float tx = q.x - x, ty = q.y - y, tz = q.z - z; int stride = sampleSize.x, plane = stride * sampleSize.y;
            int a = x - sampleStart.x + stride * (y - sampleStart.y + sampleSize.y * (z - sampleStart.z));
            return Mathf.Lerp(Mathf.Lerp(Mathf.Lerp(volume[a], volume[a + 1], tx), Mathf.Lerp(volume[a + stride], volume[a + stride + 1], tx), ty),
                Mathf.Lerp(Mathf.Lerp(volume[a + plane], volume[a + plane + 1], tx), Mathf.Lerp(volume[a + plane + stride], volume[a + plane + stride + 1], tx), ty), tz);
        }
        System.Func<Vector3, float> sampleDensity = point => Sample(samples, point), sampleOriginal = point => Sample(originals, point);
        // Solid flags for every small cube in the chunk plus a one-cube border for neighbour tests.
        var n = (end - start) * sub; var gs = n + Vector3Int.one * 2;
        var solid = new bool[gs.x * gs.y * gs.z]; Vector3 origin = (Vector3)start * field.Spacing;
        Vector3 Center(int i, int j, int k) => origin + new Vector3(i + .5f, j + .5f, k + .5f) * cell;
        for (int k = -1; k <= n.z; k++) for (int j = -1; j <= n.y; j++) for (int i = -1; i <= n.x; i++)
            solid[(i + 1) + gs.x * ((j + 1) + gs.y * (k + 1))] = sampleDensity(Center(i, j, k)) > 0;
        bool Solid(int i, int j, int k) => solid[(i + 1) + gs.x * ((j + 1) + gs.y * (k + 1))];
        var vertices = new List<Vector3>(); var normals = new List<Vector3>(); var colors = new List<Color>(); var uv = new List<Vector2>(); var soil = new List<int>(); var rock = new List<int>(); var path = new List<int>();
        for (int k = 0; k < n.z; k++) for (int j = 0; j < n.y; j++) for (int i = 0; i < n.x; i++)
        {
            if (!Solid(i, j, k)) continue;
            var c = Center(i, j, k);
            // Per-cube brightness jitter reads as soil grains; depth darkening stays in the shader (world height).
            int gi = start.x * sub + i, gj = start.y * sub + j, gk = start.z * sub + k;
            uint h; unchecked { h = (uint)(gi * 73856093 ^ gj * 19349663 ^ gk * 83492791 ^ field.Seed); h ^= h >> 13; h *= 0x5bd1e995; h ^= h >> 15; }
            float jitter = .9f + .1f * ((h & 1023) / 1023f);
            var ground = field.Surface(c.x, c.z) - c.y > 2 ? rock : soil;
            foreach (var dir in FaceDirs)
            {
                if (Solid(i + dir.x, j + dir.y, k + dir.z)) continue;
                Vector3 nrm = dir, u = dir.x != 0 ? Vector3.forward : Vector3.right, v = Vector3.Cross(nrm, u);
                Vector3 fc = c + nrm * half; u *= half; v *= half;
                if (!field.NearDigZone(fc)) continue;   // unused outer faces (volume sides, top over deep tunnels)
                var triangles = dir.y > 0 && field.PathSurface != null && field.PathSurface(fc) ? path : ground;   // stone path tops
                var col = SurfaceColor(field, fc, nrm, sampleDensity, sampleOriginal); col.r *= jitter;
                int b = vertices.Count;
                var p0 = fc - u - v; var p1 = fc + u - v; var p2 = fc + u + v; var p3 = fc - u + v;
                vertices.Add(p0); vertices.Add(p1); vertices.Add(p2); vertices.Add(p3);
                for (int q = 0; q < 4; q++) { normals.Add(nrm); colors.Add(col); var w = vertices[b + q]; uv.Add(new Vector2(w.x + w.y * .4f, w.z + w.y * .4f)); }
                // Same convention as Build: cross(b-a, c-a) points out of the solid.
                if (Vector3.Dot(Vector3.Cross(p1 - p0, p2 - p0), nrm) >= 0) { triangles.Add(b); triangles.Add(b + 1); triangles.Add(b + 2); triangles.Add(b); triangles.Add(b + 2); triangles.Add(b + 3); }
                else { triangles.Add(b); triangles.Add(b + 2); triangles.Add(b + 1); triangles.Add(b); triangles.Add(b + 3); triangles.Add(b + 2); }
            }
        }
        var mesh = new Mesh { name = "Voxel cubes " + chunk, indexFormat = IndexFormat.UInt32 };
        mesh.SetVertices(vertices); mesh.SetNormals(normals); mesh.SetColors(colors); mesh.SetUVs(0, uv); mesh.subMeshCount = 3; mesh.SetTriangles(soil, 0); mesh.SetTriangles(rock, 1); mesh.SetTriangles(path, 2); mesh.RecalculateBounds(); return mesh;
    }
    public static Mesh Build(ForestVoxelField field, Vector3Int chunk, int size)
    {
        var colors=new List<Color>();var vertices=new List<Vector3>();var normals=new List<Vector3>();var uv=new List<Vector2>();var soil=new List<int>();var rock=new List<int>();
        var p=new Vector3[8];var d=new float[8];var inside=new int[4];var outside=new int[4];var outward=Vector3.zero;
        var latticeNormals=new Dictionary<Vector3Int,Vector3>();var pointNormals=new Vector3[8];var normalByPoint=new Dictionary<Vector3,Vector3>();var indices=new Dictionary<Vector3,int>();
        Vector3Int start=chunk*size, end=Vector3Int.Min(start+Vector3Int.one*size,field.Size);
        // The halo covers normal differences and both cavity-shading distances, including chunk seams.
        int margin=Mathf.CeilToInt(.95f/field.Spacing)+1;
        var sampleStart=start-Vector3Int.one*margin;
        var sampleSize=end-start+Vector3Int.one*(margin*2+1);
        var samples=new float[sampleSize.x*sampleSize.y*sampleSize.z];var originals=new float[samples.Length];
        for(int z=0;z<sampleSize.z;z++)for(int y=0;y<sampleSize.y;y++)for(int x=0;x<sampleSize.x;x++)
        {
            var q=sampleStart+new Vector3Int(x,y,z);int index=x+sampleSize.x*(y+sampleSize.y*z);
            samples[index]=field.At(q);originals[index]=field.Original(Vector3Int.Max(Vector3Int.zero,Vector3Int.Min(field.Size,q)));
        }
        float Density(Vector3Int q)
        {q-=sampleStart;return samples[q.x+sampleSize.x*(q.y+sampleSize.y*q.z)];}
        float Sample(float[] volume,Vector3 point)
        {
            var q=point/field.Spacing;int x=Mathf.FloorToInt(q.x),y=Mathf.FloorToInt(q.y),z=Mathf.FloorToInt(q.z);
            float tx=q.x-x,ty=q.y-y,tz=q.z-z;int stride=sampleSize.x,plane=stride*sampleSize.y;
            int a=x-sampleStart.x+stride*(y-sampleStart.y+sampleSize.y*(z-sampleStart.z));
            return Mathf.Lerp(Mathf.Lerp(Mathf.Lerp(volume[a],volume[a+1],tx),Mathf.Lerp(volume[a+stride],volume[a+stride+1],tx),ty),
                Mathf.Lerp(Mathf.Lerp(volume[a+plane],volume[a+plane+1],tx),Mathf.Lerp(volume[a+plane+stride],volume[a+plane+stride+1],tx),ty),tz);
        }
        System.Func<Vector3,float> sampleDensity=point=>Sample(samples,point),sampleOriginal=point=>Sample(originals,point);
        Vector3 Edge(int a,int b)
        {float t=d[a]/(d[a]-d[b]);var v=Vector3.Lerp(p[a],p[b],t);normalByPoint[v]=Vector3.Lerp(pointNormals[a],pointNormals[b],t).normalized;return v;}
        int Vertex(Vector3 v)
        {
            if(indices.TryGetValue(v,out int existing))return existing;
            int index=vertices.Count;indices.Add(v,index);vertices.Add(v);var n=normalByPoint[v];normals.Add(n);
            colors.Add(SurfaceColor(field,v,n,sampleDensity,sampleOriginal));uv.Add(new Vector2(v.x+v.y*.4f,v.z+v.y*.4f));return index;
        }
        void Triangle(Vector3 a,Vector3 b,Vector3 c)
        {
            if(Vector3.Cross(b-a,c-a).sqrMagnitude<1e-12f)return;
            var center=(a+b+c)/3;
            if(!field.NearDigZone(center))return;   // same faces the visual mesh drops: no collision outside the mine
            if(Vector3.Dot(Vector3.Cross(b-a,c-a),outward)<0){var temp=b;b=c;c=temp;}
            var triangles=field.Surface(center.x,center.z)-center.y>2 ? rock : soil;
            triangles.Add(Vertex(a));triangles.Add(Vertex(b));triangles.Add(Vertex(c));
        }
        for(int z=start.z;z<end.z;z++)for(int y=start.y;y<end.y;y++)for(int x=start.x;x<end.x;x++)
        {
            var cell=new Vector3Int(x,y,z);int positive=0;
            for(int i=0;i<8;i++){var q=cell+Corners[i];p[i]=(Vector3)q*field.Spacing;d[i]=Density(q);if(d[i]>0)positive++;}
            if(positive==0||positive==8)continue;
            for(int i=0;i<8;i++)
            {
                var q=cell+Corners[i];if(latticeNormals.TryGetValue(q,out var cached)){pointNormals[i]=cached;continue;}pointNormals[i]=-new Vector3(Density(q+Vector3Int.right)-Density(q-Vector3Int.right),Density(q+Vector3Int.up)-Density(q-Vector3Int.up),Density(q+new Vector3Int(0,0,1))-Density(q-new Vector3Int(0,0,1))).normalized;latticeNormals.Add(q,pointNormals[i]);
            }
            for(int t=0;t<6;t++)
            {
                int ni=0,no=0;for(int k=0;k<4;k++){int i=Tets[t,k];if(d[i]>0)inside[ni++]=i;else outside[no++]=i;}
                if(ni==0||ni==4)continue;
                // Winding follows solid-to-air topology; smoothed normals can reverse across thin leftover walls.
                outward=Vector3.zero;
                for(int k=0;k<no;k++)outward+=p[outside[k]]/no;
                for(int k=0;k<ni;k++)outward-=p[inside[k]]/ni;
                if(ni==1)Triangle(Edge(inside[0],outside[0]),Edge(inside[0],outside[1]),Edge(inside[0],outside[2]));
                else if(ni==3)Triangle(Edge(outside[0],inside[0]),Edge(outside[0],inside[1]),Edge(outside[0],inside[2]));
                else {var a=Edge(inside[0],outside[0]);var b=Edge(inside[0],outside[1]);var c=Edge(inside[1],outside[0]);var e=Edge(inside[1],outside[1]);Triangle(a,b,c);Triangle(b,e,c);}
            }
        }
        var mesh=new Mesh{name="Voxel "+chunk,indexFormat=IndexFormat.UInt32};
        mesh.SetVertices(vertices);mesh.SetNormals(normals);mesh.SetColors(colors);mesh.SetUVs(0,uv);mesh.subMeshCount=2;mesh.SetTriangles(soil,0);mesh.SetTriangles(rock,1);mesh.RecalculateBounds();return mesh;
    }
}
