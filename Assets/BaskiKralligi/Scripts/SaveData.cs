using System;
using System.Collections.Generic;
using UnityEngine;

namespace BaskiKralligi
{
    [Serializable] public class PadPayment { public string id; public double amount; }
    [Serializable] public class TillData { public int lv = 1; public bool cashier; public double pile; }

    /// <summary>Bir şubenin durumu. Her şubenin altını, işçileri ve kasaları kendine aittir.</summary>
    [Serializable]
    public class BranchData
    {
        public const int Rooms = 4, Columns = 7;

        public double coins;
        public int rooms = 1, wing, workers;
        public int[] printers = Fresh();
        public List<TillData> tills = new() { new TillData() };
        public List<PadPayment> paid = new();
        public double rate;   // saniyelik ortalama kazanç
        public long last;     // son görüldüğü an (ms)

        static int[] Fresh() { var p = new int[Rooms * Columns]; p[1] = 1; return p; }

        public int Level(int room, int col) => printers[room * Columns + col];
        public void SetLevel(int room, int col, int lv) => printers[room * Columns + col] = lv;
        public int OwnedIn(int room) { int n = 0; for (int i = 0; i < Columns; i++) if (Level(room, i) > 0) n++; return n; }
        public int Owned { get { int n = 0; foreach (int l in printers) if (l > 0) n++; return n; } }

        public double Paid(string id) => paid.Find(p => p.id == id)?.amount ?? 0;
        public void SetPaid(string id, double amount)
        {
            var p = paid.Find(q => q.id == id);
            if (p == null) paid.Add(p = new PadPayment { id = id });
            p.amount = amount;
        }
        public void ClearPaid(string id) => paid.RemoveAll(p => p.id == id);

        /// <summary>İşçisi ve kasiyeri olan şube sen yokken de çalışır.</summary>
        public bool RunsAlone => workers > 0 && tills[0].cashier;
        public bool Valid => printers?.Length == Rooms * Columns && tills?.Count > 0 && rooms >= 1 && rooms <= Rooms && Owned > 0;
    }

    [Serializable]
    public class SaveData
    {
        const string Key = "baski-kralligi-2", OldKey = "baski-kralligi-1";

        public int current, step;
        public List<BranchData> branches = new() { new BranchData() };
        public int[] upgrades = new int[3];
        public bool sound = true;
        public string lang = "";   // boşsa cihazın dili
        public long sold;

        public BranchData Branch => branches[current];
        public static long Now => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        bool Valid => upgrades?.Length == 3 && branches?.Count > 0 && current >= 0 && current < branches.Count && branches.TrueForAll(b => b.Valid);

        public static SaveData Load()
        {
            try
            {
                if (PlayerPrefs.HasKey(Key))
                {
                    var s = JsonUtility.FromJson<SaveData>(PlayerPrefs.GetString(Key));
                    if (s != null && s.Valid) return s;
                }
                else if (PlayerPrefs.HasKey(OldKey))
                {
                    var s = JsonUtility.FromJson<OldSave>(PlayerPrefs.GetString(OldKey))?.Convert();
                    if (s != null && s.Valid) return s;
                }
            }
            catch (Exception e) { Debug.LogWarning("Kayıt okunamadı, yeni oyun başlıyor: " + e.Message); }
            return new SaveData();
        }

        public void Write(bool flush)
        {
            Branch.last = Now;
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(this));
            if (flush) PlayerPrefs.Save();
        }

        /// <summary>Eski sürümün kaydı (tek dükkân, 3 sütun) yeni düzene çevrilir.</summary>
        [Serializable]
        class OldSave
        {
            public double coins, pile;
            public int branch, rooms = 1, workers, step;
            public long sold;
            public bool sound = true;
            public int[] printers, upgrades;

            public SaveData Convert()
            {
                if (printers?.Length != 12) return null;
                var n = new SaveData { current = branch, step = Math.Min(step, 4), upgrades = upgrades, sound = sound, sold = sold };
                while (n.branches.Count <= branch) n.branches.Add(new BranchData());
                var b = n.Branch;
                b.coins = coins + pile; b.rooms = rooms;
                for (int k = 0; k < 4; k++) for (int i = 0; i < 3; i++) b.SetLevel(k, i, printers[k * 3 + i]);
                bool cashier = workers > 2;   // eskiden üçüncü işçi kasiyerdi
                b.workers = workers - (cashier ? 1 : 0); b.tills[0].cashier = cashier;
                return n;
            }
        }
    }
}
