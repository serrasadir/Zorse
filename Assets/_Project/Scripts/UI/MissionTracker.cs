using TMPro;
using UnityEngine;
using UnityEngine.UI;
using BlobSurvivor.Core;
using BlobSurvivor.Systems;

namespace BlobSurvivor.UI
{
    // Anlık görev HUD şeridi (slot şeridinin altı, sola yaslı): yarı saydam koyu zemin, hardal GÖREV etiketi,
    // "Polis indir 5/8 0:42" ve altında ince ilerleme çizgisi (sayaçsız görevde kalan süre) + "Sandığı kap" görevinde hedef oku.
    // Ok hedef ekrandaysa üstünde aşağı bakar, değilse ekran kenarında hedefi gösterir.
    // Metin sadece değer değişince yeniden yazılır.
    public class MissionTracker : MonoBehaviour
    {
        private const float StripTop = 414f, StripLeft = 24f; // ref px, HUD slot şeridinin altı (HUDController.StripTop + slot)
        private const float ArrowSize = 96f, EdgeInset = 90f, BobHeight = 14f, BobHz = 2.5f;
        private const float AboveTarget = 110f; // ekranda: hedefin bu kadar px üstü
        private const float ResultShow = 1.5f;

        private static readonly Color ArrowColor = new Color(0.45f, 0.9f, 1f);
        private static readonly Color StripColor = UiTheme.Hex(0x2A1B3D, 0.55f);
        private static readonly Color TrackColor = UiTheme.Hex(0xFFF4DF, 0.25f);
        private static readonly Color ProgressColor = UiTheme.Hex(0x7FE0A0);
        private static readonly Color FailColor = new Color(1f, 0.55f, 0.5f);
        private static readonly Color DoneColor = new Color(0.55f, 1f, 0.55f);
        private const string CountColor = "#FFC93C", TimeColor = "#FFF4DFB3";

        private GameObject _hud;
        private RectTransform _layer;
        private Canvas _canvas;
        private GameObject _strip;
        private TMP_Text _line;
        private RectTransform _bar;
        private RectTransform _arrow;
        private Camera _camera;

        private int _shownProgress = -1, _shownSeconds = -1, _shownMeters = -1;
        private MissionType _shownType;
        private MissionResult _shownResult;
        private bool _shownActive;

        internal void Init(GameObject hud, RectTransform layer)
        {
            _hud = hud;
            _layer = layer;
            _canvas = layer.GetComponentInParent<Canvas>().rootCanvas;

            var safeGo = new GameObject("MissionSafeArea", typeof(RectTransform));
            safeGo.layer = layer.gameObject.layer;
            var safe = (RectTransform)safeGo.transform;
            safe.SetParent(layer, false);
            HudFeedbackLayer.Stretch(safe);
            safeGo.AddComponent<SafeAreaHandler>();

            BuildStrip(safe);

            TMP_SpriteAsset glyphs = Resources.Load<TMP_SpriteAsset>("Sprite Assets/UI_Glyphs");
            var arrowGo = new GameObject("MissionArrow", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            arrowGo.layer = layer.gameObject.layer;
            _arrow = (RectTransform)arrowGo.transform;
            _arrow.SetParent(layer, false); // tüm ekran: kenara kadar gidebilsin
            _arrow.anchorMin = _arrow.anchorMax = _arrow.pivot = new Vector2(0.5f, 0.5f);
            _arrow.sizeDelta = new Vector2(ArrowSize, ArrowSize);
            var arrowText = arrowGo.GetComponent<TMP_Text>();
            arrowText.spriteAsset = glyphs;
            arrowText.text = "<sprite name=\"yukari\" tint=1>";
            arrowText.fontSize = ArrowSize;
            arrowText.alignment = TextAlignmentOptions.Center;
            arrowText.color = ArrowColor;
            arrowText.raycastTarget = false;

            SetVisible(false, false);
        }

        // Boy içerikten (layout grupları + ContentSizeFitter); metin değişince kendiliğinden yeniden ölçülür.
        private void BuildStrip(RectTransform parent)
        {
            RectTransform root = UiKit.Node("MissionStrip", parent);
            root.anchorMin = root.anchorMax = root.pivot = new Vector2(0f, 1f);
            root.anchoredPosition = new Vector2(StripLeft, -StripTop);
            UiKit.Shape(root, UiTheme.Round, StripColor, 10f);
            VerticalLayoutGroup column = UiKit.Column(root, 4f, 9f, 5f, 6f, TextAnchor.UpperLeft);
            var fitter = root.gameObject.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            RectTransform row = UiKit.Node("Row", root);
            UiKit.Row(row, 6f);
            UiKit.Pill(row, "GÖREV", UiTheme.Mustard, UiTheme.Ink, 9f).characterSpacing = 4f;
            _line = UiKit.Text(row, "", 12f, UiTheme.Cream, UiKit.Font.Body, name: "MissionLine");
            _line.richText = true;

            _bar = UiKit.Bar(root, 3f, TrackColor, ProgressColor);
            _strip = root.gameObject;
        }

        private void SetVisible(bool line, bool arrow)
        {
            if (_strip.activeSelf != line) _strip.SetActive(line);
            if (_arrow.gameObject.activeSelf != arrow) _arrow.gameObject.SetActive(arrow);
        }

        private void LateUpdate()
        {
            MissionSystem m = MissionSystem.Instance;
            bool hudOn = _hud != null && _hud.activeInHierarchy;
            if (m == null || !hudOn) { SetVisible(false, false); return; }

            bool showResult = !m.Active && m.LastResult != MissionResult.None
                && Time.unscaledTime - m.LastResultTime < ResultShow;
            if (!m.Active && !showResult) { SetVisible(false, false); _shownActive = false; return; }

            UpdateLine(m, showResult);
            bool arrow = m.Active && m.Type == MissionType.GrabChest;
            SetVisible(true, arrow);
            if (arrow) UpdateArrow(m.TargetPoint);
        }

        private void UpdateLine(MissionSystem m, bool showResult)
        {
            if (showResult)
            {
                if (_shownActive || _shownResult != m.LastResult)
                {
                    bool done = m.LastResult == MissionResult.Completed;
                    SetText(done ? "Görev tamam!" : "Süre doldu", done ? DoneColor : FailColor, -1f);
                    _shownResult = m.LastResult;
                    _shownActive = false;
                }
                return;
            }

            int seconds = Mathf.Max(0, Mathf.CeilToInt(m.TimeLeft));
            int meters = m.Type == MissionType.GrabChest ? Mathf.RoundToInt(m.DistanceToTarget) : 0;
            if (_shownActive && _shownType == m.Type && _shownProgress == m.Progress
                && _shownSeconds == seconds && _shownMeters == meters) return;

            _shownActive = true;
            _shownResult = MissionResult.None;
            _shownType = m.Type;
            _shownProgress = m.Progress;
            _shownSeconds = seconds;
            _shownMeters = meters;

            string detail = m.Target > 0 ? $" <color={CountColor}>{m.Progress}/{m.Target}</color>"
                : m.Type == MissionType.GrabChest ? $" <color={CountColor}>{meters} m</color>" : "";
            float progress = m.Target > 0 ? (float)m.Progress / m.Target : m.Duration > 0f ? m.TimeLeft / m.Duration : 0f;
            SetText($"{m.Label}{detail} <color={TimeColor}>{seconds / 60}:{seconds % 60:00}</color>", UiTheme.Cream, progress);
        }

        // progress < 0: sonuç satırı, ilerleme çizgisi gizli.
        private void SetText(string text, Color color, float progress)
        {
            _line.text = text;
            _line.color = color;
            bool bar = progress >= 0f;
            GameObject track = _bar.parent.gameObject;
            if (track.activeSelf != bar) track.SetActive(bar);
            if (bar) UiKit.SetBar(_bar, progress);
        }

        private void UpdateArrow(Vector3 world)
        {
            if (_camera == null) _camera = Camera.main;
            if (_camera == null) return;

            Camera uiCam = _canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : _canvas.worldCamera;
            Vector3 sp = _camera.WorldToScreenPoint(world);
            bool behind = sp.z < 0f;
            if (behind) sp = -sp; // kameranın arkası: yön ters döner
            Vector2 screen = new Vector2(Screen.width, Screen.height);
            Vector2 p = new Vector2(sp.x, sp.y);
            float scale = _canvas.scaleFactor > 0f ? _canvas.scaleFactor : 1f;
            float inset = EdgeInset * scale;
            bool onScreen = !behind && p.x > inset && p.x < screen.x - inset && p.y > inset && p.y < screen.y - inset;

            float bob = Mathf.Sin(Time.unscaledTime * BobHz * Mathf.PI * 2f) * BobHeight * scale;
            float angle;
            if (onScreen)
            {
                p.y += AboveTarget * scale + bob;
                angle = 180f; // aşağı bakar
            }
            else
            {
                Vector2 center = screen * 0.5f;
                Vector2 dir = p - center;
                if (dir.sqrMagnitude < 0.01f) dir = Vector2.up;
                Vector2 half = center - new Vector2(inset, inset);
                float t = Mathf.Min(half.x / Mathf.Max(0.001f, Mathf.Abs(dir.x)), half.y / Mathf.Max(0.001f, Mathf.Abs(dir.y)));
                p = center + dir * t - dir.normalized * bob;
                angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg - 90f; // ok glifi yukarı bakar
            }

            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(_layer, p, uiCam, out Vector2 local))
                _arrow.anchoredPosition = local;
            _arrow.localRotation = Quaternion.Euler(0f, 0f, angle);
        }
    }
}
