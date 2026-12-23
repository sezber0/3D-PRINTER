using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace BaskiKralligi
{
    /// <summary>Yazıya kalın dış çizgi ekler.</summary>
    public class ThickOutline : BaseMeshEffect
    {
        public Color32 color = new(42, 33, 64, 255);
        public float width = 3;
        static readonly List<UIVertex> src = new(), dst = new();

        public override void ModifyMesh(VertexHelper vh)
        {
            if (!IsActive()) return;
            src.Clear(); dst.Clear();
            vh.GetUIVertexStream(src);
            const int dirs = 12;
            for (int d = 0; d <= dirs; d++)
            {
                float a = d * Mathf.PI * 2 / dirs;
                var off = d < dirs ? new Vector3(Mathf.Cos(a), Mathf.Sin(a)) * width : Vector3.zero;
                foreach (var v0 in src)
                {
                    var v = v0;
                    v.position += off;
                    if (d < dirs) v.color = new Color32(color.r, color.g, color.b, v0.color.a);
                    dst.Add(v);
                }
            }
            vh.Clear();
            vh.AddUIVertexTriangleStream(dst);
        }
    }

    /// <summary>Boş alana dokununca beliren joystick.</summary>
    public class TouchStick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        public Vector2 Value { get; private set; }
        public bool Touched { get; set; }
        public RectTransform ring, knob;
        const float Reach = 55;
        int id = int.MinValue;
        Vector2 origin;

        Vector2 Local(PointerEventData e)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)transform, e.position, null, out var p);
            return p;
        }

        public void OnPointerDown(PointerEventData e)
        {
            Touched = true;
            if (id != int.MinValue) return;
            id = e.pointerId; origin = Local(e);
            ring.gameObject.SetActive(true);
            ring.anchoredPosition = origin; knob.anchoredPosition = Vector2.zero;
        }

        public void OnDrag(PointerEventData e)
        {
            if (e.pointerId != id) return;
            var d = Local(e) - origin;
            if (d.magnitude > Reach) { origin += d - d.normalized * Reach; d = d.normalized * Reach; ring.anchoredPosition = origin; }
            knob.anchoredPosition = d;
            Value = d.magnitude < 8 ? Vector2.zero : d.normalized * Mathf.Min(1, d.magnitude / 36);
        }

        public void OnPointerUp(PointerEventData e) { if (e.pointerId == id) Release(); }
        public void Release() { id = int.MinValue; Value = Vector2.zero; if (ring) ring.gameObject.SetActive(false); }
        void OnApplicationFocus(bool f) { if (!f) Release(); }
        void OnDisable() => Release();
    }

    /// <summary>Arayüz parçalarını koddan kurmak için kısa yollar.</summary>
    public sealed class UiKit
    {
        public static readonly Color Ink = MeshKit.Hex("#2a2140"), Gold = MeshKit.Hex("#ffc61a"), DarkGold = MeshKit.Hex("#f09a00"), Coral = MeshKit.Hex("#ff5d52");
        public readonly Sprite round, circle, ring, padFill, padBorder;
        readonly Font font;

        public UiKit(Font font)
        {
            this.font = font ? font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            round = Make(160, 72, (x, y) => -Box(x, y, 80, 72));
            circle = Make(128, 0, (x, y) => 63 - Len(x, y));
            ring = Make(256, 0, (x, y) => 5.5f - Mathf.Abs(Len(x, y) - 120));
            padFill = Make(256, 0, (x, y) => -Box(x, y, 120, 34));
            padBorder = Make(256, 0, (x, y) =>
            {
                // kesik çizgi: konum, çerçeve boyunca eşit aralıklara bölünür
                float side = Mathf.Max(Mathf.Abs(x), Mathf.Abs(y)), along = Mathf.Abs(x) > Mathf.Abs(y) ? y : x;
                float corner = Len(Mathf.Abs(x) - 86, Mathf.Abs(y) - 86);
                bool inCorner = Mathf.Abs(x) > 86 && Mathf.Abs(y) > 86;
                float dash = inCorner ? 8 : 13 - Mathf.Abs(Mathf.Repeat(along + 21.5f, 43) - 21.5f);
                return Mathf.Min(5 - Mathf.Abs(inCorner ? corner - 32 : side - 118), dash);
            });
        }

        static float Len(float x, float y) => Mathf.Sqrt(x * x + y * y);
        static float Box(float x, float y, float half, float r)
        {
            float qx = Mathf.Abs(x) - half + r, qy = Mathf.Abs(y) - half + r;
            return Len(Mathf.Max(qx, 0), Mathf.Max(qy, 0)) + Mathf.Min(Mathf.Max(qx, qy), 0) - r;
        }

        static Sprite Make(int size, int border, System.Func<float, float, float> inside)
        {
            var t = new Texture2D(size, size, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear, anisoLevel = 4 };
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                    px[y * size + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(inside(x + .5f - size / 2f, y + .5f - size / 2f) + .5f) * 255));
            t.SetPixels32(px); t.Apply(true, true);
            return Sprite.Create(t, new Rect(0, 0, size, size), Vector2.one / 2, 100, 0, SpriteMeshType.FullRect, Vector4.one * border);
        }

        public static RectTransform Rect(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            var r = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            r.SetParent(parent, false);
            r.anchorMin = anchorMin; r.anchorMax = anchorMax; r.pivot = pivot; r.anchoredPosition = pos; r.sizeDelta = size;
            return r;
        }
        public static RectTransform Fill(string name, Transform parent) => Rect(name, parent, Vector2.zero, Vector2.one, Vector2.one / 2, Vector2.zero, Vector2.zero);

        public Image Img(RectTransform r, Color c, Sprite s = null, bool raycast = false)
        {
            var i = r.gameObject.AddComponent<Image>();
            i.sprite = s; i.color = c; i.raycastTarget = raycast;
            return i;
        }

        /// <summary>Köşeleri yuvarlatılmış kutu.</summary>
        public Image Rounded(RectTransform r, Color c, float radius, bool raycast = false)
        {
            var i = Img(r, c, round, raycast);
            i.type = Image.Type.Sliced; i.pixelsPerUnitMultiplier = 72 / radius;
            return i;
        }

        public Text Label(RectTransform r, string s, int size, Color c, TextAnchor align = TextAnchor.MiddleCenter, float outline = 0)
        {
            var t = r.gameObject.AddComponent<Text>();
            t.font = font; t.text = s; t.fontSize = size; t.color = c; t.alignment = align; t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Overflow; t.verticalOverflow = VerticalWrapMode.Overflow;
            if (outline > 0) r.gameObject.AddComponent<ThickOutline>().width = outline;
            return t;
        }

        public void Coin(RectTransform r)
        {
            Img(r, DarkGold, circle);
            var inner = Fill("Ic", r);
            inner.anchorMin = Vector2.one * .13f; inner.anchorMax = Vector2.one * .87f;
            Img(inner, Gold, circle);
        }

        public RectTransform WorldCanvas(string name, Transform parent, float w, float h, float worldWidth, int order)
        {
            var g = new GameObject(name, typeof(RectTransform), typeof(Canvas));
            var r = g.GetComponent<RectTransform>();
            r.SetParent(parent, false);
            var c = g.GetComponent<Canvas>(); c.renderMode = RenderMode.WorldSpace; c.sortingOrder = order;
            r.sizeDelta = new Vector2(w, h);
            r.localScale = Vector3.one * (worldWidth / w);
            return r;
        }

        /// <summary>Türkçe kısa sayı: 1,5K / 12M / 3Mr.</summary>
        public static string Fmt(double n)
        {
            n = System.Math.Floor(n + 1e-6);
            var inv = System.Globalization.CultureInfo.InvariantCulture;
            foreach (var (d, s) in new[] { (1e12, "T"), (1e9, "Mr"), (1e6, "M"), (1e3, "K") })
                if (n >= d) return (System.Math.Floor(n / d * 10) / 10).ToString(n / d < 100 ? "0.#" : "0", inv).Replace('.', ',') + s;
            return n.ToString("0", inv);
        }
    }

    /// <summary>Yerdeki satın alma pedi. Üzerinde durunca altın akar.</summary>
    public sealed class Pad
    {
        public string id, goal;
        public float x, z, size, pop;
        public double cost, paid;
        public System.Action act;
        readonly RectTransform root;
        readonly Image fill;
        readonly Text amount;
        readonly RectTransform coin;
        string shown;

        public Pad(UiKit ui, Transform parent, string id, float x, float z, string label, string goal, double cost, double paid, float size, System.Action act)
        {
            this.id = id; this.x = x; this.z = z; this.goal = goal; this.cost = cost; this.paid = paid; this.size = size; this.act = act;
            root = ui.WorldCanvas("Ped " + id, parent, 256, 256, size, 0);
            root.SetPositionAndRotation(new Vector3(x, .05f, z), Quaternion.Euler(90, 0, 0));
            ui.Img(UiKit.Fill("Zemin", root), new Color(.165f, .13f, .25f, .8f), ui.padFill);
            fill = ui.Img(UiKit.Fill("Dolum", root), MeshKit.Hex("#2fc46b"), ui.padFill);
            fill.type = Image.Type.Filled; fill.fillMethod = Image.FillMethod.Vertical; fill.fillOrigin = 0;
            ui.Img(UiKit.Fill("Cerceve", root), Color.white, ui.padBorder);
            var half = Vector2.one / 2;
            var t = ui.Label(UiKit.Rect("Yazi", root, half, half, half, new Vector2(0, 38), new Vector2(216, 110)), label, 46, Color.white);
            t.lineSpacing = .72f; t.resizeTextForBestFit = true; t.resizeTextMaxSize = 46; t.resizeTextMinSize = 20;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            coin = UiKit.Rect("Altin", root, half, half, half, new Vector2(0, -56), Vector2.one * 46);
            ui.Coin(coin);
            amount = ui.Label(UiKit.Rect("Tutar", root, half, half, new Vector2(0, .5f), new Vector2(0, -58), new Vector2(180, 70)), "", 60, MeshKit.Hex("#ffe27a"), TextAnchor.MiddleLeft);
            Refresh(); Scale(0);
        }

        public void Refresh()
        {
            fill.fillAmount = .03f + .94f * (float)(paid / cost);
            if (paid <= 0) fill.fillAmount = 0;
            string s = UiKit.Fmt(System.Math.Ceiling(cost - paid - 1e-6));
            if (s == shown) return;
            amount.text = shown = s;
            float w = amount.preferredWidth + 54;
            coin.anchoredPosition = new Vector2(-w / 2 + 23, -56);
            amount.rectTransform.anchoredPosition = new Vector2(-w / 2 + 54, -58);
        }

        public void Scale(float s) => root.localScale = Vector3.one * (size / 256 * Mathf.Max(s, .001f));
        public void Destroy() => Object.Destroy(root.gameObject);
    }

    /// <summary>Müşterinin başındaki sipariş balonu.</summary>
    public sealed class Bubble
    {
        readonly RectTransform root;
        readonly Text text;
        readonly Image[] bg = new Image[2];
        int shown = -1;

        public Bubble(UiKit ui, Transform parent)
        {
            root = ui.WorldCanvas("Balon", parent, 192, 144, 1.3f, 5);
            var c = new Vector2(.5f, .5f);
            var tail = UiKit.Rect("Kuyruk", root, c, c, c, new Vector2(0, -38), new Vector2(34, 34));
            tail.localRotation = Quaternion.Euler(0, 0, 45);
            bg[0] = ui.Img(tail, Color.white);
            bg[1] = ui.Rounded(UiKit.Rect("Kutu", root, c, c, c, new Vector2(0, 11), new Vector2(180, 110)), Color.white, 34);
            text = ui.Label(UiKit.Rect("Sayi", root, c, c, c, new Vector2(42, 8), new Vector2(80, 100)), "", 78, UiKit.Ink);
        }

        public void Show(bool on) { if (root.gameObject.activeSelf != on) root.gameObject.SetActive(on); }
        public void Set(int n, bool vip, Vector3 pos, Quaternion rot)
        {
            root.SetPositionAndRotation(pos, rot);
            bg[0].color = bg[1].color = vip ? UiKit.Gold : Color.white;
            if (n != shown) { shown = n; text.text = n.ToString(); }
        }
        public void Destroy() => Object.Destroy(root.gameObject);
    }
}
