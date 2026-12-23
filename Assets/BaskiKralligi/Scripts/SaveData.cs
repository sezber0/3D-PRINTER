using System;
using System.Collections.Generic;
using UnityEngine;

namespace BaskiKralligi
{
    [Serializable] public class PadPayment { public string id; public double amount; }

    [Serializable]
    public class SaveData
    {
        const string Key = "baski-kralligi-1";
        public const int Rooms = 4, Columns = 3;

        public double coins, pile;
        public int branch, rooms = 1, workers, step;
        public long sold;
        public bool sound = true;
        public int[] printers = { 0, 1, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 };
        public int[] upgrades = new int[3];
        public List<PadPayment> paid = new();

        public int Level(int room, int col) => printers[room * Columns + col];
        public void SetLevel(int room, int col, int lv) => printers[room * Columns + col] = lv;
        public int OwnedIn(int room) { int n = 0; for (int i = 0; i < Columns; i++) if (Level(room, i) > 0) n++; return n; }

        public double Paid(string id) => paid.Find(p => p.id == id)?.amount ?? 0;
        public void SetPaid(string id, double amount)
        {
            var p = paid.Find(q => q.id == id);
            if (p == null) paid.Add(p = new PadPayment { id = id });
            p.amount = amount;
        }
        public void ClearPaid(string id) => paid.RemoveAll(p => p.id == id);

        public static SaveData Load()
        {
            try
            {
                var s = JsonUtility.FromJson<SaveData>(PlayerPrefs.GetString(Key, ""));
                if (s != null && s.printers?.Length == Rooms * Columns && s.upgrades?.Length == 3) return s;
            }
            catch (Exception e) { Debug.LogWarning("Kayıt okunamadı, yeni oyun başlıyor: " + e.Message); }
            return new SaveData();
        }

        public void Write(bool flush)
        {
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(this));
            if (flush) PlayerPrefs.Save();
        }
    }
}
