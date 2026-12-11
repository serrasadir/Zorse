using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using BlobSurvivor.Data;
using BlobSurvivor.Systems;
using BlobSurvivor.Systems.Meta;
using static BlobSurvivor.UI.UiTheme;

namespace BlobSurvivor.UI
{
    // Menünün REHBER sayfası: oyunun minik wikisi. Dört sekme: OYNANIŞ (kısa kurallar), SKİLLER (tür filtresi; karta
    // dokununca seviyeler, evrim eşi ve kilit koşulu açılır), EVRİMLER (tarifler) ve KARAKTERLER (başlangıç/favori skill,
    // hedef evrim, kilit). Metinler veriden (UpgradeData, CharacterData, SkillUnlocks, EvolutionSystem) okunur;
    // sayfalar her açılışta yeniden yazılır (kilit ilerlemesi run'lar arası değişir).
    public class GuidePanel : MonoBehaviour
    {
        private static readonly string Accent = HexOf(Tomato), Good = HexOf(GreenText);

        private LobbyPanel _lobby;
        private RectTransform[] _pages;
        private RectTransform[] _lists;
        private TMP_Text _coins;
        private int _filter; // 0 hepsi, 1 aktif, 2 pasif, 3 nadir, 4 kilitli
        private Image[] _filterBg;
        private TMP_Text[] _filterText;
        private readonly HashSet<string> _open = new HashSet<string>();

        public static GuidePanel Create(RectTransform page, LobbyPanel lobby)
        {
            GuidePanel guide = page.gameObject.AddComponent<GuidePanel>();
            guide._lobby = lobby;
            guide.Build(page);
            return guide;
        }

        public void Show()
        {
            MetaProgression meta = MetaProgression.Instance;
            _coins.text = $"{(meta != null ? meta.Credit : 0):N0}";
            FillHowTo(_lists[0]);
            FillSkills(_lists[1]);
            FillEvolutions(_lists[2]);
            FillCharacters(_lists[3]);
        }

        private void Build(RectTransform page)
        {
            _lobby.PageHeader(page, "Rehber", out TMP_Text sub, out _coins);
            sub.gameObject.SetActive(false);
            RectTransform tabsHolder = UiKit.Node("TabsHolder", page);
            UiKit.Column(tabsHolder, 0f, 16f, 0f, 4f);
            new UiKit.Tabs(tabsHolder, new[] { "Oynanış", "Skiller", "Evrimler", "Karakter" }, ShowTab);
            RectTransform body = LobbyPanel.PageBody(page);
            _pages = new RectTransform[4];
            _lists = new RectTransform[4];
            for (int i = 0; i < 4; i++)
            {
                _pages[i] = UiKit.Stretch("Page_" + i, body);
                _lists[i] = UiKit.ScrollColumn(_pages[i], 10f, 16f, 4f, 16f, out _);
            }
            ShowTab(0);
        }

        private void ShowTab(int tab)
        {
            for (int i = 0; i < _pages.Length; i++)
            {
                _pages[i].gameObject.SetActive(i == tab);
                if (i == tab) _lists[i].anchoredPosition = Vector2.zero; // sekme değişince başa
            }
        }

        // ---------------------------------------------------------------- sekmeler

        private static readonly (string title, string body)[] HowTo =
        {
            ("Ye, büyü", "Tek yaptığın hareket etmek. Kendinden küçük her şeyi yutarak büyürsün; senden büyük şeyler seni durdurur."),
            ("Seviye ve kartlar", "Yediğin her şey XP verir. Seviye atlayınca 3 karttan birini seçersin. En fazla 3 aktif + 3 pasif skill, her biri en fazla Sv.5."),
            ("Evrimler", "Bir aktif skill'i MAX yap ve evrim eşini al: evrim kendiliğinden gelir, slot harcamaz."),
            ("Polis ve boss'lar", "Büyüdükçe baskı artar. Belirli seviyelerde boss gelir; sonuncusunu yutarsan run'ı kazanırsın."),
            ("Coin ve Market", "Run'da topladığın coin kasaya girer: ölünce yarısı, kazanınca hepsi. Kasadaki coin'le Market'ten kalıcı güç ve karakter alırsın."),
        };

        private void FillHowTo(RectTransform list)
        {
            Clear(list);
            foreach (var (title, body) in HowTo)
            {
                RectTransform face = UiKit.Card(list, Cream, 18f);
                UiKit.Column(face, 4f, 14f, 12f, 14f);
                UiKit.Text(face, title, 18f, Ink, UiKit.Font.Display);
                UiKit.Text(face, body, 13f, Muted, UiKit.Font.Regular, wrap: true);
            }
            MapsCard(list);
        }

        // Harita sırası ve açılma koşulları (MapSelection).
        private static void MapsCard(RectTransform list)
        {
            RectTransform face = UiKit.Card(list, Cream, 18f);
            UiKit.Column(face, 8f, 14f, 12f, 14f);
            UiKit.Text(face, "Haritalar", 18f, Ink, UiKit.Font.Display);
            UiKit.Text(face, "Sırayla açılır: bir haritayı bir kez kazanınca sıradaki açılır. Ana ekrandaki harita tuşuyla geçersin.",
                13f, Muted, UiKit.Font.Regular, wrap: true);
            for (int i = 0; i < MapSelection.Count; i++)
            {
                bool open = MapSelection.IsUnlocked(i);
                RectTransform row = UiKit.Node(MapSelection.Label(i), face);
                UiKit.Row(row, 8f);
                RectTransform badge = UiKit.Node("Badge", row);
                UiKit.Shape(badge, Circle, open ? Green : Ink);
                UiKit.Size(badge, 26f, 26f);
                UiKit.Place((RectTransform)UiKit.IconImage(badge, open ? "Check" : "Lock", 14f, open ? Color.white : Mustard).transform,
                    new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(14f, 14f));
                RectTransform lines = UiKit.Node("Lines", row);
                UiKit.Column(lines, -2f, 0f, 0f, 0f, TextAnchor.MiddleLeft);
                UiKit.Size(lines, flexW: 1f);
                UiKit.Text(lines, $"{i + 1}. {MapSelection.Name(i)}", 15f, Ink);
                UiKit.Text(lines, i == 0 ? "Baştan açık" : MapSelection.Requirement(i), 12f, open ? GreenText : Muted, UiKit.Font.Regular, wrap: true);
            }
        }

        private void FillSkills(RectTransform list)
        {
            Clear(list);
            BuildFilters(list);
            UpgradeData[] all = UpgradeSystem.Instance != null ? UpgradeSystem.Instance.AllUpgrades : null;
            if (all == null) return;
            MetaProgression meta = MetaProgression.Instance;
            SkillKind[] order = { SkillKind.Active, SkillKind.Passive, SkillKind.Rare };
            foreach (SkillKind kind in order)
                foreach (UpgradeData u in all)
                {
                    if (u == null || u.IsEvolution || u.Kind != kind) continue;
                    bool locked = meta != null && SkillUnlocks.IsLocked(u.Id) && !meta.IsSkillUnlocked(u.Id);
                    if (!PassesFilter(u, locked)) continue;
                    SkillCard(list, u, locked, meta);
                }
        }

        private bool PassesFilter(UpgradeData u, bool locked)
        {
            switch (_filter)
            {
                case 1: return u.Kind == SkillKind.Active;
                case 2: return u.Kind == SkillKind.Passive;
                case 3: return u.Kind == SkillKind.Rare;
                case 4: return locked;
                default: return true;
            }
        }

        private void BuildFilters(RectTransform list)
        {
            string[] names = { "Hepsi", "Aktif", "Pasif", "Nadir", "Kilitli" };
            RectTransform row = UiKit.Node("Filters", list);
            UiKit.Row(row, 6f);
            _filterBg = new Image[names.Length];
            _filterText = new TMP_Text[names.Length];
            for (int i = 0; i < names.Length; i++)
            {
                int index = i;
                RectTransform chip = UiKit.Node(names[i], row);
                _filterBg[i] = UiKit.Shape(chip, Round, Cream, 10f);
                _filterBg[i].raycastTarget = true;
                UiKit.Row(chip, 0f, 10f, 0f, TextAnchor.MiddleCenter);
                UiKit.Size(chip, h: 36f);
                _filterText[i] = UiKit.Text(chip, names[i], 13f, Ink, UiKit.Font.Body, TextAlignmentOptions.Center);
                var b = chip.gameObject.AddComponent<Button>();
                b.targetGraphic = _filterBg[i];
                b.transition = Selectable.Transition.None;
                b.onClick.AddListener(() => { _filter = index; FillSkills(_lists[1]); });
            }
            for (int i = 0; i < names.Length; i++)
            {
                bool on = i == _filter;
                _filterBg[i].color = on ? Ink : Cream;
                _filterText[i].color = on ? Mustard : Ink;
            }
        }

        // Kapalı: ad, tür, kısa açıklama. Dokununca: her seviye, evrim eşi, kilit koşulu.
        private void SkillCard(RectTransform list, UpgradeData u, bool locked, MetaProgression meta)
        {
            bool open = _open.Contains(u.Id);
            Button card = UiKit.Button(list, locked ? Sand : Cream, () =>
            {
                if (!_open.Remove(u.Id)) _open.Add(u.Id);
                FillSkills(_lists[1]);
            }, out RectTransform face, 18f, 3f, 4f, u.Id);
            UiKit.Column(face, 4f, 12f, 10f, 12f);

            RectTransform head = UiKit.Node("Head", face);
            UiKit.Row(head, 8f);
            TMP_Text name = UiKit.Text(head, u.DisplayName, 16f, Ink);
            UiKit.Size(name, flexW: 1f);
            if (locked) UiKit.Pill(head, "KİLİTLİ", Ink, Cream);
            UiKit.Pill(head, MarketPanel.KindName(u.Kind), MarketPanel.KindBg(u.Kind), MarketPanel.KindInk(u.Kind));
            UiKit.IconImage(head, "Forward", 14f, Faint).rectTransform.localRotation =
                Quaternion.Euler(0f, 0f, open ? -90f : 0f);

            UiKit.Text(face, u.Description, 13f, Muted, UiKit.Font.Regular, wrap: true);
            if (!open) return;

            var sb = new StringBuilder();
            if (u.MaxLevel > 1)
                for (int level = 1; level <= u.MaxLevel; level++)
                {
                    if (level > 1) sb.Append('\n');
                    sb.Append($"<color={Accent}>Sv.{level}</color>  {u.GetDescriptionForLevel(level)}");
                }
            if (sb.Length > 0)
            {
                TMP_Text levels = UiKit.Text(face, sb.ToString(), 12f, Hex(0x3E2F52), UiKit.Font.Regular, wrap: true);
                levels.lineSpacing = 6f;
            }

            SkillEvolutionData evo = EvolutionOf(u);
            if (evo != null) Callout(face, $"{UiGlyphs.Star} Evrim: {evo.Output.DisplayName} · {Recipe(evo)}", UiTheme.Gold);

            if (meta != null && SkillUnlocks.TryGet(u.Id, out SkillUnlocks.Entry entry))
            {
                if (!locked) Callout(face, $"Açıldı: {entry.Text}", Hex(0xD9F2E3));
                else
                {
                    int value = meta.GetStat(entry.Stat);
                    string p = SkillUnlocks.ProgressText(entry, value);
                    Callout(face, $"Açmak için: {entry.Text}{(p.Length > 0 ? " · " + p : "")}", Sand);
                    if (entry.Target > 1) UiKit.SetBar(UiKit.Bar(face, 8f, Track, Green), (float)value / entry.Target);
                }
            }
        }

        private void FillEvolutions(RectTransform list)
        {
            Clear(list);
            UiKit.Text(list, "Aktif skill'i MAX yap, eşini al: evrim kendiliğinden gelir, slot harcamaz. Kartlardaki yıldızlı not evrim eşini gösterir.",
                13f, Muted, UiKit.Font.Regular, wrap: true);
            IReadOnlyList<SkillEvolutionData> evos = EvolutionSystem.Instance != null ? EvolutionSystem.Instance.Evolutions : null;
            if (evos == null) return;
            foreach (SkillEvolutionData evo in evos)
            {
                if (evo == null || evo.Output == null || evo.InputA == null || evo.InputB == null) continue;
                RectTransform face = UiKit.Card(list, Cream, 18f);
                UiKit.Column(face, 4f, 14f, 12f, 14f);
                RectTransform head = UiKit.Node("Head", face);
                UiKit.Row(head, 8f);
                TMP_Text title = UiKit.Text(head, $"{UiGlyphs.Star} {evo.Output.DisplayName}", 18f, Ink, UiKit.Font.Display);
                UiGlyphs.Apply(title);
                UiKit.Size(title, flexW: 1f);
                UiKit.Pill(head, "EVRİM", Mustard, Ink);
                Callout(face, Recipe(evo), UiTheme.Gold);
                UiKit.Text(face, evo.Output.Description, 13f, Muted, UiKit.Font.Regular, wrap: true);
                string who = CharacterFor(evo);
                if (who != null) UiKit.Text(face, $"En kolay: {who}", 12f, Faint, UiKit.Font.Body);
            }
        }

        private void FillCharacters(RectTransform list)
        {
            Clear(list);
            CharacterData[] characters = _lobby.Characters;
            if (characters == null) return;
            MetaProgression meta = MetaProgression.Instance;
            var sb = new StringBuilder();
            foreach (CharacterData c in characters)
            {
                if (c == null) continue;
                bool unlocked = meta == null || meta.IsCharacterUnlocked(c);
                RectTransform face = UiKit.Card(list, unlocked ? Cream : Sand, 18f);
                UiKit.Row(face, 12f, 12f, 12f).childAlignment = TextAnchor.UpperLeft;

                RectTransform art = UiKit.Node("Art", face);
                UiKit.Size(art, 72f, 72f);
                Image portrait = UiKit.Shape(UiKit.Stretch(UiKit.Node("Portrait", art)), c.Icon, unlocked ? Color.white : new Color(1f, 1f, 1f, 0.55f));
                portrait.preserveAspect = true;

                RectTransform text = UiKit.Node("Text", face);
                UiKit.Column(text, 4f, 0f, 0f, 0f, TextAnchor.UpperLeft);
                UiKit.Size(text, flexW: 1f);
                RectTransform head = UiKit.Node("Head", text);
                UiKit.Row(head, 8f);
                TMP_Text name = UiKit.Text(head, c.DisplayName, 20f, Ink, UiKit.Font.Display);
                UiKit.Size(name, flexW: 1f);
                UiKit.Pill(head, unlocked ? "AÇIK" : "KİLİTLİ", unlocked ? Green : Ink, unlocked ? Color.white : Cream);

                sb.Clear();
                sb.Append(c.Description);
                if (c.StartingWeapon != null) sb.Append($"\n<color={Accent}>Silah:</color> {c.StartingWeapon.DisplayName} Sv.{c.StartingWeaponLevel}");
                if (c.StartingUpgrade != null) sb.Append($"\n<color={Accent}>Başlangıç:</color> {c.StartingUpgrade.DisplayName} Sv.{c.StartingUpgradeLevel}");
                if (c.FavoredUpgrade != null) sb.Append($"\n<color={Accent}>Favori:</color> {c.FavoredUpgrade.DisplayName} (kartta {c.FavoredWeightMultiplier:0} kat sık)");
                SkillEvolutionData evo = EvolutionOf(c.FavoredUpgrade);
                if (evo != null) sb.Append($"\n<color={Accent}>{UiGlyphs.Star} Hedef evrim:</color> {evo.Output.DisplayName}");
                TMP_Text body = UiKit.Text(text, sb.ToString(), 12f, Muted, UiKit.Font.Regular, wrap: true);
                UiGlyphs.Apply(body);
                body.lineSpacing = 4f;

                if (!unlocked && meta != null)
                {
                    if (c.MarketPrice > 0 && !meta.IsCharacterPurchased(c))
                        Callout(text, $"Karakterler sayfasında {c.MarketPrice:N0} coin", Sand);
                    else if (c.RequiredCompletedRuns > 0)
                    {
                        int done = c.RequiredCompletedRuns - meta.CharacterRunsLeft(c);
                        Callout(text, $"{c.RequiredCompletedRuns} run bitir ({done}/{c.RequiredCompletedRuns}). Ölüm de sayılır.", Sand);
                        UiKit.SetBar(UiKit.Bar(text, 8f, Track, Green), (float)done / c.RequiredCompletedRuns);
                    }
                }
            }
        }

        // ---------------------------------------------------------------- yardımcılar

        // Renkli zeminli kısa not (evrim tarifi, kilit koşulu).
        private static void Callout(Transform parent, string text, Color bg)
        {
            RectTransform box = UiKit.Node("Callout", parent);
            UiKit.Shape(box, Round, bg, 12f);
            UiKit.Column(box, 0f, 10f, 7f, 7f, TextAnchor.MiddleLeft);
            TMP_Text t = UiKit.Text(box, text, 12f, Ink, UiKit.Font.Body, wrap: true);
            UiGlyphs.Apply(t);
        }

        private static void Clear(RectTransform list)
        {
            for (int i = list.childCount - 1; i >= 0; i--) { GameObject old = list.GetChild(i).gameObject; old.SetActive(false); Destroy(old); } // menüde, açılışta
        }

        private static SkillEvolutionData EvolutionOf(UpgradeData skill)
        {
            if (skill == null || EvolutionSystem.Instance == null) return null;
            foreach (SkillEvolutionData evo in EvolutionSystem.Instance.Evolutions)
                if (evo != null && evo.Output != null && (evo.InputA == skill || evo.InputB == skill)) return evo;
            return null;
        }

        private static string Recipe(SkillEvolutionData evo)
        {
            int b = evo.InputBRequiredLevel;
            string bLevel = b >= evo.InputB.MaxLevel ? "MAX" : b <= 1 ? "herhangi seviye" : $"Sv.{b}+";
            return $"{evo.InputA.DisplayName} MAX + {evo.InputB.DisplayName} {bLevel}";
        }

        private string CharacterFor(SkillEvolutionData evo)
        {
            CharacterData[] characters = _lobby.Characters;
            if (characters == null) return null;
            foreach (CharacterData c in characters)
                if (c != null && (c.FavoredUpgrade == evo.InputA || c.FavoredUpgrade == evo.InputB)) return c.DisplayName;
            return null;
        }
    }
}
