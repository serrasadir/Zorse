using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using BlobSurvivor.Core;
using BlobSurvivor.Data;
using BlobSurvivor.Systems;

namespace BlobSurvivor.UI
{
    // K19 slot şeridi (HUD ve kart ekranı ortak): 3 aktif (daire) + 3 pasif (yuvarlak kare), alım sırasıyla.
    // Menü temasıyla: renkli dolgu, koyu mor kontur + alt gölge, köşede koyu seviye rozeti (MAX hardal).
    // Slotlar Build'de bir kez kurulur; sonra yalnız metin/renk/SetActive. Kaynak UpgradeSystem'in sıralı listeleri.
    public class SkillSlotStrip : MonoBehaviour
    {
        private const int GroupSize = 3;
        private const float Gap = 14f, GroupGap = 24f, FrameWidth = 5f, DropShadow = 5f, PassiveRadius = 22f;
        private const float FadeTime = 0.3f, PunchTime = 0.22f, PunchScale = 1.15f;

        // Çerçeve alttaki dolu koyu şekil, dolgu üstte (içi boş halka tek Image ile çizilmiyor).
        private static readonly Color Ink = UiTheme.Ink;
        private static readonly Color ActiveColor = UiTheme.Hex(0xFF9A5A);
        private static readonly Color PassiveColor = UiTheme.Hex(0x8CCBE3);
        private static readonly Color EmptyFrame = UiTheme.Hex(0xFFF4DF, 0.6f);
        private static readonly Color EmptyFill = UiTheme.Hex(0x2A1B3D, 0.35f);

        private class Slot
        {
            public RectTransform Root, Content;
            public Image Shadow, Frame, Fill, Pill;
            public TMP_Text Abbr, Level;
            public CanvasGroup Group;
            public bool IsActive;
            public UpgradeData Data;
            public int ShownLevel = -1;
            public float AnimStart = -1f;
            public bool AnimIsFade;
        }

        private readonly Slot[] _slots = new Slot[GroupSize * 2];
        private bool _built, _dirty, _animating;

        public float Width { get; private set; }

        public static SkillSlotStrip Create(RectTransform parent, string name, float slotSize)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = parent.gameObject.layer;
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            var strip = go.AddComponent<SkillSlotStrip>();
            strip.Build(slotSize);
            return strip;
        }

        private void Build(float size)
        {
            var rect = (RectTransform)transform;
            Width = GroupSize * 2 * size + (GroupSize - 1) * 2 * Gap + GroupGap;
            rect.sizeDelta = new Vector2(Width, size);
            rect.localScale = Vector3.one;
            float passiveStart = GroupSize * (size + Gap) - Gap + GroupGap;
            for (int i = 0; i < _slots.Length; i++)
            {
                bool active = i < GroupSize;
                int k = active ? i : i - GroupSize;
                float x = (active ? 0f : passiveStart) + k * (size + Gap);
                _slots[i] = CreateSlot(rect, x, size, active);
            }
            _built = true;
            Refresh(null);
        }

        private static Slot CreateSlot(RectTransform parent, float x, float size, bool active)
        {
            Sprite shape = active ? UiTheme.Circle : UiTheme.Round;
            float radius = active ? -1f : PassiveRadius;
            var s = new Slot { IsActive = active };
            s.Root = NewRect("Slot", parent);
            s.Root.anchorMin = s.Root.anchorMax = new Vector2(0f, 0.5f);
            s.Root.pivot = new Vector2(0.5f, 0.5f);
            s.Root.anchoredPosition = new Vector2(x + size * 0.5f, 0f);
            s.Root.sizeDelta = new Vector2(size, size);

            RectTransform shadow = NewRect("Shadow", s.Root);
            Stretch(shadow, 0f);
            shadow.anchoredPosition = new Vector2(0f, -DropShadow);
            s.Shadow = AddImage(shadow, shape, radius);
            s.Shadow.color = Ink;
            s.Frame = AddImage(s.Root, shape, radius);
            s.Frame.color = Ink;
            RectTransform fill = NewRect("Fill", s.Root);
            Stretch(fill, FrameWidth);
            s.Fill = AddImage(fill, shape, radius - FrameWidth);

            s.Content = NewRect("Content", s.Root);
            Stretch(s.Content, 0f);
            s.Group = s.Content.gameObject.AddComponent<CanvasGroup>();
            s.Group.interactable = false;
            s.Group.blocksRaycasts = false;

            bool large = size >= 90f;
            RectTransform abbr = NewRect("Abbr", s.Content);
            Stretch(abbr, 0f);
            s.Abbr = AddText(abbr, large ? 40f : 32f, Ink, UiTheme.Display);

            float pillSize = size * 0.44f;
            RectTransform pill = NewRect("Pill", s.Content);
            pill.anchorMin = pill.anchorMax = pill.pivot = new Vector2(1f, 0f);
            pill.anchoredPosition = new Vector2(pillSize * 0.15f, -pillSize * 0.15f);
            pill.sizeDelta = new Vector2(pillSize, pillSize);
            s.Pill = AddImage(pill, UiTheme.Circle, -1f);
            RectTransform level = NewRect("Level", pill);
            Stretch(level, 0f);
            s.Level = AddText(level, large ? 30f : 24f, UiTheme.Mustard, UiTheme.Body);
            return s;
        }

        private void OnEnable()
        {
            GameEvents.OnUpgradeApplied += OnUpgradeApplied;
            GameEvents.OnCharacterSelected += OnCharacterSelected;
            Refresh(null);
        }

        private void OnDisable()
        {
            GameEvents.OnUpgradeApplied -= OnUpgradeApplied;
            GameEvents.OnCharacterSelected -= OnCharacterSelected;
            if (!_built) return;
            foreach (Slot s in _slots)
            {
                s.AnimStart = -1f;
                s.Root.localScale = Vector3.one;
                s.Group.alpha = 1f;
            }
            _animating = false;
        }

        private void OnUpgradeApplied(UpgradeData data, int level) => Refresh(data);

        // Dinleyici sırası belirsiz (UpgradeSystem'in sıfırlamasından önce çalışabilir): listeyi sonraki karede oku.
        private void OnCharacterSelected(CharacterData _) => _dirty = true;

        // Listeden yeniden kurar; changed verilirse o slot animasyonlu (yeni: fade, seviye: punch).
        public void Refresh(UpgradeData changed)
        {
            if (!_built) return;
            UpgradeSystem sys = UpgradeSystem.Instance;
            FillGroup(sys, sys != null ? sys.OwnedActives : null, 0, changed);
            FillGroup(sys, sys != null ? sys.OwnedPassives : null, GroupSize, changed);
        }

        private void FillGroup(UpgradeSystem sys, IReadOnlyList<UpgradeData> list, int offset, UpgradeData changed)
        {
            for (int k = 0; k < GroupSize; k++)
            {
                UpgradeData data = list != null && k < list.Count ? list[k] : null;
                int level = data != null && sys != null ? sys.GetLevel(data) : 0;
                Apply(_slots[offset + k], data, level, data != null && data == changed);
            }
        }

        private void Apply(Slot s, UpgradeData data, int level, bool animate)
        {
            if (s.Data == data && s.ShownLevel == level) return;
            bool wasEmpty = s.Data == null;
            s.Data = data;
            s.ShownLevel = level;
            Color kind = s.IsActive ? ActiveColor : PassiveColor;

            if (data == null)
            {
                s.Frame.color = EmptyFrame;
                s.Shadow.enabled = false;
                s.Fill.color = EmptyFill;
                s.Content.gameObject.SetActive(false);
                s.AnimStart = -1f;
                s.Root.localScale = Vector3.one;
                return;
            }

            bool max = level >= data.MaxLevel;
            s.Content.gameObject.SetActive(true);
            s.Fill.color = kind;
            s.Frame.color = Ink;
            s.Shadow.enabled = true;
            s.Abbr.SetText(data.Abbreviation);
            s.Level.SetText("{0}", level);
            s.Pill.color = max ? UiTheme.Mustard : Ink;
            s.Level.color = max ? Ink : UiTheme.Mustard;
            s.Group.alpha = 1f;
            if (!animate) return;
            s.AnimIsFade = wasEmpty;
            s.AnimStart = Time.unscaledTime;
            if (wasEmpty) s.Group.alpha = 0f;
            _animating = true;
        }

        private void Update()
        {
            if (_dirty) { _dirty = false; Refresh(null); }
            if (!_animating) return;
            bool any = false;
            float now = Time.unscaledTime;
            foreach (Slot s in _slots)
            {
                if (s.AnimStart < 0f) continue;
                float t = now - s.AnimStart;
                if (s.AnimIsFade)
                {
                    float k = Mathf.Clamp01(t / FadeTime);
                    s.Group.alpha = k;
                    if (k >= 1f) s.AnimStart = -1f; else any = true;
                }
                else
                {
                    float k = Mathf.Clamp01(t / PunchTime);
                    s.Root.localScale = Vector3.one * (1f + (PunchScale - 1f) * Mathf.Sin(k * Mathf.PI));
                    if (k >= 1f) { s.AnimStart = -1f; s.Root.localScale = Vector3.one; }
                    else any = true;
                }
            }
            _animating = any;
        }

        private static RectTransform NewRect(string name, RectTransform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = parent.gameObject.layer;
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            rect.localScale = Vector3.one;
            return rect;
        }

        private static void Stretch(RectTransform rect, float inset)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.offsetMin = new Vector2(inset, inset);
            rect.offsetMax = new Vector2(-inset, -inset);
        }

        // radius ≥ 0: Round sprite'ı 9-slice, köşe yarıçapı ref px; değilse düz (daire).
        private static Image AddImage(RectTransform rect, Sprite sprite, float radius)
        {
            var img = rect.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            bool sliced = radius >= 0f && sprite != null;
            img.type = sliced ? Image.Type.Sliced : Image.Type.Simple;
            if (sliced) img.pixelsPerUnitMultiplier = UiTheme.RoundCorner / Mathf.Max(radius, 1f);
            img.preserveAspect = !sliced;
            img.raycastTarget = false;
            return img;
        }

        private static TMP_Text AddText(RectTransform rect, float size, Color color, TMP_FontAsset font)
        {
            var t = rect.gameObject.AddComponent<TextMeshProUGUI>();
            if (font != null) t.font = font;
            t.fontSize = size;
            t.enableAutoSizing = false;
            t.fontStyle = FontStyles.Normal; // tema fontları zaten kalın kesim
            t.alignment = TextAlignmentOptions.Center;
            t.color = color;
            t.textWrappingMode = TextWrappingModes.NoWrap;
            t.overflowMode = TextOverflowModes.Overflow;
            t.raycastTarget = false;
            return t;
        }
    }
}
