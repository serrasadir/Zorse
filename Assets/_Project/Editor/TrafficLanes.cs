using System.Collections.Generic;
using System.Text;
using BlobSurvivor.Data;
using BlobSurvivor.Entities.Vehicles;
using UnityEditor;
using UnityEngine;

namespace BlobSurvivor.EditorTools
{
    // Açılı yol çizgisinden (XZ polyline) araba şerit döngüleri (CarSpawner.LaneLoop). Sağdan trafik: açık yolda
    // sağ şerit boyunca gidip uçta karşı şeritten döner; kapalı yol (ilk nokta = son nokta) iki yönlü, ayrı iki döngü.
    // Engel çemberleri (meydandaki nirengi yapısı vb.): şerit çevresinden dolaşır (meydanda göbek gibi).
    internal static class TrafficLanes
    {
        private const float Step = 2.5f;      // noktalar arası: engel çevresinde düzgün dönsün, doğma yeri adayı bol olsun
        private const float EndTrim = 2.5f;   // açık yolun uçlarında dönüş yolun içinde kalsın
        private const float Clearance = 1.5f; // engelin kenarından araba yarı genişliği + pay

        // Araç prefab'ları (şehir arabasıyla aynı kurulum, rig: ek parçalar, tier boydan, kırıntı rengi modelden) + şerit döngüleri
        // açık sahnedeki CarSpawner'a; spawner açılır. Dönen metin rapor.
        internal static string Apply(string[] meshes, Material material, List<Vector3[]> loops, int poolSize,
            System.Action<CarController, string> rig = null)
        {
            var spawner = Object.FindAnyObjectByType<CarSpawner>(FindObjectsInactive.Include);
            if (spawner == null) return "UYARI: sahnede CarSpawner yok";
            var so = new SerializedObject(spawner);
            var carData = so.FindProperty("_carData").objectReferenceValue as CarData;
            var report = new StringBuilder();

            var cars = new List<CarController>();
            foreach (string mesh in meshes)
            {
                CarController car = CityKitPipeline.BuildCarPrefab(mesh, material);
                if (car == null) { report.Append($"{mesh} YOK; "); continue; }
                rig?.Invoke(car, mesh);
                if (carData != null) report.Append(TierSetup.ApplyCarTier(car, carData)?.Replace('\t', ' ') + "; ");
                if (EatEffectSetup.TryCrumbColors(car.transform, out Color a, out Color b)) EatEffectSetup.SetColors(new SerializedObject(car), a, b);
                cars.Add(car);
            }
            SerializedProperty prefabs = so.FindProperty("_carPrefabs");
            prefabs.arraySize = cars.Count;
            for (int i = 0; i < cars.Count; i++) prefabs.GetArrayElementAtIndex(i).objectReferenceValue = cars[i];
            so.FindProperty("_poolSize").intValue = poolSize;

            SerializedProperty lanes = so.FindProperty("_laneLoops");
            lanes.arraySize = loops.Count;
            int points = 0;
            for (int i = 0; i < loops.Count; i++)
            {
                SerializedProperty pts = lanes.GetArrayElementAtIndex(i).FindPropertyRelative("Points");
                pts.arraySize = loops[i].Length;
                for (int j = 0; j < loops[i].Length; j++) pts.GetArrayElementAtIndex(j).vector3Value = loops[i][j];
                points += loops[i].Length;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            spawner.gameObject.SetActive(true);
            AssetDatabase.SaveAssets();
            return $"{cars.Count} araç, {loops.Count} şerit döngüsü ({points} nokta). {report}";
        }

        // obstacles: (x, z, yarıçap).
        internal static List<Vector3[]> Loops(Vector2[] pts, float laneOffset, float y, IList<Vector3> obstacles)
        {
            List<Vector3[]> loops = BuildLoops(pts, laneOffset, y);
            foreach (Vector3[] loop in loops)
                for (int i = 0; i < loop.Length; i++)
                    foreach (Vector3 o in obstacles)
                    {
                        var c = new Vector2(o.x, o.y);
                        var p = new Vector2(loop[i].x, loop[i].z);
                        float min = o.z + Clearance;
                        Vector2 d = p - c;
                        if (d.sqrMagnitude >= min * min) continue;
                        if (d.sqrMagnitude < 0.0001f) d = Vector2.right;
                        p = c + d.normalized * min;
                        loop[i] = new Vector3(p.x, y, p.y);
                    }
            return loops;
        }

        private static List<Vector3[]> BuildLoops(Vector2[] pts, float laneOffset, float y)
        {
            var loops = new List<Vector3[]>();
            if (pts.Length < 2) return loops;
            bool closed = (pts[0] - pts[pts.Length - 1]).sqrMagnitude < 0.01f;
            if (closed)
            {
                var ring = new List<Vector2>(pts);
                ring.RemoveAt(ring.Count - 1);
                loops.Add(Lane(ring, laneOffset, y, true).ToArray());
                ring.Reverse();
                loops.Add(Lane(ring, laneOffset, y, true).ToArray());
                return loops;
            }
            var line = Trim(new List<Vector2>(pts), EndTrim);
            List<Vector3> loop = Lane(line, laneOffset, y, false);
            line.Reverse();
            loop.AddRange(Lane(line, laneOffset, y, false));
            loops.Add(loop.ToArray());
            return loops;
        }

        // Çizginin sağına offset (köşelerde ortalama normal, keskin dönüşte en fazla 2 kat), Step aralıklı noktalar.
        private static List<Vector3> Lane(List<Vector2> line, float offset, float y, bool closed)
        {
            int n = line.Count;
            var shifted = new List<Vector2>(n);
            for (int i = 0; i < n; i++)
            {
                Vector2 prev = closed ? line[(i - 1 + n) % n] : line[Mathf.Max(0, i - 1)];
                Vector2 next = closed ? line[(i + 1) % n] : line[Mathf.Min(n - 1, i + 1)];
                Vector2 dIn = (line[i] - prev).normalized, dOut = (next - line[i]).normalized;
                if (dIn == Vector2.zero) dIn = dOut;
                if (dOut == Vector2.zero) dOut = dIn;
                Vector2 rIn = Right(dIn), rOut = Right(dOut), miter = (rIn + rOut).normalized;
                float scale = Mathf.Min(2f, 1f / Mathf.Max(0.5f, Vector2.Dot(miter, rIn)));
                shifted.Add(line[i] + miter * offset * scale);
            }
            var result = new List<Vector3>();
            int segments = closed ? n : n - 1;
            for (int i = 0; i < segments; i++)
            {
                Vector2 a = shifted[i], b = shifted[(i + 1) % n];
                int k = Mathf.Max(1, Mathf.CeilToInt(Vector2.Distance(a, b) / Step));
                for (int j = 0; j < k; j++)
                {
                    Vector2 p = Vector2.Lerp(a, b, j / (float)k);
                    result.Add(new Vector3(p.x, y, p.y));
                }
            }
            if (!closed) result.Add(new Vector3(shifted[n - 1].x, y, shifted[n - 1].y));
            return result;
        }

        private static Vector2 Right(Vector2 d) => new Vector2(d.y, -d.x); // XZ'de gidiş yönünün sağı

        private static List<Vector2> Trim(List<Vector2> line, float d)
        {
            if (Vector2.Distance(line[0], line[1]) > d * 2f) line[0] += (line[1] - line[0]).normalized * d;
            int n = line.Count;
            if (Vector2.Distance(line[n - 1], line[n - 2]) > d * 2f) line[n - 1] += (line[n - 2] - line[n - 1]).normalized * d;
            return line;
        }
    }
}
