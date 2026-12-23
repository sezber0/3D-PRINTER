using System.Collections.Generic;
using UnityEngine;

namespace BaskiKralligi
{
    /// <summary>Taşınan bir ürün. Yer değiştirirken son çizildiği yerden yeni yerine yay çizerek uçar.</summary>
    public sealed class Item
    {
        public int mat;
        public double value;
        public Vector3 pos, from;
        public float t = 1;
        public Item Hand() { from = pos; t = 0; return this; }
    }

    /// <summary>Yürüyen, kemikli bir insan: oyuncu, işçi, kasiyer ya da müşteri.</summary>
    public sealed class Actor
    {
        public Vector3 pos;
        public float yaw, phase;
        public readonly Transform root;
        readonly Transform[] bones = new Transform[People.Joints.Length];
        readonly SkinnedMeshRenderer skin;
        readonly float size;
        float stride;   // 0 duruyor, 1 yürüyor: hareketler arasında yumuşak geçiş

        public Actor(Mesh look, Material mat, Transform parent, float size = 1.12f)
        {
            this.size = size;
            root = new GameObject("Karakter").transform;
            root.SetParent(parent, false);
            for (int i = 0; i < bones.Length; i++)
            {
                var (x, y, up) = People.Joints[i];
                bones[i] = new GameObject("Kemik " + i).transform;
                bones[i].SetParent(up < 0 ? root : bones[up], false);
                bones[i].localPosition = up < 0 ? new Vector3(x, y, 0) : new Vector3(x - People.Joints[up].x, y - People.Joints[up].y, 0);
            }
            var g = new GameObject("Model");
            g.transform.SetParent(root, false);
            skin = g.AddComponent<SkinnedMeshRenderer>();
            skin.sharedMaterial = mat; skin.bones = bones; skin.rootBone = bones[0];
            skin.quality = SkinQuality.Bone2;
            skin.localBounds = new Bounds(new Vector3(0, 1, 0), new Vector3(2.4f, 2.6f, 2.4f));
            phase = Random.value * 6;
            SetLook(look);
        }

        /// <summary>Görünüşü değiştirir; boy ve en her seferinde biraz farklı olur.</summary>
        public void SetLook(Mesh look)
        {
            skin.sharedMesh = look;
            root.localScale = new Vector3(size * Random.Range(.96f, 1.02f), size * Random.Range(.95f, 1.03f), size);
        }

        void Pose(int bone, float x, float y = 0, float z = 0) => bones[bone].localRotation = MeshKit.Rot(x, y, z);

        public void Animate(bool moving, float dt, bool carrying)
        {
            phase += dt * (moving ? 11 : 2);
            stride += ((moving ? 1 : 0) - stride) * Mathf.Min(1, dt * 10);
            float a = stride, s = Mathf.Sin(phase), c = Mathf.Cos(phase);
            Pose(6, s * .62f * a); Pose(8, -s * .62f * a);
            Pose(7, (.12f + Mathf.Max(0, -c) * 1.05f) * a); Pose(9, (.12f + Mathf.Max(0, c) * 1.05f) * a);
            bones[0].localPosition = new Vector3(0, Mathf.Abs(c) * .035f * a + (1 - a) * s * .004f, 0);
            Pose(0, .07f * a - (carrying ? .06f : 0), s * .07f * a);
            Pose(1, 0, -s * .07f * a + (1 - a) * Mathf.Sin(phase * .37f) * .25f);
            if (carrying) { Pose(2, -.62f); Pose(4, -.62f); Pose(3, -.85f); Pose(5, -.85f); }
            else
            {
                float elbow = -.18f - .45f * a;
                Pose(2, -s * .55f * a, 0, -.09f); Pose(4, s * .55f * a, 0, .09f); Pose(3, elbow); Pose(5, elbow);
            }
            root.SetPositionAndRotation(pos, Quaternion.Euler(0, yaw * Mathf.Rad2Deg, 0));
        }

        /// <summary>İşe alınmayı bekleyen aday el sallar.</summary>
        public void Wave(float time) { Pose(4, -2.5f, 0, .2f); Pose(5, 0, 0, Mathf.Sin(time * 7) * .45f); }

        /// <summary>Kasiyer ürünleri okutur.</summary>
        public void Scan(float time)
        {
            float s = Mathf.Sin(time * 9) * .25f;
            Pose(2, -.75f + s, 0, -.09f); Pose(4, -.75f - s, 0, .09f); Pose(3, -.7f); Pose(5, -.7f); Pose(1, .25f);
        }

        public void Face(float dx, float dz, float dt)
        {
            float d = Mathf.DeltaAngle(yaw * Mathf.Rad2Deg, Mathf.Atan2(dx, dz) * Mathf.Rad2Deg) * Mathf.Deg2Rad;
            yaw += d * Mathf.Min(1, dt * 11);
        }

        /// <summary>Hedefe yürür; vardığında true döner.</summary>
        public bool Go(Vector2 to, float speed, float dt)
        {
            float dx = to.x - pos.x, dz = to.y - pos.z, d = Mathf.Sqrt(dx * dx + dz * dz), s = speed * dt;
            if (d <= s + .02f) { pos.x = to.x; pos.z = to.y; return true; }
            pos.x += dx / d * s; pos.z += dz / d * s;
            Face(dx, dz, dt);
            return false;
        }

        public bool Near(float x, float z, float r) { float dx = pos.x - x, dz = pos.z - z; return dx * dx + dz * dz < r * r; }
    }

    public sealed class Printer
    {
        public int room, col;
        public float x, z, progress, pop = 1, squash;
        public readonly List<Item> tray = new();
        readonly Transform root, beam, head;
        readonly MeshFilter bodyF, headF;
        readonly MeshRenderer print;
        readonly Material printMat;
        static readonly int ClipY = Shader.PropertyToID("_ClipY");

        public Printer(int room, int col, Models m, Material solid, Material clip, Transform parent)
        {
            this.room = room; this.col = col;
            x = Layout.PrinterX(col); z = Layout.PrinterZ(room);
            progress = Random.value * .4f;
            root = new GameObject($"Yazici {room + 1}-{col + 1}").transform;
            root.SetParent(parent, false);
            root.position = new Vector3(x, 0, z);
            bodyF = Part("Govde", null, solid, out _);
            headF = Part("Kafa", null, solid, out _); head = headF.transform;
            beam = Part("Kiris", m.beam, solid, out _).transform;
            printMat = new Material(clip);
            var pf = Part("Baski", m.items[room], printMat, out print);
            pf.transform.localPosition = new Vector3(0, .6f, 0);
            pf.transform.localScale = Vector3.one * 1.75f;
        }

        MeshFilter Part(string n, Mesh m, Material mat, out MeshRenderer r)
        {
            var g = new GameObject(n);
            g.transform.SetParent(root, false);
            var f = g.AddComponent<MeshFilter>(); f.sharedMesh = m;
            r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = mat;
            return f;
        }

        public void SetLevel(Models m, int level, Color mat, bool animate)
        {
            Object.Destroy(bodyF.sharedMesh); Object.Destroy(headF.sharedMesh);
            bodyF.sharedMesh = m.PrinterBody(level, mat);
            headF.sharedMesh = m.PrinterHead(level);
            pop = animate ? .2f : 1;
        }

        public void Animate(float time, float dt, bool full, float turbo)
        {
            if (pop < 1)
            {
                pop = Mathf.Min(1, pop + dt * 3);
                root.localScale = Vector3.one * (1 + Mathf.Sin(pop * 9) * (1 - pop) * .45f - (1 - pop) * .6f);
            }
            else
            {
                squash = Mathf.Max(0, squash - dt * 5);
                root.localScale = new Vector3(1 + squash * .07f, 1 - squash * .07f, 1 + squash * .07f);
            }
            float h = .6f + progress;
            printMat.SetFloat(ClipY, full ? 9 : h);
            print.enabled = progress > .01f;
            beam.localPosition = new Vector3(0, Mathf.Min(2, h + .35f), 0);
            head.localPosition = new Vector3(full ? .7f : Mathf.Sin(time * 9 * turbo + x) * .42f, h + .02f, full ? 0 : Mathf.Cos(time * 5 * turbo + z) * .25f);
        }

        public void Destroy()
        {
            Object.Destroy(bodyF.sharedMesh); Object.Destroy(headF.sharedMesh); Object.Destroy(printMat);
            Object.Destroy(root.gameObject);
        }
    }

    /// <summary>Market kasası: ürünler banttan geçer, okutulur, poşete girer.</summary>
    public sealed class Till
    {
        public sealed class OnBelt { public Item item; public float p; }

        public readonly int index;
        public readonly float x;
        public readonly List<OnBelt> belt = new();
        public readonly List<Item> done = new();
        public float scan, place, collect, pop = 1;
        public Actor cashier;
        readonly Transform root;
        readonly MeshFilter body;
        readonly MeshRenderer lamp;

        public Till(int index, Models m, Material solid, Transform parent)
        {
            this.index = index; x = Layout.TillX(index);
            root = new GameObject("Kasa " + (index + 1)).transform;
            root.SetParent(parent, false);
            root.position = new Vector3(x, 0, Layout.CounterZ);
            body = Part("Govde", null, solid, out _);
            Part("Bant", m.belt, m.beltMat, out _);
            Part("Ekran", m.screen, m.screenMat, out _);
            Part("Lamba", m.lamp, m.lampMats[0], out lamp).transform.localPosition = new Vector3(1.36f, 2.75f, .42f);
        }

        MeshFilter Part(string n, Mesh m, Material mat, out MeshRenderer r)
        {
            var g = new GameObject(n);
            g.transform.SetParent(root, false);
            var f = g.AddComponent<MeshFilter>(); f.sharedMesh = m;
            r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = mat;
            return f;
        }

        public void SetLevel(Models m, int level, bool animate)
        {
            if (body.sharedMesh) Object.Destroy(body.sharedMesh);
            body.sharedMesh = m.TillBody(level);
            pop = animate ? .2f : 1;
        }

        public void SetLamp(Material m) { if (lamp.sharedMaterial != m) lamp.sharedMaterial = m; }

        public void Animate(float dt)
        {
            if (pop >= 1) return;
            pop = Mathf.Min(1, pop + dt * 3);
            root.localScale = Vector3.one * (1 + Mathf.Sin(pop * 9) * (1 - pop) * .45f - (1 - pop) * .6f);
        }

        public void Destroy()
        {
            Object.Destroy(body.sharedMesh); Object.Destroy(root.gameObject);
            if (cashier != null) Object.Destroy(cashier.root.gameObject);
        }
    }
}
