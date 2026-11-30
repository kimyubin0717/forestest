#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class ForestVoxelTraversalTests
{
    private static Type T(string name)=>Type.GetType(name+", Assembly-CSharp",true);
    [UnityTest]public IEnumerator ScatteredFloorPocketsPermitRoundTripWithoutPassingSolidWalls()
    {
        var scene=SceneManager.CreateScene("Scattered excavation traversal "+Guid.NewGuid().ToString("N"));var meshes=new List<Mesh>();AsyncOperation unload=null;
        try
        {
            var openings=new List<Vector4>();for(float x=1.5f;x<=14.5f;x+=.5f)openings.Add(new Vector4(x,6,8,1.35f));
            var field=Activator.CreateInstance(T("ForestVoxelField"),new object[]{42,new Vector3Int(32,24,32),.5f,openings.ToArray()});
            var carve=field.GetType().GetMethod("Carve");for(int i=0;i<7;i++)carve.Invoke(field,new object[]{new Vector3(3.2f+i*1.5f,4.55f,8+(i%2==0?.15f:-.15f)),.85f,8,float.NegativeInfinity});
            var offset=new Vector3(4000,0,4000);
            for(int z=0;z<4;z++)for(int y=0;y<3;y++)for(int x=0;x<4;x++)
            {
                var mesh=(Mesh)T("ForestVoxelMesher").GetMethod("Build").Invoke(null,new object[]{field,new Vector3Int(x,y,z),8});meshes.Add(mesh);if(mesh.vertexCount==0)continue;
                var go=new GameObject("Excavated test chunk");SceneManager.MoveGameObjectToScene(go,scene);go.transform.position=offset;go.AddComponent<MeshCollider>().sharedMesh=mesh;go.AddComponent(T("ForestVoxelChunk"));
            }
            var probe=new GameObject("Actual player controller");SceneManager.MoveGameObjectToScene(probe,scene);probe.layer=2;
            var cc=probe.AddComponent<CharacterController>();cc.height=1.8f;cc.radius=.28f;cc.center=Vector3.up*.9f;cc.skinWidth=.025f;cc.slopeLimit=45;cc.stepOffset=.3f;
            var player=(Behaviour)probe.AddComponent(T("ForestPlayerController"));player.enabled=false;
            var traverse=player.GetType().GetMethod("UpdateGroundTraversal",BindingFlags.Instance|BindingFlags.NonPublic);
            probe.transform.position=offset+new Vector3(2.2f,4.9f,8);Physics.SyncTransforms();
            for(int i=0;i<220;i++){traverse.Invoke(player,null);cc.Move(new Vector3(.055f,-.04f,0));}
            Assert.That(probe.transform.position.x-offset.x,Is.GreaterThan(13),"Sparse pockets trap the player moving forward");
            for(int i=0;i<220;i++){traverse.Invoke(player,null);cc.Move(new Vector3(-.055f,-.04f,0));}
            Assert.That(probe.transform.position.x-offset.x,Is.LessThan(3),"Sparse pockets trap the player returning");
            Assert.That(probe.transform.position.y,Is.GreaterThan(3.5f),"Player fell through the ground");
            for(int i=0;i<300;i++){traverse.Invoke(player,null);cc.Move(new Vector3(-.055f,-.04f,0));}
            Assert.That(probe.transform.position.x-offset.x,Is.GreaterThan(.2f),"Traversal assistance must not pass through the finite solid wall");
            var floor=GameObject.CreatePrimitive(PrimitiveType.Cube);SceneManager.MoveGameObjectToScene(floor,scene);floor.transform.position=offset+new Vector3(24,3,8);floor.transform.localScale=new Vector3(5,1,5);
            cc.enabled=false;probe.transform.position=offset+new Vector3(24,3.6f,8);cc.enabled=true;Physics.SyncTransforms();traverse.Invoke(player,null);
            Assert.That(cc.stepOffset,Is.EqualTo(.3f));Assert.That(cc.slopeLimit,Is.EqualTo(45),"Village traversal settings must be restored");
            yield return null;
        }
        finally{foreach(var mesh in meshes)UnityEngine.Object.Destroy(mesh);unload=SceneManager.UnloadSceneAsync(scene);}
        yield return unload;
    }

    [UnityTest]public IEnumerator ThinResidualWallsKeepFrontFacingRenderAndCollisionTriangles()
    {
        var scene=SceneManager.CreateScene("Thin excavated walls "+Guid.NewGuid().ToString("N"));var meshes=new List<Mesh>();AsyncOperation unload=null;
        try
        {
            var field=Activator.CreateInstance(T("ForestVoxelField"),new object[]{42,new Vector3Int(16,16,16),.5f,null});
            for(int z=0;z<4;z++)for(int y=0;y<3;y++)for(int x=0;x<4;x++)field.GetType().GetMethod("Carve").Invoke(field,new object[]{new Vector3(1.3f+x*1.4f,1.5f+y*1.4f,1.3f+z*1.4f),.65f,8,float.NegativeInfinity});
            int fixedMisses=0,oldMisses=0,affectedCount=0;
            foreach(bool previousWinding in new[]{false,true})
            {
                var offset=new Vector3(5000,0,previousWinding?5040:5000);var rays=new List<Ray>();
                for(int z=0;z<2;z++)for(int y=0;y<2;y++)for(int x=0;x<2;x++)
                {
                    var mesh=(Mesh)T("ForestVoxelMesher").GetMethod("Build").Invoke(null,new object[]{field,new Vector3Int(x,y,z),8});meshes.Add(mesh);if(mesh.vertexCount==0)continue;
                    var vs=mesh.vertices;var ns=mesh.normals;
                    for(int sub=0;sub<mesh.subMeshCount;sub++)
                    {
                        var ts=mesh.GetTriangles(sub);
                        for(int i=0;i<ts.Length;i+=3)
                        {
                            var normal=Vector3.Cross(vs[ts[i+1]]-vs[ts[i]],vs[ts[i+2]]-vs[ts[i]]);
                            if(Vector3.Dot(normal,ns[ts[i]]+ns[ts[i+1]]+ns[ts[i+2]])>=0)continue;
                            normal.Normalize();var center=(vs[ts[i]]+vs[ts[i+1]]+vs[ts[i+2]])/3;rays.Add(new Ray(offset+center+normal*.01f,-normal));
                            if(previousWinding){int tmp=ts[i+1];ts[i+1]=ts[i+2];ts[i+2]=tmp;}
                        }
                        mesh.SetTriangles(ts,sub);
                    }
                    var go=new GameObject("Thin wall collision");SceneManager.MoveGameObjectToScene(go,scene);go.transform.position=offset;go.AddComponent<MeshCollider>().sharedMesh=mesh;
                }
                Physics.SyncTransforms();int misses=0;foreach(var ray in rays)if(!Physics.Raycast(ray,.025f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))misses++;
                if(previousWinding)oldMisses=misses;else{fixedMisses=misses;affectedCount=rays.Count;}
            }
            Assert.That(affectedCount,Is.GreaterThan(0),"The sparse-cut fixture must exercise thin-wall normal reversals");
            Assert.That(oldMisses,Is.GreaterThan(0),"The previous winding rule must reproduce missing front-face collision");
            Assert.That(fixedMisses,Is.Zero,"Every thin wall must collide from its empty-space side");
            yield return null;
        }
        finally{foreach(var mesh in meshes)UnityEngine.Object.Destroy(mesh);unload=SceneManager.UnloadSceneAsync(scene);}
        yield return unload;
    }

}
#endif
