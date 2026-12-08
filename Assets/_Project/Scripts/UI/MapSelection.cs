using UnityEngine;
using UnityEngine.SceneManagement;

namespace BlobSurvivor.UI
{
    // Haritalar = sahneler: 1. şehir (GameScene, ana harita), 2. Crownreach (CrownreachScene, prototip, kilitsiz),
    // 3. Vesper Coil (VesperCoilScene, distopik gelecek, kurulum aşamasında). Lobideki HARİTA düğmesi sıradakini yükler,
    // yeni sahne giriş ekranını atlayıp lobiyi açar. Build'de olmayan sahne atlanır.
    public static class MapSelection
    {
        public const string CityScene = "GameScene";
        public const string CrownreachScene = "CrownreachScene";
        public const string VesperCoilScene = "VesperCoilScene";
        private static readonly string[] Order = { CityScene, CrownreachScene, VesperCoilScene };
        private static readonly string[] Labels = { "ŞEHİR", "PROTOTİP", "GELECEK" };

        public static bool OpenLobbyOnLoad;

        private static string Active => SceneManager.GetActiveScene().name;

        public static void Switch()
        {
            OpenLobbyOnLoad = true;
            int next = NextIndex();
            if (next >= 0) SceneManager.LoadScene(Order[next]);
        }

        // Düğmede gösterilecek: sıradaki (build'de olan) haritanın adı.
        public static string NextLabel
        {
            get
            {
                int next = NextIndex();
                return next >= 0 ? Labels[next] : Labels[0];
            }
        }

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
