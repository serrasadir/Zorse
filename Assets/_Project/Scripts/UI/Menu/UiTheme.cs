using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace BlobSurvivor.UI
{
    // Menü teması ("atıştırmalık"): krem kartlar, koyu mor kalın kontur + alt gölge, hardal tuşlar, domates vurgu.
    // Tasarım maketi 390 px genişlikte çizildi; ölçüler maket px'i olarak yazılır, Dp() canvas birimine çevirir (1080).
    // Fontlar Tools → Blob.io → Menü Temasını Kur ile üretilir; şekil/ikonlar Resources/UI/Theme (tools/ui/sprites.py).
    public static class UiTheme
    {
        public const float Scale = 1080f / 390f;
        public static float Dp(float px) => px * Scale;

        public static readonly Color Ink = Hex(0x2A1B3D);
        public static readonly Color Cream = Hex(0xFFF4DF);
        public static readonly Color Paper = Hex(0xF6E7C8);
        public static readonly Color Sand = Hex(0xE9DCC4);
        public static readonly Color Mustard = Hex(0xFFC93C);
        public static readonly Color Tomato = Hex(0xFF5A3C);
        public static readonly Color Green = Hex(0x2E9E6A);
        public static readonly Color GreenText = Hex(0x2E7A52);
        public static readonly Color Muted = Hex(0x5A4A6B);
        public static readonly Color Faint = Hex(0x7A6A8B);
        public static readonly Color Track = Hex(0xD8CBB5);
        public static readonly Color Disabled = Hex(0xE2D6C2);
        public static readonly Color DisabledInk = Hex(0x8A7A66);
        public static readonly Color Lilac = Hex(0xC9B8DA);
        public static readonly Color Gold = Hex(0xFFE9A8);

        // Skill türü etiketleri: zemin + yazı.
        public static readonly Color ActiveBg = Hex(0xFFD9B8), ActiveInk = Hex(0x8A3B00);
        public static readonly Color PassiveBg = Hex(0xD6E4F5), PassiveInk = Hex(0x1F4E80);
        public static readonly Color RareBg = Hex(0xE3D6F0), RareInk = Hex(0x5B2D86);

        public static Color Hex(int rgb, float a = 1f) =>
            new Color(((rgb >> 16) & 0xFF) / 255f, ((rgb >> 8) & 0xFF) / 255f, (rgb & 0xFF) / 255f, a);

        public static string HexOf(Color c) => "#" + ColorUtility.ToHtmlStringRGB(c);

        // ---------------------------------------------------------------- fontlar

        private static TMP_FontAsset s_display, s_body, s_bodyRegular;
        private static Material s_displayOutline;

        public static TMP_FontAsset Display => s_display != null ? s_display : s_display = LoadFont("Baloo2 SDF");
        public static TMP_FontAsset Body => s_body != null ? s_body : s_body = LoadFont("Nunito ExtraBold SDF");
        public static TMP_FontAsset BodyRegular => s_bodyRegular != null ? s_bodyRegular : s_bodyRegular = LoadFont("Nunito Bold SDF");

        // Logo ve büyük başlıklar: koyu mor kontur (TMP outline).
        public static Material DisplayOutline =>
            s_displayOutline != null ? s_displayOutline : s_displayOutline = Resources.Load<Material>("UI/Fonts/Baloo2 SDF Outline");

        private static TMP_FontAsset LoadFont(string name)
        {
            var font = Resources.Load<TMP_FontAsset>("UI/Fonts/" + name);
            return font != null ? font : TMP_Settings.defaultFontAsset; // tema kurulmadıysa varsayılan
        }

        // ---------------------------------------------------------------- şekiller

        private static readonly Dictionary<string, Sprite> s_sprites = new Dictionary<string, Sprite>();

        public static Sprite Round => Sprite("Round");
        public static Sprite Circle => Sprite("Circle");
        public static Sprite Triangle => Sprite("Triangle");
        public static Sprite Ring => Sprite("Ring");
        public static Sprite Cloud => Sprite("Cloud");
        public static Sprite Coin => Sprite("Coin");
        public static Sprite Icon(string name) => Sprite("Icons/" + name);

        // Round'un 9-slice köşesi 32 px.
        public const float RoundCorner = 32f;

        private static Sprite Sprite(string path)
        {
            if (s_sprites.TryGetValue(path, out Sprite s) && s != null) return s;
            s = Resources.Load<Sprite>("UI/Theme/" + path);
            s_sprites[path] = s;
            return s;
        }
    }
}
