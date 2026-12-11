using UnityEngine;

/// <summary>
/// 벌목·채굴·농사 작업 파티클. 코드로 만든 파티클 시스템 몇 개를 재사용해 위치·속도를 바꿔 Emit한다(오브젝트 생성 없음).
/// 렌더링은 빌드에 포함된 Forest/WorldSignText(정점 색 × 텍스처 알파, 깊이 검사) 셰이더와 코드로 만든 텍스처를 쓴다.
/// 잎 색은 계절을 따른다(봄 연두, 여름 초록, 가을 단풍, 겨울 눈송이).
/// </summary>
public sealed class ForestWorkEffects : MonoBehaviour
{
    public enum Effect { Wood, Ore, Soil, Till, Plant, Water, Harvest, WetPlot }

    private static ForestWorkEffects instance;
    private ParticleSystem puff, spark, leaf, drop, twinkle, woodChips, stoneChips, soilChips;
    private Texture2D softTex, leafTex, starTex;
    private int season;
    public int PlayCount { get; private set; }

    public static ForestWorkEffects Instance
    {
        get
        {
            if (instance == null)
            {
                var go = new GameObject("Forest Work Effects");
                instance = go.AddComponent<ForestWorkEffects>();
            }
            return instance;
        }
    }

    /// <summary>현재 계절(0 봄 ~ 3 겨울). 세션의 시계가 있으면 그 값을 쓴다.</summary>
    public static void SetSeason(int s) { Instance.season = Mathf.Clamp(s, 0, 3); }

    public static void Play(Effect effect, Vector3 point, Vector3 normal, float strength = 1f)
    {
        // 편집 모드 테스트·에디터 도구에서 호출돼도 씬에 오브젝트를 남기지 않는다.
        if (!Application.isPlaying) return;
        var fx = Instance;
        if (fx.puff == null) fx.Build();
        if (normal.sqrMagnitude < .01f) normal = Vector3.up;
        normal.Normalize();
        fx.PlayCount++;
        strength = Mathf.Clamp(strength, .3f, 2f);
        switch (effect)
        {
            case Effect.Wood:
                fx.Puff(point, normal, new Color(.86f, .74f, .55f, .75f), (int)(8 * strength), .26f, .5f);
                fx.Chips(fx.woodChips, point, normal, new Color(.65f, .38f, .17f, 1f), (int)(7 * strength), .085f);
                fx.Leaves(point + Vector3.up * Random.Range(1.6f, 2.6f), (int)(5 * strength));
                break;
            case Effect.Ore:
                fx.Puff(point, normal, new Color(.72f, .70f, .66f, .8f), (int)(9 * strength), .3f, .6f);
                fx.Chips(fx.stoneChips, point, normal, new Color(.55f, .58f, .61f, 1f), (int)(7 * strength), .065f);
                fx.Sparks(point, normal, (int)(9 * strength));
                break;
            case Effect.Soil:
                fx.Puff(point, normal, new Color(.55f, .40f, .27f, .8f), (int)(9 * strength), .28f, .55f);
                fx.Chips(fx.soilChips, point, normal, new Color(.42f, .26f, .13f, 1f), (int)(6 * strength), .045f);
                break;
            case Effect.Till:
                fx.Puff(point, Vector3.up, new Color(.52f, .37f, .24f, .8f), 12, .34f, .75f);
                fx.Chips(fx.soilChips, point, normal, new Color(.42f, .26f, .13f, 1f), 6, .045f);
                break;
            case Effect.Plant:
                fx.Puff(point, Vector3.up, new Color(.55f, .40f, .27f, .5f), 5, .15f, .4f);
                fx.Twinkles(point + Vector3.up * .15f, 4, new Color(.72f, .9f, .48f, 1f));
                break;
            case Effect.WetPlot:
                fx.Twinkles(point + Vector3.up * .35f, 9, new Color(.45f, .8f, 1f, 1f));
                break;
            case Effect.Water:
                fx.Drops(point + Vector3.up * .05f, 22);
                fx.Twinkles(point + Vector3.up * .35f, 12, new Color(.5f, .85f, 1f, 1f));
                fx.Puff(point, Vector3.up, new Color(.78f, .9f, 1f, .35f), 5, .2f, .5f);
                break;
            case Effect.Harvest:
                fx.Twinkles(point + Vector3.up * .3f, 10, new Color(1f, .9f, .45f, 1f));
                fx.Leaves(point + Vector3.up * .4f, 6, true);
                break;
        }
    }

    public static void PlayWateredPlot(Collider plot, bool initial)
    {
        if(!Application.isPlaying||plot==null)return;
        var fx=Instance;if(fx.puff==null)fx.Build();fx.PlayCount++;
        var box=plot as BoxCollider;int side=initial?4:3;
        for(int z=0;z<side;z++)for(int x=0;x<side;x++)
        {
            var offset=new Vector3((x/(side-1f)-.5f)*.9f,0,(z/(side-1f)-.5f)*.9f);
            Vector3 point=box!=null?box.transform.TransformPoint(box.center+Vector3.Scale(box.size,offset)):plot.bounds.center+Vector3.Scale(plot.bounds.size,offset);
            point.y=plot.bounds.max.y+.08f;
            if(initial)fx.Drops(point,3);
            fx.Twinkles(point+Vector3.up*.25f,initial?2:1,new Color(.5f,.85f,1f,1f));
        }
    }
    public static void PlayDroneSpray(Vector3 nozzle)
    {
        if (!Application.isPlaying) return;
        var fx = Instance;
        if (fx.drop == null) fx.Build();
        fx.Drops(nozzle, 36);
    }

    private ForestGameSession game;
    private void Update()
    {
        if (game == null) game = FindFirstObjectByType<ForestGameSession>();
        if (game != null && game.clock != null && game.clock.seasons != null) season = Mathf.Clamp(game.clock.seasons.CurrentSeason, 0, 3);
    }

    // ---- emitters -------------------------------------------------------------------------
    private void Puff(Vector3 p, Vector3 n, Color c, int count, float size, float life)
    {
        var e = new ParticleSystem.EmitParams();
        for (int i = 0; i < count; i++)
        {
            e.position = p + n * .05f + Random.insideUnitSphere * .08f;
            e.velocity = (n * Random.Range(.4f, 1.1f) + Random.insideUnitSphere * .45f + Vector3.up * .25f);
            e.startSize = size * Random.Range(.7f, 1.4f);
            e.startLifetime = life * Random.Range(.8f, 1.3f);
            e.startColor = c;
            e.rotation = Random.Range(0, 360);
            puff.Emit(e, 1);
        }
    }
    private void Chips(ParticleSystem system, Vector3 point, Vector3 normal, Color color, int count, float size)
    {
        if (system == null) return;
        var emit = new ParticleSystem.EmitParams();
        for (int i = 0; i < count; i++)
        {
            emit.position = point + normal * .045f + Random.insideUnitSphere * .025f;
            emit.velocity = normal * Random.Range(.7f, 1.5f) + Random.insideUnitSphere * .7f + Vector3.up * .65f;
            emit.startSize = size * Random.Range(.7f, 1.3f);
            emit.startLifetime = Random.Range(.3f, .55f);
            emit.startColor = Color.Lerp(color * .72f, color, Random.value);
            system.Emit(emit, 1);
        }
    }
    private ParticleSystem MeshSystem(string name, string resource)
    {
        var prefab = Resources.Load<GameObject>(resource);
        var filter = prefab != null ? prefab.GetComponentInChildren<MeshFilter>() : null;
        if (filter == null || filter.sharedMesh == null) return null;
        var system = MakeSystem(name, Texture2D.whiteTexture, 96, 1f, ParticleSystemRenderMode.Mesh, grow: .35f);
        system.GetComponent<ParticleSystemRenderer>().mesh = filter.sharedMesh;
        var main = system.main; main.startRotation3D = true;
        main.startRotationX = main.startRotationY = main.startRotationZ = new ParticleSystem.MinMaxCurve(0, Mathf.PI * 2);
        var rotation = system.rotationOverLifetime; rotation.enabled = true; rotation.separateAxes = true;
        rotation.x = new ParticleSystem.MinMaxCurve(-4f, 4f); rotation.y = new ParticleSystem.MinMaxCurve(-6f, 6f); rotation.z = new ParticleSystem.MinMaxCurve(-3f, 3f);
        return system;
    }
    private void Sparks(Vector3 p, Vector3 n, int count)
    {
        var e = new ParticleSystem.EmitParams();
        for (int i = 0; i < count; i++)
        {
            e.position = p + n * .03f;
            e.velocity = (n * Random.Range(1.5f, 3.5f) + Random.insideUnitSphere * 2.2f + Vector3.up * .8f);
            e.startSize = Random.Range(.04f, .07f);
            e.startLifetime = Random.Range(.18f, .38f);
            e.startColor = Color.Lerp(new Color(1f, .95f, .6f, 1f), new Color(1f, .62f, .2f, 1f), Random.value);
            spark.Emit(e, 1);
        }
    }
    private void Leaves(Vector3 p, int count, bool pop = false)
    {
        var e = new ParticleSystem.EmitParams();
        for (int i = 0; i < count; i++)
        {
            e.position = p + new Vector3(Random.Range(-1f, 1f), Random.Range(-.3f, .3f), Random.Range(-1f, 1f)) * (pop ? .25f : 1.1f);
            e.velocity = pop ? Random.insideUnitSphere * .9f + Vector3.up * 1.6f : new Vector3(Random.Range(-.3f, .3f), Random.Range(-.2f, .1f), Random.Range(-.3f, .3f));
            e.startSize = Random.Range(.13f, .2f);
            e.startLifetime = pop ? Random.Range(.8f, 1.1f) : Random.Range(1.6f, 2.4f);
            e.startColor = LeafColor();
            e.rotation3D = new Vector3(Random.Range(0, 360), Random.Range(0, 360), Random.Range(0, 360));
            e.angularVelocity3D = new Vector3(Random.Range(-220, 220), Random.Range(-220, 220), Random.Range(-220, 220));
            leaf.Emit(e, 1);
        }
    }
    private void Drops(Vector3 p, int count)
    {
        var e = new ParticleSystem.EmitParams();
        for (int i = 0; i < count; i++)
        {
            var r = Random.insideUnitCircle * .35f;
            e.position = p + new Vector3(r.x, 0, r.y);
            e.velocity = new Vector3(r.x * 2.2f, Random.Range(1.4f, 2.6f), r.y * 2.2f);
            e.startSize = Random.Range(.05f, .08f);
            e.startLifetime = Random.Range(.35f, .6f);
            e.startColor = new Color(.72f, .88f, 1f, .9f);
            drop.Emit(e, 1);
        }
    }
    private void Twinkles(Vector3 p, int count, Color c)
    {
        var e = new ParticleSystem.EmitParams();
        for (int i = 0; i < count; i++)
        {
            e.position = p + Random.insideUnitSphere * .35f;
            e.velocity = Vector3.up * Random.Range(.25f, .7f) + Random.insideUnitSphere * .2f;
            e.startSize = Random.Range(.12f, .2f);
            e.startLifetime = Random.Range(.6f, 1f);
            e.startColor = c;
            e.rotation = Random.Range(0, 90);
            twinkle.Emit(e, 1);
        }
    }
    private Color LeafColor()
    {
        switch (season)
        {
            case 1: return Color.Lerp(new Color(.18f, .48f, .2f), new Color(.3f, .6f, .24f), Random.value);
            case 2: return Color.Lerp(new Color(.86f, .42f, .14f), new Color(.93f, .7f, .2f), Random.value);
            case 3: return new Color(.95f, .97f, 1f, .95f);
            default: return Color.Lerp(new Color(.5f, .78f, .3f), new Color(.95f, .72f, .78f), Random.value < .3f ? 1f : Random.value * .2f);
        }
    }

    // ---- construction -----------------------------------------------------------------------
    private void Build()
    {
        softTex = MakeTexture(64, (u, v) => { float d = Mathf.Sqrt(u * u + v * v); return Mathf.Clamp01(1 - d) * Mathf.Clamp01(1 - d) ; });
        leafTex = MakeTexture(32, (u, v) => { float w = .55f * (1 - v * v); return Mathf.Clamp01((w - Mathf.Abs(u)) * 14f) * (v < .98f ? 1 : 0); });
        starTex = MakeTexture(32, (u, v) => { float a = Mathf.Abs(u), b = Mathf.Abs(v); float s = Mathf.Clamp01(1 - (a * b * 18 + Mathf.Sqrt(a * a + b * b) * .9f)); return s * s; });
        puff = MakeSystem("Work dust", softTex, 160, -.05f, ParticleSystemRenderMode.Billboard, grow: 2.2f, fadeIn: true);
        spark = MakeSystem("Work sparks", softTex, 120, 1.2f, ParticleSystemRenderMode.Stretch, grow: .6f);
        leaf = MakeSystem("Work leaves", leafTex, 120, .12f, ParticleSystemRenderMode.Billboard, grow: 1f, drag: 1.6f, rotate3D: true);
        drop = MakeSystem("Work water", softTex, 120, 1.4f, ParticleSystemRenderMode.Stretch, grow: .8f);
        twinkle = MakeSystem("Work sparkle", starTex, 80, -.02f, ParticleSystemRenderMode.Billboard, grow: 1f, pulse: true);
        woodChips = MeshSystem("Impact wood shards", "Effects/ImpactWoodShard");
        stoneChips = MeshSystem("Impact stone chips", "Effects/ImpactStoneChip");
        soilChips = MeshSystem("Impact soil clods", "Effects/ImpactStoneChip");
    }

    private ParticleSystem MakeSystem(string name, Texture2D tex, int max, float gravity, ParticleSystemRenderMode mode,
        float grow = 1f, float drag = 0f, bool fadeIn = false, bool rotate3D = false, bool pulse = false)
    {
        var go = new GameObject(name); go.transform.SetParent(transform, false);
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.playOnAwake = false; main.loop = true; main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate; main.maxParticles = max; main.duration = 1;
        main.simulationSpace = ParticleSystemSimulationSpace.World; main.gravityModifier = gravity;
        main.startRotation3D = rotate3D;
        var emission = ps.emission; emission.enabled = false;
        var shape = ps.shape; shape.enabled = false;
        var sol = ps.sizeOverLifetime; sol.enabled = true;
        sol.size = pulse ? new ParticleSystem.MinMaxCurve(1, new AnimationCurve(new Keyframe(0, .2f), new Keyframe(.25f, 1.15f), new Keyframe(.6f, .7f), new Keyframe(1, 0)))
                         : new ParticleSystem.MinMaxCurve(1, new AnimationCurve(new Keyframe(0, fadeIn ? .5f : 1f), new Keyframe(1, grow)));
        var col = ps.colorOverLifetime; col.enabled = true;
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                  fadeIn ? new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, .15f), new GradientAlphaKey(0, 1) }
                         : new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(1, .7f), new GradientAlphaKey(0, 1) });
        col.color = g;
        if (drag > 0) { var lim = ps.limitVelocityOverLifetime; lim.enabled = true; lim.drag = drag; lim.limit = 100; }
        if (rotate3D) { var noise = ps.noise; noise.enabled = true; noise.strength = .6f; noise.frequency = .8f; noise.scrollSpeed = .4f; }
        var r = go.GetComponent<ParticleSystemRenderer>();
        r.renderMode = mode;
        if (mode == ParticleSystemRenderMode.Stretch) { r.velocityScale = .06f; r.lengthScale = 1.2f; }
        r.alignment = rotate3D ? ParticleSystemRenderSpace.Local : ParticleSystemRenderSpace.View;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
        var shader = Shader.Find("Forest/WorldSignText");
        if (shader != null) r.sharedMaterial = new Material(shader) { name = name + " material", mainTexture = tex, hideFlags = HideFlags.DontSave };
        ps.Play();
        return ps;
    }

    private static Texture2D MakeTexture(int size, System.Func<float, float, float> alpha)
    {
        var t = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
        var px = new Color[size * size];
        for (int y = 0; y < size; y++) for (int x = 0; x < size; x++)
        {
            float u = (x + .5f) / size * 2 - 1, v = (y + .5f) / size * 2 - 1;
            px[y * size + x] = new Color(1, 1, 1, Mathf.Clamp01(alpha(u, v)));
        }
        t.SetPixels(px); t.Apply();
        return t;
    }

    private void OnDestroy()
    {
        if (instance == this) instance = null;
        foreach (var renderer in GetComponentsInChildren<ParticleSystemRenderer>())
            if (renderer.sharedMaterial != null) Destroy(renderer.sharedMaterial);
        foreach (var t in new[] { softTex, leafTex, starTex }) if (t != null) Destroy(t);
    }
}
