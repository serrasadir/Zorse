using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using BlobSurvivor.Core;
using BlobSurvivor.Data;
using BlobSurvivor.Systems;
using BlobSurvivor.Systems.Meta;
using static BlobSurvivor.UI.UiTheme;

namespace BlobSurvivor.UI
{
    // Oyun sonu ekranı (ölüm = GAME OVER, final boss yutuldu = KAZANDIN!), menü temasıyla: haritanın çizimi üstünde koyu
    // perde, konturlu başlık, karakter portresi, skor kartı (YENİ REKOR!, süre/rekor/seviye, kasaya giren coin),
    // NEREDEYSE AÇILDI kartı (en yakın 2 kilit), altta ANA MENÜ + TEKRAR OYNA. Düzen ilk gösterimde bir kez kurulur;
    // sahnedeki eski yazı ve Restart düğmesi gizlenir. Timescale 0: giriş ve sayaçlar ölçeksiz zamanla akar.
    public class GameOverScreen : MonoBehaviour
    {
        [SerializeField] private GameObject _panel;

        private const float IntroTime = 0.3f;
        private const float CountTime = 0.9f;
        private const float InputDelay = 0.4f; // sürüklerken ölünce parmağı kaldırmak düğmeye basmasın

        private bool _built;
        private CanvasGroup _group;
        private RectTransform _content;
        private TMP_Text _title, _titleDrop, _subtitle, _score, _time, _best, _level, _creditLine, _credit, _note, _unlockHead;
        private GameObject _record, _confetti, _unlockCard, _mapBanner;
        private TMP_Text _mapBannerText;
        private Image _portrait;
        private RectTransform _unlockList;
        private Button _menuButton, _replayButton;

        private CharacterData _character;
        private int _runLevel;
        private float _shownAt = -1f;
        private int _targetScore, _targetCredit;

        private void OnEnable()
        {
            GameEvents.OnGameOver += ShowGameOver;
            GameEvents.OnRunComplete += ShowRunComplete;
            GameEvents.OnCharacterSelected += OnRunStarted;
            GameEvents.OnLevelUp += OnLevelUp;
        }

        private void OnDisable()
        {
            GameEvents.OnGameOver -= ShowGameOver;
            GameEvents.OnRunComplete -= ShowRunComplete;
            GameEvents.OnCharacterSelected -= OnRunStarted;
            GameEvents.OnLevelUp -= OnLevelUp;
        }

        private void OnRunStarted(CharacterData c) { _character = c; _runLevel = 0; }
        private void OnLevelUp(int level) => _runLevel = level;
        private void ShowGameOver() => Show(false);
        private void ShowRunComplete(RunEndReason reason) => Show(true);

        private void Start()
        {
            if (_panel != null) _panel.SetActive(false);
        }

        private void Show(bool won)
        {
            if (_panel == null) return;
            Build();
            _panel.transform.SetAsLastSibling();
            _panel.SetActive(true);

            ScoreSystem score = FindAnyObjectByType<ScoreSystem>(); // run sonunda bir kez
            float t = GameManager.Instance != null ? GameManager.Instance.SurvivalTime : 0f;

            _title.text = _titleDrop.text = won ? "KAZANDIN!" : "GAME OVER";
            _title.color = won ? Mustard : Tomato;
            _subtitle.text = won ? MapTheme.Texts.WinLine : MapTheme.Texts.LoseLine;
            _confetti.SetActive(won);
            _portrait.sprite = _character != null ? _character.Icon : null;
            _portrait.enabled = _portrait.sprite != null;
            _portrait.color = won ? Color.white : new Color(0.82f, 0.8f, 0.86f, 1f);

            _time.text = $"{(int)t / 60}:{(int)t % 60:00}";
            _level.text = _runLevel.ToString();
            _targetScore = score != null ? score.CurrentScore : 0;
            int coins = score != null ? score.Coins : 0;
            _targetCredit = MetaProgression.CreditFor(coins, won);
            _best.text = score != null ? $"{Mathf.Max(score.HighScore, _targetScore):N0}" : "-";
            _record.SetActive(score != null && score.HasNewHighScore);
            _creditLine.text = $"Toplanan {coins:N0} · kasaya %{(won ? 100 : 50)}";
            _note.text = won ? "Kazandığın için coin'lerin hepsi kasaya girdi" : "Ölünce coin'in yarısı kasaya girer, kazanınca hepsi";
            int newMap = won ? MapSelection.UnlockedByWin() : -1;
            _mapBanner.SetActive(newMap >= 0);
            if (newMap >= 0) _mapBannerText.text = $"{MapSelection.Name(newMap)} açıldı · ana ekrandan seç";
            FillUnlocks();
            if (newMap >= 0) _unlockCard.SetActive(false); // yer açılsın: yeni harita daha önemli
            SetCounters(0f);

            SetButtonsInteractable(false);
            _shownAt = Time.unscaledTime;
            _group.alpha = 0f;
            _content.localScale = Vector3.one * 0.92f;
        }

        private void Update()
        {
            if (_shownAt < 0f || !_panel.activeSelf) return;
            float e = Time.unscaledTime - _shownAt;
            if (e >= InputDelay) SetButtonsInteractable(true);

            float intro = Mathf.Clamp01(e / IntroTime);
            _group.alpha = intro;
            float pop = 1f - (1f - intro) * (1f - intro);
            _content.localScale = Vector3.one * Mathf.Lerp(0.92f, 1f, pop);

            float count = Mathf.Clamp01((e - IntroTime) / CountTime);
            SetCounters(1f - (1f - count) * (1f - count));
            if (count >= 1f && e >= InputDelay) _shownAt = -1f;
        }

        private void SetButtonsInteractable(bool on)
        {
            if (_replayButton.interactable != on) _replayButton.interactable = on;
            if (_menuButton.interactable != on) _menuButton.interactable = on;
        }

        private void SetCounters(float k)
        {
            _score.text = $"{Mathf.RoundToInt(_targetScore * k):N0}";
            _credit.text = $"+{Mathf.RoundToInt(_targetCredit * k):N0}";
        }

        private void Restart()
        {
            _shownAt = -1f;
            _panel.SetActive(false);
            GameManager.Instance?.StartGame();
        }

        private void ReturnToMenu()
        {
            _shownAt = -1f;
            GameManager.Instance?.ReturnToMenuFromRunEnd();
            _panel.SetActive(false);
            LobbyPanel.ShowHome(); // Ana Menü = ana ekran
        }

        // ---------------------------------------------------------------- en yakın kilitler

        // Koşula en çok yaklaşılan 2 kilitli skill; ilerleme yoksa sıradaki kilidin koşulu (SIRADAKİ KİLİT).
        private void FillUnlocks()
        {
            for (int i = _unlockList.childCount - 1; i >= 0; i--)
            {
                GameObject old = _unlockList.GetChild(i).gameObject;
                old.SetActive(false);
                Destroy(old); // run sonunda, birkaç satır
            }
            MetaProgression meta = MetaProgression.Instance;
            var near = new List<(SkillUnlocks.Entry e, float r)>(4);
            SkillUnlocks.Entry first = default;
            bool any = false;
            if (meta != null)
                foreach (SkillUnlocks.Entry e in SkillUnlocks.Locked)
                {
                    if (meta.IsSkillUnlocked(e.Id)) continue;
                    if (!any) { first = e; any = true; }
                    if (e.Target <= 1) continue;
                    float r = Mathf.Clamp01((float)meta.GetStat(e.Stat) / e.Target);
                    if (r > 0f) near.Add((e, r));
                }
            _unlockCard.SetActive(any);
            if (!any) return;
            near.Sort((a, b) => b.r.CompareTo(a.r));
            if (near.Count == 0)
            {
                _unlockHead.text = "SIRADAKİ KİLİT";
                UnlockRow(first, -1f, "");
                return;
            }
            _unlockHead.text = "NEREDEYSE AÇILDI";
            for (int i = 0; i < near.Count && i < 2; i++)
                UnlockRow(near[i].e, near[i].r, SkillUnlocks.ProgressText(near[i].e, meta.GetStat(near[i].e.Stat)));
        }

        private void UnlockRow(SkillUnlocks.Entry e, float ratio, string progress)
        {
            RectTransform row = UiKit.Node(e.Id, _unlockList);
            UiKit.Column(row, 3f);
            RectTransform head = UiKit.Node("Head", row);
            UiKit.Row(head, 8f);
            TMP_Text name = UiKit.Text(head, SkillName(e.Id), 15f, Ink);
            UiKit.Size(name, flexW: 1f);
            if (progress.Length > 0) UiKit.Text(head, progress, 12f, GreenText, UiKit.Font.Body, TextAlignmentOptions.Right);
            UiKit.Text(row, e.Text, 12f, Muted, UiKit.Font.Regular, wrap: true);
            if (ratio >= 0f) UiKit.SetBar(UiKit.Bar(row, 8f, Track, Green), ratio);
        }

        private static string SkillName(string id)
        {
            UpgradeData u = UpgradeSystem.Instance != null ? UpgradeSystem.Instance.FindById(id) : null;
            return u != null ? u.DisplayName : id;
        }

        // ---------------------------------------------------------------- tek seferlik düzen

        private void Build()
        {
            if (_built) return;
            _built = true;

            // Panel kök Canvas'a taşınır, çentik ve alt şerit dahil tüm ekranı kaplar, en üstte çizilir.
            Canvas canvas = _panel.GetComponentInParent<Canvas>(true);
            var rect = (RectTransform)_panel.transform;
            if (canvas != null) rect.SetParent(canvas.rootCanvas.transform, false);
            UiKit.Stretch(rect);
            rect.localScale = Vector3.one;
            foreach (Transform child in _panel.transform) child.gameObject.SetActive(false); // eski yazılar + Restart

            Image dim = _panel.GetComponent<Image>();
            if (dim == null) dim = _panel.AddComponent<Image>();
            dim.sprite = null;
            dim.color = Ink;
            dim.raycastTarget = true; // arkadaki HUD'a dokunulmasın
            // Maketteki gibi haritanın çizimi + yarı saydam perde (kontur ve gölgeler koyu zeminde kaybolmasın).
            MenuBackdrop.Create(rect).Show(MapSelection.CurrentIndex);
            UiKit.Solid(UiKit.Stretch("Shade", rect), Hex(0x2A1B3D, 0.6f));
            _group = _panel.GetComponent<CanvasGroup>();
            if (_group == null) _group = _panel.AddComponent<CanvasGroup>();

            _confetti = UiKit.Stretch("Confetti", _panel.transform).gameObject;
            Confetti((RectTransform)_confetti.transform);

            RectTransform safe = UiKit.Stretch("Safe", _panel.transform);
            safe.gameObject.AddComponent<SafeAreaHandler>();
            RectTransform box = UiKit.Stretch("Fit", safe);
            box.gameObject.AddComponent<FitBox>();
            _content = UiKit.Node("Content", box);
            UiKit.Column(_content, 12f, 16f, 34f, 20f);

            // Başlık: konturlu, koyu kopya altta.
            RectTransform head = UiKit.Node("Head", _content);
            UiKit.Column(head, 6f);
            _title = UiKit.OutlinedTitle(head, "GAME OVER", 58f, Tomato, 6f);
            _titleDrop = _title.transform.parent.Find("Drop").GetComponent<TMP_Text>();
            _subtitle = UiKit.Text(head, "", 16f, Cream, UiKit.Font.Body, TextAlignmentOptions.Center, wrap: true);

            RectTransform portraitBox = UiKit.Node("Portrait", _content);
            UiKit.Size(portraitBox, h: 92f);
            RectTransform p = UiKit.Place(UiKit.Node("Image", portraitBox), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(92f, 92f));
            _portrait = UiKit.Shape(p, null, Color.white);
            _portrait.preserveAspect = true;

            BuildMapBanner();
            BuildScoreCard();
            BuildUnlockCard();
            UiKit.Spacer(_content);

            RectTransform buttons = UiKit.Node("Buttons", _content);
            HorizontalLayoutGroup row = UiKit.Row(buttons, 10f);
            row.childForceExpandHeight = true;
            UiKit.Size(buttons, h: 66f, flexH: 0f); // boşluğu Spacer alsın
            _menuButton = UiKit.LabelButton(buttons, "ANA MENÜ", 15f, Cream, Ink, ReturnToMenu, out _, 20f, 5f);
            _menuButton.name = "MenuButton";
            UiKit.Size(_menuButton, 120f);
            _replayButton = UiKit.LabelButton(buttons, "TEKRAR OYNA", 30f, Mustard, Ink, Restart, out _, 20f, 6f, UiKit.Font.Display);
            _replayButton.name = "ReplayButton";
            UiKit.Size(_replayButton, flexW: 1f);
        }

        // Kazanınca sıradaki harita ilk kez açıldıysa: YENİ HARİTA! bandı.
        private void BuildMapBanner()
        {
            RectTransform card = UiKit.Card(_content, Mustard, 18f, 3f, 5f, "MapBanner");
            _mapBanner = card.parent.gameObject;
            UiKit.Row(card, 10f, 12f, 8f);
            RectTransform badge = UiKit.Node("Badge", card);
            UiKit.Shape(badge, Circle, Ink);
            UiKit.Size(badge, 44f, 44f);
            UiKit.Place((RectTransform)UiKit.IconImage(badge, "Map", 24f, Mustard).transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(24f, 24f));
            RectTransform lines = UiKit.Node("Lines", card);
            UiKit.Column(lines, -2f, 0f, 0f, 0f, TextAnchor.MiddleLeft);
            UiKit.Size(lines, flexW: 1f);
            UiKit.Text(lines, "YENİ HARİTA!", 24f, Ink, UiKit.Font.Display);
            _mapBannerText = UiKit.Text(lines, "", 13f, Ink, UiKit.Font.Body);
        }

        private void BuildScoreCard()
        {
            RectTransform card = UiKit.Card(_content, Cream, 18f, 3f, 5f, "ScoreCard");
            UiKit.Column(card, 10f, 12f, 12f, 12f);

            // YENİ REKOR! köşede eğik etiket (düzen dışı).
            RectTransform record = UiKit.Node("Record", card.parent);
            record.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            UiKit.Place(record, new Vector2(1f, 1f), new Vector2(4f, 10f), new Vector2(112f, 30f));
            record.pivot = new Vector2(1f, 1f);
            record.localRotation = Quaternion.Euler(0f, 0f, -8f);
            UiKit.Shape(record, Round, Ink, 12f);
            RectTransform recordFace = UiKit.Stretch(UiKit.Node("Face", record), 3f, 5f, 3f, 3f);
            UiKit.Shape(recordFace, Round, Tomato, 10f);
            UiKit.Stretch(UiKit.Text(recordFace, "YENİ REKOR!", 13f, Color.white, UiKit.Font.Body, TextAlignmentOptions.Center).rectTransform);
            _record = record.gameObject;

            RectTransform scoreBox = UiKit.Node("Score", card);
            UiKit.Column(scoreBox, -4f);
            TMP_Text label = UiKit.Text(scoreBox, "SKOR", 12f, Muted, UiKit.Font.Body, TextAlignmentOptions.Center);
            label.characterSpacing = 6f;
            _score = UiKit.Text(scoreBox, "0", 42f, Ink, UiKit.Font.Display, TextAlignmentOptions.Center);

            RectTransform cells = UiKit.Node("Cells", card);
            UiKit.Row(cells, 6f).childForceExpandWidth = true;
            _time = Cell(cells, "SÜRE");
            _best = Cell(cells, "REKOR");
            _level = Cell(cells, "SEVİYE");

            RectTransform coin = UiKit.Node("Credit", card);
            UiKit.Shape(coin, Round, Ink, 14f);
            UiKit.Row(coin, 10f, 12f, 8f);
            UiKit.CoinImage(coin, 34f);
            RectTransform lines = UiKit.Node("Lines", coin);
            UiKit.Column(lines, -2f, 0f, 0f, 0f, TextAnchor.MiddleLeft);
            UiKit.Size(lines, flexW: 1f);
            _creditLine = UiKit.Text(lines, "", 12f, Lilac, UiKit.Font.Body);
            _credit = UiKit.Text(lines, "+0", 24f, Mustard, UiKit.Font.Display);

            _note = UiKit.Text(card, "", 11f, Muted, UiKit.Font.Body, TextAlignmentOptions.Center, wrap: true);
        }

        private static TMP_Text Cell(RectTransform parent, string label)
        {
            RectTransform box = UiKit.Node(label, parent);
            UiKit.Shape(box, Round, Paper, 12f);
            UiKit.Column(box, -2f, 4f, 6f, 6f, TextAnchor.MiddleCenter);
            UiKit.Size(box, flexW: 1f);
            UiKit.Text(box, label, 11f, Muted, UiKit.Font.Body, TextAlignmentOptions.Center);
            return UiKit.Text(box, "-", 20f, Ink, UiKit.Font.Display, TextAlignmentOptions.Center);
        }

        private void BuildUnlockCard()
        {
            RectTransform card = UiKit.Card(_content, Cream, 18f, 3f, 5f, "UnlockCard");
            _unlockCard = card.parent.gameObject;
            UiKit.Column(card, 10f, 12f, 12f, 12f);
            _unlockHead = UiKit.Text(card, "NEREDEYSE AÇILDI", 13f, Muted, UiKit.Font.Body);
            _unlockHead.characterSpacing = 4f;
            _unlockList = UiKit.Node("List", card);
            UiKit.Column(_unlockList, 10f);
        }

        // Kazanınca ekranın kenarlarında renkli konturlu küçük kareler (sabit, maketteki gibi).
        private static void Confetti(RectTransform root)
        {
            var pieces = new (float x, float y, int c, float r)[]
            {
                (0.10f, 0.89f, 0xFFC93C, 20f), (0.85f, 0.86f, 0xFF8FC0, 45f), (0.18f, 0.76f, 0x7FC8A0, 10f),
                (0.77f, 0.73f, 0xFFC93C, 60f), (0.05f, 0.64f, 0x8FB8FF, 30f), (0.90f, 0.61f, 0xFF5A3C, 15f),
            };
            foreach (var (x, y, c, r) in pieces)
            {
                RectTransform sq = UiKit.Node("Piece", root);
                sq.anchorMin = sq.anchorMax = new Vector2(x, y);
                sq.sizeDelta = Vector2.one * Dp(14f);
                sq.localRotation = Quaternion.Euler(0f, 0f, r);
                UiKit.Shape(sq, Round, Ink, 4f);
                UiKit.Shape(UiKit.Stretch(UiKit.Node("Fill", sq), 2f, 2f, 2f, 2f), Round, Hex(c), 3f);
            }
        }
    }
}
