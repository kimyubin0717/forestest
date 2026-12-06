var source=UnityEngine.Object.FindObjectsByType<ForestCropWork>(UnityEngine.FindObjectsSortMode.None).First(c=>c.plant!=null&&c.InSeason);
var scene=UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
try
{
    var copy=UnityEngine.Object.Instantiate(source.gameObject);UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(copy,scene);copy.transform.position=new UnityEngine.Vector3(1000,1000,1000);
    foreach(var b in copy.GetComponentsInChildren<UnityEngine.MonoBehaviour>(true))b.enabled=false;
    var crop=copy.GetComponent<ForestCropWork>();var work=copy.GetComponent<ForestWorkTree>();var plant=crop.plant;
    var floor=UnityEngine.GameObject.CreatePrimitive(UnityEngine.PrimitiveType.Cube);UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(floor,scene);floor.transform.position=copy.transform.position-UnityEngine.Vector3.up*.1f;floor.transform.localScale=new UnityEngine.Vector3(20,.2f,20);
    var person=new UnityEngine.GameObject("crop traversal capsule");UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(person,scene);var cc=person.AddComponent<UnityEngine.CharacterController>();cc.height=1.8f;cc.radius=.28f;cc.center=UnityEngine.Vector3.up*.9f;cc.stepOffset=.3f;cc.skinWidth=.03f;cc.minMoveDistance=0;
    var lines=new System.Collections.Generic.List<string>();
    foreach(int phase in new[]{0,1,2,3})
    {
        plant.RestoreGrowth(new ForestFarmProgress.PlotState{phase=phase,lastDay=work.game.clock.Day});crop.RefreshSeason();
        cc.enabled=false;person.transform.position=copy.transform.position+UnityEngine.Vector3.left*5;cc.enabled=true;UnityEngine.Physics.SyncTransforms();
        for(int i=0;i<100;i++)cc.Move(new UnityEngine.Vector3(.1f,-.05f,0));
        float reached=person.transform.position.x-copy.transform.position.x;
        UnityEngine.RaycastHit hit;bool target=work.workCollider.Raycast(new UnityEngine.Ray(copy.transform.position+UnityEngine.Vector3.up*3,UnityEngine.Vector3.down),out hit,4);
        lines.Add("phase="+phase+" reachedX="+reached.ToString("F2")+" rayTarget="+target+" collider="+work.workCollider.bounds.size);
    }
    return string.Join("\n",lines);
}
finally{UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(scene);}
