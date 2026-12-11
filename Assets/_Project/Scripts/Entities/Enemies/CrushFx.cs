using UnityEngine;
using BlobSurvivor.Entities.Blob;

namespace BlobSurvivor.Entities.Enemies
{
    // Tankın ezdiği şehir eşyası: objenin palet renklerinde kırıntılar saçılıp yere düşer, altından gri toz kalkar.
    // Kırıntılar paylaşılan havuzdan (CrumbFxPool).
    public static class CrushFx
    {
        private static readonly Color DustA = new Color(0.72f, 0.75f, 0.78f); // palet "grey"
        private static readonly Color DustB = new Color(0.95f, 0.94f, 0.92f); // palet "white"

        public static void Play(Bounds bounds, Color a, Color b)
        {
            EatCrumbs first = CrumbFxPool.Next();
            if (first == null) return;
            float size = Mathf.Clamp(Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z), 1f, 4f);
            first.PlayBurst(bounds.center, a, b, size, Mathf.RoundToInt(16f * size), 3.5f, -9f);
            Vector3 foot = new Vector3(bounds.center.x, bounds.min.y + 0.1f, bounds.center.z);
            CrumbFxPool.Next().PlayBurst(foot, DustA, DustB, size * 0.8f, 8, 1.2f, 1.5f);
        }
    }
}
