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

    /// <summary>Yürüyen bir karakter: oyuncu, işçi ya da müşteri.</summary>
    public sealed class Actor
    {
        public Vector3 pos;
        public float yaw, phase;
        public readonly Transform root;
        readonly Transform body, legL, legR, armL, armR;
        readonly MeshFilter bodyF, armLF, armRF;

        public Actor(Models models, Look look, Material mat, Transform parent, float scale = 1.05f)
        {
            root = new GameObject("Karakter").transform;
            root.SetParent(parent, false);
            root.localScale = Vector3.one * scale;
            body = Part(look.body, mat, 0, 0, out bodyF);
            legL = Part(models.leg, mat, -.13f, .44f, out _);
            legR = Part(models.leg, mat, .13f, .44f, out _);
            armL = Part(look.arm, mat, -.29f, .9f, out armLF);
            armR = Part(look.arm, mat, .29f, .9f, out armRF);
            phase = Random.value * 6;
        }

        Transform Part(Mesh m, Material mat, float x, float y, out MeshFilter f)
        {
            var g = new GameObject(m.name);
            g.transform.SetParent(root, false);
            g.transform.localPosition = new Vector3(x, y, 0);
            f = g.AddComponent<MeshFilter>(); f.sharedMesh = m;
            g.AddComponent<MeshRenderer>().sharedMaterial = mat;
            return g.transform;
        }

        public void SetLook(Look l) { bodyF.sharedMesh = l.body; armLF.sharedMesh = armRF.sharedMesh = l.arm; }

        public void Animate(bool moving, float dt, bool carrying)
        {
            phase += dt * (moving ? 13 : 3);
            float s = moving ? Mathf.Sin(phase) * .8f : 0;
            legL.localRotation = MeshKit.Rot(s, 0, 0);
            legR.localRotation = MeshKit.Rot(-s, 0, 0);
            armL.localRotation = MeshKit.Rot(carrying ? -1.35f : -s * .8f, 0, -.174f);
            armR.localRotation = MeshKit.Rot(carrying ? -1.35f : s * .8f, 0, .174f);
            body.localPosition = new Vector3(0, moving ? Mathf.Abs(Mathf.Sin(phase)) * .07f : Mathf.Sin(phase) * .012f, 0);
            root.SetPositionAndRotation(pos, Quaternion.Euler(0, yaw * Mathf.Rad2Deg, 0));
        }

        public void Wave(float time) => armR.localRotation = MeshKit.Rot(-2.6f + Mathf.Sin(time * 8) * .35f, 0, .174f);

        public void Face(float dx, float dz, float dt)
        {
            float d = Mathf.DeltaAngle(yaw * Mathf.Rad2Deg, Mathf.Atan2(dx, dz) * Mathf.Rad2Deg) * Mathf.Deg2Rad;
            yaw += d * Mathf.Min(1, dt * 13);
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
}
