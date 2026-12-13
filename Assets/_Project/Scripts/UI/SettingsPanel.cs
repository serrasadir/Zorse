using TMPro;
using UnityEngine;
using UnityEngine.UI;
using BlobSurvivor.Core;
using static BlobSurvivor.UI.UiTheme;

namespace BlobSurvivor.UI
{
    // Ayarlar: Müzik ve Efekt sesi (sürgü), Titreşim ve Mini harita (aç/kapa). Ana ekrandan (dişli) ve duraklatma menüsünden açılır.
    // Kök Canvas'ın üstünde karartma + ortada krem kart (menü teması); ilk açılışta kodla bir kez kurulur. Değerler GameSettings'te.
    public class SettingsPanel : MonoBehaviour
    {
        private static SettingsPanel s_instance;

        private Slider _music, _sfx;
        private TMP_Text _musicValue, _sfxValue;
        private Switch _vibration, _minimap;

        private class Switch
        {
            public Image Bg;
            public RectTransform Knob;
            public TMP_Text Text;

            public void Show(bool on)
            {
                Bg.color = on ? Green : Track;
                Text.text = on ? "AÇIK" : "KAPALI";
                Knob.anchorMin = Knob.anchorMax = Knob.pivot = new Vector2(on ? 1f : 0f, 0.5f);
                Knob.anchoredPosition = new Vector2(Dp(on ? -4f : 4f), 0f);
            }
        }

        public static void Open(Component anyUnderCanvas)
        {
            if (s_instance == null)
            {
                Canvas canvas = anyUnderCanvas.GetComponentInParent<Canvas>(true);
                if (canvas == null) return;
                var go = new GameObject("SettingsPanel", typeof(RectTransform));
                go.layer = canvas.gameObject.layer;
                s_instance = go.AddComponent<SettingsPanel>();
                s_instance.Build((RectTransform)canvas.rootCanvas.transform);
            }
            s_instance.transform.SetAsLastSibling();
            s_instance.Refresh();
            s_instance.gameObject.SetActive(true);
        }

        private void Close()
        {
            GameSettings.Save();
            gameObject.SetActive(false);
        }

        private void Refresh()
        {
            _music.SetValueWithoutNotify(GameSettings.MusicVolume);
            _sfx.SetValueWithoutNotify(GameSettings.SfxVolume);
            _musicValue.text = Percent(GameSettings.MusicVolume);
            _sfxValue.text = Percent(GameSettings.SfxVolume);
            _vibration.Show(GameSettings.Vibration);
            _minimap.Show(GameSettings.Minimap);
        }

        private static string Percent(float v) => $"%{Mathf.RoundToInt(v * 100f)}";

        // ---------------------------------------------------------------- düzen (bir kez)

        private void Build(RectTransform root)
        {
            var rect = (RectTransform)transform;
            rect.SetParent(root, false);
            UiKit.Stretch(rect);

            // Karartma: dokunmayı tutar, kartın dışına dokunmak kapatır. Kart kardeş (çocuğu olsa tıklama ona da çıkardı).
            RectTransform dim = UiKit.Stretch("Dim", rect);
            Image dimImage = UiKit.Solid(dim, Hex(0x2A1B3D, 0.7f));
            dimImage.raycastTarget = true;
            var dimButton = dim.gameObject.AddComponent<Button>();
            dimButton.transition = Selectable.Transition.None;
            dimButton.targetGraphic = dimImage;
            dimButton.onClick.AddListener(Close);

            RectTransform holder = UiKit.Node("Holder", rect);
            UiKit.Place(holder, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(330f, 0f));
            var fit = holder.gameObject.AddComponent<ContentSizeFitter>();
            fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            UiKit.Column(holder, 0f);
            RectTransform card = UiKit.Card(holder, Cream, 22f, 3f, 6f, "Card");
            card.parent.GetComponent<Image>().raycastTarget = true; // karta dokunmak kapatmasın
            UiKit.Column(card, 14f, 20f, 18f, 20f);

            UiKit.Text(card, "Ayarlar", 32f, Ink, UiKit.Font.Display, TextAlignmentOptions.Center);
            _music = SliderRow(card, "Müzik", out _musicValue, v => { GameSettings.MusicVolume = v; _musicValue.text = Percent(v); });
            _sfx = SliderRow(card, "Efekt sesi", out _sfxValue, v => { GameSettings.SfxVolume = v; _sfxValue.text = Percent(v); });

            _vibration = SwitchRow(card, "Titreşim", () =>
            {
                GameSettings.Vibration = !GameSettings.Vibration;
                Haptics.Impact(1); // açınca hissettir (kapalıyken çalmaz)
            });
            _minimap = SwitchRow(card, "Mini harita", () => GameSettings.Minimap = !GameSettings.Minimap);

            Button ok = UiKit.LabelButton(card, "TAMAM", 24f, Mustard, Ink, Close, out _, 18f, 6f, UiKit.Font.Display);
            UiKit.Size(ok, h: 64f);
        }

        // Etiket + AÇIK/KAPALI + kayan düğme; dokununca onToggle, sonra ekran tazelenir.
        private Switch SwitchRow(RectTransform card, string label, System.Action onToggle)
        {
            RectTransform row = UiKit.Node(label, card);
            UiKit.Row(row, 10f);
            UiKit.Size(row, h: 40f);
            UiKit.Size(UiKit.Text(row, label, 18f, Ink), flexW: 1f);
            var sw = new Switch { Text = UiKit.Text(row, "", 13f, Muted, UiKit.Font.Body, TextAlignmentOptions.Right) };
            RectTransform toggle = UiKit.Node("Toggle", row);
            UiKit.Size(toggle, 64f, 36f);
            UiKit.Shape(toggle, Round, Ink, 18f);
            RectTransform track = UiKit.Stretch(UiKit.Node("Track", toggle), 2.5f, 2.5f, 2.5f, 2.5f);
            sw.Bg = UiKit.Shape(track, Round, Green, 16f);
            sw.Bg.raycastTarget = true;
            sw.Knob = UiKit.Node("Knob", track);
            sw.Knob.sizeDelta = Vector2.one * Dp(25f);
            UiKit.Shape(sw.Knob, Circle, Cream);
            var button = track.gameObject.AddComponent<Button>();
            button.targetGraphic = sw.Bg;
            button.transition = Selectable.Transition.None;
            button.onClick.AddListener(() =>
            {
                onToggle();
                Refresh();
            });
            return sw;
        }

        private Slider SliderRow(RectTransform card, string label, out TMP_Text value, UnityEngine.Events.UnityAction<float> onChange)
        {
            RectTransform row = UiKit.Node(label, card);
            UiKit.Column(row, 2f);
            RectTransform head = UiKit.Node("Head", row);
            UiKit.Row(head, 8f);
            TMP_Text name = UiKit.Text(head, label, 18f, Ink);
            UiKit.Size(name, flexW: 1f);
            value = UiKit.Text(head, "", 14f, Muted, UiKit.Font.Body, TextAlignmentOptions.Right);

            // Dokunma alanı geniş (40), görünen ray ince (12).
            RectTransform area = UiKit.Node("Slider", row);
            UiKit.Size(area, h: 40f);
            UiKit.Solid(area, Color.clear).raycastTarget = true;
            RectTransform track = UiKit.Node("Track", area);
            track.anchorMin = new Vector2(0f, 0.5f);
            track.anchorMax = new Vector2(1f, 0.5f);
            track.sizeDelta = new Vector2(0f, Dp(12f));
            UiKit.Shape(track, Round, Track, 6f);

            RectTransform fillArea = UiKit.Node("FillArea", area);
            fillArea.anchorMin = new Vector2(0f, 0.5f);
            fillArea.anchorMax = new Vector2(1f, 0.5f);
            fillArea.sizeDelta = new Vector2(0f, Dp(12f));
            RectTransform fill = UiKit.Node("Fill", fillArea);
            UiKit.Shape(fill, Round, Tomato, 6f);
            fill.anchorMin = Vector2.zero;
            fill.anchorMax = new Vector2(0f, 1f);
            fill.sizeDelta = Vector2.zero;

            // Slider topun dikey çapalarını alana gerer: boyu alanın iç payından gelir (40 - 2×7 = 26).
            RectTransform handleArea = UiKit.Stretch(UiKit.Node("HandleArea", area), 13f, 7f, 13f, 7f);
            RectTransform handle = UiKit.Node("Handle", handleArea);
            handle.sizeDelta = new Vector2(Dp(26f), 0f);
            Image ring = UiKit.Shape(handle, Circle, Ink);
            UiKit.Shape(UiKit.Stretch(UiKit.Node("Face", handle), 3f, 3f, 3f, 3f), Circle, Mustard);

            var slider = area.gameObject.AddComponent<Slider>();
            slider.fillRect = fill;
            slider.handleRect = handle;
            slider.targetGraphic = ring;
            slider.transition = Selectable.Transition.None;
            slider.direction = Slider.Direction.LeftToRight;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.onValueChanged.AddListener(onChange);
            return slider;
        }
    }
}
