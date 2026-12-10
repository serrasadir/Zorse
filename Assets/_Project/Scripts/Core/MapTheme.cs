using UnityEngine;

namespace BlobSurvivor.Core
{
    // Haritaya özel görünüm ve metin (Crownreach: ortaçağ, Vesper Coil: gelecek). Görünür silah: WeaponVisual
    // "G_<Önek><Model>_<form>" mesh'ini ve bu materyali kullanır (yoksa şehir mesh'i). Skill görselleri (kalkan, hurda, hız,
    // sarsıntı) "Med"/"Fut" önekli mesh'leri seçer; ortaçağ olanlar şehir paletinde, gelecek olanlar FuturePalette'te
    // (FxMaterial). CastleMap / FutureMap Awake'te kurar; şehirde varsayılanlar.
    public enum MapKind { City, Medieval, Future }

    public static class MapTheme
    {
        public static MapKind Kind = MapKind.City;
        public static string WeaponPrefix = "";
        public static Material WeaponMaterial;
        public static MapTexts Texts = MapTexts.City;

        // Haritaya göre üç seçenekten biri (şehir / ortaçağ / gelecek); boş olan şehre düşer.
        public static T Pick<T>(T city, T medieval, T future) where T : Object
        {
            T themed = Kind == MapKind.Medieval ? medieval : Kind == MapKind.Future ? future : null;
            return themed != null ? themed : city;
        }

        // Skill görselinin materyali: gelecek mesh'leri FuturePalette'te (silah materyali), diğerleri şehir paletinde.
        public static Material FxMaterial(Material city, bool themedMesh) =>
            themedMesh && Kind == MapKind.Future && WeaponMaterial != null ? WeaponMaterial : city;

        public static void Set(MapKind kind, string weaponPrefix, Material weaponMaterial, MapTexts texts)
        {
            Kind = kind;
            WeaponPrefix = weaponPrefix ?? "";
            WeaponMaterial = weaponMaterial;
            Texts = texts ?? MapTexts.City;
        }

        public static void Clear() => Set(MapKind.City, "", null, null);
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
