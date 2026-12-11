using TMPro;
using UnityEngine;
using UnityEngine.UI;
using BlobSurvivor.Systems.Social;
using static BlobSurvivor.UI.UiTheme;

namespace BlobSurvivor.UI
{
    // Menünün ROZET sayfası: profil kartı (Game Center fotoğrafı + adı, ROZET / REKOR / EN HIZLI, sıralama, arkadaş ekle)
    // ve rozet ızgarası (AchievementCatalog: açık olanlar altın, sayaçlılar ilerleme çubuğuyla, gizliler açılana kadar "???").
    // Sıra: önce açılanlar, sonra ilerlemesi en yüksek olanlar. Kendi hesap sistemimiz yok; kimlik Game Center'ın.
    public class ProfilePage : MonoBehaviour
    {
        private LobbyPanel _lobby;
        private TMP_Text _coins, _name, _status, _badges, _best, _fastest, _primary;
        private AvatarView _avatar;
        private RectTransform _grid;

        public static ProfilePage Create(RectTransform page, LobbyPanel lobby)
        {
            ProfilePage p = page.gameObject.AddComponent<ProfilePage>();
            p._lobby = lobby;
            p.Build(page);
            return p;
        }

        public void Show()
        {
            Refresh();
            FillBadges();
        }

        private void Build(RectTransform page)
        {
            _lobby.PageHeader(page, "Profil", out TMP_Text sub, out _coins);
            sub.gameObject.SetActive(false);
            RectTransform list = UiKit.ScrollColumn(LobbyPanel.PageBody(page), 12f, 16f, 4f, 16f, out _);

            // Profil kartı
            RectTransform card = UiKit.Card(list, Cream, 18f);
            UiKit.Column(card, 10f, 12f, 12f, 12f);
            RectTransform who = UiKit.Node("Who", card);
            UiKit.Row(who, 12f);
            RectTransform holder = UiKit.Node("AvatarHolder", who);
            UiKit.Size(holder, 60f, 60f);
            RectTransform ring = UiKit.Stretch(UiKit.Node("Ring", holder), -3f, -3f, -3f, -3f);
            UiKit.Shape(ring, Circle, Ink);
            RectTransform fill = UiKit.Stretch(UiKit.Node("Fill", holder));
            UiKit.Shape(fill, Circle, UiTheme.Gold);
            _avatar = AvatarView.Create(holder, Vector2.zero, Dp(60f), _lobby.DefaultPortrait);
            RectTransform names = UiKit.Node("Names", who);
            UiKit.Column(names, 0f, 0f, 0f, 0f, TextAnchor.MiddleLeft);
            UiKit.Size(names, flexW: 1f);
            _name = UiKit.Text(names, "", 22f, Ink, UiKit.Font.Display);
            _status = UiKit.Text(names, "", 12f, Muted, UiKit.Font.Regular, wrap: true);
            UiKit.Size(UiKit.LabelButton(who, "SIRALAMA", 12f, Cream, Ink, () => AchievementTracker.Instance?.ShowLeaderboards(), out _, 12f, 3f), 92f, 38f);

            RectTransform stats = UiKit.Node("Stats", card);
            UiKit.Row(stats, 6f).childForceExpandWidth = true;
            _badges = Stat(stats, "ROZET");
            _best = Stat(stats, "REKOR");
            _fastest = Stat(stats, "EN HIZLI");

            RectTransform buttons = UiKit.Node("Buttons", card);
            UiKit.Row(buttons, 8f).childForceExpandWidth = true;
            Button primary = UiKit.LabelButton(buttons, "", 13f, Mustard, Ink, PrimaryAction, out _primary, 14f, 4f);
            UiKit.Size(primary, h: 48f, flexW: 1f);
            Button friends = UiKit.LabelButton(buttons, "ARKADAŞ EKLE", 13f, Cream, Ink, () => AchievementTracker.Instance?.ShowAddFriends(), out _, 14f, 4f);
            UiKit.Size(friends, h: 48f, flexW: 1f);

            RectTransform head = UiKit.Node("BadgesHead", list);
            UiKit.Row(head, 8f, 2f, 4f);
            TMP_Text title = UiKit.Text(head, "Rozetler", 22f, Ink, UiKit.Font.Display);
            UiKit.Size(title, flexW: 1f);
            UiKit.Text(head, "Açılanlar ve yakın olanlar önce", 12f, Faint, UiKit.Font.Body);

            _grid = UiKit.Node("Grid", list);
            var layout = _grid.gameObject.AddComponent<GridLayoutGroup>();
            layout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            layout.constraintCount = 2;
            layout.spacing = Vector2.one * Dp(10f);
            _grid.gameObject.AddComponent<GridFit>().CellHeight = Dp(132f);
        }

        private static TMP_Text Stat(RectTransform parent, string label)
        {
            RectTransform box = UiKit.Node(label, parent);
            UiKit.Shape(box, Round, Ink, 14f);
            UiKit.Column(box, 0f, 4f, 8f, 8f, TextAnchor.MiddleCenter);
            UiKit.Size(box, flexW: 1f);
            TMP_Text l = UiKit.Text(box, label, 11f, Lilac, UiKit.Font.Body, TextAlignmentOptions.Center);
            l.characterSpacing = 2f;
            return UiKit.Text(box, "-", 22f, Mustard, UiKit.Font.Display, TextAlignmentOptions.Center);
        }

        private static void PrimaryAction()
        {
            AchievementTracker t = AchievementTracker.Instance;
            if (t == null) return;
            if (t.IsSignedIn) t.ShowProfile();
            else t.SignIn();
        }

        private void Refresh()
        {
            AchievementTracker t = AchievementTracker.Instance;
            Systems.Meta.MetaProgression meta = Systems.Meta.MetaProgression.Instance;
            _coins.text = $"{(meta != null ? meta.Credit : 0):N0}";
            bool signedIn = t != null && t.IsSignedIn;
            _name.text = signedIn && !string.IsNullOrEmpty(t.PlayerName) ? t.PlayerName : "Misafir";
            _status.text = signedIn ? "Game Center ile bağlı" : "Game Center'a girilmedi · açılmazsa iPhone Ayarlar → Game Center";
            _primary.text = signedIn ? "PROFİLİ DÜZENLE" : "GAME CENTER'A GİR";
            _badges.text = t != null ? $"{t.UnlockedCount}/{Achievements.Count}" : "-";
            _best.text = t != null && t.BestScore > 0 ? $"{t.BestScore:N0}" : "-";
            float win = t != null ? t.BestWinSeconds : 0f;
            _fastest.text = win > 0f ? $"{(int)(win / 60f)}:{(int)(win % 60f):00}" : "-";
            _avatar.Refresh();
        }

        // ---------------------------------------------------------------- rozetler

        private void FillBadges()
        {
            for (int i = _grid.childCount - 1; i >= 0; i--) { GameObject old = _grid.GetChild(i).gameObject; old.SetActive(false); Destroy(old); } // menüde, açılışta
            AchievementTracker t = AchievementTracker.Instance;
            var order = new System.Collections.Generic.List<(AchievementCatalog.Entry e, bool done, float progress)>();
            foreach (AchievementCatalog.Entry e in AchievementCatalog.All)
            {
                bool done = t != null && t.IsUnlocked(e.Id);
                int value = t != null && e.Target > 0 ? t.CounterFor(e.Id) : -1;
                order.Add((e, done, value >= 0 ? Mathf.Clamp01((float)value / e.Target) : 0f));
            }
            // Açılanlar önce, sonra ilerlemesi yüksek olanlar (sıralama kararlı: katalog sırası korunur).
            order.Sort((a, b) =>
            {
                int k = b.done.CompareTo(a.done);
                if (k != 0) return k;
                k = b.progress.CompareTo(a.progress);
                return k != 0 ? k : System.Array.IndexOf(AchievementCatalog.All, a.e).CompareTo(System.Array.IndexOf(AchievementCatalog.All, b.e));
            });
            foreach (var (e, done, progress) in order) Badge(e, done, progress, t);
        }

        private void Badge(AchievementCatalog.Entry e, bool done, float progress, AchievementTracker t)
        {
            bool secret = e.Hidden && !done;
            RectTransform face = UiKit.Card(_grid, done ? Cream : Sand, 18f, 3f, 4f, e.Id);
            UiKit.Column(face, 2f, 8f, 8f, 8f, TextAnchor.UpperCenter);

            RectTransform medal = UiKit.Node("Medal", face);
            UiKit.Row(medal, 0f, 0f, 0f, TextAnchor.MiddleCenter);
            UiKit.Size(medal, h: 40f);
            RectTransform disc = UiKit.Node("Disc", medal);
            UiKit.Size(disc, 36f, 36f);
            UiKit.Shape(disc, Circle, done ? Ink : Hex(0xB9A88C));
            RectTransform inner = UiKit.Stretch(UiKit.Node("Inner", disc), 3f, 3f, 3f, 3f);
            UiKit.Shape(inner, Circle, done ? Mustard : secret ? Hex(0xE3D6F0) : Sand);
            string icon = done ? "Check" : secret ? "Question" : "Lock";
            Image img = UiKit.IconImage(inner, icon, 18f, done ? Ink : Faint);
            UiKit.Place(img.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(18f, 18f));

            UiKit.Text(face, secret ? "???" : e.Title, 14f, done ? Ink : Muted, UiKit.Font.Body, TextAlignmentOptions.Center, wrap: true);
            UiKit.Text(face, secret ? "Gizli rozet" : e.Condition, 11f, Muted, UiKit.Font.Regular, TextAlignmentOptions.Center, wrap: true);
            if (!done && !secret && e.Target > 0 && t != null)
            {
                int value = Mathf.Max(0, t.CounterFor(e.Id));
                UiKit.SetBar(UiKit.Bar(face, 6f, Track, Green), progress);
                UiKit.Text(face, $"{value:N0}/{e.Target:N0}", 11f, GreenText, UiKit.Font.Body, TextAlignmentOptions.Center);
            }
        }
    }
}
