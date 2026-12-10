using System.Collections.Generic;
using System.Text;
using BlobSurvivor.Data;
using BlobSurvivor.Entities;
using BlobSurvivor.Entities.Enemies;
using BlobSurvivor.Entities.Pedestrians;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BlobSurvivor.EditorTools
{
    // Tools → Blob.io → Gelecek Düşmanlarını ve Yayalarını Kur (VesperCoilScene açıkken; harita kurulumu da çağırır).
    // MedievalSkinSetup'ın aynısı, gelecek modelleriyle ("Fut" kopyaları): davranış ve denge şehirle aynı.
    // Modeller zorse-blender/build_future.py (Art/City/Future). Boyları şehirdeki karşılıklarına oturtulur.
    // Robot köpek zaten gelecekten: şehirdeki kalır.
    public static class FutureSkinSetup
    {
        private const string EnemyFolder = "Assets/_Project/Prefabs/Enemies";
        private const string DataFolder = "Assets/_Project/ScriptableObjects/Enemies";
        private const string WaveFolder = "Assets/_Project/ScriptableObjects/Waves";
        private const string PedFolder = "Assets/_Project/ScriptableObjects/Pedestrians";
        private const string PedPrefabFolder = "Assets/_Project/Prefabs/City";
        private const string NewsPath = "Assets/_Project/ScriptableObjects/UI/NewsHeadlines.asset";
        private const string FutNewsPath = "Assets/_Project/ScriptableObjects/UI/Fut_NewsHeadlines.asset";
        private const string Prefix = "Fut_"; // dalga ve boss verisi kopyaları

        private struct EnemySkin
        {
            public string Data, Prefab, Fut, Mesh, Title, Sub, Hud;
            public bool Footprint; // boy yerine en büyük kenar eşitlenir (araçlar)
            public bool Width;     // genişlik eşitlenir: tank basık ve uzun, robot kare ve yüksek; en uzun kenar onu çok iri yapıyordu
        }

        private static readonly EnemySkin[] Enemies =
        {
            new EnemySkin { Data = "EnemyData_Guard", Prefab = "Enemy_Guard", Fut = "Patrol", Mesh = "H_FutPatrol" },
            new EnemySkin { Data = "EnemyData_Police", Prefab = "Enemy_Police", Fut = "Enforcer", Mesh = "H_FutEnforcer" },
            new EnemySkin { Data = "EnemyData_ElitePolis", Prefab = "Enemy_ElitePolice", Fut = "Elite", Mesh = "H_FutElite" },
            new EnemySkin { Data = "EnemyData_RiotPolice", Prefab = "Enemy_RiotPolice", Fut = "Riot", Mesh = "H_FutRiot",
                            Title = "KALKANLI ANDROİD!", Sub = "Önden vurma · arkasına geç!" },
            new EnemySkin { Data = "EnemyData_MotorPolice", Prefab = "Enemy_MotorPolice", Fut = "HoverBike", Mesh = "H_FutHoverBike",
                            Title = "UÇAN MOTOR!", Sub = "Geri yaslanınca yana kaç!", Footprint = true },
            new EnemySkin { Data = "EnemyData_Miniboss_Stage1", Prefab = "Enemy_Miniboss", Fut = "Walker", Mesh = "V_FutWalker", Hud = "YÜRÜYEN ROBOT", Width = true },
            new EnemySkin { Data = "EnemyData_Miniboss_Stage2", Prefab = "Enemy_Miniboss", Fut = "HoverTank", Mesh = "V_FutHoverTank", Hud = "UÇAN TANK", Width = true },
        };

        private const string GunshipMesh = "V_FutGunship";
        private const string RotorMesh = "V_FutGunshipRotor";
        // build_future.py GUNSHIP_HUBS (Blender x, y, z) → Unity (x, z, y) (ApplyModelTransform'un 180° çevirmesiyle).
        private static readonly Vector3[] GunshipHubs = { new Vector3(-1.35f, 1.1f, 1.85f), new Vector3(1.35f, 1.1f, 1.85f), new Vector3(-1.35f, -1.2f, 1.85f), new Vector3(1.35f, -1.2f, 1.85f) };
        private const float RotorSpeed = 1080f;

        private static readonly (string city, string fut, string display, string[] meshes)[] Pedestrians =
        {
            ("PedestrianData_Man", "PedestrianData_FutMale", "İşçi", new[] { "H_FutWorker", "H_FutCourier" }),
            ("PedestrianData_Woman", "PedestrianData_FutFemale", "Sakin", new[] { "H_FutPunk", "H_FutHooded" }),
            ("PedestrianData_Big", "PedestrianData_FutBig", "İşçi", new[] { "H_FutWorker" }),
        };

        [MenuItem("Tools/Blob.io/Gelecek Düşmanlarını ve Yayalarını Kur")]
        private static void Menu() => Debug.Log("[FutureSkin]\n" + Apply());

        // ---------- skill görselleri: modeller Resources/FX altında (zorse-blender/build_future_fx.py) ----------
        private const string WeaponMaterialPath = "Assets/_Project/Resources/FX/Weapons/Mat_FutWeapon.mat"; // FutureMap yükler
        private const string FireworkShotPath = "Assets/_Project/Resources/FX/Weapons/G_FutFireworkShot.asset";

        [MenuItem("Tools/Blob.io/Gelecek Skill Görsellerini Kur")]
        private static void FxMenu()
        {
            var log = new StringBuilder();
            Material fut = CityKitPipeline.GetFutureMaterial();
            if (fut == null) log.AppendLine("HATA: FuturePalette yok.");
            else SetupFx(fut, log);
            AssetDatabase.SaveAssets();
            Debug.Log("[FutureSkin]\n" + log);
        }

        // Görünür silah, kalkan, hurda, hız ve sarsıntı materyali (FuturePalette kopyası) + plazma mermisi.
        private static void SetupFx(Material fut, StringBuilder log)
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(WeaponMaterialPath);
            if (mat == null) AssetDatabase.CreateAsset(new Material(fut) { name = "Mat_FutWeapon" }, WeaponMaterialPath);
            else { mat.shader = fut.shader; mat.CopyPropertiesFromMaterial(fut); EditorUtility.SetDirty(mat); }
            bool shot = MedievalSkinSetup.BakeFireworkShot("G_FutPlasmaShot", FireworkShotPath);
            log.AppendLine($"OK skill görselleri: Mat_FutWeapon, plazma mermisi {(shot ? "pişirildi" : "YOK (G_FutPlasmaShot)")}");
        }

        internal static string Apply()
        {
            var log = new StringBuilder();
            Scene scene = SceneManager.GetActiveScene();
            if (scene.path != VesperCoilBuilder.ScenePath) return "HATA: VesperCoilScene açık değil.";
            Material fut = CityKitPipeline.GetFutureMaterial();
            if (fut == null) return "HATA: FuturePalette yok.";

            var map = new Dictionary<Object, Object>(); // şehir asset'i → gelecek kopyası
            foreach (EnemySkin e in Enemies) SkinEnemy(e, fut, map, log);
            SkinGunship(fut, map, log);
            SetupFx(fut, log);

            foreach (string guid in AssetDatabase.FindAssets("t:WaveData", new[] { WaveFolder })) CopyAndMap(AssetDatabase.GUIDToAssetPath(guid), map);
            foreach (string guid in AssetDatabase.FindAssets("t:BossData", new[] { DataFolder })) CopyAndMap(AssetDatabase.GUIDToAssetPath(guid), map);
            foreach (Object copy in new List<Object>(map.Values)) Remap(copy, map);

            Object cityNews = AssetDatabase.LoadAssetAtPath<Object>(NewsPath);
            Object futNews = AssetDatabase.LoadAssetAtPath<Object>(FutNewsPath);
            if (cityNews != null && futNews != null) map[cityNews] = futNews;
            else log.AppendLine("UYARI: " + FutNewsPath + " yok, haber bandı şehir manşetlerinde kalır.");

            foreach (var p in Pedestrians) SkinPedestrian(p.city, p.fut, p.display, p.meshes, fut, map, log);
            EnemyWalkSetup.Setup("Enemy_Fut"); // prefab'lar şehirden taze kopya: yürüyüş parçaları yeniden
            PedestrianRigSetup.Setup("Fut");
            if (!AssetDatabase.IsValidFolder(VesperCoilBuilder.GeneratedFolder))
                AssetDatabase.CreateFolder(CityKitPipeline.FutureRoot, "Generated");
            log.AppendLine(MedievalSkinSetup.BakeTrash(VesperCoilBuilder.Litter, VesperCoilBuilder.GeneratedFolder, "Trash_",
                                                       "_futMeshes", "_futMaterial", fut)); // Cano'nun çöpleri

            int changed = 0;
            foreach (MonoBehaviour mb in Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include))
                if (mb != null && mb.gameObject.scene == scene) changed += Remap(mb, map);
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            log.AppendLine($"OK sahnede {changed} referans gelecek kopyasına çevrildi.");
            return log.ToString();
        }

        // ---------- düşmanlar ----------

        private static void SkinEnemy(EnemySkin e, Material fut, Dictionary<Object, Object> map, StringBuilder log)
        {
            string cityPrefabPath = $"{EnemyFolder}/{e.Prefab}.prefab";
            string futPrefabPath = $"{EnemyFolder}/Enemy_Fut{e.Fut}.prefab";
            string cityDataPath = $"{DataFolder}/{e.Data}.asset";
            string futDataPath = $"{DataFolder}/EnemyData_Fut{e.Fut}.asset";
            var cityPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(cityPrefabPath);
            var cityData = AssetDatabase.LoadAssetAtPath<EnemyData>(cityDataPath);
            if (cityPrefab == null || cityData == null) { log.AppendLine($"ATLANDI {e.Fut}: {cityPrefabPath} / {cityDataPath} yok"); return; }

            Transform cityModel = cityPrefab.transform.Find("Model");
            float modelY = cityModel != null ? cityModel.localPosition.y : -CityKitPipeline.PoliceRootY;
            Bounds target = ModelBounds(cityPrefab.transform, cityModel);

            AssetDatabase.DeleteAsset(futPrefabPath); // her seferinde şehirden taze (eski parça/rig kalmasın)
            AssetDatabase.CopyAsset(cityPrefabPath, futPrefabPath);
            if (AssetDatabase.LoadAssetAtPath<EnemyData>(futDataPath) == null) AssetDatabase.CopyAsset(cityDataPath, futDataPath);
            AssetDatabase.SaveAssets();
            if (!CityKitPipeline.ApplyEnemyModel(futPrefabPath, e.Mesh, modelY, fut)) { log.AppendLine($"HATA {e.Fut}: {e.Mesh} takılamadı"); return; }
            var futData = AssetDatabase.LoadAssetAtPath<EnemyData>(futDataPath);

            GameObject contents = PrefabUtility.LoadPrefabContents(futPrefabPath);
            contents.name = $"Enemy_Fut{e.Fut}";
            Transform model = contents.transform.Find("Model");
            float k = 1f;
            if (model != null && target.size != Vector3.zero)
            {
                Bounds now = ModelBounds(contents.transform, model);
                k = e.Width ? target.size.x / Mathf.Max(0.01f, now.size.x)
                    : e.Footprint ? Largest(target.size) / Mathf.Max(0.01f, Largest(now.size)) : target.size.y / Mathf.Max(0.01f, now.size.y);
                model.localScale *= k;
            }
            Color crumbA = default, crumbB = default;
            bool crumbs = model != null && EatEffectSetup.TryCrumbColors(model, out crumbA, out crumbB);
            var eb = contents.GetComponent<EnemyBase>();
            if (eb != null)
            {
                var so = new SerializedObject(eb);
                so.FindProperty("_data").objectReferenceValue = futData;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            GameObject futPrefab = PrefabUtility.SaveAsPrefabAsset(contents, futPrefabPath);
            PrefabUtility.UnloadPrefabContents(contents);

            var d = new SerializedObject(futData);
            d.FindProperty("_displayName").stringValue = e.Fut;
            if (e.Hud != null) d.FindProperty("_hudName").stringValue = e.Hud;
            if (e.Title != null) { d.FindProperty("_introTitle").stringValue = e.Title; d.FindProperty("_introSub").stringValue = e.Sub; }
            if (crumbs) { d.FindProperty("_crumbColorA").colorValue = crumbA; d.FindProperty("_crumbColorB").colorValue = crumbB; }
            d.FindProperty("_prefab").objectReferenceValue = futPrefab;
            d.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(futData);

            map[cityData] = futData;
            if (!map.ContainsKey(cityPrefab)) map[cityPrefab] = futPrefab; // tank prefab'ı iki aşamada ortak: ilki
            log.AppendLine($"OK {e.Fut} ← {e.Data} ({e.Mesh}, ölçek ×{k:0.00})");
        }

        // Final boss: helikopter prefab'ının kopyası. Gövde ve rotorlar gizlenir, yerine gunship + dört pervane
        // (helikopterin uçuş/alçalma/eğilme/yutulma davranışı aynen kalır: hepsi Heli altında).
        private static void SkinGunship(Material fut, Dictionary<Object, Object> map, StringBuilder log)
        {
            const string cityPrefabPath = EnemyFolder + "/Enemy_FinalBoss.prefab";
            const string futPrefabPath = EnemyFolder + "/Enemy_FutGunship.prefab";
            const string cityDataPath = DataFolder + "/EnemyData_FinalBoss.asset";
            const string futDataPath = DataFolder + "/EnemyData_FutGunship.asset";
            var cityData = AssetDatabase.LoadAssetAtPath<EnemyData>(cityDataPath);
            MeshFilter ship = CityKitPipeline.LoadSourceMesh(GunshipMesh);
            MeshFilter rotor = CityKitPipeline.LoadSourceMesh(RotorMesh);
            if (cityData == null || ship == null || rotor == null) { log.AppendLine("ATLANDI gunship"); return; }

            AssetDatabase.DeleteAsset(futPrefabPath);
            AssetDatabase.CopyAsset(cityPrefabPath, futPrefabPath);
            if (AssetDatabase.LoadAssetAtPath<EnemyData>(futDataPath) == null) AssetDatabase.CopyAsset(cityDataPath, futDataPath);
            AssetDatabase.SaveAssets();
            var futData = AssetDatabase.LoadAssetAtPath<EnemyData>(futDataPath);

            GameObject contents = PrefabUtility.LoadPrefabContents(futPrefabPath);
            contents.name = "Enemy_FutGunship";
            Transform heli = null;
            foreach (Transform t in contents.GetComponentsInChildren<Transform>(true)) if (t.name == "Heli") heli = t;
            bool ok = false;
            if (heli != null)
            {
                // Helikopterin bütün görünen parçaları (gövde + rotorlar) gizlenir; boyu gunship'e ölçü.
                var old = new List<MeshRenderer>();
                foreach (MeshRenderer r in heli.GetComponentsInChildren<MeshRenderer>(true)) if (r.enabled) old.Add(r);
                Bounds oldB = default;
                bool any = false;
                foreach (MeshRenderer r in old)
                {
                    Bounds b = MeshBounds(heli, r.GetComponent<MeshFilter>());
                    if (!any) { oldB = b; any = true; } else oldB.Encapsulate(b);
                    r.enabled = false;
                }

                var root = new GameObject("Gunship").transform;
                root.SetParent(heli, false);
                var body = new GameObject("Mesh");
                body.transform.SetParent(root, false);
                CityKitPipeline.ApplyModelTransform(body.transform, ship, GunshipMesh);
                body.AddComponent<MeshFilter>().sharedMesh = ship.sharedMesh;
                body.AddComponent<MeshRenderer>().sharedMaterial = fut;
                foreach (Vector3 h in GunshipHubs)
                {
                    var pivot = new GameObject("Rotor").transform;
                    pivot.SetParent(root, false);
                    pivot.localPosition = new Vector3(h.x, h.z, h.y) * ship.transform.lossyScale.x;
                    var blade = new GameObject("Mesh");
                    blade.transform.SetParent(pivot, false);
                    CityKitPipeline.ApplyModelTransform(blade.transform, rotor, RotorMesh);
                    blade.AddComponent<MeshFilter>().sharedMesh = rotor.sharedMesh;
                    blade.AddComponent<MeshRenderer>().sharedMaterial = fut;
                    // MillSpin kendi yerel ekseninde döner: dünya yukarısı modelin dönüşünden geri çevrilir.
                    blade.AddComponent<MillSpin>().Setup(Quaternion.Inverse(blade.transform.localRotation) * Vector3.up, RotorSpeed);
                }

                Bounds newB = ModelBounds(heli, root);
                if (any && newB.size != Vector3.zero)
                {
                    float k = Largest(oldB.size) / Largest(newB.size);
                    root.localScale = Vector3.one * k;
                    newB = ModelBounds(heli, root);
                    root.localPosition += oldB.center - newB.center; // helikopterin durduğu yere (kapsül ve gölge ona göre)
                }
                if (EatEffectSetup.TryCrumbColors(root, out Color crumbA, out Color crumbB))
                {
                    var d0 = new SerializedObject(futData);
                    d0.FindProperty("_crumbColorA").colorValue = crumbA;
                    d0.FindProperty("_crumbColorB").colorValue = crumbB;
                    d0.ApplyModifiedPropertiesWithoutUndo();
                }
                var eb = contents.GetComponent<EnemyBase>();
                if (eb != null)
                {
                    var so = new SerializedObject(eb);
                    so.FindProperty("_data").objectReferenceValue = futData;
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
                ok = true;
            }
            GameObject futPrefab = PrefabUtility.SaveAsPrefabAsset(contents, futPrefabPath);
            PrefabUtility.UnloadPrefabContents(contents);

            var d = new SerializedObject(futData);
            d.FindProperty("_displayName").stringValue = "Savaş Dronu";
            d.FindProperty("_hudName").stringValue = "SAVAŞ DRONU";
            d.FindProperty("_prefab").objectReferenceValue = futPrefab;
            d.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(futData);
            map[cityData] = futData;
            map[AssetDatabase.LoadAssetAtPath<GameObject>(cityPrefabPath)] = futPrefab;
            log.AppendLine(ok ? "OK Savaş dronu ← helikopter" : "UYARI gunship: Heli bulunamadı");
        }

        // ---------- yayalar ----------

        private static void SkinPedestrian(string city, string futName, string display, string[] meshes, Material fut,
            Dictionary<Object, Object> map, StringBuilder log)
        {
            string cityPath = $"{PedFolder}/{city}.asset";
            string futPath = $"{PedFolder}/{futName}.asset";
            var cityData = AssetDatabase.LoadAssetAtPath<PedestrianData>(cityPath);
            if (cityData == null) { log.AppendLine($"ATLANDI {city}"); return; }
            if (AssetDatabase.LoadAssetAtPath<PedestrianData>(futPath) == null) AssetDatabase.CopyAsset(cityPath, futPath);
            var futData = AssetDatabase.LoadAssetAtPath<PedestrianData>(futPath);

            var so = new SerializedObject(futData);
            var cityPrefab = new SerializedObject(cityData).FindProperty("_prefab").objectReferenceValue as GameObject;
            string prefabPath = $"{PedPrefabFolder}/Pedestrian_{futName.Replace("PedestrianData_", "")}.prefab";
            if (cityPrefab != null)
            {
                AssetDatabase.DeleteAsset(prefabPath);
                AssetDatabase.CopyAsset(AssetDatabase.GetAssetPath(cityPrefab), prefabPath);
                GameObject contents = PrefabUtility.LoadPrefabContents(prefabPath);
                foreach (MeshRenderer r in contents.GetComponentsInChildren<MeshRenderer>(true)) r.sharedMaterial = fut;
                MeshFilter first = CityKitPipeline.LoadSourceMesh(meshes[0]);
                Transform model = contents.transform.Find("Model");
                if (model != null && first != null)
                {
                    CityKitPipeline.ApplyModelTransform(model, first, meshes[0]);
                    var mf = model.GetComponent<MeshFilter>();
                    if (mf != null) mf.sharedMesh = first.sharedMesh;
                }
                PrefabUtility.SaveAsPrefabAsset(contents, prefabPath);
                PrefabUtility.UnloadPrefabContents(contents);
                so.FindProperty("_prefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            }
            SerializedProperty variants = so.FindProperty("_variantMeshes");
            variants.arraySize = meshes.Length;
            for (int i = 0; i < meshes.Length; i++)
            {
                MeshFilter src = CityKitPipeline.LoadSourceMesh(meshes[i]);
                variants.GetArrayElementAtIndex(i).objectReferenceValue = src != null ? src.sharedMesh : null;
            }
            so.FindProperty("_rigs").ClearArray(); // PedestrianRigSetup yeniden böler
            so.FindProperty("_displayName").stringValue = display;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(futData);
            map[cityData] = futData;
            log.AppendLine($"OK yaya {futName}: {string.Join(", ", meshes)}");
        }

        // ---------- yardımcılar ----------

        // `part` altındaki bütün mesh'lerin `space` yerel uzayındaki sınırları (prefab asset'inde de çalışır).
        private static Bounds ModelBounds(Transform space, Transform part)
        {
            Bounds b = default;
            bool any = false;
            if (part == null) return b;
            foreach (MeshFilter f in part.GetComponentsInChildren<MeshFilter>(true))
            {
                if (f.sharedMesh == null) continue;
                Bounds mb = MeshBounds(space, f);
                if (!any) { b = mb; any = true; } else b.Encapsulate(mb);
            }
            return b;
        }

        private static Bounds MeshBounds(Transform space, MeshFilter f)
        {
            Matrix4x4 m = space.worldToLocalMatrix * f.transform.localToWorldMatrix;
            Bounds src = f.sharedMesh.bounds;
            Bounds b = default;
            for (int i = 0; i < 8; i++)
            {
                Vector3 c = src.center + Vector3.Scale(src.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                Vector3 p = m.MultiplyPoint3x4(c);
                if (i == 0) b = new Bounds(p, Vector3.zero); else b.Encapsulate(p);
            }
            return b;
        }

        private static float Largest(Vector3 s) => Mathf.Max(s.x, s.y, s.z);

        private static void CopyAndMap(string path, Dictionary<Object, Object> map)
        {
            string file = System.IO.Path.GetFileName(path);
            if (file.StartsWith("Med_") || file.StartsWith(Prefix)) return; // başka haritanın kopyası
            string dir = System.IO.Path.GetDirectoryName(path).Replace('\\', '/');
            string futPath = $"{dir}/{Prefix}{file}";
            if (AssetDatabase.LoadAssetAtPath<Object>(futPath) == null) AssetDatabase.CopyAsset(path, futPath);
            map[AssetDatabase.LoadAssetAtPath<Object>(path)] = AssetDatabase.LoadAssetAtPath<Object>(futPath);
        }

        private static int Remap(Object target, Dictionary<Object, Object> map)
        {
            var so = new SerializedObject(target);
            SerializedProperty it = so.GetIterator();
            int n = 0;
            while (it.Next(true))
            {
                if (it.propertyType != SerializedPropertyType.ObjectReference) continue;
                Object v = it.objectReferenceValue;
                if (v != null && map.TryGetValue(v, out Object to) && to != null && to != v)
                {
                    it.objectReferenceValue = to;
                    n++;
                }
            }
            if (n > 0)
            {
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(target);
            }
            return n;
        }
    }
}
