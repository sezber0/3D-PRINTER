using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using Random = UnityEngine.Random;

namespace BaskiKralligi
{
    /// <summary>Oyunun kalbi: üretim, taşıma, pedler, kasa ve kamera.
    /// Müşteriler Game.Customers.cs, işçiler Game.Workers.cs dosyasında.</summary>
    [RequireComponent(typeof(Sfx))]
    public partial class Game : MonoBehaviour
    {
        [SerializeField] Balance balance;
        [SerializeField] Material solid, twoSided, clipped;
        [SerializeField] Font font;
        [SerializeField] Camera cam;

        public Balance Balance => balance;
        public Camera Cam => cam;
        public SaveData S { get; private set; }
        public Hud Hud { get; private set; }
        public Actor Hero { get; private set; }
        public float Turbo { get; private set; }
        public bool Paused { get; set; }
        public IReadOnlyList<Pad> Pads => pads;
        public int CarriedCount => bag.Count;

        Sfx sfx;
        Models models;
        UiKit ui;
        MeshFilter world;
        InstancedBatch[] itemBatch, confettiBatch;
        InstancedBatch coinBatch;
        Transform arrow, bolt;
        readonly List<Transform> cars = new();
        readonly List<Printer> printers = new();
        readonly List<Pad> pads = new();
        readonly List<Item> bag = new();
        readonly List<Item>[] counter = { new(), new(), new(), new() };

        struct FlyCoin { public Vector3 from, to; public bool toHero; public float t; }
        struct Confetti { public Vector3 p, v; public float a, t; public int c; }
        readonly List<FlyCoin> flying = new();
        readonly List<Confetti> confetti = new();

        float time, pickT, dropT, payT, cashT, saveT, flushT, hudT, boltT = 22, boltLife, shake, focusT;
        int streak;
        Vector2 focus;
        Vector3 camTarget = new(1, 0, 1);

        double CostMul => Math.Pow(balance.branchCostGrowth, S.branch);
        double GainMul => Math.Pow(balance.branchGainGrowth, S.branch) * (1 + S.upgrades[2] * .2);
        float FrontZ => Layout.Front(S.rooms);

        void Awake()
        {
            Application.targetFrameRate = 60;
            S = SaveData.Load();
            sfx = GetComponent<Sfx>(); sfx.On = S.sound;
            models = new Models();
            ui = new UiKit(font);
            itemBatch = models.items.Select(m => new InstancedBatch(m, twoSided, 320)).ToArray();
            confettiBatch = models.confetti.Select(m => new InstancedBatch(m, solid, 60)).ToArray();
            coinBatch = new InstancedBatch(models.coin, solid, 320);
            world = Prop("Dukkan", null).GetComponent<MeshFilter>();
            for (int i = 0; i < 3; i++)
            {
                var c = Prop("Araba", models.cars[i]);
                c.position = new Vector3(i * 14 - 14, 0, i % 2 == 1 ? 14.5f : 11.9f);
                cars.Add(c);
            }
            arrow = Prop("Yon oku", models.arrow, false);
            bolt = Prop("Turbo", models.bolt); bolt.gameObject.SetActive(false);
            Hero = new Actor(models, models.hero, solid, transform, 1.2f);
            Hud = new GameObject("Arayuz", typeof(RectTransform)).AddComponent<Hud>();
            Hud.Build(this, ui);
            Rebuild();
        }

        Transform Prop(string n, Mesh m, bool shadow = true)
        {
            var g = new GameObject(n);
            g.transform.SetParent(transform, false);
            g.AddComponent<MeshFilter>().sharedMesh = m;
            var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = solid;
            if (!shadow) { r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; }
            return g.transform;
        }

        /* ---------- KURULUM ---------- */

        void BuildWorld()
        {
            var p = balance.palettes[S.branch % balance.palettes.Length];
            if (world.sharedMesh) Destroy(world.sharedMesh);
            world.sharedMesh = models.World(balance, p, S.rooms);
            cam.backgroundColor = p.ground;
        }

        Printer SetupPrinter(int room, int col, bool animate)
        {
            var p = printers.Find(q => q.room == room && q.col == col);
            if (p == null) printers.Add(p = new Printer(room, col, models, solid, clipped, transform));
            p.SetLevel(models, S.Level(room, col), balance.materials[room].color, animate);
            return p;
        }

        /// <summary>Dükkânı kayıttaki duruma göre baştan kurar.</summary>
        void Rebuild()
        {
            foreach (var p in printers) p.Destroy();
            printers.Clear(); bag.Clear();
            foreach (var c in counter) c.Clear();
            ClearPeople();
            BuildWorld();
            for (int k = 0; k < S.rooms; k++)
                for (int i = 0; i < SaveData.Columns; i++)
                    if (S.Level(k, i) > 0) SetupPrinter(k, i, false);
            for (int i = 0; i < 5; i++) printers[0].tray.Add(MakeItem(printers[0], 1));
            Hero.pos = new Vector3(2.3f, 0, -2.4f); Hero.yaw = Mathf.PI;
            SpawnPeople();
            SyncPads();
            Hud.Refresh();
        }

        public void ResetGame()
        {
            S = new SaveData { sound = S.sound };
            Turbo = 0;
            Rebuild();
            S.Write(true);
        }

        void NewBranch()
        {
            S = new SaveData { branch = S.branch + 1, upgrades = S.upgrades, sound = S.sound, step = S.step, sold = 6 };
            Rebuild();
            Celebrate(0, 0, (S.branch + 1) + ". şube! Kazanç ×" + Math.Pow(balance.branchGainGrowth, S.branch));
        }

        Item MakeItem(Printer p, float y) => new()
        {
            mat = p.room, pos = new Vector3(p.x, y, p.z),
            value = balance.materials[p.room].price * (1 + (S.Level(p.room, p.col) - 1) * .25)
        };

        /* ---------- PEDLER ---------- */

        void SyncPads()
        {
            var want = new HashSet<string>();
            void Want(string id, float x, float z, string label, string goal, double cost, Action act, float size)
            {
                want.Add(id);
                if (pads.Any(p => p.id == id)) return;
                cost = Math.Max(1, Math.Round(cost * CostMul));
                pads.Add(new Pad(ui, transform, id, x, z, label, goal, cost, Math.Max(0, Math.Min(S.Paid(id), cost - 1)), size, act));
            }

            int owned = S.printers.Count(l => l > 0);
            for (int room = 0; room < S.rooms; room++)
            {
                int k = room;
                var m = balance.materials[k];
                int next = S.Level(k, 0) == 0 ? 0 : S.Level(k, 2) == 0 ? 2 : -1;
                if (next >= 0)
                    Want("p" + k + next, Layout.PrinterX(next), Layout.PrinterZ(k), "Yeni\nyazıcı", "Yeni yazıcı", m.baseCost * (next == 0 ? balance.secondPrinterMul : balance.thirdPrinterMul), () =>
                    {
                        S.SetLevel(k, next, 1); SetupPrinter(k, next, true);
                        Celebrate(Layout.PrinterX(next), Layout.PrinterZ(k), "Yeni yazıcı!");
                    }, 2.1f);
                if (owned <= 1) continue;
                for (int col = 0; col < SaveData.Columns; col++)
                {
                    int i = col, l = S.Level(k, i);
                    if (l == 0 || l >= balance.maxLevel) continue;
                    Want("u" + k + i + l, Layout.PrinterX(i), Layout.PrinterZ(k) - 2.95f, "Seviye\n" + (l + 1), m.name + " yazıcı, seviye " + (l + 1), m.baseCost * balance.levelCostBase * balance.levelCostMul[l], () =>
                    {
                        S.SetLevel(k, i, l + 1); SetupPrinter(k, i, true);
                        Celebrate(Layout.PrinterX(i), Layout.PrinterZ(k), l + 1 == balance.maxLevel ? "En üst seviye!" : l + 1 == 3 || l + 1 == 5 ? "Daha çok baskı!" : "Hızlandı!");
                    }, 1.35f);
                }
            }
            int r = S.rooms;
            if (r < SaveData.Rooms && S.OwnedIn(r - 1) > 1)
                Want("r" + r, 0, FrontZ - 1.5f, balance.materials[r].name + "\nodası", balance.materials[r].name + " odası", balance.roomCost[r], () =>
                {
                    S.rooms++; S.SetLevel(r, 1, 1);
                    BuildWorld(); SetupPrinter(r, 1, true);
                    Celebrate(0, Layout.PrinterZ(r), balance.materials[r].name + " açıldı!");
                }, 2.2f);
            if (r == SaveData.Rooms && S.OwnedIn(r - 1) > 1)
                Want("branch", 0, FrontZ - 1.5f, "Yeni\nşube", "Yeni şube", balance.branchCost, NewBranch, 2.2f);
            if (S.workers < balance.maxWorkers && S.sold > 5)
                Want("w" + S.workers, -5.5f, 3.2f, S.workers == CashierIndex ? "Kasiyer\nal" : "İşçi\nal", S.workers == CashierIndex ? "Kasiyer" : "Yeni işçi", balance.WorkerCost(S.workers), Hire, 1.7f);

            for (int i = pads.Count - 1; i >= 0; i--)
                if (!want.Contains(pads[i].id)) { pads[i].Destroy(); pads.RemoveAt(i); }
        }

        /// <summary>Üstteki hedef çubuğunda gösterilen ped: yükseltme dışındakilerin en ucuzu.</summary>
        public Pad GoalPad()
        {
            Pad best = null, up = null;
            foreach (var p in pads)
                if (p.id[0] == 'u') { if (up == null || p.cost < up.cost) up = p; }
                else if (best == null || p.cost - p.paid < best.cost - best.paid) best = p;
            return best ?? up;
        }

        void PayPads(float dt, bool moving)
        {
            payT -= dt;
            foreach (var p in pads)
            {
                p.pop = Mathf.Min(1, p.pop + dt * 4);
                bool on = Hero.Near(p.x, p.z, p.size * .58f);
                p.Scale((p.pop < 1 ? p.pop * 1.15f : 1) * (on ? 1.08f : 1));
                if (!on || moving || S.coins < 1) continue;
                double amt = Math.Min(Math.Min(S.coins, p.cost - p.paid), Math.Max(p.cost * dt / .9, 8 * dt));
                S.coins -= amt; p.paid += amt; S.SetPaid(p.id, p.paid);
                if (payT <= 0)
                {
                    payT = .05f;
                    flying.Add(new FlyCoin { from = Hero.pos + Vector3.up * 1.3f, to = new Vector3(p.x + Random.Range(-.4f, .4f), .1f, p.z + Random.Range(-.4f, .4f)) });
                    p.Refresh();
                    sfx.Blip(500 + (float)(p.paid / p.cost) * 700, .05f, Wave.Sine, .08f);
                }
                if (p.paid < p.cost - .01) continue;
                S.coins = Math.Max(0, Math.Round(S.coins));
                S.ClearPaid(p.id);
                if (S.step < 4) S.step = 4;
                p.Destroy(); pads.Remove(p);
                p.act();
                SyncPads(); S.Write(true); Hud.Refresh();
                break;
            }
        }

        /* ---------- YÜKSELTMELER VE AYARLAR ---------- */

        public bool UpgradeMaxed(int i) => S.upgrades[i] >= balance.upgrades[i].max;
        public double UpgradeCost(int i) => Math.Round(balance.upgrades[i].cost * Math.Pow(balance.upgrades[i].growth, S.upgrades[i]) * CostMul);
        public string UpgradeInfo(int i) => i == 0 ? balance.Carry(S.upgrades[0]) + " parça" : "+%" + S.upgrades[i] * (i == 1 ? 9 : 20);

        public void BuyUpgrade(int i)
        {
            double c = UpgradeCost(i);
            if (UpgradeMaxed(i) || S.coins < c) { sfx.Blip(160, .12f, Wave.Square, .06f); return; }
            S.coins -= c; S.upgrades[i]++;
            sfx.Blip(520, .2f, Wave.Triangle, .16f, 1040);
            Hud.Plus(balance.upgrades[i].name + " +", Hero.pos + Vector3.up * 2.2f);
            Hud.Refresh(); S.Write(true);
        }

        public void ToggleSound() { S.sound = sfx.On = !S.sound; sfx.Blip(660); S.Write(true); }

        /* ---------- EFEKT ---------- */

        void Celebrate(float x, float z, string text)
        {
            Hud.Toast(text); sfx.Fanfare();
            focus = new Vector2(x, z); focusT = .9f; shake = .25f;
            for (int i = 0; i < 70; i++)
                confetti.Add(new Confetti { p = new Vector3(x, 1.5f, z), v = new Vector3(Random.Range(-4f, 4f), Random.Range(4f, 9f), Random.Range(-4f, 4f)), a = Random.Range(0f, 6f), c = i % 4, t = 1.7f });
        }

        void Show(Item it, float x, float y, float z, float dt, float s = 1, float yaw = 0)
        {
            if (it.t < 1)
            {
                it.t = Mathf.Min(1, it.t + dt * 4.5f);
                x = Mathf.Lerp(it.from.x, x, it.t); z = Mathf.Lerp(it.from.z, z, it.t);
                y = Mathf.Lerp(it.from.y, y, it.t) + Mathf.Sin(it.t * Mathf.PI) * 1.1f;
            }
            it.pos = new Vector3(x, y, z);
            itemBatch[it.mat].Put(x, y, z, s, yaw);
        }

        void ShowCarried(Actor a, List<Item> items, float dt)
        {
            float s = Mathf.Sin(a.yaw), c = Mathf.Cos(a.yaw);
            for (int i = 0; i < items.Count; i++)
            {
                float side = (i % 2 - .5f) * (items.Count > 1 ? .44f : 0) + Mathf.Sin(a.phase) * .012f * (i >> 1);
                Show(items[i], a.pos.x + s * .56f + c * side, a.pos.y + .82f + (i >> 1) * .44f, a.pos.z + c * .56f - s * side, dt, .82f, a.yaw);
            }
        }

        void UpdateEffects(float dt)
        {
            for (int i = flying.Count - 1; i >= 0; i--)
            {
                var c = flying[i];
                c.t += dt * 3; flying[i] = c;
                if (c.t < 0) continue;
                float t = Mathf.Min(1, c.t);
                var p = Vector3.Lerp(c.from, c.toHero ? Hero.pos + Vector3.up * 1.2f : c.to, t);
                coinBatch.Put(p.x, p.y + Mathf.Sin(t * Mathf.PI) * 1.3f, p.z, 1.1f, 0, t * 9);
                if (c.t >= 1) flying.RemoveAt(i);
            }
            for (int i = confetti.Count - 1; i >= 0; i--)
            {
                var c = confetti[i];
                c.t -= dt; c.v.y -= 16 * dt; c.p += c.v * dt; c.p.y = Mathf.Max(.05f, c.p.y); c.a += dt * 9;
                confetti[i] = c;
                confettiBatch[c.c].Put(c.p.x, c.p.y, c.p.z, 1.3f, c.a, c.a);
                if (c.t <= 0) confetti.RemoveAt(i);
            }
        }

        /* ---------- OYUN DÖNGÜSÜ ---------- */

        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, .05f);
            if (!Paused)
            {
                Step(dt, ReadInput());
                if ((hudT -= dt) <= 0) { hudT = .1f; Hud.Refresh(); }
            }
            MoveCamera(Paused ? 0 : dt);
            foreach (var b in itemBatch) b.Draw();
            foreach (var b in confettiBatch) b.Draw();
            coinBatch.Draw();
        }

        Vector2 ReadInput()
        {
            var v = Hud.Stick.Value;
            var k = Keyboard.current;
            if (k != null)
            {
                var kv = new Vector2(
                    (k.dKey.isPressed || k.rightArrowKey.isPressed ? 1 : 0) - (k.aKey.isPressed || k.leftArrowKey.isPressed ? 1 : 0),
                    (k.wKey.isPressed || k.upArrowKey.isPressed ? 1 : 0) - (k.sKey.isPressed || k.downArrowKey.isPressed ? 1 : 0));
                if (kv != Vector2.zero) { v += kv; Hud.Stick.Touched = true; }
            }
            return Vector2.ClampMagnitude(v, 1);
        }

        /// <summary>Oyunu bir adım ilerletir. move: x sağ, y yukarı (sokağa doğru).</summary>
        public void Step(float dt, Vector2 move)
        {
            time += dt; Turbo -= dt;
            float turbo = Turbo > 0 ? 2 : 1;
            foreach (var b in itemBatch) b.Clear();
            foreach (var b in confettiBatch) b.Clear();
            coinBatch.Clear();

            for (int i = 0; i < cars.Count; i++)
            {
                float v = i % 2 == 1 ? -5 - i : 4 + i;
                var p = cars[i].position; p.x += v * dt;
                if (Mathf.Abs(p.x) > 30) p.x = -30 * Mathf.Sign(v);
                cars[i].position = p;
            }

            bool moving = MoveHero(dt, move);
            UpdatePrinters(dt, turbo);
            PickAndDrop(dt);
            UpdateCustomers(dt);
            UpdateCash(dt);
            UpdateWorkers(dt);
            PayPads(dt, moving);
            UpdateTurbo(dt);
            UpdateEffects(dt);
            UpdateArrow();

            if ((saveT -= dt) <= 0) { saveT = 3; bool flush = (flushT -= 3) <= 0; if (flush) flushT = 15; S.Write(flush); }
        }

        bool MoveHero(float dt, Vector2 move)
        {
            float v = balance.heroSpeed * (1 + S.upgrades[1] * .09f) * (Turbo > 0 ? 1.35f : 1);
            bool moving = move.magnitude > .05f;
            if (moving) { Hero.pos += new Vector3(move.x, 0, move.y) * (v * dt); Hero.Face(move.x, move.y, dt); }
            Collide(.42f);
            Hero.Animate(moving, dt, bag.Count > 0);
            return moving;
        }

        void Collide(float r)
        {
            ref var pos = ref Hero.pos;
            foreach (var p in printers) Block(ref pos, r, p.x - 1.05f, p.x + 1.05f, p.z - 1.9f, p.z + .9f);
            Block(ref pos, r, -3.75f, 3.75f, 4.85f, 6.2f);
            bool frontPad = pads.Any(p => p.id[0] == 'r' || p.id == "branch");
            pos.x = Mathf.Clamp(pos.x, -Layout.HalfWidth + .45f, Layout.HalfWidth - .45f);
            pos.z = Mathf.Clamp(pos.z, FrontZ - (frontPad ? 2.4f : -.4f), 5.8f);
            if (pos.z < FrontZ + .2f) pos.x = Mathf.Clamp(pos.x, -2.6f, 2.6f);
        }

        static void Block(ref Vector3 p, float r, float x0, float x1, float z0, float z1)
        {
            float x = Mathf.Clamp(p.x, x0, x1), z = Mathf.Clamp(p.z, z0, z1), dx = p.x - x, dz = p.z - z, d = Mathf.Sqrt(dx * dx + dz * dz);
            if (d >= r) return;
            if (d > .001f) { p.x = x + dx / d * r; p.z = z + dz / d * r; return; }
            float a = p.x - x0, b = x1 - p.x, c = p.z - z0, e = z1 - p.z, m = Mathf.Min(Mathf.Min(a, b), Mathf.Min(c, e));
            if (m == a) p.x = x0 - r; else if (m == b) p.x = x1 + r; else if (m == c) p.z = z0 - r; else p.z = z1 + r;
        }

        void UpdatePrinters(float dt, float turbo)
        {
            foreach (var p in printers)
            {
                int lv = S.Level(p.room, p.col), cap = balance.trayCapacity;
                bool full = p.tray.Count >= cap;
                if (!full) p.progress += dt * turbo / (balance.materials[p.room].printTime * Mathf.Pow(.84f, lv - 1));
                if (p.progress >= 1)
                {
                    p.progress = 0; p.squash = 1;
                    int n = lv > 4 ? 3 : lv > 2 ? 2 : 1;
                    for (int i = 0; i < n && p.tray.Count < cap; i++) p.tray.Add(MakeItem(p, .8f).Hand());
                }
                p.Animate(time, dt, full, turbo);
                for (int i = 0; i < p.tray.Count; i++) Show(p.tray[i], p.x - .62f + i % 3 * .62f, .7f + i / 3 * .5f, p.z - 1.42f, dt, .9f);
            }
        }

        static Item TakeLast(List<Item> l) { var it = l[^1]; l.RemoveAt(l.Count - 1); return it.Hand(); }

        void PickAndDrop(float dt)
        {
            pickT -= dt; dropT -= dt;
            if (pickT <= 0 && bag.Count < balance.Carry(S.upgrades[0]))
            {
                var p = printers.Find(q => q.tray.Count > 0 && Hero.Near(q.x, q.z - 1.6f, 1.55f));
                if (p != null)
                {
                    bag.Add(TakeLast(p.tray)); pickT = .07f;
                    sfx.Blip(380 + Mathf.Min(streak++, 14) * 45, .07f);
                    if (S.step == 0) S.step = 1;
                }
                else streak = 0;
            }
            if (dropT <= 0 && Mathf.Abs(Hero.pos.x) < 4.6f && Hero.pos.z > 3.6f)
                for (int i = bag.Count - 1; i >= 0; i--)
                {
                    var it = bag[i];
                    if (counter[it.mat].Count >= balance.counterCapacity) continue;
                    bag.RemoveAt(i); counter[it.mat].Add(it.Hand()); dropT = .055f;
                    sfx.Blip(620, .06f, Wave.Sine, .12f);
                    if (S.step == 1) S.step = 2;
                    break;
                }
            for (int m = 0; m < counter.Length; m++)
                for (int i = 0; i < counter[m].Count; i++)
                    Show(counter[m][i], Layout.CounterX(m) + (i % 2 - .5f) * .6f, .95f + (Mathf.Min(i, 7) >> 2) * .5f, Layout.CounterZ + ((i >> 1) % 2 - .5f) * .5f, dt, .85f);
            ShowCarried(Hero, bag, dt);
        }

        void UpdateCash(float dt)
        {
            int n = Mathf.Min(72, Mathf.CeilToInt((float)Math.Sqrt(S.pile / GainMul) * 2.2f));
            for (int i = 0; i < n; i++) coinBatch.Put(Layout.CashX - .55f + i % 3 * .55f, .06f + i / 9 * .09f, Layout.CashZ - .55f + i / 3 % 3 * .55f);
            bool grab = Hero.Near(Layout.CashX, Layout.CashZ - .2f, 1.7f);
            if (S.pile <= 0 || !(grab || (HasCashier && (cashT -= dt) <= 0))) return;
            double a = S.pile;
            S.coins += a; S.pile = 0; cashT = 1.5f;
            for (int i = 0; i < Mathf.Min(24, 4 + n); i++)
                flying.Add(new FlyCoin { from = new Vector3(Layout.CashX + Random.Range(-.6f, .6f), .4f, Layout.CashZ + Random.Range(-.6f, .6f)), toHero = true, t = i * -.018f });
            if (grab) { Hud.Plus("+" + UiKit.Fmt(a), Hero.pos + Vector3.up * 2.4f); sfx.Cash(); }
            if (S.step == 2) S.step = 3;
            Hud.Refresh();
        }

        void UpdateTurbo(float dt)
        {
            boltT -= dt;
            if (!bolt.gameObject.activeSelf)
            {
                if (boltT > 0 || !Hud.Stick.Touched) return;
                bolt.position = new Vector3(Random.value < .5f ? -Layout.Aisle : Layout.Aisle, .1f, Random.Range(Layout.PrinterZ(S.rooms - 1) - 2, 3f));
                bolt.gameObject.SetActive(true); boltLife = 14;
            }
            bolt.Rotate(0, dt * 172, 0, Space.World);
            boltLife -= dt;
            if (Hero.Near(bolt.position.x, bolt.position.z, 1)) { Turbo = balance.turboSeconds; Hud.Toast("Turbo!"); sfx.Fanfare(); boltLife = 0; }
            if (boltLife <= 0) { bolt.gameObject.SetActive(false); boltT = balance.turboEvery; }
        }

        void UpdateArrow()
        {
            Vector3? a = null;   // x, yükseklik, z
            var cash = new Vector3(Layout.CashX, .9f, Layout.CashZ);
            if (S.step == 0) a = new Vector3(printers[0].x, 2, printers[0].z - 1.4f);
            else if (S.step == 1) a = new Vector3(0, 1.4f, 4.6f);
            else if (S.step == 2) { if (S.pile > 0) a = cash; }
            else
            {
                var p = GoalPad();
                if (p != null && S.coins >= p.cost - p.paid) a = new Vector3(p.x, .5f, p.z);
                else if (p != null && S.pile > 0 && !HasCashier && S.coins + S.pile >= p.cost - p.paid) a = cash;
            }
            arrow.gameObject.SetActive(a.HasValue);
            if (a.HasValue) arrow.SetPositionAndRotation(a.Value + Vector3.up * (.3f + Mathf.Abs(Mathf.Sin(time * 5)) * .4f), cam.transform.rotation);
        }

        void MoveCamera(float dt)
        {
            float x = Hero.pos.x * .7f, z = Hero.pos.z + 1.2f;
            if (focusT > 0) { focusT -= dt; x = x * .35f + focus.x * .65f; z = z * .35f + focus.y * .65f; }
            float k = 1 - Mathf.Pow(.004f, dt);
            camTarget.x += (x - camTarget.x) * k; camTarget.z += (z - camTarget.z) * k;
            shake = Mathf.Max(0, shake - dt);
            // ekran ne kadar darsa kamera o kadar uzaklaşır: telefon ve tablette aynı genişlik görünür
            float dist = Mathf.Clamp(5.6f / (Mathf.Tan(cam.fieldOfView * Mathf.PI / 360) * cam.aspect), 23, 32);
            var look = camTarget + Vector3.right * (Mathf.Sin(time * 70) * shake * .35f);
            cam.transform.position = look + new Vector3(0, dist * .8f, -dist * .6f);
            cam.transform.LookAt(look);
        }

        void OnApplicationPause(bool p) { if (p) S?.Write(true); }
        void OnApplicationQuit() => S?.Write(true);
    }
}
