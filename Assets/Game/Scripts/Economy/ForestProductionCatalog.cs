using System;
using UnityEngine;

[Serializable]
public sealed class ForestProductionCatalog
{
    public enum Product { Saw, Water, Harvest, Collector, Cart, Store, Mill, TimberSale, Drone, Fleet, FarmSale }

    [Serializable]
    public sealed class Level
    {
        public string name;
        public string effect;
        public int price;
        public int rate;
        public int capacity;
        public float reach;
    }

    [Serializable]
    public sealed class Line
    {
        public string name;
        public Level[] levels;
    }

    public Line[] products;
    public int axeLogs, groundCapacity, farmCapacity;
    public float woodPriceMultiplier;
    public float collectionRange, sawReach, droneSpeed, droneBattery, chargeTime;
    public int droneWater;
    public float[] oreSaleMultipliers;

    public static ForestProductionCatalog Load()
    {
        var asset = Resources.Load<TextAsset>("Production/ForestProduction");
        return asset == null ? null : JsonUtility.FromJson<ForestProductionCatalog>(asset.text);
    }
}
