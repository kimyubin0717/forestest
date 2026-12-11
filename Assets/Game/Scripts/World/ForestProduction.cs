using System;
using UnityEngine;
using UnityEngine.InputSystem;
using Product = ForestProductionCatalog.Product;

[DisallowMultipleComponent]
public sealed partial class ForestProduction : MonoBehaviour
{
    [Serializable]
    public sealed class State
    {
        public int[] levels = new int[11];
        public int[] cropStore = new int[ForestMarket.ItemCount];
        public int groundWood, binWood, storedWood, water = -1, modes = 3, zone;
        public bool timberSale = true, farmSale = true, dronesEnabled = true, millEnabled = true;
        public int[] flightCargo = new int[ForestMarket.ItemCount];
    }

    public ForestGameSession game;
    public ForestGiantTree giant;
    public Transform timberStation, farmStation, loadingArea;
    public GameObject chainsawModel, logModel, droneModel;
    public GameObject[] timberBuildings;
    public GameObject dock, farmShipping;
    public ForestProductionCatalog Catalog { get; private set; }
    private State state = new State();
    private const int PileSize = 12;
    private readonly Transform[] piles = new Transform[PileSize];
    private readonly float[] landed = new float[PileSize];
    private readonly Vector3?[] sawLandings = new Vector3?[PileSize];
    private int pileCursor;
    private float second, sawProgress, nextSawEffect;
    private float collectorCanTakeAt, nextGroundPickupAt;
    private float runSeconds;
    private bool millWorking;
    private Transform animatedSaw;
    private bool sawContact;
    private readonly int[] woodMinute = new int[60], farmMinute = new int[60];
    public int WoodPerMinute { get; private set; }
    public int FarmPerMinute { get; private set; }
    public int WoodStock => state.groundWood + state.binWood + state.storedWood;
    public int FarmStock => Sum(state.cropStore);
    public int StorageSpace => Value(Product.Store)?.capacity ?? 0;
    public bool Ready => game != null && Catalog != null;
    public bool SawTouching => sawContact;
    public bool SawPowered { get; private set; }

    private void Awake()
    {
        Catalog = ForestProductionCatalog.Load();
        if (game == null) game = GetComponentInParent<ForestGameSession>();
    }

    private void Start() => SyncBuildings();

    public int Level(Product item) => state.levels[(int)item];
    public ForestProductionCatalog.Level Value(Product item)
    {
        int level = Level(item);
        return Ready && level > 0 ? Catalog.products[(int)item].levels[level - 1] : null;
    }
    public ForestProductionCatalog.Level Next(Product item)
    {
        if (!Ready) return null;
        var line = Catalog.products[(int)item];
        return Level(item) < line.levels.Length ? line.levels[Level(item)] : null;
    }

    public string Requirement(Product product)
    {
        switch (product)
        {
            case Product.Saw: return game.HasTool(5) ? "" : "개량 도끼 필요";
            case Product.Water: return game.HasTool(ForestPlayerInventory.WateringCan) ? "" : "기본 물뿌리개 필요";
            case Product.Harvest: return game.HasTool(2) ? "" : "괭이 필요";
            case Product.Collector: return Level(Product.Saw) > 0 ? "" : "기본 전기톱 필요";
            case Product.Cart: return Level(Product.Collector) > 0 && Level(Product.Store) > 0 ? "" : "수집기와 저장고 필요";
            case Product.Store: return Level(Product.Collector) > 0 ? "" : "수집기 필요";
            case Product.Mill: return Level(Product.Cart) > 0 && Level(Product.Saw) >= 2 ? "" : "운반 수레와 강화 전기톱 필요";
            case Product.TimberSale: return Level(Product.Collector) > 0 ? "" : "통나무 수집기 필요";
            case Product.Drone: return Level(Product.Water) > 0 ? "" : "대형 물뿌리개 필요";
            case Product.Fleet: return Level(Product.Drone) >= 2 ? "" : "수확 드론 필요";
            case Product.FarmSale: return Level(Product.Water) > 0 ? "" : "대형 물뿌리개 필요";
            default: return "";
        }
    }

    public bool Buy(Product product)
    {
        if (!Ready || game.State != ForestGameSession.ScreenState.Shop || game.ActiveMerchant == null ||
            !game.ActiveMerchant.CanTrade(game) || Requirement(product) != "") return false;
        return Purchase(product);
    }

    public bool BuyFromFarmStation(Product product)
    {
        if (!Ready || game.State != ForestGameSession.ScreenState.Production || !FarmPanel ||
            product != Product.Drone && product != Product.Fleet && product != Product.FarmSale ||
            Requirement(product) != "") return false;
        return Purchase(product);
    }

    private bool Purchase(Product product)
    {
        var next = Next(product);
        if (next == null || !game.wallet.TrySpend(next.price)) return false;
        state.levels[(int)product]++;
        if (product == Product.Saw && !game.HasTool(ForestPlayerInventory.Chainsaw))
        {
            game.GrantTool(ForestPlayerInventory.Chainsaw);
            game.inventory.AssignEquipment(0, ForestPlayerInventory.Chainsaw);
        }
        SyncBuildings();
        ForestSounds.Play(ForestSoundId.TradeComplete);
        game.Notify(next.name + " · " + next.effect);
        return true;
    }

    private void SyncBuildings()
    {
        if (!Ready) return;
        if (timberBuildings != null)
            for (int i = 0; i < timberBuildings.Length && i < 5; i++)
                if (timberBuildings[i] != null) timberBuildings[i].SetActive(state.levels[3 + i] > 0);
        if (dock != null) dock.SetActive(true);
        if (farmShipping != null) farmShipping.SetActive(Level(Product.FarmSale) > 0);
        SyncShippingProps();
        if (game.inventory != null && game.tool != null && game.tool.toolPivot != null && chainsawModel != null &&
            !game.inventory.HasModel(ForestPlayerInventory.Chainsaw))
        {
            var model = Instantiate(chainsawModel, game.tool.toolPivot);
            model.name = "Production Chainsaw";
            model.SetActive(false);
            game.inventory.toolModels[ForestPlayerInventory.Chainsaw] = model;
            animatedSaw = model.transform;
            AddSawGrip(animatedSaw, "Grip_Left", new Vector3(-.105f, .396f, .033f));
            AddSawGrip(animatedSaw, "Grip_Right", new Vector3(0f, .166f, -.365f));
        }
    }

    private static void AddSawGrip(Transform saw, string name, Vector3 position)
    {
        var grip = new GameObject(name).transform;
        grip.SetParent(saw, false);
        grip.localPosition = position;
    }

    private void Update()
    {
        if (!Ready || !game.IsPlaying)
        {
            overlay = false;
            StopSaw();
            return;
        }
        float dt = Time.deltaTime;
        runSeconds += dt;
        if (game.CanControl) TickSaw(dt);
        else StopSaw();
        TickFarmInput();
        TickDroneFleet(dt);
        TickPiles(dt);
        bool touchesGroundWood = TouchesGroundWood();
        if (touchesGroundWood && game.CanControl && Time.time >= nextGroundPickupAt)
        {
            int pickedUp = CollectGroundWood();
            nextGroundPickupAt = Time.time + (pickedUp > 0 ? .2f : 1f);
        }
        if (millWorking && state.millEnabled && state.storedWood < StorageSpace && timberBuildings.Length > 3 &&
            timberBuildings[3] != null && timberBuildings[3].activeInHierarchy &&
            (game.player.transform.position - timberBuildings[3].transform.position).sqrMagnitude < 400f)
            ForestSounds.Loop(this, ForestSoundId.TimberMillLoop, timberBuildings[3].transform.position, .58f);
        second += dt;
        if (second >= 1f)
        {
            second -= 1f;
            RotateProductionWindow();
            TickTimberAutomation(touchesGroundWood);
        }
        TickShipments();
        TickShippingViews(dt);
    }

    private void RotateProductionWindow()
    {
        int next = (Mathf.FloorToInt(runSeconds) + 1) % woodMinute.Length;
        WoodPerMinute -= woodMinute[next];
        FarmPerMinute -= farmMinute[next];
        woodMinute[next] = farmMinute[next] = 0;
    }

    private void Track(int n, bool wood)
    {
        if (n == 0) return;
        int index = Mathf.FloorToInt(runSeconds) % woodMinute.Length;
        if (wood) { woodMinute[index] += n; WoodPerMinute += n; }
        else { farmMinute[index] += n; FarmPerMinute += n; }
    }

    private void TickSaw(float dt)
    {
        var tool = game.tool;
        var level = Value(Product.Saw);
        if (level == null || tool == null || tool.view == null || !tool.view.CursorCaptured || !tool.Equipped ||
            game.SelectedSlot != ForestPlayerInventory.Chainsaw || ForestVehicle.Mounted(game) != null ||
            Mouse.current == null || !Mouse.current.leftButton.isPressed)
        {
            StopSaw();
            return;
        }

        SawPowered = true;
        Transform camera = tool.viewCamera.transform;
        bool aimed = Physics.Raycast(camera.position, camera.forward, out RaycastHit hit, Catalog.sawReach,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        sawContact = aimed && hit.collider.GetComponentInParent<ForestGiantTree>() == giant;
        if (!sawContact && animatedSaw != null &&
            Physics.Linecast(camera.position, animatedSaw.TransformPoint(new Vector3(0,.18f,.79f)), out hit,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            sawContact = hit.collider.GetComponentInParent<ForestGiantTree>() == giant;
        ForestSounds.Loop(this, ForestSoundId.ChainsawRunLoop, volume: sawContact ? .88f : .62f,
            pitch: sawContact ? .96f : 1.02f);
        if (!sawContact)
        {
            sawProgress = 0;
            return;
        }
        sawProgress += dt * level.rate;
        int units = Mathf.FloorToInt(sawProgress);
        if (units == 0) return;
        sawProgress -= units;
        ProduceWood(units, hit.point, hit.normal);
    }

    private void StopSaw()
    {
        SawPowered = false;
        sawProgress = 0;
        sawContact = false;
    }

    public int ProduceWood(int units, Vector3 point, Vector3 normal)
    {
        if (!Ready || !game.IsPlaying || units <= 0) return 0;
        int n = Mathf.Min(units, Mathf.Max(0, Catalog.groundCapacity - state.groundWood));
        if (n <= 0)
        {
            if (Time.time >= nextSawEffect) { game.Notify("통나무 더미가 가득 찼습니다"); nextSawEffect = Time.time + 1; }
            return 0;
        }
        state.groundWood += n;
        collectorCanTakeAt = Time.time + 1.2f;
        game.quests?.Record("woodwork");
        Track(n, true);
        if (Time.time >= nextSawEffect)
        {
            nextSawEffect = Time.time + .19f;
            ForestWorkEffects.Play(ForestWorkEffects.Effect.Wood, point, normal, Mathf.Min(1.8f, .85f + .12f * units));
            if (!sawContact) ForestSounds.Play(ForestSoundId.AxeHit, point, .88f, .025f);
            DropVisual(point, sawContact);
        }
        return n;
    }

    private void DropVisual(Vector3 position, bool fromSaw = false)
    {
        if (logModel == null || loadingArea == null || game.player == null ||
            (game.player.transform.position-position).sqrMagnitude > 55 * 55) return;
        int index = pileCursor++ % Mathf.Clamp(state.groundWood, 1, PileSize);
        sawLandings[index] = fromSaw ? SawLanding(position, index) : (Vector3?)null;
        if (piles[index] == null) piles[index] = Instantiate(logModel, loadingArea).transform;
        var pile = piles[index];
        pile.gameObject.SetActive(true);
        pile.position = position;
        landed[index] = Time.time + .55f;
    }

    private Vector3 SawLanding(Vector3 cut, int index)
    {
        Vector3 feet = game.player.transform.position;
        Vector3 towardTree = Vector3.ProjectOnPlane(cut - feet, Vector3.up);
        Vector3 sideways = Vector3.Cross(Vector3.up, towardTree).normalized;
        Vector3 target = feet + towardTree * .55f + sideways * ((index % 3 - 1) * .16f);
        float top = Mathf.Max(cut.y, feet.y) + .35f;
        float floor = feet.y;
        float nearest = float.PositiveInfinity;
        foreach (RaycastHit hit in Physics.RaycastAll(new Vector3(target.x, top, target.z), Vector3.down,
            top - feet.y + 2f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
        {
            if (hit.distance >= nearest || hit.normal.y < .45f || hit.transform.IsChildOf(game.player.transform) ||
                hit.collider.GetComponentInParent<ForestGiantTree>() != null) continue;
            nearest = hit.distance;
            floor = hit.point.y;
        }
        target.y = floor + .06f + index / 3 * .09f;
        return target;
    }

    private Vector3 PileGoal(int i) => sawLandings[i] ?? loadingArea.TransformPoint(PileOffset(i));

    private Vector3 PileOffset(int i) => new Vector3((i % 4 - 1.5f) * .53f, .06f + i / 8 * .14f, (i % 8 / 4 - .5f) * .7f);

    private void TickPiles(float dt)
    {
        if (loadingArea == null) return;
        for (int i = 0; i < PileSize; i++)
        {
            bool visible = i < Mathf.Min(PileSize, state.groundWood);
            if (piles[i] == null && visible && logModel != null)
                piles[i] = Instantiate(logModel, loadingArea).transform;
            if (piles[i] == null) continue;
            Transform pile = piles[i];
            var goal = PileGoal(i);
            bool falling = Time.time < landed[i];
            if (pile.gameObject.activeSelf != (visible || falling)) pile.gameObject.SetActive(visible || falling);
            if (!visible && !falling)
            {
                landed[i] = 0;
                sawLandings[i] = null;
                continue;
            }
            if (falling)
            {
                pile.position = Vector3.Lerp(pile.position, goal, Mathf.Min(1, 8 * dt));
                pile.Rotate(180 * dt, 125 * dt, 48 * dt);
            }
            else
            {
                if (landed[i] > 0)
                    ForestSounds.Play(ForestSoundId.LogSettle, goal, .55f, .018f);
                landed[i] = 0;
                pile.position = goal;
                pile.localRotation = Quaternion.Euler(0, i * 28, 0);
            }
        }
    }

    private void TickTimberAutomation(bool touchesGroundWood)
    {
        millWorking = false;
        if (giant == null || !giant.gameObject.activeInHierarchy) return;
        var mill = Value(Product.Mill);
        var collector = Value(Product.Collector);
        var cart = Value(Product.Cart);
        // Give cut logs time to land and give the nearby player first chance to pick them up.
        if (collector != null && !touchesGroundWood && Time.time >= collectorCanTakeAt)
        {
            int collected = Mathf.Min(state.groundWood, Mathf.Max(0, collector.capacity - state.binWood));
            if (mill == null || !state.millEnabled) collected = Mathf.Min(collector.rate, collected);
            state.groundWood -= collected;
            state.binWood += collected;
            AnimateWoodIntake(collected, ShipsWood && cart == null);
            if (collected > 0 && loadingArea != null && Near(loadingArea.position))
                ForestSounds.Play(ForestSoundId.TimberMove, CollectorPoint, .39f, .025f);
        }
        if (cart != null)
        {
            int moved = Mathf.Min(cart.rate, Mathf.Min(state.binWood, Mathf.Max(0, StorageSpace - state.storedWood)));
            state.binWood -= moved;
            state.storedWood += moved;
            AnimateWoodCart(moved);
            if (moved > 0 && state.storedWood == moved && ShipsWood)
                timberReadyAt = runSeconds + 1.05f;
        }

        // Newly cut logs get a visible drop before the next intake tick.
        if (mill != null && state.millEnabled && state.storedWood < StorageSpace)
        {
            int n = Mathf.Min(mill.rate, Mathf.Max(0, Catalog.groundCapacity - state.groundWood));
            state.groundWood += n;
            Track(n, true);
            millWorking = n > 0;
            var machine = TimberFixture(3);
            if (n > 0 && machine != null)
            {
                int visualDrops = Mathf.Min(3, n);
                for (int i = 0; i < visualDrops; i++) DropVisual(machine.TransformPoint((i - 1) * .4f, .88f + i * .08f, .37f));
            }
        }
    }

    private static int Sum(int[] values)
    {
        int total = 0;
        foreach (int value in values) total += value;
        return total;
    }

    public bool Interact(Transform camera)
    {
        if (!Ready || camera == null) return false;
        if (GroundWoodInReach(camera))
        {
            CollectGroundWood();
            return true;
        }
        return TryPanel(camera, timberBasket != null && timberBasket.gameObject.activeSelf ? timberBasket : null, false) ||
            TryPanel(camera, produceBasket != null && produceBasket.gameObject.activeSelf ? produceBasket : null, true) ||
            TryPanel(camera, timberStation, false) || TryPanel(camera, farmStation, true);
    }

    private bool TouchesGroundWood()
    {
        if (state.groundWood <= 0 || game.player == null) return false;
        Vector3 feet = game.player.transform.position;
        for (int i = 0; i < Mathf.Min(PileSize, state.groundWood); i++)
        {
            var pile = piles[i];
            if (pile == null || !pile.gameObject.activeInHierarchy || Time.time < landed[i]) continue;
            Vector3 delta = pile.position - feet;
            if (Mathf.Abs(delta.y) <= .65f && delta.x * delta.x + delta.z * delta.z <= .85f * .85f)
                return true;
        }
        return false;
    }

    private int CollectGroundWood()
    {
        int received = game.resources.Add(ForestResource.Wood, state.groundWood);
        state.groundWood -= received;
        if (received > 0) game.quests?.Record("woodcollected");
        if (received == 0) game.Notify("가방이 가득 찼습니다");
        return received;
    }

    private bool GroundWoodInReach(Transform camera)
    {
        if (state.groundWood <= 0 || loadingArea == null) return false;
        Vector3 handHeight = camera.position - Vector3.up;
        float reach = Catalog.collectionRange;
        if ((handHeight - loadingArea.position).sqrMagnitude <= reach * reach) return true;
        for (int i = 0; i < Mathf.Min(state.groundWood, PileSize); i++)
            if (sawLandings[i] is Vector3 landing && (handHeight - landing).sqrMagnitude <= reach * reach)
                return true;
        return false;
    }

    public bool FarmPanel { get; private set; }
    private bool TryPanel(Transform camera, Transform station, bool farm)
    {
        if (!LooksAt(camera, station)) return false;
        FarmPanel = farm;
        game.OpenProduction();
        return true;
    }

    private static bool LooksAt(Transform camera, Transform station)
    {
        if (camera == null || station == null) return false;
        Vector3 direction = station.position + Vector3.up * .65f - camera.position;
        return direction.sqrMagnitude <= 3.7f * 3.7f && Vector3.Dot(direction.normalized, camera.forward) >= .47f;
    }

    public string Hint(Transform camera)
    {
        if (!Ready || camera == null) return null;
        if (GroundWoodInReach(camera))
            return "E · 통나무 묶음 " + state.groundWood + "개 줍기";
        if (timberBasket != null && timberBasket.gameObject.activeSelf && LooksAt(camera, timberBasket)) return "E · 목재 출하 바구니";
        if (produceBasket != null && produceBasket.gameObject.activeSelf && LooksAt(camera, produceBasket)) return "E · 농산물 바구니";
        if (LooksAt(camera, timberStation)) return "E · 숲 작업 일지";
        if (LooksAt(camera, farmStation)) return "E · 농장 관리대";
        if (giant != null && (camera.position-giant.transform.position).sqrMagnitude < 64 &&
            Physics.Raycast(camera.position,camera.forward,out var hit,6f) && hit.collider.GetComponentInParent<ForestGiantTree>() == giant)
            return "거대 나무 · " + (Level(Product.Saw)>0 ? "도끼 좌클릭 · 전기톱 좌클릭 유지" : "도끼 좌클릭 · 개량 도끼는 더 많이 수확");
        return null;
    }

    public State Capture()
    {
        var copy = JsonUtility.FromJson<State>(JsonUtility.ToJson(state));
        copy.flightCargo = new int[ForestMarket.ItemCount];
        foreach (var drone in fleet)
            if (drone != null && drone.cargo > 0) copy.flightCargo[(int)drone.item] += drone.cargo;
        return copy;
    }

    public static bool Valid(State data)
    {
        if (data == null) return true;
        int[] max = {3,3,2,1,1,1,1,1,3,2,1};
        if (data.levels == null || data.levels.Length != max.Length) return false;
        for (int i = 0; i < max.Length; i++) if (data.levels[i] < 0 || data.levels[i] > max[i]) return false;
        if (!ValidStock(data.cropStore) || !ValidStock(data.flightCargo)) return false;
        return data.groundWood >= 0 && data.groundWood <= 10000 && data.binWood >= 0 && data.binWood <= 10000 &&
            data.storedWood >= 0 && data.storedWood <= 10000 && data.water >= -1 && data.water <= 1000 &&
            data.modes >= 0 && data.modes <= 7 && data.zone >= 0 && data.zone <= 8;
    }

    private static bool ValidStock(int[] stock)
    {
        if (stock == null || stock.Length != ForestMarket.ItemCount) return false;
        for (int i = 0; i < stock.Length; i++)
            if (stock[i] < 0 || stock[i] > 10000 || stock[i] > 0 && !ForestFarmProgress.IsCrop((ForestResource)i)) return false;
        return true;
    }

    public void Restore(State saved)
    {
        StopSaw();
        millWorking = false;
        CancelFleet(true);
        state = saved == null ? new State() : JsonUtility.FromJson<State>(JsonUtility.ToJson(saved));
        state.modes &= 3; // Older saves may have the retired automation flag.
        for (int i = 0; i < state.cropStore.Length; i++)
        {
            state.cropStore[i] += state.flightCargo[i];
            state.flightCargo[i] = 0;
        }
        Array.Clear(woodMinute, 0, woodMinute.Length);
        Array.Clear(farmMinute, 0, farmMinute.Length);
        WoodPerMinute = FarmPerMinute = pileCursor = 0;
        Array.Clear(landed, 0, landed.Length);
        Array.Clear(sawLandings, 0, sawLandings.Length);
        foreach (var pile in piles) if (pile != null) pile.gameObject.SetActive(false);
        second = runSeconds = nextSawEffect = collectorCanTakeAt = nextGroundPickupAt = 0;
        ClearShippingViews();
        giant?.ResetContact();
        ClearFarmCache();
        SyncBuildings();
    }
}
