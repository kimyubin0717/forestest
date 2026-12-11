using System.Collections.Generic;
using UnityEngine;
using Product = ForestProductionCatalog.Product;

public sealed partial class ForestProduction
{
    private const float SaleDelay = .72f;
    private const int BasketStackLimit = 7;
    private const int MovingItemLimit = 10;
    private const float ViewDistanceSquared = 55f * 55f;
    private Transform timberBasket, produceBasket;
    private GameObject timberBasketPrefab, produceBasketPrefab;
    private bool shippingModelsRead;
    private float timberReadyAt = -1, farmReadyAt = -1;
    private readonly List<MovingItem> moving = new List<MovingItem>(MovingItemLimit);
    private readonly ItemView[] woodStack = new ItemView[BasketStackLimit];
    private readonly ItemView[] produceStack = new ItemView[BasketStackLimit];
    private readonly GameObject[] cropVisuals = new GameObject[ForestMarket.ItemCount];
    private readonly SaleNotice woodNotice = new SaleNotice();
    private readonly SaleNotice cropNotice = new SaleNotice();
    private bool cachedCropVisuals;
    private int timberLastSale, farmLastSale;

    private sealed class ItemView
    {
        public GameObject prefab;
        public Transform model;
        public float size;
    }

    private sealed class MovingItem
    {
        public ItemView view;
        public Vector3 from, to;
        public float age, duration, height, size;
    }

    private sealed class SaleNotice
    {
        public TextMesh label;
        public float age;
        public long amount;
    }

    private bool ShipsWood => state.timberSale && Level(Product.TimberSale) > 0;
    private bool ShipsCrops => state.farmSale && Level(Product.FarmSale) > 0;

    private void SyncShippingProps()
    {
        if (!shippingModelsRead)
        {
            timberBasketPrefab = Resources.Load<GameObject>("Production/TimberShippingBasket");
            produceBasketPrefab = Resources.Load<GameObject>("Production/ProduceShippingBasket");
            shippingModelsRead = true;
        }

        bool purchasedTimber = Level(Product.TimberSale) > 0;
        bool farmNeedsBasket = Level(Product.Drone) > 0 || Level(Product.FarmSale) > 0;
        var oldWoodCrate = TimberFixture(4);
        if (timberBasketPrefab != null && oldWoodCrate != null)
        {
            if (purchasedTimber && timberBasket == null)
                timberBasket = Instantiate(timberBasketPrefab, oldWoodCrate.position, oldWoodCrate.rotation, transform).transform;
            if (timberBasket != null) timberBasket.gameObject.SetActive(purchasedTimber);
            oldWoodCrate.gameObject.SetActive(false);
        }
        if (produceBasketPrefab != null && farmShipping != null)
        {
            if (farmNeedsBasket && produceBasket == null)
                produceBasket = Instantiate(produceBasketPrefab, farmShipping.transform.position, farmShipping.transform.rotation, transform).transform;
            if (produceBasket != null) produceBasket.gameObject.SetActive(farmNeedsBasket);
            farmShipping.SetActive(false);
        }
    }

    private Transform TimberFixture(int index) =>
        timberBuildings != null && timberBuildings.Length > index && timberBuildings[index] != null
            ? timberBuildings[index].transform : null;

    private bool Near(Vector3 point) => game.player != null &&
        (game.player.transform.position - point).sqrMagnitude <= ViewDistanceSquared;

    private Vector3 WoodBasketPoint => timberBasket != null
        ? timberBasket.TransformPoint(0, .39f, 0)
        : timberStation != null ? timberStation.position + Vector3.up * .42f : Vector3.zero;

    private Vector3 FarmBasketPoint => produceBasket != null
        ? produceBasket.TransformPoint(0, .34f, 0)
        : farmStation != null ? farmStation.position + Vector3.up * .38f : Vector3.zero;

    private Vector3 CollectorPoint
    {
        get
        {
            var fixture = TimberFixture(0);
            return fixture == null ? loadingArea.position + Vector3.up * .35f : fixture.TransformPoint(0, .42f, .13f);
        }
    }

    private void AnimateWoodIntake(int count, bool directToBasket)
    {
        if (count <= 0 || loadingArea == null || !Near(loadingArea.position)) return;
        int pieces = Mathf.Clamp((count + 3) / 4, 1, 3);
        for (int i = 0; i < pieces; i++)
        {
            float offset = i * .08f;
            var ground = PileGoal(i);
            FlyItem(logModel, ground, CollectorPoint, .36f, .29f, .48f, offset);
            if (directToBasket)
                FlyItem(logModel, CollectorPoint, WoodBasketPoint, .40f, .36f, .47f, offset + .34f);
        }
    }

    private void AnimateWoodCart(int count)
    {
        if (count <= 0 || loadingArea == null || !Near(loadingArea.position)) return;
        var cart = TimberFixture(1);
        var storage = TimberFixture(2);
        if (cart == null || storage == null) return;
        var cartPoint = cart.TransformPoint(0, .60f, 0);
        var storePoint = storage.TransformPoint(0, .58f, 0);
        FlyItem(logModel, CollectorPoint, cartPoint, .3f, .31f, .46f);
        FlyItem(logModel, cartPoint, storePoint, .38f, .28f, .46f, .28f);
        if (timberBasket != null && timberBasket.gameObject.activeSelf)
            FlyItem(logModel, storePoint, WoodBasketPoint, .36f, .27f, .45f, .64f);
    }

    private void FlyItem(GameObject prefab, Vector3 from, Vector3 to, float duration, float height, float size, float delay = 0)
    {
        if (prefab == null || !Near(to)) return;
        var slot = moving.Find(item => item.age >= item.duration);
        if (slot == null)
        {
            if (moving.Count == MovingItemLimit) return;
            slot = new MovingItem();
            moving.Add(slot);
        }

        slot.view = SetItem(slot.view, prefab, transform);
        slot.from = from;
        slot.to = to;
        slot.age = -delay;
        slot.duration = duration;
        slot.height = height;
        slot.size = size;
        slot.view.model.position = from;
        slot.view.model.gameObject.SetActive(delay <= 0);
    }

    private ItemView SetItem(ItemView view, GameObject prefab, Transform parent)
    {
        if (view != null && view.prefab == prefab) return view;
        if (view != null && view.model != null) { view.model.gameObject.SetActive(false); Destroy(view.model.gameObject); }
        var clone = Instantiate(prefab, parent).transform;
        clone.gameObject.SetActive(false);
        foreach (var collider in clone.GetComponentsInChildren<Collider>(true)) collider.enabled = false;
        foreach (var body in clone.GetComponentsInChildren<Rigidbody>(true)) body.isKinematic = true;
        foreach (var pickup in clone.GetComponentsInChildren<ForestResourcePickup>(true)) pickup.enabled = false;
        var bounds = new Bounds(clone.position, Vector3.zero);
        foreach (var renderer in clone.GetComponentsInChildren<Renderer>(true)) bounds.Encapsulate(renderer.bounds);
        return new ItemView { prefab = prefab, model = clone, size = Mathf.Max(.02f, Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z)) };
    }

    private void SetStackItem(ItemView[] items, int index, GameObject prefab, Transform basket, Vector3 offset, float size)
    {
        if (prefab == null)
        {
            if (items[index] != null) items[index].model.gameObject.SetActive(false);
            return;
        }

        var item = items[index] = SetItem(items[index], prefab, basket);
        item.model.localPosition = offset;
        item.model.localRotation = Quaternion.Euler(0f, 29f * index + 13f, index % 2 * 9f);
        item.model.localScale = Vector3.one * (size / item.size);
        item.model.gameObject.SetActive(true);
    }

    private GameObject CropVisual(ForestResource resource)
    {
        if (!cachedCropVisuals && game.farm != null && game.farm.Plants.Length > 0)
        {
            foreach (var crop in game.farm.Plants)
            {
                if (crop.Work == null) continue;
                var drop = crop.Work.GetComponent<ForestResourceYield>();
                if (drop != null && drop.dropPrefab != null) cropVisuals[(int)crop.item] = drop.dropPrefab;
            }
            cachedCropVisuals = true;
        }

        return cropVisuals[(int)resource];
    }

    private void DrawBasketLoads()
    {
        int timber = state.storedWood + (Value(Product.Cart) == null ? state.binWood : 0);
        int count = Mathf.Min(BasketStackLimit, timber);
        if (timberBasket != null && timberBasket.gameObject.activeSelf && Near(timberBasket.position))
            for (int i = 0; i < BasketStackLimit; i++)
                SetStackItem(woodStack, i, i < count ? logModel : null, timberBasket,
                    new Vector3((i % 3 - 1) * .25f, .25f + i / 3 * .14f, (i % 2 - .5f) * .25f), .56f);

        if (produceBasket != null && produceBasket.gameObject.activeSelf && Near(produceBasket.position))
        {
            int display = 0;
            for (int i = 0; i < state.cropStore.Length && display < BasketStackLimit; i++)
            {
                var item = (ForestResource)i;
                if (state.cropStore[i] == 0) continue;
                var prefab = CropVisual(item);
                int group = Mathf.Min(state.cropStore[i], BasketStackLimit - display);
                for (int j = 0; j < group; j++, display++)
                    SetStackItem(produceStack, display, prefab, produceBasket,
                        new Vector3((display % 3 - 1) * .23f, .27f + display / 3 * .105f, (display % 2 - .5f) * .24f), .28f);
            }
            for (int i = display; i < BasketStackLimit; i++) SetStackItem(produceStack, i, null, produceBasket, Vector3.zero, 0);
        }
    }

    private void TickShippingViews(float dt)
    {
        foreach (var item in moving)
        {
            if (item.age >= item.duration) continue;
            item.age += dt;
            if (item.age < 0) continue;
            float t = Mathf.Clamp01(item.age / item.duration);
            var model = item.view.model;
            model.gameObject.SetActive(t < 1);
            model.position = Vector3.Lerp(item.from, item.to, t) + Vector3.up * (Mathf.Sin(t * Mathf.PI) * item.height);
            model.rotation = Quaternion.Euler(t * 65f, t * 98f, t * 45f);
            model.localScale = Vector3.one * (item.size / item.view.size);
        }
        DrawBasketLoads();
        TickSaleNotice(woodNotice, WoodBasketPoint, dt);
        TickSaleNotice(cropNotice, FarmBasketPoint, dt);
    }

    private void TickSaleNotice(SaleNotice notice, Vector3 location, float dt)
    {
        if (notice.label == null || !notice.label.gameObject.activeSelf) return;
        notice.age += dt;
        if (notice.age >= 1.45f)
        {
            notice.label.gameObject.SetActive(false);
            notice.amount = 0;
            return;
        }
        var camera = game.tool != null ? game.tool.viewCamera : null;
        if (camera == null) return;
        notice.label.transform.SetPositionAndRotation(location + Vector3.up * (.63f + notice.age * .24f), camera.transform.rotation);
        notice.label.color = new Color(1f, .86f, .48f, Mathf.Clamp01((1.45f - notice.age) * 3f));
    }

    private void ShowSale(SaleNotice notice, Vector3 location, int proceeds)
    {
        if (!Near(location) || proceeds <= 0) return;
        if (notice.label == null)
        {
            var label = new GameObject("Shipping receipt").AddComponent<TextMesh>();
            label.transform.SetParent(transform, false);
            label.anchor = TextAnchor.MiddleCenter;
            label.fontSize = 64;
            label.characterSize = .052f;
            notice.label = label;
        }
        notice.amount += proceeds;
        notice.age = 0;
        notice.label.text = "+$" + notice.amount.ToString("N0");
        notice.label.gameObject.SetActive(true);
        ForestSounds.Play(ForestSoundId.TradeComplete, location, .35f, .035f);
    }

    private void TickShipments()
    {
        bool wood = ShipsWood && (state.storedWood > 0 || state.binWood > 0);
        bool crops = ShipsCrops && FarmStock > 0;
        if (wood && timberReadyAt < 0) timberReadyAt = runSeconds + SaleDelay;
        if (crops && farmReadyAt < 0) farmReadyAt = runSeconds + SaleDelay;
        if (!wood) timberReadyAt = -1;
        if (!crops) farmReadyAt = -1;
        if (wood && runSeconds >= timberReadyAt) SellWoodBasket();
        if (crops && runSeconds >= farmReadyAt) SellFarmBasket();
    }

    private void SellWoodBasket()
    {
        int before = game.Money;
        int limit = Value(Product.TimberSale).rate;
        int sold = game.shop.SellProduction(ForestResource.Wood, Mathf.Min(state.storedWood, limit));
        state.storedWood -= sold;
        if (sold < limit && (Value(Product.Cart) == null || state.storedWood >= StorageSpace))
        {
            int direct = game.shop.SellProduction(ForestResource.Wood, Mathf.Min(state.binWood, limit - sold));
            state.binWood -= direct;
        }
        timberReadyAt = runSeconds + SaleDelay;
        timberLastSale = game.Money - before;
        ShowSale(woodNotice, WoodBasketPoint, timberLastSale);
    }

    private void SellFarmBasket()
    {
        int before = game.Money;
        int remaining = Value(Product.FarmSale).rate;
        for (int i = 0; i < state.cropStore.Length && remaining > 0; i++)
        {
            var item = (ForestResource)i;
            int sold = game.shop.SellProduction(item, Mathf.Min(state.cropStore[i], remaining));
            state.cropStore[i] -= sold;
            remaining -= sold;
        }
        farmReadyAt = runSeconds + SaleDelay;
        farmLastSale = game.Money - before;
        ShowSale(cropNotice, FarmBasketPoint, farmLastSale);
    }

    private void ClearShippingViews()
    {
        timberReadyAt = farmReadyAt = -1;
        timberLastSale = farmLastSale = 0;
        foreach (var item in moving) { item.age = item.duration; item.view.model.gameObject.SetActive(false); }
        foreach (var item in woodStack) if (item != null) item.model.gameObject.SetActive(false);
        foreach (var item in produceStack) if (item != null) item.model.gameObject.SetActive(false);
        ClearSaleNotice(woodNotice);
        ClearSaleNotice(cropNotice);
    }

    private static void ClearSaleNotice(SaleNotice notice)
    {
        notice.amount = 0;
        if (notice.label != null) notice.label.gameObject.SetActive(false);
    }

    private bool CanLoadFarmBasket()
    {
        if (Level(Product.FarmSale) == 0 || FarmStock + PendingCargo() >= Catalog.farmCapacity) return false;
        for (int i = 0; i < ForestMarket.ItemCount; i++)
            if (ForestFarmProgress.IsCrop((ForestResource)i) && game.resources.Count((ForestResource)i) > 0) return true;
        return false;
    }

    private void LoadFarmBasket()
    {
        int remaining = Catalog.farmCapacity - FarmStock - PendingCargo();
        int loaded = 0;
        for (int i = 0; i < ForestMarket.ItemCount && remaining > 0; i++)
        {
            var item = (ForestResource)i;
            if (!ForestFarmProgress.IsCrop(item)) continue;
            int units = Mathf.Min(remaining, game.resources.Count(item));
            if (units <= 0 || !game.resources.Remove(item, units)) continue;
            state.cropStore[i] += units;
            remaining -= units;
            loaded += units;
        }
        if (loaded > 0)
        {
            game.Notify("출하 바구니에 작물 " + loaded + "개 담기");
            ForestSounds.Play(ForestSoundId.BasketLoad, FarmBasketPoint);
        }
    }
}
