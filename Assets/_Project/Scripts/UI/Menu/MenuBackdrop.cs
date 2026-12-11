using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using static BlobSurvivor.UI.UiTheme;

namespace BlobSurvivor.UI
{
    // Ana ekranın arkası: haritaya göre çizim siluet (şehir / krallık / gelecek), UI Image'lardan kodla kurulur
    // (doku yok, her çözünürlükte keskin). Binalar ekran genişliği boyunca üretilir (yan ekranda da dolar).
    // Bulutlar ve uçan arabalar ayrı alt canvas'ta kayar (sadece o katman yeniden çizilir); yel değirmeni döner.
    // Ölçüler maket px'i, y değerleri ekranın altından (maket 844 boyunda).
    public class MenuBackdrop : MonoBehaviour
    {
        private const float MockHeight = 844f;

        private struct Mover
        {
            public RectTransform Rect;
            public float Speed, Phase; // dp/sn, başlangıç kayması (dp)
        }

        private readonly List<Mover> _movers = new List<Mover>();
        private RectTransform _spinner;
        private int _map = -1;
        private float _builtWidth, _builtHeight;
        private float _widthDp, _k; // _widthDp: çizim genişliği (maket px)

        public static MenuBackdrop Create(RectTransform parent)
        {
            RectTransform rt = UiKit.Stretch("MenuBackdrop", parent);
            rt.SetAsFirstSibling();
            return rt.gameObject.AddComponent<MenuBackdrop>();
        }

        public void Show(int map)
        {
            if (map == _map && Mathf.Approximately(_builtWidth, Width) && Mathf.Approximately(_builtHeight, Height)) return;
            _map = map;
            Rebuild();
        }

        private float Width => ((RectTransform)transform).rect.width;
        private float Height => ((RectTransform)transform).rect.height;

        private void OnRectTransformDimensionsChange()
        {
            if (_map >= 0 && isActiveAndEnabled && (!Mathf.Approximately(_builtWidth, Width) || !Mathf.Approximately(_builtHeight, Height)))
                Rebuild();
        }

        private void Update()
        {
            float t = Time.unscaledTime;
            float span = _widthDp + 160f;
            foreach (Mover m in _movers)
            {
                float x = Mathf.Repeat(m.Phase + t * m.Speed, span) - 130f;
                m.Rect.anchoredPosition = new Vector2(Dp(x), m.Rect.anchoredPosition.y);
            }
            if (_spinner != null) _spinner.localRotation = Quaternion.Euler(0f, 0f, -t * 40f);
        }

        // ---------------------------------------------------------------- kurulum

        private RectTransform _layer, _root;

        private void Rebuild()
        {
            for (int i = transform.childCount - 1; i >= 0; i--) { GameObject old = transform.GetChild(i).gameObject; old.SetActive(false); Destroy(old); }
            _movers.Clear();
            _spinner = null;
            _builtWidth = Width;
            _builtHeight = Height;
            if (_builtWidth <= 0f) return;
            // Alçak (yan) ekranda bütün çizim küçülür (en-boy korunur); binalar yine bütün genişliği doldurur.
            _k = Mathf.Min(1f, _builtHeight / Scale / MockHeight);
            _widthDp = _builtWidth / Scale / _k;
            _root = UiKit.Node("Scene", transform);
            _root.anchorMin = _root.anchorMax = _root.pivot = Vector2.zero;
            _root.sizeDelta = new Vector2(_builtWidth, _builtHeight) / _k;
            _root.localScale = new Vector3(_k, _k, 1f);
            var random = new System.Random(7 + _map);
            switch (_map)
            {
                case 1: BuildKingdom(random); break;
                case 2: BuildFuture(random); break;
                default: BuildCity(random); break;
            }
        }

        private void BuildCity(System.Random r)
        {
            Layer("Sky"); Fill(Hex(0x9EDCEB));
            float sun = _widthDp * 0.77f;
            Disc(sun, 544f, 54f, Hex(0xFFE59A)); Disc(sun, 544f, 40f, Hex(0xFFF1C2));
            Clouds(Color.white, (250f, 1f, 38f, 5f), (360f, 0.75f, 52f, 30f), (215f, 0.6f, 64f, 44f));

            Layer("Far");
            for (float x = -10f; x < _widthDp + 10f;)
            {
                float w = Range(r, 28, 48), top = Range(r, 380, 470);
                Box(x, 0f, w, MockHeight - top, Hex(0x7CC3D9));
                if (r.NextDouble() < 0.3) Box(x + w * 0.5f - 1.5f, MockHeight - top, 3f, 22f, Hex(0x7CC3D9));
                x += w - 2f;
            }
            Layer("Mid");
            for (float x = -6f; x < _widthDp + 6f;)
            {
                float w = Range(r, 40, 62), top = Range(r, 480, 550);
                Box(x, 0f, w, MockHeight - top, Hex(0x5AA0C4));
                for (float wy = top + 12f; wy < 700f; wy += 22f)
                    for (float wx = x + 8f; wx < x + w - 10f; wx += 14f)
                        Box(wx, MockHeight - wy - 10f, 7f, 10f, Hex(0x8CCBE3), 1.5f);
                x += w + 4f;
            }
            Layer("Front");
            Color[] colors = { Hex(0xF2A46B), Hex(0xE8786A), Hex(0xF2C14E), Hex(0x7FC8A0), Hex(0xC9A3E0) };
            int i = 0;
            for (float x = -12f; x < _widthDp + 12f; i++)
            {
                float w = Range(r, 56, 84), top = Range(r, 590, 650);
                float h = MockHeight - top;
                Outlined(x, 0f, w, h, colors[i % colors.Length], 0f, 3f);
                Box(x - 4f, h - 2f, w + 8f, 10f, Ink, 3f);
                for (float wy = top + 16f; wy < 760f; wy += 30f)
                    for (float wx = x + 10f; wx < x + w - 16f; wx += 20f)
                        Outlined(wx, MockHeight - wy - 16f, 12f, 16f, Cream, 3f, 2f);
                x += w + 6f;
            }
            Ground(Hex(0x6B6478));
        }

        private void BuildKingdom(System.Random r)
        {
            Layer("Sky"); Fill(Hex(0xFFD9A8));
            Box(-10f, 0f, _widthDp + 20f, MockHeight - 380f, Hex(0xFFE7C4));
            Disc(_widthDp * 0.23f, 534f, 50f, Hex(0xFFF0B8));
            Clouds(Hex(0xFFF6E6), (240f, 1f, 44f, 12f), (345f, 0.7f, 58f, 40f));

            Layer("Far");
            Color farHill = Hex(0xB9D98A);
            for (float x = -40f; x < _widthDp + 80f; x += 220f) Oval(x + Range(r, 40, 120), 370f + Range(r, -20, 20), 300f, 140f, farHill);
            Box(-10f, 0f, _widthDp + 20f, 330f, farHill);
            Castle(_widthDp * 0.59f, Hex(0x8FB89A));

            Layer("Mid");
            Color midHill = Hex(0x8CC46E);
            for (float x = -60f; x < _widthDp + 80f; x += 230f) Oval(x + Range(r, 60, 140), 262f + Range(r, -14, 14), 330f, 130f, midHill);
            Box(-10f, 0f, _widthDp + 20f, 254f, midHill);
            Windmill(_widthDp * 0.85f, 324f);

            Layer("Front");
            Color[] walls = { Hex(0xFFF0D0), Hex(0xF6D9A8), Hex(0xFFE3C9), Hex(0xF3E4BF) };
            Color[] roofs = { Hex(0xC0583F), Hex(0x8A5A3C), Hex(0xD9823B), Hex(0xA8443A) };
            Color beam = Hex(0x8A5A3C);
            int i = 0;
            for (float x = -14f; x < _widthDp + 14f; i++)
            {
                float w = Range(r, 62, 82), top = Range(r, 640, 680);
                float h = MockHeight - top;
                Outlined(x, 0f, w, h, walls[i % 4], 0f, 3f);
                Tri(x - 10f, h - 3f, w + 20f, 50f, Ink);
                Tri(x - 5f, h, w + 10f, 42f, roofs[i % 4]);
                Box(x + 1.5f, h - 32f, w - 3f, 4f, beam);
                Box(x + w * 0.5f - 2f, h - 30f, 4f, 30f, beam);
                Outlined(x + w * 0.5f - 9f, h - 66f, 18f, 22f, beam, 9f, 2f);
                x += w + 10f;
            }
            Ground(Hex(0xC8A577));
        }

        private void BuildFuture(System.Random r)
        {
            Layer("Sky"); Fill(Hex(0xC9B8FF));
            Box(-10f, MockHeight - 470f, _widthDp + 20f, 140f, Hex(0xE4C3F5));
            Box(-10f, 0f, _widthDp + 20f, MockHeight - 470f, Hex(0xFFC9E3));
            float px = _widthDp * 0.77f;
            Disc(px, 564f, 46f, Hex(0xFFE08A));
            RectTransform ring = Image(px - 80f, 564f - 14f, 160f, 28f, Hex(0xFFF4DF), UiTheme.Ring);
            ring.localRotation = Quaternion.Euler(0f, 0f, 14f);
            Clouds(Hex(0xF3E9FF), (235f, 0.9f, 46f, 20f));

            Layer("Far");
            for (float x = -10f; x < _widthDp + 10f;)
            {
                float w = Range(r, 22, 36), top = Range(r, 360, 450);
                Box(x, -20f, w, MockHeight - top + 20f, Hex(0xAE9BEB), w * 0.5f);
                x += w + 6f;
            }
            float cx = _widthDp * 0.28f;
            Box(cx - 10f, MockHeight - 600f, 20f, 300f, Hex(0x8E7BE0));
            for (int k = 0; k < 6; k++) Image(cx - 30f, MockHeight - (330f + k * 40f) - 9f, 60f, 18f, Hex(0x5FE3D0), UiTheme.Ring);
            Disc(cx, MockHeight - 296f, 12f, Hex(0x5FE3D0));
            Cars((400f, 14f, 3f, Hex(0xFF8FC0)), (455f, 19f, 11f, Hex(0xFFD166)), (372f, 24f, 6f, Hex(0x6FE0C8)));

            Layer("Mid");
            Color stripe = Hex(0x7FF0E0);
            for (float x = -6f; x < _widthDp + 6f;)
            {
                float w = Range(r, 38, 56), top = Range(r, 500, 560);
                Box(x, -20f, w, MockHeight - top + 20f, Hex(0x7E6FD6), 14f);
                for (float wy = top + 20f; wy < 720f; wy += 26f) Box(x + 8f, MockHeight - wy - 6f, w - 16f, 6f, stripe, 3f);
                x += w + 8f;
            }
            Layer("Front");
            Color[] colors = { Hex(0x6FE0C8), Hex(0xFF8FC0), Hex(0xFFD166), Hex(0x8FB8FF), Hex(0xFF9E7A) };
            int i = 0;
            for (float x = -12f; x < _widthDp + 12f; i++)
            {
                float w = Range(r, 58, 80), top = Range(r, 600, 650);
                float h = MockHeight - top;
                Outlined(x, -24f, w, h + 24f, colors[i % colors.Length], 22f, 3f);
                Box(x + 10f, h - 36f, w - 20f, 18f, Ink, 9f);
                Box(x + 16f, h - 30f, w - 32f, 6f, stripe, 3f);
                for (float wy = top + 50f; wy < 760f; wy += 26f) Outlined(x + w * 0.5f - 6f, MockHeight - wy - 6f, 12f, 12f, Cream, 6f, 2f);
                x += w + 8f;
            }
            Ground(Hex(0x5B4A9E));
            Box(-10f, 40f, _widthDp + 20f, 4f, stripe);
        }

        // ---------------------------------------------------------------- parçalar

        private void Castle(float cx, Color c)
        {
            float y0 = MockHeight - 510f;
            Box(cx - 70f, y0, 140f, 110f, c);
            Box(cx - 84f, y0, 30f, 150f, c);
            Box(cx + 54f, y0, 30f, 150f, c);
            Box(cx - 18f, y0, 36f, 190f, c);
            for (int k = 0; k < 7; k++) Box(cx - 70f + k * 20f, y0 + 110f, 12f, 12f, c);
            Tri(cx - 88f, y0 + 148f, 38f, 32f, c);
            Tri(cx + 50f, y0 + 148f, 38f, 32f, c);
            Tri(cx - 22f, y0 + 188f, 44f, 40f, c);
            Box(cx - 1f, y0 + 226f, 2.5f, 24f, c);
            RectTransform flag = Image(cx + 1f, y0 + 240f, 12f, 18f, Hex(0xE8786A), UiTheme.Triangle);
            flag.pivot = new Vector2(0f, 0f);
            flag.localRotation = Quaternion.Euler(0f, 0f, -90f);
            flag.anchoredPosition = new Vector2(Dp(cx + 1f), Dp(y0 + 250f));
        }

        private void Windmill(float wx, float wy)
        {
            Outlined(wx - 16f, wy - 80f, 32f, 82f, Hex(0xFFF0D0), 2f, 3f);
            Tri(wx - 20f, wy, 40f, 22f, Ink);
            Tri(wx - 16f, wy + 1f, 32f, 16f, Hex(0xC0583F));
            RectTransform hub = UiKit.Node("Blades", _layer);
            hub.anchorMin = hub.anchorMax = Vector2.zero;
            hub.sizeDelta = Vector2.zero;
            hub.anchoredPosition = new Vector2(Dp(wx), Dp(wy - 8f));
            for (int a = 0; a < 4; a++)
            {
                RectTransform arm = UiKit.Node("Arm", hub);
                arm.anchorMin = arm.anchorMax = new Vector2(0.5f, 0.5f);
                arm.pivot = new Vector2(0.5f, 0f);
                arm.sizeDelta = new Vector2(Dp(10f), Dp(58f));
                arm.localRotation = Quaternion.Euler(0f, 0f, a * 90f + 20f);
                UiKit.Shape(arm, Round, Ink, 2f);
                RectTransform face = UiKit.Stretch(UiKit.Node("Sail", arm), 2.5f, 6f, 2.5f, 2.5f);
                UiKit.Shape(face, Round, Hex(0xFFF0D0), 1f);
            }
            RectTransform pin = UiKit.Node("Pin", hub);
            UiKit.Place(pin, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(10f, 10f));
            UiKit.Shape(pin, Circle, Ink);
            _spinner = hub;
        }

        private void Ground(Color c)
        {
            Layer("Ground");
            Box(-10f, 0f, _widthDp + 20f, 74f, c);
            Box(-10f, 70f, _widthDp + 20f, 8f, Ink);
        }

        // Kayan katman: kendi canvas'ı, hareket ettikçe sadece bu katman yeniden çizilir.
        private RectTransform MoverLayer(string name)
        {
            RectTransform layer = UiKit.Stretch(name, _root);
            layer.gameObject.AddComponent<Canvas>();
            return layer;
        }

        private void Clouds(Color color, params (float top, float scale, float duration, float delay)[] clouds)
        {
            RectTransform layer = MoverLayer("Clouds");
            foreach (var c in clouds)
            {
                RectTransform rt = UiKit.Node("Cloud", layer);
                rt.anchorMin = rt.anchorMax = rt.pivot = Vector2.zero;
                rt.sizeDelta = new Vector2(Dp(100f * c.scale), Dp(50f * c.scale));
                rt.anchoredPosition = new Vector2(0f, Dp(MockHeight - c.top - 50f * c.scale));
                UiKit.Shape(rt, Cloud, color);
                AddMover(rt, c.duration, c.delay);
            }
        }

        private void Cars(params (float top, float duration, float delay, Color color)[] cars)
        {
            RectTransform layer = MoverLayer("Cars");
            foreach (var c in cars)
            {
                RectTransform car = UiKit.Node("Car", layer);
                car.anchorMin = car.anchorMax = car.pivot = Vector2.zero;
                car.sizeDelta = new Vector2(Dp(54f), Dp(22f));
                car.anchoredPosition = new Vector2(0f, Dp(MockHeight - c.top - 22f));
                RectTransform canopy = UiKit.Node("Canopy", car);
                UiKit.Place(canopy, new Vector2(0.5f, 1f), new Vector2(-2f, -1f), new Vector2(24f, 10f));
                UiKit.Shape(canopy, Round, Ink, 5f);
                RectTransform glass = UiKit.Stretch(UiKit.Node("Glass", canopy), 2f, 2f, 2f, 2f);
                UiKit.Shape(glass, Round, Hex(0x7FF0E0), 3f);
                RectTransform body = UiKit.Node("Body", car);
                UiKit.Place(body, new Vector2(0.5f, 0f), new Vector2(0f, 3f), new Vector2(52f, 14f));
                UiKit.Shape(body, Round, Ink, 7f);
                RectTransform paint = UiKit.Stretch(UiKit.Node("Paint", body), 2.5f, 2.5f, 2.5f, 2.5f);
                UiKit.Shape(paint, Round, c.color, 5f);
                AddMover(car, c.duration, c.delay);
            }
        }

        // duration: ekranı bir kez geçme süresi (maketteki CSS animasyonu), delay: o kadar önceden başlamış.
        private void AddMover(RectTransform rt, float duration, float delay)
        {
            float span = _widthDp + 160f;
            float speed = span / duration;
            _movers.Add(new Mover { Rect = rt, Speed = speed, Phase = delay * speed });
        }

        private void Layer(string name) => _layer = UiKit.Stretch(name, _root);

        private void Fill(Color c) => UiKit.Solid(UiKit.Stretch("Fill", _layer), c);

        // x, y: sol alt köşe (dp, y ekran altından). radius > 0 ise yuvarlak köşe.
        private RectTransform Box(float x, float y, float w, float h, Color c, float radius = 0f)
        {
            RectTransform rt = Rect(x, y, w, h);
            if (radius > 0f) UiKit.Shape(rt, Round, c, radius);
            else UiKit.Solid(rt, c);
            return rt;
        }

        private RectTransform Image(float x, float y, float w, float h, Color c, Sprite sprite)
        {
            RectTransform rt = Rect(x, y, w, h);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition += rt.sizeDelta * 0.5f;
            UiKit.Shape(rt, sprite, c);
            return rt;
        }

        // Koyu mor kontur (stroke dp, ortalanmış) + dolgu.
        private void Outlined(float x, float y, float w, float h, Color fill, float radius, float stroke)
        {
            float s = stroke * 0.5f;
            Box(x - s, y - s, w + stroke, h + stroke, Ink, radius + s);
            Box(x + s, y + s, w - stroke, h - stroke, fill, Mathf.Max(0f, radius - s));
        }

        private void Disc(float cx, float cy, float radius, Color c) => Image(cx - radius, cy - radius, radius * 2f, radius * 2f, c, Circle);

        private void Oval(float cx, float cy, float w, float h, Color c) => Image(cx - w * 0.5f, cy - h * 0.5f, w, h, c, Circle);

        private void Tri(float x, float y, float w, float h, Color c) => Image(x, y, w, h, c, Triangle);

        private RectTransform Rect(float x, float y, float w, float h)
        {
            RectTransform rt = UiKit.Node("R", _layer);
            rt.anchorMin = rt.anchorMax = rt.pivot = Vector2.zero;
            rt.anchoredPosition = new Vector2(Dp(x), Dp(y));
            rt.sizeDelta = new Vector2(Dp(w), Dp(h));
            return rt;
        }

        private static float Range(System.Random r, int min, int max) => r.Next(min, max + 1);
    }
}
