using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using BlobSurvivor.Data;
using BlobSurvivor.Systems;
using BlobSurvivor.Systems.Meta;
using static BlobSurvivor.UI.UiTheme;

namespace BlobSurvivor.UI
{
    // Menünün MARKET sayfası (LobbyPanel kurar: Attach). İki sekme: GÜÇLER (kalıcı güçlendiriciler, kategorili;
    // satır: ikon, ad, etki, seviye çentikleri, sağda fiyat tuşu) ve SKİLL KİLİTLERİ (oynayarak açılan skiller:
    // koşul + ilerleme; satılmaz). Karakterler KARAKTERLER sayfasında satılır. Coin yetmezse coin çipi sallanır.
    // Sahnedeki eski Market objesi gizlenir; bileşen sadece sahne referansı için orada.
    public class MarketPanel : MonoBehaviour
    {
        // GÜÇLER: kategori başlığı + satırlar (eski statlar ve güçlendiriciler bir arada).
        private struct PowerItem
        {
            public string Header;
            public MetaStatType? Stat;
            public PowerUpDef PowerUp;
            public string Icon;
            public Color Tint;
        }

        private static readonly Color Pink = Hex(0xFFD6CF), Blue = Hex(0xD6E4F5), Yellow = Hex(0xFFE9A8), Purple = Hex(0xE3D6F0);

        private static readonly PowerItem[] PowerLayout =
        {
            new PowerItem { Header = "SAVUNMA" },
            new PowerItem { Stat = MetaStatType.MaxHealth, Icon = "Heart", Tint = Pink },
            new PowerItem { PowerUp = PowerUps.Armor, Icon = "Shield", Tint = Blue },
            new PowerItem { PowerUp = PowerUps.Regen, Icon = "Heart", Tint = Hex(0xD9F2E3) },
            new PowerItem { PowerUp = PowerUps.ThickSkin, Icon = "Shield", Tint = Yellow },
            new PowerItem { Header = "BÜYÜME VE YEME" },
            new PowerItem { Stat = MetaStatType.Speed, Icon = "Bolt", Tint = Yellow },
            new PowerItem { Stat = MetaStatType.MassGain, Icon = "Plus", Tint = Hex(0xD9F2E3) },
            new PowerItem { PowerUp = PowerUps.WideMouth, Icon = "Mouth", Tint = Pink },
            new PowerItem { PowerUp = PowerUps.DigestResist, Icon = "Bolt", Tint = Blue },
            new PowerItem { PowerUp = PowerUps.Magnet, Icon = "Magnet", Tint = Blue },
            new PowerItem { Header = "EKONOMİ" },
            new PowerItem { Stat = MetaStatType.CoinGain, Icon = "Coins", Tint = Yellow },
            new PowerItem { Stat = MetaStatType.XpMultiplier, Icon = "Star", Tint = Purple },
            new PowerItem { Header = "ZORLUK" },
            new PowerItem { PowerUp = PowerUps.Curse, Icon = "Skull", Tint = Purple },
        };

        private class Row
        {
            public MetaStatType Type;
            public PowerUpDef PowerUp;
            public UpgradeData Skill;
            public RectTransform Rect;
            public TMP_Text Detail, Price, Status;
            public Image[] Pips;
            public Image BuyFill, StatusBg;
            public GameObject Buy, Max, Coin;
            public RectTransform Progress, ProgressFill;
            public TMP_Text ProgressText;
        }

        private readonly List<Row> _rows = new List<Row>();
        private LobbyPanel _lobby;
        private RectTransform _root, _coinChip;
        private RectTransform[] _tabPages;
        private TMP_Text _coins;
        private TMP_Text _resetText;
        private RectTransform _resetRow;
        private float _resetArmedUntil = -1f;

        // LobbyPanel sayfayı kurdurur; dönen kök sayfa açıp kapanır.
        public RectTransform Attach(RectTransform page, LobbyPanel lobby)
        {
            _lobby = lobby;
            _root = page;
            gameObject.SetActive(false); // sahnedeki eski Market düzeni
            lobby.PageHeader(page, "Market", out TMP_Text sub, out _coins);
            sub.gameObject.SetActive(false);
            _coinChip = (RectTransform)_coins.transform.parent;

            RectTransform tabsHolder = UiKit.Node("TabsHolder", page);
            UiKit.Column(tabsHolder, 0f, 16f, 0f, 4f);
            new UiKit.Tabs(tabsHolder, new[] { "Güçler", "Skill kilitleri" }, ShowTab);

            RectTransform body = LobbyPanel.PageBody(page);
            _tabPages = new[] { UiKit.Stretch("Powers", body), UiKit.Stretch("Skills", body) };
            BuildPowers(UiKit.ScrollColumn(_tabPages[0], 10f, 16f, 4f, 16f, out _));
            BuildSkills(UiKit.ScrollColumn(_tabPages[1], 10f, 16f, 4f, 16f, out _));
            ShowTab(0);
            return page;
        }

        public void Show() => Refresh();

        private void ShowTab(int tab)
        {
            for (int i = 0; i < _tabPages.Length; i++) _tabPages[i].gameObject.SetActive(i == tab);
        }

        // Alınabilir (coin'i yeten, MAX olmayan) bir güç var mı: sekme çubuğundaki kırmızı nokta.
        public static bool HasAffordable(MetaProgression meta)
        {
            foreach (PowerItem item in PowerLayout)
            {
                if (item.PowerUp != null && !meta.IsMaxed(item.PowerUp) && meta.GetCost(item.PowerUp) <= meta.Credit) return true;
                if (item.Stat.HasValue && !meta.IsPurchased(item.Stat.Value) && meta.GetCost(item.Stat.Value) <= meta.Credit) return true;
            }
            return false;
        }

        // ---------------------------------------------------------------- satın alma

        private void Purchase(Row row)
        {
            MetaProgression meta = MetaProgression.Instance;
            if (meta == null) return;
            bool bought;
            if (row.PowerUp != null)
            {
                if (meta.IsMaxed(row.PowerUp)) return;
                bought = meta.TryPurchase(row.PowerUp);
            }
            else
            {
                if (meta.IsPurchased(row.Type)) return;
                bought = meta.TryPurchase(row.Type);
            }
            _lobby.StartCoroutine(bought ? Punch(row.Rect, 1.05f) : LobbyPanel.Shake(_coinChip));
        }

        // GÜÇLER sonunda: hepsini sıfırla, coin'in tamamı geri. İki dokunuş: ilki onay sorar, 3 sn içinde ikincisi sıfırlar.
        private void ResetPowerUps()
        {
            MetaProgression meta = MetaProgression.Instance;
            if (meta == null || meta.PowerUpSpent() <= 0) return;
            if (Time.unscaledTime >= _resetArmedUntil)
            {
                _resetArmedUntil = Time.unscaledTime + 3f;
                _lobby.StartCoroutine(Punch(_resetRow, 1.04f));
                _lobby.StartCoroutine(DisarmReset());
                Refresh();
                return;
            }
            _resetArmedUntil = -1f;
            meta.RefundPowerUps();
        }

        private IEnumerator DisarmReset()
        {
            yield return new WaitForSecondsRealtime(3.05f);
            Refresh();
        }

        // ---------------------------------------------------------------- yenileme

        public void Refresh()
        {
            MetaProgression meta = MetaProgression.Instance;
            if (_root == null || meta == null) return;
            _coins.text = $"{meta.Credit:N0}";
            foreach (Row row in _rows)
            {
                if (row.Skill != null) RefreshSkillRow(row, meta);
                else if (row.PowerUp != null) RefreshPowerUpRow(row, meta);
                else RefreshStatRow(row, meta);
            }
            int spent = meta.PowerUpSpent();
            bool armed = Time.unscaledTime < _resetArmedUntil;
            _resetText.text = spent <= 0 ? "Sıfırlanacak güç yok"
                : armed ? $"EMİN MİSİN? Dokun: +{spent:N0} coin geri"
                : $"Güçleri sıfırla · +{spent:N0} coin geri gelir";
            _resetText.color = armed ? Tomato : Faint;
        }

        private void RefreshStatRow(Row row, MetaProgression meta)
        {
            int level = StatLevelOf(row.Type, meta);
            bool oneShot = row.Type == MetaStatType.XpMultiplier;
            SetPips(row, oneShot ? (meta.IsPurchased(row.Type) ? 1 : 0) : level);
            row.Detail.text = StatDetailOf(row.Type, meta);
            SetBuy(row, meta.IsPurchased(row.Type), meta.GetCost(row.Type), meta.Credit, oneShot ? "ALINDI" : "MAX");
        }

        private void RefreshPowerUpRow(Row row, MetaProgression meta)
        {
            PowerUpDef def = row.PowerUp;
            int level = meta.GetLevel(def);
            SetPips(row, level);
            row.Detail.text = level > 0 ? $"{def.PerLevelText} · şu an {def.TotalText(meta.GetValue(def))}" : def.PerLevelText;
            SetBuy(row, meta.IsMaxed(def), meta.GetCost(def), meta.Credit, "MAX");
        }

        private static void SetPips(Row row, int level)
        {
            for (int i = 0; i < row.Pips.Length; i++) row.Pips[i].color = i < level ? Tomato : Track;
        }

        private static void SetBuy(Row row, bool done, int cost, int credit, string doneText)
        {
            row.Buy.SetActive(!done);
            row.Max.SetActive(done);
            if (done) { row.Status.text = doneText; return; }
            bool affordable = credit >= cost;
            row.BuyFill.color = affordable ? Mustard : UiTheme.Disabled;
            row.Price.color = affordable ? Ink : DisabledInk;
            row.Price.text = $"{cost:N0}";
        }

        private void RefreshSkillRow(Row row, MetaProgression meta)
        {
            bool locked = SkillUnlocks.TryGet(row.Skill.Id, out SkillUnlocks.Entry entry);
            bool unlocked = !locked || meta.IsSkillUnlocked(row.Skill.Id);
            row.Progress.gameObject.SetActive(locked && !unlocked && entry.Target > 1);
            if (!locked)
            {
                SetStatus(row, "AÇIK", Green, Color.white);
                row.Detail.text = row.Skill.Description;
                return;
            }
            if (unlocked)
            {
                SetStatus(row, "AÇILDI", Green, Color.white);
                row.Detail.text = entry.Text;
                return;
            }
            int value = meta.GetStat(entry.Stat);
            SetStatus(row, "KİLİTLİ", Ink, Cream);
            row.Detail.text = entry.Text;
            UiKit.SetBar(row.ProgressFill, (float)value / entry.Target);
            row.ProgressText.text = SkillUnlocks.ProgressText(entry, value);
        }

        private static void SetStatus(Row row, string text, Color bg, Color ink)
        {
            row.StatusBg.color = bg;
            row.Status.color = ink;
            row.Status.text = text;
        }

        // ---------------------------------------------------------------- düzen (bir kez)

        private void BuildPowers(RectTransform list)
        {
            foreach (PowerItem item in PowerLayout)
            {
                if (item.Header != null) { UiKit.Section(list, item.Header); continue; }
                string name = item.PowerUp != null ? item.PowerUp.Name : StatNameOf(item.Stat.Value);
                int max = item.PowerUp != null ? item.PowerUp.MaxLevel : item.Stat == MetaStatType.XpMultiplier ? 1 : MetaProgression.MaxStatLevel;
                Row row = PowerRow(list, name, item.Icon, item.Tint, max);
                row.PowerUp = item.PowerUp;
                if (item.Stat.HasValue) row.Type = item.Stat.Value;
            }
            Button reset = UiKit.Button(list, Paper, ResetPowerUps, out RectTransform face, 14f, 2f, 0f, "Reset");
            ((Image)reset.targetGraphic).color = Hex(0xB9A88C);
            UiKit.Size(reset, h: 46f);
            _resetText = UiKit.Text(face, "", 13f, Faint, UiKit.Font.Body, TextAlignmentOptions.Center);
            UiKit.Stretch(_resetText.rectTransform);
            _resetRow = (RectTransform)reset.transform;
        }

        private Row PowerRow(RectTransform list, string name, string icon, Color tint, int maxLevel)
        {
            var row = new Row();
            RectTransform face = UiKit.Card(list, Cream, 18f);
            row.Rect = (RectTransform)face.parent;
            UiKit.Row(face, 10f, 10f, 10f);

            RectTransform tile = UiKit.Node("Icon", face);
            UiKit.Shape(tile, Round, tint, 14f);
            UiKit.Size(tile, 48f, 48f);
            Image img = UiKit.IconImage(tile, icon, 26f, Ink);
            UiKit.Place(img.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(26f, 26f));

            RectTransform text = UiKit.Node("Text", face);
            UiKit.Column(text, 3f, 0f, 0f, 0f, TextAnchor.MiddleLeft).childForceExpandWidth = true;
            UiKit.Size(text, flexW: 1f);
            UiKit.Text(text, name, 16f, Ink);
            row.Detail = UiKit.Text(text, "", 12f, Muted, UiKit.Font.Regular, wrap: true);
            row.Pips = UiKit.Pips(text, maxLevel);
            ((RectTransform)row.Pips[0].transform.parent).GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.MiddleLeft;

            RectTransform action = UiKit.Node("Action", face);
            UiKit.Size(action, 84f, 48f);
            Button buy = UiKit.Button(action, Mustard, () => Purchase(row), out RectTransform buyFace, 14f, 2f, 3f, "Buy");
            UiKit.Stretch((RectTransform)buy.transform);
            row.Buy = buy.gameObject;
            row.BuyFill = buyFace.GetComponent<Image>();
            UiKit.Row(buyFace, 4f, 0f, 0f, TextAnchor.MiddleCenter);
            row.Coin = UiKit.CoinImage(buyFace, 20f).gameObject;
            row.Price = UiKit.Text(buyFace, "", 15f, Ink, UiKit.Font.Body, TextAlignmentOptions.Center);

            RectTransform max = UiKit.Stretch(UiKit.Node("Max", action), 0f, 2f, 0f, 2f);
            UiKit.Shape(max, Round, Green, 14f);
            row.Status = UiKit.Text(max, "MAX", 15f, Color.white, UiKit.Font.Body, TextAlignmentOptions.Center);
            UiKit.Stretch(row.Status.rectTransform);
            row.Max = max.gameObject;
            _rows.Add(row);
            return row;
        }

        private void BuildSkills(RectTransform list)
        {
            UiKit.Text(list, "Skiller coin'le alınmaz: koşulu oynayarak yerine getirince kart havuzuna girer.", 13f, Muted,
                UiKit.Font.Regular, wrap: true);
            List<UpgradeData> skills = SkillsForMarket();
            UiKit.Section(list, "OYNAYARAK AÇILANLAR");
            foreach (UpgradeData u in skills)
                if (SkillUnlocks.IsLocked(u.Id)) SkillRow(list, u);
            UiKit.Section(list, "BAŞTAN AÇIK");
            foreach (UpgradeData u in skills)
                if (!SkillUnlocks.IsLocked(u.Id)) SkillRow(list, u);
        }

        private void SkillRow(RectTransform list, UpgradeData skill)
        {
            var row = new Row { Skill = skill };
            RectTransform face = UiKit.Card(list, Cream, 18f);
            row.Rect = (RectTransform)face.parent;
            UiKit.Column(face, 4f, 12f, 10f, 12f);

            RectTransform head = UiKit.Node("Head", face);
            UiKit.Row(head, 8f);
            TMP_Text name = UiKit.Text(head, skill.DisplayName, 16f, Ink);
            UiKit.Size(name, flexW: 1f);
            UiKit.Pill(head, KindName(skill.Kind), KindBg(skill.Kind), KindInk(skill.Kind));
            RectTransform status = UiKit.Node("Status", head);
            row.StatusBg = UiKit.Shape(status, Round, Green, 8f);
            UiKit.Row(status, 0f, 8f, 3f, TextAnchor.MiddleCenter);
            row.Status = UiKit.Text(status, "", 11f, Color.white, UiKit.Font.Body, TextAlignmentOptions.Center);

            row.Detail = UiKit.Text(face, "", 13f, Muted, UiKit.Font.Regular, wrap: true);
            RectTransform progress = UiKit.Node("Progress", face);
            UiKit.Row(progress, 8f).childForceExpandHeight = false;
            row.Progress = progress;
            row.ProgressFill = UiKit.Bar(progress, 8f, Track, Green);
            UiKit.Size(row.ProgressFill.parent, flexW: 1f);
            row.ProgressText = UiKit.Text(progress, "", 12f, GreenText, UiKit.Font.Body, TextAlignmentOptions.Right);
            _rows.Add(row);
        }

        // ---------------------------------------------------------------- yardımcılar

        public static string KindName(SkillKind k) => k == SkillKind.Active ? "AKTİF" : k == SkillKind.Rare ? "NADİR" : "PASİF";
        public static Color KindBg(SkillKind k) => k == SkillKind.Active ? ActiveBg : k == SkillKind.Rare ? RareBg : PassiveBg;
        public static Color KindInk(SkillKind k) => k == SkillKind.Active ? ActiveInk : k == SkillKind.Rare ? RareInk : PassiveInk;

        // Kart havuzundaki skiller (evrimler hariç); kilitliler koşul sırasıyla.
        private static List<UpgradeData> SkillsForMarket()
        {
            var list = new List<UpgradeData>();
            UpgradeData[] all = UpgradeSystem.Instance != null ? UpgradeSystem.Instance.AllUpgrades : null;
            if (all == null) return list;
            foreach (UpgradeData u in all)
                if (u != null && !u.IsEvolution) list.Add(u);
            list.Sort((a, b) => LockOrder(a.Id).CompareTo(LockOrder(b.Id)));
            return list;
        }

        private static int LockOrder(string id)
        {
            for (int i = 0; i < SkillUnlocks.Locked.Length; i++)
                if (SkillUnlocks.Locked[i].Id == id) return i;
            return SkillUnlocks.Locked.Length;
        }

        private static int StatLevelOf(MetaStatType type, MetaProgression meta)
        {
            switch (type)
            {
                case MetaStatType.Speed: return meta.SpeedLevel;
                case MetaStatType.MaxHealth: return meta.MaxHealthLevel;
                case MetaStatType.MassGain: return meta.MassGainLevel;
                case MetaStatType.CoinGain: return meta.CoinGainLevel;
                default: return 0;
            }
        }

        private static string StatNameOf(MetaStatType type)
        {
            switch (type)
            {
                case MetaStatType.Speed: return "Hız";
                case MetaStatType.MaxHealth: return "Max Can";
                case MetaStatType.MassGain: return "Kütle Kazancı";
                case MetaStatType.CoinGain: return "Coin Kazancı";
                case MetaStatType.XpMultiplier: return "XP Çarpanı";
                default: return type.ToString();
            }
        }

        private static string StatDetailOf(MetaStatType type, MetaProgression meta)
        {
            switch (type)
            {
                case MetaStatType.Speed: return Stacked($"+%{meta.SpeedBonusPerLevel * 100f:0} hareket hızı", meta.SpeedBonus * 100f, "%");
                case MetaStatType.MaxHealth: return Stacked($"+{meta.MaxHealthBonusPerLevel:0} max can", meta.MaxHealthBonus, "");
                case MetaStatType.MassGain: return Stacked($"+%{meta.MassGainBonusPerLevel * 100f:0} kütle", meta.MassGainBonus * 100f, "%");
                case MetaStatType.CoinGain: return Stacked($"+%{meta.CoinGainBonusPerLevel * 100f:0} coin", meta.CoinGainBonus * 100f, "%");
                case MetaStatType.XpMultiplier:
                    string xp = $"Kalıcı +%{meta.XpMultiplierBonusValue * 100f:0} XP";
                    return meta.XpMultiplierPurchased ? xp : $"{xp} · tek sefer";
                default: return "";
            }
        }

        private static string Stacked(string perLevel, float total, string unit)
        {
            if (total <= 0f) return perLevel;
            string amount = unit == "%" ? $"+%{total:0}" : $"+{total:0}";
            return $"{perLevel} · şu an {amount}";
        }

        private static IEnumerator Punch(RectTransform rect, float peak)
        {
            const float duration = 0.22f;
            for (float t = 0f; t < duration; t += Time.unscaledDeltaTime)
            {
                float k = Mathf.Sin(t / duration * Mathf.PI);
                rect.localScale = Vector3.one * Mathf.Lerp(1f, peak, k);
                yield return null;
            }
            rect.localScale = Vector3.one;
        }
    }
}
