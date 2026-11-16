using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class ForestVoxelWorld : MonoBehaviour
{
    [Serializable] public sealed class DensityChange { public int key; public float density; }
    [Serializable] public sealed class OreState { public int id,hits,remaining; public Vector3 position; }
    [Serializable] public sealed class State
    {
        public int generator=1,seed;public string worldId,configuration;
        public DensityChange[] density; public OreState[] ores;
    }
    private sealed class Ore
    {
        public int id,hits,remaining;public Vector3 position;public float scale,yaw;public ForestVoxelOreDefinition definition;
        public ForestVoxelOre instance;
    }
    public bool depthGated;public float surfaceY;public Vector4[] initialAir=new Vector4[0];
    private float minimumEditY=float.NegativeInfinity;
    [Serializable] private sealed class GenerationKey{public bool gated;public float surface;public Vector4[] air;}
    public string worldId="mining-test";
    public int seed=73151, chunkSize=8;
    public Vector3Int cells=new Vector3Int(32,24,32);
    public float spacing=.5f, loadDistance=24;
    public Material soil,rock;
    public ForestVoxelOreDefinition[] oreTypes=new ForestVoxelOreDefinition[0];
    public ForestGameSession game;
    public Transform observer;
    public Transform returnPoint;
    public ForestVoxelField Field { get; private set; }
    public int RebuildCount { get; private set; }
    public double LastEditMilliseconds { get; private set; }
    private readonly Dictionary<Vector3Int,GameObject> chunks=new Dictionary<Vector3Int,GameObject>();
    private readonly List<Ore> ores=new List<Ore>();
    private float nextStreaming;
    private Vector3? loadingPoint;
    private string Configuration => cells+"/"+spacing.ToString("R",System.Globalization.CultureInfo.InvariantCulture)+"/"+
        JsonUtility.ToJson(new GenerationKey{gated=depthGated,surface=surfaceY,air=initialAir})+"/"+string.Join(";",oreTypes.Select(d=>d.oreId+":"+JsonUtility.ToJson(new DefinitionKey(d))));
    [Serializable] private sealed class DefinitionKey
    {
        public string id;public float probability;public Vector2 depth,scale,yaw;public int hits,tier,reward,item;
        public DefinitionKey(ForestVoxelOreDefinition d){id=d.oreId;probability=d.probability;depth=d.depthRange;scale=d.scaleRange;yaw=d.yawRange;hits=d.durability;tier=d.requiredTier;reward=d.reward;item=(int)d.item;}
    }
    private void Start(){if(Field==null&&game==null)Initialize();}
    public void Initialize()
    {
        if(initialAir==null||initialAir.Length>256||!ForestVoxelField.Finite(surfaceY)||initialAir.Any(a=>!ForestVoxelField.Finite(a.x)||!ForestVoxelField.Finite(a.y)||!ForestVoxelField.Finite(a.z)||!ForestVoxelField.Finite(a.w)||a.w<=0||a.w>32)||string.IsNullOrWhiteSpace(worldId)||worldId.Length>64||worldId.Any(c=>!char.IsLetterOrDigit(c)&&c!='-'&&c!='_')||chunkSize<4||chunkSize>16||
            transform.lossyScale!=Vector3.one||transform.rotation!=Quaternion.identity||oreTypes==null||oreTypes.Any(d=>d==null||!d.Valid)||oreTypes.Select(d=>d.oreId).Distinct().Count()!=oreTypes.Length)
            throw new ArgumentException("Invalid voxel world configuration");
        ClearInstances();var continuous=GetComponent<ForestContinuousMine>();
        Field=continuous!=null&&continuous.mine!=null
            ?new ForestVoxelField(seed,cells,spacing,initialAir,surfaceY-transform.position.y-.15f,continuous.mine.entrance.position.z-transform.position.z-.25f)
            :new ForestVoxelField(seed,cells,spacing,initialAir);
        GenerateOres();Stream(true);
    }
    private void GenerateOres()
    {
        ores.Clear();var random=new System.Random(seed);int id=0;
        var bins=new Dictionary<Vector3Int,System.Collections.Generic.List<Ore>>();
        bool Overlaps(Vector3 p,float scale)
        {
            var b=Vector3Int.FloorToInt(p/2);
            for(int dz=-1;dz<=1;dz++)for(int dy=-1;dy<=1;dy++)for(int dx=-1;dx<=1;dx++)
                if(bins.TryGetValue(b+new Vector3Int(dx,dy,dz),out var nearby))foreach(var o in nearby)if((o.position-p).sqrMagnitude<(o.scale+scale)*(o.scale+scale))return true;
            return false;
        }
        // A fixed grid of vein anchors and nearby candidates avoids an object per voxel.
        foreach(var definition in oreTypes)
        for(float z=2;z<cells.z*spacing-2;z+=3)for(float x=2;x<cells.x*spacing-2;x+=3)for(float y=2;y<cells.y*spacing-2;y+=3)
        {
            if(random.NextDouble()>definition.probability)continue;
            var anchor=new Vector3(x,y,z);
            for(int v=0;v<3;v++)
            {
                var p=anchor+new Vector3((float)random.NextDouble()-.5f,(float)random.NextDouble()-.5f,(float)random.NextDouble()-.5f)*1.8f;
                float scale=Mathf.Lerp(definition.scaleRange.x,definition.scaleRange.y,(float)random.NextDouble());
                float depth=depthGated?surfaceY-transform.TransformPoint(p).y:Field.Surface(p.x,p.z)-p.y;
                if(depth<definition.depthRange.x||depth>definition.depthRange.y||Field.SampleForGeneration(p)<scale+.3f||p.y<scale+.5f||
                    Overlaps(p,scale))continue;
                var ore=new Ore{id=id++,position=p,scale=scale,yaw=Mathf.Lerp(definition.yawRange.x,definition.yawRange.y,(float)random.NextDouble()),definition=definition,remaining=definition.reward};ores.Add(ore);
                var bin=Vector3Int.FloorToInt(p/2);if(!bins.TryGetValue(bin,out var list)){list=new System.Collections.Generic.List<Ore>();bins.Add(bin,list);}list.Add(ore);
            }
        }
    }
    private void Update()
    {
        if(Field==null)return;
        if(Time.unscaledTime>=nextStreaming){Stream(false);RefreshOres();nextStreaming=Time.unscaledTime+.3f;}
        foreach(var ore in ores)
        {
            if(ore.hits<ore.definition.durability||ore.remaining==0||game==null||!game.IsPlaying)continue;
            Vector3 world=transform.TransformPoint(ore.position);
            if(Physics.Raycast(world+Vector3.up*.1f,Vector3.down,out var hit,30,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
                ore.position=transform.InverseTransformPoint(Vector3.MoveTowards(world,hit.point+Vector3.up*.2f,Time.deltaTime*5));
            if(ore.instance!=null)ore.instance.transform.localPosition=ore.position;
            if(game.player!=null&&Vector3.Distance(game.player.transform.position+Vector3.up*.3f,transform.TransformPoint(ore.position))<1.65f)
            {
                ore.remaining-=game.resources.Add(ore.definition.item,ore.remaining);
                if(ore.remaining==0)Remove(ore);
            }
        }
    }
    public bool Contains(Vector3 world)
    {var p=transform.InverseTransformPoint(world);return p.x>0&&p.z>0&&p.y>0&&p.x<cells.x*spacing&&p.y<cells.y*spacing&&p.z<cells.z*spacing;}
    public void PrepareLanding(Vector3 point)
    {
        if(Field==null)Initialize();loadingPoint=transform.InverseTransformPoint(point);
        try{Stream(false);RefreshOres();Physics.SyncTransforms();}
        finally{loadingPoint=null;}
    }
    public bool ReturnToSafety()
    {
        if(game==null||game.player==null||returnPoint==null)return false;
        var p=returnPoint.position;
        var physics=game.player.gameObject.scene.GetPhysicsScene();
        var overlaps=new Collider[64];int count=physics.OverlapCapsule(p+Vector3.up*.29f,p+Vector3.up*1.51f,.28f,overlaps,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
        if(count==overlaps.Length||overlaps.Take(count).Any(c=>!c.transform.IsChildOf(game.player.transform)))
        {game.Notify("귀환 지점이 막혀 있습니다");return false;}
        if(!physics.Raycast(p+Vector3.up*.25f,Vector3.down,out var floor,.8f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)||floor.normal.y<.71f)
        {game.Notify("귀환 지점의 안전한 바닥을 찾지 못했습니다");return false;}
        ForestVehicle.Mounted(game)?.ReleaseRider(false);game.player.ResetPosition(p,returnPoint.rotation);game.tool?.contactLimiter?.ResetContact();return true;
    }
    public static bool TryReturn(ForestGameSession game)
    {return game!=null&&game.player!=null&&For(game).Any(w=>w.Contains(game.player.transform.position)&&w.ReturnToSafety());}
    private Vector3 Observer => loadingPoint??(observer!=null?transform.InverseTransformPoint(observer.position):new Vector3(cells.x*spacing/2,cells.y*spacing,cells.z*spacing/2));
    private void Stream(bool force)
    {
        var observerPosition=Observer;
        foreach(var key in chunks.Keys.ToArray())
            if(Vector3.Distance(((Vector3)key*chunkSize+Vector3.one*chunkSize*.5f)*spacing,observerPosition)>loadDistance+chunkSize*spacing*2){DestroyChunk(chunks[key]);chunks.Remove(key);}
        for(int z=0;z<cells.z;z+=chunkSize)for(int y=0;y<cells.y;y+=chunkSize)for(int x=0;x<cells.x;x+=chunkSize)
        {
            var c=new Vector3Int(x/chunkSize,y/chunkSize,z/chunkSize);
            if(Vector3.Distance((new Vector3(x,y,z)+Vector3.one*chunkSize*.5f)*spacing,observerPosition)>loadDistance+chunkSize*spacing)continue;
            if(force||!chunks.ContainsKey(c))Rebuild(c);
        }
    }
    private void Rebuild(Vector3Int key)
    {
        if(!chunks.TryGetValue(key,out var go)||go==null)
        {
            go=new GameObject("Voxel chunk "+key);go.transform.SetParent(transform,false);chunks[key]=go;
            go.AddComponent<MeshFilter>();go.AddComponent<MeshRenderer>().sharedMaterials=new[]{soil,rock};go.AddComponent<MeshCollider>();var chunk=go.AddComponent<ForestVoxelChunk>();chunk.world=this;chunk.key=key;
        }
        var filter=go.GetComponent<MeshFilter>();var collider=go.GetComponent<MeshCollider>();var old=filter.sharedMesh;
        var mesh=ForestVoxelMesher.Build(Field,key,chunkSize);filter.sharedMesh=mesh;collider.sharedMesh=null;
        if(mesh.vertexCount>0)collider.sharedMesh=mesh;
        if(!go.GetComponent<ForestVoxelChunk>().bakedMesh)Dispose(old);go.GetComponent<ForestVoxelChunk>().bakedMesh=false;RebuildCount++;
    }
    public float DepthAt(Vector3 point){var local=transform.InverseTransformPoint(point);return Mathf.Max(0,(depthGated?surfaceY:transform.position.y+Field.Surface(local.x,local.z))-point.y);}
    public int RequiredTier(Vector3 point)
    {
        if(!depthGated)return 1;float depth=DepthAt(point);
        return depth<3?1:depth<7?2:depth<13?3:depth<20?4:5;
    }
    public bool Dig(Vector3 point,float radius,int tier)
    {
        if(tier<1||tier>5||tier<RequiredTier(point)){game?.Notify("T"+RequiredTier(point)+" 굴착 장비가 필요합니다");return false;}
        minimumEditY=!depthGated||tier==5?float.NegativeInfinity:surfaceY-new[]{0f,3f,7f,13f,20f}[tier]-transform.position.y;
        try{return Carve(point,radius);}finally{minimumEditY=float.NegativeInfinity;}
    }
    public bool Carve(Vector3 world,float radius)
    {
        if(Field==null)Initialize();var timer=System.Diagnostics.Stopwatch.StartNew();
        var dirty=Field.Carve(transform.InverseTransformPoint(world),radius,chunkSize,minimumEditY);
        foreach(var key in dirty)if(chunks.ContainsKey(key))Rebuild(key);
        if(dirty.Count>0){Physics.SyncTransforms();RefreshOres();}
        LastEditMilliseconds=timer.Elapsed.TotalMilliseconds;return dirty.Count>0;
    }
    private bool Exposed(Ore ore)
    {
        if(Field.IsExteriorTrim(Vector3Int.RoundToInt(ore.position/spacing)))return false;
        foreach(var axis in new[]{Vector3.up,Vector3.down,Vector3.left,Vector3.right,Vector3.forward,Vector3.back})
            if(Field.Sample(ore.position+axis*ore.scale)<0)return true;
        return false;
    }
    private void RefreshOres()
    {
        foreach(var ore in ores)
        {
            if(ore.remaining==0){Remove(ore);continue;}
            if(ore.hits<ore.definition.durability&&Exposed(ore)&&Field.Sample(ore.position-Vector3.up*(ore.scale+.15f))<0&&
                Field.Sample(ore.position)<-ore.scale)ore.hits=ore.definition.durability;
            bool visible=ore.hits>=ore.definition.durability||Exposed(ore);
            if(!visible||Vector3.Distance(Observer,ore.position)>loadDistance){Remove(ore);continue;}
            if(ore.instance!=null)continue;
            var root=new GameObject("Ore "+ore.id+" "+ore.definition.displayName);root.transform.SetParent(transform,false);root.transform.localPosition=ore.position;
            root.transform.localRotation=Quaternion.Euler(0,ore.yaw,0);
            var model=ore.definition.prefab!=null?Instantiate(ore.definition.prefab,root.transform):GameObject.CreatePrimitive(PrimitiveType.Sphere);
            model.transform.SetParent(root.transform,false);model.transform.localScale=Vector3.one*ore.scale*2;
            foreach(var c in model.GetComponentsInChildren<Collider>())c.enabled=false;
            foreach(var body in model.GetComponentsInChildren<Rigidbody>()){body.isKinematic=true;body.detectCollisions=false;}
            root.AddComponent<SphereCollider>().radius=ore.scale;
            ore.instance=root.AddComponent<ForestVoxelOre>();ore.instance.world=this;ore.instance.id=ore.id;
            root.GetComponent<Collider>().enabled=ore.hits<ore.definition.durability;
        }
    }
    internal void RetireOresInLegacyTunnel(Vector3 start,Vector3 end,float radius)
    {
        var a=transform.InverseTransformPoint(start);var b=transform.InverseTransformPoint(end);var delta=b-a;
        foreach(var ore in ores)
        {
            float t=delta.sqrMagnitude>0?Mathf.Clamp01(Vector3.Dot(ore.position-a,delta)/delta.sqrMagnitude):0;
            if((ore.position-(a+delta*t)).sqrMagnitude>(radius+ore.scale)*(radius+ore.scale))continue;
            // Old open passages must not gain new obstacles or duplicate resource rewards.
            ore.hits=ore.definition.durability;ore.remaining=0;Remove(ore);
        }
    }
    public bool HitOre(int id,int tier)
    {
        if(id<0||id>=ores.Count)return false;var ore=ores[id];
        if(tier<ore.definition.requiredTier||ore.hits>=ore.definition.durability||!Exposed(ore))return false;
        ore.hits++;
        if(ore.hits==ore.definition.durability)
        {
            if(game!=null){ore.remaining-=game.resources.Add(ore.definition.item,ore.remaining);game.wallet.RecordCompletedJob();}
            if(ore.instance!=null)ore.instance.GetComponent<Collider>().enabled=false;
            RefreshOres();
        }
        return true;
    }
    public int SalePrice(ForestResource item) => oreTypes.Where(d=>d!=null&&d.item==item).Select(d=>d.salePrice).DefaultIfEmpty(-1).First();
    public State Capture()
    {
        if(Field==null)Initialize();
        return new State{worldId=worldId,seed=seed,configuration=Configuration,density=Field.Changes.OrderBy(p=>p.Key).Select(p=>new DensityChange{key=p.Key,density=p.Value}).ToArray(),
            ores=ores.Select(o=>new OreState{id=o.id,hits=o.hits,remaining=o.remaining,position=o.position}).ToArray()};
    }
    public static bool ValidState(State state)
    {
        return state!=null&&state.generator==1&&!string.IsNullOrWhiteSpace(state.worldId)&&state.worldId.Length<=64&&state.configuration!=null&&state.configuration.Length<32000&&
            state.density!=null&&state.density.Length<=2146689&&state.density.All(d=>d!=null&&d.key>=0&&ForestVoxelField.Finite(d.density)&&Mathf.Abs(d.density)<=1000)&&state.density.Select(d=>d.key).Distinct().Count()==state.density.Length&&
            state.ores!=null&&state.ores.Length<=100000&&state.ores.All(o=>o!=null&&o.id>=0&&o.hits>=0&&o.remaining>=0&&ForestVoxelField.Finite(o.position.x)&&ForestVoxelField.Finite(o.position.y)&&ForestVoxelField.Finite(o.position.z))&&state.ores.Select(o=>o.id).Distinct().Count()==state.ores.Length;
    }
    public bool CanRestore(State state)
    {
        if(!ValidState(state)||state.worldId!=worldId||state.seed!=seed||state.configuration!=Configuration)return false;
        if(Field==null)Initialize();
        if(state.ores.Length!=ores.Count)return false;
        foreach(var d in state.density){var p=Field.Point(d.key);if(!Field.Interior(p)||Field.Key(p)!=d.key||d.density>Field.GenerationOriginal(p))return false;}
        foreach(var saved in state.ores)
        {
            if(saved.id>=ores.Count)return false;var o=ores[saved.id];
            if(saved.hits>o.definition.durability||saved.remaining>o.definition.reward||saved.hits<o.definition.durability&&
                (saved.remaining!=o.definition.reward||(saved.position-o.position).sqrMagnitude>.000001f)||
                saved.position.x<0||saved.position.z<0||saved.position.y<0||saved.position.x>cells.x*spacing||saved.position.y>cells.y*spacing||saved.position.z>cells.z*spacing)return false;
        }
        return true;
    }
    public void Restore(State state)
    {
        if(!CanRestore(state))throw new ArgumentException("Voxel save does not match world");
        Field.Changes.Clear();foreach(var d in state.density)Field.Changes.Add(d.key,Mathf.Min(d.density,Field.Original(Field.Point(d.key))));
        foreach(var saved in state.ores){var ore=ores[saved.id];Remove(ore);ore.hits=saved.hits;ore.remaining=saved.remaining;ore.position=saved.position;}
        foreach(var key in chunks.Keys.ToArray())Rebuild(key);Physics.SyncTransforms();RefreshOres();
    }
    public static ForestVoxelWorld[] For(ForestGameSession game) => FindObjectsByType<ForestVoxelWorld>(FindObjectsSortMode.None).Where(w=>w.game==game).OrderBy(w=>w.worldId,StringComparer.Ordinal).ToArray();
    public static bool Matches(ForestGameSession game,State[] states)
    {
        if(states==null||states.Length==0)return true;var worlds=For(game);
        return states.Length==worlds.Length&&states.Select(s=>s.worldId).Distinct().Count()==states.Length&&states.All(s=>worlds.Any(w=>w.worldId==s.worldId&&w.CanRestore(s)));
    }
    private static void Remove(Ore ore){if(ore.instance!=null){ore.instance.gameObject.SetActive(false);Dispose(ore.instance.gameObject);ore.instance=null;}}
    private static void Dispose(UnityEngine.Object value){if(value==null)return;if(Application.isPlaying)Destroy(value);else DestroyImmediate(value);}
    private static void DestroyChunk(GameObject go){if(go==null)return;if(!go.GetComponent<ForestVoxelChunk>().bakedMesh)Dispose(go.GetComponent<MeshFilter>().sharedMesh);go.SetActive(false);Dispose(go);}
    private void ClearInstances(){foreach(var chunk in GetComponentsInChildren<ForestVoxelChunk>(true))if(chunk.world==this&&!chunks.Values.Contains(chunk.gameObject))DestroyChunk(chunk.gameObject);foreach(var go in chunks.Values)DestroyChunk(go);chunks.Clear();foreach(var ore in ores)Remove(ore);}
    private void OnDestroy(){ClearInstances();}
}
