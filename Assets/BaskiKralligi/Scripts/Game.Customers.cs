using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Random = UnityEngine.Random;

namespace BaskiKralligi
{
    public partial class Game
    {
        enum Mood { Queue, Come, Buy, Leave }

        class Customer
        {
            public Actor a; public Bubble bubble; public Mood st; public bool vip;
            public int mat, need, slot, legIndex; public float t, wait; public double sum;
            public readonly List<Item> got = new();
        }

        readonly List<Customer> customers = new();
        readonly Stack<Customer> pool = new();   // ayrılan müşteriler yeniden kullanılır
        bool[] taken = new bool[16];
        float spawnT;

        int Slots => S.rooms + 2;
        float SlotX(int i) => (i - (Slots - 1) / 2f) * (6.6f / Slots);
        const float WindowZ = 6.75f, StreetZ = 8.4f;

        void Spawn(int pre)
        {
            var c = pool.Count > 0 ? pool.Pop() : new Customer { a = new Actor(models, models.shoppers[0], solid, transform), bubble = new Bubble(ui, transform) };
            c.vip = S.sold > 20 && Random.value < balance.vipChance;
            c.a.SetLook(c.vip ? models.vip : models.shoppers[Random.Range(0, models.shoppers.Count)]);
            c.a.pos = new Vector3(pre >= 0 ? 4 + pre * 2 : Random.Range(15f, 18f), 0, StreetZ);
            c.a.yaw = -Mathf.PI / 2;
            c.a.root.gameObject.SetActive(true); c.bubble.Show(false);
            c.mat = printers[Random.Range(0, printers.Count)].room;
            c.need = 1 + Random.Range(0, S.sold < 8 ? 2 : 2 + S.rooms);
            c.st = Mood.Queue; c.slot = -1; c.t = c.wait = 0; c.sum = 0; c.legIndex = 0; c.got.Clear();
            customers.Add(c);
        }

        void Recycle(Customer c) { c.a.root.gameObject.SetActive(false); c.bubble.Show(false); c.got.Clear(); pool.Push(c); }

        /// <summary>Tezgâhta fazladan bekleyen ürün. Müşteri bunu ister, böylece dükkân kilitlenmez.</summary>
        int Surplus()
        {
            int best = -1, most = 0;
            for (int m = 0; m < counter.Length; m++)
            {
                int free = counter[m].Count;
                foreach (var c in customers) if ((c.st == Mood.Buy || c.st == Mood.Come) && c.mat == m) free -= c.need - c.got.Count;
                if (free > most) { most = free; best = m; }
            }
            return best;
        }

        void UpdateCustomers(float dt)
        {
            spawnT -= dt;
            if (spawnT <= 0 && customers.Count(c => c.st != Mood.Leave) < Slots + 4) { Spawn(-1); spawnT = .35f; }
            Array.Clear(taken, 0, taken.Length);
            foreach (var c in customers) if (c.slot >= 0 && c.st != Mood.Leave) taken[c.slot] = true;

            int q = 0;
            for (int n = 0; n < customers.Count; n++)
            {
                var c = customers[n]; var a = c.a;
                bool walking = true, gone = false;
                if (c.st == Mood.Queue)
                {
                    int s = Array.IndexOf(taken, false, 0, Slots);
                    if (q == 0 && s >= 0)
                    {
                        int m = Surplus();
                        if (m >= 0 && Random.value < .8f) c.mat = m;
                        c.slot = s; taken[s] = true; c.st = Mood.Come;
                    }
                    else
                    {
                        walking = !a.Go(new Vector2(4.7f + q * 1.15f, StreetZ), 5.5f, dt);
                        if (!walking) a.Face(-1, 0, dt);
                        q++;
                    }
                }
                if (c.st == Mood.Come) { if (a.Go(new Vector2(SlotX(c.slot), WindowZ), 5.5f, dt)) { c.st = Mood.Buy; c.t = .1f; c.wait = 0; } }
                else if (c.st == Mood.Buy) walking = Shop(c, dt);
                else if (c.st == Mood.Leave)
                {
                    c.t -= dt;
                    if (c.t > 0) { walking = false; a.pos.y = Mathf.Sin(c.t / .25f * Mathf.PI) * .4f; }
                    else
                    {
                        a.pos.y = 0;
                        if (a.Go(c.legIndex == 0 ? new Vector2(a.pos.x, StreetZ) : new Vector2(-19, StreetZ), 5, dt)) c.legIndex++;
                        gone = c.legIndex > 1;
                    }
                }
                a.Animate(walking, dt, c.got.Count > 0);
                ShowCarried(a, c.got, dt);
                bool ask = c.st == Mood.Buy || c.st == Mood.Come;
                c.bubble.Show(ask);
                if (ask)
                {
                    c.bubble.Set(c.need - c.got.Count, c.vip, new Vector3(a.pos.x, 2.45f, a.pos.z), cam.transform.rotation);
                    itemBatch[c.mat].Put(a.pos.x - .27f, 2.62f, a.pos.z - .5f, .72f, .5f);
                }
                if (gone) { Recycle(c); customers.RemoveAt(n--); }
            }
        }

        bool Shop(Customer c, float dt)
        {
            var a = c.a;
            bool walking = !a.Go(new Vector2(SlotX(c.slot), WindowZ), 5, dt);
            if (!walking) a.Face(0, -1, dt);
            c.t -= dt; c.wait += dt;
            var shelf = counter[c.mat];
            if (shelf.Count > 0) c.wait = 0;
            else if (c.wait > 5 && c.got.Count == 0) { int m = Surplus(); if (m >= 0) c.mat = m; c.wait = 0; }
            else if (c.wait > 8) c.need = c.got.Count;
            shelf = counter[c.mat];
            if (c.t > 0 || (shelf.Count == 0 && c.got.Count < c.need)) return walking;
            if (c.got.Count < c.need) { var it = TakeLast(shelf); c.sum += it.value; c.got.Add(it); c.t = .13f; }
            if (c.got.Count < c.need) return walking;

            S.pile += Math.Round(c.sum * GainMul * (c.vip ? balance.vipMultiplier : 1));
            S.sold += c.need;
            for (int i = 0; i < Mathf.Min(8, 3 + c.need); i++)
                flying.Add(new FlyCoin { from = a.pos + Vector3.up * 1.4f, to = new Vector3(Layout.CashX + Random.Range(-.5f, .5f), .3f, Layout.CashZ + Random.Range(-.5f, .5f)), t = i * -.05f });
            sfx.Blip(880, .12f, Wave.Sine, .1f, 1320);
            if (c.vip) { Hud.Toast("VIP müşteri! ×" + balance.vipMultiplier); sfx.Fanfare(); }
            c.st = Mood.Leave; c.t = .25f;
            if (S.sold > 5 && !pads.Any(p => p.id[0] == 'w')) SyncPads();
            return walking;
        }
    }
}
