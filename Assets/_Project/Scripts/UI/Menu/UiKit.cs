using System;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using static BlobSurvivor.UI.UiTheme;

namespace BlobSurvivor.UI
{
    // Menü bileşenleri (UiTheme ile). Ölçüler maket px'i (Dp ile çevrilir). Yerleşim Unity layout grupları ile:
    // kartlar ve satırlar içerik boyunu kendileri bildirir, sayfalar kaydırılan sütun. Menüler bir kez kurulur.
    public static class UiKit
    {
        public enum Font { Display, Body, Regular }

        // ---------------------------------------------------------------- temel

        public static RectTransform Node(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = parent.gameObject.layer;
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            return rt;
        }

        // Ebeveyni kaplar; kenar boşlukları maket px'i.
        public static RectTransform Stretch(RectTransform rt, float left = 0f, float bottom = 0f, float right = 0f, float top = 0f)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(Dp(left), Dp(bottom));
            rt.offsetMax = new Vector2(-Dp(right), -Dp(top));
            return rt;
        }

        public static RectTransform Stretch(string name, Transform parent) => Stretch(Node(name, parent));

        // Sabit boy, ebeveyn içinde anchor noktasına göre (layout dışı öğeler).
        public static RectTransform Place(RectTransform rt, Vector2 anchor, Vector2 posDp, Vector2 sizeDp)
        {
            rt.anchorMin = rt.anchorMax = rt.pivot = anchor;
            rt.anchoredPosition = new Vector2(Dp(posDp.x), Dp(posDp.y));
            rt.sizeDelta = new Vector2(Dp(sizeDp.x), Dp(sizeDp.y));
            return rt;
        }

        // radiusDp ≥ 0: Round gibi 9-slice şekil, köşe yarıçapı maket px'i.
        public static Image Shape(RectTransform rt, Sprite sprite, Color color, float radiusDp = -1f)
        {
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = false;
            if (radiusDp >= 0f && sprite != null)
            {
                img.type = Image.Type.Sliced;
                img.pixelsPerUnitMultiplier = RoundCorner / Mathf.Max(Dp(radiusDp), 0.5f);
            }
            return img;
        }

        public static Image Solid(RectTransform rt, Color color) => Shape(rt, null, color);

        public static LayoutElement Size(Component c, float w = -1f, float h = -1f, float flexW = -1f, float flexH = -1f)
        {
            LayoutElement le = c.GetComponent<LayoutElement>();
            if (le == null) le = c.gameObject.AddComponent<LayoutElement>();
            if (w >= 0f) le.minWidth = le.preferredWidth = Dp(w);
            if (h >= 0f) le.minHeight = le.preferredHeight = Dp(h);
            if (flexW >= 0f) le.flexibleWidth = flexW;
            if (flexH >= 0f) le.flexibleHeight = flexH;
            return le;
        }

        public static RectTransform Spacer(Transform parent, float flex = 1f)
        {
            RectTransform rt = Node("Spacer", parent);
            Size(rt, flexW: flex, flexH: flex);
            return rt;
        }

        private static int P(float dp) => Mathf.RoundToInt(Dp(dp));

        public static VerticalLayoutGroup Column(Component c, float gap, float padX = 0f, float padTop = 0f, float padBottom = 0f,
            TextAnchor align = TextAnchor.UpperCenter)
        {
            var g = c.gameObject.AddComponent<VerticalLayoutGroup>();
            g.spacing = Dp(gap);
            g.padding = new RectOffset(P(padX), P(padX), P(padTop), P(padBottom));
            g.childAlignment = align;
            g.childControlWidth = g.childControlHeight = true;
            g.childForceExpandWidth = true;
            g.childForceExpandHeight = false;
            return g;
        }

        public static HorizontalLayoutGroup Row(Component c, float gap, float padX = 0f, float padY = 0f,
            TextAnchor align = TextAnchor.MiddleLeft)
        {
            var g = c.gameObject.AddComponent<HorizontalLayoutGroup>();
            g.spacing = Dp(gap);
            g.padding = new RectOffset(P(padX), P(padX), P(padY), P(padY));
            g.childAlignment = align;
            g.childControlWidth = g.childControlHeight = true;
            g.childForceExpandWidth = g.childForceExpandHeight = false;
            return g;
        }

        // ---------------------------------------------------------------- yazı

        public static TMP_Text Text(Transform parent, string text, float sizeDp, Color color, Font font = Font.Body,
            TextAlignmentOptions align = TextAlignmentOptions.Left, bool wrap = false, string name = "Text")
        {
            RectTransform rt = Node(name, parent);
            var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
            t.font = font == Font.Display ? UiTheme.Display : font == Font.Regular ? BodyRegular : Body;
            t.fontSize = Dp(sizeDp);
            t.fontStyle = FontStyles.Normal; // fontlar zaten kalın kesim
            t.color = color;
            t.alignment = align;
            t.textWrappingMode = wrap ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
            t.overflowMode = TextOverflowModes.Overflow; // Ellipsis kutu satırdan biraz kısaysa satırı tümden gizler
            t.raycastTarget = false;
            t.text = text;
            // TMP en az boyu 0 bildirir: dar düzende tek satırlık yazı ezilip kaybolmasın.
            if (!wrap) rt.gameObject.AddComponent<LayoutElement>().minHeight = Dp(sizeDp * 1.2f);
            return t;
        }

        // Kalın kontur + altına kaydırılmış koyu kopya (logo, başlık). Kopya önce: arkada kalır.
        public static TMP_Text OutlinedTitle(Transform parent, string text, float sizeDp, Color color, float dropDp)
        {
            RectTransform box = Node("Title", parent);
            TMP_Text shadow = Text(box, text, sizeDp, Ink, Font.Display, TextAlignmentOptions.Center, name: "Drop");
            TMP_Text face = Text(box, text, sizeDp, color, Font.Display, TextAlignmentOptions.Center, name: "Face");
            foreach (TMP_Text t in new[] { shadow, face })
            {
                if (DisplayOutline != null) t.fontSharedMaterial = DisplayOutline;
                t.overflowMode = TextOverflowModes.Overflow;
                Stretch(t.rectTransform);
            }
            shadow.rectTransform.anchoredPosition = new Vector2(0f, -Dp(dropDp));
            Size(box, h: sizeDp * 0.95f);
            return face;
        }

        // ---------------------------------------------------------------- kart ve düğme

        // Kontur + alt gölge (koyu mor) içinde dolgu. İçerik dönen Face'e eklenir; boy içerikten gelir.
        public static RectTransform Card(Transform parent, Color fill, float radius = 18f, float border = 3f, float shadow = 4f,
            string name = "Card")
        {
            RectTransform root = Node(name, parent);
            Shape(root, Round, Ink, radius);
            var pad = root.gameObject.AddComponent<VerticalLayoutGroup>();
            pad.padding = new RectOffset(P(border), P(border), P(border), P(border + shadow));
            pad.childControlWidth = pad.childControlHeight = true;
            pad.childForceExpandWidth = pad.childForceExpandHeight = true;
            Size(root, flexW: 0f, flexH: 0f); // forceExpand üst düzene "esnerim" demesin; esneyecekse çağıran açar
            RectTransform face = Node("Face", root);
            Shape(face, Round, fill, Mathf.Max(0f, radius - border));
            return face;
        }

        // Basılabilir kart: basınca hafif küçülür. face = içerik kabı.
        public static Button Button(Transform parent, Color fill, UnityAction onClick, out RectTransform face,
            float radius = 18f, float border = 3f, float shadow = 5f, string name = "Button")
        {
            face = Card(parent, fill, radius, border, shadow, name);
            var root = (RectTransform)face.parent;
            Image hit = root.GetComponent<Image>();
            hit.raycastTarget = true;
            var button = root.gameObject.AddComponent<UnityEngine.UI.Button>();
            button.targetGraphic = hit;
            button.transition = Selectable.Transition.None;
            if (onClick != null) button.onClick.AddListener(onClick);
            root.gameObject.AddComponent<PressFeedback>();
            return button;
        }

        // Ortada yazı olan düğme.
        public static Button LabelButton(Transform parent, string label, float sizeDp, Color fill, Color ink, UnityAction onClick,
            out TMP_Text text, float radius = 18f, float shadow = 5f, Font font = Font.Body)
        {
            Button b = Button(parent, fill, onClick, out RectTransform face, radius, 3f, shadow, label);
            text = Text(face, label, sizeDp, ink, font, TextAlignmentOptions.Center);
            Stretch(text.rectTransform, 6f, 0f, 6f, 0f);
            return b;
        }

        // Yuvarlak krem düğme, ortada ikon (geri, ayarlar, oklar).
        public static Button CircleButton(Transform parent, string icon, float sizeDp, UnityAction onClick, float iconDp = -1f)
        {
            Button b = Button(parent, Cream, onClick, out RectTransform face, sizeDp * 0.5f, 3f, 4f, icon + "Button");
            Size(b, sizeDp, sizeDp + 4f);
            Image img = IconImage(face, icon, iconDp > 0f ? iconDp : sizeDp * 0.46f, Ink);
            Place(img.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.one * (iconDp > 0f ? iconDp : sizeDp * 0.46f));
            return b;
        }

        public static Image IconImage(Transform parent, string icon, float sizeDp, Color color)
        {
            RectTransform rt = Node(icon, parent);
            Image img = Shape(rt, UiTheme.Icon(icon), color);
            img.preserveAspect = true;
            rt.sizeDelta = Vector2.one * Dp(sizeDp);
            Size(img, sizeDp, sizeDp);
            return img;
        }

        public static Image CoinImage(Transform parent, float sizeDp)
        {
            RectTransform rt = Node("Coin", parent);
            Image img = Shape(rt, Coin, Color.white);
            img.preserveAspect = true;
            rt.sizeDelta = Vector2.one * Dp(sizeDp);
            Size(img, sizeDp, sizeDp);
            return img;
        }

        // Koyu hap içinde zebralı coin + miktar; onPlus verilirse sağda hardal "+" (Market'e).
        public static TMP_Text CoinChip(Transform parent, float heightDp, UnityAction onPlus = null)
        {
            RectTransform root = Node("CoinChip", parent);
            Shape(root, Round, Ink, heightDp * 0.5f);
            HorizontalLayoutGroup row = Row(root, 6f, 0f, 0f, TextAnchor.MiddleCenter);
            row.padding = new RectOffset(P(5f), P(onPlus != null ? 5f : 14f), 0, 0);
            Size(root, h: heightDp);
            CoinImage(root, heightDp * 0.72f);
            TMP_Text amount = Text(root, "0", heightDp * 0.4f, Mustard, Font.Body, TextAlignmentOptions.Center);
            if (onPlus != null)
            {
                RectTransform plus = Node("Plus", root);
                Shape(plus, Circle, Mustard);
                Size(plus, heightDp * 0.8f, heightDp * 0.8f);
                var b = plus.gameObject.AddComponent<UnityEngine.UI.Button>();
                b.targetGraphic = plus.GetComponent<Image>();
                plus.GetComponent<Image>().raycastTarget = true;
                b.onClick.AddListener(onPlus);
                Image icon = IconImage(plus, "Plus", heightDp * 0.42f, Ink);
                Place(icon.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.one * heightDp * 0.42f);
            }
            return amount;
        }

        // Küçük renkli etiket (AKTİF, SEÇİLİ, KİLİTLİ...).
        public static TMP_Text Pill(Transform parent, string text, Color bg, Color ink, float sizeDp = 11f)
        {
            RectTransform root = Node("Pill", parent);
            Shape(root, Round, bg, 8f);
            HorizontalLayoutGroup row = Row(root, 0f, 8f, 3f, TextAnchor.MiddleCenter);
            row.childForceExpandHeight = true;
            Size(root, flexW: 0f, flexH: 0f);
            return Text(root, text, sizeDp, ink, Font.Body, TextAlignmentOptions.Center);
        }

        // İlerleme çubuğu; dönen dolgu SetBar ile ayarlanır.
        public static RectTransform Bar(Transform parent, float heightDp, Color track, Color fill)
        {
            RectTransform root = Node("Bar", parent);
            Shape(root, Round, track, heightDp * 0.5f);
            Size(root, h: heightDp);
            RectTransform f = Node("Fill", root);
            Shape(f, Round, fill, heightDp * 0.5f);
            f.anchorMin = Vector2.zero;
            f.anchorMax = new Vector2(0f, 1f);
            f.offsetMin = f.offsetMax = Vector2.zero;
            return f;
        }

        public static void SetBar(RectTransform fill, float t)
        {
            t = Mathf.Clamp01(t);
            fill.anchorMax = new Vector2(t, 1f);
            fill.gameObject.SetActive(t > 0.001f);
        }

        // Seviye çentikleri (Sv. 2/5 gibi).
        public static Image[] Pips(Transform parent, int count, float wDp = 14f, float hDp = 6f)
        {
            RectTransform root = Node("Pips", parent);
            Row(root, 3f);
            var pips = new Image[count];
            for (int i = 0; i < count; i++)
            {
                RectTransform p = Node("Pip", root);
                pips[i] = Shape(p, Round, Track, hDp * 0.5f);
                Size(p, wDp, hDp);
            }
            return pips;
        }

        public static void SetPips(Image[] pips, int filled, Color on)
        {
            for (int i = 0; i < pips.Length; i++) pips[i].color = i < filled ? on : Track;
        }

        // ---------------------------------------------------------------- kaydırma

        // area'yı kaplayan dikey kaydırma; içerik sütunu döner (boyu içerikten).
        public static RectTransform ScrollColumn(RectTransform area, float gap, float padX, float padTop, float padBottom, out ScrollRect scroll)
        {
            RectTransform viewport = Stretch("Viewport", area);
            Image hit = Solid(viewport, Color.clear);
            hit.raycastTarget = true; // aralardan da sürüklenebilsin
            viewport.gameObject.AddComponent<RectMask2D>();

            RectTransform content = Node("Content", viewport);
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.offsetMin = content.offsetMax = Vector2.zero;
            Column(content, gap, padX, padTop, padBottom);
            var fitter = content.gameObject.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            scroll = area.gameObject.AddComponent<MenuScroll>();
            scroll.viewport = viewport;
            scroll.content = content;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Elastic;
            scroll.scrollSensitivity = 40f;
            return content;
        }

        // Bölüm başlığı (SAVUNMA, NEREDEYSE AÇILDI...).
        public static TMP_Text Section(Transform parent, string text)
        {
            TMP_Text t = Text(parent, text, 13f, Faint, Font.Body);
            t.characterSpacing = 4f;
            t.margin = new Vector4(Dp(2f), Dp(8f), 0f, 0f);
            return t;
        }

        // ---------------------------------------------------------------- sekmeler

        // Kum zeminde yan yana sekmeler; seçili koyu zemin + hardal yazı.
        public class Tabs
        {
            private readonly Image[] _bg;
            private readonly TMP_Text[] _label;
            public int Selected { get; private set; }

            public Tabs(Transform parent, string[] names, Action<int> onSelect)
            {
                RectTransform root = Node("Tabs", parent);
                Shape(root, Round, Sand, 16f);
                HorizontalLayoutGroup row = Row(root, 4f, 4f, 4f);
                row.childForceExpandWidth = row.childForceExpandHeight = true;
                Size(root, h: 48f, flexH: 0f);
                _bg = new Image[names.Length];
                _label = new TMP_Text[names.Length];
                for (int i = 0; i < names.Length; i++)
                {
                    int index = i;
                    RectTransform tab = Node("Tab_" + i, root);
                    _bg[i] = Shape(tab, Round, Ink, 12f);
                    _bg[i].raycastTarget = true;
                    var b = tab.gameObject.AddComponent<UnityEngine.UI.Button>();
                    b.targetGraphic = _bg[i];
                    b.transition = Selectable.Transition.None;
                    b.onClick.AddListener(() => { Select(index); onSelect(index); });
                    _label[i] = Text(tab, names[i], 14f, Muted, Font.Body, TextAlignmentOptions.Center);
                    Stretch(_label[i].rectTransform);
                }
                Select(0);
            }

            public void Select(int index)
            {
                Selected = index;
                for (int i = 0; i < _bg.Length; i++)
                {
                    bool on = i == index;
                    _bg[i].color = on ? Ink : Color.clear;
                    _label[i].color = on ? Mustard : Muted;
                }
            }
        }
    }

    // Basınca küçülme (ölçek animasyonu, gerçek zaman: duraklatmada da çalışır).
    public class PressFeedback : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        private const float Pressed = 0.94f, Speed = 1.5f; // ölçek/sn: ~40 ms
        private float _target = 1f, _scale = 1f;

        public void OnPointerDown(PointerEventData _) { _target = Pressed; enabled = true; }
        public void OnPointerUp(PointerEventData _) { _target = 1f; enabled = true; }
        public void OnPointerExit(PointerEventData _) { _target = 1f; enabled = true; }

        private void OnDisable()
        {
            _target = _scale = 1f;
            transform.localScale = Vector3.one;
        }

        private void Update()
        {
            _scale = Mathf.MoveTowards(_scale, _target, Speed * Time.unscaledDeltaTime);
            transform.localScale = new Vector3(_scale, _scale, 1f);
            if (Mathf.Approximately(_scale, _target) && _target >= 1f) enabled = false;
        }
    }
}
