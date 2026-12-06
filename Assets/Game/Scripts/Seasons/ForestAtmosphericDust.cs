using UnityEngine;

/// <summary>Small sunlit dust around the outdoor player, without per-frame spawning or physics.</summary>
[DisallowMultipleComponent]
public sealed class ForestAtmosphericDust : MonoBehaviour
{
    public ForestWorldClock clock;
    public Material materialTemplate;
    private ParticleSystem particles;
    private Material material;
    private Texture2D texture;
    private float nextRoofCheck;
    private bool underRoof;
    private void Start()
    {
        if(materialTemplate==null){enabled=false;return;}
        particles = gameObject.AddComponent<ParticleSystem>();
        var main = particles.main;
        main.playOnAwake = false; main.loop = true; main.maxParticles = 96;
        main.startLifetime = new ParticleSystem.MinMaxCurve(5f, 9f);
        main.startSpeed = .035f; main.startSize = new ParticleSystem.MinMaxCurve(.012f, .032f);
        main.startColor = new Color(1f, .86f, .62f, .17f);
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        var shape = particles.shape; shape.shapeType = ParticleSystemShapeType.Box; shape.scale = new Vector3(12, 5, 12);
        var emission = particles.emission; emission.rateOverTime = 8;
        var noise = particles.noise; noise.enabled = true; noise.strength = .08f; noise.frequency = .25f; noise.scrollSpeed = .1f;
        var fade = particles.colorOverLifetime; fade.enabled = true;
        var gradient = new Gradient(); gradient.SetKeys(new[] {new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},new[] {new GradientAlphaKey(0,0),new GradientAlphaKey(1,.2f),new GradientAlphaKey(1,.7f),new GradientAlphaKey(0,1)});fade.color = gradient;
        texture = new Texture2D(16,16,TextureFormat.RGBA32,false); texture.wrapMode=TextureWrapMode.Clamp;
        for(int y=0;y<16;y++) for(int x=0;x<16;x++) {float r=new Vector2((x-7.5f)/7.5f,(y-7.5f)/7.5f).magnitude;texture.SetPixel(x,y,new Color(1,1,1,Mathf.Pow(Mathf.Clamp01(1-r),2)));}
        texture.Apply(false,true);
        material = new Material(materialTemplate);
        material.SetTexture("_BaseMap",texture); material.SetFloat("_Surface",1);material.SetFloat("_Blend",0);material.SetFloat("_SrcBlend",5);material.SetFloat("_DstBlend",10);material.SetFloat("_ZWrite",0);material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");material.renderQueue=3000;
        var renderer = particles.GetComponent<ParticleSystemRenderer>(); renderer.sharedMaterial=material;
        renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;renderer.receiveShadows=false;
        particles.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
    }
    private void LateUpdate()
    {
        if(particles==null||clock==null)return;
        var camera=Camera.main;
        if(camera!=null&&Time.unscaledTime>=nextRoofCheck)
        { nextRoofCheck=Time.unscaledTime+1f; underRoof=Physics.Raycast(camera.transform.position,Vector3.up,5f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore); }
        bool visible=!underRoof&&camera!=null&&camera.transform.position.y>.6f&&!clock.IsNight&&clock.game!=null&&clock.game.IsPlaying;
        if(visible){transform.position=camera.transform.position+Vector3.up; if(!particles.isPlaying)particles.Play();}
        else if(particles.isPlaying||particles.particleCount>0)particles.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        var main=particles.main; main.simulationSpeed=clock.game!=null&&clock.game.IsPlaying?1:0;
    }
    private void OnDestroy(){if(material!=null)Destroy(material);if(texture!=null)Destroy(texture);}
}

