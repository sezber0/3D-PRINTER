using System.Collections.Generic;
using UnityEngine;

namespace BaskiKralligi
{
    public partial class Game
    {
        enum Job { Idle, Pick, Drop }

        class Worker
        {
            public Actor a; public bool cashier; public Job st; public Printer target; public float t;
            public readonly List<Item> bag = new();
            public readonly Queue<Vector2> path = new();
        }

        const int CashierIndex = 2;   // üçüncü işçi kasiyerdir
        readonly List<Worker> workers = new();
        Worker candidate;             // pedin yanında bekleyen aday
        bool HasCashier => S.workers > CashierIndex;

        Worker NewWorker(int n, Vector3 pos) => new()
        {
            cashier = n == CashierIndex,
            a = new Actor(models, n == CashierIndex ? models.cashier : models.helper, solid, transform) { pos = pos }
        };

        void NewCandidate()
        {
            if (candidate != null || S.workers >= balance.maxWorkers) return;
            candidate = NewWorker(S.workers, new Vector3(-15, 0, StreetZ));
            candidate.path.Enqueue(new Vector2(-5.5f, 8.2f));
            candidate.path.Enqueue(new Vector2(-5.5f, 4.7f));
        }

        void Hire()
        {
            var w = candidate ?? NewWorker(S.workers, new Vector3(-5.5f, 0, 4.7f));
            candidate = null; w.path.Clear();
            workers.Add(w); S.workers++;
            Celebrate(-5.5f, 3.5f, w.cashier ? "Kasiyer işe başladı!" : "İşçi işe başladı!");
            NewCandidate();
        }

        void ClearPeople()
        {
            foreach (var w in workers) Destroy(w.a.root.gameObject);
            workers.Clear();
            if (candidate != null) { Destroy(candidate.a.root.gameObject); candidate = null; }
            foreach (var c in customers) Recycle(c);
            customers.Clear();
        }

        void SpawnPeople()
        {
            for (int n = 0; n < S.workers; n++) workers.Add(NewWorker(n, new Vector3(Random.Range(-2f, 2f), 0, 3.6f)));
            for (int i = 0; i < 4; i++) Spawn(i);
            NewCandidate();
        }

        /// <summary>Yazıcıların arasındaki koridordan geçen yol.</summary>
        static void Route(Worker w, float x, float z)
        {
            var p = w.a.pos;
            w.path.Clear();
            if (Mathf.Abs(p.z - z) >= 1)
            {
                float side = Mathf.Abs(p.x) < .3f ? (x != 0 ? x : Random.Range(-1f, 1f)) : p.x, aisle = side < 0 ? -Layout.Aisle : Layout.Aisle;
                w.path.Enqueue(new Vector2(aisle, p.z)); w.path.Enqueue(new Vector2(aisle, z));
            }
            w.path.Enqueue(new Vector2(x, z));
        }

        void UpdateWorkers(float dt)
        {
            if (candidate != null)
            {
                bool m = candidate.path.Count > 0;
                if (m && candidate.a.Go(candidate.path.Peek(), 5.5f, dt)) candidate.path.Dequeue();
                if (!m) candidate.a.Face(0, -1, dt);
                candidate.a.Animate(m, dt, false);
                if (!m) candidate.a.Wave(time);
            }

            int cap = 3 + S.upgrades[0] / 2;
            float speed = balance.workerSpeed * (1 + S.upgrades[1] * .06f) * (Turbo > 0 ? 1.4f : 1);
            foreach (var w in workers)
            {
                bool moving = false;
                if (w.cashier)
                {
                    moving = !w.a.Go(new Vector2(6.1f, 5.7f), 4, dt);
                    if (!moving) w.a.Face(-.4f, -1, dt);
                    w.a.Animate(moving, dt, false);
                    continue;
                }
                if (w.path.Count > 0) { moving = true; if (w.a.Go(w.path.Peek(), speed, dt)) w.path.Dequeue(); }
                else { w.t -= dt; Work(w, cap, dt); }
                w.a.Animate(moving, dt, w.bag.Count > 0);
                ShowCarried(w.a, w.bag, dt);
            }
        }

        void Work(Worker w, int cap, float dt)
        {
            if (w.st == Job.Idle)
            {
                var best = BestPrinter(w, cap);
                if (best == null) { w.t = .3f; return; }
                w.target = best; w.st = Job.Pick;
                Route(w, best.x + Random.Range(-.5f, .5f), best.z - 2.35f);
                return;
            }
            w.a.Face(0, 1, dt);
            if (w.t > 0) return;
            if (w.st == Job.Pick)
            {
                if (w.target.tray.Count > 0 && w.bag.Count < cap) { w.bag.Add(TakeLast(w.target.tray)); w.t = .13f; return; }
                float x = Mathf.Clamp(Layout.CounterX(w.target.room) + Random.Range(-.4f, .4f), -3.4f, 3.4f);
                w.target = null;
                w.st = w.bag.Count > 0 ? Job.Drop : Job.Idle;
                if (w.bag.Count > 0) Route(w, x, 4.2f);
            }
            else if (w.bag.Count == 0) w.st = Job.Idle;
            else if (counter[w.bag[^1].mat].Count < balance.counterCapacity) { var it = TakeLast(w.bag); counter[it.mat].Add(it); w.t = .1f; }
            else w.t = .3f;
        }

        Printer BestPrinter(Worker w, int cap)
        {
            Printer best = null; float top = .5f;
            foreach (var p in printers)
            {
                if (p.tray.Count == 0) continue;
                int aim = 0, stock = counter[p.room].Count;
                foreach (var o in workers) if (o != w && o.target == p) aim++;
                float s = p.tray.Count - aim * cap + (stock < 3 ? 4 : 0) - (stock >= balance.counterCapacity - 2 ? 50 : 0)
                          - Vector2.Distance(new Vector2(p.x, p.z), new Vector2(w.a.pos.x, w.a.pos.z)) * .1f;
                if (s > top) { top = s; best = p; }
            }
            return best;
        }
    }
}
