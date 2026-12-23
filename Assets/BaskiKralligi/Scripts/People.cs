using System.Collections.Generic;
using UnityEngine;
using static BaskiKralligi.Shape;
using static BaskiKralligi.MeshKit;

namespace BaskiKralligi
{
    /// <summary>Bir insanın görünüş tarifi.</summary>
    public sealed class Person
    {
        public string skin, hair, top, pants, shoe = "#2b2a33", style = "short";
        public string belt, skirt, inner, tie, apron, pack, cap;
        public bool female, longSleeve, beard, glass, shades;
    }

    /// <summary>Kemikli insan modellerini kurar: oyuncu, işçiler, kasiyerler ve müşteriler.</summary>
    public sealed class People
    {
        /// <summary>Kemikler: 0 gövde, 1 baş, 2-3 sol kol, 4-5 sağ kol, 6-7 sol bacak, 8-9 sağ bacak. (x, y, üst kemik)</summary>
        public static readonly (float x, float y, int parent)[] Joints =
        {
            (0, 0, -1), (0, 1.5f, 0), (-.225f, 1.39f, 0), (-.225f, 1.12f, 2), (.225f, 1.39f, 0), (.225f, 1.12f, 4),
            (-.095f, .9f, 0), (-.095f, .48f, 6), (.095f, .9f, 0), (.095f, .48f, 8)
        };

        static readonly string[] Skins = { "#f3c6a0", "#e2a67c", "#c68a5e", "#8d5b3c", "#f7d3b5" };
        static readonly string[] Hairs = { "#2a1c16", "#4a2f20", "#1b1a1f", "#8a5a32", "#c79a5a" };
        const string White = "#e9e6e0";

        public readonly Mesh hero, vip;
        public readonly Mesh[] helpers = new Mesh[4], cashiers = new Mesh[3];
        public readonly List<Mesh> shoppers = new();

        public People()
        {
            hero = Build(new() { skin = Skins[0], hair = Hairs[1], top = "#d8352b", pants = "#2f4468", cap = "#d8352b", apron = "#f3efe6", shoe = "#ffffff" });
            vip = Build(new() { skin = Skins[1], hair = Hairs[2], top = "#1f2230", pants = "#1f2230", longSleeve = true, inner = "#ffffff", tie = "#d9a520", shades = true, shoe = "#111111" });
            for (int n = 0; n < 4; n++)
                helpers[n] = Build(new() { skin = Skins[(n + 1) % 5], hair = Hairs[n % 5], female = n % 2 == 1, style = n % 2 == 1 ? "pony" : "short", top = "#23579b", pants = "#2b2f3b", cap = "#f2b61c", apron = "#23374f", beard = n == 2 });
            for (int n = 0; n < 3; n++)
                cashiers[n] = Build(new() { skin = Skins[n * 2 % 5], hair = Hairs[(n + 1) % 5], female = n != 1, style = new[] { "bun", "short", "pony" }[n], top = "#c4161f", pants = "#23242c", longSleeve = true, inner = "#ffffff", glass = n == 1 });

            var looks = new Person[]
            {
                new() { female = true, style = "long", top = "#e9e3d8", pants = "#33486b", longSleeve = true },
                new() { top = "#3c5a80", pants = "#2e3340", inner = "#f4f1ea", longSleeve = true, beard = true },
                new() { female = true, style = "bun", top = "#b5475a", pants = "#23242c", skirt = "#23242c" },
                new() { top = "#f2f0ea", pants = "#5b6b84" },
                new() { top = "#4d6b4a", pants = "#b59b74", longSleeve = true, glass = true },
                new() { female = true, style = "pony", top = "#e0a63a", pants = "#3d5377" },
                new() { top = "#25262d", pants = "#4a5a78", pack = "#c4602f", longSleeve = true },
                new() { female = true, style = "long", top = "#2f7a7a", pants = "#e4ddd0", skirt = "#e4ddd0", longSleeve = true },
                new() { top = "#8a94a6", pants = "#3a3d48", style = "bald", beard = true, longSleeve = true },
                new() { female = true, style = "bun", top = "#7d8fb8", pants = "#4c4452", longSleeve = true, glass = true, hair = White },
                new() { top = "#c9543f", pants = "#3a4c6e" },
                new() { female = true, style = "pony", top = "#f1ede6", pants = "#26262e", pack = "#3e7d6b" },
                new() { top = "#a98a63", pants = "#2f3646", inner = "#ffffff", longSleeve = true, hair = White, glass = true },
                new() { female = true, style = "long", top = "#c77f9a", pants = "#3a4c6e", longSleeve = true },
                new() { top = "#3f6fae", pants = "#c5b594", beard = true },
                new() { female = true, style = "long", top = "#33333c", pants = "#6d86ad", longSleeve = true },
            };
            for (int i = 0; i < looks.Length; i++)
            {
                looks[i].skin = Skins[i * 7 % 5];
                looks[i].hair ??= Hairs[i * 3 % 5];
                shoppers.Add(Build(looks[i]));
            }
        }

        /// <summary>Uzuv halkası: yükseklik, yarıçap, renk ve bağlı olduğu iki kemik.</summary>
        readonly struct Ring
        {
            public readonly float y, r, w2; public readonly string col; public readonly int b, b2;
            public Ring(float y, float r, string col, int b, int b2 = 0, float w2 = 0) { this.y = y; this.r = r; this.col = col; this.b = b; this.b2 = b2; this.w2 = w2; }
        }

        /// <summary>Halkalardan yumuşak bir tüp örer.</summary>
        static void Tube(MeshKit k, Ring[] q, float cx, float cz, float sx = 1, float sz = 1, int n = 12)
        {
            void Row(int i, string col)
            {
                var u = q[Mathf.Max(0, i - 1)]; var d = q[Mathf.Min(q.Length - 1, i + 1)];
                float slope = -(d.r - u.r) / (d.y - u.y);
                for (int j = 0; j <= n; j++)
                {
                    float a = (float)j / n * Mathf.PI * 2, c = Mathf.Cos(a), s = Mathf.Sin(a);
                    k.Vertex(new Vector3(cx + c * q[i].r * sx, q[i].y, cz + s * q[i].r * sz), new Vector3(c / sx, slope, s / sz).normalized, Hex(col), q[i].b, q[i].b2, q[i].w2);
                }
            }
            var t = new int[n * 6];
            for (int j = 0, x = 0; j < n; j++)
                foreach (int o in new[] { j, j + n + 1, j + 1, j + n + 1, j + n + 2, j + 1 }) t[x++] = o;
            for (int i = 0; i < q.Length - 1; i++) { int start = k.Count; Row(i, q[i].col); Row(i + 1, q[i].col); k.Triangles(t, start, false); }
        }

        static Mesh Build(Person o)
        {
            var k = new MeshKit();
            void Add(Shape g, string c, int b, float x, float y, float z, float sx = 1, float sy = 1, float sz = 1, float rx = 0, float rz = 0)
            {
                k.bone = b;
                k.Add(g, Hex(c), new Vector3(x, y, z), Rot(rx, 0, rz), new Vector3(sx, sy, sz));
            }
            string skin = o.skin, hair = o.hair, top = o.top, pants = o.pants, slv = o.longSleeve ? top : skin, leg = o.skirt != null ? skin : pants;
            float w = o.female ? .92f : 1;

            for (int side = 0; side < 2; side++)
            {
                // bacak ve ayakkabı
                float x = side == 0 ? -.095f : .095f; int u = side == 0 ? 6 : 8, l = u + 1;
                Tube(k, new Ring[] { new(.05f, .045f, leg, l), new(.2f, .062f, leg, l), new(.4f, .066f, leg, l), new(.48f, .07f, leg, l, u, .5f), new(.56f, .076f, leg, u), new(.76f, .098f, leg, u), new(.92f, .1f, leg, u), new(.96f, 0, leg, u) }, x, 0, w, 1.05f);
                Add(Ball(.07f), o.shoe, l, x, .055f, .045f, .95f, .72f, 1.85f);
                Add(Box(.1f, .028f, .23f), "#f2efe9", l, x, .015f, .045f);
                // kol ve el
                float ax = (side == 0 ? -.225f : .225f) * w; int au = side == 0 ? 2 : 4, al = au + 1;
                Tube(k, new Ring[] { new(.84f, .03f, slv, al), new(.9f, .036f, slv, al), new(1.05f, .046f, slv, al), new(1.12f, .048f, slv, al, au, .5f), new(1.18f, .052f, top, au), new(1.32f, .064f, top, au), new(1.41f, .056f, top, au), new(1.45f, 0, top, au) }, ax, 0);
                Add(Ball(.045f), skin, al, ax, .8f, .01f, .8f, 1.25f, 1);
                Add(Ball(.018f, 8), skin, al, ax - Mathf.Sign(x) * .03f, .81f, .035f);
            }
            // gövde
            Tube(k, new Ring[]
            {
                new(.83f, 0, pants, 0), new(.86f, .13f, pants, 0), new(.92f, .165f, pants, 0), new(.98f, .155f, o.belt ?? top, 0), new(1, .156f, top, 0),
                new(1.08f, o.female ? .132f : .15f, top, 0), new(1.25f, o.female ? .165f : .18f, top, 0), new(1.36f, .178f, top, 0), new(1.43f, .125f, top, 0),
                new(1.47f, .062f, skin, 0), new(1.56f, .056f, skin, 1), new(1.6f, 0, skin, 1)
            }, 0, 0, 1.16f * w, .76f, 16);
            if (o.skirt != null) Tube(k, new Ring[] { new(.5f, .215f, o.skirt, 0), new(.75f, .19f, o.skirt, 0), new(.96f, .158f, o.skirt, 0) }, 0, 0, 1.1f * w, .95f, 16);
            if (o.inner != null) Add(Box(.1f, .42f, .03f), o.inner, 0, 0, 1.2f, .13f, rx: -.05f);
            if (o.tie != null) Add(Box(.035f, .28f, .02f), o.tie, 0, 0, 1.24f, .152f, rx: -.05f);
            if (o.apron != null)
            {
                Add(Box(.27f, .36f, .02f), o.apron, 0, 0, 1.18f, .142f, rx: -.05f);
                Add(Box(.33f, .36f, .02f), o.apron, 0, 0, .84f, .155f, rx: -.06f);
                Add(Box(.09f, .05f, .02f), "#ffffff", 0, .07f, 1.28f, .158f);
            }
            if (o.pack != null)
            {
                Add(Ball(.16f), o.pack, 0, 0, 1.2f, -.19f, .95f, 1.25f, .62f);
                Add(Box(.03f, .4f, .02f), o.pack, 0, -.11f, 1.24f, .135f);
                Add(Box(.03f, .4f, .02f), o.pack, 0, .11f, 1.24f, .135f);
            }

            // baş
            const float hx = .142f, hy = .18f, hz = .158f;
            Add(Ball(1, 20, 16), skin, 1, 0, 1.69f, .005f, hx, hy, hz);
            Add(Ball(.09f), skin, 1, 0, 1.585f, .045f, 1, .7f, .85f);
            Add(Ball(.024f, 8), skin, 1, 0, 1.675f, .166f, .85f, 1.35f, 1);
            foreach (int e in new[] { -1, 1 })
            {
                Add(Ball(.032f, 8), skin, 1, e * .143f, 1.685f, -.005f, .5f, 1.2f, .9f);
                Add(Ball(.024f, 8), "#ffffff", 1, e * .055f, 1.708f, .138f, 1.15f, .75f, .6f);
                Add(Ball(.0135f, 8), "#3a2417", 1, e * .055f, 1.708f, .152f, 1, 1, .6f);
                Add(Box(.052f, .012f, .015f), hair == White ? "#b9b4ab" : hair, 1, e * .055f, 1.745f, .148f, rz: e * .06f);
            }
            Add(Box(.058f, .013f, .012f), o.female ? "#c4495a" : "#9c5247", 1, 0, 1.612f, .147f);
            void Cap(float arc, string c, float s, float y, float z, float rx) => Add(Ball(1, 20, 10, arc), c, 1, 0, y, z, hx * s, hy * s, hz * s, rx);
            if (o.cap != null)
            {
                Cap(1.5f, o.cap, 1.12f, 1.712f, -.005f, -.12f);
                Add(Cyl(.12f, .12f, .018f), o.cap, 1, 0, 1.74f, .15f, 1, 1, 1.05f, .12f);
                Add(Ball(.13f), hair, 1, 0, 1.65f, -.05f, 1, .75f, .95f);
            }
            else if (o.style != "bald")
            {
                Cap(1.45f, hair, 1.1f, 1.71f, -.018f, -.42f);
                Add(Ball(.135f), hair, 1, 0, 1.7f, -.055f, 1.08f, 1.05f, .95f);
            }
            if (o.style == "long")
            {
                Add(Ball(.14f), hair, 1, 0, 1.56f, -.085f, 1.12f, 1.5f, .6f);
                foreach (int e in new[] { -1, 1 }) Add(Ball(.05f), hair, 1, e * .135f, 1.6f, 0, .7f, 2.6f, 1.1f);
            }
            if (o.style == "bun") Add(Ball(.07f), hair, 1, 0, 1.83f, -.12f);
            if (o.style == "pony") Add(Ball(.055f), hair, 1, 0, 1.62f, -.2f, .9f, 2.3f, .9f, .3f);
            if (o.beard) Add(Ball(.1f), hair, 1, 0, 1.6f, .055f, 1.18f, .85f, .98f);
            if (o.glass)
                foreach (int e in new[] { -1, 1 })
                {
                    Add(Torus(.032f, .006f, 6, 14), "#1d1b22", 1, e * .055f, 1.706f, .163f);
                    Add(Box(.006f, .008f, .15f), "#1d1b22", 1, e * .125f, 1.715f, .08f);
                }
            if (o.shades) Add(Box(.2f, .045f, .02f), "#15141a", 1, 0, 1.71f, .16f);

            var m = k.Build("Insan");
            var bind = new Matrix4x4[Joints.Length];
            for (int i = 0; i < bind.Length; i++) bind[i] = Matrix4x4.Translate(new Vector3(-Joints[i].x, -Joints[i].y, 0));
            m.bindposes = bind;
            return m;
        }
    }
}
