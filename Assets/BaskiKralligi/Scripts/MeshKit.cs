using System;
using System.Collections.Generic;
using UnityEngine;

namespace BaskiKralligi
{
    /// <summary>Tek bir basit şeklin köşe, normal ve üçgenleri.</summary>
    public sealed class Shape
    {
        public Vector3[] v, n;
        public int[] t;
        public bool uniform;   // üçgenlerin hepsi aynı yöne bakıyor: yön parça parça değil topluca düzeltilir

        static Shape Grid(int nu, int nv, Func<int, int, (Vector3 p, Vector3 n)> f)
        {
            var s = new Shape { v = new Vector3[(nu + 1) * (nv + 1)], n = new Vector3[(nu + 1) * (nv + 1)], t = new int[nu * nv * 6], uniform = true };
            for (int j = 0; j <= nv; j++)
                for (int i = 0; i <= nu; i++) (s.v[j * (nu + 1) + i], s.n[j * (nu + 1) + i]) = f(i, j);
            int k = 0;
            for (int j = 0; j < nv; j++)
                for (int i = 0; i < nu; i++)
                {
                    int a = j * (nu + 1) + i, b = a + 1, c = a + nu + 1, d = c + 1;
                    s.t[k++] = a; s.t[k++] = b; s.t[k++] = c;
                    s.t[k++] = b; s.t[k++] = d; s.t[k++] = c;
                }
            return s;
        }

        public static Shape Box(float w, float h, float d)
        {
            var s = new Shape { v = new Vector3[24], n = new Vector3[24], t = new int[36] };
            var half = new Vector3(w, h, d) * .5f;
            int vi = 0, ti = 0;
            for (int axis = 0; axis < 3; axis++)
                for (int sign = -1; sign <= 1; sign += 2)
                {
                    int a = (axis + 1) % 3, b = (axis + 2) % 3, start = vi;
                    for (int q = 0; q < 4; q++)
                    {
                        Vector3 p = default, n = default;
                        p[axis] = half[axis] * sign; n[axis] = sign;
                        p[a] = half[a] * (q == 0 || q == 3 ? -1 : 1);
                        p[b] = half[b] * (q < 2 ? -1 : 1);
                        s.v[vi] = p; s.n[vi++] = n;
                    }
                    foreach (int o in new[] { 0, 1, 2, 0, 2, 3 }) s.t[ti++] = start + o;
                }
            return s;
        }

        public static Shape Cyl(float top, float bottom, float h, int n = 16)
        {
            float slope = (bottom - top) / h;
            var side = Grid(n, 1, (i, j) =>
            {
                float a = i * Mathf.PI * 2 / n, r = j == 0 ? bottom : top;
                var d = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a));
                return (d * r + Vector3.up * (j - .5f) * h, new Vector3(d.x, slope, d.z).normalized);
            });
            var v = new List<Vector3>(side.v); var nn = new List<Vector3>(side.n); var t = new List<int>(side.t);
            for (int cap = 0; cap < 2; cap++)
            {
                float r = cap == 0 ? bottom : top;
                if (r <= 0) continue;
                var up = cap == 0 ? Vector3.down : Vector3.up;
                int c = v.Count;
                v.Add(up * h * .5f); nn.Add(up);
                for (int i = 0; i <= n; i++)
                {
                    float a = i * Mathf.PI * 2 / n;
                    v.Add(new Vector3(Mathf.Sin(a) * r, up.y * h * .5f, Mathf.Cos(a) * r)); nn.Add(up);
                    if (i > 0) { t.Add(c); t.Add(c + i); t.Add(c + i + 1); }
                }
            }
            return new Shape { v = v.ToArray(), n = nn.ToArray(), t = t.ToArray() };
        }

        /// <summary>Küre; theta küçültülürse üstten kesilmiş kubbe olur.</summary>
        public static Shape Ball(float r, int n = 14, int rows = 0, float theta = Mathf.PI)
        {
            if (rows == 0) rows = Mathf.Max(3, (int)(n * .7f));
            return Grid(n, rows, (i, j) =>
            {
                float a = i * Mathf.PI * 2 / n, b = j * theta / rows;
                var d = new Vector3(Mathf.Cos(a) * Mathf.Sin(b), Mathf.Cos(b), Mathf.Sin(a) * Mathf.Sin(b));
                return (d * r, d);
            });
        }

        /// <summary>(yarıçap, yükseklik) çiftlerinden döndürülmüş gövde: vazo, kupa.</summary>
        public static Shape Lathe(int n, params float[] ry)
        {
            int m = ry.Length / 2;
            var nor = new Vector2[m];
            for (int i = 0; i < m; i++)
            {
                int a = Mathf.Max(0, i - 1), b = Mathf.Min(m - 1, i + 1);
                nor[i] = new Vector2(ry[b * 2 + 1] - ry[a * 2 + 1], -(ry[b * 2] - ry[a * 2])).normalized;
            }
            return Grid(n, m - 1, (i, j) =>
            {
                float a = i * Mathf.PI * 2 / n, s = Mathf.Sin(a), c = Mathf.Cos(a);
                return (new Vector3(ry[j * 2] * s, ry[j * 2 + 1], ry[j * 2] * c), new Vector3(nor[j].x * s, nor[j].y, nor[j].x * c));
            });
        }

        public static Shape Torus(float R, float r, int radial, int tubular) => Grid(tubular, radial, (i, j) =>
        {
            float u = i * Mathf.PI * 2 / tubular, w = j * Mathf.PI * 2 / radial;
            var c = new Vector3(Mathf.Cos(u), Mathf.Sin(u), 0);
            var d = c * Mathf.Cos(w) + Vector3.forward * Mathf.Sin(w);
            return (c * R + d * r, d);
        });

        /// <summary>Kapalı bir yan profili (x, y) z ekseninde kalınlaştırır; bevel kenarları yumuşatır. Araba gövdesi gibi.</summary>
        public static Shape Prism(float depth, float bevel, params float[] xy)
        {
            int m = xy.Length / 2;
            var p = new List<Vector2>();
            for (int i = 0; i < m; i++) p.Add(new Vector2(xy[i * 2], xy[i * 2 + 1]));
            float area = 0;
            for (int i = 0; i < m; i++) { var a = p[i]; var b = p[(i + 1) % m]; area += a.x * b.y - b.x * a.y; }
            if (area < 0) p.Reverse();

            Vector2 Out(Vector2 a, Vector2 b) { var d = (b - a).normalized; return new Vector2(d.y, -d.x); }
            Vector2[] Grow(float by)
            {
                var o = new Vector2[m];
                for (int i = 0; i < m; i++)
                {
                    Vector2 n0 = Out(p[(i + m - 1) % m], p[i]), n1 = Out(p[i], p[(i + 1) % m]);
                    o[i] = p[i] + (n0 + n1) * (by / Mathf.Max(.4f, 1 + Vector2.Dot(n0, n1)));
                }
                return o;
            }

            var v = new List<Vector3>(); var nn = new List<Vector3>(); var t = new List<int>();
            float h = depth / 2;
            var rings = bevel > 0
                ? new[] { (-h - bevel, 0f), (-h - bevel * .3f, bevel * .7f), (-h, bevel), (h, bevel), (h + bevel * .3f, bevel * .7f), (h + bevel, 0f) }
                : new[] { (-h, 0f), (h, 0f) };
            for (int r = 0; r + 1 < rings.Length; r++)
            {
                var a = Grow(rings[r].Item2); var b = Grow(rings[r + 1].Item2);
                for (int i = 0; i < m; i++)
                {
                    int j = (i + 1) % m, s0 = v.Count;
                    v.Add(new Vector3(a[i].x, a[i].y, rings[r].Item1)); v.Add(new Vector3(a[j].x, a[j].y, rings[r].Item1));
                    v.Add(new Vector3(b[j].x, b[j].y, rings[r + 1].Item1)); v.Add(new Vector3(b[i].x, b[i].y, rings[r + 1].Item1));
                    var o = Out(p[i], p[j]);
                    var n = Vector3.Cross(v[s0 + 1] - v[s0], v[s0 + 3] - v[s0]).normalized;
                    if (n.x * o.x + n.y * o.y < 0) n = -n;
                    for (int q = 0; q < 4; q++) nn.Add(n);
                    foreach (int q in new[] { 0, 1, 2, 0, 2, 3 }) t.Add(s0 + q);
                }
            }
            var tri = Triangulate(p);
            foreach (float side in new[] { -1f, 1f })
            {
                int s0 = v.Count;
                foreach (var q in p) { v.Add(new Vector3(q.x, q.y, side * (h + bevel))); nn.Add(new Vector3(0, 0, side)); }
                foreach (int q in tri) t.Add(s0 + q);
            }
            return new Shape { v = v.ToArray(), n = nn.ToArray(), t = t.ToArray() };
        }

        /// <summary>Kulak kesme yöntemiyle çokgeni üçgenlere böler (saat yönünün tersine sıralı noktalar).</summary>
        static List<int> Triangulate(List<Vector2> p)
        {
            static float Turn(Vector2 a, Vector2 b, Vector2 c) => (b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x);
            var left = new List<int>(); var t = new List<int>();
            for (int i = 0; i < p.Count; i++) left.Add(i);
            while (left.Count > 2)
            {
                bool cut = false;
                for (int i = 0; i < left.Count && !cut; i++)
                {
                    int a = left[(i + left.Count - 1) % left.Count], b = left[i], c = left[(i + 1) % left.Count];
                    if (Turn(p[a], p[b], p[c]) <= 0) continue;
                    bool inside = false;
                    foreach (int q in left)
                        if (q != a && q != b && q != c && Turn(p[a], p[b], p[q]) >= 0 && Turn(p[b], p[c], p[q]) >= 0 && Turn(p[c], p[a], p[q]) >= 0) { inside = true; break; }
                    if (inside) continue;
                    t.Add(a); t.Add(b); t.Add(c); left.RemoveAt(i); cut = true;
                }
                if (!cut) break;
            }
            return t;
        }
    }

    /// <summary>Renkli şekilleri tek mesh'te birleştirir: her model tek çizim çağrısı olur.</summary>
    public sealed class MeshKit
    {
        readonly List<Vector3> v = new(), n = new();
        readonly List<Color32> c = new();
        readonly List<int> t = new();
        readonly List<BoneWeight> w = new();
        readonly bool mirror;

        /// <summary>Kemikli modellerde sonraki şekillerin bağlanacağı kemik.</summary>
        public int bone = -1;

        /// <param name="mirror">Şekiller sokak -Z yönündeymiş gibi verilir, Unity düzenine (+Z) çevrilir.</param>
        public MeshKit(bool mirror = false) => this.mirror = mirror;

        public static Color32 Hex(string s)
        {
            int x = Convert.ToInt32(s.Substring(1), 16);
            return new Color32((byte)(x >> 16), (byte)(x >> 8), (byte)x, 255);
        }

        /// <summary>Radyan cinsinden X, Y, Z sırasıyla dönüş.</summary>
        public static Quaternion Rot(float x, float y, float z) =>
            Quaternion.AngleAxis(x * Mathf.Rad2Deg, Vector3.right) * Quaternion.AngleAxis(y * Mathf.Rad2Deg, Vector3.up) * Quaternion.AngleAxis(z * Mathf.Rad2Deg, Vector3.forward);

        public MeshKit Add(Shape s, string col, float x = 0, float y = 0, float z = 0, float rx = 0, float ry = 0, float rz = 0) =>
            Add(s, Hex(col), x, y, z, rx, ry, rz);

        public MeshKit Add(Shape s, Color32 col, float x = 0, float y = 0, float z = 0, float rx = 0, float ry = 0, float rz = 0) =>
            Add(s, col, new Vector3(x, y, z), Rot(rx, ry, rz), Vector3.one);

        public MeshKit Add(Shape s, Color32 col, Vector3 pos, Quaternion rot, Vector3 scale)
        {
            int start = v.Count;
            for (int i = 0; i < s.v.Length; i++)
            {
                var p = pos + rot * Vector3.Scale(s.v[i], scale);
                var q = (rot * new Vector3(s.n[i].x / scale.x, s.n[i].y / scale.y, s.n[i].z / scale.z)).normalized;
                if (mirror) { p.z = -p.z; q.z = -q.z; }
                Vertex(p, q, col, bone, 0, 0);
            }
            Triangles(s.t, start, s.uniform);
            return this;
        }

        public int Count => v.Count;

        public void Vertex(Vector3 p, Vector3 normal, Color32 col, int b0, int b1, float w1)
        {
            v.Add(p); n.Add(normal); c.Add(col);
            if (b0 >= 0) w.Add(new BoneWeight { boneIndex0 = b0, boneIndex1 = b1, weight0 = 1 - w1, weight1 = w1 });
        }

        /// <summary>Üçgenleri, yüzleri normallerin yönüne bakacak şekilde ekler.</summary>
        public void Triangles(int[] idx, int start, bool uniform)
        {
            float Facing(int a, int b, int d) => Vector3.Dot(Vector3.Cross(v[b] - v[a], v[d] - v[a]), n[a] + n[b] + n[d]);
            float all = 0;
            if (uniform) for (int i = 0; i < idx.Length; i += 3) all += Facing(start + idx[i], start + idx[i + 1], start + idx[i + 2]);
            for (int i = 0; i < idx.Length; i += 3)
            {
                int a = start + idx[i], b = start + idx[i + 1], d = start + idx[i + 2];
                if ((uniform ? all : Facing(a, b, d)) < 0) (b, d) = (d, b);
                t.Add(a); t.Add(b); t.Add(d);
            }
        }

        public Mesh Build(string name)
        {
            var m = new Mesh { name = name };
            if (v.Count > 65000) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            m.SetVertices(v); m.SetNormals(n); m.SetColors(c); m.SetTriangles(t, 0);
            if (w.Count == v.Count) m.boneWeights = w.ToArray();
            m.RecalculateBounds();
            return m;
        }
    }

    /// <summary>Koddan çizilen küçük dokular (asfalt, kaldırım, yürüyen bant, kasa ekranı). Koordinatlar sol üstten başlar.</summary>
    public sealed class Painter
    {
        readonly int w, h;
        readonly Color[] px;
        readonly System.Random rnd = new(7);

        public Painter(int w, int h, string fill) { this.w = w; this.h = h; px = new Color[w * h]; Box(0, 0, w, h, fill); }

        public float Rnd(float a, float b) => a + (float)rnd.NextDouble() * (b - a);

        public Painter Box(float x, float y, float bw, float bh, string col, float alpha = 1) { Fill(x, y, bw, bh, MeshKit.Hex(col), alpha); return this; }

        void Fill(float x, float y, float bw, float bh, Color c, float alpha)
        {
            int x0 = Mathf.Max(0, Mathf.RoundToInt(x)), x1 = Mathf.Min(w, Mathf.RoundToInt(x + bw)), y0 = Mathf.Max(0, Mathf.RoundToInt(y)), y1 = Mathf.Min(h, Mathf.RoundToInt(y + bh));
            for (int j = y0; j < y1; j++)
                for (int i = x0; i < x1; i++) { int k = (h - 1 - j) * w + i; px[k] = Color.Lerp(px[k], c, alpha); }
        }

        public Painter Noise(int n, float a)
        {
            for (int i = 0; i < n; i++)
            {
                float q = Rnd(1, 2.6f);
                Fill(Rnd(0, w), Rnd(0, h), q, q, rnd.Next(2) == 0 ? Color.black : Color.white, Rnd(0, a));
            }
            return this;
        }

        public Painter Line(float x0, float y0, float x1, float y1, float width, string col)
        {
            float len = Mathf.Max(1, Mathf.Sqrt((x1 - x0) * (x1 - x0) + (y1 - y0) * (y1 - y0)));
            for (float d = 0; d <= len; d += .5f) Box(x0 + (x1 - x0) * d / len - width / 2, y0 + (y1 - y0) * d / len - width / 2, width, width, col);
            return this;
        }

        public Texture2D Build(string name)
        {
            // gölgelendirici rengi gamma uzayında hesapladığı için doku dönüştürülmeden okunur (linear: true)
            var t = new Texture2D(w, h, TextureFormat.RGBA32, true, true) { name = name, wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, anisoLevel = 4 };
            t.SetPixels(px); t.Apply(true, true);
            return t;
        }
    }

    /// <summary>Aynı modelden yüzlercesini tek seferde çizer (ürünler, altınlar, konfeti).</summary>
    public sealed class InstancedBatch
    {
        readonly Mesh mesh;
        readonly Matrix4x4[] items;
        RenderParams rp;
        int count;

        public InstancedBatch(Mesh mesh, Material mat, int max)
        {
            this.mesh = mesh;
            items = new Matrix4x4[max];
            rp = new RenderParams(mat)
            {
                worldBounds = new Bounds(Vector3.zero, Vector3.one * 300),
                shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On,
                receiveShadows = true
            };
        }

        public void Clear() => count = 0;

        public void Put(float x, float y, float z, float s = 1, float yaw = 0, float pitch = 0)
        {
            if (count < items.Length) items[count++] = Matrix4x4.TRS(new Vector3(x, y, z), MeshKit.Rot(pitch, yaw, 0), new Vector3(s, s, s));
        }

        public void Draw() { if (count > 0) Graphics.RenderMeshInstanced(rp, mesh, 0, items, count); }
    }
}
