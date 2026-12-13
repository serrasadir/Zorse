using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using BlobSurvivor.Core;
using BlobSurvivor.Data;
using BlobSurvivor.Entities;
using BlobSurvivor.Entities.Pedestrians;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace BlobSurvivor.EditorTools
{
    // Tools → Blob.io → Vesper Coil Haritasını Kur: 3. harita (distopik gelecek). Yerleşim prototipten gelir:
    // ~/Developer/distopia-map/vesper-coil-172 → `node export_unity.cjs` → Art/City/Future/map3.json. Modeller
    // zorse-blender/build_future.py (--export → Art/City/Future).
    //  - Sahne yoksa GameScene'in kopyası olarak açılır (oyun sistemleri, UI, spawner'lar hazır); şehrin kökleri silinir.
    //  - Bina = yenebilir modül: prototipteki boyutuna ölçeklenen kit binası, tier boydan (TierRules). Çift modül iki
    //    binanın yan yana durduğu tek lokma.
    //  - Core suru (parça parça), köşe direkleri ve kontrol noktaları da bina gibi yenir (tier boydan). Nirengi yapıları
    //    yenmez (Environment). Göz blob'u izler, halka/pano/çanak döner.
    //  - Zemin tek mesh (palet hücreleri): parsel, kaldırım, asfalt, şerit çizgileri, meydanlar.
    //  - Trafik: hover araçlar yol çizgilerinden üretilen şerit döngülerinde (CarSpawner.LaneLoop, TrafficLanes).
    // Tekrar çalıştırmak güvenli: kök ve üretilen veri baştan kurulur. Sahnedeki elle değişiklik silinir.
    public static class VesperCoilBuilder
    {
        internal const string ScenePath = "Assets/_Project/Scenes/VesperCoilScene.unity";
        private const string CityScenePath = "Assets/_Project/Scenes/GameScene.unity";
        private const string LayoutPath = CityKitPipeline.FutureRoot + "/map3.json";
        internal const string GeneratedFolder = CityKitPipeline.FutureRoot + "/Generated";
        private const string DataFolder = "Assets/_Project/ScriptableObjects/Consumables/VesperCoil";
        private const string BuildingDataFolder = DataFolder + "/Buildings";
        private const string LitterDataFolder = DataFolder + "/Litter";
        private const string LitterPrefabFolder = "Assets/_Project/Prefabs/Consumables/VesperCoil";
        private const string RootName = "VesperCoil_Level";
        private static readonly string[] OldRoots = { "City_Level01", "CityShore", "RoadNetwork", RootName };

        private const float RootY = 0.01f;             // zemin mesh'i Ground plane'in hemen üstünde
        private const float WallThickness = 0.9f;      // prototipteki sur kalınlığı (gedik ölçüleri buna göre)
        private const float BorderWidth = 40f;         // harita dışı koyu şerit: kamera kenarda boşluk görmesin
        private const float CityLitterLongest = 0.55f; // şehrin yerdeki yiyecekleri (en uzun kenar ortalaması)

        internal static readonly string[] Litter = // yerdeki yiyecek; Çöp Fırlatma mermileri de (FutureSkinSetup)
        {
            "J_FutRationCan", "J_FutNutriBar", "J_FutNoodleCup", "J_FutSynthDonut",
            "J_FutEnergyCell", "J_FutDataChip", "J_FutSodaCan", "J_FutSushiCapsule",
        };

        // ---------- yerleşim (map3.json) ----------
#pragma warning disable 0649 // JsonUtility doldurur
        [Serializable] private class Road { public string name, kind; public float width; public float[] pts; }
        [Serializable] private class Plaza { public string name; public float x, z, r; }
        [Serializable] private class Module { public string mesh, style; public float x, z, yaw, w, d, h; public int parts, tier; public bool splitAlongX; }
        [Serializable] private class Prop { public string mesh; public float x, z, yaw; }
        [Serializable] private class Segment { public float ax, az, bx, bz, width; }
        [Serializable] private class Point { public float x, z; }
        [Serializable] private class Gate { public float x, z, yaw, width; }
        [Serializable] private class Landmark { public string kind, name; public float x, z, r; }
        [Serializable] private class District { public string name; public float x, z; }

        [Serializable]
        private class Layout
        {
            public float half, kerb, startX, startZ;
            public Road[] roads;
            public Plaza[] plazas;
            public Module[] modules;
            public Prop[] props;
            public Segment[] walls, breaches;
            public Point[] posts;
            public Gate[] checkpoints;
            public Landmark[] landmarks;
            public District[] districts;
        }
#pragma warning restore 0649

        [MenuItem("Tools/Blob.io/Vesper Coil Haritasını Kur")]
        public static void Build()
        {
            AssetDatabase.Refresh();
            var json = AssetDatabase.LoadAssetAtPath<TextAsset>(LayoutPath);
            if (json == null) { Debug.LogError($"[VesperCoil] {LayoutPath} yok: vesper-coil-172'de `node export_unity.cjs`."); return; }
            Layout layout = JsonUtility.FromJson<Layout>(json.text);
            Material palette = CityKitPipeline.GetFutureMaterial();
            if (palette == null) { Debug.LogError("[VesperCoil] FuturePalette.png yok: build_future.py --export."); return; }
            CityVisualFixes.CreateGhost(CityKitPipeline.FutureMaterialPath); // kamera önündeki bina saydam (CameraOcclusionFader)
            if (!OpenScene()) return;

            foreach (string name in OldRoots)
                for (GameObject old = GameObject.Find(name); old != null; old = GameObject.Find(name))
                    Object.DestroyImmediate(old);

            EnsureFolder(GeneratedFolder);
            EnsureFolder(DataFolder);
            ResetFolder(BuildingDataFolder);
            EnsureFolder(LitterDataFolder);
            EnsureFolder(LitterPrefabFolder);

            var root = new GameObject(RootName);
            root.transform.position = new Vector3(0f, RootY, 0f);
            var report = new StringBuilder();

            BuildGround(layout, palette, root.transform);
            int buildings = BuildModules(layout, palette, root.transform, report);
            int props = BuildProps(layout, palette, root.transform);
            BuildWall(layout, palette, root.transform);
            BuildLandmarks(layout, palette, root.transform);
            CityExpansion.BuildBounds(root.transform, layout.half); // MapBounds "CityBounds"ı adla bulur
            root.AddComponent<CityLevel>(); // yenen binaları run başında geri açar (çocuklar kurulduktan sonra)
            root.AddComponent<FutureMap>(); // düşman adları ve run sonu metinleri

            List<ConsumableData> litter = BuildLitter(palette);
            ConfigureScene(layout, litter);
            ApplyLook();
            MapBuildTools.SetupMinimap(Rect.MinMaxRect(-layout.half, -layout.half, layout.half, layout.half),
                "Assets/_Project/Resources/UI/VesperCoilSceneMinimap.png");

            // GameScene'in NavMesh asset'ine yazmasın: bağı kopar, bake bu sahnenin klasörüne yenisini yazar.
            foreach (NavMeshSurface surface in Object.FindObjectsByType<NavMeshSurface>(FindObjectsInactive.Include))
            {
                string dataPath = surface.navMeshData != null ? AssetDatabase.GetAssetPath(surface.navMeshData) : null;
                if (dataPath != null && !dataPath.Contains("/VesperCoilScene/")) surface.navMeshData = null;
            }
            CityKitPipeline.BakeNavMesh();
            AddToBuildSettings();
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(root.scene);
            EditorSceneManager.SaveScene(root.scene);

            string skin = FutureSkinSetup.Apply(); // düşman/boss/yaya/dalga kopyaları (sahneyi kaydeder)
            report.AppendLine(skin);

            string summary = $"bina={buildings}, eşya={props}, sur={layout.walls.Length}, kontrol noktası={layout.checkpoints.Length}, " +
                             $"gedik={layout.breaches.Length}, nirengi={layout.landmarks.Length}, yerdeki yiyecek={litter.Count}, " +
                             $"başlangıç=({layout.startX:0.0}, {layout.startZ:0.0})";
            System.IO.File.WriteAllText("Temp/vesper_build.txt", summary + "\n" + report);
            Debug.Log($"[VesperCoil] Kuruldu: {summary}. Tier dağılımı Temp/vesper_build.txt. NavMesh bake bitince tekrar kaydet (Cmd+S).");
        }

        // ---------- ışık ----------

        // Şehrin ışığı (beyaz, güçlü ortam) düz binalarda yüzleri aynı tona boğuyordu. Burada ortam düşük ve soğuk
        // (mor-mavi alacakaranlık), güneş sıcak ve doğu-güneydoğudan: doğu yüzü aydınlık, güney yarı, batı gölgede.
        [MenuItem("Tools/Blob.io/Vesper Coil Işığını Uygula")]
        public static void ApplyLookMenu()
        {
            if (SceneManager.GetActiveScene().path != ScenePath) { Debug.LogError("[VesperCoil] Önce VesperCoilScene'i aç."); return; }
            ApplyLook();
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
            Debug.Log("[VesperCoil] Işık uygulandı.");
        }

        internal static readonly Vector3 SunFrom = new Vector3(0.72f, 0.62f, -0.32f); // güneşe doğru (x doğu, z kuzey)

        internal static void ApplyLook()
        {
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.56f, 0.58f, 0.74f);
            RenderSettings.ambientEquatorColor = new Color(0.42f, 0.42f, 0.56f);
            RenderSettings.ambientGroundColor = new Color(0.26f, 0.25f, 0.34f);
            RenderSettings.ambientIntensity = 1f;
            DynamicGI.UpdateEnvironment();

            foreach (Light light in Object.FindObjectsByType<Light>(FindObjectsInactive.Include))
            {
                if (light.type != LightType.Directional) continue;
                light.color = new Color(1f, 0.9f, 0.78f);
                light.intensity = 1.35f;
                light.shadows = LightShadows.Soft;
                light.shadowStrength = 0.8f;
                light.transform.rotation = Quaternion.LookRotation(-SunFrom.normalized);
                break;
            }
        }

        // ---------- sahne ----------

        private static bool OpenScene()
        {
            Scene active = SceneManager.GetActiveScene();
            if (active.path == ScenePath) return true;
            if (active.isDirty)
            {
                Debug.LogError($"[VesperCoil] Açık sahne ({active.name}) kaydedilmemiş: önce kaydet, sonra tekrar çalıştır.");
                return false;
            }
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) == null && !AssetDatabase.CopyAsset(CityScenePath, ScenePath))
            {
                Debug.LogError($"[VesperCoil] {CityScenePath} kopyalanamadı.");
                return false;
            }
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            return true;
        }

        // ---------- trafik ----------
        private static readonly string[] CarMeshes = { "V_HoverCar", "V_HoverCarRed", "V_HoverTruck", "V_HoverBus" };
        private const float CarRoadY = MainY + RootY; // bulvar yüzeyi (dünya)

        [MenuItem("Tools/Blob.io/Vesper Coil Trafiğini Kur")]
        private static void TrafficMenu()
        {
            if (SceneManager.GetActiveScene().path != ScenePath) { Debug.LogError("[VesperCoil] VesperCoilScene açık değil."); return; }
            var json = AssetDatabase.LoadAssetAtPath<TextAsset>(LayoutPath);
            if (json == null) { Debug.LogError($"[VesperCoil] {LayoutPath} yok."); return; }
            Debug.Log("[VesperCoil] Trafik: " + SetupTraffic(JsonUtility.FromJson<Layout>(json.text)));
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
        }

        // Hover araçlar + yol çizgilerinden şerit döngüleri; şerit yolun yarı genişliğinin ortasında (şehirde olduğu gibi).
        private static string SetupTraffic(Layout layout)
        {
            var obstacles = new List<Vector3>(); // nirengi yapıları (meydan ortasında olanlar dahil): etrafından dolaşılır
            foreach (Landmark l in layout.landmarks) obstacles.Add(new Vector3(l.x, l.z, l.r));
            var loops = new List<Vector3[]>();
            foreach (Road r in layout.roads) loops.AddRange(TrafficLanes.Loops(Points(r), r.width / 4f, CarRoadY, obstacles));
            return TrafficLanes.Apply(CarMeshes, CityKitPipeline.GetFutureMaterial(), loops, 2, RigHover);
        }

        private const string HoverGlowTexture = "Assets/_Project/Art/FX/HeliShadowBody.png"; // yumuşak kenarlı gövde lekesi
        private const string HoverGlowMaterial = "Assets/_Project/Art/FX/Mat_HoverGlow.mat";  // prefab'larda referanslı: build'de kalır
        private const float HoverGlowY = CarRoadY + 0.01f;
        private const float HoverLift = 0.4f;   // gövde yüksekliğinin katı kadar boşluk
        private const float HoverBobAmplitude = 0.1f;

        // Yukarıdan bakınca uçtuğu belli olsun: gövde yerden kalkık (altında boşluk), gerçek gölge yana düşer (güneş yandan),
        // altında yerde camgöbeği hover ışığı (kökte, yerde kalır), gövde iner kalkar (HoverBob).
        private static void RigHover(BlobSurvivor.Entities.Vehicles.CarController car, string mesh)
        {
            Material glow = HoverGlow();
            if (glow == null) { Debug.LogWarning("[VesperCoil] " + HoverGlowTexture + " yok: Final Boss Helikopterini Uygula."); return; }
            string path = AssetDatabase.GetAssetPath(car.gameObject);
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            Transform model = root.transform.Find("Model");
            var body = model.GetComponent<MeshRenderer>();
            Bounds b = body.bounds;
            model.localPosition += Vector3.up * (b.size.y * HoverLift);

            GameObject quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Object.DestroyImmediate(quad.GetComponent<Collider>());
            quad.name = "HoverGlow";
            quad.layer = root.layer;
            quad.transform.SetParent(root.transform, false);
            quad.transform.localPosition = new Vector3(b.center.x, HoverGlowY - CarSpawnY(), b.center.z);
            quad.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            quad.transform.localScale = new Vector3(b.size.x * 1.15f, b.size.z * 1.05f, 1f);
            var qr = quad.GetComponent<MeshRenderer>();
            qr.sharedMaterial = glow;
            qr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            qr.receiveShadows = false;

            var bob = root.AddComponent<BlobSurvivor.Entities.Vehicles.HoverBob>();
            var so = new SerializedObject(bob);
            so.FindProperty("_model").objectReferenceValue = model;
            so.FindProperty("_body").objectReferenceValue = body;
            so.FindProperty("_amplitude").floatValue = HoverBobAmplitude;
            so.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root, path);
            PrefabUtility.UnloadPrefabContents(root);
        }

        // Camgöbeği, eklemeli (ışık gibi parlar) URP Unlit: helikopter gölgesinin yumuşak dokusuyla.
        private static Material HoverGlow()
        {
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(HoverGlowTexture);
            if (tex == null) return null;
            var mat = AssetDatabase.LoadAssetAtPath<Material>(HoverGlowMaterial);
            if (mat == null)
            {
                mat = new Material(Shader.Find("Universal Render Pipeline/Unlit")) { name = "Mat_HoverGlow" };
                AssetDatabase.CreateAsset(mat, HoverGlowMaterial);
            }
            mat.SetTexture("_BaseMap", tex);
            mat.SetColor("_BaseColor", new Color(0.25f, 0.95f, 1f, 0.7f));
            mat.SetFloat("_Surface", 1f);   // saydam
            mat.SetFloat("_Blend", 2f);     // eklemeli
            mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.One);
            mat.SetFloat("_SrcBlendAlpha", (float)UnityEngine.Rendering.BlendMode.One);
            mat.SetFloat("_DstBlendAlpha", (float)UnityEngine.Rendering.BlendMode.One);
            mat.SetFloat("_ZWrite", 0f);
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            EditorUtility.SetDirty(mat);
            return mat;
        }

        // Arabanın kökü CarData'nın yüksekliğinde doğar (CarController).
        private static float CarSpawnY()
        {
            var spawner = Object.FindAnyObjectByType<BlobSurvivor.Entities.Vehicles.CarSpawner>(FindObjectsInactive.Include);
            var data = spawner != null ? new SerializedObject(spawner).FindProperty("_carData").objectReferenceValue as CarData : null;
            return data != null ? data.SpawnYOffset : 0f;
        }

        private static void ConfigureScene(Layout layout, List<ConsumableData> litter)
        {
            Debug.Log("[VesperCoil] Trafik: " + SetupTraffic(layout));
            CityKitPipeline.AssignEnemyMapExtent(layout.half - 1f);
            SetFloat<ConsumableSpawner>("_mapHalfExtent", layout.half - 2f);
            SetFloat<PedestrianSpawner>("_mapHalfExtent", layout.half - 2f);

            ConsumableSpawner food = Object.FindAnyObjectByType<ConsumableSpawner>(FindObjectsInactive.Include);
            if (food != null && litter.Count > 0)
            {
                var so = new SerializedObject(food);
                SerializedProperty pool = so.FindProperty("_consumablePool");
                pool.arraySize = litter.Count;
                for (int i = 0; i < litter.Count; i++) pool.GetArrayElementAtIndex(i).objectReferenceValue = litter[i];
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            GameObject blob = GameObject.FindWithTag("Blob");
            if (blob != null) blob.transform.position = new Vector3(layout.startX, blob.transform.position.y, layout.startZ);

            // Ground plane: sadece çarpışma (zemin mesh'i görünür olan), haritayı ve dış şeridi taşısın.
            GameObject groundPlane = GameObject.Find("Ground");
            if (groundPlane != null)
            {
                float s = (layout.half + BorderWidth) / 5f; // Unity Plane 10 × 10
                groundPlane.transform.localScale = new Vector3(s, 1f, s);
                if (groundPlane.TryGetComponent(out MeshRenderer r)) r.enabled = false;
            }
        }

        private static void AddToBuildSettings()
        {
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            if (scenes.Any(s => s.path == ScenePath)) return;
            scenes.Add(new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        // ---------- zemin ----------

        // FuturePalette hücre sırası (kit_future.py PAL): yalnız zeminin kullandıkları.
        private const int Black = 0, Char = 1, CharLight = 2, Steel = 3, SteelLight = 4, NavyDark = 12, Cyan = 21, Yellow = 27;
        private const int PatternNone = 0, PatternWalk = 1, PatternAsphalt = 2, PatternLot = 3; // FutureGround.shader
        private const float LotY = 0f, WalkY = 0.01f, AsphaltY = 0.02f, MainY = 0.024f, MarkY = 0.03f; // bulvar sokağın üstünde

        private static void BuildGround(Layout layout, Material palette, Transform parent)
        {
            var g = new MeshBuilder { Pattern = PatternLot };
            float e = layout.half;
            g.Quad(new Vector2(-e, -e), new Vector2(e, -e), new Vector2(e, e), new Vector2(-e, e), LotY, Steel);

            // Kaldırım, sonra asfalt (her yol önce kendi kaldırımıyla; kavşaklarda diskler birleştirir).
            // Karolar tek dünya ızgarasında: kavşakta üst üste binen kaldırımlar aynı rengi çizer (titreşmez).
            g.Pattern = PatternWalk;
            foreach (Road r in layout.roads)
            {
                Vector2[] pts = Points(r);
                for (int i = 0; i < pts.Length - 1; i++) g.Strip(pts[i], pts[i + 1], r.width + 2f * layout.kerb, WalkY, SteelLight);
                foreach (Vector2 p in pts) if (Inside(p, e - 6f)) g.Disc(p, r.width / 2f + layout.kerb, WalkY, SteelLight, 16);
            }
            foreach (Plaza pl in layout.plazas) g.Disc(new Vector2(pl.x, pl.z), pl.r + layout.kerb, WalkY, SteelLight, 32);
            g.Pattern = PatternAsphalt;
            foreach (Road r in layout.roads)
            {
                Vector2[] pts = Points(r);
                int col = r.kind == "main" ? Char : CharLight;
                float y = r.kind == "main" ? MainY : AsphaltY;
                for (int i = 0; i < pts.Length - 1; i++) g.Strip(pts[i], pts[i + 1], r.width, y, col);
                foreach (Vector2 p in pts) if (Inside(p, e - 6f) || r.kind == "ring") g.Disc(p, r.width / 2f, y, col, 16);
            }
            foreach (Plaza pl in layout.plazas)
            {
                var c = new Vector2(pl.x, pl.z);
                g.Disc(c, pl.r, MainY, Char, 32);
                g.Ring(c, pl.r * 0.8f, 0.15f, MarkY, Cyan, 40);
            }
            g.Pattern = PatternNone;
            // Şerit çizgileri: bulvarlarda neon kenar + sarı kesik orta çizgi, sokaklarda sadece kesik çizgi.
            foreach (Road r in layout.roads)
            {
                Vector2[] pts = Points(r);
                for (int i = 0; i < pts.Length - 1; i++)
                {
                    Vector2 a = pts[i], b = pts[i + 1], u = (b - a).normalized, n = new Vector2(-u.y, u.x);
                    float len = Vector2.Distance(a, b);
                    for (float s = 2.5f; s + 2f < len - 2.5f; s += 5f)
                    {
                        Vector2 p = a + u * s;
                        if (InPlaza(layout, p, 0.5f)) continue;
                        g.Strip(p, p + u * 2f, 0.14f, MarkY, Yellow);
                    }
                    if (r.kind != "main" || len < 6f) continue;
                    // Kenar çizgisi parça parça: meydanın içinden geçmesin.
                    const float step = 1.5f;
                    foreach (float side in new[] { -1f, 1f })
                    {
                        Vector2 o = n * side * (r.width / 2f - 0.7f);
                        for (float t = 2.5f; t < len - 2.5f; t += step)
                        {
                            Vector2 p0 = a + u * t + o, p1 = a + u * Mathf.Min(t + step, len - 2.5f) + o;
                            if (InPlaza(layout, p0, 0.3f) || InPlaza(layout, p1, 0.3f)) continue;
                            if (OnOtherRoad(layout, r, p0) || OnOtherRoad(layout, r, p1)) continue; // kavşağın içi
                            g.Strip(p0, p1, 0.1f, MarkY, Cyan);
                        }
                    }
                }
            }

            GameObject ground = g.Build("VesperCoil_Ground", $"{GeneratedFolder}/VesperCoilGround.asset", GroundMaterial(palette), parent);
            ground.layer = LayerMask.NameToLayer("Ground");
            if (ground.TryGetComponent(out MeshRenderer gr)) gr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            // Harita dışı: koyu şerit, NavMesh'e girmez.
            var border = new MeshBuilder();
            float o2 = e + BorderWidth;
            border.Quad(new Vector2(-o2, -o2), new Vector2(o2, -o2), new Vector2(o2, -e), new Vector2(-o2, -e), LotY - 0.005f, NavyDark);
            border.Quad(new Vector2(-o2, e), new Vector2(o2, e), new Vector2(o2, o2), new Vector2(-o2, o2), LotY - 0.005f, NavyDark);
            border.Quad(new Vector2(-o2, -e), new Vector2(-e, -e), new Vector2(-e, e), new Vector2(-o2, e), LotY - 0.005f, NavyDark);
            border.Quad(new Vector2(e, -e), new Vector2(o2, -e), new Vector2(o2, e), new Vector2(e, e), LotY - 0.005f, NavyDark);
            GameObject edge = border.Build("VesperCoil_Border", $"{GeneratedFolder}/VesperCoilBorder.asset", palette, parent);
            if (edge.TryGetComponent(out MeshRenderer er)) er.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var ignore = edge.AddComponent<NavMeshModifier>();
            ignore.ignoreFromBuild = true;
        }

        private const string GroundMaterialPath = "Assets/_Project/Art/City/Future/Mat_FutureGround.mat";

        // Zemin: palet × desen (BlobSurvivor/FutureGround). Sahnede referanslı, build'de kalır.
        private static Material GroundMaterial(Material palette)
        {
            Shader shader = Shader.Find("BlobSurvivor/FutureGround");
            var mat = AssetDatabase.LoadAssetAtPath<Material>(GroundMaterialPath);
            if (mat == null)
            {
                mat = new Material(shader) { name = "Mat_FutureGround" };
                AssetDatabase.CreateAsset(mat, GroundMaterialPath);
            }
            mat.shader = shader;
            mat.SetTexture("_BaseMap", palette.GetTexture("_BaseMap"));
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Vector2[] Points(Road r)
        {
            var pts = new Vector2[r.pts.Length / 2];
            for (int i = 0; i < pts.Length; i++) pts[i] = new Vector2(r.pts[2 * i], r.pts[2 * i + 1]);
            return pts;
        }

        private static bool Inside(Vector2 p, float e) => Mathf.Abs(p.x) < e && Mathf.Abs(p.y) < e;

        private static bool OnOtherRoad(Layout layout, Road self, Vector2 p)
        {
            foreach (Road r in layout.roads)
            {
                if (r == self) continue;
                Vector2[] pts = Points(r);
                for (int i = 0; i < pts.Length - 1; i++)
                {
                    Vector2 a = pts[i], ab = pts[i + 1] - a;
                    float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(1e-6f, ab.sqrMagnitude));
                    if (Vector2.Distance(p, a + ab * t) < r.width / 2f + 0.2f) return true;
                }
            }
            return false;
        }

        private static bool InPlaza(Layout layout, Vector2 p, float margin) =>
            layout.plazas.Any(pl => Vector2.Distance(p, new Vector2(pl.x, pl.z)) < pl.r + margin);

        // Düz renkli, yukarı bakan zemin parçaları (palet hücresi = tek UV).
        private class MeshBuilder
        {
            private readonly List<Vector3> _v = new List<Vector3>();
            private readonly List<Vector2> _uv = new List<Vector2>();
            private readonly List<Vector2> _pattern = new List<Vector2>();
            private readonly List<int> _t = new List<int>();

            public int Pattern; // sonraki üçgenlerin deseni (FutureGround.shader, TEXCOORD2.x)

            private static Vector2 Cell(int i) => new Vector2((i % 8 + 0.5f) / 8f, (i / 8 + 0.5f) / 8f);

            private void Tri(Vector3 a, Vector3 b, Vector3 c, int col)
            {
                if (Vector3.Cross(b - a, c - a).y < 0f) (b, c) = (c, b); // ön yüz yukarı
                int s = _v.Count;
                _v.Add(a); _v.Add(b); _v.Add(c);
                Vector2 uv = Cell(col);
                _uv.Add(uv); _uv.Add(uv); _uv.Add(uv);
                var pat = new Vector2(Pattern, 0f);
                _pattern.Add(pat); _pattern.Add(pat); _pattern.Add(pat);
                _t.Add(s); _t.Add(s + 1); _t.Add(s + 2);
            }

            private static Vector3 P(Vector2 p, float y) => new Vector3(p.x, y, p.y);

            public void Quad(Vector2 a, Vector2 b, Vector2 c, Vector2 d, float y, int col)
            {
                Tri(P(a, y), P(b, y), P(c, y), col);
                Tri(P(a, y), P(c, y), P(d, y), col);
            }

            public void Strip(Vector2 a, Vector2 b, float width, float y, int col)
            {
                Vector2 u = (b - a).normalized, n = new Vector2(-u.y, u.x) * (width / 2f);
                Quad(a - n, b - n, b + n, a + n, y, col);
            }

            public void Disc(Vector2 c, float r, float y, int col, int n)
            {
                for (int i = 0; i < n; i++)
                {
                    float a0 = i * Mathf.PI * 2f / n, a1 = (i + 1) * Mathf.PI * 2f / n;
                    Tri(P(c, y), P(c + new Vector2(Mathf.Cos(a0), Mathf.Sin(a0)) * r, y), P(c + new Vector2(Mathf.Cos(a1), Mathf.Sin(a1)) * r, y), col);
                }
            }

            public void Ring(Vector2 c, float r, float width, float y, int col, int n)
            {
                for (int i = 0; i < n; i++)
                {
                    float a0 = i * Mathf.PI * 2f / n, a1 = (i + 1) * Mathf.PI * 2f / n;
                    var d0 = new Vector2(Mathf.Cos(a0), Mathf.Sin(a0));
                    var d1 = new Vector2(Mathf.Cos(a1), Mathf.Sin(a1));
                    Quad(c + d0 * (r - width / 2f), c + d1 * (r - width / 2f), c + d1 * (r + width / 2f), c + d0 * (r + width / 2f), y, col);
                }
            }

            public GameObject Build(string name, string assetPath, Material material, Transform parent)
            {
                var mesh = new Mesh { name = name, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
                mesh.SetVertices(_v);
                mesh.SetUVs(0, _uv);
                mesh.SetUVs(2, _pattern);
                mesh.SetTriangles(_t, 0);
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
                AssetDatabase.DeleteAsset(assetPath);
                AssetDatabase.CreateAsset(mesh, assetPath);
                var go = new GameObject(name);
                go.transform.SetParent(parent, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                go.AddComponent<MeshRenderer>().sharedMaterial = material;
                GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic | StaticEditorFlags.NavigationStatic);
                return go;
            }
        }

        // ---------- binalar ----------

        private static int BuildModules(Layout layout, Material palette, Transform parent, StringBuilder report)
        {
            var folder = new GameObject("Buildings").transform;
            folder.SetParent(parent, false);
            var cache = new Dictionary<string, ConsumableData>();
            var tiers = new SortedDictionary<BlobTier, int>();
            int mismatch = 0;
            foreach (Module m in layout.modules)
            {
                GameObject go = BuildModule(m, palette, folder, cache, out BlobTier tier);
                if (go == null) continue;
                tiers[tier] = tiers.TryGetValue(tier, out int n) ? n + 1 : 1;
                if ((int)tier != m.tier + 1) mismatch++; // prototip tier'ı 0'dan sayar
            }
            report.AppendLine("Bina tier'ları: " + string.Join(" · ", tiers.Select(kv => $"{kv.Key} {kv.Value}")) +
                              $" (prototipten farklı: {mismatch})");
            return layout.modules.Length;
        }

        private static GameObject BuildModule(Module m, Material palette, Transform parent, Dictionary<string, ConsumableData> cache, out BlobTier tier)
        {
            tier = BlobTier.Tiny;
            MeshFilter src = CityKitPipeline.LoadSourceMesh(m.mesh);
            if (src == null) return null;

            var root = new GameObject(m.mesh);
            root.transform.SetParent(parent, false);
            int parts = Mathf.Max(1, m.parts);
            Mesh slurp = null;
            for (int i = 0; i < parts; i++)
            {
                // Çift modül: iki bina yan yana, birbirine değerek (aralarında geçit yok, tek lokma).
                float f = parts == 1 ? 0f : (i - (parts - 1) / 2f) / parts;
                Vector3 size = m.splitAlongX ? new Vector3(m.w / parts, m.h, m.d) : new Vector3(m.w, m.h, m.d / parts);
                Vector3 center = m.splitAlongX ? new Vector3(f * m.w, 0f, 0f) : new Vector3(0f, 0f, f * m.d);
                MeshRenderer r = AddFitted(root.transform, src, m.mesh, palette, center, size, i == 0 ? "Model" : "Model" + (i + 1));
                slurp = slurp != null ? slurp : r.GetComponent<MeshFilter>().sharedMesh;
            }

            var footprint = new Bounds(new Vector3(0f, m.h / 2f, 0f), new Vector3(m.w, m.h, m.d));
            tier = MakeEdible(root, m.mesh, footprint.size, new[] { footprint }, slurp, cache);
            CityKitPipeline.ApplyNavBlocker(root, footprint);

            root.transform.localPosition = new Vector3(m.x, 0f, m.z);
            root.transform.localRotation = Quaternion.Euler(0f, m.yaw, 0f);
            SetStatic(root);
            return root;
        }

        // Kökü yenebilir yapar: tier boydan (TierRules), her kutu kökte katı collider + kamera/polis için engel kutusu.
        // Kök yerleştirilmeden (orijinde, dönüşsüz) çağrılır; kutular kökün yerel uzayında. NavMesh hacmi çağıranın işi.
        private static BlobTier MakeEdible(GameObject root, string mesh, Vector3 size, Bounds[] boxes, Mesh slurp, Dictionary<string, ConsumableData> cache)
        {
            float wide = Mathf.Max(size.x, size.z), narrow = Mathf.Min(size.x, size.z);
            BlobTier tier = TierRules.TierFor(mesh, TierRules.SizeOf(new Vector3(wide, size.y, narrow)));
            ConsumableData data = DataFor(mesh, tier, root.transform, cache);

            BoxCollider obstacle = null;
            foreach (Bounds b in boxes)
            {
                var body = root.AddComponent<BoxCollider>();
                body.center = b.center;
                body.size = b.size;
                if (obstacle == null) obstacle = CityKitPipeline.AddObstacle(root, b);
                else
                {
                    var extra = obstacle.gameObject.AddComponent<BoxCollider>(); // CityConsumable engelin bütün kutularını blob'dan ayırır
                    extra.center = b.center;
                    extra.size = b.size;
                }
            }
            var consumable = root.AddComponent<CityConsumable>();
            root.layer = TierLayers.For(tier);
            var so = new SerializedObject(consumable);
            so.FindProperty("_data").objectReferenceValue = data;
            so.FindProperty("_slurpMesh").objectReferenceValue = slurp;
            so.FindProperty("_obstacle").objectReferenceValue = obstacle;
            so.ApplyModifiedPropertiesWithoutUndo();
            return tier;
        }

        // Modeli kökün eksenlerinde verilen kutuya oturtur: ölçek ayrı bir ara objede (model kendi import dönüşünü korur).
        private static MeshRenderer AddFitted(Transform root, MeshFilter src, string mesh, Material palette, Vector3 center, Vector3 size, string name)
        {
            var fit = new GameObject(name).transform;
            fit.SetParent(root, false);
            var model = new GameObject("Mesh");
            model.transform.SetParent(fit, false);
            CityKitPipeline.ApplyModelTransform(model.transform, src, mesh);
            model.AddComponent<MeshFilter>().sharedMesh = src.sharedMesh;
            var r = model.AddComponent<MeshRenderer>();
            r.sharedMaterial = palette;

            Bounds b = LocalBounds(root, r);
            fit.localScale = new Vector3(size.x / Mathf.Max(0.01f, b.size.x), size.y / Mathf.Max(0.01f, b.size.y), size.z / Mathf.Max(0.01f, b.size.z));
            b = LocalBounds(root, r);
            fit.localPosition += new Vector3(center.x - b.center.x, -b.min.y, center.z - b.center.z);
            return r;
        }

        // Renderer sınırları kökün yerel uzayında (kök döndürülmeden önce çağrılır: kök henüz orijinde, dönüşsüz).
        private static Bounds LocalBounds(Transform root, Renderer r)
        {
            Mesh mesh = r.GetComponent<MeshFilter>().sharedMesh;
            Matrix4x4 m = root.worldToLocalMatrix * r.transform.localToWorldMatrix;
            Bounds mb = mesh.bounds;
            Bounds b = default;
            for (int i = 0; i < 8; i++)
            {
                Vector3 corner = mb.center + Vector3.Scale(mb.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                Vector3 p = m.MultiplyPoint3x4(corner);
                if (i == 0) b = new Bounds(p, Vector3.zero); else b.Encapsulate(p);
            }
            return b;
        }

        private static ConsumableData DataFor(string mesh, BlobTier tier, Transform measured, Dictionary<string, ConsumableData> cache)
        {
            string key = $"{mesh}_{tier}";
            if (cache.TryGetValue(key, out ConsumableData data)) return data;
            // Değerler asset oluşturulmadan önce yazılır (sonra yazınca kayıt kayboluyordu: CrownreachMapBuilder.DataFor).
            data = ScriptableObject.CreateInstance<ConsumableData>();
            int mass = (int)TierRules.MassFor(tier);
            var so = new SerializedObject(data);
            so.FindProperty("_displayName").stringValue = mesh;
            so.FindProperty("_scoreValue").intValue = mass;
            so.FindProperty("_massValue").floatValue = mass;
            so.FindProperty("_requiredTier").intValue = (int)tier;
            if (EatEffectSetup.TryCrumbColors(measured, out Color a, out Color b)) EatEffectSetup.SetColors(so, a, b);
            so.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.CreateAsset(data, $"{BuildingDataFolder}/VC_{key}.asset");
            EditorUtility.SetDirty(data);
            AssetDatabase.SaveAssetIfDirty(data);
            cache[key] = data;
            return data;
        }

        // ---------- sokak eşyaları ve sokaktaki kırıntılar ----------

        private static int BuildProps(Layout layout, Material palette, Transform parent)
        {
            var folder = new GameObject("Props").transform;
            folder.SetParent(parent, false);
            var prefabs = new Dictionary<string, GameObject>();
            int n = 0;
            foreach (Prop p in layout.props)
            {
                if (!prefabs.TryGetValue(p.mesh, out GameObject prefab))
                {
                    prefab = CityKitPipeline.BuildPrefab(new CityKitPipeline.CityItem { mesh = p.mesh }, palette);
                    prefabs[p.mesh] = prefab;
                }
                if (prefab == null) continue;
                var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, folder);
                go.transform.localPosition = new Vector3(p.x, 0f, p.z);
                go.transform.localRotation = Quaternion.Euler(0f, p.yaw, 0f);
                n++;
            }
            return n;
        }

        // ---------- sur, kontrol noktaları, gedikler (yenir) ----------

        private static void BuildWall(Layout layout, Material palette, Transform parent)
        {
            var folder = new GameObject("CoreWall").transform;
            folder.SetParent(parent, false);
            MeshFilter wall = CityKitPipeline.LoadSourceMesh("W_CoreWall");
            MeshFilter post = CityKitPipeline.LoadSourceMesh("W_WallBreach");
            MeshFilter gate = CityKitPipeline.LoadSourceMesh("W_CheckpointGate");
            if (wall == null || post == null || gate == null) return;
            const float pieceLength = 4.5f, wallHeight = 2.5f;
            var cache = new Dictionary<string, ConsumableData>();

            // Sur parça parça yenir: her parça ayrı lokma (uzun segment tek parça olsa tier'ı boyundan çok büyük çıkardı).
            foreach (Segment s in layout.walls)
            {
                var a = new Vector3(s.ax, 0f, s.az);
                var b = new Vector3(s.bx, 0f, s.bz);
                float len = Vector3.Distance(a, b);
                int pieces = Mathf.Max(1, Mathf.RoundToInt(len / pieceLength));
                var size = new Vector3(len / pieces, wallHeight, WallThickness);
                for (int i = 0; i < pieces; i++)
                    EdiblePart("WallPiece", folder, wall, "W_CoreWall", palette, a + (b - a) * ((i + 0.5f) / pieces), b - a, size, cache);
            }
            // Köşe direkleri: sur parçalarının birleşimini kapatır (prototipte r 0.75).
            foreach (Point p in layout.posts)
                EdiblePart("WallPost", folder, post, "W_WallBreach", palette, new Vector3(p.x, 0f, p.z), Vector3.right, new Vector3(1.5f, 2.8f, 1.5f), cache);
            // Gedik uçları: kırık sur ucu, sur çizgisinin içinde (gediği daraltmaz).
            foreach (Segment s in layout.breaches)
            {
                var a = new Vector3(s.ax, 0f, s.az);
                var b = new Vector3(s.bx, 0f, s.bz);
                Vector3 u = (b - a).normalized;
                foreach (var (end, dir) in new[] { (a, -u), (b, u) })
                    EdiblePart("BreachEnd", folder, post, "W_WallBreach", palette, end + dir * 0.6f, dir, new Vector3(1.2f, 2.2f, WallThickness + 0.1f), cache);
            }
            // Kontrol noktası: iki direk, açıklık = bulvar + kaldırım; üstteki kiriş havada (çarpışmasız). Bütün kapı tek
            // lokma; kiriş görünür boy kadar yeme alanıyla yenir (yiyebilecek boyda blob'un kafası içinden geçmesin).
            foreach (Gate c in layout.checkpoints)
            {
                var go = new GameObject("Checkpoint");
                go.transform.SetParent(folder, false);
                const float pylon = 1.2f, gateHeight = 6.5f, gateDepth = 1.6f;
                float span = c.width + 2f * pylon;
                MeshRenderer r = AddFitted(go.transform, gate, "W_CheckpointGate", palette, Vector3.zero, new Vector3(span, gateHeight, gateDepth), "Model");
                var boxes = new[] { -1f, 1f }.Select(side => new Bounds(new Vector3(side * (c.width / 2f + pylon / 2f), 2f, 0f), new Vector3(pylon, 4f, gateDepth))).ToArray();
                MakeEdible(go, "W_CheckpointGate", new Vector3(span, gateHeight, gateDepth), boxes, r.GetComponent<MeshFilter>().sharedMesh, cache);
                foreach (Bounds box in boxes)
                    CityKitPipeline.ApplyNavBlocker(PylonBlocker(go, box.center), new Bounds(Vector3.zero, box.size));

                var zoneGo = new GameObject(CityConsumable.EatZoneName) { layer = go.layer };
                zoneGo.transform.SetParent(go.transform, false);
                var zone = zoneGo.AddComponent<BoxCollider>();
                zone.isTrigger = true;
                zone.center = new Vector3(0f, gateHeight / 2f, 0f);
                zone.size = new Vector3(span, gateHeight, gateDepth);
                var so = new SerializedObject(go.GetComponent<CityConsumable>());
                so.FindProperty("_eatZone").objectReferenceValue = zone;
                so.ApplyModifiedPropertiesWithoutUndo();

                go.transform.localPosition = new Vector3(c.x, 0f, c.z);
                go.transform.localRotation = Quaternion.Euler(0f, c.yaw, 0f);
                SetStatic(go);
            }
        }

        // Sur çizgisi boyunca (yerel +X = along) yenebilir parça: model kutuya oturur, katı kutu = aynı kutu.
        private static void EdiblePart(string name, Transform parent, MeshFilter src, string mesh, Material palette, Vector3 position,
                                       Vector3 along, Vector3 size, Dictionary<string, ConsumableData> cache)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            MeshRenderer r = AddFitted(go.transform, src, mesh, palette, Vector3.zero, size, "Model");
            var box = new Bounds(new Vector3(0f, size.y / 2f, 0f), size);
            MakeEdible(go, mesh, size, new[] { box }, r.GetComponent<MeshFilter>().sharedMesh, cache);
            CityKitPipeline.ApplyNavBlocker(go, box);
            go.transform.localPosition = position;
            go.transform.localRotation = Quaternion.Euler(0f, Mathf.Atan2(-along.z, along.x) * Mathf.Rad2Deg, 0f);
            SetStatic(go);
        }

        // Kontrol noktasının her direğine ayrı NavMesh hacmi (kökte tek hacim kapıyı kapatırdı).
        private static GameObject PylonBlocker(GameObject gate, Vector3 center)
        {
            var go = new GameObject("PylonBlocker");
            go.transform.SetParent(gate.transform, false);
            go.transform.localPosition = center;
            return go;
        }

        // ---------- nirengi yapıları (yenmez) ----------

        // Taban + ayrı hareketli parça (Blender'daki yeri) + davranış.
        private static readonly Dictionary<string, (string baseMesh, string part, float partY, string motion)> LandmarkKinds =
            new Dictionary<string, (string, string, float, string)>
            {
                { "spire", ("W_AurelionSpire", "W_AurelionHalo", 17f, "spin12") },
                { "eye", ("W_TheEye", "W_TheEyeHead", 10.6f, "track") },
                { "holo", ("W_HoloMast", "W_HoloMastHead", 9f, "spin25") },
                { "stacks", ("W_TwinStacks", null, 0f, null) },
                { "dish", ("W_ListeningDish", "W_ListeningDishBowl", 6f, "spin8") },
            };

        private static void BuildLandmarks(Layout layout, Material palette, Transform parent)
        {
            var folder = new GameObject("Landmarks").transform;
            folder.SetParent(parent, false);
            foreach (Landmark l in layout.landmarks)
            {
                if (!LandmarkKinds.TryGetValue(l.kind, out var k)) continue;
                MeshFilter src = CityKitPipeline.LoadSourceMesh(k.baseMesh);
                if (src == null) continue;
                var go = new GameObject(l.name) { layer = LayerMask.NameToLayer("Environment") };
                go.transform.SetParent(folder, false);
                var model = new GameObject("Model");
                model.transform.SetParent(go.transform, false);
                CityKitPipeline.ApplyModelTransform(model.transform, src, k.baseMesh);
                model.AddComponent<MeshFilter>().sharedMesh = src.sharedMesh;
                var r = model.AddComponent<MeshRenderer>();
                r.sharedMaterial = palette;
                Bounds foot = CityKitPipeline.ComputeColliderBounds(r);
                CityKitPipeline.AddObstacle(go, foot); // kamera araya girince saydamlaşır
                CityKitPipeline.ApplyNavBlocker(go, foot);
                SetStatic(go);

                if (k.part != null)
                {
                    MeshFilter partSrc = CityKitPipeline.LoadSourceMesh(k.part);
                    if (partSrc != null)
                    {
                        // Pivot objesi dönen/izleyen kısım; model kendi import dönüşüyle onun çocuğu (eksenler karışmasın).
                        var pivot = new GameObject(k.part);
                        pivot.transform.SetParent(go.transform, false);
                        pivot.transform.localPosition = new Vector3(0f, k.partY, 0f);
                        var pm = new GameObject("Model");
                        pm.transform.SetParent(pivot.transform, false);
                        CityKitPipeline.ApplyModelTransform(pm.transform, partSrc, k.part);
                        pm.AddComponent<MeshFilter>().sharedMesh = partSrc.sharedMesh;
                        pm.AddComponent<MeshRenderer>().sharedMaterial = palette;
                        if (k.motion == "track") pivot.AddComponent<TrackBlob>();
                        else if (k.motion != null && k.motion.StartsWith("spin"))
                            pivot.AddComponent<MillSpin>().Setup(Vector3.up, float.Parse(k.motion.Substring(4), CultureInfo.InvariantCulture));
                    }
                }
                go.transform.localPosition = new Vector3(l.x, 0f, l.z);
            }
        }

        // ---------- yerdeki yiyecek havuzu (ConsumableSpawner) ----------

        private static List<ConsumableData> BuildLitter(Material palette)
        {
            var all = new List<ConsumableData>();
            // Ortak çarpan: şehrin yerdeki yiyecekleriyle aynı ortalama boy (aralarındaki fark korunur).
            var sources = Litter.Select(m => (mesh: m, src: CityKitPipeline.LoadSourceMesh(m))).Where(x => x.src != null).ToList();
            if (sources.Count == 0) return all;
            float avg = sources.Average(x => Longest(x.src.sharedMesh.bounds.size, x.src.transform.lossyScale));
            float scale = CityLitterLongest / Mathf.Max(0.01f, avg);

            foreach (var (mesh, src) in sources)
            {
                string name = mesh.Substring(5); // J_FutRationCan → RationCan
                string dataPath = $"{LitterDataFolder}/LitterVC_{name}.asset";
                var data = AssetDatabase.LoadAssetAtPath<ConsumableData>(dataPath);
                if (data == null)
                {
                    data = ScriptableObject.CreateInstance<ConsumableData>();
                    AssetDatabase.CreateAsset(data, dataPath);
                }

                var root = new GameObject("Consumable_VC" + name);
                var model = new GameObject("Model");
                model.transform.SetParent(root.transform, false);
                CityKitPipeline.ApplyModelTransform(model.transform, src, mesh);
                model.transform.localScale *= scale;
                model.AddComponent<MeshFilter>().sharedMesh = src.sharedMesh;
                var mr = model.AddComponent<MeshRenderer>();
                mr.sharedMaterial = palette;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                model.transform.localPosition += Vector3.up * -mr.bounds.min.y;
                Bounds b = mr.bounds;
                var box = root.AddComponent<BoxCollider>();
                box.isTrigger = true;
                Vector3 size = Vector3.Max(b.size, Vector3.one * 0.25f);
                box.size = size;
                box.center = new Vector3(b.center.x, size.y * 0.5f, b.center.z);
                var consumable = root.AddComponent<ConsumableBase>();
                var cso = new SerializedObject(consumable);
                cso.FindProperty("_data").objectReferenceValue = data;
                cso.ApplyModifiedPropertiesWithoutUndo();
                GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, $"{LitterPrefabFolder}/Consumable_VC{name}.prefab");
                Object.DestroyImmediate(root);

                var so = new SerializedObject(data);
                so.FindProperty("_displayName").stringValue = name;
                so.FindProperty("_prefab").objectReferenceValue = prefab;
                so.FindProperty("_scoreValue").intValue = 1;
                so.FindProperty("_massValue").floatValue = 1f;
                so.FindProperty("_requiredTier").intValue = (int)BlobTier.Tiny;
                so.FindProperty("_isHazard").boolValue = false;
                so.FindProperty("_spawnYOffset").floatValue = 0f;
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(data);
                all.Add(data);
            }
            return all;
        }

        private static float Longest(Vector3 size, Vector3 scale)
        {
            Vector3 s = Vector3.Scale(size, scale);
            return Mathf.Max(Mathf.Abs(s.x), Mathf.Abs(s.y), Mathf.Abs(s.z));
        }

        // ---------- yardımcılar ----------

        private static void SetStatic(GameObject go)
        {
            foreach (Transform t in go.GetComponentsInChildren<Transform>(true))
            {
                if (t.GetComponent<MillSpin>() != null || t.GetComponent<TrackBlob>() != null) continue;
                if (t.GetComponentInParent<MillSpin>() != null || t.GetComponentInParent<TrackBlob>() != null) continue;
                GameObjectUtility.SetStaticEditorFlags(t.gameObject, StaticEditorFlags.BatchingStatic);
            }
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            int slash = path.LastIndexOf('/');
            EnsureFolder(path.Substring(0, slash));
            AssetDatabase.CreateFolder(path.Substring(0, slash), path.Substring(slash + 1));
        }

        private static void ResetFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) AssetDatabase.DeleteAsset(path);
            EnsureFolder(path);
        }

        private static void SetFloat<T>(string field, float value) where T : Object
        {
            T target = Object.FindAnyObjectByType<T>(FindObjectsInactive.Include);
            if (target == null) return;
            var so = new SerializedObject(target);
            SerializedProperty prop = so.FindProperty(field);
            if (prop == null) return;
            prop.floatValue = value;
            so.ApplyModifiedProperties();
        }
    }
}
