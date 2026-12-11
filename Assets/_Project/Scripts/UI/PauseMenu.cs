using UnityEngine;
using UnityEngine.UI;
using TMPro;
using BlobSurvivor.Core;
using BlobSurvivor.Data;
using static BlobSurvivor.UI.UiTheme;

namespace BlobSurvivor.UI
{
    // Sağ üst köşede (skor/coin kutusunun sağında) duraklatma butonu (HUD stili) + menü temalı panel: MOLA başlığı, krem kartta
    // DEVAM, YENİDEN BAŞLA, ANA MENÜ ve AYARLAR. Run'ı bitiren iki düğme iki dokunuşla çalışır ("EMİN MİSİN?").
    // Bu obje hep aktif kalır; panel ve buton child'larıdır.
    // Panel OnGamePaused'da açılır: hem butonla hem uygulama arka plana atılınca (GameManager) gelir.
    // Buton sadece run sırasında görünür (lobi ve oyun sonu ekranlarında gizli).
    public class PauseMenu : MonoBehaviour
    {
        [SerializeField] private Button _pauseButton;
        [SerializeField] private GameObject _panel;

        private const float ConfirmTime = 2.5f;
        private Button _resume;
        private TMP_Text _restartLabel, _menuLabel;
        private Image _restartFace, _menuFace;
        private float _restartArmedUntil = -1f, _menuArmedUntil = -1f;

        private void Awake()
        {
            _pauseButton.onClick.AddListener(() => GameManager.Instance?.PauseGame());
            _panel.SetActive(false);
            _pauseButton.gameObject.SetActive(false);
            CoverFullScreen();
            PlacePauseButton();
            BuildPanel();
        }

        // Tuş sağ üst köşede, skor kutusuyla dikeyde ortalı (HUDController.LayoutHud ile aynı stil; kutu PauseReserve kadar solda).
        private static readonly Color PauseVisualColor = new Color(0.05f, 0.05f, 0.17f, 0.85f);
        private const float PauseHitSize = 120f, PauseVisualSize = 88f;

        private void PlacePauseButton()
        {
            // Kök sahnede elle kaydırılmıştı (0 genişlik, ekran dışı): buton koordinatları güvenli alana göre olsun.
            RectTransform root = (RectTransform)transform;
            root.anchorMin = Vector2.zero;
            root.anchorMax = Vector2.one;
            root.pivot = new Vector2(0.5f, 0.5f);
            root.offsetMin = Vector2.zero;
            root.offsetMax = Vector2.zero;

            // Dokunma alanı 120x120 (görünmez), görsel 88x88; sağ kenardan 24 içeride.
            RectTransform rect = _pauseButton.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(1f, 1f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = new Vector2(-24f - PauseVisualSize * 0.5f,
                -HUDController.ScorePanelTop - HUDController.ScorePanelHeight * 0.5f);
            rect.sizeDelta = new Vector2(PauseHitSize, PauseHitSize);

            Image hit = _pauseButton.targetGraphic as Image;
            if (hit == null) hit = _pauseButton.GetComponent<Image>();
            Sprite sprite = hit != null ? hit.sprite : null;
            Image.Type spriteType = hit != null ? hit.type : Image.Type.Simple;
            if (hit != null)
            {
                hit.color = new Color(1f, 1f, 1f, 0f); // görünmez ama ışın alır
                hit.raycastTarget = true;
            }

            var visualGo = new GameObject("Visual", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            visualGo.layer = _pauseButton.gameObject.layer;
            var visualRect = (RectTransform)visualGo.transform;
            visualRect.SetParent(rect, false);
            visualRect.SetAsFirstSibling();
            visualRect.anchorMin = visualRect.anchorMax = visualRect.pivot = new Vector2(0.5f, 0.5f);
            visualRect.anchoredPosition = Vector2.zero;
            visualRect.sizeDelta = new Vector2(PauseVisualSize, PauseVisualSize);
            // Koyu yuvarlak: daire sprite'ı, sahnedeki tuşun alfası (0.55 koyu zeminde kayboluyordu).
            Image visual = visualGo.GetComponent<Image>();
            Sprite circle = Resources.Load<Sprite>("UI/Shapes/UI_Circle");
            visual.sprite = circle != null ? circle : sprite;
            visual.type = circle != null ? Image.Type.Simple : spriteType;
            visual.preserveAspect = circle != null;
            visual.color = PauseVisualColor;
            visual.raycastTarget = false;
            _pauseButton.targetGraphic = visual; // basılı tonu görsele

            // Ton çarpanı görseli soluklaştırmasın (disabled dahil beyaz); önceki tween'den kalan renk sıfırlanır.
            ColorBlock colors = _pauseButton.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = Color.white;
            colors.selectedColor = Color.white;
            colors.pressedColor = new Color(0.8f, 0.8f, 0.9f, 1f);
            colors.disabledColor = Color.white;
            colors.colorMultiplier = 1f;
            _pauseButton.colors = colors;
            visual.canvasRenderer.SetColor(Color.white);

            TMP_Text label = _pauseButton.GetComponentInChildren<TMP_Text>(true);
            if (label != null)
            {
                RectTransform labelRect = label.rectTransform;
                labelRect.SetParent(visualRect, false);
                labelRect.anchorMin = Vector2.zero;
                labelRect.anchorMax = Vector2.one;
                labelRect.offsetMin = labelRect.offsetMax = Vector2.zero;
                labelRect.localScale = Vector3.one;
                label.text = "II";
                label.fontSize = 40f;
                label.enableAutoSizing = false;
                label.fontStyle = FontStyles.Bold;
                label.alignment = TextAlignmentOptions.Center;
                label.raycastTarget = false;
            }
        }

        // ---------------------------------------------------------------- panel (bir kez)

        private void BuildPanel()
        {
            foreach (Transform child in _panel.transform) child.gameObject.SetActive(false); // sahnedeki eski yazı/düğme
            Image dim = _panel.GetComponent<Image>();
            if (dim == null) dim = _panel.AddComponent<Image>();
            dim.sprite = null;
            dim.color = Hex(0x2A1B3D, 0.82f);
            dim.raycastTarget = true;

            RectTransform safe = UiKit.Stretch("Safe", _panel.transform);
            safe.gameObject.AddComponent<SafeAreaHandler>();
            RectTransform box = UiKit.Stretch("Fit", safe);
            box.gameObject.AddComponent<FitBox>();
            RectTransform content = UiKit.Node("Content", box);
            UiKit.Column(content, 18f, 28f, 0f, 0f, TextAnchor.MiddleCenter).childForceExpandWidth = true;

            UiKit.OutlinedTitle(content, "MOLA", 64f, Mustard, 7f);
            UiKit.Text(content, "Oyun durdu, kırıntılar bekliyor", 15f, Cream, UiKit.Font.Body, TextAlignmentOptions.Center);

            RectTransform card = UiKit.Card(content, Cream, 22f, 3f, 6f, "Card");
            UiKit.Column(card, 12f, 16f, 16f, 16f);
            _resume = UiKit.LabelButton(card, "DEVAM", 34f, Mustard, Ink, () => GameManager.Instance?.ResumeFromPause(), out _, 20f, 6f, UiKit.Font.Display);
            _resume.name = "ResumeButton";
            UiKit.Size(_resume, h: 78f);
            Button restart = UiKit.LabelButton(card, "YENİDEN BAŞLA", 17f, Cream, Ink, Restart, out _restartLabel, 18f, 5f);
            restart.name = "RestartButton";
            UiKit.Size(restart, h: 58f);
            _restartFace = _restartLabel.transform.parent.GetComponent<Image>();

            RectTransform row = UiKit.Node("Row", card);
            HorizontalLayoutGroup rowLayout = UiKit.Row(row, 10f);
            rowLayout.childForceExpandWidth = rowLayout.childForceExpandHeight = true;
            UiKit.Size(row, h: 58f);
            Button menu = UiKit.LabelButton(row, "ANA MENÜ", 15f, Cream, Ink, AskMenu, out _menuLabel, 18f, 5f);
            menu.name = "MenuButton";
            UiKit.Size(menu, flexW: 1f);
            _menuFace = _menuLabel.transform.parent.GetComponent<Image>();
            Button settings = UiKit.LabelButton(row, "AYARLAR", 15f, Cream, Ink, () => SettingsPanel.Open(this), out _, 18f, 5f);
            settings.name = "SettingsButton";
            UiKit.Size(settings, flexW: 1f);
        }

        // Run'ı bitiren düğmeler: ilk dokunuş sorar, ConfirmTime içinde ikincisi yapar.
        private void Restart()
        {
            if (Time.unscaledTime > _restartArmedUntil) { _restartArmedUntil = Time.unscaledTime + ConfirmTime; SetArmed(); return; }
            _restartArmedUntil = -1f;
            GameManager.Instance?.StartGame();
        }

        private void AskMenu()
        {
            if (Time.unscaledTime > _menuArmedUntil) { _menuArmedUntil = Time.unscaledTime + ConfirmTime; SetArmed(); return; }
            _menuArmedUntil = -1f;
            ReturnToMenu();
        }

        private void SetArmed()
        {
            bool r = Time.unscaledTime <= _restartArmedUntil, m = Time.unscaledTime <= _menuArmedUntil;
            _restartLabel.text = r ? "EMİN MİSİN? RUN SIFIRLANIR" : "YENİDEN BAŞLA";
            _restartFace.color = r ? Tomato : Cream;
            _restartLabel.color = r ? Color.white : Ink;
            _menuLabel.text = m ? "EMİN MİSİN?" : "ANA MENÜ";
            _menuFace.color = m ? Tomato : Cream;
            _menuLabel.color = m ? Color.white : Ink;
        }

        private void Update()
        {
            // Onay süresi dolunca düğmeler eski haline döner (sadece panel açıkken, onay beklerken).
            if (!_panel.activeSelf || (_restartArmedUntil < 0f && _menuArmedUntil < 0f)) return;
            bool expired = false;
            if (_restartArmedUntil >= 0f && Time.unscaledTime > _restartArmedUntil) { _restartArmedUntil = -1f; expired = true; }
            if (_menuArmedUntil >= 0f && Time.unscaledTime > _menuArmedUntil) { _menuArmedUntil = -1f; expired = true; }
            if (expired) SetArmed();
        }

        // Ana Menü = ana ekran (LobbyPanel). Run sıfırlanır.
        private void ReturnToMenu()
        {
            GameManager.Instance?.ReturnToMenu();
            HandleRunEnded();
            LobbyPanel.ShowHome();
        }

        // Panel SafeArea'nın içindeydi: çentik ve alt çubuk şeridi açık kalıyordu. Kök Canvas'a taşınıp tüm ekranı kaplar
        // (yazı/buton ortada, güvenli alanda kalır). En üstte çizilir.
        private void CoverFullScreen()
        {
            Canvas canvas = GetComponentInParent<Canvas>(true);
            if (canvas == null) return;
            RectTransform rect = _panel.GetComponent<RectTransform>();
            rect.SetParent(canvas.rootCanvas.transform, false);
            rect.SetAsLastSibling();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            rect.localScale = Vector3.one;
        }

        private void OnEnable()
        {
            GameEvents.OnGamePaused += ShowPanel;
            GameEvents.OnGameResumed += HidePanel;
            GameEvents.OnCharacterSelected += HandleRunStarted;
            GameEvents.OnGameOver += HandleRunEnded;
            GameEvents.OnRunComplete += HandleRunCompleted;
        }

        private void OnDisable()
        {
            GameEvents.OnGamePaused -= ShowPanel;
            GameEvents.OnGameResumed -= HidePanel;
            GameEvents.OnCharacterSelected -= HandleRunStarted;
            GameEvents.OnGameOver -= HandleRunEnded;
            GameEvents.OnRunComplete -= HandleRunCompleted;
        }

        private void ShowPanel()
        {
            _restartArmedUntil = _menuArmedUntil = -1f;
            SetArmed();
            _panel.SetActive(true);
            _pauseButton.gameObject.SetActive(false);
        }

        private void HidePanel()
        {
            _panel.SetActive(false);
            // Giriş ekranı da run sıfırlarken OnCharacterSelected atar: tuş sadece oyun sırasında görünsün.
            _pauseButton.gameObject.SetActive(GameManager.Instance == null || GameManager.Instance.IsPlaying);
        }

        private void HandleRunStarted(CharacterData _) => HidePanel();

        private void HandleRunEnded()
        {
            _panel.SetActive(false);
            _pauseButton.gameObject.SetActive(false);
        }

        private void HandleRunCompleted(RunEndReason _) => HandleRunEnded();
    }
}
