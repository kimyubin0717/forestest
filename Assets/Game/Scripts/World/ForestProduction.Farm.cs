using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Product = ForestProductionCatalog.Product;

public sealed partial class ForestProduction
{
    private enum Task { Idle, Water, Harvest, Return, Charge }

    private sealed class Drone
    {
        public Transform model;
        public Transform[] rotors;
        public ItemView cargoView;
        public ForestCropPlant crop;
        public Task task;
        public int water, cargo;
        public ForestResource item;
        public float charge, nextSearch, timer;
    }

    private readonly Drone[] fleet = new Drone[3];
    private readonly HashSet<ForestCropPlant> reserved = new HashSet<ForestCropPlant>();
    private ForestCropPlant[] crops;
    private float[] columns, rows;
    private Vector2Int[] coordinates;
    private Mesh previewMesh;
    private Material previewMaterial;
    private readonly List<ForestCropPlant> selection = new List<ForestCropPlant>(49);
    private int[] cropAmounts;
    private Vector3 wateringCenter;
    private System.Comparison<ForestCropPlant> compareWatering;
    private float fieldY = 1;
    private bool overlay;

    private void ClearFarmCache()
    {
        crops = null;
        reserved.Clear();
    }

    private void CacheFarm()
    {
        if (crops != null || game.farm == null) return;
        crops = game.farm.Plants;
        columns = crops.Select(p => GridPosition(p.transform.position.x)).Distinct().OrderBy(x => x).ToArray();
        rows = crops.Select(p => GridPosition(p.transform.position.z)).Distinct().OrderBy(x => x).ToArray();
        coordinates = crops.Select(p => new Vector2Int(GridIndex(columns,p.transform.position.x),GridIndex(rows,p.transform.position.z))).ToArray();
        cropAmounts = crops.Select(p => p.Work.GetComponent<ForestResourceYield>()?.amount ?? 0).ToArray();
        if (crops.Length > 0) fieldY = crops.Max(p => p.transform.position.y);
    }

    private static float GridPosition(float x) => Mathf.Round(x * 2) * .5f;
    private static int GridIndex(float[] list, float value)
    {
        int best = 0;
        for (int i = 1; i < list.Length; i++)
            if (Mathf.Abs(list[i] - value) < Mathf.Abs(list[best] - value)) best = i;
        return best;
    }

    public bool ToolWater()
    {
        var upgrade = Value(Product.Water);
        if (upgrade == null) return false;
        if (!PickPlots(upgrade.rate, upgrade.reach))
        {
            game.Notify("물을 줄 빈 밭을 바라보고 좌클릭하세요");
            return true;
        }

        int watered = 0;
        foreach (var crop in selection)
            if (crop.TryProductionWater(game, false)) watered++;
        if (watered > 0)
        {
            game.tool.presentation?.PourWater();
            ForestSounds.Play(ForestSoundId.Water, game.tool.transform.position);
        }
        if (watered == 0) game.Notify("물 줄 제철 밭이 없습니다");
        return true;
    }

    private bool PickPlots(int count, float range)
    {
        selection.Clear();
        CacheFarm();
        if (crops == null || crops.Length == 0 || game.tool == null || game.tool.viewCamera == null) return false;
        var camera = game.tool.viewCamera.transform;
        if (!Physics.Raycast(camera.position, camera.forward, out var hit, range,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) return false;
        Vector3 point = hit.point;
        int x = GridIndex(columns, point.x);
        int z = GridIndex(rows, point.z);
        if (Mathf.Abs(columns[x] - point.x) > 4f || Mathf.Abs(rows[z] - point.z) > 4f) return false;
        int radius = count / 2;
        for (int i = 0; i < crops.Length; i++)
            if (crops[i] != null && crops[i].NeedsProductionWater && crops[i].ProductionInSeason(game) &&
                Mathf.Abs(coordinates[i].x - x) <= radius && Mathf.Abs(coordinates[i].y - z) <= radius)
                selection.Add(crops[i]);
        if (selection.Count > count)
        {
            wateringCenter = point;
            if (compareWatering == null) compareWatering = CompareWateringDistance;
            selection.Sort(compareWatering);
            selection.RemoveRange(count, selection.Count - count);
        }
        return selection.Count > 0;
    }

    private int CompareWateringDistance(ForestCropPlant a, ForestCropPlant b) =>
        (a.transform.position - wateringCenter).sqrMagnitude.CompareTo((b.transform.position - wateringCenter).sqrMagnitude);

    private void TickFarmInput()
    {
        overlay = false;
        if (!game.CanControl || game.tool == null || game.tool.view == null || !game.tool.view.CursorCaptured ||
            !game.tool.Equipped || ForestVehicle.Mounted(game) != null) return;
        var upgrade = Value(Product.Water);
        if (game.SelectedSlot == ForestPlayerInventory.WateringCan && upgrade != null)
            overlay = PickPlots(upgrade.rate, upgrade.reach);
    }

    public bool HarvestWithHoe(ForestCropPlant target)
    {
        var upgrade = Value(Product.Harvest);
        if (target == null || !target.CanProductionHarvest(game) || upgrade == null) return false;
        CacheFarm();
        if (crops == null) return false;

        Vector3 center = target.transform.position;
        float reachSquared = upgrade.reach * upgrade.reach;
        var nearby = crops.Where(crop => crop != null && crop.CanProductionHarvest(game) &&
            (crop.transform.position - center).sqrMagnitude <= reachSquared)
            .OrderBy(crop => crop == target ? -1f : (crop.transform.position - center).sqrMagnitude);
        int plots = 0;
        foreach (var crop in nearby)
        {
            if (reserved.Contains(crop) || !crop.CanProductionHarvest(game)) continue;
            var yield = crop.Work.GetComponent<ForestResourceYield>();
            if (yield == null || yield.amount <= 0) continue;
            bool bag = game.resources.CanAdd(crop.item, yield.amount);
            if (!bag && (Level(Product.Drone) == 0 || FarmStock + yield.amount > Catalog.farmCapacity)) continue;
            if (!crop.Work.TryProductionHarvest()) continue;
            if (bag) game.resources.Add(crop.item, yield.amount);
            else state.cropStore[(int)crop.item] += yield.amount;
            Track(yield.amount, false);
            if (++plots == upgrade.rate) break;
        }
        if (plots == 0) game.Notify("수확 가능한 제철 작물이나 보관 공간이 없습니다");
        return true;
    }

    private void LateUpdate()
    {
        if (!overlay || !game.CanControl) return;
        if (previewMesh == null)
        {
            previewMesh = new Mesh {name = "Production plot preview"};
            previewMesh.vertices = new[] {new Vector3(-.5f,0,-.5f),new Vector3(-.5f,0,.5f),new Vector3(.5f,0,.5f),new Vector3(.5f,0,-.5f)};
            previewMesh.triangles = new[] {0,1,2,0,2,3};
            Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null) return;
            previewMaterial = new Material(shader);
            previewMaterial.SetColor("_BaseColor",new Color(.28f,.82f,.62f,.28f));
            previewMaterial.SetFloat("_Surface",1);
            previewMaterial.SetFloat("_SrcBlend",(float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            previewMaterial.SetFloat("_DstBlend",(float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            previewMaterial.SetFloat("_ZWrite",0);
            previewMaterial.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            previewMaterial.renderQueue = 3000;
        }
        if (previewMaterial == null) return;
        foreach (var crop in selection)
        {
            var p = crop.transform.position;
            var b = crop.Work.workCollider.bounds;
            Graphics.DrawMesh(previewMesh, Matrix4x4.TRS(p + Vector3.up * .045f, Quaternion.identity,
                new Vector3(Mathf.Max(.85f,b.size.x),1,Mathf.Max(.85f,b.size.z))), previewMaterial, 0, game.tool.viewCamera);
        }
    }

    private int FleetCount => Level(Product.Drone) == 0 ? 0 : Level(Product.Fleet) + 1;

    private void TickDroneFleet(float dt)
    {
        if (farmStation == null || droneModel == null) return;
        CacheFarm();
        int count = FleetCount;
        for (int i = 0; i < count; i++)
        {
            Drone drone = fleet[i];
            if (drone == null || drone.model == null)
            {
                if (drone != null)
                {
                    Release(drone);
                    if (drone.cargo > 0) state.cropStore[(int)drone.item] += drone.cargo;
                }
                Transform model = Instantiate(droneModel, farmStation).transform;
                var rotor = model.GetComponentsInChildren<Transform>().Where(t => t.name.StartsWith("SM_Rotor")).ToArray();
                drone = fleet[i] = new Drone { model = model, rotors = rotor, water = Catalog.droneWater, charge = Catalog.droneBattery,
                    nextSearch = Time.time + i * .27f };
                drone.model.position = Berth(i);
            }
            if (!drone.model.gameObject.activeInHierarchy)
            {
                Release(drone);
                drone.task = Task.Idle;
                continue;
            }
            TickDrone(drone, i, dt);
        }
    }

    private Vector3 Berth(int i)
    {
        float x = i == 0 ? 0 : i == 1 ? 1.65f : -1.65f;
        float padHeight = i == 0 ? .345f : .025f;
        return farmStation.TransformPoint(new Vector3(x, padHeight, .27f));
    }

    private void TickDrone(Drone drone, int i, float dt)
    {
        if ((!state.dronesEnabled || drone.charge <= 7f || drone.water == 0 && (state.modes & 1) != 0) &&
            drone.task != Task.Return && drone.task != Task.Charge)
        {
            Release(drone);
            drone.task = Task.Return;
        }

        switch (drone.task)
        {
            case Task.Idle:
                if (state.dronesEnabled && Time.time >= drone.nextSearch)
                {
                    drone.nextSearch = Time.time + 1.1f + i * .17f;
                    FindTask(drone, i);
                }
                return;
            case Task.Charge:
                if (drone.cargo > 0 && FarmStock + drone.cargo > Catalog.farmCapacity) return;
                if (drone.cargo > 0) UnloadCrop(drone);
                drone.timer -= dt;
                if (drone.timer <= 0)
                {
                    drone.charge = Catalog.droneBattery;
                    drone.water = Catalog.droneWater;
                    drone.task = Task.Idle;
                }
                return;
        }

        if ((game.player.transform.position - drone.model.position).sqrMagnitude < 400f)
            ForestSounds.Loop(drone, ForestSoundId.DroneRotorLoop, drone.model.position, .46f, 1f + i * .018f);
        foreach (var rotor in drone.rotors) if (rotor != null) rotor.Rotate(Vector3.up,dt * 1440,Space.World);
        drone.charge = Mathf.Max(0, drone.charge - dt);

        if (drone.task == Task.Return)
        {
            if (drone.cargo > 0 && produceBasket != null && produceBasket.gameObject.activeSelf &&
                FarmStock + drone.cargo <= Catalog.farmCapacity)
            {
                var dropOff = FarmBasketPoint + Vector3.up * (1.02f + .22f * i);
                dropOff += produceBasket.right * ((i - 1) * .25f);
                if (!Fly(drone, dropOff, i, dt)) return;
                UnloadCrop(drone);
                return;
            }
            if (!Fly(drone, Berth(i), i, dt)) return;
            drone.task = Task.Charge;
            drone.timer = Catalog.chargeTime;
            return;
        }

        if (drone.crop == null || drone.crop.Work == null || !drone.crop.Work.isActiveAndEnabled)
        {
            Release(drone);
            drone.task = Task.Return;
            return;
        }

        var point = drone.crop.transform.position + Vector3.up * (2.2f + i * .15f);
        if (!Fly(drone, point, i, dt)) return;
        if (drone.task == Task.Water && drone.water > 0 && drone.crop.TryProductionWater(game, true))
        {
            drone.water--;
            if (game.player != null && (game.player.transform.position - point).sqrMagnitude <= 65f*65f)
                ForestWorkEffects.PlayDroneSpray(drone.model.position - Vector3.up*.08f);
        }
        else if (drone.task == Task.Harvest && drone.crop.CanProductionHarvest(game))
        {
            var yield = drone.crop.Work.GetComponent<ForestResourceYield>();
            if (yield != null && yield.amount > 0 && FarmStock + PendingCargo() + yield.amount <= Catalog.farmCapacity &&
                drone.crop.Work.TryProductionHarvest())
            {
                drone.item = drone.crop.item;
                drone.cargo = yield.amount;
                AttachCropCargo(drone);
                Track(yield.amount, false);
            }
        }
        Release(drone);
        if (drone.cargo > 0) drone.task = Task.Return;
        else if (!FindTask(drone,i)) drone.task = Task.Return;
    }

    private void AttachCropCargo(Drone drone)
    {
        var prefab = CropVisual(drone.item);
        if (prefab == null) return;
        var view = drone.cargoView = SetItem(drone.cargoView, prefab, drone.model);
        view.model.localPosition = new Vector3(0, -.18f, 0);
        view.model.localScale = Vector3.one * (.30f / view.size);
        view.model.gameObject.SetActive(true);
    }

    private void UnloadCrop(Drone drone)
    {
        int amount = drone.cargo;
        var prefab = CropVisual(drone.item);
        if (drone.cargoView != null) drone.cargoView.model.gameObject.SetActive(false);
        FlyItem(prefab, drone.model.position - Vector3.up * .18f, FarmBasketPoint, .39f, .13f, .28f);
        state.cropStore[(int)drone.item] += amount;
        drone.cargo = 0;
    }

    private bool Fly(Drone drone, Vector3 destination, int i, float dt)
    {
        Vector3 p = drone.model.position;
        float cruise = fieldY + 5.2f + i * .8f;
        Vector2 horizontal = new Vector2(destination.x-p.x, destination.z-p.z);
        Vector3 goal = horizontal.sqrMagnitude > .09f ?
            p.y < cruise - .15f ? new Vector3(p.x,cruise,p.z) : new Vector3(destination.x,cruise,destination.z) : destination;
        Vector3 offset = goal - p;
        if (new Vector2(offset.x,offset.z).sqrMagnitude > .06f)
            drone.model.rotation = Quaternion.Slerp(drone.model.rotation,Quaternion.LookRotation(new Vector3(offset.x,0,offset.z)),dt*4);
        drone.model.position = Vector3.MoveTowards(p, goal, Catalog.droneSpeed * (Level(Product.Drone) == 3 ? 1.25f : 1f) * dt);
        return (drone.model.position - destination).sqrMagnitude < .019f;
    }

    private int PendingCargo()
    {
        int n = 0;
        foreach (var drone in fleet) if (drone != null) n += drone.cargo;
        return n;
    }

    private bool FindTask(Drone drone, int index)
    {
        if (crops == null) return false;
        if (drone.charge <= 7 || drone.water == 0 && (state.modes & 1) != 0) return false;
        int level = Level(Product.Drone);
        int free = Catalog.farmCapacity - FarmStock - PendingCargo();
        Task priority = Task.Idle;
        float best = float.MaxValue;
        ForestCropPlant target = null;
        for (int i = 0; i < crops.Length; i++)
        {
            var crop = crops[i];
            if (crop == null || crop.Work == null || !crop.Work.isActiveAndEnabled || reserved.Contains(crop) || !crop.ProductionInSeason(game)) continue;
            if (state.zone > 0)
            {
                int zone = (coordinates[i].x < columns.Length / 2 ? 0 : 1) + Mathf.Min(3, coordinates[i].y / 3) * 2 + 1;
                if (zone != state.zone) continue;
            }
            Task next;
            if ((state.modes & 1) != 0 && drone.water > 0 && crop.NeedsProductionWater) next = Task.Water;
            else if ((state.modes & 2) != 0 && level >= 2 && crop.Mature && cropAmounts[i] > 0 && cropAmounts[i] <= free) next = Task.Harvest;
            else continue;
            float distance = (drone.model.position-crop.transform.position).sqrMagnitude;
            if (target != null && (next > priority || next == priority && distance >= best)) continue;
            target = crop;
            priority = next;
            best = distance;
        }
        if (target == null) return false;
        drone.crop = target;
        drone.task = priority;
        return reserved.Add(target);
    }

    private void Release(Drone drone)
    {
        if (drone.crop != null) reserved.Remove(drone.crop);
        drone.crop = null;
    }

    private void CancelFleet(bool reset)
    {
        for (int i = 0; i < fleet.Length; i++)
        {
            var drone = fleet[i];
            if (drone == null) continue;
            Release(drone);
            if (!reset) { drone.task = Task.Return; continue; }
            if (drone.model != null)
            {
                drone.model.gameObject.SetActive(false);
                Destroy(drone.model.gameObject);
            }
            fleet[i] = null;
        }
        reserved.Clear();
    }

    private void OnDestroy()
    {
        if (previewMaterial != null) Destroy(previewMaterial);
        if (previewMesh != null) Destroy(previewMesh);
    }
}
