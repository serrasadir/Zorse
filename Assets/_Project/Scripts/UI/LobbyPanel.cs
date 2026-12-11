using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using BlobSurvivor.Core;
using BlobSurvivor.Data;
using BlobSurvivor.Systems.Meta;
using BlobSurvivor.Systems.Social;
using static BlobSurvivor.UI.UiTheme;

namespace BlobSurvivor.UI
{
    // Menü: oyun açılınca, duraklatmada ve oyun sonunda "Ana Menü" ile gelir. Alttaki sekme çubuğu beş sayfa arasında
    // geçer: ANA EKRAN (harita çizimi önünde seçili karakter + OYNA), KARAKTERLER, MARKET (MarketPanel), ROZETLER
    // (ProfilePage) ve REHBER (GuidePanel). Menü opak: açıkken dünya kamerası hiçbir şey çizmez.
    // Düzen çalışma zamanında bir kez kodla kurulur (UiKit); sahnedeki eski çocuklar gizlenir.
    // Bu bileşen kendi paneliyle aynı objede, run sırasında pasif: bulan taraf FindObjectsInactive.Include kullanmalı.
    public class LobbyPanel : MonoBehaviour
    {
        public enum Page { Home, Characters, Market, Profile, Guide }

        [SerializeField] private GameObject _panel;
        [SerializeField] private GameObject _hud;
        [SerializeField] private CharacterData[] _characters;
        [SerializeField] private MarketPanel _marketPanel;

        private const string SelectedKey = "menu.character";
        private const float NavHeight = 68f;

        private static LobbyPanel s_instance;

        private MenuBackdrop _backdrop;
        private RectTransform _paper, _pages;
        private RectTransform[] _pageRoots;
        private Image[] _navBg;
        private TMP_Text[] _navText;
        private Image[] _navIcon;
        private GameObject _marketDot;
        private Page _page;
        private bool _built;

        // Ana ekran
        private int _selected;
        private Image _portrait;
        private TMP_Text _charName, _charDesc, _homeCoins, _profileName, _mapLabel;
        private Image[] _dots;
        private RectTransform _playFace;
        private GameObject _playButton, _lockBox, _lockTag, _lockDim;
        private TMP_Text _lockText, _lockProgress;
        private AvatarView _profileAvatar;

        // Karakterler sayfası
        private CharacterCard[] _cards;
        private TMP_Text _charactersCoins, _charactersSub;

        private Camera _worldCamera;
        private int _worldMask;
        private bool _worldHidden; // maske -1 (Everything) olabilir: ayrı bayrak

        public CharacterData[] Characters => _characters;

        // Duraklatma menüsü / oyun sonu "Ana Menü": run sıfırlanır, ana ekran açılır.
        public static void ShowHome()
        {
            if (s_instance != null) s_instance.EnterMenu();
        }

        private void Awake() => s_instance = this;

        private void Start()
        {
            Build();
            if (MetaProgression.Instance != null) MetaProgression.Instance.Changed += Refresh;
            if (AchievementTracker.Instance != null)
            {
                AchievementTracker.Instance.SignInChanged += RefreshProfile;
                AchievementTracker.Instance.Unavailable += OpenProfile;
            }
            EnterMenu();
            if (MapSelection.ConsumePlayOnLoad()) StartCoroutine(PlayNextFrame());
        }

        // Harita OYNA ile yüklendiyse: geçiş perdesi kalkmadan run başlar (GameManager'ın Start'ı da çalışmış olsun).
        private IEnumerator PlayNextFrame()
        {
            yield return null;
            Play();
        }

        private void OnDestroy()
        {
            if (s_instance == this) s_instance = null;
            if (MetaProgression.Instance != null) MetaProgression.Instance.Changed -= Refresh;
            if (AchievementTracker.Instance != null)
            {
                AchievementTracker.Instance.SignInChanged -= RefreshProfile;
                AchievementTracker.Instance.Unavailable -= OpenProfile;
            }
        }

        private void OpenProfile() => ShowPage(Page.Profile);

        private void EnterMenu()
        {
            GameManager.Instance?.EnterTitle(); // run'ı sıfırlar, blob varsayılan karakterle bekler
            _panel.SetActive(true);
            if (_hud != null) _hud.SetActive(false);
            transform.SetAsLastSibling();
            SetWorldHidden(true);
            MapSelection.ClearPreview();
            ShowPage(Page.Home);
        }

        private bool ShownMapLocked => !MapSelection.IsUnlocked(MapSelection.ShownIndex);

        private void Play()
        {
            CharacterData data = SelectedCharacter;
            if (data == null || GameManager.Instance == null || ShownMapLocked) return;
            if (MapSelection.ShownNeedsLoad) { MapSelection.LoadShownAndPlay(); return; } // run yeni sahnede başlar
            SetWorldHidden(false);
            _panel.SetActive(false);
            if (_hud != null) _hud.SetActive(true);
            GameManager.Instance.StartGame(data);
        }

        // Menü opak: dünya kamerası boşuna çizmesin (mobil pil/ısı).
        private void SetWorldHidden(bool hidden)
        {
            if (_worldCamera == null) _worldCamera = Camera.main;
            if (_worldCamera == null) return;
            if (hidden == _worldHidden) return;
            _worldHidden = hidden;
            if (hidden) { _worldMask = _worldCamera.cullingMask; _worldCamera.cullingMask = 0; }
            else _worldCamera.cullingMask = _worldMask;
        }

        public void ShowPage(Page page)
        {
            Build();
            _page = page;
            bool home = page == Page.Home;
            _backdrop.gameObject.SetActive(home);
            _paper.gameObject.SetActive(!home);
            for (int i = 0; i < _pageRoots.Length; i++)
                if (_pageRoots[i] != null) _pageRoots[i].gameObject.SetActive(i == (int)page);
            for (int i = 0; i < _navBg.Length; i++)
            {
                bool on = i == (int)page;
                _navBg[i].color = on ? Mustard : Color.clear;
                _navText[i].color = _navIcon[i].color = on ? Ink : Cream;
            }
            RefreshMap();
            if (page == Page.Guide) _guide.Show();
            if (page == Page.Profile) _profile.Show();
            Refresh();
        }

        private void Refresh()
        {
            if (!_built) return;
            MetaProgression meta = MetaProgression.Instance;
            string coins = $"{(meta != null ? meta.Credit : 0):N0}";
            _homeCoins.text = coins;
            _charactersCoins.text = coins;
            _marketDot.SetActive(meta != null && MarketPanel.HasAffordable(meta));
            ClampSelection(meta);
            RefreshHome();
            RefreshCharacters(meta);
            RefreshProfile();
            if (_page == Page.Market) _marketPanel?.Refresh();
        }

        // ---------------------------------------------------------------- karakter seçimi

        private CharacterData SelectedCharacter =>
            _characters != null && _selected >= 0 && _selected < _characters.Length ? _characters[_selected] : null;

        private bool IsUnlocked(CharacterData c) => c != null && (MetaProgression.Instance == null || MetaProgression.Instance.IsCharacterUnlocked(c));

        // Kayıtlı seçim; kilitliyse (kilitler sıfırlandı) ilk açık karakter.
        private void ClampSelection(MetaProgression meta)
        {
            if (_characters == null || _characters.Length == 0) return;
            if (_selected < 0 || _selected >= _characters.Length || !IsUnlocked(_characters[_selected]))
            {
                string saved = PlayerPrefs.GetString(SelectedKey, "");
                _selected = 0;
                for (int i = 0; i < _characters.Length; i++)
                    if (_characters[i] != null && _characters[i].SaveId == saved && IsUnlocked(_characters[i])) { _selected = i; break; }
            }
        }

        private void Select(int index)
        {
            _selected = index;
            PlayerPrefs.SetString(SelectedKey, _characters[index].SaveId);
            Refresh();
        }

        // Oklar sadece açık karakterler arasında döner.
        private void Step(int dir)
        {
            int n = _characters.Length;
            for (int k = 1; k <= n; k++)
            {
                int i = ((_selected + dir * k) % n + n) % n;
                if (IsUnlocked(_characters[i])) { Select(i); return; }
            }
        }

        // ---------------------------------------------------------------- iskelet (bir kez)

        private GuidePanel _guide;
        private ProfilePage _profile;

        private void Build()
        {
            if (_built) return;
            _built = true;
            var root = (RectTransform)transform;
            Canvas canvas = GetComponentInParent<Canvas>(true);
            if (canvas != null) root.SetParent(canvas.rootCanvas.transform, false); // tüm ekran (güvenli alan dışı da)
            UiKit.Stretch(root);
            foreach (Transform c in root) c.gameObject.SetActive(false); // sahnedeki eski düzen
            Image blocker = GetComponent<Image>();
            if (blocker == null) blocker = gameObject.AddComponent<Image>();
            blocker.sprite = null;
            blocker.color = Ink; // ilk karede bir şey görünmesin; üstü hep dolu
            blocker.raycastTarget = true;

            _backdrop = MenuBackdrop.Create(root);
            RectTransform dim = UiKit.Stretch("LockDim", root); // kilitli harita önizlemesinde çizimin üstü kararır
            UiKit.Solid(dim, Hex(0x2A1B3D, 0.28f));
            dim.SetSiblingIndex(1);
            _lockDim = dim.gameObject;
            _paper = UiKit.Stretch("Paper", root);
            UiKit.Solid(_paper, UiTheme.Paper);
            RectTransform safe = UiKit.Stretch("Safe", root);
            safe.gameObject.AddComponent<SafeAreaHandler>();
            _pages = UiKit.Stretch(UiKit.Node("Pages", safe), 0f, NavHeight, 0f, 0f);

            _pageRoots = new RectTransform[5];
            RectTransform home = UiKit.Stretch("Home", _pages);
            home.gameObject.AddComponent<FitBox>();
            BuildHome(UiKit.Node("Content", home));
            _pageRoots[(int)Page.Home] = home;
            _pageRoots[(int)Page.Characters] = BuildCharacters(UiKit.Stretch("Characters", _pages));
            if (_marketPanel != null)
                _pageRoots[(int)Page.Market] = _marketPanel.Attach(UiKit.Stretch("Market", _pages), this);
            _guide = GuidePanel.Create(UiKit.Stretch("Guide", _pages), this);
            _pageRoots[(int)Page.Guide] = (RectTransform)_guide.transform;
            _profile = ProfilePage.Create(UiKit.Stretch("Profile", _pages), this);
            _pageRoots[(int)Page.Profile] = (RectTransform)_profile.transform;
            BuildNav(safe);
        }

        // Sayfa başlığı: geri (ana ekrana), başlık + alt satır, coin. Ortak: Market, Rehber ve Rozetler de kullanır.
        public RectTransform PageHeader(RectTransform page, string title, out TMP_Text subtitle, out TMP_Text coins)
        {
            UiKit.Column(page, 8f, 0f, 10f, 0f);
            RectTransform header = UiKit.Node("Header", page);
            UiKit.Row(header, 10f, 16f);
            UiKit.Size(header, h: 58f);
            UiKit.CircleButton(header, "Back", 44f, () => ShowPage(Page.Home));
            RectTransform titles = UiKit.Node("Titles", header);
            UiKit.Column(titles, -2f, 0f, 0f, 0f, TextAnchor.MiddleLeft);
            UiKit.Size(titles, flexW: 1f);
            UiKit.Text(titles, title, 30f, Ink, UiKit.Font.Display);
            subtitle = UiKit.Text(titles, "", 13f, Faint, UiKit.Font.Body);
            coins = UiKit.CoinChip(header, 40f);
            return header;
        }

        // Sayfa gövdesi: başlığın altında kalan alan (esner).
        public static RectTransform PageBody(RectTransform page)
        {
            RectTransform body = UiKit.Node("Body", page);
            UiKit.Size(body, flexH: 1f);
            return body;
        }

        private void BuildNav(RectTransform safe)
        {
            RectTransform nav = UiKit.Node("Nav", safe);
            nav.anchorMin = Vector2.zero;
            nav.anchorMax = new Vector2(1f, 0f);
            nav.pivot = new Vector2(0.5f, 0f);
            nav.offsetMin = Vector2.zero;
            nav.offsetMax = new Vector2(0f, Dp(NavHeight));
            // Zemin ekranın altına kadar iner (güvenli alanın altındaki şerit de koyu).
            RectTransform bg = UiKit.Stretch(UiKit.Node("Bg", nav), 0f, -200f, 0f, 0f);
            UiKit.Solid(bg, Ink).raycastTarget = true;
            RectTransform items = UiKit.Stretch(UiKit.Node("Items", nav), 6f, 8f, 6f, 8f);
            HorizontalLayoutGroup row = UiKit.Row(items, 4f, 0f, 0f, TextAnchor.MiddleCenter);
            row.childForceExpandWidth = row.childForceExpandHeight = true;

            string[] labels = { "OYNA", "KARAKTER", "MARKET", "ROZET", "REHBER" };
            string[] icons = { "Home", "Character", "Bag", "Medal", "Book" };
            _navBg = new Image[labels.Length];
            _navText = new TMP_Text[labels.Length];
            _navIcon = new Image[labels.Length];
            for (int i = 0; i < labels.Length; i++)
            {
                var page = (Page)i;
                RectTransform item = UiKit.Node("Nav_" + labels[i], items);
                _navBg[i] = UiKit.Shape(item, Round, Color.clear, 14f);
                _navBg[i].raycastTarget = true;
                var b = item.gameObject.AddComponent<Button>();
                b.targetGraphic = _navBg[i];
                b.transition = Selectable.Transition.None;
                b.onClick.AddListener(() => ShowPage(page));
                UiKit.Column(item, 1f, 0f, 4f, 4f, TextAnchor.MiddleCenter).childForceExpandWidth = false;
                UiKit.Size(item, 0f, flexW: 1f); // eşit genişlik (yazı boyu farkı sekmeyi kaydırmasın)
                _navIcon[i] = UiKit.IconImage(item, icons[i], 22f, Cream);
                _navText[i] = UiKit.Text(item, labels[i], 11f, Cream, UiKit.Font.Body, TextAlignmentOptions.Center);
                if (page == Page.Market)
                {
                    RectTransform dot = UiKit.Node("Dot", item);
                    dot.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
                    UiKit.Place(dot, new Vector2(0.5f, 1f), new Vector2(16f, -4f), new Vector2(12f, 12f));
                    UiKit.Shape(dot, Circle, Tomato);
                    _marketDot = dot.gameObject;
                }
            }
        }

        // ---------------------------------------------------------------- ana ekran

        private RectTransform BuildHome(RectTransform home)
        {
            UiKit.Column(home, 0f, 16f, 10f, 14f);

            // Üst sıra: profil çipi, coin (+ → Market), ayarlar.
            RectTransform top = UiKit.Node("TopBar", home);
            UiKit.Row(top, 8f);
            UiKit.Size(top, h: 52f);
            Button profile = UiKit.Button(top, Cream, () => ShowPage(Page.Profile), out RectTransform chip, 24f, 3f, 4f, "ProfileChip");
            UiKit.Row(chip, 8f, 5f).padding.right = Mathf.RoundToInt(Dp(14f));
            RectTransform avatarHolder = UiKit.Node("AvatarHolder", chip);
            UiKit.Size(avatarHolder, 36f, 36f);
            _profileAvatar = AvatarView.Create(avatarHolder, Vector2.zero, Dp(36f), DefaultPortrait);
            _profileName = UiKit.Text(chip, "Profil", 15f, Ink);
            UiKit.Size(profile, h: 52f);
            UiKit.Spacer(top);
            _homeCoins = UiKit.CoinChip(top, 44f, () => ShowPage(Page.Market));
            UiKit.CircleButton(top, "Gear", 48f, () => SettingsPanel.Open(this));

            // Logo
            RectTransform logo = UiKit.Node("Logo", home);
            UiKit.Column(logo, -4f, 0f, 22f, 0f);
            UiKit.OutlinedTitle(logo, "LEFT NO", 40f, Cream, 5f);
            UiKit.OutlinedTitle(logo, "CRUMBS", 76f, Mustard, 8f);

            UiKit.Spacer(home);

            // Seçili karakter: oklar, kaide üstünde portre, bilgi kartı.
            RectTransform stage = UiKit.Node("Stage", home);
            UiKit.Row(stage, 6f, 0f, 0f, TextAnchor.MiddleCenter);
            UiKit.CircleButton(stage, "Back", 48f, () => Step(-1));
            RectTransform podium = UiKit.Node("Podium", stage);
            UiKit.Size(podium, 210f, 210f);
            RectTransform plate = UiKit.Place(UiKit.Node("Plate", podium), new Vector2(0.5f, 0f), new Vector2(0f, 6f), new Vector2(180f, 44f));
            UiKit.Shape(plate, Circle, Ink);
            UiKit.Shape(UiKit.Stretch(UiKit.Node("Top", plate), 3f, 3f, 3f, 3f), Circle, Cream);
            RectTransform portrait = UiKit.Stretch(UiKit.Node("Portrait", podium));
            _portrait = UiKit.Shape(portrait, null, Color.white);
            _portrait.preserveAspect = true;
            UiKit.CircleButton(stage, "Forward", 48f, () => Step(1));

            // Kilitli harita: kaidenin üstünde eğik "YAKINDA SENİN!" (düzen dışı).
            RectTransform tag = UiKit.Node("LockTag", podium);
            tag.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            UiKit.Place(tag, new Vector2(0.5f, 1f), new Vector2(0f, 6f), new Vector2(200f, 44f));
            tag.localRotation = Quaternion.Euler(0f, 0f, 4f);
            UiKit.Shape(tag, Round, Ink, 14f);
            RectTransform tagFace = UiKit.Stretch(UiKit.Node("Face", tag), 3f, 6f, 3f, 3f);
            UiKit.Shape(tagFace, Round, Tomato, 11f);
            UiKit.Stretch(UiKit.Text(tagFace, "YAKINDA SENİN!", 20f, Color.white, UiKit.Font.Display, TextAlignmentOptions.Center).rectTransform);
            _lockTag = tag.gameObject;

            RectTransform infoRow = UiKit.Node("InfoRow", home);
            UiKit.Row(infoRow, 0f, 0f, 0f, TextAnchor.UpperCenter);
            RectTransform info = UiKit.Card(infoRow, Cream, 18f);
            UiKit.Size(info.parent, 300f);
            UiKit.Column(info, 2f, 16f, 8f, 10f, TextAnchor.UpperCenter);
            _charName = UiKit.Text(info, "", 26f, Ink, UiKit.Font.Display, TextAlignmentOptions.Center);
            _charDesc = UiKit.Text(info, "", 14f, Muted, UiKit.Font.Regular, TextAlignmentOptions.Center, wrap: true);
            RectTransform dots = UiKit.Node("Dots", info);
            UiKit.Row(dots, 5f, 0f, 4f, TextAnchor.MiddleCenter);
            _dots = new Image[_characters != null ? _characters.Length : 0];
            for (int i = 0; i < _dots.Length; i++)
            {
                RectTransform d = UiKit.Node("Dot", dots);
                _dots[i] = UiKit.Shape(d, Circle, Track);
                UiKit.Size(d, 8f, 8f);
            }

            RectTransform gap = UiKit.Node("Gap", home);
            UiKit.Size(gap, h: 12f);

            // Alt: harita + OYNA.
            RectTransform bottom = UiKit.Node("PlayRow", home);
            HorizontalLayoutGroup row = UiKit.Row(bottom, 10f);
            row.childForceExpandHeight = true;
            UiKit.Size(bottom, h: 88f);
            if (MapSelection.CanSwitch)
            {
                Button map = UiKit.Button(bottom, Cream, SwitchMap, out RectTransform mapFace, 20f, 3f, 5f, "MapButton");
                UiKit.Size(map, 100f);
                UiKit.Column(mapFace, 0f, 4f, 8f, 6f, TextAnchor.MiddleCenter).childForceExpandWidth = false;
                UiKit.IconImage(mapFace, "Map", 26f, Ink);
                _mapLabel = UiKit.Text(mapFace, MapSelection.ShownLabel, 12f, Ink, UiKit.Font.Body, TextAlignmentOptions.Center);
                UiKit.Text(mapFace, "değiştir", 10f, Faint, UiKit.Font.Regular, TextAlignmentOptions.Center);
            }
            Button play = UiKit.LabelButton(bottom, "OYNA", 44f, Mustard, Ink, Play, out TMP_Text playLabel, 22f, 7f, UiKit.Font.Display);
            playLabel.characterSpacing = 4f;
            UiKit.Size(play, flexW: 1f);
            _playFace = (RectTransform)playLabel.transform.parent;
            _playButton = play.gameObject;
            BuildLockBox(bottom);
            return home;
        }

        // OYNA'nın yerinde: kilit, koşul, ilerleme (maket: Ana ekran → harita tuşu).
        private RectTransform _lockFill;

        private void BuildLockBox(RectTransform parent)
        {
            RectTransform box = UiKit.Card(parent, Hex(0xE2D6C2), 22f, 3f, 7f, "LockBox");
            UiKit.Size(box.parent, flexW: 1f);
            UiKit.Row(box, 10f, 12f, 0f, TextAnchor.MiddleLeft);
            RectTransform badge = UiKit.Node("Badge", box);
            UiKit.Shape(badge, Circle, Ink);
            UiKit.Size(badge, 46f, 46f);
            Image icon = UiKit.IconImage(badge, "Lock", 22f, Mustard);
            UiKit.Place((RectTransform)icon.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(22f, 22f));

            RectTransform lines = UiKit.Node("Lines", box);
            UiKit.Column(lines, 2f, 0f, 0f, 0f, TextAnchor.MiddleLeft);
            UiKit.Size(lines, flexW: 1f);
            UiKit.Text(lines, "KİLİTLİ", 20f, Ink, UiKit.Font.Display);
            _lockText = UiKit.Text(lines, "", 12f, Hex(0x3E2F52), UiKit.Font.Body, wrap: true);
            _lockFill = UiKit.Bar(lines, 7f, Hex(0xF6E7C8), Green);
            _lockProgress = UiKit.Text(box, "0/1", 13f, Ink, UiKit.Font.Body, TextAlignmentOptions.Right);
            _lockBox = box.parent.gameObject;
        }

        private void SwitchMap()
        {
            MapSelection.Switch();
            RefreshMap();
        }

        // Gösterilen harita: arka plan, etiket; kilitliyse perde + YAKINDA SENİN! + OYNA yerine kilit kutusu.
        private void RefreshMap()
        {
            if (!_built) return;
            int map = MapSelection.ShownIndex;
            bool home = _page == Page.Home;
            bool locked = ShownMapLocked;
            if (home) _backdrop.Show(map);
            _lockDim.SetActive(home && locked);
            _lockTag.SetActive(locked);
            _lockBox.SetActive(locked);
            _playButton.SetActive(!locked);
            if (_mapLabel != null) _mapLabel.text = MapSelection.ShownLabel;
            if (!locked) return;
            _lockText.text = MapSelection.Requirement(map);
            _lockProgress.text = "0/1"; // koşul tek kazanma: kilitliyken hep 0
            UiKit.SetBar(_lockFill, 0.04f);
        }

        public Sprite DefaultPortrait => _characters != null && _characters.Length > 0 && _characters[0] != null ? _characters[0].Icon : null;

        private void RefreshHome()
        {
            CharacterData c = SelectedCharacter;
            if (c == null) return;
            _portrait.sprite = c.Icon;
            _portrait.enabled = c.Icon != null;
            _charName.text = c.DisplayName;
            _charDesc.text = c.Description;
            for (int i = 0; i < _dots.Length; i++)
                _dots[i].color = i == _selected ? Tomato : IsUnlocked(_characters[i]) ? Track : Hex(0xE9DCC4, 0.6f);
            RefreshMap();
        }

        private void RefreshProfile()
        {
            if (_profileName == null) return;
            AchievementTracker tracker = AchievementTracker.Instance;
            string name = tracker != null && tracker.IsSignedIn ? tracker.PlayerName : null;
            _profileName.text = string.IsNullOrEmpty(name) ? "Profil" : name;
            _profileAvatar.Refresh();
        }

        // Nefes alan OYNA (sadece ana ekranda).
        private void Update()
        {
            if (_page != Page.Home || _playFace == null) return;
            float s = 1f + Mathf.Sin(Time.unscaledTime * 3.2f) * 0.025f;
            _playFace.localScale = new Vector3(s, s, 1f);
        }

        // ---------------------------------------------------------------- karakterler sayfası

        private class CharacterCard
        {
            public CharacterData Data;
            public Image Face, Portrait;
            public GameObject LockBadge, SelectedPill, SelectButton, BuyButton, Progress;
            public TMP_Text Price, ProgressText;
            public RectTransform ProgressFill;
        }

        private RectTransform _coinChip;

        private RectTransform BuildCharacters(RectTransform page)
        {
            PageHeader(page, "Karakterler", out _charactersSub, out _charactersCoins);
            _coinChip = (RectTransform)_charactersCoins.transform.parent;
            RectTransform body = PageBody(page);
            RectTransform content = UiKit.ScrollColumn(body, 14f, 16f, 6f, 16f, out _);

            RectTransform grid = UiKit.Node("Grid", content);
            var layout = grid.gameObject.AddComponent<GridLayoutGroup>();
            layout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            layout.constraintCount = 2;
            layout.spacing = Vector2.one * Dp(14f);
            grid.gameObject.AddComponent<GridFit>().CellHeight = Dp(252f);

            int n = _characters != null ? _characters.Length : 0;
            _cards = new CharacterCard[n];
            for (int i = 0; i < n; i++)
                if (_characters[i] != null) _cards[i] = BuildCharacterCard(grid, i);
            return page;
        }

        private CharacterCard BuildCharacterCard(RectTransform grid, int index)
        {
            CharacterData c = _characters[index];
            var card = new CharacterCard { Data = c };
            Button b = UiKit.Button(grid, Cream, () => OnCharacterCard(card, index), out RectTransform face, 18f, 3f, 4f, c.SaveId);
            card.Face = face.GetComponent<Image>();
            UiKit.Column(face, 4f, 10f, 8f, 10f);

            RectTransform art = UiKit.Node("Art", face);
            UiKit.Size(art, h: 104f);
            card.Portrait = UiKit.Shape(UiKit.Stretch(UiKit.Node("Portrait", art)), c.Icon, Color.white);
            card.Portrait.preserveAspect = true;
            RectTransform badge = UiKit.Place(UiKit.Node("Lock", art), new Vector2(1f, 1f), Vector2.zero, new Vector2(28f, 28f));
            UiKit.Shape(badge, Circle, Ink);
            Image lockIcon = UiKit.IconImage(badge, "Lock", 14f, Cream);
            UiKit.Place(lockIcon.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(14f, 14f));
            card.LockBadge = badge.gameObject;

            UiKit.Text(face, c.DisplayName, 22f, Ink, UiKit.Font.Display);
            TMP_Text desc = UiKit.Text(face, c.Description, 12f, Muted, UiKit.Font.Regular, wrap: true);
            UiKit.Size(desc, h: 34f);

            RectTransform action = UiKit.Node("Action", face);
            UiKit.Size(action, h: 38f);
            RectTransform pill = UiKit.Stretch(UiKit.Node("Selected", action));
            UiKit.Shape(pill, Round, Tomato, 12f);
            UiKit.Stretch(UiKit.Text(pill, "SEÇİLİ", 13f, Color.white, UiKit.Font.Body, TextAlignmentOptions.Center).rectTransform);
            card.SelectedPill = pill.gameObject;

            RectTransform select = UiKit.Stretch(UiKit.Node("Select", action));
            UiKit.Shape(select, Round, Ink, 12f);
            UiKit.Shape(UiKit.Stretch(UiKit.Node("Fill", select), 2f, 2f, 2f, 2f), Round, Cream, 10f);
            UiKit.Stretch(UiKit.Text(select, "SEÇ", 13f, Ink, UiKit.Font.Body, TextAlignmentOptions.Center).rectTransform);
            card.SelectButton = select.gameObject;

            RectTransform buy = UiKit.Stretch(UiKit.Node("Buy", action));
            UiKit.Shape(buy, Round, Ink, 12f);
            RectTransform buyFill = UiKit.Stretch(UiKit.Node("Fill", buy), 2f, 2f, 2f, 2f);
            UiKit.Shape(buyFill, Round, Mustard, 10f);
            UiKit.Row(buyFill, 4f, 0f, 0f, TextAnchor.MiddleCenter);
            UiKit.CoinImage(buyFill, 20f);
            card.Price = UiKit.Text(buyFill, "", 14f, Ink, UiKit.Font.Body, TextAlignmentOptions.Center);
            card.BuyButton = buy.gameObject;

            RectTransform progress = UiKit.Stretch(UiKit.Node("Progress", action));
            UiKit.Column(progress, 3f, 0f, 4f, 0f);
            card.ProgressFill = UiKit.Bar(progress, 8f, Track, Green);
            card.ProgressText = UiKit.Text(progress, "", 11f, Muted, UiKit.Font.Body, TextAlignmentOptions.Center);
            card.Progress = progress.gameObject;
            return card;
        }

        // Açık karakter: seç ve ana ekrana dön. Satılık: satın al. Run'la açılan: ilerlemeyi göster (bir şey yapmaz).
        private void OnCharacterCard(CharacterCard card, int index)
        {
            MetaProgression meta = MetaProgression.Instance;
            if (IsUnlocked(card.Data))
            {
                Select(index);
                ShowPage(Page.Home);
                return;
            }
            if (meta == null || card.Data.MarketPrice <= 0 || meta.IsCharacterPurchased(card.Data)) return;
            if (meta.TryPurchaseCharacter(card.Data)) Select(index);
            else StartCoroutine(Shake(_coinChip));
        }

        private void RefreshCharacters(MetaProgression meta)
        {
            if (_cards == null) return;
            int open = 0;
            for (int i = 0; i < _cards.Length; i++)
            {
                CharacterCard card = _cards[i];
                if (card == null) continue;
                CharacterData c = card.Data;
                bool unlocked = IsUnlocked(c);
                if (unlocked) open++;
                bool forSale = !unlocked && meta != null && c.MarketPrice > 0 && !meta.IsCharacterPurchased(c);
                bool byRuns = !unlocked && !forSale && c.RequiredCompletedRuns > 0;
                card.Face.color = unlocked ? Cream : Sand;
                card.Portrait.color = unlocked ? Color.white : new Color(0.75f, 0.72f, 0.72f, 0.6f);
                card.LockBadge.SetActive(!unlocked);
                card.SelectedPill.SetActive(unlocked && i == _selected);
                card.SelectButton.SetActive(unlocked && i != _selected);
                card.BuyButton.SetActive(forSale);
                card.Progress.SetActive(byRuns);
                if (forSale) card.Price.text = $"{c.MarketPrice:N0}";
                if (byRuns && meta != null)
                {
                    int left = meta.CharacterRunsLeft(c);
                    int done = c.RequiredCompletedRuns - left;
                    UiKit.SetBar(card.ProgressFill, (float)done / c.RequiredCompletedRuns);
                    card.ProgressText.text = $"{left} run sonra · {done}/{c.RequiredCompletedRuns}";
                }
            }
            _charactersSub.text = $"{open}/{_cards.Length} açık";
        }

        // Coin yetmedi: coin çipi sallanır (dönerek; konumu layout'un).
        public static IEnumerator Shake(RectTransform rect)
        {
            const float duration = 0.35f;
            for (float t = 0f; t < duration; t += Time.unscaledDeltaTime)
            {
                rect.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 60f) * 6f * (1f - t / duration));
                yield return null;
            }
            rect.localRotation = Quaternion.identity;
        }
    }

    // Ana ekran tasarım boyuna (en az 720 dp yükseklik, en fazla 600 dp genişlik) sığmazsa tek parça küçülür:
    // yan ekranda düzen bozulmaz, sadece ölçeklenir. İlk çocuğu ortalar.
    public class FitBox : MonoBehaviour
    {
        private const float MinHeightDp = 720f, MaxWidthDp = 600f;
        private Vector2 _size = -Vector2.one;

        // Boyut değişmezse olay gelmez: açılışta da bir kez otur (ilk olay çocuk eklenmeden gelmiş olabilir).
        private void OnEnable() => Fit();
        private void Start() => Fit();
        private void OnRectTransformDimensionsChange() => Fit();

        private void Fit()
        {
            if (transform.childCount == 0) return;
            Vector2 size = ((RectTransform)transform).rect.size;
            if (size == _size || size.y <= 0f) return;
            _size = size;
            float k = Mathf.Min(1f, size.y / UiTheme.Dp(MinHeightDp));
            var child = (RectTransform)transform.GetChild(0);
            child.anchorMin = child.anchorMax = child.pivot = new Vector2(0.5f, 0.5f);
            child.anchoredPosition = Vector2.zero;
            child.sizeDelta = new Vector2(Mathf.Min(size.x / k, UiTheme.Dp(MaxWidthDp)), size.y / k);
            child.localScale = new Vector3(k, k, 1f);
        }
    }

    // GridLayoutGroup hücre genişliği kabın genişliğine göre (sütun sayısı sabit).
    public class GridFit : MonoBehaviour
    {
        public float CellHeight;
        private GridLayoutGroup _grid;
        private float _width = -1f;

        private void OnRectTransformDimensionsChange()
        {
            if (_grid == null) _grid = GetComponent<GridLayoutGroup>();
            float w = ((RectTransform)transform).rect.width;
            if (_grid == null || Mathf.Approximately(w, _width)) return;
            _width = w;
            int cols = Mathf.Max(1, _grid.constraintCount);
            float cell = (w - _grid.padding.horizontal - _grid.spacing.x * (cols - 1)) / cols;
            _grid.cellSize = new Vector2(Mathf.Max(1f, cell), CellHeight);
        }
    }
}
