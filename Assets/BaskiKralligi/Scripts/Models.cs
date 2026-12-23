using System.Collections.Generic;
using UnityEngine;
using static BaskiKralligi.Shape;
using static BaskiKralligi.MeshKit;

namespace BaskiKralligi
{
    /// <summary>Bir karakterin görünüşü (gövde ve kol mesh'leri).</summary>
    public sealed class Look { public Mesh body, arm; }

    /// <summary>Oyundaki bütün modeller. Dışarıdan dosya gerekmez, hepsi basit şekillerden kurulur.</summary>
    public sealed class Models
    {
        const float Pi = Mathf.PI;
        public readonly Mesh[] items;
        public readonly Mesh coin, leg, beam, arrow, bolt;
        public readonly Mesh[] confetti, cars;
        public readonly Look hero, vip, helper, cashier;
        public readonly List<Look> shoppers = new();

        static readonly string[] Skins = { "#ffcfa3", "#f0b184", "#c98555", "#8d5a3a" };
        static readonly string[] Hairs = { "#3b2620", "#7a4322", "#22202e", "#e0a13c" };
        static readonly string[] Shirts = { "#22b3ae", "#ff9d3c", "#7a5cf0", "#f2588a", "#4a9df0", "#57c06f" };
        static readonly string[] Trim = { "#22b3ae", "#22b3ae", "#7a5cf0", "#ff5d52", "#ff8a1f", "#ffc61a" };

        public Models()
        {
            items = new[] { Duck(), Vase(), Gear(), Trophy() };
            coin = new MeshKit().Add(Cyl(.2f, .2f, .08f), "#ffc61a").Add(Cyl(.13f, .13f, .1f, 12), "#ffe27a").Build("Altin");
            leg = new MeshKit().Add(Cyl(.1f, .09f, .36f, 10), "#3a3358", 0, -.18f).Add(Box(.18f, .1f, .28f), "#ffffff", 0, -.38f, .05f).Build("Bacak");
            beam = new MeshKit().Add(Box(1.9f, .09f, .09f), "#c9d2e6").Build("Kiris");
            arrow = new MeshKit().Add(Cyl(.2f, .2f, .6f, 14), "#ffc61a", 0, .85f).Add(Cyl(.5f, 0, .62f, 18), "#ffc61a", 0, .3f).Build("Ok");
            bolt = new MeshKit().Add(Box(.22f, .6f, .16f), "#ffe000", .08f, .75f, 0, 0, 0, -.4f).Add(Box(.5f, .16f, .16f), "#ffe000", 0, .5f)
                .Add(Box(.22f, .6f, .16f), "#ffe000", -.08f, .25f, 0, 0, 0, -.4f).Add(Cyl(.5f, .5f, .06f, 20), "#7a5cf0").Build("Turbo");

            var cc = new[] { "#ff5d52", "#ffc61a", "#22b3ae", "#7a5cf0" };
            confetti = new Mesh[cc.Length];
            for (int i = 0; i < cc.Length; i++) confetti[i] = new MeshKit().Add(Box(.14f, .03f, .1f), cc[i]).Build("Konfeti");
            var carCol = new[] { "#ff5d52", "#ffc61a", "#7a5cf0" };
            cars = new Mesh[3];
            for (int i = 0; i < 3; i++)
            {
                var k = new MeshKit().Add(Box(2.6f, .6f, 1.2f), carCol[i], 0, .5f).Add(Box(1.4f, .5f, 1.05f), "#d8f3ff", -.1f, 1).Add(Box(1.45f, .1f, 1.1f), carCol[i], -.1f, 1.28f);
                for (int w = 0; w < 4; w++) k.Add(Cyl(.26f, .26f, .2f, 12), "#2a2140", w % 2 == 0 ? -.8f : .8f, .25f, w < 2 ? .6f : -.6f, Pi / 2);
                cars[i] = k.Build("Araba");
            }

            hero = Person("#ff5d52", "#ffcfa3", null, "#ff5d52", "#ffffff");
            helper = Person("#2f7fe0", Skins[1], null, "#ffc61a", "#ffc61a");
            cashier = Person("#7a5cf0", Skins[2], null, "#2a2140", "#ffc61a");
            vip = Person("#7a2bd6", Skins[0], Hairs[0], null, null, false, true);
            for (int i = 0; i < 18; i++) shoppers.Add(Person(Shirts[i % 6], Skins[(i * 3 + i / 6) % 4], Hairs[(i + i / 4) % 4], null, null, i % 5 < 2));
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

        static Look Person(string shirt, string skin, string hair, string cap, string apron, bool bun = false, bool crown = false)
        {
            var k = new MeshKit().Add(Cyl(.2f, .29f, .52f), shirt, 0, .68f).Add(Ball(.2f), shirt, 0, .92f).Add(Ball(.27f, 16), skin, 0, 1.25f)
                .Add(Ball(.035f, 8), "#2a2140", .1f, 1.27f, .25f).Add(Ball(.035f, 8), "#2a2140", -.1f, 1.27f, .25f).Add(Ball(.045f, 8), skin, 0, 1.2f, .27f);
            if (cap != null) k.Add(Ball(.29f, 16, 8, 1.45f), cap, 0, 1.3f).Add(Box(.34f, .04f, .26f), cap, 0, 1.33f, .3f);
            else k.Add(Ball(.295f, 16, 8, 1.5f), hair, 0, 1.28f, -.04f, -.25f);
            if (bun) k.Add(Ball(.12f, 10), hair, 0, 1.52f, -.16f);
            if (apron != null) k.Add(Box(.34f, .42f, .05f), apron, 0, .66f, .26f, -.14f);
            if (crown) k.Add(Cyl(.26f, .2f, .2f, 6), "#ffc61a", 0, 1.6f);
            return new Look
            {
                body = k.Build("Govde"),
                arm = new MeshKit().Add(Cyl(.07f, .06f, .36f, 8), shirt, 0, -.16f).Add(Ball(.08f, 8), skin, 0, -.36f).Build("Kol")
            };
        }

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

        /// <summary>Dükkân, sokak, ağaçlar ve sıradaki kilitli odanın silueti.</summary>
        public Mesh World(Balance b, Balance.Palette p, int rooms)
        {
            float e = Layout.Front(rooms), z0 = Layout.Back, len = z0 - e, mid = (e + z0) / 2, hw = Layout.HalfWidth;
            Color32 wall = p.wall, ground = p.ground;
            var k = new MeshKit();
            k.Add(Box(90, .2f, 110), ground, 0, -.32f, -28).Add(Box(90, .2f, 3.8f), "#f4ecdf", 0, -.12f, 8.3f)
             .Add(Box(90, .2f, 6), "#5a5473", 0, -.2f, 13.2f).Add(Box(90, .2f, 20), "#8fd18a", 0, -.14f, 26);
            for (int x = -40; x < 40; x += 4) k.Add(Box(1.8f, .02f, .18f), "#ffffff", x, -.09f, 13.2f);
            k.Add(Box(hw * 2 + .6f, .3f, len + .6f), wall, 0, -.17f, mid).Add(Box(hw * 2, .1f, len), p.floor, 0, -.03f, mid);
            for (int i = 0; i < 7; i++)
                for (int j = 0; j * 2 < len - .1f; j++)
                    if ((i + j) % 2 == 1)
                    {
                        float d = Mathf.Min(2, len - j * 2);
                        k.Add(Box(2, .1f, d), p.tile, -6 + i * 2, -.024f, z0 - j * 2 - d / 2);
                    }
            foreach (float s in new[] { -1f, 1f })
                k.Add(Box(.35f, 1, len), wall, s * (hw + .15f), .5f, mid).Add(Box(.45f, .12f, len + .1f), "#ffffff", s * (hw + .15f), 1.04f, mid)
                 .Add(Cyl(.34f, .26f, .5f, 12), "#ffffff", s * 6.3f, .27f, e + .8f).Add(Ball(.45f), "#3aa35b", s * 6.3f, .85f, e + .8f).Add(Ball(.3f), "#57c06f", s * 6.3f + .12f, 1.2f, e + .75f);

            k.Add(Box(7.2f, .8f, 1.05f), wall, 0, .42f, Layout.CounterZ).Add(Box(7.5f, .14f, 1.3f), "#ffffff", 0, .88f, Layout.CounterZ);
            for (int i = 0; i < 4; i++) k.Add(Box(1.4f, .5f, .06f), b.materials[i].color, Layout.CounterX(i), .42f, 4.95f);

            var houses = new[] { "#ffb35c", "#ff7f6e", "#8a7bf0", "#ffd35c", "#5cc7e8", "#ff9ac0" };
            var heights = new[] { 6, 8, 5.4f, 7.2f, 6.4f };
            for (int i = 0; i < 9; i++)
            {
                float x = -28 + i * 7, h = heights[i % 5];
                k.Add(Box(6.2f, h, 5), houses[i % 6], x, h / 2, 20.6f).Add(Box(6.5f, .4f, 5.3f), "#ffffff", x, h, 20.6f);
                for (int a = 0; a < 3; a++)
                    for (int f = 0; f < Mathf.FloorToInt(h / 2) - 1; f++) k.Add(Box(1.1f, 1.1f, .1f), "#fff7d6", x - 1.8f + a * 1.8f, 2.9f + f * 1.9f, 18.05f);
                k.Add(Box(5.4f, .25f, 1.2f), i % 2 == 1 ? "#ffffff" : "#2a2140", x, 1.95f, 17.6f, -.3f).Add(Box(1.2f, 1.6f, .1f), "#2a2140", x, .8f, 18.05f);
            }
            for (int x = -24; x <= 24; x += 8)
                k.Add(Cyl(.12f, .16f, 1.4f, 8), "#8a5a3a", x + 3.6f, .7f, 16.6f).Add(Ball(.8f), "#3aa35b", x + 3.6f, 1.9f, 16.6f).Add(Ball(.55f), "#57c06f", x + 3.9f, 2.5f, 16.4f);
            for (int i = 0; i < 14; i++)
            {
                float z = 3 - i * 4, x = (i % 2 == 1 ? 1 : -1) * (9.8f + i % 3);
                k.Add(Cyl(.12f, .16f, 1, 8), "#8a5a3a", x, .4f, z);
                k.Add(Ball(.85f), Color.white, new Vector3(x, 1.5f, z), Quaternion.identity, new Vector3(1, .9f, 1));
                k.Add(Ball(.6f), "#ffe6c7", x + .1f, 2.2f, z);
            }

            Color32 g = Dark(p.ground, .82f), dk = Dark(p.ground, .5f);
            k.Add(Box(hw * 2, .04f, 6.1f), g, 0, -.2f, e - 3.5f);
            if (rooms < SaveData.Rooms)
                foreach (int c in new[] { 0, 2 })
                {
                    float x = Layout.PrinterX(c), z = Layout.PrinterZ(rooms);
                    k.Add(Box(2.1f, .5f, 1.8f), dk, x, .05f, z).Add(Box(2, .6f, .85f), dk, x, .1f, z - 1.42f);
                    for (int i = 0; i < 4; i++) k.Add(Box(.15f, 1.9f, .15f), dk, x + (i % 2 == 0 ? -.95f : .95f), 1.1f, z + (i < 2 ? -.8f : .8f));
                    k.Add(Box(2.1f, .2f, .16f), dk, x, 2.1f, z - .82f).Add(Box(2.1f, .2f, .16f), dk, x, 2.1f, z + .82f)
                     .Add(Cyl(.36f, .36f, .4f, 18), b.materials[rooms].color, x, 2.45f, z + .85f, 0, 0, Pi / 2);
                }
            return k.Build("Dukkan");
        }

        static Color32 Dark(Color c, float m) => new Color(c.r * m, c.g * m, c.b * m, 1);
    }

    /// <summary>Dükkânın ölçüleri. Sokak +Z yönünde, yeni odalar -Z yönünde.</summary>
    public static class Layout
    {
        public const float HalfWidth = 7, Back = 6.4f, CounterZ = 5.5f, CashX = 5.5f, CashZ = 4.6f, Aisle = 2.15f;
        public static float PrinterX(int col) => (col - 1) * 4.3f;
        public static float PrinterZ(int room) => room * -6.4f;
        public static float Front(int rooms) => PrinterZ(rooms - 1) - 4.1f;
        public static float CounterX(int mat) => -2.7f + mat * 1.8f;
    }
}
