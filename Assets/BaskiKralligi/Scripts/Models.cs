using System.Collections.Generic;
using UnityEngine;
using static BaskiKralligi.Shape;
using static BaskiKralligi.MeshKit;

namespace BaskiKralligi
{
    /// <summary>Oyundaki bütün modeller ve dokular. Dışarıdan dosya gerekmez, hepsi koddan kurulur. İnsanlar People.cs dosyasında.</summary>
    public sealed class Models
    {
        const float Pi = Mathf.PI;
        public readonly Mesh[] items;
        public readonly Mesh coin, bag, beam, arrow, bolt, lamp, belt, screen;
        public readonly Mesh[] confetti, cars;
        public readonly People people = new();
        public readonly Material beltMat, screenMat, asphalt, paving, grass;
        public readonly Material[] lampMats;

        static readonly string[] Trim = { "#22b3ae", "#22b3ae", "#7a5cf0", "#ff5d52", "#ff8a1f", "#ffc61a" };
        static readonly int BaseMap = Shader.PropertyToID("_BaseMap"), BaseMapST = Shader.PropertyToID("_BaseMap_ST"), Glow = Shader.PropertyToID("_Glow");

        public Models(Material solid)
        {
            items = new[] { Duck(), Vase(), Gear(), Trophy() };
            coin = new MeshKit().Add(Cyl(.2f, .2f, .08f), "#ffc61a").Add(Cyl(.13f, .13f, .1f, 12), "#ffe27a").Build("Altin");
            bag = new MeshKit().Add(Box(.34f, .42f, .22f), "#c89a63", 0, .21f).Add(Box(.3f, .02f, .18f), "#8a6238", 0, .42f)
                .Add(Torus(.07f, .012f, 6, 12), "#8a6238", 0, .45f, .08f).Add(Torus(.07f, .012f, 6, 12), "#8a6238", 0, .45f, -.08f)
                .Add(Box(.18f, .14f, .01f), "#d8352b", 0, .22f, .112f).Add(Box(.18f, .14f, .01f), "#d8352b", 0, .22f, -.112f).Build("Poset");
            beam = new MeshKit().Add(Box(1.9f, .09f, .09f), "#c9d2e6").Build("Kiris");
            arrow = new MeshKit().Add(Cyl(.2f, .2f, .6f, 14), "#ffc61a", 0, .85f).Add(Cyl(.5f, 0, .62f, 18), "#ffc61a", 0, .3f).Build("Ok");
            bolt = new MeshKit().Add(Box(.22f, .6f, .16f), "#ffe000", .08f, .75f, 0, 0, 0, -.4f).Add(Box(.5f, .16f, .16f), "#ffe000", 0, .5f)
                .Add(Box(.22f, .6f, .16f), "#ffe000", -.08f, .25f, 0, 0, 0, -.4f).Add(Cyl(.5f, .5f, .06f, 20), "#7a5cf0").Build("Turbo");
            lamp = new MeshKit().Add(Ball(.16f), "#ffffff").Build("Lamba");
            belt = Quad("Bant", new Vector3(-.48f, 1.012f, 0), Vector3.right * 1.7f, Vector3.forward * .82f);
            screen = Quad("Ekran", new Vector3(.08f, 1.426f, .33f), Vector3.right * .44f, new Vector3(0, Mathf.Cos(.25f), Mathf.Sin(.25f)) * .3f);

            var cc = new[] { "#ff5d52", "#ffc61a", "#22b3ae", "#7a5cf0" };
            confetti = new Mesh[cc.Length];
            for (int i = 0; i < cc.Length; i++) confetti[i] = new MeshKit().Add(Box(.14f, .03f, .1f), cc[i]).Build("Konfeti");
            cars = new[] { Car("#b3261e", false), Car("#d9dde2", false), Car("#2b4c7e", false), Car("#f1f1ee", true), Car("#3b3f46", false) };

            Material Tex(Texture2D t, float x, float y, float glow = 0)
            {
                var m = new Material(solid) { name = t.name };
                m.SetTexture(BaseMap, t); m.SetVector(BaseMapST, new Vector4(x, y, 0, 0)); m.SetFloat(Glow, glow);
                return m;
            }
            asphalt = Tex(Asphalt(), 12, 1); paving = Tex(Paving(), 50, 2.2f); grass = Tex(new Painter(256, 256, "#7fb56b").Noise(5000, .12f).Build("Cim"), 30, 6);
            beltMat = Tex(new Painter(64, 64, "#1d1d21").Box(0, 0, 5, 64, "#303037").Box(32, 0, 3, 64, "#303037").Build("Bant"), 7, 1);
            screenMat = Tex(ScreenImage(), 1, 1, 1);
            lampMats = new[] { Tex(new Painter(4, 4, "#e2382f").Build("Kirmizi"), 1, 1, 1), Tex(new Painter(4, 4, "#35c46a").Build("Yesil"), 1, 1, 1) };
        }

        /// <summary>Kasa bandını kaydırır.</summary>
        public void MoveBelt(float offset) => beltMat.SetVector(BaseMapST, new Vector4(7, 1, offset, 0));

        /* ---------- DOKULAR ---------- */

        static Texture2D Asphalt()
        {
            var p = new Painter(512, 512, "#56565e").Noise(9000, .16f);
            for (int i = 0; i < 4; i++)
            {
                float x = p.Rnd(0, 512), y = p.Rnd(0, 512);
                for (int j = 0; j < 7; j++) { float nx = x + p.Rnd(-34, 34), ny = y + p.Rnd(4, 30); p.Line(x, y, nx, ny, 2, "#3b3b42"); x = nx; y = ny; }
            }
            return p.Box(300, 120, 120, 80, "#4a4a52", .67f).Box(0, 110, 512, 60, "#3a3a40", .13f).Box(0, 340, 512, 60, "#3a3a40", .13f).Build("Asfalt");
        }

        static Texture2D Paving()
        {
            var p = new Painter(256, 256, "#c9c3b8").Noise(2600, .12f);
            for (int i = 0; i < 2; i++)
                for (int j = 0; j < 2; j++) p.Box(i * 128, j * 128, 128, 128, (i + j) % 2 == 1 ? "#ffffff" : "#000000", (i + j) % 2 == 1 ? .11f : .047f);
            foreach (float a in new[] { -2.5f, 125.5f, 253.5f }) p.Box(a, 0, 5, 256, "#8f897f").Box(0, a, 256, 5, "#8f897f");
            return p.Build("Kaldirim");
        }

        static Texture2D ScreenImage()
        {
            var p = new Painter(256, 176, "#10212b").Box(0, 0, 256, 34, "#1fb487");
            for (int i = 0; i < 4; i++) p.Box(14, 52 + i * 22, 110 + i % 2 * 30, 9, "#dff5ee").Box(196, 52 + i * 22, 44, 9, "#dff5ee");
            return p.Box(150, 146, 92, 20, "#ffc61a").Build("Kasa ekrani");
        }

        /// <summary>Dokulu düz yüzey. right ve up tam kenar uzunluklarıdır.</summary>
        public static Mesh Quad(string name, Vector3 c, Vector3 right, Vector3 up)
        {
            var n = Vector3.Cross(up, right).normalized;
            var m = new Mesh
            {
                name = name,
                vertices = new[] { c - right / 2 - up / 2, c + right / 2 - up / 2, c + right / 2 + up / 2, c - right / 2 + up / 2 },
                normals = new[] { n, n, n, n },
                uv = new[] { Vector2.zero, Vector2.right, Vector2.one, Vector2.up },
                colors = new[] { Color.white, Color.white, Color.white, Color.white },
                triangles = new[] { 0, 3, 2, 0, 2, 1 }
            };
            m.RecalculateBounds();
            return m;
        }

        /* ---------- ARABALAR ---------- */

        static Mesh Car(string c, bool van)
        {
            var body = van ? new[] { -2, .35f, -2, 1.75f, -1.8f, 1.95f, .75f, 1.95f, 1.45f, 1.15f, 2, .98f, 2.06f, .35f }
                : new[] { -2.05f, .4f, -2.05f, .88f, -1.5f, .98f, -1, 1.42f, .35f, 1.44f, 1, .98f, 1.9f, .84f, 2.08f, .62f, 2.05f, .35f };
            var glass = van ? new[] { 0, 1.2f, 0, 1.75f, .7f, 1.75f, 1.15f, 1.22f } : new[] { -1.28f, 1, -.92f, 1.36f, .3f, 1.37f, .8f, 1 };
            var k = new MeshKit().Add(Prism(1.5f, .07f, body), c).Add(Prism(1.66f, 0, glass), "#22303d").Add(Box(.06f, .4f, 1.67f), c, van ? .45f : -.25f, van ? 1.48f : 1.18f);
            if (van) k.Add(Box(.95f, .03f, 1.3f), "#2b3b4a", 1.17f, 1.61f, 0, 0, 0, -.86f);
            else k.Add(Box(.72f, .03f, 1.3f), "#2b3b4a", .75f, 1.27f, 0, 0, 0, -.62f).Add(Box(.6f, .03f, 1.3f), "#2b3b4a", -1.33f, 1.26f, 0, 0, 0, .73f);
            foreach (float x in new[] { -1.25f, 1.3f })
                foreach (float z in new[] { -.74f, .74f })
                    k.Add(Cyl(.36f, .36f, .24f, 20), "#1b1b1f", x, .32f, z, Pi / 2).Add(Cyl(.2f, .2f, .26f, 14), "#c3c8d0", x, .32f, z, Pi / 2).Add(Cyl(.06f, .06f, .27f, 8), "#6d737d", x, .32f, z, Pi / 2);
            foreach (float z in new[] { -.58f, .58f })
                k.Add(Box(.08f, .14f, .3f), "#fff6d8", 2.1f, .72f, z).Add(Box(.08f, .16f, .28f), "#c81e1e", -2.1f, .78f, z).Add(Box(.16f, .1f, .14f), c, van ? 1 : .72f, 1.08f, z * 1.52f);
            k.Add(Box(.08f, .12f, .5f), "#f3f3f3", 2.13f, .5f).Add(Box(.08f, .12f, .5f), "#f3f3f3", -2.12f, .52f).Add(Box(4.1f, .1f, 1.62f), "#2a2b30", 0, .36f);
            if (van) k.Add(Box(1.7f, .05f, 1.67f), "#ffffff", -1, 1.05f);
            return k.Build("Araba");
        }

        static Mesh Duck()
        {
            var k = new MeshKit();
            k.Add(Ball(.24f), Hex("#ffc21f"), new Vector3(0, .17f, 0), Quaternion.identity, new Vector3(1.15f, .75f, .95f));
            return k.Add(Ball(.16f), "#ffd046", .13f, .41f).Add(Cyl(0, .07f, .13f, 8), "#ff6a1f", .31f, .4f, 0, 0, 0, -Pi / 2)
                .Add(Ball(.03f, 8), "#2a2140", .24f, .46f, .09f).Add(Ball(.03f, 8), "#2a2140", .24f, .46f, -.09f)
                .Add(Cyl(0, .09f, .16f, 8), "#ffb400", -.27f, .26f, 0, 0, 0, .8f).Build("Ordek");
        }

        static Mesh Vase() => new MeshKit()
            .Add(Lathe(18, 0, 0, .14f, 0, .23f, .12f, .24f, .22f, .13f, .38f, .1f, .44f, .17f, .55f, .13f, .54f), "#ff4f9a")
            .Add(Torus(.235f, .025f, 6, 20), "#ffc1dc", 0, .2f, 0, Pi / 2).Build("Vazo");

        static Mesh Gear()
        {
            var k = new MeshKit().Add(Cyl(.2f, .2f, .2f, 20), "#9fb0cf", 0, .28f, 0, Pi / 2).Add(Cyl(.08f, .08f, .24f, 12), "#3b4666", 0, .28f, 0, Pi / 2).Add(Box(.34f, .06f, .2f), "#5d6e95", 0, .03f);
            for (int i = 0; i < 8; i++)
            {
                float a = i * Pi / 4;
                k.Add(Box(.11f, .12f, .19f), "#7f93b8", Mathf.Cos(a) * .23f, .28f + Mathf.Sin(a) * .23f, 0, 0, 0, a + Pi / 2);
            }
            return k.Build("Disli");
        }

        static Mesh Trophy() => new MeshKit()
            .Add(Lathe(18, 0, 0, .17f, 0, .16f, .07f, .05f, .1f, .05f, .22f, .16f, .3f, .22f, .42f, .23f, .56f, .18f, .55f, .12f, .4f), "#ffc61a")
            .Add(Torus(.09f, .025f, 6, 14), "#ffa800", .24f, .42f).Add(Torus(.09f, .025f, 6, 14), "#ffa800", -.24f, .42f)
            .Add(Box(.26f, .08f, .26f), "#5b3a1e").Build("Kupa");

        static void Spool(MeshKit k, Color32 mat, float x)
        {
            k.Add(Cyl(.4f, .4f, .07f, 18), "#2a2140", x - .17f, 2.62f, .85f, 0, 0, Pi / 2).Add(Cyl(.34f, .34f, .28f, 18), mat, x, 2.62f, .85f, 0, 0, Pi / 2)
             .Add(Cyl(.4f, .4f, .07f, 18), "#2a2140", x + .17f, 2.62f, .85f, 0, 0, Pi / 2);
        }

        /// <summary>Yazıcı gövdesi. Seviye arttıkça renk, makara, yan panel ve taç eklenir.</summary>
        public Mesh PrinterBody(int level, Color32 mat)
        {
            const float H = 2.05f;
            string t = Trim[Mathf.Clamp(level, 0, Trim.Length - 1)];
            var k = new MeshKit().Add(Box(2.1f, .45f, 1.8f), "#353052", 0, .22f).Add(Box(2.16f, .12f, 1.86f), t, 0, .47f);
            for (int i = 0; i < 4; i++) k.Add(Box(.15f, H - .4f, .15f), "#4b456e", i % 2 == 0 ? -.95f : .95f, H / 2 + .25f, i < 2 ? -.8f : .8f);
            k.Add(Box(2.1f, .2f, .16f), t, 0, H + .2f, -.82f).Add(Box(2.1f, .2f, .16f), t, 0, H + .2f, .82f)
             .Add(Box(.16f, .2f, 1.8f), t, -.97f, H + .2f).Add(Box(.16f, .2f, 1.8f), t, .97f, H + .2f)
             .Add(Box(1.7f, .08f, 1.4f), "#dfe7f5", 0, .56f).Add(Box(.5f, .24f, .05f), "#9ff5e0", .6f, .24f, -.91f).Add(Ball(.07f, 8), "#ff5d52", -.7f, .24f, -.92f)
             .Add(Box(2, .62f, .85f), t, 0, .31f, -1.42f).Add(Box(2.1f, .08f, .95f), "#ffffff", 0, .65f, -1.42f);
            Spool(k, mat, -.5f);
            if (level > 2) Spool(k, mat, .5f);
            if (level > 3) k.Add(Box(.1f, 1.3f, 1.5f), t, -1.1f, 1.2f).Add(Box(.1f, 1.3f, 1.5f), t, 1.1f, 1.2f);
            if (level > 4) k.Add(Cyl(.32f, .24f, .26f, 6), "#ffc61a", 0, H + .45f, -.82f).Add(Ball(.08f, 8), "#ff5d52", 0, H + .62f, -.82f);
            return k.Build("Yazici");
        }

        public Mesh PrinterHead(int level) => new MeshKit().Add(Box(.34f, .3f, .34f), Trim[Mathf.Clamp(level, 0, Trim.Length - 1)], 0, .32f)
            .Add(Cyl(.09f, .02f, .18f, 8), "#ffd9a0", 0, .09f).Add(Ball(.05f, 8), "#ffffff", 0, .01f).Build("Kafa");

        /* ---------- MARKET KASASI ---------- */

        /// <summary>L banko, yürüyen bant, okuyucu cam, ekran ve numara direği.</summary>
        public Mesh TillBody(int lv)
        {
            const string Red = "#c01119", K = "#26262b", G = "#a4a8af";
            var k = new MeshKit(true)
                // ayak dolapları ve arka panel
                .Add(Box(.6f, .74f, .82f), Red, 1.08f, .45f).Add(Box(.64f, .12f, .86f), "#17171a", 1.08f, .06f).Add(Box(.42f, .72f, .82f), Red, -1.2f, .45f).Add(Box(.46f, .12f, .86f), "#17171a", -1.2f, .06f)
                .Add(Box(1.9f, .7f, .06f), "#1e1e22", -.05f, .46f, .3f).Add(Box(1.9f, .05f, .09f), "#0f0f12", -.05f, .1f, .3f)
                // üst gövde: yivli siyah bordür, gri kenar
                .Add(Box(2.86f, .2f, 1.02f), K, 0, .9f);
            for (int j = 0; j < 4; j++) k.Add(Box(2.88f, .012f, 1.04f), "#3a3a41", 0, .83f + j * .045f);
            k.Add(Box(2.86f, .06f, .1f), G, 0, 1.02f, .46f).Add(Box(2.86f, .06f, .1f), G, 0, 1.02f, -.46f).Add(Box(.1f, .06f, 1.02f), G, -1.38f, 1.02f).Add(Box(.1f, .06f, 1.02f), G, 1.38f, 1.02f)
                // çelik alan, okuyucu camı, eğimli toplama
                .Add(Box(1, .03f, .84f), "#c6cbd2", .86f, 1).Add(Box(.3f, .02f, .34f), "#16202a", .5f, 1.022f).Add(Box(.26f, .022f, .025f), "#ff3b30", .5f, 1.026f)
                .Add(Prism(.76f, 0, 0, 0, .2f, .16f, .62f, 0), "#dadee3", .7f, 1.01f)
                // L yan tabla, açık raflı dolap
                .Add(Box(1, .07f, .92f), "#3a3b41", -1.06f, .86f, .9f).Add(Box(1.04f, .045f, .96f), G, -1.06f, .84f, .9f).Add(Box(.06f, .74f, .8f), Red, -1.42f, .45f, .88f)
                .Add(Box(.8f, .05f, .74f), "#8f0d13", -1.04f, .42f, .86f).Add(Box(.8f, .05f, .74f), "#8f0d13", -1.04f, .12f, .86f).Add(Box(.8f, .7f, .05f), Red, -1.04f, .46f, .52f).Add(Cyl(.05f, .05f, .02f, 10), "#17171a", -1.4f, .9f, .55f)
                // arka direkli siyah raf
                .Add(Box(.04f, .95f, .04f), G, .35f, 1.4f, -.52f).Add(Box(.04f, .95f, .04f), G, .95f, 1.4f, -.52f).Add(Box(.66f, .32f, .05f), "#141417", .65f, 1.78f, -.52f).Add(Box(.62f, .05f, .26f), "#141417", .65f, 1.45f, -.62f)
                .Add(Box(.3f, .14f, .12f), "#c9543f", .55f, 1.55f, -.62f).Add(Box(.2f, .12f, .12f), "#2f7a7a", .82f, 1.54f, -.62f)
                // yazarkasa ekranı, pos cihazı
                .Add(Cyl(.03f, .03f, .3f, 8), "#17171a", .08f, 1.15f, -.36f).Add(Box(.5f, .36f, .05f), "#17171a", .08f, 1.42f, -.36f, -.25f).Add(Box(.16f, .05f, .24f), "#2f333a", .98f, 1.08f, .32f, .2f).Add(Box(.12f, .01f, .08f), "#9ff5e0", .98f, 1.115f, .27f, .2f)
                // numara direği
                .Add(Cyl(.03f, .03f, 2.2f, 8), G, 1.36f, 1.6f, -.42f);
            if (lv > 2) k.Add(Box(2.86f, .03f, .03f), "#ffc61a", 0, .8f, .52f);
            if (lv > 4) k.Add(Box(2.86f, .05f, .03f), "#ffc61a", 0, .74f, .52f);
            return k.Build("Kasa");
        }

        /* ---------- DÜKKÂN VE SOKAK ---------- */

        static Color32 Dark(Color c, float m) => new Color(c.r * m, c.g * m, c.b * m, 1);

        /// <summary>Yer: zemin, yol çizgileri, karolar. Gölge düşürmez.</summary>
        public Mesh Ground(Balance.Palette p, int rooms, int wing)
        {
            float e = -Layout.Front(rooms), z0 = -Layout.Back, x0 = Layout.Left(wing), x1 = Layout.Right(wing), xc = (x0 + x1) / 2, xw = x1 - x0;
            var k = new MeshKit(true).Add(Box(90, .2f, 110), p.ground, 0, -.32f, 28).Add(Box(90, .3f, .35f), "#aaa59b", 0, -.14f, -10.5f).Add(Box(90, .3f, .35f), "#aaa59b", 0, -.14f, -17.5f);
            for (float x = -42; x < 42; x += 3.4f) if (x < -13.5f || x > -8) k.Add(Box(1.7f, .02f, .14f), "#ece9df", x, -.15f, -14);
            foreach (float z in new[] { -10.95f, -17.05f }) k.Add(Box(90, .02f, .1f), "#e8c55a", 0, -.15f, z);
            for (int i = 0; i < 8; i++) k.Add(Box(3, .02f, .42f), "#f4f2ea", -11, -.148f, -11.15f - i * .82f);   // yaya geçidi
            k.Add(Box(.24f, .02f, 2.7f), "#f4f2ea", -8.7f, -.148f, -12.4f).Add(Box(.24f, .02f, 2.7f), "#f4f2ea", -13.3f, -.148f, -15.7f);
            for (float x = -42; x < 42; x += 1.6f) k.Add(Box(.03f, .31f, .36f), "#7d786f", x, -.14f, -10.5f);
            foreach (float x in new[] { -4f, 12 }) k.Add(Cyl(.42f, .42f, .02f, 20), "#3a3a40", x, -.15f, -12.6f).Add(Cyl(.32f, .32f, .025f, 20), "#4d4d55", x, -.15f, -12.6f);
            foreach (float x in new[] { -7f, 3, 16 })
            {
                k.Add(Box(.7f, .02f, .3f), "#2c2c31", x, -.148f, -10.85f);
                for (int i = 0; i < 4; i++) k.Add(Box(.05f, .03f, .3f), "#6b6b72", x - .24f + i * .16f, -.146f, -10.85f);
            }
            k.Add(Box(xw + .6f, .3f, e - z0 + .6f), p.wall, xc, -.17f, (e + z0) / 2).Add(Box(xw, .1f, e - z0), p.floor, xc, -.03f, (e + z0) / 2);
            for (int i = -8; i < 8; i++)
                for (int j = 0; j * 2 < e - z0 - .1f; j++)
                {
                    if (((i + j) & 1) == 0) continue;
                    float d = Mathf.Min(2, e - z0 - j * 2), a = Mathf.Max(x0, i * 2), b = Mathf.Min(x1, i * 2 + 2);
                    if (b > a) k.Add(Box(b - a, .1f, d), p.tile, (a + b) / 2, -.024f, z0 + j * 2 + d / 2);
                }
            return k.Build("Zemin");
        }

        /// <summary>Duvarlar, tezgâh, evler, ağaçlar, sokak eşyaları ve sıradaki kilitli odanın silueti.</summary>
        public Mesh World(Balance bal, Balance.Palette p, int rooms, int wing)
        {
            float e = -Layout.Front(rooms), z0 = -Layout.Back, x0 = Layout.Left(wing), x1 = Layout.Right(wing), len = e - z0, mid = (e + z0) / 2;
            Color32 wall = p.wall, shade = Dark(p.ground, .82f), dark = Dark(p.ground, .5f);
            var k = new MeshKit(true)
                .Add(Box(.35f, 1, len), wall, x0 - .15f, .5f, mid).Add(Box(.35f, 1, len), wall, x1 + .15f, .5f, mid)
                .Add(Box(.45f, .12f, len + .1f), "#ffffff", x0 - .15f, 1.04f, mid).Add(Box(.45f, .12f, len + .1f), "#ffffff", x1 + .15f, 1.04f, mid)
                .Add(Box(7.2f, .8f, 1.05f), wall, 0, .42f, -5.5f).Add(Box(7.5f, .14f, 1.3f), "#ffffff", 0, .88f, -5.5f);
            for (int i = 0; i < 4; i++) k.Add(Box(1.4f, .5f, .06f), bal.materials[i].color, Layout.CounterX(i), .42f, -4.95f);

            var houses = new[] { "#ffb35c", "#ff7f6e", "#8a7bf0", "#ffd35c", "#5cc7e8", "#ff9ac0" };
            var heights = new[] { 6, 8, 5.4f, 7.2f, 6.4f };
            for (int i = 0; i < 9; i++)
            {
                float x = -28 + i * 7, h = heights[i % 5];
                k.Add(Box(6.2f, h, 5), houses[i % 6], x, h / 2, -20.6f).Add(Box(6.5f, .4f, 5.3f), "#ffffff", x, h, -20.6f);
                for (int a = 0; a < 3; a++)
                    for (int b = 0; b < Mathf.FloorToInt(h / 2) - 1; b++) k.Add(Box(1.1f, 1.1f, .1f), "#fff7d6", x - 1.8f + a * 1.8f, 2.9f + b * 1.9f, -18.05f);
                k.Add(Box(5.4f, .25f, 1.2f), i % 2 == 1 ? "#ffffff" : "#2a2140", x, 1.95f, -17.6f, .3f).Add(Box(1.2f, 1.6f, .1f), "#2a2140", x, .8f, -18.05f);
            }
            for (int x = -24; x <= 24; x += 8)
                k.Add(Cyl(.12f, .16f, 1.4f, 8), "#8a5a3a", x + 3.6f, .7f, -16.6f).Add(Ball(.8f), "#3aa35b", x + 3.6f, 1.9f, -16.6f).Add(Ball(.55f), "#57c06f", x + 3.9f, 2.5f, -16.4f);
            for (int i = 0; i < 14; i++)
            {
                float z = -3 + i * 4, s = i % 2 == 1 ? 1 : -1, x = (s > 0 ? x1 + 4.6f : x0 - 4.6f) + s * (i % 3);
                k.Add(Cyl(.12f, .16f, 1, 8), "#7a5236", x, .4f, z).Add(Ball(.6f), "#69b36c", x + .1f, 2.2f, z);
                k.Add(Ball(.85f), Hex("#4f9a58"), new Vector3(x, 1.5f, z), Quaternion.identity, new Vector3(1, .9f, 1));
            }
            // sokak lambaları, banklar, trafik ışığı, yangın musluğu, çöp kutusu
            foreach (float x in new[] { -19, -7.6f, 2, 12.5f, 22 })
                k.Add(Cyl(.05f, .08f, 4, 10), "#3b4048", x, 2, -10.1f).Add(Box(.07f, .07f, 1.3f), "#3b4048", x, 4, -10.7f).Add(Box(.2f, .08f, .5f), "#f8efcf", x, 3.94f, -11.2f).Add(Cyl(.13f, .16f, .3f, 10), "#2f333a", x, .15f, -10.1f);
            foreach (float x in new[] { -2f, 8, 18 })
                k.Add(Box(1.7f, .07f, .5f), "#a5703f", x, .45f, -18.6f).Add(Box(1.7f, .4f, .06f), "#a5703f", x, .78f, -18.85f).Add(Box(.07f, .45f, .45f), "#3b4048", x - .65f, .22f, -18.6f).Add(Box(.07f, .45f, .45f), "#3b4048", x + .65f, .22f, -18.6f);
            k.Add(Cyl(.05f, .06f, 2.7f, 8), "#3b4048", -8.6f, 1.35f, -10.15f).Add(Box(.3f, .8f, .24f), "#23262c", -8.6f, 2.9f, -10.15f)
                .Add(Ball(.085f), "#e2382f", -8.6f, 3.15f, -10.02f).Add(Ball(.085f), "#e9b32a", -8.6f, 2.9f, -10.02f).Add(Ball(.085f), "#39b862", -8.6f, 2.65f, -10.02f)
                .Add(Cyl(.16f, .18f, .55f, 12), "#c8322b", 1, .27f, -10.1f).Add(Ball(.16f), "#c8322b", 1, .55f, -10.1f).Add(Cyl(.2f, .17f, .7f, 12), "#3f5f4c", -3.6f, .35f, -10.05f);

            // yanda ve arkada açılacak alan
            if (wing < 1) k.Add(Box(8, .04f, len), shade, x1 + 4.4f, -.2f, mid);
            k.Add(Box(x1 - x0, .04f, 6.1f), shade, (x0 + x1) / 2, -.2f, e + 3.5f);
            if (rooms < BranchData.Rooms)
                for (int c = 0; c < Layout.ColumnsOpen(wing); c++)
                {
                    if (c == 1) continue;
                    float x = Layout.PrinterX(c), z = -Layout.PrinterZ(rooms);
                    k.Add(Box(2.1f, .5f, 1.8f), dark, x, .05f, z).Add(Box(2, .6f, .85f), dark, x, .1f, z + 1.42f);
                    for (int i = 0; i < 4; i++) k.Add(Box(.15f, 1.9f, .15f), dark, x + (i % 2 == 0 ? -.95f : .95f), 1.1f, z + (i < 2 ? -.8f : .8f));
                    k.Add(Box(2.1f, .2f, .16f), dark, x, 2.1f, z + .82f).Add(Box(2.1f, .2f, .16f), dark, x, 2.1f, z - .82f)
                     .Add(Cyl(.36f, .36f, .4f, 18), bal.materials[rooms].color, x, 2.45f, z - .85f, 0, 0, Pi / 2);
                }
            return k.Build("Dukkan");
        }
    }

    /// <summary>Dükkânın ölçüleri. Sokak +Z yönünde, yeni odalar -Z yönünde.</summary>
    public static class Layout
    {
        public const float Back = 6.4f, CounterZ = 5.5f, WindowZ = 6.75f, StreetZ = 8.9f;
        static readonly float[] Columns = { -4.3f, 0, 4.3f, 8.6f, 12.9f, -8.6f, -12.9f };
        static readonly float[] Aisles = { -10.75f, -6.45f, -2.15f, 2.15f, 6.45f, 10.75f };
        static readonly float[] Tills = { 5.5f, 9.8f, 13.8f };
        public static int MaxTills => Tills.Length;

        /// <summary>Yana büyüdükçe açılan sütun sayısı: 3, 5, 7.</summary>
        public static int ColumnsOpen(int wing) => 3 + wing * 2;
        public static float Left(int wing) => wing > 1 ? -15.6f : -7;
        public static float Right(int wing) => wing > 0 ? 15.6f : 7;
        public static float PrinterX(int col) => Columns[col];
        public static float PrinterZ(int room) => room * -6.4f;
        public static float Front(int rooms) => PrinterZ(rooms - 1) - 4.1f;
        public static float CounterX(int mat) => -2.7f + mat * 1.8f;
        public static float TillX(int till) => Tills[till];

        /// <summary>Verilen x'e, dükkânın içine doğru en yakın koridor.</summary>
        public static float Aisle(float x)
        {
            float want = x - (x > 0 ? 2.15f : x < 0 ? -2.15f : 0), best = Aisles[0];
            foreach (float a in Aisles) if (Mathf.Abs(a - want) < Mathf.Abs(best - want)) best = a;
            return best;
        }
    }
}
