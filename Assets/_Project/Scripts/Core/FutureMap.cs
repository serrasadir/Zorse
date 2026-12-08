using UnityEngine;

namespace BlobSurvivor.Core
{
    // Vesper Coil (3. harita) metinleri: düşman adları, dalga bandı, run sonu. VesperCoilBuilder harita köküne ekler.
    // Görünür silah ve skill görselleri şehirle aynı (silah materyali yok).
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

        private void Awake() => MapTheme.Set("", null, _texts);

        private void OnDestroy() => MapTheme.Clear();
    }
}
