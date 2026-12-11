using UnityEngine;
using UnityEngine.SceneManagement;

namespace BlobSurvivor.UI
{
    // Haritalar = sahneler: 1. şehir (GameScene, ana harita), 2. krallık (CrownreachScene), 3. gelecek (VesperCoilScene).
    // Ana ekrandaki harita düğmesi sıradakini yükler (geçiş perdesiyle, yeni sahne ana ekranla açılır). Build'de olmayan sahne atlanır.
    public static class MapSelection
    {
        public const string CityScene = "GameScene";
        public const string CrownreachScene = "CrownreachScene";
        public const string VesperCoilScene = "VesperCoilScene";
        private static readonly string[] Order = { CityScene, CrownreachScene, VesperCoilScene };
        private static readonly string[] Labels = { "ŞEHİR", "KRALLIK", "GELECEK" };

        private static string Active => SceneManager.GetActiveScene().name;

        public static void Switch()
        {
            int next = NextIndex();
            if (next >= 0) MapTransition.Go(Order[next], next, Labels[next]);
        }

        // Açık harita: 0 şehir, 1 krallık, 2 gelecek (bilinmeyen sahne = şehir). Ana ekranın arka planı buna göre.
        public static int CurrentIndex => Mathf.Max(0, System.Array.IndexOf(Order, Active));
        public static string CurrentLabel => Labels[CurrentIndex];

        // Başka harita build'de var mı (yoksa harita düğmesi gizlenir).
        public static bool CanSwitch => NextIndex() >= 0;

        private static int NextIndex()
        {
            int i = System.Array.IndexOf(Order, Active);
            for (int step = 1; step <= Order.Length; step++)
            {
                int k = (i + step + Order.Length) % Order.Length;
                if (Order[k] != Active && Application.CanStreamedLevelBeLoaded(Order[k])) return k;
            }
            return -1;
        }
    }
}
