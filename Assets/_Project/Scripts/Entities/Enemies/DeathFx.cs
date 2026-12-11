using UnityEngine;
using BlobSurvivor.Entities.Blob;

namespace BlobSurvivor.Entities.Enemies
{
    // Silahla ölen düşman: üniforma renklerinde kırıntılara dağılır (yukarı saçılıp düşer), ayağından toz kalkar.
    // Kırıntı parçacığı yemedeki ile aynı (Resources/FX/EatCrumbs), paylaşılan havuzdan (CrumbFxPool).
    // Sürü ölümünde çok sayıda ölüm aynı sistemlere eklenir (Emit), yeni nesne açılmaz.
    public static class DeathFx
    {
        private static readonly Color DustA = new Color(0.72f, 0.75f, 0.78f);
        private static readonly Color DustB = new Color(0.95f, 0.94f, 0.92f);

        public static void Play(Bounds bounds, Color a, Color b, bool heavy)
        {
            EatCrumbs first = CrumbFxPool.Next();
            if (first == null) return;
            float size = Mathf.Clamp(Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z), 0.8f, 3f) * (heavy ? 1.4f : 1f);
            first.PlayBurst(bounds.center, a, b, size, Mathf.RoundToInt((heavy ? 22f : 12f) * size), 3.2f, -10f);
            Vector3 foot = new Vector3(bounds.center.x, bounds.min.y + 0.1f, bounds.center.z);
            CrumbFxPool.Next().PlayBurst(foot, DustA, DustB, size * 0.8f, heavy ? 10 : 6, 1.1f, 1.5f);
        }
    }
}
