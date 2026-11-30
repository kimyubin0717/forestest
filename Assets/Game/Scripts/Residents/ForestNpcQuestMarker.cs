using System.Collections.Generic;
using UnityEngine;

// These are solid extruded meshes in the scene, with ordinary world depth testing.
public sealed class ForestNpcQuestMarker : MonoBehaviour
{
    public ForestNpc npc;
    public ForestGameUI ui;
    private GameObject available,ready;
    private float height,nextMark;private string mark="";
    public void Initialize(ForestNpc owner,ForestGameUI view)
    {
        npc=owner;ui=view;height=2;
        foreach(var body in owner.GetComponentsInChildren<Renderer>())if(body.GetComponent<TextMesh>()==null)height=Mathf.Max(height,body.bounds.max.y-owner.transform.position.y+.2f);
        available=Instantiate(Resources.Load<GameObject>("QuestMarkers/Available"),transform);
        ready=Instantiate(Resources.Load<GameObject>("QuestMarkers/Ready"),transform);
        available.SetActive(false);ready.SetActive(false);
    }
    public void Refresh()
    {
        if(npc==null||ui==null||ui.game==null)return;
        bool visible=npc.isActiveAndEnabled&&ui.game.IsPlaying;
        // The quest lookup allocates (LINQ); 14 residents every frame fed GC stalls of 18-34 ms (check 2026-11-26).
        // The mark only changes with quest state, so it is re-read 4 times a second; the bob and facing stay per frame.
        if(!visible)mark="";else if(Time.unscaledTime>=nextMark){nextMark=Time.unscaledTime+.25f;mark=ForestVillageStory.Marker(ui.game,npc);}
        if(available.activeSelf!=(mark=="!"))available.SetActive(mark=="!");if(ready.activeSelf!=(mark=="?"))ready.SetActive(mark=="?");
        transform.position=npc.transform.position+Vector3.up*(height+(ui.reduceMotion?0:Mathf.Sin(Time.unscaledTime*2)*.045f));
        if(ui.game.tool!=null&&ui.game.tool.viewCamera!=null)
        {var direction=ui.game.tool.viewCamera.transform.position-transform.position;direction.y=0;if(direction.sqrMagnitude>.01f)transform.rotation=Quaternion.LookRotation(direction);}
    }
    private void LateUpdate()=>Refresh();
    public static Mesh BuildMesh(bool question)
    {
        var vertices=new List<Vector3>();var triangles=new List<int>();
        void Tube(Vector2[] points,float radius)
        {
            int start=vertices.Count;
            for(int i=0;i<points.Length;i++)
            {
                var tangent=(points[Mathf.Min(i+1,points.Length-1)]-points[Mathf.Max(0,i-1)]).normalized;
                var side=new Vector3(-tangent.y,tangent.x,0);
                for(int n=0;n<10;n++){float angle=n*Mathf.PI*.2f;vertices.Add((Vector3)points[i]+side*(Mathf.Cos(angle)*radius)+Vector3.forward*(Mathf.Sin(angle)*radius));}
            }
            for(int i=0;i<points.Length-1;i++)for(int n=0;n<10;n++)
            {int a=start+i*10+n,b=start+i*10+(n+1)%10,c=a+10,d=b+10;triangles.AddRange(new[]{a,b,c,b,d,c});}
            for(int n=1;n<9;n++){triangles.AddRange(new[]{start,start+n+1,start+n});int last=start+(points.Length-1)*10;triangles.AddRange(new[]{last,last+n,last+n+1});}
        }
        if(question)Tube(new[]{new Vector2(-.17f,.53f),new Vector2(-.15f,.65f),new Vector2(-.05f,.72f),new Vector2(.09f,.71f),new Vector2(.18f,.63f),new Vector2(.17f,.5f),new Vector2(.07f,.42f),new Vector2(0,.35f),new Vector2(0,.23f)},.055f);
        else Tube(new[]{new Vector2(0,.25f),new Vector2(0,.71f)},.065f);
        Tube(new[]{new Vector2(0,.05f),new Vector2(0,.10f)},.065f);
        var mesh=new Mesh{name=question?"Quest question solid mesh":"Quest exclamation solid mesh"};mesh.SetVertices(vertices);mesh.SetTriangles(triangles,0);mesh.RecalculateNormals();mesh.RecalculateBounds();return mesh;
    }
}
