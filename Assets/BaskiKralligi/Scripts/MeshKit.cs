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
    }

    /// <summary>Renkli şekilleri tek mesh'te birleştirir: her model tek çizim çağrısı olur.</summary>
    public sealed class MeshKit
    {
        readonly List<Vector3> v = new(), n = new();
        readonly List<Color32> c = new();
        readonly List<int> t = new();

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
                v.Add(pos + rot * Vector3.Scale(s.v[i], scale));
                n.Add((rot * new Vector3(s.n[i].x / scale.x, s.n[i].y / scale.y, s.n[i].z / scale.z)).normalized);
                c.Add(col);
            }
            float Facing(int a, int b, int d) => Vector3.Dot(Vector3.Cross(v[b] - v[a], v[d] - v[a]), n[a] + n[b] + n[d]);
            float all = 0;
            if (s.uniform) for (int i = 0; i < s.t.Length; i += 3) all += Facing(start + s.t[i], start + s.t[i + 1], start + s.t[i + 2]);
            for (int i = 0; i < s.t.Length; i += 3)
            {
                int a = start + s.t[i], b = start + s.t[i + 1], d = start + s.t[i + 2];
                if ((s.uniform ? all : Facing(a, b, d)) < 0) (b, d) = (d, b);
                t.Add(a); t.Add(b); t.Add(d);
            }
            return this;
        }

        public Mesh Build(string name)
        {
            var m = new Mesh { name = name };
            if (v.Count > 65000) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            m.SetVertices(v); m.SetNormals(n); m.SetColors(c); m.SetTriangles(t, 0);
            m.RecalculateBounds();
            return m;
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
