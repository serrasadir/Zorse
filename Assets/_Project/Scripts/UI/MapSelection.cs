using UnityEngine;
using UnityEngine.SceneManagement;
using BlobSurvivor.Systems.Meta;

namespace BlobSurvivor.UI
{
    // Haritalar = sahneler: 1. şehir (GameScene, ana harita), 2. krallık (CrownreachScene), 3. gelecek (VesperCoilScene).
    // Sırayla açılır: şehir baştan açık, sonrakisi bir öncekini bir kez kazanınca (MetaProgression.wonMaps).
    // Ana ekrandaki harita düğmesi sıradakini yüklemeden önizler (anında: sadece arka plan; kilitliyse kilit kutusu).
    // Sahne OYNA'ya basınca bir kez yüklenir (geçiş perdesiyle) ve run yeni sahnede hemen başlar. Build'de olmayan sahne atlanır.
    public static class MapSelection
    {
        public const string CityScene = "GameScene";
        public const string CrownreachScene = "CrownreachScene";
        public const string VesperCoilScene = "VesperCoilScene";
        private static readonly string[] Order = { CityScene, CrownreachScene, VesperCoilScene };
        private static readonly string[] Labels = { "ŞEHİR", "KRALLIK", "GELECEK" };
        private static readonly string[] Names = { "Şehir", "Krallık", "Gelecek" };

        public static int Count => Order.Length;

        private static int s_preview = -1; // önizlenen harita (-1 = açık sahne)
        private static bool s_playOnLoad;   // yüklenen sahnede menü beklemeden run başlasın

        private static string Active => SceneManager.GetActiveScene().name;

        // Açık sahne: 0 şehir, 1 krallık, 2 gelecek (bilinmeyen sahne = şehir).
        public static int CurrentIndex => Mathf.Max(0, System.Array.IndexOf(Order, Active));

        // Ana ekranda gösterilen harita: önizlenen harita ya da açık sahne.
        public static int ShownIndex => s_preview >= 0 ? s_preview : CurrentIndex;
        public static string ShownLabel => Labels[ShownIndex];

        public static string Label(int i) => Labels[i];
        public static string Name(int i) => Names[i];
        public static string SceneName(int i) => Order[i];

        public static bool IsUnlocked(int i)
        {
            if (i <= 0) return true;
            MetaProgression meta = MetaProgression.Instance;
            return meta == null || meta.DevAllMapsUnlocked || meta.IsMapWon(Order[i - 1]);
        }

        public static string Requirement(int i) => i <= 0 ? "" : $"{Names[i - 1]} haritasını bir kez kazan";

        // Bu run'da kazanılan harita bir sonrakini ilk kez açtıysa onun sırası, yoksa -1 (oyun sonu bandı).
        public static int UnlockedByWin()
        {
            int next = CurrentIndex + 1;
            MetaProgression meta = MetaProgression.Instance;
            if (next >= Order.Length || meta == null || meta.DevAllMapsUnlocked) return -1;
            return meta.RecordMapWin(Active) ? next : -1;
        }

        public static void Switch()
        {
            int next = NextIndex();
            if (next >= 0) s_preview = next == CurrentIndex ? -1 : next;
        }

        // Önizlenen harita açık sahne değil: OYNA önce onu yükler.
        public static bool ShownNeedsLoad => ShownIndex != CurrentIndex;

        public static void LoadShownAndPlay()
        {
            int i = ShownIndex;
            if (!IsUnlocked(i)) return;
            s_preview = -1;
            s_playOnLoad = true;
            MapTransition.Go(Order[i], i, Labels[i]);
        }

        public static bool ConsumePlayOnLoad()
        {
            bool play = s_playOnLoad;
            s_playOnLoad = false;
            return play;
        }

        public static void ClearPreview() => s_preview = -1;

        // Başka harita build'de var mı (yoksa harita düğmesi gizlenir).
        public static bool CanSwitch
        {
            get
            {
                for (int k = 0; k < Order.Length; k++)
                    if (Order[k] != Active && Application.CanStreamedLevelBeLoaded(Order[k])) return true;
                return false;
            }
        }

        private static int NextIndex()
        {
            int from = ShownIndex;
            for (int step = 1; step <= Order.Length; step++)
            {
                int k = (from + step) % Order.Length;
                if (Order[k] == Active || Application.CanStreamedLevelBeLoaded(Order[k])) return k;
            }
            return -1;
        }
    }
}
