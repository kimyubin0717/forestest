var go=new UnityEngine.GameObject("Quake camera isolation check");var camera=go.AddComponent<UnityEngine.Camera>();
camera.enabled=false;camera.fieldOfView=73;camera.farClipPlane=123;go.transform.position=new UnityEngine.Vector3(11,12,13);go.transform.rotation=UnityEngine.Quaternion.Euler(8,40,0);
try
{
    var film=ForestMineCinematic.Begin(camera);ForestMineCinematic.ShowFilm();ForestMineCinematic.Shake(1f);
    if(film.fieldOfView!=73||film.farClipPlane!=123)throw new System.Exception("Quake changed lens");
    if(ForestAccessibility.ReducedMotion&&UnityEngine.Vector3.Distance(film.transform.position,go.transform.position)>.0001f)throw new System.Exception("Reduced motion shook camera");
    if(!ForestAccessibility.ReducedMotion&&UnityEngine.Vector3.Distance(film.transform.position,go.transform.position)<.0001f)throw new System.Exception("No quake motion");
    ForestMineCinematic.RequestSkip();ForestMineCinematic.Shake(1f);
    if(UnityEngine.Vector3.Distance(film.transform.position,go.transform.position)>.0001f||UnityEngine.Quaternion.Angle(film.transform.rotation,go.transform.rotation)>.01f)throw new System.Exception("Skip did not stop shake");
    ForestMineCinematic.End();
    if(!camera.enabled||ForestMineCinematic.Active)throw new System.Exception("Camera state not restored");
    return "PASS original lens, shake/reduced-motion behavior, skip stops shake, camera restored, effect inactive";
}
finally{ForestMineCinematic.End();UnityEngine.Object.Destroy(go);}
