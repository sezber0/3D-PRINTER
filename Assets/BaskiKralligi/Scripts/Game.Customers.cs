using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Random = UnityEngine.Random;

namespace BaskiKralligi
{
    public partial class Game
    {
        enum Mood { Queue, Come, Buy, Pay, Leave }

        class Customer
        {
            public Actor a; public Bubble bubble; public Mood st; public bool vip;
            public int mat, need, slot, leg, scanned; public float t, wait; public double sum;
            public Till till; public bool ready;   // hangi kasada, bandın başında mı
            public readonly List<Item> got = new();
        }

        readonly List<Customer> customers = new();
        readonly Stack<Customer> pool = new();   // ayrılan müşteriler yeniden kullanılır
        bool[] taken = new bool[16];
        float spawnT;
        int nextLook;

        int Slots => Math.Min(7, B.rooms + 2 + B.wing);
        float SlotX(int i) => (i - (Slots - 1) / 2f) * (6.6f / Slots);

        void Spawn(int pre)
        {
            bool vip = S.sold > 20 && Random.value < balance.vipChance;
            var look = vip ? models.people.vip : models.people.shoppers[nextLook++ % models.people.shoppers.Count];
            var c = pool.Count > 0 ? pool.Pop() : new Customer { a = new Actor(look, solid, transform), bubble = new Bubble(ui, transform) };
            c.vip = vip; c.a.SetLook(look);
            c.a.pos = new Vector3(pre >= 0 ? -4 - pre * 2 : Random.Range(-20f, -17f), 0, Layout.StreetZ);
            c.a.yaw = Mathf.PI / 2;
            c.a.root.gameObject.SetActive(true); c.bubble.Show(false);
            c.mat = printers[Random.Range(0, printers.Count)].room;
            c.need = 1 + Random.Range(0, S.sold < 8 ? 2 : 2 + B.rooms + B.wing);
            c.st = Mood.Queue; c.slot = -1; c.t = c.wait = 0; c.sum = 0; c.leg = c.scanned = 0; c.till = null; c.ready = false; c.got.Clear();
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
            if (spawnT <= 0 && customers.Count(c => c.st != Mood.Leave && c.st != Mood.Pay) < Slots + 4) { Spawn(-1); spawnT = .35f; }
            Array.Clear(taken, 0, taken.Length);
            foreach (var c in customers) if (c.st == Mood.Come || c.st == Mood.Buy) taken[c.slot] = true;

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
                        walking = !a.Go(new Vector2(-4.9f - q * 1.1f, Layout.StreetZ), 4.6f, dt);
                        if (!walking) a.Face(1, -.25f, dt);
                        q++;
                    }
                }
                if (c.st == Mood.Come) { if (a.Go(new Vector2(SlotX(c.slot), Layout.WindowZ), 5, dt)) { c.st = Mood.Buy; c.t = .1f; c.wait = 0; } }
                else if (c.st == Mood.Buy) walking = Shop(c, dt);
                else if (c.st == Mood.Pay) walking = WaitAtTill(c, dt);
                else if (c.st == Mood.Leave)
                {
                    c.t -= dt;
                    if (c.t > 0) { walking = false; a.Face(1, -1, dt); }
                    else
                    {
                        var to = c.leg == 0 ? new Vector2(c.till.x + 1.15f, 6.8f) : new Vector2(c.leg == 1 ? c.till.x + 1.9f : 26, 9.7f);
                        if (a.Go(to, 4.6f, dt)) c.leg++;
                        gone = c.leg > 2;
                    }
                    bagBatch.Put(a.pos.x + Mathf.Cos(a.yaw) * .3f, .52f, a.pos.z - Mathf.Sin(a.yaw) * .3f, .85f, a.yaw);   // elinde poşetle gider
                }
                a.Animate(walking, dt, c.got.Count > 0);
                ShowCarried(a, c.got, dt);
                bool ask = (c.st == Mood.Buy || c.st == Mood.Come) && c.got.Count < c.need;
                c.bubble.Show(ask);
                if (ask)
                {
                    c.bubble.Set(c.need - c.got.Count, c.vip, new Vector3(a.pos.x, 2.75f, a.pos.z), cam.transform.rotation);
                    itemBatch[c.mat].Put(a.pos.x - .27f, 2.92f, a.pos.z - .5f, .72f, .5f);
                }
                if (gone) { Recycle(c); customers.RemoveAt(n--); }
            }
        }

        bool Shop(Customer c, float dt)
        {
            var a = c.a;
            bool walking = !a.Go(new Vector2(SlotX(c.slot), Layout.WindowZ), 5, dt);
            if (!walking) a.Face(0, -1, dt);
            c.t -= dt; c.wait += dt;
            var shelf = counter[c.mat];
            if (shelf.Count > 0) c.wait = 0;
            else if (c.wait > 5 && c.got.Count == 0) { int m = Surplus(); if (m >= 0) c.mat = m; c.wait = 0; }
            else if (c.wait > 8) c.need = c.got.Count;
            shelf = counter[c.mat];
            if (c.t > 0 || (shelf.Count == 0 && c.got.Count < c.need)) return walking;
            if (c.got.Count < c.need) { c.got.Add(TakeLast(shelf)); c.t = .13f; }
            if (c.got.Count >= c.need && c.need > 0) JoinTill(c);
            return walking;
        }
    }
}
