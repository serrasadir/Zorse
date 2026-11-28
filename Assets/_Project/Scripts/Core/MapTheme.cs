using UnityEngine;

namespace BlobSurvivor.Core
{
    // Haritaya özel görünüm ve metin (Crownreach: ortaçağ). Görünür silah: WeaponVisual "G_<Önek><Model>_<form>" mesh'ini ve
    // bu materyali kullanır (yoksa şehir mesh'i). CastleMap Awake'te kurar; şehirde varsayılanlar.
    public static class MapTheme
    {
        public static string WeaponPrefix = "";
        public static Material WeaponMaterial;
        public static MapTexts Texts = MapTexts.City;

        public static void Set(string weaponPrefix, Material weaponMaterial, MapTexts texts)
        {
            WeaponPrefix = weaponPrefix ?? "";
            WeaponMaterial = weaponMaterial;
            Texts = texts ?? MapTexts.City;
        }

        public static void Clear() => Set("", null, null);
    }

    // Arayüzde düşmanı ve run sonunu anlatan metinler. Düşman adları küçük harfle ("bekçi"), baş harfi Capitalized verir.
    [System.Serializable]
    public class MapTexts
    {
        public string GuardName = "bekçi";
        public string PoliceName = "polis";
        public string GuardsArrived = "BEKÇİLER GELDİ!";
        public string LoseLine = "Polis seni yakaladı";
        public string WinLine = "Helikopteri yuttun, şehirde kırıntı kalmadı";

        public static readonly MapTexts City = new MapTexts();

        public static string Capitalized(string s) => string.IsNullOrEmpty(s) ? s : char.ToUpperInvariant(s[0]) + s.Substring(1);
    }
}
