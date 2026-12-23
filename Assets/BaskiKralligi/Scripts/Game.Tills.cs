using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Random = UnityEngine.Random;

namespace BaskiKralligi
{
    public partial class Game
    {
        const int MaxQueue = 7;
        readonly List<Till> tills = new();
        readonly List<Customer>[] queues = { new(), new(), new() };
        double income; float incomeT;   // son saniyelerin kazancı: sen yokken kazancı belirler

        int QueueAt(int till) => queues[till].Count;

        void SetupTill(int i, bool animate)
        {
            var t = tills.Find(q => q.index == i);
            if (t == null) tills.Add(t = new Till(i, models, solid, transform));
            t.SetLevel(models, B.tills[i].lv, animate);
            if (B.tills[i].cashier && t.cashier == null)
                t.cashier = new Actor(models.people.cashiers[i % models.people.cashiers.Length], solid, transform) { pos = new Vector3(t.x + .25f, 0, 3.6f) };
        }

        void ClearTills()
        {
            foreach (var t in tills) t.Destroy();
            tills.Clear();
            foreach (var q in queues) q.Clear();
        }

        /// <summary>Alışverişi biten müşteri en kısa kuyruğa girer; hepsi doluysa tezgâhta bekler.</summary>
        void JoinTill(Customer c)
        {
            var best = tills[0];
            foreach (var t in tills) if (QueueAt(t.index) < QueueAt(best.index)) best = t;
            if (QueueAt(best.index) >= MaxQueue) return;
            queues[best.index].Add(c);
            c.till = best; c.st = Mood.Pay; c.ready = false;
        }

        bool WaitAtTill(Customer c, float dt)
        {
            int j = queues[c.till.index].IndexOf(c);
            var to = j == 0 ? new Vector2(c.till.x - .75f, 6.75f) : new Vector2(c.till.x - .8f - (j - 1) % 3 * 1.05f, 7.95f + (j - 1) / 3 * .95f);
            bool there = c.a.Go(to, 4.6f, dt);
            c.ready = there && j == 0;
            if (there) c.a.Face(j > 0 ? 1 : .35f, j > 0 ? -.1f : -1, dt);
            return !there;
        }

        void UpdateTills(float dt, bool heroMoving)
        {
            beltOffset = Mathf.Repeat(beltOffset - dt * .9f, 1);
            models.MoveBelt(beltOffset);
            Till mine = null;
            foreach (var t in tills)
            {
                bool heroHere = Hero.Near(t.x + .25f, 4.05f, 1.15f);
                if (heroHere) mine = t;
                t.SetLamp(models.lampMats[t.cashier != null || heroHere ? 1 : 0]);
                t.Animate(dt);
                RunBelt(t, t.cashier != null || heroHere, dt);
                Collect(t, dt);
                if (t.cashier == null) continue;
                bool walking = !t.cashier.Go(new Vector2(t.x + .25f, 4.5f), 3, dt);
                if (!walking) t.cashier.Face(0, 1, dt);
                t.cashier.Animate(walking, dt, false);
                if (!walking && t.belt.Count > 0) t.cashier.Scan(time);
            }
            if (mine != null && !heroMoving && QueueAt(mine.index) > 0) Hero.Face(0, 1, dt);

            incomeT += dt;
            if (incomeT > 15) { B.rate = B.rate > 0 ? B.rate * .6 + income / incomeT * .4 : income / incomeT; income = incomeT = 0; }
        }
        float beltOffset;

        /// <summary>Müşteri ürünleri banda dizer, kasiyer (ya da sen) okutur, hepsi okununca ödeme alınır.</summary>
        void RunBelt(Till t, bool staffed, float dt)
        {
            const float z = Layout.CounterZ;
            var data = B.tills[t.index];
            var c = QueueAt(t.index) > 0 ? queues[t.index][0] : null;
            var belt = t.belt;
            t.scan -= dt; t.place -= dt;

            if (c != null && c.ready && c.got.Count > 0 && t.place <= 0 && (belt.Count == 0 || belt[^1].p > .2f))
            {
                belt.Add(new Till.OnBelt { item = TakeLast(c.got) });
                t.place = .09f;
            }
            for (int i = 0; i < belt.Count; i++)
            {
                var b = belt[i];
                b.p = Mathf.Min(b.p + dt * (1.1f + data.lv * .35f), i > 0 ? belt[i - 1].p - .2f : 1);
                Show(b.item, t.x - 1.2f + 1.62f * Mathf.Max(0, b.p), 1.03f, z, dt, .72f, .6f);
            }
            if (staffed && c != null && belt.Count > 0 && belt[0].p >= 1 && belt[0].item.t >= 1 && t.scan <= 0)
            {
                var it = belt[0].item;
                belt.RemoveAt(0);
                c.sum += it.value; c.scanned++;
                t.done.Add(it.Hand());
                t.scan = balance.ScanTime(data.lv);
                sfx.Blip(1480, .06f, Wave.Square, .035f);
            }
            for (int i = t.done.Count - 1; i >= 0; i--)
            {
                Show(t.done[i], t.x + 1.12f, 1.05f, z, dt, .6f);
                if (t.done[i].t >= 1) t.done.RemoveAt(i);
            }
            if (c == null || c.scanned == 0) return;
            bagBatch.Put(t.x + 1.12f, 1.03f, z, .95f);
            if (c.scanned >= c.need) Pay(t, data, c);
        }

        void Pay(Till t, TillData data, Customer c)
        {
            queues[t.index].RemoveAt(0);
            double pay = Math.Round(c.sum * balance.saleMultiplier * GainMul * (c.vip ? balance.vipMultiplier : 1));
            data.pile += pay; income += pay; S.sold += c.need;
            for (int i = 0; i < Mathf.Min(8, 3 + c.need); i++)
                flying.Add(new FlyCoin { from = c.a.pos + Vector3.up * 1.4f, to = new Vector3(t.x - 1.05f + Random.Range(-.3f, .3f), .95f, 4.6f + Random.Range(-.3f, .3f)), t = i * -.05f });
            sfx.Blip(880, .12f, Wave.Sine, .1f, 1320);
            if (c.vip) { Hud.Toast("VIP müşteri! ×" + balance.vipMultiplier); sfx.Fanfare(); }
            c.st = Mood.Leave; c.t = .2f;
            if (!pads.Any(p => p.id[0] == 'c' || p.id[0] == 'w')) SyncPads();
        }

        /// <summary>Kasada biriken altın: üzerine gidince ya da kasiyer varsa kendiliğinden toplanır.</summary>
        void Collect(Till t, float dt)
        {
            var data = B.tills[t.index];
            int n = Mathf.Min(63, Mathf.CeilToInt((float)Math.Sqrt(data.pile / GainMul) * 2.2f));
            for (int i = 0; i < n; i++) coinBatch.Put(t.x - 1.36f + i % 3 * .3f, .93f + i / 9 * .065f, 4.9f - i / 3 % 3 * .3f, .72f);
            bool grab = Hero.Near(t.x - .3f, 4, 1.75f);
            t.collect -= dt;
            if (data.pile <= 0 || !(grab || (t.cashier != null && t.collect <= 0))) return;
            double a = data.pile;
            B.coins += a; data.pile = 0; t.collect = 1.5f;
            if (grab)
            {
                for (int i = 0; i < Mathf.Min(20, 4 + n); i++)
                    flying.Add(new FlyCoin { from = new Vector3(t.x - 1.05f + Random.Range(-.3f, .3f), 1, 4.6f + Random.Range(-.3f, .3f)), toHero = true, t = i * -.018f });
                Hud.Plus("+" + UiKit.Fmt(a), Hero.pos + Vector3.up * 2.6f);
                sfx.Cash();
            }
            if (S.step == 2) S.step = 3;
            Hud.Refresh();
        }
    }
}
