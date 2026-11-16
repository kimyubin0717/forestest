using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static partial class ForestSeasonsMineSetup
{
    static GameObject Cube(string name,Transform parent,Vector3 position,Vector3 size,Material material)
    {
        var obj=GameObject.CreatePrimitive(PrimitiveType.Cube);obj.name=name;obj.transform.SetParent(parent,true);obj.transform.position=position;obj.transform.localScale=size;obj.GetComponent<Renderer>().sharedMaterial=material;return obj;
    }
    public static string CoverMine()
    {
        var mine=GameObject.Find("Rounded Mine Chamber").transform;
        if(GameObject.Find("COL_MineGrassCover")==null)
        {
            float[] xs={-24,-20,-16,-12,-8,-4.1f,0,4.1f,8,12,16,20,24};float[] zs={149.85f,156,164,173,183,194,202,209};float[] heights={8.8f,10,12.2f,14.2f,14.8f,12.8f,8.5f,0};
            var vertices=new List<Vector3>();var triangles=new List<int>();
            Action<Vector3,Vector3,Vector3,Vector3> quad=(a,b,c,d)=>{int n=vertices.Count;vertices.AddRange(new[]{a,b,c,d});triangles.AddRange(new[]{n,n+1,n+2,n,n+2,n+3});};
            Func<int,int,Vector3> point=(x,z)=>new Vector3(xs[x],1+heights[z]*Mathf.Pow(Mathf.Max(0,1-xs[x]*xs[x]/576f),.62f),zs[z]);
            for(int z=0;z<zs.Length-1;z++)for(int x=0;x<xs.Length-1;x++)quad(point(x,z),point(x,z+1),point(x+1,z+1),point(x+1,z));
            for(int x=0;x<xs.Length-1;x++)
            {
                bool doorway=xs[x]>=-4.1f&&xs[x+1]<=4.1f;var a=point(x,0);var b=point(x+1,0);quad(new Vector3(a.x,doorway?7.05f:1,a.z),a,b,new Vector3(b.x,doorway?7.05f:1,b.z));
            }
            var mesh=new Mesh{name="MineGrassCover",vertices=vertices.ToArray(),triangles=triangles.ToArray()};mesh.uv=vertices.Select(v=>new Vector2(v.x*.13f,v.z*.13f)).ToArray();mesh.RecalculateNormals();mesh.RecalculateBounds();AssetDatabase.CreateAsset(mesh,ForestRoundMineSetup.Folder+"/Models/MineGrassCover.asset");
            var obj=new GameObject("COL_MineGrassCover");obj.transform.SetParent(mine,true);obj.AddComponent<MeshFilter>().sharedMesh=mesh;obj.AddComponent<MeshRenderer>().sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>("Assets/Game/World/NatureQuality/Materials/NQ_MeadowGrass.mat");obj.AddComponent<MeshCollider>().sharedMesh=mesh;obj.isStatic=true;
        }
        var cover=GameObject.Find("COL_MineGrassCover").GetComponent<MeshFilter>().sharedMesh;var positions=cover.vertices;var normals=cover.normals;cover.uv=positions.Select((v,i)=>Mathf.Abs(normals[i].y)<.5f?new Vector2(v.x*.13f,v.y*.13f):new Vector2(v.x*.13f,v.z*.13f)).ToArray();EditorUtility.SetDirty(cover);
        Physics.SyncTransforms();AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(mine.gameObject.scene);EditorSceneManager.SaveScene(mine.gameObject.scene);Capture("MineEntrance",new Vector3(0,3,135),new Vector3(0,4,157));Capture("MineSide",new Vector3(36,16,145),new Vector3(0,4,175));return "Covered the mine in seasonal green terrain, leaving the timber entrance visible";
    }
    public static string FinishEntrance()
    {
        var mine=GameObject.Find("Rounded Mine Chamber").transform;var label=GameObject.Find("Mine entrance lettering").GetComponent<TextMesh>();
        var sign=label.GetComponent<ForestDirectionSign>()??label.gameObject.AddComponent<ForestDirectionSign>();sign.labels=new[]{label};sign.textMaterialTemplate=ForestDirectionSignSetup.TextMaterial();sign.BindFonts();EditorUtility.SetDirty(sign);
        if(GameObject.Find("COL_RM_WalkableFloor")==null)
        {
            GameObject.Find("COL_RM_ContinuousFloor").SetActive(false);
            var vertices=new List<Vector3>();var triangles=new List<int>();
            Action<Vector3,Vector3,Vector3> triangle=(a,b,c)=>{int n=vertices.Count;vertices.AddRange(new[]{a,b,c});triangles.AddRange(new[]{n,n+1,n+2});};
            Action<Vector3,Vector3,Vector3,Vector3> quad=(a,b,c,d)=>{triangle(a,b,c);triangle(a,c,d);};
            for(int i=0;i<64;i++)
            {
                float a=i*Mathf.PI*2/64,b=(i+1)*Mathf.PI*2/64;var p=new Vector3(Mathf.Sin(a)*14,.03f,Mathf.Cos(a)*15.6f);var q=new Vector3(Mathf.Sin(b)*14,.03f,Mathf.Cos(b)*15.6f);var down=Vector3.down*.17f;
                triangle(Vector3.up*.03f,p,q);triangle(Vector3.down*.14f,q+down,p+down);quad(p,p+down,q+down,q);
            }
            var tl=new Vector3(-3.6f,.03f,-29.5f);var tr=new Vector3(3.6f,.03f,-29.5f);var bl=new Vector3(-3.6f,.03f,-14.5f);var br=new Vector3(3.6f,.03f,-14.5f);var d=Vector3.down*.17f;
            quad(tl,bl,br,tr);quad(tl+d,tr+d,br+d,bl+d);quad(tl,tr,tr+d,tl+d);quad(tr,br,br+d,tr+d);quad(br,bl,bl+d,br+d);quad(bl,tl,tl+d,bl+d);
            var mesh=new Mesh{name="RM_WalkableFloor",vertices=vertices.ToArray(),triangles=triangles.ToArray()};mesh.RecalculateNormals();mesh.RecalculateBounds();mesh.uv=vertices.Select(v=>new Vector2(v.x*.22f,v.z*.22f)).ToArray();AssetDatabase.CreateAsset(mesh,ForestRoundMineSetup.Folder+"/Models/RM_WalkableFloor.asset");
            var floor=new GameObject("COL_RM_WalkableFloor");floor.transform.SetParent(mine,false);floor.AddComponent<MeshFilter>().sharedMesh=mesh;floor.AddComponent<MeshRenderer>().sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>(ForestRoundMineSetup.Folder+"/Materials/RM_Floor.mat");floor.AddComponent<MeshCollider>().sharedMesh=mesh;floor.isStatic=true;
        }
        AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(mine.gameObject.scene);EditorSceneManager.SaveScene(mine.gameObject.scene);
        Capture("MineEntrance",new Vector3(0,3,135),new Vector3(0,4,157));Capture("MineSide",new Vector3(36,16,145),new Vector3(0,4,175));return "Bound Korean entrance sign and trimmed exterior floor to tunnel width";
    }
}
