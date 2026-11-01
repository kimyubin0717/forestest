using System;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

public static class ForestLandscapeLayout
{
    const float Size=180, Level=1f;
    static readonly Vector2 Hub=new Vector2(75,78);
    static readonly Vector2[] Centers={new Vector2(25,38),new Vector2(88,30),new Vector2(132,104),new Vector2(34,137),new Vector2(101,148)};
    static readonly Vector2[][] Routes={
        new[]{Hub,new Vector2(54,78),new Vector2(54,42),Centers[0]},
        new[]{Hub,new Vector2(110,60),new Vector2(110,25),new Vector2(88,25),new Vector2(88,31)},
        new[]{Hub,new Vector2(112,78),Centers[2]},
        new[]{Hub,new Vector2(75,119),new Vector2(34,131),Centers[3]},
        new[]{Hub,new Vector2(75,119),new Vector2(101,142),Centers[4]}
    };
    static float Segment(Vector2 p,Vector2 a,Vector2 b)
    {var d=b-a;return Vector2.Distance(p,a+d*Mathf.Clamp01(Vector2.Dot(p-a,d)/d.sqrMagnitude));}
    static float Road(Vector2 p)
    {float d=Vector2.Distance(p,Hub)-3;foreach(var route in Routes)for(int i=1;i<route.Length;i++)d=Mathf.Min(d,Segment(p,route[i-1],route[i]));return d;}
    static float Pad(Vector2 p)
    {
        float d=Vector2.Distance(p,Hub)-7;
        for(int i=2;i<5;i++){var center=Centers[i]+new Vector2(0,5);var q=new Vector2(Mathf.Abs(p.x-center.x)-13,Mathf.Abs(p.y-center.y)-12);d=Mathf.Min(d,Mathf.Max(q.x,q.y));}
        return d;
    }
    public static bool IsAccessArea(Vector2 p) { return Road(p)<5f || Pad(p)<3f; }
    static float SourceHeight(TerrainData data,Vector2 p)
    {return data.GetInterpolatedHeight(Mathf.Clamp01(p.x/data.size.x),Mathf.Clamp01(p.y/data.size.z));}
    static float RoadHeight(TerrainData data,Vector2 p)
    {
        float nearest=float.MaxValue,height=Level;
        foreach(var route in Routes)for(int i=1;i<route.Length;i++)
        {
            var a=route[i-1];var b=route[i];var d=b-a;float t=Mathf.Clamp01(Vector2.Dot(p-a,d)/d.sqrMagnitude);
            float distance=Vector2.Distance(p,a+d*t);
            if(distance<nearest){nearest=distance;float ah=Pad(a)<=0?Level:SourceHeight(data,a);float bh=Pad(b)<=0?Level:SourceHeight(data,b);height=Mathf.Lerp(ah,bh,t);}
        }
        return height;
    }
    static Vector3 Ground(Terrain terrain,Vector3 p){p.y=terrain.SampleHeight(p)+terrain.transform.position.y;return p;}
    static void Border(Transform parent,Vector2 center,Material material)
    {
        // Low stone corners mark the work area while leaving all entrances open.
        foreach(int x in new[]{-1,1})foreach(int z in new[]{-1,1})
        {
            var marker=GameObject.CreatePrimitive(PrimitiveType.Cube);marker.name="Work Area Corner";marker.transform.SetParent(parent);
            marker.transform.position=new Vector3(center.x+x*12,Level+.13f,center.y+5+z*11);
            marker.transform.localScale=new Vector3(1,.26f,1);marker.GetComponent<Renderer>().sharedMaterial=material;
            UnityEngine.Object.DestroyImmediate(marker.GetComponent<Collider>());
        }
    }
    public static string Apply()
    {
        var game=UnityEngine.Object.FindFirstObjectByType<ForestGameSession>();var scene=game.gameObject.scene;
        if(EditorApplication.isPlaying||scene.isDirty)throw new InvalidOperationException("Use saved edit mode scene");
        if(GameObject.Find("Organized Landscape Layout")!=null)return "Already applied";
        var terrain=Terrain.activeTerrain;var source=terrain.terrainData;
        var data=UnityEngine.Object.Instantiate(source);data.name="Organized Forest Ground";data.size=new Vector3(Size,source.size.y,Size);
        AssetDatabase.CreateAsset(data,"Assets/Game/Terrain/OrganizedForestGround.asset");
        int r=data.heightmapResolution;var heights=new float[r,r];
        for(int z=0;z<r;z++)for(int x=0;x<r;x++)
        {
            var p=new Vector2(x*Size/(r-1),z*Size/(r-1));float h=SourceHeight(source,p);
            if(p.x>120||p.y>120)h=.4f+Mathf.PerlinNoise(p.x*.025f,p.y*.025f)*.5f;
            float road=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(2.3f,5,Road(p)));
            h=Mathf.Lerp(h,RoadHeight(source,p),road);
            float pad=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(0,7,Pad(p)));h=Mathf.Lerp(h,Level,pad);
            heights[z,x]=h/data.size.y;
        }
        data.SetHeights(0,0,heights);
        int hr=data.holesResolution;var oldHoles=source.GetHoles(0,0,source.holesResolution,source.holesResolution);var holes=new bool[hr,hr];
        for(int z=0;z<hr;z++)for(int x=0;x<hr;x++)
        {
            float wx=(x+.5f)*Size/hr,wz=(z+.5f)*Size/hr;
            holes[z,x]=wx>=120||wz>=120||oldHoles[Mathf.Clamp((int)(wz/120*source.holesResolution),0,source.holesResolution-1),Mathf.Clamp((int)(wx/120*source.holesResolution),0,source.holesResolution-1)];
        }
        data.SetHoles(0,0,holes);
        int ar=data.alphamapResolution;var oldAlpha=source.GetAlphamaps(0,0,ar,ar);var alpha=new float[ar,ar,data.alphamapLayers];
        int dirt=Array.FindIndex(data.terrainLayers,l=>l!=null&&l.name.IndexOf("dirt",StringComparison.OrdinalIgnoreCase)>=0);if(dirt<0)throw new InvalidOperationException("Dirt terrain layer missing");
        for(int z=0;z<ar;z++)for(int x=0;x<ar;x++)
        {
            var p=new Vector2((x+.5f)*Size/ar,(z+.5f)*Size/ar);
            // Clear the old path network; retain the other grass layer variation.
            int ox=Mathf.Clamp((int)(p.x/120*ar),0,ar-1),oz=Mathf.Clamp((int)(p.y/120*ar),0,ar-1);
            float dirtWeight=Mathf.Max(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(1.9f,2.8f,Road(p))),.8f*(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(0,1.5f,Pad(p)))));
            float other=p.x<120&&p.y<120&&data.alphamapLayers>2?oldAlpha[oz,ox,2]:0;
            alpha[z,x,dirt]=dirtWeight;alpha[z,x,0]=(1-dirtWeight)*(1-other);if(data.alphamapLayers>2)alpha[z,x,2]=(1-dirtWeight)*other;
        }
        data.SetAlphamaps(0,0,alpha);
        int dr=data.detailResolution;
        for(int layer=0;layer<data.detailPrototypes.Length;layer++)
        {
            var old=source.GetDetailLayer(0,0,dr,dr,layer);var details=new int[dr,dr];
            for(int z=0;z<dr;z++)for(int x=0;x<dr;x++)
            {
                var p=new Vector2((x+.5f)*Size/dr,(z+.5f)*Size/dr);if(Road(p)<3.5f||Pad(p)<1.5f)continue;
                details[z,x]=p.x<120&&p.y<120?old[Mathf.Min(dr-1,(int)(p.y/120*dr)),Mathf.Min(dr-1,(int)(p.x/120*dr))]:((x+z)%7==0?1:0);
            }
            data.SetDetailLayer(0,0,layer,details);
        }
        terrain.terrainData=data;terrain.GetComponent<TerrainCollider>().terrainData=data;
        // Move complete zone groups; their existing work stages and references survive.
        Vector3 houseOffset=Vector3.zero;
        for(int i=2;i<5;i++)
        {
            var zone=game.zones[i];var old=zone.transform.position;var target=new Vector3(Centers[i].x,Level,Centers[i].y);
            if(i==3)houseOffset=target-old;zone.transform.position=target;zone.radius=16;
            foreach(var job in zone.GetComponentsInChildren<ForestWorkTree>(true))job.transform.position=Ground(terrain,job.transform.position);
        }
        var house=game.trees.First(x=>x.preparationOnly&&x.unlockObjects!=null&&x.unlockObjects.Length>0);house.transform.position=Ground(terrain,house.transform.position+houseOffset);
        foreach(var zone in game.zones.Take(2))zone.transform.position=Ground(terrain,zone.transform.position);
        var random=new System.Random(71);int moved=0;
        foreach(var tree in game.trees.Where(x=>x.kind==ForestWorkTree.WorkKind.Tree))
        {
            var p=tree.transform.position;var v=new Vector2(p.x,p.z);
            if(Road(v)<4.5f||Pad(v)<2)
            {
                for(int attempt=0;attempt<500;attempt++)
                {
                    var candidate=new Vector2(5+(float)random.NextDouble()*42,5+(float)random.NextDouble()*70);
                    if(Road(candidate)>5&&Pad(candidate)>3){p.x=candidate.x;p.z=candidate.y;break;}
                }
                moved++;
            }
            tree.transform.position=Ground(terrain,p);
        }
        game.player.ResetPosition(new Vector3(Hub.x,Level+.08f,Hub.y),Quaternion.identity);
        game.pickup.transform.position=new Vector3(Hub.x,Level+1.25f,Hub.y+2.1f);
        game.tool.viewCamera.farClipPlane=320;
        var layout=new GameObject("Organized Landscape Layout");var mat=AssetDatabase.LoadAssetAtPath<Material>("Assets/Game/Materials/ZoneMarker1.mat");
        for(int i=2;i<5;i++)Border(layout.transform,Centers[i],mat);
        PrefabUtility.RecordPrefabInstancePropertyModifications(game.player.transform);
        PrefabUtility.RecordPrefabInstancePropertyModifications(game.tool.viewCamera);
        terrain.Flush();EditorSceneManager.MarkSceneDirty(scene);AssetDatabase.SaveAssets();EditorSceneManager.SaveScene(scene);
        return "180x180 m; three 26x24 m level work yards; 5 dirt routes; moved obstructing trees: "+moved;
    }
    public static string Verify()
    {
        var data=Terrain.activeTerrain.terrainData;string result="Size: "+data.size+"; ";
        for(int i=2;i<5;i++)
        {
            float min=float.MaxValue,max=float.MinValue;
            for(int z=-10;z<=10;z+=2)for(int x=-11;x<=11;x+=2)
            {float h=data.GetInterpolatedHeight((Centers[i].x+x)/Size,(Centers[i].y+5+z)/Size);min=Mathf.Min(min,h);max=Mathf.Max(max,h);}
            result+="Yard "+i+" range="+(max-min).ToString("F5")+"m level="+min.ToString("F3")+"; ";
        }
        int blocked=UnityEngine.Object.FindFirstObjectByType<ForestGameSession>().trees.Count(t=>t.kind==ForestWorkTree.WorkKind.Tree&&Road(new Vector2(t.transform.position.x,t.transform.position.z))<4.5f);
        return result+"Road-blocking trees: "+blocked;
    }
    public static string PaintAndVerifyRoads()
    {
        var terrain=Terrain.activeTerrain;var data=terrain.terrainData;int r=data.alphamapResolution;
        var alpha=data.GetAlphamaps(0,0,r,r);int dirt=Array.FindIndex(data.terrainLayers,l=>l.name.Contains("dirt"));
        for(int z=0;z<r;z++)for(int x=0;x<r;x++)
        {
            var p=new Vector2((x+.5f)*Size/r,(z+.5f)*Size/r);
            float weight=Mathf.Max(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(1.9f,2.8f,Road(p))),.8f*(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(0,1.5f,Pad(p)))));
            float other=alpha[z,x,2];alpha[z,x,0]=(1-weight)*(1-other);alpha[z,x,dirt]=weight;alpha[z,x,2]=(1-weight)*other;
        }
        data.SetAlphamaps(0,0,alpha);data.SetBaseMapDirty();EditorUtility.SetDirty(data);
        foreach(var texture in data.alphamapTextures)EditorUtility.SetDirty(texture);
        for(int layer=0;layer<data.detailPrototypes.Length;layer++)
        {
            int dr=data.detailResolution;var details=data.GetDetailLayer(0,0,dr,dr,layer);
            for(int z=0;z<dr;z++)for(int x=0;x<dr;x++)if(Road(new Vector2((x+.5f)*Size/dr,(z+.5f)*Size/dr))<3.5f||Pad(new Vector2((x+.5f)*Size/dr,(z+.5f)*Size/dr))<1.5f)details[z,x]=0;
            data.SetDetailLayer(0,0,layer,details);
        }
        terrain.Flush();AssetDatabase.SaveAssets();float min=1;int samples=0;
        foreach(var route in Routes)for(int i=1;i<route.Length;i++)for(int n=0;n<=10;n++)
        {
            var p=Vector2.Lerp(route[i-1],route[i],n/10f);var value=data.GetAlphamaps(Mathf.Clamp((int)(p.x/Size*r),0,r-1),Mathf.Clamp((int)(p.y/Size*r),0,r-1),1,1);
            min=Mathf.Min(min,value[0,0,dirt]);samples++;
        }
        return "Road dirt samples="+samples+"; minimum dirt layer="+min;
    }
}
