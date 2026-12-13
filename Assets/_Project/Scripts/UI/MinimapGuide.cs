using BlobSurvivor.Core;
using UnityEngine;
using UnityEngine.UI;

namespace BlobSurvivor.UI
{
    // Sol altta küçük harita: sahnenin önceden çekilmiş üstten görüntüsü (MapMinimap) + blob; bölgeli haritada (CastleMap)
    // kapılar (sıradaki zıplar) ve burç. Ayarlardan kapatılır (GameSettings.Minimap). Sahnede MapMinimap yoksa hiçbir şey
    // göstermez. HudFeedbackLayer kurar.
    public class MinimapGuide : MonoBehaviour
    {
        // Harita bu kutuya oranı korunarak sığar (1080 genişlik referansı): kare harita 340, dar ada en çok 600 boy.
        private const float MaxWidth = 340f, MaxHeight = 600f, MapMargin = 26f, MarkerSize = 16f, BlobMarkerSize = 22f;
        private const float MapInterval = 0.1f;
        private static readonly Color GateLocked = new Color(1f, 0.85f, 0.4f);
        private static readonly Color GateReady = new Color(0.45f, 1f, 0.4f);
        private static readonly Color KeepColor = new Color(0.95f, 0.3f, 0.25f);

        private RectTransform _layer, _frame, _map, _blobMarker;
        private Image[] _gateMarkers;
        private Rect _world;
        private bool _built;
        private float _mapTimer;

        internal void Init(RectTransform layer) => _layer = layer;

        private void OnEnable() => GameSettings.Changed += ApplySetting;
        private void OnDisable() => GameSettings.Changed -= ApplySetting;

        private void ApplySetting()
        {
            if (_frame != null) _frame.gameObject.SetActive(GameSettings.Minimap);
        }

        private void Build()
        {
            _built = true;
            MapMinimap source = MapMinimap.Instance;
            if (source == null) return;
            Texture2D tex = Resources.Load<Texture2D>(source.Resource);
            if (tex == null) return;
            _world = source.World;
            float scale = Mathf.Min(MaxWidth / _world.width, MaxHeight / _world.height);
            var size = new Vector2(_world.width * scale, _world.height * scale);

            var safeGo = new GameObject("GuideSafeArea", typeof(RectTransform));
            safeGo.layer = _layer.gameObject.layer;
            var safe = (RectTransform)safeGo.transform;
            safe.SetParent(_layer, false);
            HudFeedbackLayer.Stretch(safe);
            safeGo.AddComponent<SafeAreaHandler>();

            _frame = NewRect("Minimap", safe, size + new Vector2(10f, 10f));
            _frame.anchorMin = _frame.anchorMax = _frame.pivot = Vector2.zero;
            _frame.anchoredPosition = new Vector2(MapMargin, MapMargin);
            var bg = _frame.gameObject.AddComponent<Image>();
            bg.color = new Color(0.08f, 0.1f, 0.18f, 0.75f);
            bg.raycastTarget = false;

            _map = NewRect("Map", _frame, size);
            var raw = _map.gameObject.AddComponent<RawImage>();
            raw.texture = tex;
            raw.raycastTarget = false;
            raw.color = new Color(1f, 1f, 1f, 0.92f);

            if (CastleMap.Instance != null)
            {
                _gateMarkers = new Image[ZoneGate.All.Count];
                for (int i = 0; i < _gateMarkers.Length; i++)
                    _gateMarkers[i] = Marker("Gate" + i, MarkerSize, GateLocked);
                Marker("Keep", MarkerSize * 1.2f, KeepColor).rectTransform.anchoredPosition = WorldToMap(CastleMap.Instance.Keep);
            }
            _blobMarker = Marker("Blob", BlobMarkerSize, Color.white).rectTransform;
            ApplySetting();
        }

        private RectTransform NewRect(string name, Transform parent, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = _layer.gameObject.layer;
            var r = (RectTransform)go.transform;
            r.SetParent(parent, false);
            r.sizeDelta = size;
            return r;
        }

        private Image Marker(string name, float size, Color color)
        {
            RectTransform r = NewRect(name, _map, new Vector2(size, size));
            r.localRotation = Quaternion.Euler(0f, 0f, 45f); // elmas
            var img = r.gameObject.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
            var outline = r.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0f, 0f, 0f, 0.8f);
            outline.effectDistance = new Vector2(2f, -2f);
            return img;
        }

        private Vector2 WorldToMap(Vector3 p)
        {
            float u = Mathf.InverseLerp(_world.xMin, _world.xMax, p.x) - 0.5f;
            float v = Mathf.InverseLerp(_world.yMin, _world.yMax, p.z) - 0.5f;
            return new Vector2(u * _map.sizeDelta.x, v * _map.sizeDelta.y);
        }

        private void Update()
        {
            if (!_built) Build();
            if (_map == null || !GameSettings.Minimap) return;
            _mapTimer -= Time.unscaledDeltaTime;
            if (_mapTimer > 0f) return;
            _mapTimer = MapInterval;
            Vector3 blob = MapRegions.BlobPosition;
            _blobMarker.anchoredPosition = WorldToMap(blob);
            if (_gateMarkers == null) return;
            ZoneGate next = ZoneGate.NextFor(blob);
            for (int i = 0; i < _gateMarkers.Length && i < ZoneGate.All.Count; i++)
            {
                ZoneGate g = ZoneGate.All[i];
                if (g == null) continue;
                _gateMarkers[i].rectTransform.anchoredPosition = WorldToMap(g.Position);
                _gateMarkers[i].color = g.Ready ? GateReady : GateLocked;
                float pulse = g == next ? 1f + Mathf.PingPong(Time.unscaledTime * 2f, 0.4f) : 1f; // sıradaki kapı
                _gateMarkers[i].rectTransform.localScale = Vector3.one * pulse;
            }
        }
    }
}
