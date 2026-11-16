using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public static class ForestVoxelMesher
{
    private static readonly Vector3Int[] Corners = {new Vector3Int(0,0,0),new Vector3Int(1,0,0),new Vector3Int(1,1,0),new Vector3Int(0,1,0),new Vector3Int(0,0,1),new Vector3Int(1,0,1),new Vector3Int(1,1,1),new Vector3Int(0,1,1)};
    private static readonly int[,] Tets = {{0,5,1,6},{0,1,2,6},{0,2,3,6},{0,3,7,6},{0,7,4,6},{0,4,5,6}};
    public static Mesh Build(ForestVoxelField field, Vector3Int chunk, int size)
    {
        var colors=new List<Color>();var vertices=new List<Vector3>();var normals=new List<Vector3>();var uv=new List<Vector2>();var soil=new List<int>();var rock=new List<int>();
        var p=new Vector3[8];var d=new float[8];var inside=new int[4];var outside=new int[4];
        var latticeNormals=new Dictionary<Vector3Int,Vector3>();var pointNormals=new Vector3[8];var normalByPoint=new Dictionary<Vector3,Vector3>();var indices=new Dictionary<Vector3,int>();
        Vector3Int start=chunk*size, end=Vector3Int.Min(start+Vector3Int.one*size,field.Size);
        Vector3 Edge(int a,int b)
        {float t=d[a]/(d[a]-d[b]);var v=Vector3.Lerp(p[a],p[b],t);normalByPoint[v]=Vector3.Lerp(pointNormals[a],pointNormals[b],t).normalized;return v;}
        int Vertex(Vector3 v)
        {
            if(indices.TryGetValue(v,out int existing))return existing;
            int index=vertices.Count;indices.Add(v,index);vertices.Add(v);var n=normalByPoint[v];normals.Add(n);
            var tangent=Vector3.Cross(n,Mathf.Abs(n.y)>.8f?Vector3.right:Vector3.up).normalized;var side=Vector3.Cross(n,tangent);int blocked=0;
            for(int sample=0;sample<4;sample++){var direction=(sample<2?tangent:side)*(sample%2==0?1:-1);if(field.Sample(v+n*.1f+direction*.7f)>0)blocked++;}
            float shade=1-blocked*.14f;colors.Add(new Color(shade,shade,shade,1));uv.Add(new Vector2(v.x+v.y*.4f,v.z+v.y*.4f));return index;
        }
        void Triangle(Vector3 a,Vector3 b,Vector3 c)
        {
            if(Vector3.Cross(b-a,c-a).sqrMagnitude<1e-12f)return;
            var center=(a+b+c)/3;var normal=normalByPoint[a]+normalByPoint[b]+normalByPoint[c];
            if(Vector3.Dot(Vector3.Cross(b-a,c-a),normal)<0){var temp=b;b=c;c=temp;}
            var triangles=field.Surface(center.x,center.z)-center.y>2 ? rock : soil;
            triangles.Add(Vertex(a));triangles.Add(Vertex(b));triangles.Add(Vertex(c));
        }
        for(int z=start.z;z<end.z;z++)for(int y=start.y;y<end.y;y++)for(int x=start.x;x<end.x;x++)
        {
            var cell=new Vector3Int(x,y,z);int positive=0;
            for(int i=0;i<8;i++){var q=cell+Corners[i];p[i]=(Vector3)q*field.Spacing;d[i]=field.At(q);if(d[i]>0)positive++;}
            if(positive==0||positive==8)continue;
            for(int i=0;i<8;i++)
            {
                var q=cell+Corners[i];if(latticeNormals.TryGetValue(q,out var cached)){pointNormals[i]=cached;continue;}pointNormals[i]=-new Vector3(field.At(q+Vector3Int.right)-field.At(q-Vector3Int.right),field.At(q+Vector3Int.up)-field.At(q-Vector3Int.up),field.At(q+new Vector3Int(0,0,1))-field.At(q-new Vector3Int(0,0,1))).normalized;latticeNormals.Add(q,pointNormals[i]);
            }
            for(int t=0;t<6;t++)
            {
                int ni=0,no=0;for(int k=0;k<4;k++){int i=Tets[t,k];if(d[i]>0)inside[ni++]=i;else outside[no++]=i;}
                if(ni==0||ni==4)continue;
                if(ni==1)Triangle(Edge(inside[0],outside[0]),Edge(inside[0],outside[1]),Edge(inside[0],outside[2]));
                else if(ni==3)Triangle(Edge(outside[0],inside[0]),Edge(outside[0],inside[1]),Edge(outside[0],inside[2]));
                else {var a=Edge(inside[0],outside[0]);var b=Edge(inside[0],outside[1]);var c=Edge(inside[1],outside[0]);var e=Edge(inside[1],outside[1]);Triangle(a,b,c);Triangle(b,e,c);}
            }
        }
        var mesh=new Mesh{name="Voxel "+chunk,indexFormat=IndexFormat.UInt32};
        mesh.SetVertices(vertices);mesh.SetNormals(normals);mesh.SetColors(colors);mesh.SetUVs(0,uv);mesh.subMeshCount=2;mesh.SetTriangles(soil,0);mesh.SetTriangles(rock,1);mesh.RecalculateBounds();return mesh;
    }
}
