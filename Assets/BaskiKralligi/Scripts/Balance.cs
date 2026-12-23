using System;
using UnityEngine;

namespace BaskiKralligi
{
    /// <summary>Oyunun bütün dengesi burada. Unity'de Settings/Denge dosyasından değiştirilir.</summary>
    [CreateAssetMenu(menuName = "Baskı Krallığı/Denge", fileName = "Denge")]
    public class Balance : ScriptableObject
    {
        [Serializable] public class MaterialDef
        {
            public string name; public Color color; public float price, printTime; public double baseCost;
        }
        [Serializable] public class UpgradeDef
        {
            public string name; public int max; public double cost, growth;
        }
        [Serializable] public class Palette { public Color floor, tile, wall, ground; }

        static Color H(string s) => MeshKit.Hex(s);

        [Header("Malzemeler")]
        public MaterialDef[] materials =
        {
            new() { name = "Plastik", color = H("#ffb400"), price = 6, printTime = 2.3f, baseCost = 35 },
            new() { name = "Reçine", color = H("#ff4f9a"), price = 20, printTime = 2.8f, baseCost = 260 },
            new() { name = "Metal", color = H("#7f93b8"), price = 75, printTime = 3.3f, baseCost = 2000 },
            new() { name = "Altın", color = H("#ffc61a"), price = 280, printTime = 3.8f, baseCost = 14000 },
        };

        [Header("Yükseltmeler: taşıma, hız, kazanç")]
        public UpgradeDef[] upgrades =
        {
            new() { name = "Taşıma", max = 10, cost = 25, growth = 1.9 },
            new() { name = "Hız", max = 8, cost = 30, growth = 2.1 },
            new() { name = "Kazanç", max = 15, cost = 50, growth = 2.1 },
        };

        [Header("Fiyatlar")]
        public double[] roomCost = { 0, 220, 2200, 16000 };
        public double branchCost = 150000;
        [Tooltip("Bir odadaki yazıcıların sütun sırasına göre fiyat çarpanı")]
        public double[] printerCostMul = { 1, 1, 2.6, 4, 5.5, 7, 9 };
        public double[] levelCostMul = { 0, 1, 2.4, 5.5, 12 };
        public double levelCostBase = 1.3, workerCost = 25, workerGrowth = 2;
        public double branchCostGrowth = 1.9, branchGainGrowth = 2;
        [Tooltip("Yana büyütme: 1 sağ, 2 sol")]
        public double[] wingCost = { 0, 480, 7000 };
        [Tooltip("Satışta ürün değerinin kaç katı ödenir")]
        public double saleMultiplier = 2;

        [Header("Kasalar")]
        public double[] tillCost = { 0, 320, 6000 };
        public double[] cashierCost = { 45, 380, 5200 };
        public double[] tillLevelCost = { 70, 380, 3800 };
        public float scanTime = .3f, scanTimePerLevel = .78f;

        [Header("Sen yokken")]
        public float idleShare = .5f;
        public float idleMaxHours = 2;

        [Header("Sınırlar")]
        public int maxLevel = 5;
        public int maxWorkers = 10, workersPerWing = 2, trayCapacity = 9, counterCapacity = 16, baseCarry = 5, carryPerLevel = 2;

        [Header("Hareket ve turbo")]
        public float heroSpeed = 5.4f;
        public float workerSpeed = 3.9f, turboSeconds = 12, turboEvery = 28, vipChance = .08f;
        public int vipMultiplier = 5;

        [Header("Şube renkleri")]
        public Palette[] palettes =
        {
            new() { floor = H("#ffe6c7"), tile = H("#ffd9ae"), wall = H("#ff6a5c"), ground = H("#22b3ae") },
            new() { floor = H("#e6dcff"), tile = H("#d7c8ff"), wall = H("#6a4be0"), ground = H("#ff9d5c") },
            new() { floor = H("#d8f3ff"), tile = H("#bfe8fb"), wall = H("#1f7fd6"), ground = H("#f7c948") },
            new() { floor = H("#ffdbe6"), tile = H("#ffc7d9"), wall = H("#d42b6a"), ground = H("#5a4bd0") },
        };

        public double WorkerCost(int n) => Math.Round(workerCost * Math.Pow(workerGrowth, n) / 5) * 5;
        public float ScanTime(int level) => scanTime * Mathf.Pow(scanTimePerLevel, level - 1);
        public int Carry(int level) => baseCarry + level * carryPerLevel;
    }
}
