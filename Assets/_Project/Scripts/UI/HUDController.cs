using UnityEngine;
using UnityEngine.UI;
using TMPro;
using BlobSurvivor.Core;
using BlobSurvivor.Data;
using BlobSurvivor.Systems;

namespace BlobSurvivor.UI
{
    public class HUDController : MonoBehaviour
    {
        [Header("Health")]
        [SerializeField] private Slider _healthBar;

        [Header("Boss Health (B18)")]
        [SerializeField] private GameObject _bossHealthContainer;
        [SerializeField] private Slider _bossHealthBar;

        [Header("Score & Timer")]
        [SerializeField] private TMP_Text _scoreText;
        [SerializeField] private TMP_Text _coinText;
        [SerializeField] private TMP_Text _timerText;
        [SerializeField] private TMP_Text _tierText;

        [Header("XP")]
        [SerializeField] private Slider _xpBar;
        [SerializeField] private TMP_Text _levelText;

        // Eski rozet kabı sahnede duruyor; rozetler kaldırıldı, kap gizlenir.
        [SerializeField] private Transform _skillBadgeContainer;
        // 2026-09-06 (Serra): timer sadece görüntülenen saniye değeri değişince string oluştursun diye
        // (CLAUDE.md: "her frame string allocation... sadece değer değişince güncelle").
        private int _lastDisplayedSeconds = -1;
        // 2026-09-06 (Serra): OnXPChanged her yemede ateşleniyor (mass=XP) — FindAnyObjectByType'ı bu
        // sıklıkta çağırmak CLAUDE.md'nin kendi kuralına aykırıydı (Temmuz 2026'daki bir kod incelemesinde
        // de flag'lenip hiç düzeltilmemişti). OnCharacterSelected'da (run başına bir kere) cache'leniyor.
        private Entities.Blob.BlobGrowth _blobGrowth;

        private static readonly Color ShieldFillColor = new Color(0.55f, 0.82f, 1f, 1f); // geçici kalkan uzantısı
        private Entities.Blob.BlobHealth _blobHealth;

        // Yerleşim (hud.md §3.1, safe area üstünden ref px): A boss adı + barı, B süre/skor, C can/kalkan/XP, D slot şeridi.
        private const float BossNameHeight = 50f, BossBarTop = 54f, BossBarHeight = 32f, BossNameSize = 40f;
        // Boss barı da temada (kontur, domates dolgu); vurulunca giden can krem iz olarak kısa bekleyip erir.
        private static readonly Color BossFill = UiTheme.Tomato;
        private const float TrailDelay = 0.35f, TrailSpeed = 0.8f; // iz: bekleme (sn), erime (bar boyu / sn)
        // Barlar menü temasıyla ince: koyu mor kontur (BarBorder), yuvarlak uçlar.
        private const float HealthLeft = 84f;   // solda kalp / düşük can işaretine (48 + 12) yer
        private const float HealthTop = 224f, HealthHeight = 34f;
        private const float BarBorder = 6f, HpTextGap = 12f, HpTextSize = 30f;
        // XP barı sabit boy (yan ekranda uzamaz). Solunda "Sv. N" etiketi, hemen sağında tier adı.
        private const float LevelChipWidth = 116f, LevelChipHeight = 40f, LevelTextSize = 30f, ChipGap = 14f;
        private const float XpTop = 276f, XpHeight = 26f, XpLeft = 24f + LevelChipWidth + ChipGap, XpWidth = 1080f - XpLeft - 260f;
        private const float TierTextWidth = 220f, TierTextSize = 28f;
        private const float StripTop = 324f, StripSlot = 72f;
        private const float PanelRadius = 18f; // süre / skor kutularının köşesi
        private static readonly Color HealthFill = UiTheme.Hex(0x3DBE5A);

        private void Awake()
        {
            LayoutHud();
            LayoutBars();
            CreateBonusShield();
            CreateBossName();
            CreateSlotStrip();
            if (_bossHealthContainer != null)
                _bossHealthContainer.SetActive(false);
        }

        private void OnEnable()
        {
            GameEvents.OnHealthChanged += OnHealthChanged;
            GameEvents.OnScoreChanged += OnScoreChanged;
            GameEvents.OnCoinsChanged += OnCoinsChanged;
            GameEvents.OnSurvivalTimeUpdated += OnSurvivalTimeUpdated;
            GameEvents.OnBlobTierChanged += OnTierChanged;
            GameEvents.OnXPChanged += OnXPChanged;
            GameEvents.OnLevelUp += OnLevelUp;
            GameEvents.OnCharacterSelected += OnCharacterSelected;
            GameEvents.OnBossHealthChanged += OnBossHealthChanged;
            GameEvents.OnBossSpawned += OnBossSpawned;
            GameEvents.OnUpgradeApplied += OnUpgradeApplied;
        }

        private void OnDisable()
        {
            GameEvents.OnHealthChanged -= OnHealthChanged;
            GameEvents.OnScoreChanged -= OnScoreChanged;
            GameEvents.OnCoinsChanged -= OnCoinsChanged;
            GameEvents.OnSurvivalTimeUpdated -= OnSurvivalTimeUpdated;
            GameEvents.OnBlobTierChanged -= OnTierChanged;
            GameEvents.OnXPChanged -= OnXPChanged;
            GameEvents.OnLevelUp -= OnLevelUp;
            GameEvents.OnCharacterSelected -= OnCharacterSelected;
            GameEvents.OnBossHealthChanged -= OnBossHealthChanged;
            GameEvents.OnBossSpawned -= OnBossSpawned;
            GameEvents.OnUpgradeApplied -= OnUpgradeApplied;
        }

        // --- Evrim yazısı: "★ KARA DELİK" ekranın üst ortasında belirir (pop), durur, söner. Ölçeksiz zaman. ---
        private static readonly Color EvolutionGold = new Color(1f, 0.82f, 0.25f, 1f);
        private static readonly Color EvolutionShadow = new Color(0.12f, 0.02f, 0.2f, 0.9f);
        private const float BannerPop = 0.22f, BannerHold = 1.6f, BannerFade = 0.5f;
        private RectTransform _banner;
        private TMP_Text _bannerText, _bannerShadow;
        private float _bannerTime = -1f;

        private void OnUpgradeApplied(UpgradeData data, int level)
        {
            if (data == null || !data.IsEvolution) return;
            if (_banner == null) CreateBanner();
            if (_banner == null) return;
            string text = UiGlyphs.Star + " " + data.DisplayName.ToUpper(new System.Globalization.CultureInfo("tr-TR"));
            _bannerText.text = text;
            _bannerShadow.text = text;
            _banner.gameObject.SetActive(true);
            _bannerTime = 0f;
        }

        private void CreateBanner()
        {
            RectTransform root = CreateLayoutRoot();
            if (root == null) return;
            var go = new GameObject("EvolutionBanner", typeof(RectTransform));
            go.layer = gameObject.layer;
            _banner = (RectTransform)go.transform;
            _banner.SetParent(root, false);
            _banner.anchorMin = _banner.anchorMax = new Vector2(0.5f, 0.72f);
            _banner.sizeDelta = new Vector2(1000f, 140f);
            _bannerShadow = CreateText("Shadow", _banner, "");
            _bannerText = CreateText("Text", _banner, "");
            UiGlyphs.Apply(_bannerShadow);
            UiGlyphs.Apply(_bannerText);
            PlaceText(_bannerShadow, _banner, Vector2.zero, Vector2.one, new Vector2(0f, -6f), new Vector2(0f, -6f), 92f, TextAlignmentOptions.Center, EvolutionShadow);
            PlaceText(_bannerText, _banner, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, 92f, TextAlignmentOptions.Center, EvolutionGold);
            go.SetActive(false);
        }

        private void Update()
        {
            UpdateHealthWidth();
            UpdateBonusShield();
            UpdateBossTrail();
            if (_bannerTime < 0f || _banner == null) return;
            _bannerTime += Time.unscaledDeltaTime;
            float t = _bannerTime;
            float scale = t < BannerPop ? Mathf.Lerp(1.6f, 1f, t / BannerPop) : 1f;
            float alpha = t < BannerPop + BannerHold ? 1f : 1f - (t - BannerPop - BannerHold) / BannerFade;
            if (alpha <= 0f)
            {
                _bannerTime = -1f;
                _banner.gameObject.SetActive(false);
                return;
            }
            _banner.localScale = Vector3.one * scale;
            _bannerText.alpha = alpha;
            _bannerShadow.alpha = alpha * EvolutionShadow.a;
        }

        // --- Barlar: sahnedeki konum/boy yerine üst bloğa taşınır (bir kez). ---
        private void LayoutBars()
        {
            RectTransform layout = CreateLayoutRoot();
            if (layout == null) return;

            if (_healthBar != null)
            {
                _healthRect = (RectTransform)_healthBar.transform;
                _healthRect.SetParent(layout, false);
                _healthRect.anchorMin = _healthRect.anchorMax = _healthRect.pivot = new Vector2(0f, 1f); // sol kenar sabit, sağa uzar
                _healthRect.anchoredPosition = new Vector2(HealthLeft, -HealthTop);
                _healthRect.sizeDelta = new Vector2(HealthBaseWidth, HealthHeight);
                _healthRect.localScale = Vector3.one;
                _healthWidthTarget = HealthBaseWidth;
                NormalizeSlider(_healthBar);
                StyleBar(_healthBar, HealthFill, HealthHeight * 0.5f);
                CreateHeart();
                CreateHpText();
            }

            if (_xpBar != null)
            {
                var xp = (RectTransform)_xpBar.transform;
                xp.SetParent(layout, false);
                xp.anchorMin = xp.anchorMax = xp.pivot = new Vector2(0f, 1f);
                xp.anchoredPosition = new Vector2(XpLeft, -XpTop);
                xp.sizeDelta = new Vector2(XpWidth, XpHeight);
                xp.localScale = Vector3.one;
                NormalizeSlider(_xpBar);
                StyleBar(_xpBar, UiTheme.Mustard, XpHeight * 0.5f);
            }

            RectTransform boss = _bossHealthContainer != null ? _bossHealthContainer.transform as RectTransform
                : _bossHealthBar != null ? (RectTransform)_bossHealthBar.transform : null;
            if (boss != null)
            {
                boss.SetParent(layout, false);
                boss.anchorMin = new Vector2(0f, 1f);
                boss.anchorMax = new Vector2(1f, 1f);
                boss.pivot = new Vector2(0.5f, 1f);
                boss.offsetMin = new Vector2(Edge, -(BossBarTop + BossBarHeight));
                boss.offsetMax = new Vector2(-Edge, -BossBarTop);
                boss.localScale = Vector3.one;
            }
            if (_bossHealthBar != null)
            {
                NormalizeSlider(_bossHealthBar);
                StyleBar(_bossHealthBar, BossFill, BossBarHeight * 0.5f);
                CreateBossTrail();
            }
        }

        // Dolgunun arkasında, aynı alanda krem iz (boyu Update'te can oranına iner).
        private RectTransform _bossTrail;
        private float _bossRatio = 1f, _trailRatio = 1f, _trailWait;

        private void CreateBossTrail()
        {
            RectTransform fill = _bossHealthBar.fillRect;
            if (fill == null || fill.parent == null) return;
            var go = new GameObject("Trail", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.layer = fill.gameObject.layer;
            _bossTrail = (RectTransform)go.transform;
            _bossTrail.SetParent(fill.parent, false);
            _bossTrail.SetSiblingIndex(fill.GetSiblingIndex()); // dolgunun arkası
            _bossTrail.anchorMin = Vector2.zero;
            _bossTrail.anchorMax = Vector2.one;
            _bossTrail.offsetMin = fill.offsetMin;
            _bossTrail.offsetMax = fill.offsetMax;
            Image image = go.GetComponent<Image>();
            image.raycastTarget = false;
            Rounded(image, UiTheme.Cream, BossBarHeight * 0.5f - BarBorder);
        }

        private void UpdateBossTrail()
        {
            if (_bossTrail == null || _trailRatio <= _bossRatio) return;
            if (_trailWait > 0f) { _trailWait -= Time.deltaTime; return; }
            _trailRatio = Mathf.Max(_bossRatio, _trailRatio - TrailSpeed * Time.deltaTime);
            _bossTrail.anchorMax = new Vector2(_trailRatio, 1f);
        }

        // Can barının solunda kalp (barın ne olduğu bir bakışta anlaşılsın). Barın ilk çocuğu: düşük can "!" rozeti
        // (EdgeWarning, aynı yerde) üstüne çizilir.
        private void CreateHeart()
        {
            Sprite heart = UiTheme.Icon("HeartFill");
            if (heart == null) return;
            // Koyu mor kalp (kontur) + üstünde biraz küçük domates kalp.
            RectTransform back = HeartImage("Heart", _healthRect, heart, UiTheme.Ink, 48f);
            back.SetAsFirstSibling();
            back.anchorMin = back.anchorMax = new Vector2(0f, 0.5f);
            back.pivot = new Vector2(1f, 0.5f);
            back.anchoredPosition = new Vector2(-12f, 0f);
            RectTransform front = HeartImage("Fill", back, heart, UiTheme.Tomato, 34f);
            front.anchorMin = front.anchorMax = front.pivot = new Vector2(0.5f, 0.5f);
            front.anchoredPosition = new Vector2(0f, 2f);
        }

        private RectTransform HeartImage(string name, Transform parent, Sprite sprite, Color color, float size)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.layer = gameObject.layer;
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            rect.sizeDelta = new Vector2(size, size);
            var image = go.GetComponent<Image>();
            image.sprite = sprite;
            image.preserveAspect = true;
            image.color = color;
            image.raycastTarget = false;
            return rect;
        }

        // Varsayılan Slider'da zemin/dolgu barın orta yarısını kaplıyor, dolgu tutamak payı bırakıyor: bar tam boyu kullansın.
        private static void NormalizeSlider(Slider slider)
        {
            slider.transition = Selectable.Transition.None;
            slider.interactable = false;
            if (slider.handleRect != null && slider.handleRect.parent != null && slider.handleRect.parent != slider.transform)
                slider.handleRect.parent.gameObject.SetActive(false);
            Transform background = slider.transform.Find("Background");
            if (background != null) StretchFull((RectTransform)background);
            RectTransform fill = slider.fillRect;
            if (fill != null)
            {
                if (fill.parent != slider.transform) StretchFull((RectTransform)fill.parent);
                fill.offsetMin = fill.offsetMax = Vector2.zero;
            }
            foreach (Graphic g in slider.GetComponentsInChildren<Graphic>(true))
                g.raycastTarget = false;
        }

        private static void StretchFull(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        // Tema barı: zemin koyu mor kontur, içinde koyu iz; dolgu konturun içinde, yuvarlak uçlu.
        private static void StyleBar(Slider slider, Color fill, float radius)
        {
            Transform background = slider.transform.Find("Background");
            if (background != null && background.Find("Track") == null)
            {
                Rounded(background.GetComponent<Image>(), UiTheme.Ink, radius);
                var track = new GameObject("Track", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                track.layer = slider.gameObject.layer;
                var rect = (RectTransform)track.transform;
                rect.SetParent(background, false);
                StretchFull(rect);
                rect.offsetMin = new Vector2(BarBorder, BarBorder);
                rect.offsetMax = new Vector2(-BarBorder, -BarBorder);
                Image trackImage = track.GetComponent<Image>();
                trackImage.raycastTarget = false;
                Rounded(trackImage, UiTheme.Muted, radius - BarBorder);
            }
            RectTransform fillRect = slider.fillRect;
            if (fillRect == null) return;
            RectTransform inset = fillRect.parent != slider.transform ? (RectTransform)fillRect.parent : fillRect;
            inset.offsetMin = new Vector2(BarBorder, BarBorder);
            inset.offsetMax = new Vector2(-BarBorder, -BarBorder);
            Rounded(fillRect.GetComponent<Image>(), fill, radius - BarBorder);
        }

        // Round sprite'ı (9-slice, köşe 32 px) verilen ref px köşe yarıçapıyla.
        private static void Rounded(Image image, Color color, float radius)
        {
            if (image == null) return;
            image.color = color;
            Sprite round = UiTheme.Round;
            if (round == null) return;
            image.sprite = round;
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = UiTheme.RoundCorner / Mathf.Max(radius, 1f);
        }

        // Konturlu tema yazısı (Nunito/Baloo). Kontur materyal örneği açar: kurulumda bir kez.
        private static void ThemeText(TMP_Text text, TMP_FontAsset font, float size, Color color, bool outline)
        {
            if (text == null) return;
            if (font != null) text.font = font;
            text.fontSize = size;
            text.fontStyle = FontStyles.Normal; // tema fontları zaten kalın kesim
            text.color = color;
            if (outline)
            {
                text.outlineWidth = 0.22f;
                text.outlineColor = UiTheme.Ink;
            }
        }

        // Can sayısı barın sağında ("86/120"); kalkan uzantısı varsa onun sağında.
        private TMP_Text _hpText;
        private int _shownHp = -1, _shownMaxHp = -1;

        private void CreateHpText()
        {
            _hpText = CreateText("HpText", _healthRect, "");
            PlaceText(_hpText, _healthRect, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), Vector2.zero, Vector2.zero, HpTextSize,
                TextAlignmentOptions.Left, UiTheme.Cream);
            RectTransform rect = _hpText.rectTransform;
            rect.pivot = new Vector2(0f, 0.5f);
            rect.sizeDelta = new Vector2(200f, HealthHeight + 10f);
            rect.anchoredPosition = new Vector2(HpTextGap, 0f);
            ThemeText(_hpText, UiTheme.Body, HpTextSize, UiTheme.Cream, true);
        }

        // Geçici kalkan (görev ödülü, Geri Dönüşüm): can barının sağ ucunda, can ölçeğinde mavi uzantı.
        // Olayı yok; değer değişince boyu yeniden hesaplanır (float karşılaştırması, ucuz).
        private RectTransform _bonusShield;
        private float _shownBonus = -1f, _shownBonusPx = -1f;

        private void CreateBonusShield()
        {
            if (_healthRect == null) return;
            var go = new GameObject("BonusShield", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.layer = gameObject.layer;
            _bonusShield = (RectTransform)go.transform;
            _bonusShield.SetParent(_healthRect, false);
            _bonusShield.anchorMin = new Vector2(1f, 0f);
            _bonusShield.anchorMax = new Vector2(1f, 1f);
            _bonusShield.pivot = new Vector2(0f, 0.5f);
            _bonusShield.anchoredPosition = new Vector2(4f, 0f);
            _bonusShield.sizeDelta = Vector2.zero;
            Image image = go.GetComponent<Image>();
            Rounded(image, ShieldFillColor, HealthHeight * 0.5f);
            image.raycastTarget = false;
            go.SetActive(false);
        }

        private void UpdateBonusShield()
        {
            if (_bonusShield == null || _blobHealth == null) return;
            float bonus = _blobHealth.BonusShield;
            float pxPerHp = _healthRect.sizeDelta.x / Mathf.Max(1f, _blobHealth.MaxHealth);
            float px = Mathf.Round(bonus * pxPerHp);
            if (Mathf.Approximately(bonus, _shownBonus) && Mathf.Approximately(px, _shownBonusPx)) return;
            _shownBonus = bonus;
            _shownBonusPx = px;
            bool show = bonus > 0.01f;
            if (_bonusShield.gameObject.activeSelf != show) _bonusShield.gameObject.SetActive(show);
            float shieldWidth = Mathf.Max(6f, px);
            if (show) _bonusShield.sizeDelta = new Vector2(shieldWidth, 0f);
            if (_hpText != null) _hpText.rectTransform.anchoredPosition = new Vector2(HpTextGap + (show ? shieldWidth + 4f : 0f), 0f);
        }

        // --- Boss: ad bar üstünde (A bölgesi); boss varken haber bandı gizlenir (bar onun yerini alır). ---
        private TMP_Text _bossName;
        private Transform _ticker;

        private void CreateBossName()
        {
            RectTransform layout = CreateLayoutRoot();
            if (layout == null) return;
            _bossName = CreateText("BossName", layout, "");
            PlaceText(_bossName, layout, new Vector2(0f, 1f), Vector2.one, new Vector2(Edge, -BossNameHeight), new Vector2(-Edge, 0f), BossNameSize,
                TextAlignmentOptions.Center, BossFill);
            // Olay bandıyla aynı: konturlu Baloo (TANK GELDİ!).
            _bossName.font = UiTheme.Display;
            if (UiTheme.DisplayOutline != null) _bossName.fontSharedMaterial = UiTheme.DisplayOutline;
            _bossName.fontStyle = FontStyles.Normal;
            _bossName.gameObject.SetActive(false);
            // NewsTicker kendi CanvasGroup'unu kullanıyor: ona dokunmadan ölçekle gizlenir (geçici; asıl yeri NewsTicker).
            NewsTicker ticker = FindAnyObjectByType<NewsTicker>(FindObjectsInactive.Include);
            _ticker = ticker != null ? ticker.transform : null;
        }

        private void OnBossSpawned(string hudName, bool isFinal)
        {
            if (_bossName != null)
            {
                _bossName.SetText(hudName ?? "");
                _bossName.color = isFinal ? UiTheme.Mustard : BossFill; // final boss altın (olay bandı gibi)
            }
        }

        // B18: max<=0 => aktif boss yok (A15/A16 bu sözleşmeyle RaiseBossHealthChanged çağırıyor).
        private void OnBossHealthChanged(float current, float max)
        {
            bool hasActiveBoss = max > 0f;

            if (_bossHealthContainer != null && _bossHealthContainer.activeSelf != hasActiveBoss)
            {
                _bossHealthContainer.SetActive(hasActiveBoss);
                if (_bossName != null) _bossName.gameObject.SetActive(hasActiveBoss);
                if (_ticker != null) _ticker.localScale = hasActiveBoss ? Vector3.zero : Vector3.one;
            }

            if (_bossHealthBar != null && hasActiveBoss)
            {
                _bossHealthBar.maxValue = max;
                _bossHealthBar.value = current;
                float ratio = Mathf.Clamp01(current / max);
                if (ratio < _bossRatio) _trailWait = TrailDelay;
                else { _trailRatio = ratio; if (_bossTrail != null) _bossTrail.anchorMax = new Vector2(ratio, 1f); } // yeni boss / iyileşme: iz yok
                _bossRatio = ratio;
            }
        }

        private void OnHealthChanged(float current, float max)
        {
            if (_healthBar != null)
            {
                _healthBar.maxValue = max;
                _healthBar.value = current;
            }
            int hp = Mathf.CeilToInt(current), maxHp = Mathf.RoundToInt(max);
            if (_hpText != null && (hp != _shownHp || maxHp != _shownMaxHp))
            {
                _shownHp = hp;
                _shownMaxHp = maxHp;
                _hpText.SetText("{0}/{1}", hp, maxHp);
            }
            // Max can arttıkça bar uzar (Can Artışı, Market): 100 can = temel boy, üst sınır ekran payı.
            if (_healthRect != null)
                _healthWidthTarget = Mathf.Clamp(HealthBaseWidth * max / HealthReferenceMax, HealthBaseWidth, HealthMaxWidth);
        }

        // --- Can barı boyu: sol kenar sabit, sağa uzar. ---
        private const float HealthReferenceMax = 100f;
        private const float HealthBaseWidth = 400f, HealthMaxWidth = 720f;
        private const float HealthGrowSpeed = 6f;
        private RectTransform _healthRect;
        private float _healthWidthTarget;

        private void UpdateHealthWidth()
        {
            if (_healthRect == null) return;
            Vector2 size = _healthRect.sizeDelta;
            if (Mathf.Abs(size.x - _healthWidthTarget) < 0.5f) return;
            size.x = Mathf.Lerp(size.x, _healthWidthTarget, 1f - Mathf.Exp(-HealthGrowSpeed * Time.unscaledDeltaTime));
            _healthRect.sizeDelta = size;
        }

        private void OnScoreChanged(int score)
        {
            if (_scoreText == null) return;
            _scoreText.text = score.ToString("N0");
            if (_scoreText.text.Length != _scoreLength) { _scoreLength = _scoreText.text.Length; FitScorePanel(); }
        }

        private void OnCoinsChanged(int coins)
        {
            if (_coinText == null) return;
            _coinText.text = $"{coins:N0} coin";
            if (_coinText.text.Length != _coinLength) { _coinLength = _coinText.text.Length; FitScorePanel(); }
        }

        // Skor/coin kutusu metne göre genişler (sağ kenar sabit); yalnız hane sayısı değişince ölçülür.
        private const float ScorePanelMinWidth = 240f, ScorePanelPadding = 16f;
        private RectTransform _scorePanel;
        private int _scoreLength = -1, _coinLength = -1;

        private void FitScorePanel()
        {
            if (_scorePanel == null) return;
            float width = 0f;
            if (_scoreText != null) width = Mathf.Max(width, _scoreText.preferredWidth);
            if (_coinText != null) width = Mathf.Max(width, _coinText.preferredWidth);
            Vector2 size = _scorePanel.sizeDelta;
            size.x = Mathf.Max(ScorePanelMinWidth, width + ScorePanelPadding * 2f);
            _scorePanel.sizeDelta = size;
        }

        private void OnSurvivalTimeUpdated(float time)
        {
            if (_timerText == null) return;

            int totalSeconds = (int)time;
            if (totalSeconds == _lastDisplayedSeconds) return;
            _lastDisplayedSeconds = totalSeconds;

            int minutes = totalSeconds / 60;
            int seconds = totalSeconds % 60;
            _timerText.text = $"{minutes:00}:{seconds:00}";
        }

        private void OnTierChanged(BlobTier tier)
        {
            if (_tierText != null)
                _tierText.text = TierNames.Get(tier).ToUpper(TurkishCulture);
        }

        private static readonly System.Globalization.CultureInfo TurkishCulture = new System.Globalization.CultureInfo("tr-TR");

        private void OnXPChanged(int xp)
        {
            if (_xpBar == null || _blobGrowth == null) return;
            _xpBar.maxValue = _blobGrowth.XPThreshold;
            _xpBar.value = _blobGrowth.CurrentXP;
        }

        private void OnLevelUp(int level)
        {
            if (_levelText != null)
                _levelText.SetText("Sv. {0}", level);
        }

        private void OnCharacterSelected(CharacterData data)
        {
            _blobGrowth = FindAnyObjectByType<Entities.Blob.BlobGrowth>();

            _blobHealth = _blobGrowth != null ? _blobGrowth.GetComponent<Entities.Blob.BlobHealth>() : null;

            // Restart sahneyi yüklemez: seviye/tier/XP yazıları yeni run'ın değerleriyle başlar.
            OnLevelUp(_blobGrowth != null ? _blobGrowth.CurrentLevel : 0);
            OnTierChanged(GameEvents.CurrentBlobTier);
            OnXPChanged(0);
            if (_banner != null) { _banner.gameObject.SetActive(false); _bannerTime = -1f; } // yarıda kalan evrim yazısı
        }

        // --- Slot şeridi (K19): D bölgesi, sol hizalı. Kendi olaylarını dinler. ---
        private SkillSlotStrip _slotStrip;

        private void CreateSlotStrip()
        {
            RectTransform layout = CreateLayoutRoot();
            if (layout == null) return;
            _slotStrip = SkillSlotStrip.Create(layout, "SlotStrip", StripSlot);
            var rect = (RectTransform)_slotStrip.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(Edge, -StripTop);
        }

        // Yazılar ve barlar çalışma zamanında yerleşir (sahne kurulumu yok). Hepsi HUD'un altında: lobi HUD'u kapatınca onlar da kapanır.
        private static readonly Color PanelColor = new Color(0.05f, 0.05f, 0.17f, 0.55f);
        private static readonly Color CoinColor = new Color(1f, 0.82f, 0.25f, 1f);
        private const float TopOffset = 104f; // A bölgesinin (haber bandı / boss barı) altı
        private const float Edge = 24f;
        // Sağ üst köşe duraklatma tuşunun (PauseMenu, 88 + 24 boşluk): skor kutusu onun solunda.
        public const float PauseReserve = 88f + 24f;
        public const float ScorePanelTop = TopOffset, ScorePanelHeight = 104f;

        private void LayoutHud()
        {
            if (_skillBadgeContainer != null) _skillBadgeContainer.gameObject.SetActive(false);

            RectTransform layout = CreateLayoutRoot();
            if (layout == null) return;

            RectTransform timerPanel = CreatePanel("TimerPanel", layout, new Vector2(0f, 1f), new Vector2(Edge, -TopOffset), new Vector2(190f, 72f));
            PlaceText(_timerText, timerPanel, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, 50f, TextAlignmentOptions.Center, Color.white);

            RectTransform scorePanel = CreatePanel("ScorePanel", layout, new Vector2(1f, 1f), new Vector2(-Edge - PauseReserve, -ScorePanelTop),
                new Vector2(ScorePanelMinWidth, ScorePanelHeight));
            _scorePanel = scorePanel;
            PlaceText(_scoreText, scorePanel, new Vector2(0f, 1f), Vector2.one, new Vector2(16f, -60f), new Vector2(-16f, -6f), 44f,
                TextAlignmentOptions.Right, Color.white);
            if (_coinText == null) _coinText = CreateText("CoinText", scorePanel, "0 coin");
            PlaceText(_coinText, scorePanel, Vector2.zero, new Vector2(1f, 0f), new Vector2(16f, 6f), new Vector2(-16f, 46f), 32f,
                TextAlignmentOptions.Right, CoinColor);

            // C bölgesi XP satırı: solda koyu etikette "Sv. N", barın hemen sağında tier adı.
            float rowCenter = XpTop + XpHeight * 0.5f;
            RectTransform chip = CreatePanel("LevelChip", layout, new Vector2(0f, 1f),
                new Vector2(Edge, -(rowCenter - LevelChipHeight * 0.5f)), new Vector2(LevelChipWidth, LevelChipHeight));
            Rounded(chip.GetComponent<Image>(), UiTheme.Ink, 16f);
            PlaceText(_levelText, chip, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, LevelTextSize,
                TextAlignmentOptions.Center, UiTheme.Mustard);
            ThemeText(_levelText, UiTheme.Display, LevelTextSize, UiTheme.Mustard, false);
            float tierLeft = XpLeft + XpWidth + ChipGap;
            PlaceText(_tierText, layout, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(tierLeft, -(rowCenter + 24f)), new Vector2(tierLeft + TierTextWidth, -(rowCenter - 24f)), TierTextSize,
                TextAlignmentOptions.Left, UiTheme.Cream);
            ThemeText(_tierText, UiTheme.Body, TierTextSize, UiTheme.Cream, true);
            if (_tierText != null) _tierText.characterSpacing = 4f;
        }

        // HUD'un kendi rect'i sahnede daraltılmış; yazılar ve barlar için güvenli alanı kaplayan bir child açılır —
        // HUD'un daralma/kaymasının tersi uygulanır.
        // Kart ekranı açıkken üst blok (süre, skor, barlar, slot şeridi) ekranı kaplayan koyu perdenin önüne çıkar:
        // HUDLayout'a iç içe Canvas, sadece o sırada üst sırada çizilir (duraklatma/oyun sonu perdeleri yine üstte kalır).
        private Canvas _raiseCanvas;

        public void SetRaised(bool raised)
        {
            if (_raiseCanvas == null)
            {
                if (!raised) return;
                RectTransform layout = CreateLayoutRoot();
                if (layout == null) return;
                _raiseCanvas = layout.gameObject.AddComponent<Canvas>();
            }
            Canvas root = _raiseCanvas.rootCanvas;
            _raiseCanvas.overrideSorting = raised;
            _raiseCanvas.sortingLayerID = root.sortingLayerID;
            _raiseCanvas.sortingOrder = root.sortingOrder + 1;
        }

        private RectTransform CreateLayoutRoot()
        {
            RectTransform hud = transform as RectTransform;
            if (hud == null) return null;

            Transform existing = hud.Find("HUDLayout");
            if (existing != null) return existing as RectTransform;

            GameObject go = new GameObject("HUDLayout", typeof(RectTransform));
            go.layer = gameObject.layer;
            RectTransform rect = (RectTransform)go.transform;
            rect.SetParent(hud, false);
            rect.SetAsFirstSibling();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = -hud.sizeDelta;
            rect.anchoredPosition = -hud.anchoredPosition;
            return rect;
        }

        private static RectTransform CreatePanel(string name, RectTransform parent, Vector2 corner, Vector2 position, Vector2 size)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.layer = parent.gameObject.layer;
            RectTransform rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = corner;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            Image image = go.GetComponent<Image>();
            Rounded(image, PanelColor, PanelRadius);
            image.raycastTarget = false;
            return rect;
        }

        private static TMP_Text CreateText(string name, RectTransform parent, string text)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            go.layer = parent.gameObject.layer;
            go.transform.SetParent(parent, false);
            TMP_Text label = go.GetComponent<TMP_Text>();
            label.text = text;
            return label;
        }

        private static void PlaceText(TMP_Text text, RectTransform parent, Vector2 anchorMin, Vector2 anchorMax,
            Vector2 offsetMin, Vector2 offsetMax, float fontSize, TextAlignmentOptions alignment, Color color)
        {
            if (text == null) return;
            RectTransform rect = text.rectTransform;
            rect.SetParent(parent, false);
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.offsetMin = offsetMin;
            rect.offsetMax = offsetMax;
            rect.localScale = Vector3.one;
            text.fontSize = fontSize;
            text.enableAutoSizing = false;
            text.fontStyle = FontStyles.Bold;
            text.alignment = alignment;
            text.color = color;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.overflowMode = TextOverflowModes.Overflow;
            text.raycastTarget = false;
        }
    }
}
