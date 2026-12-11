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
        public bool excavated;   // excavator auto-dig done; its densities are recomputed on load, not stored
    }
    public bool Excavated { get; private set; }
    public bool HoldStreaming;
    private float baseLoadDistance = -1;
    // Main mine: soil is built 36 m ahead (was 16) so walking up to the entrance never shows the timbers and the void
    // under the chamber floor opening before the soil exists (user 2026-11-26).
    private const float MainMineLoadDistance = 36f;
    public void SetExcavated(bool value)
    {
        if (baseLoadDistance < 0) baseLoadDistance = GetComponent<ForestContinuousMine>() != null ? Mathf.Max(loadDistance, MainMineLoadDistance) : loadDistance;
        // An open cavern is seen end to end (the doubled main mine is ~120 m long): keep every wall loaded, not just 64 m around.
        Excavated = value; loadDistance = value ? Mathf.Max(baseLoadDistance, 64, ((Vector3)cells * spacing).magnitude) : baseLoadDistance;
        var continuous = Application.isPlaying ? GetComponent<ForestContinuousMine>() : null;
        if (continuous != null) continuous.ShowExcavatedLayout(value);
    }
    public void RebuildChunk(Vector3Int key) => Rebuild(key);
    public bool HasChunk(Vector3Int key) => chunks.ContainsKey(key);
    private bool keepAllLoaded;
    public void LoadAll()
    {
        keepAllLoaded = true;
        streamBacklog = true;
        nextStreaming = 0;
    }
    /// <summary>Ores left hanging in open air after the auto-dig are cleared with the soil (no reward).</summary>
    /// <summary>No ore on or in the stone path (user 2026-11-26). Generation stays the same (ore IDs, saves); they are just spent.</summary>
    private void RetireOresOnPath()
    {
        var mine=GetComponent<ForestContinuousMine>();if(mine==null)return;
        foreach(var ore in ores)if(ore.remaining>0&&mine.TouchesPath(ore.position,ore.scale)){ore.hits=ore.definition.durability;ore.remaining=0;Remove(ore);}
    }
    internal void RetireOresInAir()
    { foreach (var ore in ores) if (ore.remaining > 0 && Field.Sample(ore.position) < 0) { ore.hits = ore.definition.durability; ore.remaining = 0; Remove(ore); } }
    private void ApplyExcavation()
    {
        var mine = GetComponent<ForestContinuousMine>(); if (mine == null) return;
        for (int z = 1; z < Field.Size.z; z++) for (int y = 1; y < Field.Size.y; y++) for (int x = 1; x < Field.Size.x; x++)
        { var p = new Vector3Int(x, y, z); float d = mine.ExcavatedDensity(p); if (d < Field.At(p)) Field.Changes[Field.Key(p)] = d; }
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
    [NonSerialized] public Material path;   // main mine only, made at runtime
    public ForestVoxelOreDefinition[] oreTypes=new ForestVoxelOreDefinition[0];
    public ForestGameSession game;
    public Transform observer;
    public Transform returnPoint;
    public ForestVoxelField Field { get; private set; }
    public int RebuildCount { get; private set; }
    public double LastEditMilliseconds { get; private set; }
    private readonly Dictionary<Vector3Int,GameObject> chunks=new Dictionary<Vector3Int,GameObject>();
    private readonly List<Ore> ores=new List<Ore>();
    private static readonly Vector3[] ExposureAxes={Vector3.up,Vector3.down,Vector3.left,Vector3.right,Vector3.forward,Vector3.back};
    private static readonly Unity.Profiling.ProfilerMarker StreamMarker=new Unity.Profiling.ProfilerMarker("Forest.Mining.Stream");
    private static readonly Unity.Profiling.ProfilerMarker OreMarker=new Unity.Profiling.ProfilerMarker("Forest.Mining.RefreshOres");
    private readonly List<Vector3Int> shadeDone=new List<Vector3Int>(2);
    private readonly List<Vector3Int> chunksToUnload=new List<Vector3Int>();
    private float nextStreaming;
    private Vector3? loadingPoint;
    private string Configuration => cells+"/"+spacing.ToString("R",System.Globalization.CultureInfo.InvariantCulture)+"/"+
        JsonUtility.ToJson(new GenerationKey{gated=depthGated,surface=surfaceY,air=initialAir})+"/"+string.Join(";",oreTypes.Select(d=>d.oreId+":"+JsonUtility.ToJson(new DefinitionKey(d))));
    [Serializable] private sealed class DefinitionKey
    {
        public string id;public float probability;public Vector2 depth,scale,yaw;public int hits,tier,reward,item;
        public DefinitionKey(ForestVoxelOreDefinition d){id=d.oreId;probability=d.probability;depth=d.depthRange;scale=d.scaleRange;yaw=d.yawRange;hits=d.durability;tier=d.requiredTier;reward=d.reward;item=(int)d.item;}
    }
    private void Start(){if(Field==null&&game==null)Initialize();else PrebuildMainField();}
    // Main mine: generating the 3.7M-cell field takes ~1 s, which froze "이야기 시작". It is pure math, so it runs on a
    // worker thread while the title screen is up; every run then starts from a copy (user 2026-11-26: start lag).
    private ForestVoxelField pristine;private System.Threading.Tasks.Task<ForestVoxelField> prebuilding;
    private bool MainFieldKey(out float ceiling,out float front,out Rect roof)
    {
        var continuous=GetComponent<ForestContinuousMine>();ceiling=front=0;roof=default;
        if(continuous==null||continuous.mine==null)return false;
        ceiling=surfaceY-transform.position.y-.15f;front=continuous.mine.entrance.position.z-transform.position.z-.25f;roof=continuous.OpenRoofLocal();
        return true;
    }
    private void PrebuildMainField()
    {
        if(prebuilding!=null||pristine!=null||!MainFieldKey(out float c,out float f,out Rect roof))return;
        int s=seed;var size=cells;float sp=spacing;var air=initialAir==null?null:(Vector4[])initialAir.Clone();
        prebuilding=System.Threading.Tasks.Task.Run(()=>new ForestVoxelField(s,size,sp,air,c,f,roof));
    }
    private ForestVoxelField FreshMainField(float ceiling,float front,Rect roof)
    {
        if(pristine==null&&prebuilding!=null){try{pristine=prebuilding.Result;}catch(Exception e){Debug.LogWarning("Mine field prebuild failed, building now: "+e.Message);}prebuilding=null;}
        if(pristine==null||!pristine.SameGeneration(seed,cells,spacing,initialAir,ceiling,front,roof))
            pristine=new ForestVoxelField(seed,cells,spacing,initialAir,ceiling,front,roof);
        return new ForestVoxelField(pristine);
    }
    public void Initialize()
    {
        if(initialAir==null||initialAir.Length>256||!ForestVoxelField.Finite(surfaceY)||initialAir.Any(a=>!ForestVoxelField.Finite(a.x)||!ForestVoxelField.Finite(a.y)||!ForestVoxelField.Finite(a.z)||!ForestVoxelField.Finite(a.w)||a.w<=0||a.w>32)||string.IsNullOrWhiteSpace(worldId)||worldId.Length>64||worldId.Any(c=>!char.IsLetterOrDigit(c)&&c!='-'&&c!='_')||chunkSize<4||chunkSize>16||
            transform.lossyScale!=Vector3.one||transform.rotation!=Quaternion.identity||oreTypes==null||oreTypes.Any(d=>d==null||!d.Valid)||oreTypes.Select(d=>d.oreId).Distinct().Count()!=oreTypes.Length)
            throw new ArgumentException("Invalid voxel world configuration");
        ClearInstances();noSurface.Clear();keepAllLoaded=false;SetExcavated(false);HoldStreaming=false;var continuous=GetComponent<ForestContinuousMine>();
        Field=MainFieldKey(out float mainCeiling,out float mainFront,out Rect mainRoof)
            ?FreshMainField(mainCeiling,mainFront,mainRoof)
            :new ForestVoxelField(seed,cells,spacing,initialAir);
        if(continuous!=null&&continuous.mine!=null)
        {
            Field.ZoneDistance=continuous.BuildDigTube();Field.PathSurface=continuous.IsPathSurface;
            if(path==null&&soil!=null)
            {
                // Stone path (user 2026-11-26: "길처럼 느껴지게"): same voxel ground shader, grey cobble tones.
                path=new Material(soil){name="Mine stone path",hideFlags=HideFlags.DontSave};
                // _CutColor too: the path top is a cut surface, and cut faces use that colour
                path.SetColor("_BaseColor",new Color(.5f,.48f,.45f));path.SetColor("_CutColor",new Color(.46f,.44f,.41f));path.SetColor("_DeepColor",new Color(.3f,.29f,.28f));
            }
            var room=continuous.RoomAirLocal();if(room.size!=Vector3.zero)Field.OpenBox(room);
        }
        GenerateOres();RetireOresOnPath();Stream(true);
    }
    private void GenerateOres()
    {
        ores.Clear();var random=new System.Random(seed);int id=0;
        var tube=GetComponent<ForestContinuousMine>();Func<Vector3,float> oreZone=tube!=null&&Field.ZoneDistance!=null?tube.OreTubeDistance:(Func<Vector3,float>)null;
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
                    oreZone!=null&&oreZone(p)>scale+ForestVoxelField.ZoneSurfaceMargin||   // never reachable outside the dig tube
                    Overlaps(p,scale))continue;
                var ore=new Ore{id=id++,position=p,scale=scale,yaw=Mathf.Lerp(definition.yawRange.x,definition.yawRange.y,(float)random.NextDouble()),definition=definition,remaining=definition.reward};ores.Add(ore);
                var bin=Vector3Int.FloorToInt(p/2);if(!bins.TryGetValue(bin,out var list)){list=new System.Collections.Generic.List<Ore>();bins.Add(bin,list);}list.Add(ore);
            }
        }
    }
    private readonly HashSet<Vector3Int> pendingShade=new HashSet<Vector3Int>();
    private readonly HashSet<Vector3Int> pendingGeometry=new HashSet<Vector3Int>();
    private readonly Dictionary<Vector3Int, (Mesh Collision, Mesh Visual)> stagedGeometry =
        new Dictionary<Vector3Int, (Mesh Collision, Mesh Visual)>();
    private Vector3 editFocus;
    private Vector3 pendingBucketPoint;
    private float pendingBucketRadius;
    public int PendingGeometryCount => pendingGeometry.Count + stagedGeometry.Count;
    public double LastMeshUpdateMilliseconds { get; private set; }
    private static readonly Unity.Profiling.ProfilerMarker EditMeshMarker=new Unity.Profiling.ProfilerMarker("Forest.Mining.EditMeshes");
    // Each mesh and its collider change together; old collision remains until that chunk is ready.
    private void UpdateEditedMeshes()
    {
        LastMeshUpdateMilliseconds=0;
        if(HoldStreaming||PendingGeometryCount+pendingShade.Count==0)return;
        using(EditMeshMarker.Auto())
        {
            var timer=System.Diagnostics.Stopwatch.StartNew();bool changed=false;
            while(pendingGeometry.Count>0&&timer.Elapsed.TotalMilliseconds<4)
            {
                var nearest=default(Vector3Int);float distance=float.PositiveInfinity;
                foreach(var key in pendingGeometry)
                {
                    float d=(((Vector3)key+Vector3.one*.5f)*chunkSize*spacing-editFocus).sqrMagnitude;
                    if(d<distance){nearest=key;distance=d;}
                }
                pendingGeometry.Remove(nearest);pendingShade.Remove(nearest);
                if (!chunks.ContainsKey(nearest) && HasNoSurface(nearest))
                    stagedGeometry.Add(nearest, (null, null));
                else
                {
                    var meshes = BuildMeshes(nearest);
                    if (meshes.Collision.vertexCount > 0) Physics.BakeMesh(meshes.Collision.GetEntityId(), false);
                    stagedGeometry.Add(nearest, meshes);
                }
            }
            // Adjacent chunks share faces. Publish the whole brush edit before another frame can render it.
            if (pendingGeometry.Count == 0 && stagedGeometry.Count != 0)
            {
                foreach (var entry in stagedGeometry)
                {
                    if (entry.Value.Visual == null) noSurface.Add(entry.Key);
                    else SwapMeshes(entry.Key, entry.Value);
                }
                stagedGeometry.Clear();
                Physics.SyncTransforms();
                RefreshOres();
                float radius = pendingBucketRadius;
                GetComponent<ForestMineSections>()?.OnDug(pendingBucketPoint, radius);
                GetComponent<ForestContinuousMine>()?.TryRevealSecretRoom(pendingBucketPoint, radius);
            }
            if (pendingGeometry.Count != 0)
            {
                LastMeshUpdateMilliseconds = timer.Elapsed.TotalMilliseconds;
                return;
            }
            shadeDone.Clear();
            foreach(var key in pendingShade)
            {
                if(timer.Elapsed.TotalMilliseconds>=4)break;
                shadeDone.Add(key);if(chunks.ContainsKey(key)){Rebuild(key);changed=true;}
            }
            foreach(var key in shadeDone)pendingShade.Remove(key);
            if(changed)Physics.SyncTransforms();
            LastMeshUpdateMilliseconds=timer.Elapsed.TotalMilliseconds;
        }
    }
    private void Update()
    {
        if(Field==null)return;
        UpdateEditedMeshes();
        EscapeGuard();
        bool menu=game!=null&&(game.State==ForestGameSession.ScreenState.Title||game.State==ForestGameSession.ScreenState.Worlds);   // nobody is in the mine
        // A pass that ran out of its time budget continues next frame instead of waiting 0.3 s.
        if(!menu&&!HoldStreaming&&Time.unscaledTime>=nextStreaming){Stream(false);if(PendingGeometryCount==0)RefreshOres();nextStreaming=Time.unscaledTime+(streamBacklog?0f:.3f);}
        foreach(var ore in ores)
        {
            if(ore.hits<ore.definition.durability||ore.remaining==0||game==null)continue;
            // Passive settling continues in a story film; collection and rewards still require play.
            if(!game.IsPlaying&&!(game.opening!=null&&game.opening.IsFilm&&!game.opening.FilmPaused))continue;
            Vector3 world=transform.TransformPoint(ore.position);
            if(Physics.Raycast(world+Vector3.up*.1f,Vector3.down,out var hit,30,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
                ore.position=transform.InverseTransformPoint(Vector3.MoveTowards(world,hit.point+Vector3.up*.2f,Time.deltaTime*5));
            if(ore.instance!=null)ore.instance.transform.localPosition=ore.position;
            if(game.IsPlaying&&game.player!=null&&Vector3.Distance(game.player.transform.position+Vector3.up*.3f,transform.TransformPoint(ore.position))<1.65f)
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
        bool wasStreaming = streamBacklog;
        try{Stream(false);if(PendingGeometryCount==0)RefreshOres();Physics.SyncTransforms();}
        finally
        {
            loadingPoint = null;
            if (keepAllLoaded) streamBacklog |= wasStreaming;
        }
    }
    // Safety net (user 2026-11-26: "맵탈출"): if the player ever ends up inside the solid soil outside the dig tube, or
    // under the mine, they go back to the entrance instead of falling below the map.
    private float nextEscapeCheck;
    private void EscapeGuard()
    {
        if(Field==null||Field.ZoneDistance==null||game==null||!game.IsPlaying||game.player==null||Time.unscaledTime<nextEscapeCheck)return;
        nextEscapeCheck=Time.unscaledTime+.25f;
        var p=transform.InverseTransformPoint(game.player.transform.position+Vector3.up*.9f);var size=(Vector3)cells*spacing;
        var world=game.player.transform.position;
        // The hollow hill over the chamber (world x ±32, z 140..250) is empty under its floor: a fall there is caught early.
        // (The free mine further east, x 36+, is deep on purpose and stays untouched.)
        bool underHill=Mathf.Abs(world.x)<32f&&world.z>140f&&world.z<250f&&world.y<surfaceY-4f;
        bool inside=p.x>=0&&p.z>=0&&p.x<=size.x&&p.z<=size.z&&p.y<=surfaceY-transform.position.y-1f;
        if(!underHill&&!inside)return;
        if(inside&&p.y>0&&Field.ZoneDistance(p)<2f)return;   // in the tube: fine
        if(!inside&&underHill&&Field.ZoneDistance(p)<2f)return;
        if(ReturnToSafety())game.Notify("통로 밖으로 빠져서 광산 입구로 돌아왔습니다");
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
        ForestVehicle.Mounted(game)?.ReleaseRider(false);game.player.ResetPosition(p,returnPoint.rotation);game.tool?.contactLimiter?.ResetContact();
        ForestSounds.Play(ForestSoundId.PortalTravel, pitchJitter: 0f);
        return true;
    }
    public static bool TryReturn(ForestGameSession game)
    {return game!=null&&game.player!=null&&For(game).Any(w=>w.Contains(game.player.transform.position)&&w.ReturnToSafety());}
    private Vector3 Observer => loadingPoint??(observer!=null?transform.InverseTransformPoint(observer.position):new Vector3(cells.x*spacing/2,cells.y*spacing,cells.z*spacing/2));
    // Chunks with no surface (all soil or all air) have empty meshes: remember them instead of building GameObjects.
    // The doubled main mine has ~7,800 chunks; an open cavern loads all of them, so creation is also spread over calls.
    private readonly HashSet<Vector3Int> noSurface=new HashSet<Vector3Int>();
    /// <summary>Density changed in this chunk: forget that it had no surface so streaming looks at it again.</summary>
    public void Invalidate(Vector3Int key){if(noSurface.Remove(key))streamBacklog=true;}
    private bool HasNoSurface(Vector3Int key)
    {
        var a=Vector3Int.Max(Vector3Int.zero,key*chunkSize-Vector3Int.one);var b=Vector3Int.Min(Field.Size,(key+Vector3Int.one)*chunkSize+Vector3Int.one);
        if(Field.ZoneDistance!=null)
        {
            // Chunks away from the dig tube would only draw faces the mesher drops anyway (+1 m slack for the sloped floor term).
            var centre=((Vector3)a+(Vector3)b)*.5f*Field.Spacing;float half=((Vector3)(b-a)).magnitude*.5f*Field.Spacing;
            if(Field.ZoneDistance(centre)>half+ForestVoxelField.ZoneSurfaceMargin+1f)return true;
        }
        bool solid=false,air=false;
        for(int z=a.z;z<=b.z;z++)for(int y=a.y;y<=b.y;y++)for(int x=a.x;x<=b.x;x++){if(Field.At(new Vector3Int(x,y,z))>0)solid=true;else air=true;if(solid&&air)return false;}
        return true;
    }
    private const double StreamBudgetMs=5;private bool streamBacklog;
    private HashSet<Vector3Int> openingChunks;private ForestVoxelField openingField;
    /// <summary>No chunk work waiting around the observer (the loading screen waits for this).</summary>
    public bool Settled=>Field==null||!streamBacklog&&pendingShade.Count==0&&PendingGeometryCount==0;
    private void Stream(bool force)
    {
        using(StreamMarker.Auto())
        {
        var observerPosition=Observer;
        // A landing (load, portal, Home) must have its floor now, but only around the landing point.
        bool landing=loadingPoint.HasValue;bool full=keepAllLoaded&&!landing;float range=landing?Mathf.Min(loadDistance,24f):loadDistance;
        if (full && !force && !streamBacklog) return;
        // Main mine: the soil filling the chamber floor opening is built whole as soon as the player is near the mine.
        TryGetComponent<ForestContinuousMine>(out var tube);bool nearOpening=false;
        if(tube!=null&&tube.mine!=null&&Field.ZoneDistance!=null)
        {
            if(openingChunks==null||openingField!=Field)
            {
                openingField=Field;openingChunks=new HashSet<Vector3Int>();
                for(int z=0;z<cells.z;z+=chunkSize)for(int y=0;y<cells.y;y+=chunkSize)for(int x=0;x<cells.x;x+=chunkSize)
                {var box=new Bounds();box.SetMinMax(new Vector3(x,y,z)*spacing,new Vector3(x+chunkSize,y+chunkSize,z+chunkSize)*spacing);if(tube.CoversOpening(box))openingChunks.Add(new Vector3Int(x/chunkSize,y/chunkSize,z/chunkSize));}
            }
            nearOpening=Vector3.Distance(transform.InverseTransformPoint(tube.mine.entrance.position),observerPosition)<ForestContinuousMine.OpeningPreloadDistance;
        }
        chunksToUnload.Clear();
        if(!landing&&!full)
        {
            foreach(var pair in chunks)
            {
                var key=pair.Key;
                if (!pendingGeometry.Contains(key) && !stagedGeometry.ContainsKey(key) &&
                    !(nearOpening&&openingChunks.Contains(key))&&Vector3.Distance(((Vector3)key*chunkSize+Vector3.one*chunkSize*.5f)*spacing,observerPosition)>loadDistance+chunkSize*spacing*2)chunksToUnload.Add(key);
            }
            foreach(var key in chunksToUnload){DestroyChunk(chunks[key]);chunks.Remove(key);}
        }
        int checkedCount=0;long began=System.Diagnostics.Stopwatch.GetTimestamp();streamBacklog=false;
        for(int z=0;z<cells.z;z+=chunkSize)for(int y=0;y<cells.y;y+=chunkSize)for(int x=0;x<cells.x;x+=chunkSize)
        {
            var c=new Vector3Int(x/chunkSize,y/chunkSize,z/chunkSize);
            if(!full&&Vector3.Distance((new Vector3(x,y,z)+Vector3.one*chunkSize*.5f)*spacing,observerPosition)>range+chunkSize*spacing&&!(nearOpening&&!landing&&openingChunks.Contains(c)))continue;
            if (pendingGeometry.Contains(c) || stagedGeometry.ContainsKey(c)) { streamBacklog=true;continue; }
            bool exists=chunks.ContainsKey(c);
            if(exists){if(force)Rebuild(c);continue;}
            if(noSurface.Contains(c))continue;
            // ~5 ms of building per frame; the rest continues next frame (48 chunks at once was a 100+ ms hitch)
            if(!force&&!landing&&((System.Diagnostics.Stopwatch.GetTimestamp()-began)*1000.0/System.Diagnostics.Stopwatch.Frequency>StreamBudgetMs||checkedCount>=400)){streamBacklog=true;continue;}
            checkedCount++;
            if(HasNoSurface(c)){noSurface.Add(c);continue;}
            Rebuild(c);
        }
        }
    }
    private void Rebuild(Vector3Int key)
    {
        SwapMeshes(key, BuildMeshes(key));
    }

    private (Mesh Collision, Mesh Visual) BuildMeshes(Vector3Int key) =>
        (ForestVoxelMesher.Build(Field, key, chunkSize), ForestVoxelMesher.BuildCubes(Field, key, chunkSize));

    private void SwapMeshes(Vector3Int key, (Mesh Collision, Mesh Visual) meshes)
    {
        noSurface.Remove(key);
        if(!chunks.TryGetValue(key,out var go)||go==null)
        {
            go=new GameObject("Voxel chunk "+key);go.transform.SetParent(transform,false);chunks[key]=go;
            go.AddComponent<MeshFilter>();go.AddComponent<MeshRenderer>().sharedMaterials=new[]{soil,rock,path!=null?path:rock};go.AddComponent<MeshCollider>();var chunk=go.AddComponent<ForestVoxelChunk>();chunk.world=this;chunk.key=key;
        }
        var filter=go.GetComponent<MeshFilter>();var collider=go.GetComponent<MeshCollider>();var old=filter.sharedMesh;var oldCollision=collider.sharedMesh;
        // Smooth mesh for collision (walkable slopes); small-cube mesh for the visible soil.
        collider.sharedMesh=null;
        if(meshes.Collision.vertexCount>0)collider.sharedMesh=meshes.Collision;else Dispose(meshes.Collision);
        filter.sharedMesh=meshes.Visual;
        if(!go.GetComponent<ForestVoxelChunk>().bakedMesh){Dispose(old);if(oldCollision!=old)Dispose(oldCollision);}go.GetComponent<ForestVoxelChunk>().bakedMesh=false;RebuildCount++;
    }
    public float DepthAt(Vector3 point){var local=transform.InverseTransformPoint(point);return Mathf.Max(0,(depthGated?surfaceY:transform.position.y+Field.Surface(local.x,local.z))-point.y);}
    public int RequiredTier(Vector3 point)
    {
        if(!depthGated)return 1;float depth=DepthAt(point);
        return depth<3?1:depth<7?2:depth<13?3:depth<20?4:5;
    }
    public bool Dig(Vector3 point,float radius,int tier)
    {
        if (PendingGeometryCount != 0) return false;
        if(tier<1||tier>5||tier<RequiredTier(point)){game?.Notify("T"+RequiredTier(point)+" 굴착 장비가 필요합니다");return false;}
        minimumEditY=!depthGated||tier==5?float.NegativeInfinity:surfaceY-new[]{0f,3f,7f,13f,20f}[tier]-transform.position.y;
        // 플레이어 발을 꼭짓점으로 한 출구 원뿔 아래는 남겨, 어떻게 파도 걸어서(캐릭터 경사 한계 45°) 나올 수 있는 경사가 남게 한다.
        if(Field!=null&&game!=null&&game.player!=null&&exitSlopeDegrees>0)
        {Field.ExitApex=transform.InverseTransformPoint(game.player.transform.position);Field.ExitTan=Mathf.Tan(exitSlopeDegrees*Mathf.Deg2Rad);}
        bool dug;
        bool deferred = tier == 5 && Application.isPlaying;
        try{dug=CarveInternal(point,radius,deferred);}finally{minimumEditY=float.NegativeInfinity;if(Field!=null)Field.ExitTan=0;}
        if (Application.isPlaying)
        {
            if (dug && deferred) { pendingBucketPoint = point; pendingBucketRadius = radius; }
            else if (dug) GetComponent<ForestMineSections>()?.OnDug(point, radius);
            else ForestVoxelMining.HintDigElsewhere(game);
        }
        return dug;
    }
    [Tooltip("굴착 후 남는 최대 경사(도). 플레이어 CharacterController 경사 한계(45°)보다 작게 둔다. 0이면 끔.")]
    [Range(0,44)] public float exitSlopeDegrees=28f;
    public bool Carve(Vector3 world,float radius) => CarveInternal(world,radius,false);
    private bool CarveInternal(Vector3 world,float radius,bool deferred)
    {
        if(Field==null)Initialize();var timer=System.Diagnostics.Stopwatch.StartNew();
        var dirty=Field.Carve(transform.InverseTransformPoint(world),radius,chunkSize,minimumEditY);
        editFocus=transform.InverseTransformPoint(world);
        // A 4m excavator brush touches dozens of chunks; budget their rebuilds across frames.
        foreach(var key in dirty)
        {
            bool primary=Field.LastPrimary.Contains(key);noSurface.Remove(key);
            if(primary&&deferred){pendingGeometry.Add(key);pendingShade.Remove(key);}
            else if(chunks.ContainsKey(key))
            {
                if(primary||!Application.isPlaying){pendingShade.Remove(key);Rebuild(key);}
                else pendingShade.Add(key);
            }
            else if(primary)Rebuild(key);
        }
        if(dirty.Count>0&&!deferred){Physics.SyncTransforms();RefreshOres();}
        LastEditMilliseconds=timer.Elapsed.TotalMilliseconds;return dirty.Count>0;
    }
    private bool Exposed(Ore ore)
    {
        if(Field.IsExteriorTrim(Vector3Int.RoundToInt(ore.position/spacing)))return false;
        foreach(var axis in ExposureAxes)
            if(Field.Sample(ore.position+axis*ore.scale)<0)return true;
        return false;
    }
    private void RefreshOres()
    {
        using(OreMarker.Auto())
        {
        var observerPosition=Observer;
        foreach(var ore in ores)
        {
            if(ore.remaining==0){Remove(ore);continue;}
            // Distance first: the density samples below are the costly part and far ores never show anyway.
            if(Vector3.Distance(observerPosition,ore.position)>loadDistance){if(ore.instance!=null)Remove(ore);continue;}
            bool exposed=ore.hits<ore.definition.durability&&Exposed(ore);
            if(exposed&&Field.Sample(ore.position-Vector3.up*(ore.scale+.15f))<0&&
                Field.Sample(ore.position)<-ore.scale)ore.hits=ore.definition.durability;
            bool visible=ore.hits>=ore.definition.durability||exposed;
            if(!visible){Remove(ore);continue;}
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
    public string OreStatus(int id, int tier)
    {
        if (id < 0 || id >= ores.Count) return "";
        var ore = ores[id]; string name = ForestResourceInventory.Name(ore.definition.item);
        if (ore.remaining == 0) return name + " · 획득 완료";
        if (ore.hits >= ore.definition.durability) return name + " · 가까이 가면 획득 · 가방 공간 필요";
        if (!Exposed(ore)) return name + " · 주변 흙을 더 파내세요";
        if (tier < ore.definition.requiredTier) return name + " · T" + ore.definition.requiredTier + " 이상 채굴 장비 필요";
        return name + " · 남은 내구도 " + (ore.definition.durability - ore.hits);
    }
    public bool HitOre(int id,int tier)
    {
        if(id<0||id>=ores.Count)return false;var ore=ores[id];
        if(tier<ore.definition.requiredTier||ore.hits>=ore.definition.durability||!Exposed(ore))return false;
        ore.hits++;
        if(ore.hits==ore.definition.durability)
        {
            ForestSounds.Play(ForestSoundId.OreBreak,transform.TransformPoint(ore.position));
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
        var mine=Excavated?GetComponent<ForestContinuousMine>():null;
        return new State{worldId=worldId,seed=seed,configuration=Configuration,excavated=Excavated,
            density=Field.Changes.Where(p=>mine==null||p.Value<mine.ExcavatedDensity(Field.Point(p.Key))-.0001f).OrderBy(p=>p.Key).Select(p=>new DensityChange{key=p.Key,density=p.Value}).ToArray(),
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
        DiscardEditedMeshes();
        Field.Changes.Clear();noSurface.Clear();streamBacklog=true;nextStreaming=0;
        // Digs saved before the tube existed may lie outside it, where nothing is drawn: they showed the void under the
        // map (user 2026-11-26). Only edits inside the dig zone come back.
        foreach(var d in state.density)if(d.density>0||Field.InDigZone(Field.Point(d.key)))Field.Changes.Add(d.key,Mathf.Min(d.density,Field.Original(Field.Point(d.key))));
        SetExcavated(state.excavated&&GetComponent<ForestContinuousMine>()!=null);if(Excavated)ApplyExcavation();
        foreach(var saved in state.ores){var ore=ores[saved.id];Remove(ore);ore.hits=saved.hits;ore.remaining=saved.remaining;ore.position=saved.position;}
        RetireOresOnPath();
        foreach(var key in chunks.Keys.ToArray())Rebuild(key);Physics.SyncTransforms();RefreshOres();
    }
    public static ForestVoxelWorld[] For(ForestGameSession game) => FindObjectsByType<ForestVoxelWorld>(FindObjectsSortMode.None).Where(w=>w.game==game).OrderBy(w=>w.worldId,StringComparer.Ordinal).ToArray();
    public static bool Matches(ForestGameSession game,State[] states)
    {
        if(states==null||states.Length==0)return true;var worlds=For(game);
        return states.Length==worlds.Length&&states.Select(s=>s.worldId).Distinct().Count()==states.Length&&states.All(s=>worlds.Any(w=>w.worldId==s.worldId&&(w.CanRestore(s)||w.Resettable)));
    }
    /// <summary>The main mine was resized on 2026-11-24 (user chose "광산만 새로"): an old dig state for it is dropped
    /// and the rest of the save still loads. Other worlds must match exactly.</summary>
    public bool Resettable=>GetComponent<ForestContinuousMine>()!=null;
    private static void Remove(Ore ore){if(ore.instance!=null){ore.instance.gameObject.SetActive(false);Dispose(ore.instance.gameObject);ore.instance=null;}}
    private static void Dispose(UnityEngine.Object value){if(value==null)return;if(Application.isPlaying)Destroy(value);else DestroyImmediate(value);}
    private static void DestroyChunk(GameObject go){if(go==null)return;if(!go.GetComponent<ForestVoxelChunk>().bakedMesh){var visual=go.GetComponent<MeshFilter>().sharedMesh;var collision=go.GetComponent<MeshCollider>().sharedMesh;Dispose(visual);if(collision!=visual)Dispose(collision);}go.SetActive(false);Dispose(go);}
    private void DiscardEditedMeshes()
    {
        foreach (var meshes in stagedGeometry.Values)
        {
            Dispose(meshes.Collision);
            Dispose(meshes.Visual);
        }
        stagedGeometry.Clear();
        pendingGeometry.Clear();
        pendingShade.Clear();
    }
    private void ClearInstances(){DiscardEditedMeshes();foreach(var chunk in GetComponentsInChildren<ForestVoxelChunk>(true))if(chunk.world==this&&!chunks.Values.Contains(chunk.gameObject))DestroyChunk(chunk.gameObject);foreach(var go in chunks.Values)DestroyChunk(go);chunks.Clear();foreach(var ore in ores)Remove(ore);}
    private void OnDestroy(){ClearInstances();}
}
