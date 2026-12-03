using System;
using System.IO;
using System.Linq;
using System.Collections;
using UnityEngine;
using UnityEditor;
using UnityEngine.SceneManagement;

public static class ForestWaterVerification
{
    public const string Folder = "C:/work/forest/Verification/Watering20261202";
    public static string Status { get; private set; } = "idle";
    static void Check(bool pass, string message) { if (!pass) throw new Exception(message); }
    public static string BuildAssets()
    {
        Check(!Application.isPlaying,"Edit mode required");
        Directory.CreateDirectory(Folder);
        Directory.CreateDirectory("Assets/Game/Resources/Tools");
        Directory.CreateDirectory("Assets/Game/Resources/UI/ToolIcons");
        var preview=UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
        var stage=new GameObject("Tool icon preview"); SceneManager.MoveGameObjectToScene(stage,preview);
        try
        {
            var can=new GameObject("WateringCan");can.transform.SetParent(stage.transform);
            var source=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Art/ForestEssentials50/Prefabs/FEP_17_WateringCan.prefab");
            var shape=UnityEngine.Object.Instantiate(source,can.transform);shape.name="Watering can model";
            shape.transform.localRotation=Quaternion.Euler(0,270,0);
            var bounds=BoundsOf(shape);float scale=.58f/Mathf.Max(bounds.size.x,bounds.size.y,bounds.size.z);
            shape.transform.localScale*=scale;bounds=BoundsOf(shape);shape.transform.position-=bounds.center;
            foreach(var c in can.GetComponentsInChildren<Collider>())UnityEngine.Object.DestroyImmediate(c);
            foreach(var t in can.GetComponentsInChildren<Transform>())t.gameObject.layer=2;
            foreach(bool left in new[]{true,false})
            {var anchor=new GameObject(left?"WateringGrip_Left":"WateringGrip_Right");anchor.transform.SetParent(can.transform);anchor.transform.localPosition=new Vector3(left?-.065f:.065f,.22f,.1f);}
            PrefabUtility.SaveAsPrefabAsset(can,"Assets/Game/Resources/Tools/WateringCan.prefab");
            can.SetActive(false);
            var game=UnityEngine.Object.FindFirstObjectByType<ForestGameSession>();
            var camera=new GameObject("Tool portrait camera").AddComponent<Camera>();camera.transform.SetParent(stage.transform);
            camera.enabled=false;camera.scene=preview;camera.orthographic=true;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=Color.clear;camera.nearClipPlane=.01f;camera.farClipPlane=15;camera.cullingMask=1<<30;
            var light=new GameObject("Portrait key").AddComponent<Light>();light.transform.SetParent(stage.transform);light.type=LightType.Directional;light.intensity=2.2f;light.transform.rotation=Quaternion.Euler(35,-35,0);light.cullingMask=1<<30;
            var fill=new GameObject("Portrait fill").AddComponent<Light>();fill.transform.SetParent(stage.transform);fill.type=LightType.Directional;fill.intensity=.9f;fill.transform.rotation=Quaternion.Euler(10,140,0);fill.cullingMask=1<<30;
            for(int i=0;i<ForestPlayerInventory.SlotCount;i++)
            {
                if(i==4)continue;
                var original=i==8?can:game.inventory.toolModels[i];if(original==null)continue;
                var model=UnityEngine.Object.Instantiate(original,stage.transform);model.SetActive(true);model.transform.position=Vector3.zero;model.transform.rotation=Quaternion.identity;
                foreach(var c in model.GetComponentsInChildren<Collider>())UnityEngine.Object.DestroyImmediate(c);
                foreach(var t in model.GetComponentsInChildren<Transform>(true)){t.gameObject.layer=30;t.gameObject.SetActive(true);}
                foreach(var r in model.GetComponentsInChildren<Renderer>())r.enabled=true;
                var b=BoundsOf(model);camera.orthographicSize=Mathf.Max(b.size.y,b.size.x,b.size.z)*.72f;
                camera.transform.position=b.center+new Vector3(1,.65f,-1.8f).normalized*4;camera.transform.LookAt(b.center);
                Capture(camera,"Assets/Game/Resources/UI/ToolIcons/Tool"+i+".png",256,256);
                UnityEngine.Object.DestroyImmediate(model);
            }
        }
        finally {UnityEngine.Object.DestroyImmediate(stage);UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(preview);}
        AssetDatabase.Refresh();
        foreach(string file in Directory.GetFiles("Assets/Game/Resources/UI/ToolIcons","*.png"))
        { var importer=(TextureImporter)AssetImporter.GetAtPath(file);importer.textureType=TextureImporterType.Default;importer.alphaIsTransparency=true;importer.mipmapEnabled=false;importer.maxTextureSize=256;importer.SaveAndReimport(); }
        return "WateringCan prefab and 8 tool portraits saved";
    }
    static Bounds BoundsOf(GameObject go)
    { var renderers=go.GetComponentsInChildren<Renderer>();var b=renderers[0].bounds;foreach(var r in renderers)b.Encapsulate(r.bounds);return b; }
    public static void Capture(Camera camera,string file,int w=960,int h=540)
    {
        var rt=new RenderTexture(w,h,24);var tex=new Texture2D(w,h,TextureFormat.RGBA32,false);var previous=RenderTexture.active;var target=camera.targetTexture;
        try {camera.targetTexture=rt;camera.Render();RenderTexture.active=rt;tex.ReadPixels(new Rect(0,0,w,h),0,0);tex.Apply();File.WriteAllBytes(file,tex.EncodeToPNG());}
        finally {camera.targetTexture=target;RenderTexture.active=previous;UnityEngine.Object.DestroyImmediate(tex);UnityEngine.Object.DestroyImmediate(rt);}
    }
    public static void Start()
    {Check(Application.isPlaying&&Status!="running","Enter Play mode first");Status="running";UnityEngine.Object.FindFirstObjectByType<ForestGameSession>().StartCoroutine(RunSafe());}
    static IEnumerator RunSafe()
    {
        var routine=Run();Exception failure=null;
        while(true){bool next;try{next=routine.MoveNext();}catch(Exception e){failure=e;break;}if(!next)break;yield return routine.Current;}
        (routine as IDisposable)?.Dispose();Status=failure==null?"PASS":failure.ToString();File.WriteAllText(Path.Combine(Folder,"checks.txt"),Status);
    }
    static IEnumerator Run()
    {
        var game=UnityEngine.Object.FindFirstObjectByType<ForestGameSession>();game.EnsureProgress();
        var source=UnityEngine.Object.FindObjectsByType<ForestCropWork>(FindObjectsSortMode.None).First(c=>c.plant!=null&&c.InSeason);
        var copy=UnityEngine.Object.Instantiate(source.gameObject);copy.name="Watering check crop";copy.transform.position=new Vector3(5200,0,5000);
        var floor=GameObject.CreatePrimitive(PrimitiveType.Cube);floor.transform.position=copy.transform.position-Vector3.up*.1f;floor.transform.localScale=new Vector3(20,.2f,20);
        try
        {
            game.Resume();game.view.CaptureCursor();game.inventory.GrantTool(2);
            var q=game.quests.Get("Q002");q.accepted=q.completed=true;game.quests.EnsureWateringReward();
            Check(game.HasTool(8)&&game.inventory.toolModels[8]!=null,"Quest did not grant watering can");
            for(int slot=0;slot<3;slot++){Check(game.inventory.AssignEquipment(slot,8)&&game.inventory.EquipmentTool(slot)==8,"Can assignment failed");Check(game.inventory.CaptureEquipment().Count(id=>id==8)==1,"Duplicate quickslot");}
            game.inventory.StoreTool(8);Check(game.HasTool(8)&&!game.tool.Equipped&&!game.inventory.CaptureEquipment().Contains(8),"Stored can lost ownership/equipped");
            game.inventory.AssignEquipment(0,8);game.inventory.AssignEquipment(2,2);
            var owned=game.inventory.CaptureOwned();var slots=game.inventory.CaptureEquipment();game.inventory.Restore(owned,8,true,slots);Check(game.inventory.CaptureEquipment().SequenceEqual(slots)&&game.tool.Equipped,"Equipment restore failed");
            var rules=copy.GetComponent<ForestCropWork>();var plant=rules.plant;var work=copy.GetComponent<ForestWorkTree>();work.game=game;
            game.player.ResetPosition(copy.transform.position+Vector3.up*.06f,Quaternion.identity);game.view.pitch=70;game.view.ApplyLookDelta(Vector2.zero);Physics.SyncTransforms();
            game.SelectSlot(2);game.view.CaptureCursor();int count=game.resources.Count(plant.item);int amount=work.GetComponent<ForestResourceYield>().amount;
            for(int n=0;n<work.requiredHits+2&&!work.Completed;n++)Check(work.TryHit(90000+n),"Hoe harvest failed");
            Check(game.resources.Count(plant.item)==count+amount,"Harvest reward");
            var box=(BoxCollider)work.workCollider;Check(box.enabled&&box.size.y<.05f&&!plant.Mature,"Empty plot collider");
            Check(!plant.InteractGrowth(game),"Hoe can still plant seeds");
            game.SelectSlot(8);game.view.CaptureCursor();Check(ForestCropPlant.Focused(game)==plant,"Cannot aim empty plot");
            int fx=ForestWorkEffects.Instance.PlayCount;var mouse=UnityEngine.InputSystem.InputSystem.AddDevice<UnityEngine.InputSystem.Mouse>();
            try
            {
                UnityEngine.InputSystem.InputSystem.QueueStateEvent(mouse,new UnityEngine.InputSystem.LowLevel.MouseState().WithButton(UnityEngine.InputSystem.LowLevel.MouseButton.Left));
                UnityEngine.InputSystem.InputSystem.Update();game.tool.interaction.Tick();
                Check(plant.CaptureGrowth().phase==2,"Left click did not water");
            }
            finally {UnityEngine.InputSystem.InputSystem.RemoveDevice(mouse);}Check(ForestWorkEffects.Instance.PlayCount>fx&&game.Notice.Contains("30초"),"No water feedback");
            Check(!plant.InteractGrowth(game)&&Mathf.Abs(plant.RemainingSeconds-30)<.1f,"Repeated watering resets timer");
            plant.AdvanceSeconds(10);var save=JsonUtility.FromJson<ForestFarmProgress.PlotState>(JsonUtility.ToJson(plant.CaptureGrowth()));plant.RestoreGrowth(save);Check(Mathf.Abs(plant.RemainingSeconds-20)<.1f,"Timer save restore");
            game.Pause();float remaining=plant.RemainingSeconds;yield return new WaitForSeconds(.25f);Check(Mathf.Abs(plant.RemainingSeconds-remaining)<.01f,"Timer advanced while paused");
            game.Resume();game.view.CaptureCursor();plant.AdvanceSeconds(remaining-1);Check(!plant.Mature,"Grew before 30 sec");
            yield return new WaitForSeconds(1.2f);Check(plant.Mature&&box.size.y>.1f&&game.quests.Has("grown"),"Real Update timer did not regrow");
            game.SelectSlot(2);game.view.CaptureCursor();count=game.resources.Count(plant.item);
            for(int n=0;n<work.requiredHits+2&&!work.Completed;n++)Check(work.TryHit(91000+n),"Second harvest failed");
            Check(game.resources.Count(plant.item)==count+amount&&box.size.y<.05f&&game.quests.CanComplete("Q003"),"Harvest cycle/quest failed");
            work.TryHit(92000);Check(game.resources.Count(plant.item)==count+amount,"Duplicate harvest reward");
            var offer=ForestScenario.QuestText("Q003").Offer;foreach(string line in offer)game.quests.MarkDialogue(line);
            Check(game.quests.Unheard(offer).Length==0,"Heard offer repeated");var questSave=game.quests.Capture();game.quests.Restore(questSave);Check(game.quests.Unheard(offer).Length==0,"Heard state lost on restore");
            game.quests.Get("Q003").accepted=true;
            Check(ForestCheckpoint.Validate(game.GetComponent<ForestCheckpoint>().Capture("watering-qa")),"Checkpoint capture invalid");
            var npc=UnityEngine.Object.FindObjectsByType<ForestNpc>(FindObjectsSortMode.None).First(n=>ForestVillageStory.AssignedTo("Q003",n));
            Check(ForestVillageStory.Dialogue(game.quests,npc).All(l=>!offer.Contains(l)),"Ready quest repeats offer");
            var talker=new GameObject("Dialogue completion check");talker.transform.position=game.player.transform.position+Vector3.forward;
            try
            {
                var resident=talker.AddComponent<ForestNpc>();resident.displayName=ForestVillageStory.Owner("Q003");
                game.Resume();game.view.CaptureCursor();game.OpenDialogue(resident);Check(game.State==ForestGameSession.ScreenState.Dialogue,"NPC dialogue did not open");
                Check(game.quests.Act("Q003"),"Completion act failed");
                var thanks=game.narrative.Lines;Check(thanks.Length>0&&!thanks.Any(offer.Contains),"Completion replayed old offer");
                while(game.narrative.Active)game.narrative.Next();
                game.view.CaptureCursor();game.OpenDialogue(resident);Check(!game.DialogueLines.Any(offer.Contains)&&!game.DialogueLines.Any(thanks.Contains),"Reopened NPC repeats heard quest lines");
                game.Resume();
            }
            finally {UnityEngine.Object.Destroy(talker);}
            Check(ForestPlayerInventory.ValidEquipment(slots,owned)&&!ForestPlayerInventory.ValidEquipment(new[]{8,8,-1},owned),"Invalid equipment accepted");
            var legacy=owned.Take(8).ToArray();game.inventory.Restore(legacy,2,true);Check(game.HasTool(2),"Legacy eight-tool save migration");game.quests.EnsureWateringReward();Check(game.HasTool(8),"Old completed quest missing can");
            File.WriteAllText(Path.Combine(Folder,"details.txt"),"PASS quest can reward + old save migration; all three quickslots, store, restore; actual hoe harvest, empty collider, can aim/water, feedback, repeat water guard, timer restore/pause/30s regrowth/second harvest exact reward; Q003 goals; dialogue memory save + no old offer; equipment validation");
        }
        finally {UnityEngine.Object.Destroy(copy);UnityEngine.Object.Destroy(floor);game.ReturnToTitle();}
    }
}
