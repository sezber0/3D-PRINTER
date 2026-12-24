using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace BaskiKralligi
{
    /// <summary>Ekran arayüzü. Çentik ve yuvarlak köşelere göre güvenli alanın içinde kalır.</summary>
    public class Hud : MonoBehaviour
    {
        class UpButton { public RectTransform rt; public Image bg, shade; public Text name, price, info; }
        class BranchCard { public int branch; public bool running; public RectTransform badge; public Image bg; public Text name, amount; }
        class Floater { public Text t; public RectTransform rt; public Vector2 from; public float age; }

        Game game;
        UiKit ui;
        Canvas canvas;
        RectTransform safe, purse, goal, goalBar, ups, boost, hint, finger, menu, map, list, langs;
        Text coins, goalName, goalCost, boostText, toast, menuTitle, menuInfo, soundText, langText, resetText;
        Image resetBg, fade;
        readonly UpButton[] up = new UpButton[3];
        readonly List<Floater> floaters = new();
        readonly List<BranchCard> cards = new();
        const int MaxCards = 5;
        RectTransform cardArea;
        int cardBranch = -1, cardCount;   // kartlar hangi şube ve şube sayısı için kuruldu
        Rect lastSafe;
        Vector2 lastSize;
        float toastAge = 99, coinPop, fadeAge = 99;
        double shownCoins = -1;
        bool resetSure;

        public TouchStick Stick { get; private set; }

        public void Build(Game g, UiKit kit)
        {
            game = g; ui = kit;
            canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 10;
            var sc = gameObject.AddComponent<CanvasScaler>();
            sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            sc.referenceResolution = new Vector2(400, 760);
            sc.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            gameObject.AddComponent<GraphicRaycaster>();
            if (!FindAnyObjectByType<EventSystem>())
            {
                var es = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
                es.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
                es.GetComponent<EventSystem>().pixelDragThreshold = 0;
            }

            Vector2 tl = new(0, 1), tr = Vector2.one, tc = new(.5f, 1), bc = new(.5f, 0), c = new(.5f, .5f);
            // joystick alanı bütün ekran, diğer her şeyin arkasında
            var area = UiKit.Fill("Dokunma alani", transform);
            ui.Img(area, Color.clear, null, true);
            Stick = area.gameObject.AddComponent<TouchStick>();
            Stick.ring = UiKit.Rect("Joystick", area, c, c, c, Vector2.zero, Vector2.one * 116);
            ui.Img(UiKit.Fill("Dolgu", Stick.ring), new Color(1, 1, 1, .2f), ui.circle);
            ui.Img(UiKit.Fill("Halka", Stick.ring), new Color(1, 1, 1, .65f), ui.ring);
            Stick.knob = UiKit.Rect("Topuz", Stick.ring, c, c, c, Vector2.zero, Vector2.one * 46);
            ui.Img(Stick.knob, Color.white, ui.circle);
            Stick.ring.gameObject.SetActive(false);

            safe = UiKit.Fill("Guvenli alan", transform);

            purse = UiKit.Rect("Kasa", safe, tl, tl, tl, new Vector2(14, -12), new Vector2(100, 46));
            Shadowed(purse, Color.white, 23);
            ui.Coin(UiKit.Rect("Altin", purse, new Vector2(0, .5f), new Vector2(0, .5f), new Vector2(0, .5f), new Vector2(6, 0), Vector2.one * 34));
            coins = ui.Label(UiKit.Rect("Sayi", purse, new Vector2(0, .5f), new Vector2(0, .5f), new Vector2(0, .5f), new Vector2(47, -1), new Vector2(120, 46)), "0", 26, UiKit.Ink, TextAnchor.MiddleLeft);

            goal = UiKit.Rect("Hedef", safe, tl, tl, tc, new Vector2(200, -12), new Vector2(200, 46));
            ui.Rounded(goal, UiKit.Ink, 14);
            goalName = ui.Label(UiKit.Rect("Ad", goal, new Vector2(0, 1), Vector2.one, new Vector2(0, 1), new Vector2(12, -4), new Vector2(-62, 22)), "", 14, Color.white, TextAnchor.MiddleLeft);
            goalName.resizeTextForBestFit = true; goalName.resizeTextMinSize = 9; goalName.resizeTextMaxSize = 14; goalName.horizontalOverflow = HorizontalWrapMode.Wrap; goalName.verticalOverflow = VerticalWrapMode.Truncate;
            goalCost = ui.Label(UiKit.Rect("Tutar", goal, tr, tr, tr, new Vector2(-12, -4), new Vector2(50, 22)), "", 14, Color.white, TextAnchor.MiddleRight);
            var track = UiKit.Rect("Cubuk", goal, Vector2.zero, new Vector2(1, 0), bc, new Vector2(0, 8), new Vector2(-24, 8));
            ui.Rounded(track, new Color(1, 1, 1, .19f), 4);
            goalBar = UiKit.Rect("Dolum", track, Vector2.zero, new Vector2(0, 1), new Vector2(0, .5f), Vector2.zero, Vector2.zero);
            ui.Rounded(goalBar, UiKit.Gold, 4);

            var gear = UiKit.Rect("Menu dugmesi", safe, tr, tr, tr, new Vector2(-14, -12), Vector2.one * 46);
            Click(gear, Shadowed(gear, Color.white, 14), () => OpenMenu(true));
            for (int i = -1; i <= 1; i++) ui.Rounded(UiKit.Rect("Cizgi", gear, c, c, c, new Vector2(0, i * 7), new Vector2(20, 3)), UiKit.Ink, 1.5f);

            // şubeler düğmesi: küçük dükkân simgesi
            var shop = UiKit.Rect("Sube dugmesi", safe, tr, tr, tr, new Vector2(-14, -70), Vector2.one * 46);
            Click(shop, Shadowed(shop, Color.white, 14), () => OpenMap(true));
            RectTransform Bar(float x, float y, float w, float h, Color col) { var b = UiKit.Rect("Simge", shop, c, c, c, new Vector2(x, y), new Vector2(w, h)); ui.Rounded(b, col, 1.5f); return b; }
            Bar(0, 8, 26, 9, UiKit.Ink); Bar(0, -4, 21, 18, UiKit.Ink); Bar(0, -4, 15, 12, Color.white); Bar(0, -7, 6, 9, UiKit.Ink);

            cardArea = UiKit.Rect("Sube kartlari", safe, tr, tr, tr, new Vector2(-14, -130), new Vector2(128, 0));

            boost = UiKit.Rect("Turbo", safe, tc, tc, tc, new Vector2(0, -70), new Vector2(130, 32));
            ui.Rounded(boost, UiKit.Gold, 16);
            boostText = ui.Label(UiKit.Fill("Yazi", boost), "", 18, UiKit.Ink);
            boost.gameObject.SetActive(false);

            hint = UiKit.Rect("Ipucu", safe, bc, bc, bc, new Vector2(0, 130), new Vector2(360, 120));
            ui.Label(UiKit.Rect("Yazi", hint, new Vector2(0, 0), new Vector2(1, 0), bc, Vector2.zero, new Vector2(0, 44)), Loc.T("hint"), 30, Color.white, TextAnchor.MiddleCenter, 3.5f);
            finger = UiKit.Rect("Parmak", hint, tc, tc, c, new Vector2(0, -24), Vector2.one * 40);
            ui.Img(finger, UiKit.Ink, ui.circle);
            var fi = UiKit.Fill("Ic", finger); fi.sizeDelta = Vector2.one * -9; ui.Img(fi, Color.white, ui.circle);

            ups = UiKit.Rect("Yukseltmeler", safe, bc, bc, bc, new Vector2(0, 16), new Vector2(370, 76));
            for (int i = 0; i < 3; i++)
            {
                int k = i;
                var b = up[i] = new UpButton();
                var slot = UiKit.Rect("Yuva", ups, new Vector2(i / 3f, 0), new Vector2((i + 1) / 3f, 1), c, Vector2.zero, new Vector2(-8, 0));
                b.rt = UiKit.Fill(game.Balance.upgrades[i].name, slot);
                b.shade = Shade(b.rt, 16);
                var face = UiKit.Fill("Yuz", b.rt);
                b.bg = ui.Rounded(face, Color.white, 16, true);
                Click(face, b.bg, () => { Stick.Touched = true; game.BuyUpgrade(k); });
                b.name = Row(face, Loc.Upgrade(game.Balance, i), 15, -6, 20);
                b.price = Row(face, "", 21, -26, 24);
                b.info = Row(face, "", 13, -50, 18);
            }

            toast = ui.Label(UiKit.Rect("Duyuru", safe, new Vector2(0, .72f), new Vector2(1, .72f), c, Vector2.zero, new Vector2(-32, 110)), "", 40, Color.white, TextAnchor.MiddleCenter, 4.5f);
            toast.horizontalOverflow = HorizontalWrapMode.Wrap; toast.lineSpacing = .75f;
            toast.gameObject.SetActive(false);

            BuildMenu(c, tc);
            BuildMap(c, tc);
            BuildLanguages(c, tc);
            fade = ui.Img(UiKit.Fill("Gecis", transform), UiKit.Ink);
            fade.gameObject.SetActive(false);
            Refresh();
        }

        Text Row(RectTransform p, string s, int size, float y, float h) =>
            ui.Label(UiKit.Rect("Satir", p, new Vector2(0, 1), Vector2.one, new Vector2(.5f, 1), new Vector2(0, y), new Vector2(0, h)), s, size, UiKit.Ink);

        Image Shade(RectTransform r, float radius)
        {
            var s = UiKit.Fill("Golge", r); s.anchoredPosition = new Vector2(0, -5);
            return ui.Rounded(s, new Color(0, 0, 0, .15f), radius);
        }

        Image Shadowed(RectTransform r, Color c, float radius) { Shade(r, radius); return ui.Rounded(UiKit.Fill("Yuz", r), c, radius, true); }

        static void Click(RectTransform r, Image target, UnityEngine.Events.UnityAction a)
        {
            var b = target.gameObject.AddComponent<Button>();
            b.targetGraphic = target;
            b.navigation = new Navigation { mode = Navigation.Mode.None };
            var col = b.colors; col.pressedColor = new Color(.8f, .8f, .8f); col.selectedColor = Color.white; col.fadeDuration = .05f; b.colors = col;
            b.onClick.AddListener(a);
        }

        void BuildMenu(Vector2 c, Vector2 tc)
        {
            menu = UiKit.Fill("Menu", transform);
            ui.Img(menu, new Color(.165f, .13f, .25f, .7f), null, true);
            var box = UiKit.Rect("Kutu", menu, c, c, c, Vector2.zero, new Vector2(320, 382));
            ui.Rounded(box, Color.white, 24);
            menuTitle = ui.Label(UiKit.Rect("Baslik", box, tc, tc, tc, new Vector2(0, -18), new Vector2(280, 34)), "", 26, UiKit.Ink);
            menuInfo = ui.Label(UiKit.Rect("Bilgi", box, tc, tc, tc, new Vector2(0, -56), new Vector2(276, 62)), "", 15, UiKit.Ink);
            menuInfo.horizontalOverflow = HorizontalWrapMode.Wrap; menuInfo.lineSpacing = .8f;
            Text Btn(string s, float y, Color col, UnityEngine.Events.UnityAction a, out Image bg)
            {
                var r = UiKit.Rect(s, box, tc, tc, tc, new Vector2(0, y), new Vector2(276, 50));
                bg = ui.Rounded(r, col, 14, true);
                Click(r, bg, a);
                return ui.Label(UiKit.Fill("Yazi", r), s, 18, UiKit.Ink);
            }
            Btn(Loc.T("menu.resume"), -128, UiKit.Gold, () => OpenMenu(false), out _);
            langText = Btn(Loc.T("menu.language", Loc.Names[Loc.Current]), -188, UiKit.Gold, () => OpenLanguages(true), out _);
            soundText = Btn("", -248, UiKit.Gold, () => { game.ToggleSound(); OpenMenu(true); }, out _);
            resetText = Btn(Loc.T("menu.reset"), -308, MeshKit.Hex("#f1ecf7"), () =>
            {
                if (!resetSure) { resetSure = true; resetText.text = Loc.T("menu.resetSure"); resetText.color = Color.white; resetBg.color = UiKit.Coral; return; }
                game.ResetGame(); OpenMenu(false);
            }, out resetBg);
            menu.gameObject.SetActive(false);
        }

        /// <summary>Bulunulan şube dışındaki şubeler için küçük kartlar. Çok şube varsa en yenileri gösterilir.</summary>
        void BuildCards()
        {
            for (int i = cardArea.childCount - 1; i >= 0; i--) Destroy(cardArea.GetChild(i).gameObject);
            cards.Clear();
            var s = game.S;
            cardBranch = s.current; cardCount = s.branches.Count;
            Vector2 left = new(0, .5f), top = new(0, 1), c = new(.5f, .5f);
            var pal = game.Balance.palettes;
            int skip = cardCount - 1 - MaxCards;
            for (int i = 0; i < cardCount; i++)
            {
                if (i == s.current || skip-- > 0) continue;
                int k = i;
                var r = UiKit.Rect("Kart " + (i + 1), cardArea, Vector2.one, Vector2.one, Vector2.one, new Vector2(0, -54 * cards.Count), new Vector2(128, 46));
                var card = new BranchCard { branch = i, bg = Shadowed(r, Color.white, 14) };
                Click(r, card.bg, () => game.Travel(k));
                card.badge = UiKit.Rect("Renk", r, left, left, c, new Vector2(24, 0), Vector2.one * 32);
                ui.Rounded(card.badge, pal[i % pal.Length].wall, 10);
                ui.Label(UiKit.Fill("No", card.badge), (i + 1).ToString(), 18, Color.white);
                card.name = ui.Label(UiKit.Rect("Ad", r, top, top, top, new Vector2(47, -1), new Vector2(76, 20)), "", 12, UiKit.Ink, TextAnchor.MiddleLeft);
                card.amount = ui.Label(UiKit.Rect("Altin", r, top, top, top, new Vector2(47, -17), new Vector2(76, 28)), "", 17, UiKit.Ink, TextAnchor.MiddleLeft);
                foreach (var t in new[] { card.name, card.amount })
                {
                    t.resizeTextForBestFit = true; t.resizeTextMinSize = 8; t.resizeTextMaxSize = t.fontSize;
                    t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Truncate;
                }
                cards.Add(card);
            }
        }

        /// <summary>Kartlardaki biriken altını ve durumu yeniler.</summary>
        void RefreshCards()
        {
            var s = game.S;
            if (cardBranch != s.current || cardCount != s.branches.Count) BuildCards();
            foreach (var card in cards)
            {
                var b = s.branches[card.branch];
                double gold = game.Idle(b, out bool full);
                card.running = b.RunsAlone && !full;
                Set(card.name, full ? Loc.T("card.full") : Loc.T("branch", card.branch + 1));
                Set(card.amount, b.RunsAlone ? "+" + UiKit.Fmt(gold) : Loc.T("card.noStaff"));
                card.bg.color = full ? UiKit.Gold : b.RunsAlone ? Color.white : (Color)MeshKit.Hex("#e9e4f2");
                card.amount.color = b.RunsAlone ? UiKit.Ink : (Color)MeshKit.Hex("#6c6483");
            }
        }

        void BuildLanguages(Vector2 c, Vector2 tc)
        {
            const float step = 58;
            int n = Loc.Codes.Length;
            langs = UiKit.Fill("Diller", transform);
            ui.Img(langs, new Color(.165f, .13f, .25f, .7f), null, true);
            var box = UiKit.Rect("Kutu", langs, c, c, c, Vector2.zero, new Vector2(320, 74 + n * step + 66));
            ui.Rounded(box, Color.white, 24);
            ui.Label(UiKit.Rect("Baslik", box, tc, tc, tc, new Vector2(0, -18), new Vector2(280, 34)), Loc.T("menu.pickLanguage"), 26, UiKit.Ink);
            for (int i = 0; i <= n; i++)
            {
                int k = i;
                bool close = i == n;
                var r = UiKit.Rect(close ? "Kapat" : Loc.Codes[i], box, tc, tc, tc, new Vector2(0, -66 - i * step - (close ? 8 : 0)), new Vector2(276, 50));
                Click(r, ui.Rounded(r, i == Loc.Current ? UiKit.Gold : MeshKit.Hex("#f1ecf7"), 14, true), () =>
                {
                    if (close || k == Loc.Current) OpenLanguages(false);
                    else { game.SetLanguage(Loc.Codes[k]); game.Hud.OpenMenu(true); }
                });
                ui.Label(UiKit.Fill("Yazi", r), close ? Loc.T("close") : Loc.Names[i], 18, UiKit.Ink);
            }
            langs.gameObject.SetActive(false);
        }

        /// <summary>Dil listesini menünün yerinde açar, kapanınca menüye döner.</summary>
        public void OpenLanguages(bool on)
        {
            OpenMenu(true);
            menu.gameObject.SetActive(!on);
            langs.gameObject.SetActive(on);
        }

        void BuildMap(Vector2 c, Vector2 tc)
        {
            map = UiKit.Fill("Subeler", transform);
            ui.Img(map, new Color(.165f, .13f, .25f, .7f), null, true);
            var box = UiKit.Rect("Kutu", map, c, c, c, Vector2.zero, new Vector2(330, 432));
            ui.Rounded(box, Color.white, 24);
            ui.Label(UiKit.Rect("Baslik", box, tc, tc, tc, new Vector2(0, -16), new Vector2(280, 34)), Loc.T("map.title"), 26, UiKit.Ink);
            var view = UiKit.Rect("Liste", box, tc, tc, tc, new Vector2(0, -60), new Vector2(296, 292));
            ui.Img(view, Color.clear, null, true);
            view.gameObject.AddComponent<RectMask2D>();
            list = UiKit.Rect("Icerik", view, new Vector2(0, 1), Vector2.one, new Vector2(.5f, 1), Vector2.zero, Vector2.zero);
            var sr = view.gameObject.AddComponent<ScrollRect>();
            sr.content = list; sr.viewport = view; sr.horizontal = false; sr.movementType = ScrollRect.MovementType.Clamped; sr.scrollSensitivity = 20;
            var close = UiKit.Rect("Kapat", box, tc, tc, tc, new Vector2(0, -366), new Vector2(296, 50));
            Click(close, ui.Rounded(close, UiKit.Gold, 14, true), () => OpenMap(false));
            ui.Label(UiKit.Fill("Yazi", close), Loc.T("close"), 18, UiKit.Ink);
            map.gameObject.SetActive(false);
        }

        public void OpenMap(bool on)
        {
            game.Paused = on;
            Stick.Release();
            map.gameObject.SetActive(on);
            if (!on) return;
            for (int i = list.childCount - 1; i >= 0; i--) Destroy(list.GetChild(i).gameObject);
            var s = game.S;
            const float step = 68;
            for (int i = 0; i <= s.branches.Count; i++)
            {
                int k = i;
                bool locked = i == s.branches.Count, here = i == s.current;
                var row = UiKit.Rect("Sube", list, new Vector2(0, 1), Vector2.one, new Vector2(.5f, 1), new Vector2(0, -i * step), new Vector2(0, 60));
                ui.Rounded(row, MeshKit.Hex("#f1ecf7"), 14);
                Vector2 left = new(0, .5f), right = new(1, .5f), top = new(0, 1);
                var pal = game.Balance.palettes;
                ui.Rounded(UiKit.Rect("Renk", row, left, left, left, new Vector2(8, 0), Vector2.one * 34), locked ? MeshKit.Hex("#c9c2d6") : pal[i % pal.Length].wall, 10);
                ui.Label(UiKit.Rect("Ad", row, top, top, top, new Vector2(52, -7), new Vector2(150, 22)), Loc.T("branch", i + 1), 17, UiKit.Ink, TextAnchor.MiddleLeft);
                string info = Loc.T("map.locked");
                if (!locked) { var b = s.branches[i]; info = Loc.T(here ? "map.here" : b.RunsAlone ? "map.running" : "map.idle", UiKit.Fmt(b.coins)); }
                var t = ui.Label(UiKit.Rect("Bilgi", row, top, top, top, new Vector2(52, -29), new Vector2(locked ? 236 : 150, 24)), info, 13, MeshKit.Hex("#5d5475"), TextAnchor.MiddleLeft);
                t.resizeTextForBestFit = true; t.resizeTextMinSize = 9; t.resizeTextMaxSize = 13; t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Truncate;
                if (locked) continue;
                var go = UiKit.Rect("Git", row, right, right, right, new Vector2(-8, 0), new Vector2(here ? 80 : 64, 44));
                if (!here) Click(go, ui.Rounded(go, UiKit.Gold, 12, true), () => { OpenMap(false); game.Travel(k); });
                ui.Label(UiKit.Fill("Yazi", go), Loc.T(here ? "map.youAreHere" : "map.go"), here ? 14 : 17, here ? MeshKit.Hex("#5d5475") : UiKit.Ink);
            }
            list.sizeDelta = new Vector2(0, (s.branches.Count + 1) * step - 8);
            list.anchoredPosition = Vector2.zero;
        }

        /// <summary>Şube değişirken ekranı kısa süre karartır.</summary>
        public void Fade() { fadeAge = 0; fade.color = UiKit.Ink; fade.gameObject.SetActive(true); }

        public void OpenMenu(bool on)
        {
            game.Paused = on;
            Stick.Release();
            menu.gameObject.SetActive(on);
            resetSure = false; resetText.text = Loc.T("menu.reset"); resetText.color = UiKit.Ink; resetBg.color = MeshKit.Hex("#f1ecf7");
            var s = game.S;
            soundText.text = Loc.T(s.sound ? "menu.soundOn" : "menu.soundOff");
            menuTitle.text = Loc.T("branch", s.current + 1);
            menuInfo.text = Loc.T("menu.info", UiKit.Fmt(s.sold), game.B.workers, game.B.tills.Count);
        }

        public void Toast(string s) { toast.text = s; toastAge = 0; toast.gameObject.SetActive(true); }

        public void Plus(string s, Vector3 world)
        {
            var sp = game.Cam.WorldToScreenPoint(world);
            var r = UiKit.Rect("Arti", transform, Vector2.zero, Vector2.zero, Vector2.one / 2, (Vector2)sp / canvas.scaleFactor, new Vector2(200, 40));
            r.SetSiblingIndex(1);
            floaters.Add(new Floater { rt = r, from = r.anchoredPosition, t = ui.Label(r, s, 26, UiKit.Gold, TextAnchor.MiddleCenter, 3) });
        }

        static void Set(Text t, string s) { if (t.text != s) t.text = s; }

        /// <summary>Sayıları yeniler (saniyede 10 kez ve alışverişlerde).</summary>
        public void Refresh()
        {
            double coinsNow = game.B.coins;
            if (coinsNow > shownCoins + .5) coinPop = 1;
            shownCoins = coinsNow;
            Set(coins, UiKit.Fmt(coinsNow));
            purse.sizeDelta = new Vector2(coins.preferredWidth + 62, 46);
            float left = 14 + purse.sizeDelta.x + 8, avail = safe.rect.width - left - 68;
            goal.sizeDelta = new Vector2(Mathf.Min(300, avail), 46);
            goal.anchoredPosition = new Vector2(left + avail / 2, -12);
            var g = game.GoalPad();
            Set(goalName, g != null ? g.goal : Loc.T("goal.none"));
            Set(goalCost, g != null ? UiKit.Fmt(g.cost) : "");
            goalBar.anchorMax = new Vector2(g != null ? Mathf.Clamp01((float)((g.paid + coinsNow) / g.cost)) : 1, 1);
            for (int i = 0; i < 3; i++)
            {
                bool max = game.UpgradeMaxed(i), ok = !max && coinsNow >= game.UpgradeCost(i);
                Set(up[i].price, max ? Loc.T("max") : UiKit.Fmt(game.UpgradeCost(i)));
                Set(up[i].info, game.UpgradeInfo(i));
                up[i].bg.color = ok ? UiKit.Gold : (Color)MeshKit.Hex("#e9e4f2");
                up[i].shade.color = ok ? (Color)MeshKit.Hex("#d98a00") : new Color(0, 0, 0, .2f);
                up[i].name.color = up[i].price.color = up[i].info.color = ok ? UiKit.Ink : (Color)MeshKit.Hex("#6c6483");
                up[i].rt.name = ok ? "ok" : "bekle";
            }
            RefreshCards();
            boost.gameObject.SetActive(game.Turbo > 0);
            if (game.Turbo > 0) Set(boostText, Loc.T("turbo.left", Mathf.CeilToInt(game.Turbo)));
        }

        void Update()
        {
            if (!game) return;
            var kb = Keyboard.current;   // Android geri tuşu da Escape olarak gelir
            if (kb != null && kb.escapeKey.wasPressedThisFrame)
            {
                if (langs.gameObject.activeSelf) OpenLanguages(false); else if (map.gameObject.activeSelf) OpenMap(false); else OpenMenu(!menu.gameObject.activeSelf);
            }

            var size = new Vector2(Screen.width, Screen.height);
            if (Screen.safeArea != lastSafe || size != lastSize)
            {
                lastSafe = Screen.safeArea; lastSize = size;
                safe.anchorMin = lastSafe.min / size; safe.anchorMax = lastSafe.max / size;
            }
            ups.sizeDelta = new Vector2(Mathf.Min(460, safe.rect.width - 20), 76);

            float dt = Time.unscaledDeltaTime, time = Time.unscaledTime;
            coinPop = Mathf.Max(0, coinPop - dt * 5);
            purse.localScale = Vector3.one * (1 + coinPop * .08f);
            for (int i = 0; i < 3; i++)
            {
                float n = up[i].rt.name == "ok" ? Mathf.Clamp01((Mathf.Repeat(time, 1.3f) / 1.3f - .7f) / .3f) : 0;
                up[i].rt.localScale = Vector3.one * (1 + .05f * Mathf.Sin(n * Mathf.PI));
                up[i].rt.localRotation = Quaternion.Euler(0, 0, 1.5f * Mathf.Sin(n * Mathf.PI * 2));
            }
            // çalışan şubenin simgesi hafifçe zıplar
            foreach (var card in cards)
                card.badge.localScale = Vector3.one * (card.running && !game.Paused ? 1 + .08f * Mathf.Abs(Mathf.Sin(time * 4 + card.branch)) : 1);
            if (fadeAge < .7f)
            {
                fadeAge += dt;
                fade.color = new Color(UiKit.Ink.r, UiKit.Ink.g, UiKit.Ink.b, Mathf.Clamp01((.7f - fadeAge) / .525f));
                if (fadeAge >= .7f) fade.gameObject.SetActive(false);
            }
            if (hint.gameObject.activeSelf)
            {
                if (Stick.Touched) hint.gameObject.SetActive(false);
                float a = time * 2.6f;
                finger.anchoredPosition = new Vector2(Mathf.Cos(a) * 70, -24 + Mathf.Sin(a) * 24);
            }
            if (toastAge < 1.9f)
            {
                toastAge += dt;
                float t = toastAge / 1.9f;
                float sc = t < .12f ? Mathf.Lerp(.4f, 1.12f, t / .12f) : t < .2f ? Mathf.Lerp(1.12f, 1, (t - .12f) / .08f) : 1;
                toast.rectTransform.localScale = Vector3.one * sc;
                toast.color = new Color(1, 1, 1, t < .12f ? t / .12f : t > .8f ? Mathf.Clamp01((1 - t) / .2f) : 1);
                if (t >= 1) toast.gameObject.SetActive(false);
            }
            for (int i = floaters.Count - 1; i >= 0; i--)
            {
                var f = floaters[i];
                f.age += dt / .9f;
                if (f.age >= 1) { Destroy(f.rt.gameObject); floaters.RemoveAt(i); continue; }
                f.rt.anchoredPosition = f.from + Vector2.up * 80 * f.age;
                f.rt.localScale = Vector3.one * Mathf.Min(1.15f, .6f + f.age * 2);
                f.t.color = new Color(UiKit.Gold.r, UiKit.Gold.g, UiKit.Gold.b, Mathf.Clamp01((1 - f.age) * 1.5f));
            }
        }
    }
}
