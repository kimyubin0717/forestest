using System.Collections.Generic;
using UnityEngine;

public sealed class ForestImpactFeedback : MonoBehaviour
{
    [Header("드래그 연결 — Project의 파편 메시와 재질")]
    [Tooltip("Assets/Game/Models/Prototypes/LowPolyChip 메시를 넣으세요.")]
    public Mesh debrisMesh;
    [Tooltip("Assets/Game/Materials의 WoodChips, Stone 재질, ImpactSpark, SoilChips를 각 칸에 넣으세요.")]
    public Material woodMaterial, stoneMaterial, sparkMaterial, soilMaterial;
    [Header("효과 조정")]
    public float soundVolume = .25f;
    public int particleCount = 12;
    public int EmissionCount { get; private set; }
    private sealed class Chip { public Transform transform; public Vector3 velocity; public float life, maxLife; public Vector3 scale; }
    private readonly List<Chip> chips = new List<Chip>();
    private AudioSource audioSource;
    private AudioClip woodSound, stoneSound;
    private void Awake()
    {
        var speaker=new GameObject("Impact Audio");speaker.transform.SetParent(transform,false);
        audioSource=speaker.AddComponent<AudioSource>();audioSource.spatialBlend=.7f;audioSource.minDistance=1;audioSource.maxDistance=12;
        woodSound=MakeSound(false);stoneSound=MakeSound(true);
    }
    private AudioClip MakeSound(bool metal)
    {
        const int rate=22050;int count=(int)(rate*(metal?.22f:.13f));var samples=new float[count];
        var rng=new System.Random(metal?13:7);float previous=0;
        for(int i=0;i<count;i++)
        {
            float time=(float)i/rate;float envelope=Mathf.Exp(-time*(metal?24:42));
            previous=Mathf.Lerp(previous,(float)rng.NextDouble()*2-1,.35f);
            samples[i]=(previous*.35f+Mathf.Sin(time*Mathf.PI*2*(metal?920:115))*.45f)*envelope;
        }
        var clip=AudioClip.Create(metal?"Procedural stone strike":"Procedural wood strike",count,1,rate,false);
        clip.SetData(samples,0);return clip;
    }
    public void Emit(Vector3 point,Vector3 normal,ForestWorkTree.WorkKind kind,bool valid)
    {
        EmissionCount++;
        // 파티클 이펙트: 벌목 톱밥·낙엽, 채굴 돌가루·불꽃, 흙 먼지 (ForestWorkEffects)
        ForestWorkEffects.Play(kind==ForestWorkTree.WorkKind.Ore?ForestWorkEffects.Effect.Ore:(kind==ForestWorkTree.WorkKind.Soil||kind==ForestWorkTree.WorkKind.Digging)?ForestWorkEffects.Effect.Soil:ForestWorkEffects.Effect.Wood,point,normal,valid?1f:.4f);
        Material material=kind==ForestWorkTree.WorkKind.Ore?stoneMaterial:(kind==ForestWorkTree.WorkKind.Soil||kind==ForestWorkTree.WorkKind.Digging)?soilMaterial:woodMaterial;
        int count=valid?particleCount:Mathf.Max(3,particleCount/3);
        for(int i=0;i<count;i++)
        {
            if(chips.Count>=80)break;
            var obj=new GameObject(kind==ForestWorkTree.WorkKind.Ore?"Stone fragment":"Work fragment");
            obj.transform.SetParent(transform);obj.transform.position=point+normal*.035f;
            obj.transform.rotation=Random.rotation;
            obj.AddComponent<MeshFilter>().sharedMesh=debrisMesh;
            obj.AddComponent<MeshRenderer>().sharedMaterial=kind==ForestWorkTree.WorkKind.Ore&&i%3==0?sparkMaterial:material;
            float size=Random.Range(.025f,.065f);var scale=new Vector3(size,size*(kind==ForestWorkTree.WorkKind.Tree?2:.8f),size*.55f);
            obj.transform.localScale=scale;
            chips.Add(new Chip {transform=obj.transform,velocity=normal*Random.Range(.5f,1.8f)+Random.insideUnitSphere*1.2f+Vector3.up*.7f,life=.55f,maxLife=.55f,scale=scale});
        }
        var sound=kind==ForestWorkTree.WorkKind.Ore?ForestSoundId.PickaxeHit:kind==ForestWorkTree.WorkKind.Soil?ForestSoundId.Till:kind==ForestWorkTree.WorkKind.Digging?ForestSoundId.SoilDig:ForestSoundId.AxeHit;
        if(ForestSounds.Play(sound,point,valid?1f:.6f))return;
        if(audioSource!=null)
        {
            audioSource.transform.position=point;audioSource.pitch=Random.Range(.92f,1.08f);
            ForestAudioSettings.PlayEffect(audioSource,kind==ForestWorkTree.WorkKind.Ore?stoneSound:woodSound,valid?soundVolume:soundVolume*.6f);
        }
    }
    /// <summary>Voxel digging: low thud for soil, bright strike for ore (dust comes from ForestWorkEffects).</summary>
    public void EmitDig(Vector3 point, bool ore, bool valid, bool silent = false)
    {
        EmissionCount++;
        if (silent) return;   // powered drills have their own loop / blast sound
        if (ForestSounds.Play(ore ? ForestSoundId.PickaxeHit : ForestSoundId.SoilDig, point, valid ? 1f : .6f)) return;
        if (audioSource == null) return;
        audioSource.transform.position = point; audioSource.pitch = ore ? Random.Range(.95f, 1.05f) : Random.Range(.6f, .7f);
        ForestAudioSettings.PlayEffect(audioSource, ore ? stoneSound : woodSound, valid ? soundVolume : soundVolume * .6f);
    }
    public void EmitPunch(Vector3 point)
    {
        EmissionCount++;
        if (ForestSounds.Play(ForestSoundId.PunchImpact, point)) return;
        if (audioSource == null) return;
        audioSource.transform.position = point; audioSource.pitch = .7f;
        ForestAudioSettings.PlayEffect(audioSource, woodSound, soundVolume * .55f);
    }

    private void Update()
    {
        for(int i=chips.Count-1;i>=0;i--)
        {
            var chip=chips[i];chip.life-=Time.deltaTime;
            if(chip.life<=0){Destroy(chip.transform.gameObject);chips.RemoveAt(i);continue;}
            chip.velocity+=Vector3.down*5f*Time.deltaTime;
            chip.transform.position+=chip.velocity*Time.deltaTime;
            chip.transform.Rotate(new Vector3(125,210,75)*Time.deltaTime);
            chip.transform.localScale=chip.scale*Mathf.Clamp01(chip.life/chip.maxLife*2f);
        }
    }
    private void OnDestroy(){if(woodSound!=null)Destroy(woodSound);if(stoneSound!=null)Destroy(stoneSound);}
}
