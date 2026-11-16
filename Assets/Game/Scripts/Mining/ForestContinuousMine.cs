using System;
using System.Collections.Generic;
using UnityEngine;

// One density volume replaces the authored excavation faces; their legacy IDs remain for old saves.
public sealed class ForestContinuousMine : MonoBehaviour
{
    public ForestSlopedMine mine;
    public ForestVoxelWorld terrain;
    public void HideLegacyGround()
    {
        foreach(var cell in mine.cells)if(cell!=null)
        {if(cell.face!=null)cell.face.SetActive(false);foreach(var collider in cell.GetComponentsInChildren<Collider>(true))collider.enabled=false;}
        foreach(Transform module in mine.transform)
        {
            if(!module.name.StartsWith("SM14_Slope")&&!module.name.StartsWith("MG14_Bend")&&!module.name.StartsWith("MG14_Passing"))continue;
            foreach(var collider in module.GetComponentsInChildren<Collider>(true))collider.enabled=false;
            foreach(var renderer in module.GetComponentsInChildren<Renderer>(true))
                foreach(var material in renderer.sharedMaterials)
                    if(material!=null&&(material.name.Contains("Soil")||material.name.Contains("Earth")||material.name.Contains("Rock")||material.name.Contains("Stone"))){renderer.enabled=false;break;}
        }
    }
    private void OnEnable(){if(mine!=null)HideLegacyGround();}
    public static ForestContinuousMine Ensure(ForestSlopedMine mine)
    {
        var existing=mine.GetComponentInChildren<ForestContinuousMine>(true);if(existing!=null){existing.HideLegacyGround();return existing;}
        var go=new GameObject("Continuous excavatable ground");go.transform.SetParent(mine.transform,false);go.transform.rotation=Quaternion.identity;go.transform.localScale=Vector3.one;
        var controller=go.AddComponent<ForestContinuousMine>();controller.mine=mine;
        var world=go.AddComponent<ForestVoxelWorld>();controller.terrain=world;world.game=mine.game;world.observer=mine.game.player.transform;world.worldId="main-continuous-mine";world.spacing=.5f;world.loadDistance=16;world.depthGated=true;world.surfaceY=mine.entrance.position.y;
        Vector3 min=mine.entrance.position,max=min;foreach(var point in mine.route){min=Vector3.Min(min,point.position);max=Vector3.Max(max,point.position);}
        min-=new Vector3(6,7,6);max+=new Vector3(6,5,6);go.transform.position=min;
        world.cells=Vector3Int.CeilToInt((max-min)/world.spacing);world.cells=Vector3Int.Max(Vector3Int.one*8,Vector3Int.Min(Vector3Int.one*128,world.cells));
        var openings=new List<Vector4>();
        for(float z=min.z-1;z<=mine.entrance.position.z+2;z+=.5f)
        {var p=new Vector3(mine.entrance.position.x,mine.entrance.position.y+1.4f,z)-min;openings.Add(new Vector4(p.x,p.y,p.z,1.65f));}
        if(mine.route.Length>0)
        {
            var center=mine.route[mine.route.Length-1].position+Vector3.up*1.05f-min;
            // Keep the room's ceiling below the T5 boundary so an upper-tier roof cannot be bypassed.
            for(float z=-3;z<=3;z+=.5f)for(float x=-3;x<=3;x+=.5f)openings.Add(new Vector4(center.x+x,center.y,center.z+z,1.2f));
        }
        world.initialAir=openings.ToArray();
        var shader=Shader.Find("Forest/Continuous Ground");if(shader==null)shader=Shader.Find("Universal Render Pipeline/Lit");
        var material=new Material(shader){name="Continuous soil depth gradient"};material.SetColor("_BaseColor",new Color(.52f,.34f,.2f));material.SetColor("_DeepColor",new Color(.11f,.09f,.075f));material.SetFloat("_SurfaceY",world.surfaceY);material.SetFloat("_DepthRange",23);world.soil=world.rock=material;
        var definitions=new List<ForestVoxelOreDefinition>();
        if(mine.game.expedition!=null)for(int i=0;i<mine.game.expedition.mineralModels.Length;i++)
        {
            var d=ScriptableObject.CreateInstance<ForestVoxelOreDefinition>();d.item=(ForestResource)((int)ForestResource.Coal+i);d.oreId=d.item.ToString();d.displayName=ForestResourceInventory.Name(d.item);d.prefab=mine.game.expedition.mineralModels[i];d.probability=.08f;d.depthRange=new Vector2(i<3?1:8,30);d.requiredTier=i<3?2:i<5?3:4;d.salePrice=i<3?80:180;definitions.Add(d);
        }
        world.oreTypes=definitions.ToArray();var anchor=new GameObject("Continuous mine safe return").transform;anchor.SetParent(go.transform);anchor.position=mine.entrance.position-mine.entrance.forward*3+Vector3.up*.15f;anchor.rotation=mine.entrance.rotation;world.returnPoint=anchor;
        controller.HideLegacyGround();return controller;
    }
    public void ImportClearedLegacyRoute(int[] hits)
    {
        for(int i=0;i<hits.Length&&i+1<mine.route.Length;i++)if(hits[i]>=mine.cells[i].requiredHits)
        {
            var a=mine.route[i].position+Vector3.up*1.4f;var b=mine.route[i+1].position+Vector3.up*1.4f;int steps=Mathf.Max(1,Mathf.CeilToInt(Vector3.Distance(a,b)/.5f));
            for(int step=0;step<=steps;step++)terrain.Carve(Vector3.Lerp(a,b,step/(float)steps),1.65f);
            terrain.RetireOresInLegacyTunnel(a,b,1.65f);
        }
        HideLegacyGround();
    }
}
