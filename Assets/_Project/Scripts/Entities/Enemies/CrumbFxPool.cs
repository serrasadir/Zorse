using UnityEngine;
using BlobSurvivor.Entities.Blob;

namespace BlobSurvivor.Entities.Enemies
{
    // Ölüm / ezilme / mermi patlaması kırıntıları için tek sabit havuz (Resources/FX/EatCrumbs), ilk kullanımda
    // bir kez kurulur. Hepsi meşgulse en eskisi yeniden kullanılır (Emit eklenir), yeni nesne açılmaz.
    public static class CrumbFxPool
    {
        private const int Count = 16;
        private static EatCrumbs[] s_pool;
        private static int s_next;

        // Prefab yoksa null.
        public static EatCrumbs Next()
        {
            if (!Ensure()) return null;
            EatCrumbs fx = s_pool[s_next];
            s_next = (s_next + 1) % s_pool.Length;
            return fx;
        }

        private static bool Ensure()
        {
            if (s_pool != null && s_pool[0] != null) return true; // sahne değişince nesneler yok olur, yeniden kurulur
            EatCrumbs prefab = Resources.Load<EatCrumbs>("FX/EatCrumbs");
            if (prefab == null) return false;
            Transform container = new GameObject("CrumbFx").transform;
            s_pool = new EatCrumbs[Count];
            for (int i = 0; i < Count; i++) s_pool[i] = Object.Instantiate(prefab, container); // tek seferlik kurulum
            s_next = 0;
            return true;
        }
    }
}
