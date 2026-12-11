using UnityEngine;
using BlobSurvivor.Entities.Blob;

namespace BlobSurvivor.Entities.Enemies
{
    // Patlayan mermilerin (helikopter mini roketi) küçük ateş patlaması; kırıntılar paylaşılan havuzdan (CrumbFxPool).
    public static class ProjectileBlastFx
    {
        private static readonly Color Fire = new Color(0.96f, 0.64f, 0.36f);  // palet "orange"
        private static readonly Color Spark = new Color(0.96f, 0.77f, 0.27f); // palet "yellow"

        public static void Play(Vector3 point, float radius)
        {
            EatCrumbs fx = CrumbFxPool.Next();
            if (fx == null) return;
            var bounds = new Bounds(point + Vector3.up * radius * 0.3f, new Vector3(radius, radius * 0.6f, radius));
            fx.Play(bounds, Fire, Spark, point + Vector3.up * 4f, radius * 1.4f);
        }
    }
}
