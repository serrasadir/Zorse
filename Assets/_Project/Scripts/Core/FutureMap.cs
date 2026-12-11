using UnityEngine;

namespace BlobSurvivor.Core
{
    // Vesper Coil (3. harita) metinleri: düşman adları, dalga bandı, run sonu. VesperCoilBuilder harita köküne ekler.
    // Görünür silah ve skill görselleri "Fut" önekli modeller (zorse-blender/build_future_fx.py), materyal FuturePalette
    // kopyası (FutureSkinSetup pişirir); Çöp Fırlatma gelecek çöplerini atar.
    public class FutureMap : MonoBehaviour
    {
        [SerializeField] private MapTexts _texts = new MapTexts
        {
            GuardName = "devriye",
            PoliceName = "android",
            GuardsArrived = "DEVRİYELER GELDİ!",
            LoseLine = "Androidler seni yakaladı",
            WinLine = "Savaş dronunu yuttun, Vesper Coil'de kırıntı kalmadı",
        };

        private void Awake() =>
            MapTheme.Set(MapKind.Future, "Fut", Resources.Load<Material>("FX/Weapons/Mat_FutWeapon"), _texts);

        // Sahne değişiminde yeni haritanın Awake'i önce gelebilir: sadece kendi yazdığını sil.
        private void OnDestroy()
        {
            if (MapTheme.Kind == MapKind.Future) MapTheme.Clear();
        }
    }
}
