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
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace BlobSurvivor.EditorTools
{
    // Tools → Blob.io → Crownreach Haritasını Kur: 2. harita. CrownreachScene'i açar (ortaçağ düşman/yaya/boss kurulumu
    // sahnede hazır: MedievalSkinSetup), eski kökleri çıkarır, Art/Crownreach'teki dört bölge FBX'ini
    // (tools/crownreach/build_atlas.py) oynanır hale getirir:
    //  - Dünya 180° döner: tarla güneyde (başlangıç), kale kuzeyde (CastleMap kuralı: bölgeler güneyden kuzeye).
    //  - Teraslar (0 / 1 / 2 / 3 / 3.5 m) y=0'a indirilir: oyun düz zemin varsayar.
    //  - GroundAndDetails mesh'leri bağlı parçalara bölünür: düz olanlar zemin (çarpışmasız), yüksek olanlar (burç, kaya,
    //    süs) kümelenip yenebilir obje olur. Adlı objeler (ev, ağaç, duvar...) tek tek yenebilir; havadakiler (bayrak,
    //    çark, sergideki yiyecek) altındaki objeye bağlanır, onunla yenir.
    //  - Bölge sınırları kapılardan; kapı ve sınır duvarları sabit tier (Little / Medium / Large), kale duvarları Giant.
    //  - Tarla yollarında at arabası trafiği (CarSpawner şerit döngüleri).
    //  - Ada kenarına görünmez duvar, altta su, küçük harita, NavMesh bake. Tekrar çalıştırmak güvenli.
    public static class CrownreachMapBuilder
    {
        private const string Art = "Assets/_Project/Art/Crownreach/";
        private const string GeneratedFolder = Art + "Generated";
        private const string DataFolder = "Assets/_Project/ScriptableObjects/Consumables/Crownreach";
        internal const string ScenePath = "Assets/_Project/Scenes/CrownreachScene.unity";
        private const string MinimapAsset = "Assets/_Project/Resources/UI/CrownreachMinimap.png";
        private const string RootName = "Crownreach_Level";
        private static readonly string[] Districts = { "01_Farmland", "02_WalledTown", "03_Garrison", "04_RoyalCastle" };
        private static readonly string[] OldRoots = { "Castle_Level", "City_Level01", "CityShore", "RoadNetwork", RootName };

        // Orijinal (dönmeden önce) z'ye göre teras yüksekliği: tarla 0, kasaba 1, garnizon 2, kale 3.
        private static float DistrictTerrace(float z) => z > 21f ? 0f : z > -7f ? 1f : z > -31f ? 2f : 3f;
        // Sınır çizgilerinin en düşük tier'ı (parça kendi boyundan büyükse o): tarla çıkışı Medium, kasaba Large, garnizon Giant.
        private static readonly BlobTier[] GateTiers = { BlobTier.Medium, BlobTier.Large, BlobTier.Giant };
        private const BlobTier CastleWallTier = BlobTier.Giant;

        private const float FlatHeight = 0.6f;      // zeminden bu kadar yükselmeyen parça zemin sayılır
        private const float SlabMinArea = 30f;
        private const float GroundSlice = 0.4f;     // çarpışma ayak izi zemine yakın geometriden
        private const float Elevated = 0.3f;        // altı bu kadar havada olan obje altındakine bağlanır
        private const float LineReach = 2.2f;       // sınır çizgisine bu kadar yakın duvar/kule sınırın tier'ını alır
        private static readonly string[] Buildings = { "house", "barn", "tower", "wall", "gate", "mill", "fountain", "stall", "siege", "cart",
            "forge", "tavern", "clocktower", "witchhut", "alchemist", "chapel", "watchtower", "grandstand" }; // yeni köy yapıları da ev gibi engel
        private static readonly string[] MultiBox = { "wall", "gate", "fence" };
        // Atlas oyunun boy kuralına göre büyük (ev ~5 m: blob en son tier'da yerdi). Kale haritasının oranına yakın ölçek.
        internal const float WorldScale = 0.6f;
        // Yerleşim objelerden daha az küçülür: sokaklar/aralar açılır (Bahar: "büyükken geçemiyorum"). Duvar, kapı, çit,
        // bahçe bitkileri ve zemin yerleşimle birlikte uzar (aralarında boşluk kalmasın); ev, ağaç, burç kendi ortasında küçülür.
        // Detaylı prototip enine genişlemeyi kendisi yapıyor (cityX). 1.0: aralar prototipin 1,67 katı (1.2 dağınıktı,
        // 0.9 sıkışıktı; Serra).
        internal const float SpreadScale = 1.0f;
        private static readonly Vector3 Spread = new Vector3(SpreadScale, 1f, SpreadScale);
        // Yayalar blob'un bölgesinde doğar; ilk bölge (tarla) kaleninkinden dar, 25'le kalabalıktı (Serra).
        private const int MaxPedestrians = 15;
        // Tarla zaten yiyecek dolu: yerdeki yiyecek şehirden (40 / 80) az.
        private const int InitialFood = 20;
        private const int MaxFood = 50;
        private static readonly string[] Stretch = { "wall", "gate", "fence", "crop" };
        private static readonly Matrix4x4 Turn = Matrix4x4.Rotate(Quaternion.Euler(0f, 180f, 0f));
        private static readonly Matrix4x4 GroundScale = Turn * Matrix4x4.Scale(new Vector3(SpreadScale, WorldScale, SpreadScale));

        private static Matrix4x4 Placement(Obj o)
        {
            if (Array.IndexOf(Stretch, o.kind) >= 0) return GroundScale;
            var pivot = new Vector3(o.bounds.center.x, 0f, o.bounds.center.z);
            return Turn * Matrix4x4.Translate(Vector3.Scale(pivot, Spread)) * Matrix4x4.Scale(Vector3.one * WorldScale) * Matrix4x4.Translate(-pivot);
        }

        private class Part
        {
            public Mesh mesh;          // FBX mesh'i ya da üretilmiş (dünya uzayında) mesh
            public Matrix4x4 world;    // son dünya dönüşümü
        }

        private class Obj
        {
            public string name, kind;
            public readonly List<Part> parts = new List<Part>();
            public readonly List<Vector3> verts = new List<Vector3>(); // son dünya uzayı
            public readonly List<int> tris = new List<int>();
            public readonly List<Vector2> uvs = new List<Vector2>();
            public Bounds bounds;
            public Obj supporter;
            public readonly List<Obj> riders = new List<Obj>();
            public BlobTier tier;
            public int gateZone = -1;

            // Teras indirilmiş orijinal uzaydan son dünya uzayına.
            public void Place(Matrix4x4 x)
            {
                var old = new List<Part>(parts);
                parts.Clear(); verts.Clear(); tris.Clear(); uvs.Clear();
                foreach (Part p in old) Add(new Part { mesh = p.mesh, world = x * p.world });
            }

            public void Add(Part p)
            {
                parts.Add(p);
                int baseIndex = verts.Count;
                foreach (Vector3 v in p.mesh.vertices) verts.Add(p.world.MultiplyPoint3x4(v));
                foreach (int t in p.mesh.triangles) tris.Add(baseIndex + t);
                Vector2[] uv = p.mesh.uv;
                for (int i = 0; i < p.mesh.vertexCount; i++) uvs.Add(i < uv.Length ? uv[i] : Vector2.zero);
                RecalcBounds();
            }

            public void RecalcBounds()
            {
                bounds = new Bounds(verts[0], Vector3.zero);
                foreach (Vector3 v in verts) bounds.Encapsulate(v);
            }
        }

        // Bağlı parça (aynı konumu paylaşan köşeler birleşir: düz gölgeli mesh'te her yüzün kendi köşesi var).
        private class Comp
        {
            public List<int> tris = new List<int>();
            public Vector3 min = Vector3.positiveInfinity, max = Vector3.negativeInfinity;
            public float offset;
            public bool slab;
            public Vector3 Center => (min + max) * 0.5f;
            public float Area => (max.x - min.x) * (max.z - min.z);
        }

        private class GroundSource
        {
            public string name;
            public Mesh mesh;
            public Vector3[] orig;      // orijinal dünya (dönmeden önce)
            public Vector3[] normals;
            public Vector2[] uv;
            public int[] owner;         // köşe → parça
            public List<Comp> comps;
        }

        [MenuItem("Tools/Blob.io/Crownreach Haritasını Kur")]
        public static void Build()
        {
            AssetDatabase.Refresh();
            // Palet her atlas çıktısında yeniden dizilir: önceki kurulumun okuduğu kopya zemin türlerini karıştırır.
            if (s_paletteRead != null) Object.DestroyImmediate(s_paletteRead);
            s_paletteRead = null;
            if (!OpenScene()) return;
            s_smallProps = 0;
            Material palette = AssetDatabase.LoadAssetAtPath<Material>(Art + "AtlasPalette.mat");
            if (palette == null) { Debug.LogError("[Crownreach] AtlasPalette.mat yok (Art/Crownreach altında olmalı)."); return; }
            CityVisualFixes.CreateGhost(AssetDatabase.GetAssetPath(palette));

            foreach (string n in OldRoots)
                for (GameObject old = GameObject.Find(n); old != null; old = GameObject.Find(n))
                    Object.DestroyImmediate(old);
            ResetFolder(GeneratedFolder);
            ResetFolder(DataFolder);

            // 1) Kaynaklar: zemin parçaları ve adlı objeler (orijinal dünya uzayında).
            var grounds = new List<GroundSource>();
            var named = new List<(string name, Mesh mesh, Matrix4x4 m)>();
            foreach (string d in Districts)
            {
                GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(Art + d + ".fbx");
                if (model == null) { Debug.LogError($"[Crownreach] {d}.fbx yok."); return; }
                GameObject temp = Object.Instantiate(model);
                try
                {
                    temp.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                    foreach (MeshFilter mf in temp.GetComponentsInChildren<MeshFilter>())
                    {
                        if (mf.sharedMesh == null) continue;
                        Matrix4x4 m = mf.transform.localToWorldMatrix;
                        if (mf.name.StartsWith("GroundAndDetails")) grounds.Add(MakeGround(mf.name, mf.sharedMesh, m));
                        else named.Add((mf.name, mf.sharedMesh, m));
                    }
                }
                finally { Object.DestroyImmediate(temp); }
            }

            // 2) Teraslar: geniş düz parçalar (slab) kendi yüksekliğine göre, diğerleri üstünde durduğu slab'a göre iner.
            var slabs = new List<Comp>();
            foreach (GroundSource g in grounds)
                foreach (Comp c in g.comps)
                {
                    float terrace = DistrictTerrace(c.Center.z);
                    c.slab = c.Area > SlabMinArea && c.max.y > -0.2f && c.max.y < terrace + 0.6f;
                    if (!c.slab) continue;
                    float top = Mathf.Round(c.max.y * 2f) / 2f;
                    c.offset = Mathf.Abs(c.max.y - top) < 0.06f && top >= terrace ? top : terrace; // iç kale platformu 3.5
                    slabs.Add(c);
                }
            float Support(Vector3 bottomCenter)
            {
                float best = float.NegativeInfinity, offset = DistrictTerrace(bottomCenter.z);
                foreach (Comp s in slabs)
                {
                    // Pay: teras kenarındaki kapı/duvar iki slab'ın arasında durabilir.
                    if (bottomCenter.x < s.min.x - 1f || bottomCenter.x > s.max.x + 1f || bottomCenter.z < s.min.z - 1f || bottomCenter.z > s.max.z + 1f) continue;
                    if (s.max.y > bottomCenter.y + 0.1f || s.max.y <= best) continue;
                    best = s.max.y;
                    offset = s.offset;
                }
                return offset;
            }
            Matrix4x4 Lower(float offset) => Matrix4x4.Translate(new Vector3(0f, -offset, 0f));

            // 3) Zemin: düz parçalar zemin mesh'ine, yüksek parçalar kümelenip objeye.
            var level = new GameObject(RootName);
            level.AddComponent<CityLevel>(); // yenen objeler run sonunda geri gelir
            var groundParent = new GameObject("Ground_Crownreach").transform;
            groundParent.SetParent(level.transform, false);
            var tall = new List<(GroundSource g, Comp c)>();
            var tallSet = new HashSet<Comp>();
            var groundObjects = new List<GameObject>();
            Material groundMat = GroundMaterial();
            var groundArea = new Rect();
            bool firstPoint = true;
            foreach (GroundSource g in grounds)
                foreach (Vector3 v in g.orig)
                {
                    Vector3 p = GroundScale.MultiplyPoint3x4(v);
                    if (firstPoint) { groundArea = new Rect(p.x, p.z, 0f, 0f); firstPoint = false; }
                    groundArea.xMin = Mathf.Min(groundArea.xMin, p.x); groundArea.xMax = Mathf.Max(groundArea.xMax, p.x);
                    groundArea.yMin = Mathf.Min(groundArea.yMin, p.z); groundArea.yMax = Mathf.Max(groundArea.yMax, p.z);
                }
            var control = new GroundControl(groundArea);
            var shore = new ShoreMask(groundArea);
            foreach (GroundSource g in grounds)
            {
                foreach (Comp c in g.comps)
                {
                    if (c.slab) continue;
                    c.offset = Support(new Vector3(c.Center.x, c.min.y, c.Center.z));
                    if (c.max.y - c.offset > FlatHeight && c.Area < 400f) { tall.Add((g, c)); tallSet.Add(c); }
                }
                var flat = new HashSet<Comp>(g.comps.Where(c => !tallSet.Contains(c)));
                groundObjects.AddRange(GroundObjects(g, flat, palette, groundMat, control, groundParent));
                foreach (Comp c in g.comps) shore.Paint(g, c);
            }
            Material sea = SeaMaterial();
            sea.SetTexture("_ShoreTex", shore.Bake(ShorePath));
            sea.SetVector("_ShoreRect", shore.Rect);
            EditorUtility.SetDirty(sea);
            groundMat.SetTexture("_Control", control.Bake(GeneratedFolder + "/CrownreachGroundControl.png"));
            groundMat.SetVector("_CtrlRect", control.CtrlRect);
            EditorUtility.SetDirty(groundMat);

            var objs = new List<Obj>();
            foreach (List<(GroundSource g, Comp c)> cluster in ClusterTall(tall))
            {
                Mesh mesh = ClusterMesh(cluster, $"Detail_{objs.Count:000}");
                var o = new Obj { name = mesh.name, kind = "detail" };
                o.Add(new Part { mesh = mesh, world = Matrix4x4.identity });
                objs.Add(o);
            }
            foreach (var (name, mesh, m) in named)
            {
                Bounds ob = TransformBounds(mesh.bounds, m);
                float offset = Support(new Vector3(ob.center.x, ob.min.y, ob.center.z));
                if (KindOf(name) == "person") continue; // prototipin duran insan figürleri: yayalar zaten geziyor
                var o = new Obj { name = name, kind = KindOf(name) };
                o.Add(new Part { mesh = mesh, world = Lower(offset) * m });
                objs.Add(o);
            }

            // 4) Havadaki objeler altındakine bağlanır (bayrak burca, çark değirmene, yiyecek sergiye).
            foreach (Obj o in objs)
            {
                if (o.bounds.min.y < Elevated / WorldScale || Array.IndexOf(Buildings, o.kind) >= 0
                    || o.kind == "axe") continue; // yapılar kendi başına; kütükteki balta ayrı yensin (Tiny)
                var p = new Vector3(o.bounds.center.x, o.bounds.min.y, o.bounds.center.z);
                Obj best = null;
                float bestVolume = float.MaxValue;
                foreach (Obj s in objs)
                {
                    if (s == o || s.bounds.min.y >= Elevated / WorldScale) continue;
                    Bounds e = s.bounds;
                    e.Expand(0.6f);
                    if (!e.Contains(p)) continue;
                    float v = s.bounds.size.x * s.bounds.size.y * s.bounds.size.z;
                    if (v < bestVolume) { bestVolume = v; best = s; }
                }
                if (best != null) { o.supporter = best; best.riders.Add(o); }
            }
            // Son yerleşim: bağlı objeler taşıyıcısının dönüşümüyle (bayrak burcun üstünde kalsın).
            foreach (Obj o in objs)
            {
                if (o.supporter != null) continue;
                Matrix4x4 x = Placement(o);
                o.Place(x);
                foreach (Obj r in o.riders) r.Place(x);
            }

            // 5) Bölge sınırları kapılardan.
            List<Obj> gates = objs.Where(o => o.kind == "gate" && o.supporter == null).OrderBy(o => o.bounds.center.z).ToList();
            float[] zLines = gates.Select(g => g.bounds.center.z).ToArray();
            if (zLines.Length != GateTiers.Length)
            {
                Debug.LogWarning($"[Crownreach] {zLines.Length} kapı bulundu (3 bekleniyordu); sınırlar varsayılan.");
                zLines = new[] { -21f * SpreadScale, 7f * SpreadScale, 31f * SpreadScale };
                gates.Clear();
            }
            // Duvar, kapı ve çitler blob boyunda parçalara (kapı tabelası kapının ortasındaki parçaya).
            float SegLenFor(Obj o)
            {
                int line = gates.Contains(o) ? gates.IndexOf(o) : LineOf(o, zLines);
                BlobTier tier = o.kind == "fence" && !gates.Contains(o) ? BlobTier.Little
                    : line >= 0 ? GateTiers[Mathf.Min(line, GateTiers.Length - 1)] : CastleWallTier;
                return Mathf.Max(1.2f, TierRules.BlobDiameter(TierRules.Thresholds[(int)tier - 1]));
            }
            foreach (Obj o in objs.ToList())
            {
                if (o.supporter != null || (o.kind != "wall" && o.kind != "gate" && o.kind != "fence")) continue;
                List<Obj> parts = Segment(o, SegLenFor(o));
                int gi = gates.IndexOf(o);
                if (gi >= 0)
                    gates[gi] = parts.OrderBy(sg => Mathf.Abs(sg.bounds.center.x - o.bounds.center.x) + Mathf.Abs(sg.bounds.center.z - o.bounds.center.z)).First();
                objs.Remove(o);
                objs.AddRange(parts);
            }
            for (int i = 0; i < gates.Count; i++) gates[i].gateZone = i;

            // 6) Ada kenarı: zemin mesh'lerine geçici çarpışma, satır satır yürünebilir genişlik.
            var rows = ScanIsland(groundObjects);
            if (rows.Count == 0) { Debug.LogError("[Crownreach] Zemin taranamadı."); return; }
            float zFirst = rows.Keys.Min(), zLast = rows.Keys.Max();
            System.IO.File.WriteAllLines("Temp/crownreach_rows.txt", rows.Select(r => $"{r.Key} {r.Value.x} {r.Value.y}"));
            // Bölge yan sınırı: satırların ortanca yarı genişliği (en dar satır liman/uç yüzünden bütün haritayı daraltırdı;
            // dışarı düşen doğma adayı zaten NavMesh kontrolünde elenir).
            List<float> halfWidths = rows.Where(r => r.Key > zFirst + 3f && r.Key < zLast - 3f)
                .Select(r => Mathf.Min(-r.Value.x, r.Value.y)).OrderBy(w => w).ToList();
            float side = halfWidths[halfWidths.Count / 2] - 0.5f;
            float half = Mathf.Ceil(Mathf.Max(-zFirst, zLast) + 1f);

            // 7) Objeler.
            ComputeAnimalAreas(objs);
            var objectsParent = new GameObject("Objects").transform;
            objectsParent.SetParent(level.transform, false);
            var dataCache = new Dictionary<string, ConsumableData>();
            var report = new StringBuilder();
            int built = 0;
            Obj keep = null;
            foreach (Obj o in objs)
            {
                if (o.supporter != null) continue;
                o.tier = TierOf(o, zLines);
                if (o.kind == "detail" && MapRegionsZone(zLines, o.bounds.center.z) == zLines.Length
                    && (keep == null || o.bounds.size.y > keep.bounds.size.y)) keep = o;
                built++;
            }
            if (keep != null && keep.bounds.size.y > 5f) keep.tier = BlobTier.Colossal;
            foreach (Obj o in objs)
            {
                if (o.supporter != null) continue;
                GameObject go = BuildObject(o, palette, objectsParent, zLines, dataCache);
                FlattenBase(go);
                report.AppendLine($"{o.name}\t{o.kind}\t{o.tier}\t+{string.Join(",", o.riders.Select(r => r.name))}\tc={Fmt(o.bounds.center)} s={Fmt(o.bounds.size)}\tboxes={go.GetComponents<BoxCollider>().Length}");
            }

            PlaceKingStatue(level.transform);
            BuildEdges(level.transform, rows);
            CityExpansion.BuildBounds(level.transform, half + 2f); // MapBounds "CityBounds"ı adla bulur
            BuildWater(level.transform);

            var castleMap = level.AddComponent<CastleMap>();
            Vector2 keepXZ = keep != null ? new Vector2(keep.bounds.center.x, keep.bounds.center.z) : new Vector2(0f, zLast - 8f);
            castleMap.EditorSetup(zLines, side, keepXZ);
            var minimapWorld = Rect.MinMaxRect(-side - 2f, zFirst - 3f, side + 2f, zLast + 3f); // adanın z aralığı + yanlardan pay

            Debug.Log("[Crownreach] Trafik: " + SetupTraffic());
            CityKitPipeline.AssignEnemyMapExtent(half - 1f);
            SetFloat<ConsumableSpawner>("_mapHalfExtent", half - 2f);
            SetFloat<PedestrianSpawner>("_mapHalfExtent", half - 2f);
            SetInt<PedestrianSpawner>("_maxActive", MaxPedestrians);
            SetInt<ConsumableSpawner>("_initialSpawnCount", InitialFood);
            SetInt<ConsumableSpawner>("_maxActive", MaxFood);

            // Başlangıç: limandaki ana cadde, adanın güney ucundan içeride (Serra).
            GameObject blob = GameObject.FindWithTag("Blob");
            float startZ = -StartProtoZ * SpreadScale;
            if (blob != null) blob.transform.position = new Vector3(0f, blob.transform.position.y, startZ);

            GameObject groundPlane = GameObject.Find("Ground");
            if (groundPlane != null) // Unity Plane 10 × 10: adanın tamamını taşısın
            {
                float s = (half + 20f) / 5f;
                groundPlane.transform.localScale = new Vector3(s, 1f, s);
            }
            Physics.SyncTransforms();
            Collider groundCollider = groundPlane != null ? groundPlane.GetComponent<Collider>() : null;
            string groundInfo = groundCollider != null ? $"{groundCollider.bounds.min}..{groundCollider.bounds.max}" : "YOK";

            // Kale sahnesinin NavMesh asset'ine yazmasın: bağı kopar, bake CrownreachScene altına yenisini yazar.
            foreach (NavMeshSurface surface in Object.FindObjectsByType<NavMeshSurface>(FindObjectsInactive.Include))
            {
                string dataPath = surface.navMeshData != null ? AssetDatabase.GetAssetPath(surface.navMeshData) : null;
                if (dataPath != null && !dataPath.Contains("/CrownreachScene/")) surface.navMeshData = null;
            }
            CityKitPipeline.BakeNavMesh();
            MapBuildTools.SetupMinimap(minimapWorld, MinimapAsset);
            AddToBuildSettings();
            ApplyLook();
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(level.scene);
            EditorSceneManager.SaveScene(level.scene);

            string summary = $"objeler={built} (bağlı {objs.Count - built}), zemin={groundObjects.Count}, sınırlar=[{string.Join(", ", zLines.Select(z => z.ToString("0.0", CultureInfo.InvariantCulture)))}], " +
                             $"side={side:0.0}, half={half:0}, ada z={zFirst}..{zLast}, başlangıç z={startZ}, burç={(keep != null ? keep.name : "yok")}, Ground={groundInfo}";
            System.IO.File.WriteAllText("Temp/crownreach_build.txt", summary + "\n" + report);
            Debug.Log("[Crownreach] Kuruldu: " + summary + $", küçük obje (gölgesiz)={s_smallProps}. NavMesh bake bitince tekrar kaydet (Ctrl+S).");
        }

        private static string Fmt(Vector3 v) => string.Format(CultureInfo.InvariantCulture, "({0:0.0},{1:0.0},{2:0.0})", v.x, v.y, v.z);

        private static int MapRegionsZone(float[] zLines, float z)
        {
            int zone = 0;
            foreach (float l in zLines) if (z > l) zone++;
            return zone;
        }

        private static string KindOf(string name)
        {
            int us = name.IndexOf('_');
            return us > 0 ? name.Substring(0, us) : name;
        }

        private static BlobTier TierOf(Obj o, float[] zLines)
        {
            Vector2 foot = Footprint(o);
            var wdh = new Vector3(foot.x, o.bounds.size.y, foot.y);
            BlobTier size = TierRules.TierForSize(TierRules.SizeOf(wdh));
            BlobTier Max(BlobTier a, BlobTier b) => a > b ? a : b;
            if (o.gateZone >= 0) return Max(size, GateTiers[Mathf.Min(o.gateZone, GateTiers.Length - 1)]);
            int line = LineOf(o, zLines);
            if (line >= 0 && o.kind != "fence") return Max(size, GateTiers[Mathf.Min(line, GateTiers.Length - 1)]);
            // Çitler Little boyunda parçalara bölünür (SegLenFor): boydan tier uçtaki kısa parçayı Tiny, köşedekini Small
            // yapıyordu, çitin bir kısmı yenmeden kalıyordu. Hepsi Little.
            if (o.kind == "fence") return BlobTier.Little;
            if (o.kind == "axe") return BlobTier.Tiny; // kütükteki balta: görünüşü küçük, hep yenebilsin
            bool wallish = o.kind == "wall" || o.kind == "tower" || o.kind == "gate";
            if (wallish && MapRegionsZone(zLines, o.bounds.center.z) == zLines.Length) return Max(size, CastleWallTier);
            return size;
        }

        // Yerdeki en küçük dikdörtgen (uzun, kısa kenar): dünya eksenine hizalı kutu döndürülmüş objede büyür (45°'de
        // ~%40); aynı balık kasası açısına göre farklı tier alıyordu. 2°'lik adımlarla en küçük alanlı yön.
        private static Vector2 Footprint(Obj o)
        {
            Vector3 s = o.bounds.size;
            var best = new Vector2(Mathf.Max(s.x, s.z), Mathf.Min(s.x, s.z));
            if (o.verts.Count == 0) return best;
            float bestArea = best.x * best.y;
            for (int deg = 2; deg < 90; deg += 2)
            {
                float r = deg * Mathf.Deg2Rad, c = Mathf.Cos(r), sn = Mathf.Sin(r);
                float minU = float.MaxValue, maxU = float.MinValue, minV = float.MaxValue, maxV = float.MinValue;
                foreach (Vector3 v in o.verts)
                {
                    float u = v.x * c + v.z * sn, w = -v.x * sn + v.z * c;
                    if (u < minU) minU = u; if (u > maxU) maxU = u;
                    if (w < minV) minV = w; if (w > maxV) maxV = w;
                }
                float du = maxU - minU, dv = maxV - minV;
                if (du * dv >= bestArea) continue;
                bestArea = du * dv;
                best = new Vector2(Mathf.Max(du, dv), Mathf.Min(du, dv));
            }
            return best;
        }

        // Sınıra değen duvar/kule/kapı parçası o sınırın tier'ını alır (birden çoksa büyüğü: geçidi erken açmasın).
        private static int LineOf(Obj o, float[] zLines)
        {
            bool wallish = o.kind == "wall" || o.kind == "tower" || o.kind == "gate" || o.kind == "fence";
            if (!wallish) return -1;
            int line = -1;
            for (int i = 0; i < zLines.Length; i++)
                if (o.bounds.min.z - LineReach < zLines[i] && o.bounds.max.z + LineReach > zLines[i]) line = i;
            return line;
        }

        // ---------- duvar parçaları ----------
        // Bütün sur hattı tek obje olunca küçük blob 40 m'lik duvarı bir lokmada yiyordu (Bahar: "benden büyük şeyleri
        // yiyorum"). Duvar/kapı/çit bağlı parçalarına ayrılır, uzun parçalar segLen boyunda dilimlenir (köşeler dilim
        // aralığına kırpılır: kutu tam bölünür), dilimler segLen ızgarasında gruplanıp ayrı obje olur; mazgallar
        // ortası hangi hücredeyse ona.
        private static List<Obj> Segment(Obj o, float segLen)
        {
            Vector3[] v = o.verts.ToArray();
            int[] t = o.tris.ToArray();
            int[] owner = Components(v, t, out int count);
            var compTris = new List<int>[count];
            for (int i = 0; i < count; i++) compTris[i] = new List<int>();
            for (int i = 0; i < t.Length; i += 3)
            {
                List<int> list = compTris[owner[t[i]]];
                list.Add(t[i]); list.Add(t[i + 1]); list.Add(t[i + 2]);
            }
            var cells = new Dictionary<Vector2Int, (List<Vector3> v, List<Vector2> uv, List<int> t)>();
            Vector2Int Cell(Vector3 c) => new Vector2Int(Mathf.FloorToInt(c.x / segLen), Mathf.FloorToInt(c.z / segLen));
            foreach (List<int> ct in compTris)
            {
                if (ct.Count == 0) continue;
                Vector3 mn = Vector3.positiveInfinity, mx = Vector3.negativeInfinity;
                foreach (int i in ct) { mn = Vector3.Min(mn, v[i]); mx = Vector3.Max(mx, v[i]); }
                bool alongX = mx.x - mn.x >= mx.z - mn.z;
                float lo = alongX ? mn.x : mn.z, hi = alongX ? mx.x : mx.z;
                int pieces = Mathf.Max(1, Mathf.CeilToInt((hi - lo) / segLen - 0.15f));
                for (int k = 0; k < pieces; k++)
                {
                    float a = Mathf.Lerp(lo, hi, (float)k / pieces), b = Mathf.Lerp(lo, hi, (float)(k + 1) / pieces);
                    Vector3 center = (mn + mx) * 0.5f;
                    if (alongX) center.x = (a + b) * 0.5f; else center.z = (a + b) * 0.5f;
                    Vector2Int key = Cell(center);
                    if (!cells.TryGetValue(key, out var cell)) cells[key] = cell = (new List<Vector3>(), new List<Vector2>(), new List<int>());
                    var remap = new Dictionary<int, int>();
                    foreach (int i in ct)
                    {
                        if (!remap.TryGetValue(i, out int n))
                        {
                            Vector3 q = v[i];
                            if (pieces > 1) { if (alongX) q.x = Mathf.Clamp(q.x, a, b); else q.z = Mathf.Clamp(q.z, a, b); }
                            remap[i] = n = cell.v.Count;
                            cell.v.Add(q);
                            cell.uv.Add(o.uvs[i]);
                        }
                        cell.t.Add(n);
                    }
                }
            }
            var result = new List<Obj>();
            foreach (var kv in cells)
            {
                var mesh = new Mesh { name = $"{o.name}_{result.Count:00}" };
                mesh.SetVertices(kv.Value.v);
                mesh.SetUVs(0, kv.Value.uv);
                mesh.SetTriangles(kv.Value.t, 0);
                mesh.RecalculateNormals(); // FBX'te köşeler yüz başına ayrık: düz gölge korunur
                mesh.RecalculateBounds();
                AssetDatabase.CreateAsset(mesh, $"{GeneratedFolder}/{mesh.name}.asset");
                var seg = new Obj { name = mesh.name, kind = o.kind };
                seg.Add(new Part { mesh = mesh, world = Matrix4x4.identity });
                result.Add(seg);
            }
            // Bağlı objeler (bayrak) en yakın parçaya.
            foreach (Obj r in o.riders)
            {
                Obj best = result.OrderBy(sg => (sg.bounds.center - r.bounds.center).sqrMagnitude).First();
                r.supporter = best;
                best.riders.Add(r);
            }
            return result;
        }

        // ---------- zemin parçaları ----------

        private static GroundSource MakeGround(string name, Mesh mesh, Matrix4x4 m)
        {
            Vector3[] v = mesh.vertices;
            var g = new GroundSource { name = name, mesh = mesh, orig = new Vector3[v.Length], normals = mesh.normals, uv = mesh.uv };
            for (int i = 0; i < v.Length; i++) g.orig[i] = m.MultiplyPoint3x4(v[i]);
            Matrix4x4 nm = m.inverse.transpose;
            for (int i = 0; i < g.normals.Length; i++) g.normals[i] = nm.MultiplyVector(g.normals[i]).normalized;
            int[] tris = mesh.triangles;
            g.owner = Components(g.orig, tris, out int count);
            var comps = new Comp[count];
            for (int i = 0; i < count; i++) comps[i] = new Comp();
            for (int t = 0; t < tris.Length; t += 3)
            {
                Comp c = comps[g.owner[tris[t]]];
                for (int k = 0; k < 3; k++)
                {
                    Vector3 p = g.orig[tris[t + k]];
                    c.min = Vector3.Min(c.min, p);
                    c.max = Vector3.Max(c.max, p);
                    c.tris.Add(tris[t + k]);
                }
            }
            g.comps = comps.Where(c => c.tris.Count > 0).ToList();
            return g;
        }

        // köşe → parça indeksi (0..count-1)
        private static int[] Components(Vector3[] v, int[] tris, out int count)
        {
            var parent = new int[v.Length];
            for (int i = 0; i < parent.Length; i++) parent[i] = i;
            int Find(int a) { while (parent[a] != a) { parent[a] = parent[parent[a]]; a = parent[a]; } return a; }
            void Union(int a, int b) { a = Find(a); b = Find(b); if (a != b) parent[a] = b; }
            var first = new Dictionary<Vector3Int, int>();
            for (int i = 0; i < v.Length; i++)
            {
                var key = Vector3Int.RoundToInt(v[i] * 1000f);
                if (first.TryGetValue(key, out int j)) Union(i, j); else first[key] = i;
            }
            for (int t = 0; t < tris.Length; t += 3) { Union(tris[t], tris[t + 1]); Union(tris[t], tris[t + 2]); }
            var index = new Dictionary<int, int>();
            var owner = new int[v.Length];
            for (int i = 0; i < v.Length; i++)
            {
                int r = Find(i);
                if (!index.TryGetValue(r, out int id)) index[r] = id = index.Count;
                owner[i] = id;
            }
            count = index.Count;
            return owner;
        }

        // Zemin (Serra + harita kurulu: "patikalar kötü"): çimen, toprak yol, kaldırım taşı ve arnavut tek materyalde
        // (GroundSplat), kenarlar karışım haritasıyla dağınık geçer. Hiyerarşi: dar yollar toprak, geniş ana cadde ve surlu
        // kasabanın sokakları kaldırım taşı, meydanlar da kaldırım taşı. Diğerleri (tarla, kıyı, iskele, kale) palet.
        private const float NarrowPath = 2.6f;      // prototip birimi: patikalar 1.9–2.4, caddeler 4.9+
        private const float MainRoad = 4f;          // bundan geniş toprak renkli yol (ana cadde, kuyu kavşağı) kaldırım taşı
        private const float StartProtoZ = 113f; // prototip z: limanda ana cadde, balık pazarı kavşağı (liman → lonca → tarla)
        private static readonly Vector2 TownZ = new Vector2(-8f, 19f); // surlu kasaba (prototip z): dar yol kuralı yok
        private const string GroundMaterialPath = Art + "Mat_CrownreachGround.mat";
        private const string StoneTextures = "Assets/_Project/Art/City/Textures/";
        private enum GroundKind { Palette, Grass, Dirt, Flag, Water, Drop }
        // Prototipin (Crownreach-Detayli.html) taş/avlu renkleri → zemin türü
        private static readonly (Color32 color, GroundKind kind)[] SurfaceKinds =
        {
            (new Color32(0xbe, 0xba, 0xa3, 0xff), GroundKind.Flag),   // townStone: kasaba sokakları
            (new Color32(0xc4, 0xc1, 0xaa, 0xff), GroundKind.Flag),   // plazaStone: saat kulesi meydanı
            (new Color32(0xc8, 0xbd, 0xa0, 0xff), GroundKind.Flag),   // paving: pazar meydanı
            (new Color32(0xb6, 0xb6, 0xa3, 0xff), GroundKind.Flag),   // kale avlusu (sur içi)
            (new Color32(0xd5, 0xcc, 0xaf, 0xff), GroundKind.Dirt),   // arena: mızrak dövüşü kumu (iç disk 3.5 platformunda, altında kalır)
            (new Color32(0xb3, 0xac, 0x93, 0xff), GroundKind.Dirt),   // garnizon talim avlusu
            (new Color32(0xca, 0xc2, 0xa8, 0xff), GroundKind.Flag),   // garnizon servis yolları
            (new Color32(0x5c, 0xae, 0xb3, 0xff), GroundKind.Water),  // liman havuzu, hendek: denizin materyali
            (new Color32(0xa6, 0xd3, 0xc8, 0xff), GroundKind.Drop),   // havuz ve hendek köpük çizgileri (denizde köpük yok)
            (new Color32(0xa2, 0xd4, 0xca, 0xff), GroundKind.Drop),
        };

        private static Texture2D s_paletteRead;

        private static GroundKind KindOfGround(GroundSource g, Comp c)
        {
            GroundKind k = KindOfGroundRaw(g, c);
            // Başlangıç bölgesi (liman, lonca, tarla: kasabanın güneyi) taşsız: cadde ve meydanlar toprak.
            return k == GroundKind.Flag && c.Center.z > TownZ.y ? GroundKind.Dirt : k;
        }

        private static GroundKind KindOfGroundRaw(GroundSource g, Comp c)
        {
            if (c.tris.Count == 0 || g.uv.Length == 0) return GroundKind.Palette;
            Color col = PaletteColor(g, c);
            Color.RGBToHSV(col, out float h, out float sat, out float v);
            h *= 360f;
            Vector3 size = c.max - c.min;
            // Meydan ve caddelerdeki benek taşları (gri ince kutular): taş dokusu bunu zaten taşıyor.
            if (size.y < 0.05f && c.Area < 0.8f && sat < 0.16f) return GroundKind.Drop;
            foreach (var (color, kind) in SurfaceKinds)
                if (Near(col, color)) return kind;
            if (h > 65f && h < 160f && sat > 0.25f) return GroundKind.Grass;
            if (h > 25f && h < 55f && sat > 0.25f && sat < 0.6f && v > 0.8f)
                return Mathf.Min(size.x, size.z) > MainRoad ? GroundKind.Flag : GroundKind.Dirt;
            // Surlu kasabanın diğer yüzeyleri palet; liman ve lonca yolları prototipte toprak renginde.
            if (c.Center.z > TownZ.x && c.Center.z < TownZ.y) return GroundKind.Palette;
            bool narrow = Mathf.Min(size.x, size.z) <= NarrowPath && Mathf.Max(size.x, size.z) >= 6f && size.y < 0.3f;
            if (narrow && sat < 0.45f && v > 0.65f) return GroundKind.Dirt;
            return GroundKind.Palette;
        }

        // Palet hücreleri birebir renk: yakın tonlar (3/255 fark) karışmasın.
        private static bool Near(Color a, Color b) =>
            Mathf.Abs(a.r - b.r) < 0.006f && Mathf.Abs(a.g - b.g) < 0.006f && Mathf.Abs(a.b - b.b) < 0.006f;

        private static bool IsWater(Color c)
        {
            Color.RGBToHSV(c, out float hue, out float sat, out _);
            return hue * 360f > 165f && hue * 360f < 200f && sat > 0.15f;
        }

        private static Color PaletteColor(GroundSource g, Comp c)
        {
            if (s_paletteRead == null)
            {
                s_paletteRead = new Texture2D(2, 2);
                s_paletteRead.LoadImage(System.IO.File.ReadAllBytes(Art + "AtlasPalette.png"));
            }
            return s_paletteRead.GetPixelBilinear(g.uv[c.tris[0]].x, g.uv[c.tris[0]].y);
        }

        // Materyal yoksa varsayılanlarla oluşur; ton/tekrar ayarı elle değişirse yeniden kurulumda korunur.
        private static Material GroundMaterial()
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(GroundMaterialPath);
            if (mat == null)
            {
                mat = new Material(Shader.Find("BlobSurvivor/GroundSplat"));
                AssetDatabase.CreateAsset(mat, GroundMaterialPath);
            }
            // Çim ve toprak stilize (tools/crownreach/build_ground_textures.py), taşlar Med_* (elle boyanmış)
            mat.SetTexture("_GrassTex", AssetDatabase.LoadAssetAtPath<Texture2D>(Art + "Ground_Grass.png"));
            mat.SetTexture("_DirtTex", AssetDatabase.LoadAssetAtPath<Texture2D>(Art + "Ground_Dirt.png"));
            mat.SetTexture("_FlagTex", AssetDatabase.LoadAssetAtPath<Texture2D>(StoneTextures + "Med_Flagstone.png"));
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static List<GameObject> GroundObjects(GroundSource g, HashSet<Comp> keep, Material palette, Material ground,
            GroundControl control, Transform parent)
        {
            var paletteComps = new List<Comp>();
            var groundComps = new List<Comp>();
            var waterComps = new List<Comp>();
            foreach (Comp c in keep)
            {
                GroundKind k = KindOfGround(g, c);
                if (k == GroundKind.Drop) continue;
                bool flatWater = k == GroundKind.Water;
                (flatWater ? waterComps : k == GroundKind.Palette ? paletteComps : groundComps).Add(c);
                // Su (hendek, liman) karışım haritasında taş: kenarında çim saçağı yerine ince taş rıhtım.
                control.Paint(g, c, flatWater || k == GroundKind.Palette && IsWater(PaletteColor(g, c)) ? GroundKind.Flag : k);
            }
            var result = new List<GameObject>();
            GameObject go = GroundObject(g, paletteComps, false, palette, parent, "Palette");
            if (go != null) result.Add(go);
            go = GroundObject(g, groundComps, true, ground, parent, "Ground");
            if (go != null) result.Add(go);
            go = GroundObject(g, waterComps, true, SeaMaterial(), parent, "Water");
            if (go != null) result.Add(go);
            return result;
        }

        private static GameObject GroundObject(GroundSource g, List<Comp> keep, bool splat, Material mat, Transform parent, string suffix)
        {
            var verts = new List<Vector3>();
            var normals = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            foreach (Comp c in keep)
            {
                var remap = new Dictionary<int, int>();
                Matrix4x4 f = GroundScale * Matrix4x4.Translate(new Vector3(0f, -c.offset, 0f));
                float bias = LayerBias(c);
                foreach (int i in c.tris)
                {
                    if (!remap.TryGetValue(i, out int n))
                    {
                        remap[i] = n = verts.Count;
                        Vector3 p = f.MultiplyPoint3x4(g.orig[i]);
                        if (p.y > 0f) p.y = p.y * Flatten + bias;
                        // Tam sıfırdaki yüzeyler (çimin altındaki toprak yamaç kutusunun üstü) çimle ~3 mm arayla
                        // titreşiyordu: biraz aşağı (kenarda görünen şerit yerinde kalır).
                        else if (Mathf.Abs(p.y) < 1e-4f) p.y = -HiddenTopDrop;
                        verts.Add(p);
                        normals.Add(i < g.normals.Length ? Turn.MultiplyVector(g.normals[i]) : Vector3.up);
                        if (!splat) uvs.Add(i < g.uv.Length ? g.uv[i] : Vector2.zero); // splat dünya uzayından okur
                    }
                    tris.Add(n);
                }
            }
            if (tris.Count == 0) return null;
            var mesh = new Mesh { name = $"Ground_{g.name}_{suffix}" };
            if (verts.Count > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(verts);
            mesh.SetNormals(normals);
            if (!splat) mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            AssetDatabase.CreateAsset(mesh, $"{GeneratedFolder}/{mesh.name}.asset");
            var go = new GameObject(mesh.name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic);
            return go;
        }

        // Zeminin karışım haritası (GroundSplat._Control): parçalar dünya xz'sinde türlerine göre boyanır (üstteki kazanır),
        // kenarlar bulanıklaştırılıp gürültüyle dalgalanır. R toprak, B kaldırım, A gölge (geniş lekeler +
        // döşeli alanın iç kenarı hafif koyu). Çimen ve palet = kalan.
        private sealed class GroundControl
        {
            private const float Px = 0.25f;          // birim / piksel
            private const float DirtSoft = 0.8f;     // toprak kenarı geniş ve dağınık (birim)
            private const float StoneSoft = 0.25f;   // taş kenarı daha derli toplu
            private const float StoneOverDirt = 0.05f;
            private readonly float x0, z0;
            private readonly int w, h;
            private const byte Dirt = 1, Flag = 2;
            private readonly byte[] kind;            // 0 = çimen/palet
            private readonly float[] top;

            public GroundControl(Rect area)
            {
                x0 = area.xMin; z0 = area.yMin;
                w = Mathf.CeilToInt(area.width / Px); h = Mathf.CeilToInt(area.height / Px);
                kind = new byte[w * h];
                top = new float[w * h];
                for (int i = 0; i < top.Length; i++) top[i] = float.NegativeInfinity;
            }

            public void Paint(GroundSource g, Comp c, GroundKind k)
            {
                byte value = k == GroundKind.Dirt ? Dirt : k == GroundKind.Flag ? Flag : (byte)0;
                float priority = c.max.y - c.offset + LayerBias(c);
                for (int t = 0; t + 2 < c.tris.Count; t += 3)
                {
                    Vector3 a = GroundScale.MultiplyPoint3x4(g.orig[c.tris[t]]);
                    Vector3 b = GroundScale.MultiplyPoint3x4(g.orig[c.tris[t + 1]]);
                    Vector3 d = GroundScale.MultiplyPoint3x4(g.orig[c.tris[t + 2]]);
                    Fill(new Vector2(a.x, a.z), new Vector2(b.x, b.z), new Vector2(d.x, d.z), value, priority);
                }
            }

            private void Fill(Vector2 a, Vector2 b, Vector2 c, byte value, float priority)
            {
                float area = (b.x - a.x) * (c.y - a.y) - (c.x - a.x) * (b.y - a.y);
                if (Mathf.Abs(area) < 1e-5f) return; // yan yüz
                int i0 = Mathf.Max(0, Mathf.FloorToInt((Mathf.Min(a.x, Mathf.Min(b.x, c.x)) - x0) / Px));
                int i1 = Mathf.Min(w - 1, Mathf.CeilToInt((Mathf.Max(a.x, Mathf.Max(b.x, c.x)) - x0) / Px));
                int j0 = Mathf.Max(0, Mathf.FloorToInt((Mathf.Min(a.y, Mathf.Min(b.y, c.y)) - z0) / Px));
                int j1 = Mathf.Min(h - 1, Mathf.CeilToInt((Mathf.Max(a.y, Mathf.Max(b.y, c.y)) - z0) / Px));
                float s = Mathf.Sign(area);
                for (int j = j0; j <= j1; j++)
                for (int i = i0; i <= i1; i++)
                {
                    var p = new Vector2(x0 + (i + 0.5f) * Px, z0 + (j + 0.5f) * Px);
                    if (Edge(a, b, p) * s < 0f || Edge(b, c, p) * s < 0f || Edge(c, a, p) * s < 0f) continue;
                    int idx = j * w + i;
                    // Kavşakta toprak yol ile taş aynı yükseklikte: taş kazanır (ana cadde kesintisiz).
                    bool wins = priority >= top[idx];
                    if (kind[idx] == Dirt && value == Flag && priority > top[idx] - StoneOverDirt) wins = true;
                    if (kind[idx] == Flag && value == Dirt && priority < top[idx] + StoneOverDirt) wins = false;
                    if (!wins) continue;
                    top[idx] = priority;
                    kind[idx] = value;
                }
            }

            private static float Edge(Vector2 a, Vector2 b, Vector2 p) => (b.x - a.x) * (p.y - a.y) - (p.x - a.x) * (b.y - a.y);

            public Texture2D Bake(string path)
            {
                var weights = new float[2][]; // toprak, kaldırım
                float[] broad = Noise(4f, 1), small = Noise(1.2f, 2), fine = Noise(0.5f, 3);
                for (int ch = 0; ch < 2; ch++)
                {
                    var mask = new float[w * h];
                    for (int i = 0; i < mask.Length; i++) mask[i] = kind[i] == ch + 1 ? 1f : 0f;
                    bool dirt = ch == 0;
                    if (dirt)
                    {
                        // Toprak yol taş caddeye girdiği yerde taşın altında sürer (sonra taş keser): kavşakta çim boşluğu kalmaz.
                        var near = (float[])mask.Clone();
                        Blur(near, Mathf.RoundToInt(2f * DirtSoft / Px));
                        for (int i = 0; i < mask.Length; i++) if (kind[i] == Flag && near[i] > 0.01f) mask[i] = 1f;
                    }
                    Blur(mask, Mathf.Max(1, Mathf.RoundToInt((dirt ? DirtSoft : StoneSoft) / Px)));
                    float amp = dirt ? 0.22f : 0.07f, lo = dirt ? 0.32f : 0.42f, hi = dirt ? 0.68f : 0.58f;
                    for (int i = 0; i < mask.Length; i++)
                    {
                        float n = broad[i] * 0.55f + small[i] * 0.3f + (dirt ? fine[i] * 0.15f : 0.15f);
                        mask[i] = Smooth(lo, hi, mask[i] + (n * 2f - 1f) * amp);
                    }
                    weights[ch] = mask;
                }
                var paved = new float[w * h];
                for (int i = 0; i < paved.Length; i++)
                {
                    weights[0][i] *= 1f - weights[1][i]; // taş toprağın üstünde
                    paved[i] = weights[0][i] + weights[1][i];
                }
                var pavedBlur = (float[])paved.Clone();
                Blur(pavedBlur, Mathf.RoundToInt(0.9f / Px));
                float[] macroA = Noise(18f, 4), macroB = Noise(6f, 5);
                var pixels = new Color32[w * h];
                for (int i = 0; i < pixels.Length; i++)
                {
                    float shade = 0.86f + 0.14f * Mathf.Clamp01((macroA[i] * 0.65f + macroB[i] * 0.35f - 0.15f) / 0.7f);
                    shade *= 1f - 0.35f * Mathf.Clamp01(paved[i] - pavedBlur[i]);
                    pixels[i] = new Color32(Byte(weights[0][i]), 0, Byte(weights[1][i]), Byte(shade));
                }
                var tex = new Texture2D(w, h, TextureFormat.RGBA32, false, true);
                tex.SetPixels32(pixels);
                System.IO.File.WriteAllBytes(path, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                importer.sRGBTexture = false;
                importer.mipmapEnabled = true;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.filterMode = FilterMode.Bilinear;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.maxTextureSize = 2048;
                importer.SaveAndReimport();
                return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            }

            public Vector4 CtrlRect => new Vector4(x0, z0, 1f / (w * Px), 1f / (h * Px));

            private static byte Byte(float v) => (byte)Mathf.RoundToInt(Mathf.Clamp01(v) * 255f);
            private static float Smooth(float a, float b, float x) { float t = Mathf.Clamp01((x - a) / (b - a)); return t * t * (3f - 2f * t); }

            // Değer gürültüsü (0..1), hücre boyu birim cinsinden
            private float[] Noise(float cell, int seed)
            {
                var r = new float[w * h];
                for (int j = 0; j < h; j++)
                for (int i = 0; i < w; i++)
                {
                    float x = (x0 + (i + 0.5f) * Px) / cell, z = (z0 + (j + 0.5f) * Px) / cell;
                    int xi = Mathf.FloorToInt(x), zi = Mathf.FloorToInt(z);
                    float fx = x - xi, fz = z - zi;
                    fx = fx * fx * (3f - 2f * fx); fz = fz * fz * (3f - 2f * fz);
                    float a = Mathf.Lerp(Hash(xi, zi, seed), Hash(xi + 1, zi, seed), fx);
                    float b = Mathf.Lerp(Hash(xi, zi + 1, seed), Hash(xi + 1, zi + 1, seed), fx);
                    r[j * w + i] = Mathf.Lerp(a, b, fz);
                }
                return r;
            }

            private static float Hash(int x, int z, int seed)
            {
                unchecked
                {
                    uint n = (uint)(x * 374761393 + z * 668265263 + seed * 1442695041);
                    n = (n ^ (n >> 13)) * 1274126177u;
                    return ((n ^ (n >> 16)) & 0xffffff) / 16777215f;
                }
            }

            // İki geçişli kutu bulanıklığı (yaklaşık Gauss), yerinde
            private void Blur(float[] a, int r)
            {
                var tmp = new float[a.Length];
                for (int pass = 0; pass < 2; pass++)
                {
                    BoxLine(a, tmp, r, w, h, w, 1); // satırlar
                    BoxLine(tmp, a, r, h, w, 1, w); // sütunlar
                }
            }

            // lines adet çizgi (başları lineStride aralıklı), her biri len eleman, elemanlar arası step
            private static void BoxLine(float[] src, float[] dst, int r, int len, int lines, int lineStride, int step)
            {
                float inv = 1f / (2 * r + 1);
                for (int l = 0; l < lines; l++)
                {
                    int b = l * lineStride;
                    float sum = 0f;
                    for (int k = -r; k <= r; k++) sum += src[b + Mathf.Clamp(k, 0, len - 1) * step];
                    for (int k = 0; k < len; k++)
                    {
                        dst[b + k * step] = sum * inv;
                        sum += src[b + Mathf.Min(k + r + 1, len - 1) * step] - src[b + Mathf.Max(k - r, 0) * step];
                    }
                }
            }
        }

        // Deniz yüzeyi: adanın koyu taban şeridi suyun altında kalır, kum kıyısı (~-0.52) üstte görünür.
        private const float SeaLevel = -0.65f;
        private const string ShorePath = GeneratedFolder + "/CrownreachShore.png";

        // Denizin kıyı mesafe dokusu (CrownreachSea._ShoreTex): suyun üstünde kalan zemin parçaları (su renkliler hariç)
        // kara sayılır, her deniz pikseline en yakın karanın uzaklığı. Basamaklı kıyı bulanıklaştırılır: sığ su ve köpük
        // adanın yumuşak silüetini çizer (basamakları izlemez). R = uzaklık / Reach.
        private sealed class ShoreMask
        {
            public const float Reach = 10f;           // birim: bundan uzağı derin su
            private const float Px = 0.5f;
            private readonly float x0, z0;
            private readonly int w, h;
            private readonly bool[] land;

            public ShoreMask(Rect area)
            {
                x0 = area.xMin - Reach; z0 = area.yMin - Reach;
                w = Mathf.CeilToInt((area.width + 2f * Reach) / Px); h = Mathf.CeilToInt((area.height + 2f * Reach) / Px);
                land = new bool[w * h];
            }

            public Vector4 Rect => new Vector4(x0, z0, 1f / (w * Px), 1f / (h * Px));

            public void Paint(GroundSource g, Comp c)
            {
                if (c.tris.Count == 0 || (c.max.y - c.offset) * WorldScale < SeaLevel + 0.02f) return;
                if (g.uv.Length > 0 && IsWater(PaletteColor(g, c))) return; // liman/hendek suyu
                for (int t = 0; t + 2 < c.tris.Count; t += 3)
                {
                    Vector3 a = GroundScale.MultiplyPoint3x4(g.orig[c.tris[t]]);
                    Vector3 b = GroundScale.MultiplyPoint3x4(g.orig[c.tris[t + 1]]);
                    Vector3 d = GroundScale.MultiplyPoint3x4(g.orig[c.tris[t + 2]]);
                    Fill(new Vector2(a.x, a.z), new Vector2(b.x, b.z), new Vector2(d.x, d.z));
                }
            }

            private void Fill(Vector2 a, Vector2 b, Vector2 c)
            {
                float area = (b.x - a.x) * (c.y - a.y) - (c.x - a.x) * (b.y - a.y);
                if (Mathf.Abs(area) < 1e-5f) return;
                int i0 = Mathf.Max(0, Mathf.FloorToInt((Mathf.Min(a.x, Mathf.Min(b.x, c.x)) - x0) / Px));
                int i1 = Mathf.Min(w - 1, Mathf.CeilToInt((Mathf.Max(a.x, Mathf.Max(b.x, c.x)) - x0) / Px));
                int j0 = Mathf.Max(0, Mathf.FloorToInt((Mathf.Min(a.y, Mathf.Min(b.y, c.y)) - z0) / Px));
                int j1 = Mathf.Min(h - 1, Mathf.CeilToInt((Mathf.Max(a.y, Mathf.Max(b.y, c.y)) - z0) / Px));
                float s = Mathf.Sign(area);
                for (int j = j0; j <= j1; j++)
                for (int i = i0; i <= i1; i++)
                {
                    var p = new Vector2(x0 + (i + 0.5f) * Px, z0 + (j + 0.5f) * Px);
                    if (Edge(a, b, p) * s < 0f || Edge(b, c, p) * s < 0f || Edge(c, a, p) * s < 0f) continue;
                    land[j * w + i] = true;
                }
            }

            private static float Edge(Vector2 a, Vector2 b, Vector2 p) => (b.x - a.x) * (p.y - a.y) - (p.x - a.x) * (b.y - a.y);

            public Texture2D Bake(string path)
            {
                // İki geçişli pah (chamfer 3-4) uzaklık dönüşümü, piksel × 3
                var d = new int[w * h];
                const int Far = 1 << 28;
                for (int i = 0; i < d.Length; i++) d[i] = land[i] ? 0 : Far;
                for (int j = 0; j < h; j++)
                for (int i = 0; i < w; i++)
                {
                    int k = j * w + i, v = d[k];
                    if (i > 0) v = Mathf.Min(v, d[k - 1] + 3);
                    if (j > 0)
                    {
                        v = Mathf.Min(v, d[k - w] + 3);
                        if (i > 0) v = Mathf.Min(v, d[k - w - 1] + 4);
                        if (i < w - 1) v = Mathf.Min(v, d[k - w + 1] + 4);
                    }
                    d[k] = v;
                }
                for (int j = h - 1; j >= 0; j--)
                for (int i = w - 1; i >= 0; i--)
                {
                    int k = j * w + i, v = d[k];
                    if (i < w - 1) v = Mathf.Min(v, d[k + 1] + 3);
                    if (j < h - 1)
                    {
                        v = Mathf.Min(v, d[k + w] + 3);
                        if (i < w - 1) v = Mathf.Min(v, d[k + w + 1] + 4);
                        if (i > 0) v = Mathf.Min(v, d[k + w - 1] + 4);
                    }
                    d[k] = v;
                }
                // Basamakları yumuşat: uzaklığa 2.5 birimlik kutu ortalaması (iki geçiş)
                var f = new float[w * h];
                for (int i = 0; i < f.Length; i++) f[i] = Mathf.Min(1f, d[i] / 3f * Px / Reach);
                int r = Mathf.RoundToInt(2.5f / Px);
                var tmp = new float[f.Length];
                for (int pass = 0; pass < 2; pass++)
                {
                    for (int j = 0; j < h; j++)
                    for (int i = 0; i < w; i++)
                    {
                        float sum = 0f;
                        for (int k = -r; k <= r; k++) sum += f[j * w + Mathf.Clamp(i + k, 0, w - 1)];
                        tmp[j * w + i] = sum / (2 * r + 1);
                    }
                    for (int j = 0; j < h; j++)
                    for (int i = 0; i < w; i++)
                    {
                        float sum = 0f;
                        for (int k = -r; k <= r; k++) sum += tmp[Mathf.Clamp(j + k, 0, h - 1) * w + i];
                        f[j * w + i] = sum / (2 * r + 1);
                    }
                }
                var pixels = new Color32[w * h];
                for (int i = 0; i < pixels.Length; i++)
                    pixels[i] = new Color32((byte)Mathf.RoundToInt(f[i] * 255f), 0, 0, 255);
                var tex = new Texture2D(w, h, TextureFormat.RGBA32, false, true);
                tex.SetPixels32(pixels);
                System.IO.File.WriteAllBytes(path, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                importer.sRGBTexture = false;
                importer.mipmapEnabled = true;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.filterMode = FilterMode.Bilinear;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport();
                return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            }
        }

        private static List<List<(GroundSource g, Comp c)>> ClusterTall(List<(GroundSource g, Comp c)> tall)
        {
            int n = tall.Count;
            var parent = Enumerable.Range(0, n).ToArray();
            int Find(int a) { while (parent[a] != a) { parent[a] = parent[parent[a]]; a = parent[a]; } return a; }
            Bounds B(int i)
            {
                var c = tall[i].c;
                var b = new Bounds();
                b.SetMinMax(c.min - new Vector3(0f, c.offset, 0f), c.max - new Vector3(0f, c.offset, 0f));
                b.Expand(0.05f);
                return b;
            }
            var bounds = Enumerable.Range(0, n).Select(B).ToArray();
            for (int i = 0; i < n; i++)
                for (int j = i + 1; j < n; j++)
                    if (bounds[i].Intersects(bounds[j])) { int a = Find(i), b = Find(j); if (a != b) parent[a] = b; }
            return Enumerable.Range(0, n).GroupBy(Find).Select(gr => gr.Select(i => tall[i]).ToList()).ToList();
        }

        private static Mesh ClusterMesh(List<(GroundSource g, Comp c)> cluster, string name)
        {
            var verts = new List<Vector3>();
            var normals = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            foreach (var (g, c) in cluster)
            {
                Matrix4x4 f = Matrix4x4.Translate(new Vector3(0f, -c.offset, 0f)); // yerleşim objeyle (Placement)
                var remap = new Dictionary<int, int>();
                foreach (int i in c.tris)
                {
                    if (!remap.TryGetValue(i, out int n))
                    {
                        remap[i] = n = verts.Count;
                        verts.Add(f.MultiplyPoint3x4(g.orig[i]));
                        normals.Add(i < g.normals.Length ? g.normals[i] : Vector3.up);
                        uvs.Add(i < g.uv.Length ? g.uv[i] : Vector2.zero);
                    }
                    tris.Add(n);
                }
            }
            var mesh = new Mesh { name = name };
            if (verts.Count > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(verts);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            AssetDatabase.CreateAsset(mesh, $"{GeneratedFolder}/{name}.asset");
            return mesh;
        }

        private static Bounds TransformBounds(Bounds b, Matrix4x4 m)
        {
            var r = new Bounds(m.MultiplyPoint3x4(b.center), Vector3.zero);
            for (int i = 0; i < 8; i++)
                r.Encapsulate(m.MultiplyPoint3x4(b.center + Vector3.Scale(b.extents,
                    new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1))));
            return r;
        }

        // ---------- objeler ----------

        // Küçük objeler (fıçı, sandık, fener, kova...) her biri tek tek yenir, tek mesh'e birleştirilemez. Mobil yükü
        // için gölge atmazlar. Ekranda küçülünce gizlenmezler (LODGroup yok): telefonda tarla bir anda boşalıyordu ama yeniyordu.
        private const float SmallProp = 1.5f;        // dünya birimi: en uzun kenar bundan kısa
        private static int s_smallProps;

        private static void MakeSmallProp(GameObject root)
        {
            foreach (MeshRenderer r in root.GetComponentsInChildren<MeshRenderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            s_smallProps++;
        }

        private static GameObject BuildObject(Obj o, Material palette, Transform parent, float[] zLines, Dictionary<string, ConsumableData> dataCache)
        {
            var root = new GameObject(o.name);
            root.transform.SetParent(parent, false);
            root.transform.position = new Vector3(o.bounds.center.x, o.bounds.min.y, o.bounds.center.z);
            Vector3 origin = root.transform.position;
            Mesh slurp = null;
            int index = 0;
            foreach (Obj part in new[] { o }.Concat(o.riders))
                foreach (Part p in part.parts)
                {
                    var model = new GameObject(index == 0 ? "Model" : "Model_" + index);
                    model.transform.SetParent(root.transform, false);
                    model.transform.SetPositionAndRotation(p.world.GetColumn(3), p.world.rotation);
                    model.transform.localScale = p.world.lossyScale;
                    model.AddComponent<MeshFilter>().sharedMesh = p.mesh;
                    var mr = model.AddComponent<MeshRenderer>();
                    mr.sharedMaterial = palette;
                    if (part.kind == "MillBlades") AddMillSpin(model);
                    else if (!Wanders(o)) GameObjectUtility.SetStaticEditorFlags(model, StaticEditorFlags.BatchingStatic);
                    if (slurp == null) slurp = p.mesh;
                    index++;
                }
            if (!Wanders(o)) GameObjectUtility.SetStaticEditorFlags(root, StaticEditorFlags.BatchingStatic);

            // Tam boy (riders dahil): yeme alanı ve yükseklik.
            Bounds full = o.bounds;
            foreach (Obj r in o.riders) full.Encapsulate(r.bounds);
            full.center -= origin;
            if (Mathf.Max(full.size.x, full.size.y, full.size.z) < SmallProp) MakeSmallProp(root);

            List<Bounds> boxes = Boxes(o, origin, full);
            if (o.kind == "gate") // kemerin altı açık: kapıyı yemeden geçilmesin, kutu yere iner
                for (int i = 0; i < boxes.Count; i++)
                {
                    Bounds g = boxes[i];
                    g.SetMinMax(new Vector3(g.min.x, -origin.y, g.min.z), g.max);
                    boxes[i] = g;
                }
            foreach (Bounds b in boxes)
            {
                var box = root.AddComponent<BoxCollider>();
                box.center = b.center;
                box.size = b.size;
            }

            ConsumableData data = DataFor(o, root.transform, dataCache);
            var consumable = root.AddComponent<CityConsumable>();
            root.layer = TierLayers.For(o.tier);
            var so = new SerializedObject(consumable);
            so.FindProperty("_data").objectReferenceValue = data;
            so.FindProperty("_slurpMesh").objectReferenceValue = slurp;

            bool zoneWall = o.gateZone >= 0 || ((o.kind == "wall" || o.kind == "tower" || o.kind == "fence") && TouchesLine(o, zLines));
            bool building = Array.IndexOf(Buildings, o.kind) >= 0 || (o.kind == "detail" && full.size.y > 1.5f && full.size.x * full.size.z > 4f);
            if (building || zoneWall)
            {
                var obstacle = new GameObject("EnvironmentObstacle") { layer = LayerMask.NameToLayer("Environment") };
                obstacle.transform.SetParent(root.transform, false);
                foreach (Bounds b in boxes)
                {
                    var box = obstacle.AddComponent<BoxCollider>();
                    box.center = b.center;
                    box.size = b.size;
                }
                so.FindProperty("_obstacle").objectReferenceValue = obstacle.GetComponent<BoxCollider>();
            }

            if (Wanders(o)) AddWander(root, o); // gezer: yürüyüş engeli, NavMesh deliği ve sabit yeme alanı yok
            else if (zoneWall)
            {
                // Yenince yol açılsın: kalıcı delik yerine taşıyıcı engel (kale halka duvarları gibi).
                var modifier = root.AddComponent<NavMeshModifier>();
                modifier.ignoreFromBuild = true;
                for (int i = 0; i < boxes.Count; i++)
                {
                    var carve = new GameObject("NavCarve_" + i);
                    carve.transform.SetParent(root.transform, false);
                    var nav = carve.AddComponent<NavMeshObstacle>();
                    nav.shape = NavMeshObstacleShape.Box;
                    nav.center = boxes[i].center;
                    nav.size = boxes[i].size;
                    nav.carving = true;
                    nav.carveOnlyStationary = true;
                }
            }
            else if (boxes.Count == 1)
            {
                CityKitPipeline.ApplyNavBlocker(root, boxes[0], humanoidOnly: !building);
                if (!building) CityKitPipeline.ApplyPropObstacle(root, boxes[0]);
            }
            else
            {
                for (int i = 0; i < boxes.Count; i++)
                {
                    var block = new GameObject("NavBlock_" + i);
                    block.transform.SetParent(root.transform, false);
                    CityKitPipeline.ApplyNavBlocker(block, boxes[i], humanoidOnly: !building);
                }
            }

            // Görünür boy ayak izinden çok büyükse (ağaç tacı, bayraklı burç) görünür boy kadar tetikleyici yeme alanı.
            if (!building && !Wanders(o) && boxes.Count == 1 && full.size.x * full.size.z > boxes[0].size.x * boxes[0].size.z * 1.5f)
            {
                var zoneGo = new GameObject(CityConsumable.EatZoneName) { layer = root.layer };
                zoneGo.transform.SetParent(root.transform, false);
                var zone = zoneGo.AddComponent<BoxCollider>();
                zone.isTrigger = true;
                zone.center = full.center;
                zone.size = full.size;
                so.FindProperty("_eatZone").objectReferenceValue = zone;
            }
            so.ApplyModifiedPropertiesWithoutUndo();

            if (o.gateZone >= 0) MapBuildTools.AddGateSign(root, o.gateZone);
            return root;
        }

        // ---------- gezinenler: hayvanlar ve cadı ----------
        private const float AnimalReach = 2f;     // alan, hayvanın yerinden her yöne en fazla bu kadar
        private const float WitchReach = 3f;

        private static bool Wanders(Obj o) => o.kind == "animal" || o.kind == "witch";

        private const float AnimalStep = 0.1f;

        private static void AddWander(GameObject root, Obj o)
        {
            var body = root.AddComponent<Rigidbody>(); // hareket eden kutu: kinematik gövde
            body.isKinematic = true;
            body.useGravity = false;
            root.AddComponent<AnimalWander>().Setup(s_animalAreas[o], FaceOf(o), o.bounds.size.y > 0.8f ? 0.5f : 0.8f);
        }

        // Yüz: ayakların ortasından en yüksek noktalara (baş, boynuz, ibik) doğru.
        private static Vector3 FaceOf(Obj o)
        {
            if (o.kind == "witch") return Vector3.back; // şapkanın ucu arkaya kıvrık; prototipte yüzü +z
            float lo = o.bounds.min.y + o.bounds.size.y * 0.1f, hi = o.bounds.max.y - o.bounds.size.y * 0.06f;
            Vector3 feet = Vector3.zero, head = Vector3.zero;
            int nf = 0, nh = 0;
            foreach (Vector3 v in o.verts)
                if (v.y < lo) { feet += v; nf++; }
                else if (v.y > hi) { head += v; nh++; }
            Vector3 face = head / Mathf.Max(1, nh) - feet / Mathf.Max(1, nf);
            face.y = 0f;
            return face.sqrMagnitude > 1e-4f ? face.normalized : Vector3.forward;
        }

        private static readonly Dictionary<Obj, Rect> s_animalAreas = new Dictionary<Obj, Rect>();

        // Her hayvana kendi dikdörtgeni: dört yöne sırayla büyür; objelerin ve diğer hayvanların alanına değince durur.
        private static void ComputeAnimalAreas(List<Obj> objs)
        {
            s_animalAreas.Clear();
            Rect Foot(Bounds b) => Rect.MinMaxRect(b.min.x, b.min.z, b.max.x, b.max.z);
            float Half(Obj a) => a.verts.Max(v => new Vector2(v.x - a.bounds.center.x, v.z - a.bounds.center.z).magnitude); // dönünce de sığsın
            List<Obj> animals = objs.Where(o => Wanders(o) && o.supporter == null).ToList();
            List<Rect> solid = objs.Where(o => !Wanders(o) && o.supporter == null).Select(o => Foot(o.bounds)).ToList();
            var areas = animals.Select(a => new Rect(a.bounds.center.x, a.bounds.center.z, 0f, 0f)).ToList();
            for (bool grew = true; grew;)
            {
                grew = false;
                for (int i = 0; i < animals.Count; i++)
                    for (int side = 0; side < 4; side++)
                    {
                        Rect r = areas[i];
                        if (side == 0) r.xMin -= AnimalStep; else if (side == 1) r.xMax += AnimalStep;
                        else if (side == 2) r.yMin -= AnimalStep; else r.yMax += AnimalStep;
                        Vector3 c = animals[i].bounds.center;
                        float reach = animals[i].kind == "witch" ? WitchReach : AnimalReach;
                        if (c.x - r.xMin > reach || r.xMax - c.x > reach || c.z - r.yMin > reach || r.yMax - c.z > reach) continue;
                        Rect Grown(Rect q, float m) => Rect.MinMaxRect(q.xMin - m, q.yMin - m, q.xMax + m, q.yMax + m);
                        Rect body = Grown(r, Half(animals[i]));
                        if (solid.Any(s => s.Overlaps(body))) continue;
                        bool hit = false;
                        for (int k = 0; k < animals.Count && !hit; k++)
                            hit = k != i && Grown(areas[k], Half(animals[k])).Overlaps(body);
                        if (hit) continue;
                        areas[i] = r;
                        grew = true;
                    }
            }
            for (int i = 0; i < animals.Count; i++) s_animalAreas[animals[i]] = areas[i];
        }

        private static bool TouchesLine(Obj o, float[] zLines)
        {
            foreach (float z in zLines)
                if (o.bounds.min.z - LineReach < z && o.bounds.max.z + LineReach > z) return true;
            return false;
        }

        // Çarpışma kutuları (kök yerel): çoğu obje tek ayak izi kutusu; duvar/kapı/çit/bahçe gibi içi boş şekiller
        // zemine değen bağlı parçalarının kutuları (yoksa 20×20 surun içi dolu duvar olurdu).
        private static List<Bounds> Boxes(Obj o, Vector3 origin, Bounds full)
        {
            float bottom = o.bounds.min.y, sliceTop = bottom + GroundSlice;
            var result = new List<Bounds>();
            bool multi = Array.IndexOf(MultiBox, o.kind) >= 0 || (o.kind == "detail" && o.bounds.size.x * o.bounds.size.z > 60f);
            if (multi)
            {
                Vector3[] v = o.verts.ToArray();
                int[] tris = o.tris.ToArray();
                int[] owner = Components(v, tris, out int count);
                var mins = Enumerable.Repeat(Vector3.positiveInfinity, count).ToArray();
                var maxs = Enumerable.Repeat(Vector3.negativeInfinity, count).ToArray();
                for (int i = 0; i < v.Length; i++)
                {
                    mins[owner[i]] = Vector3.Min(mins[owner[i]], v[i]);
                    maxs[owner[i]] = Vector3.Max(maxs[owner[i]], v[i]);
                }
                for (int c = 0; c < count; c++)
                {
                    if (mins[c].y > sliceTop || float.IsInfinity(mins[c].x)) continue;
                    Vector3 size = maxs[c] - mins[c];
                    if (size.x * size.z < 0.01f) continue;
                    var b = new Bounds();
                    b.SetMinMax(new Vector3(mins[c].x, bottom, mins[c].z) - origin, new Vector3(maxs[c].x, full.max.y + origin.y, maxs[c].z) - origin);
                    result.Add(b);
                }
                // İç içe kutular atılır.
                var kept = new List<Bounds>();
                for (int i = 0; i < result.Count; i++)
                {
                    Bounds b = result[i];
                    bool inside = false;
                    for (int j = 0; j < result.Count && !inside; j++)
                    {
                        if (j == i) continue;
                        Bounds x = result[j];
                        inside = x.min.x <= b.min.x + 0.01f && x.min.z <= b.min.z + 0.01f && x.max.x >= b.max.x - 0.01f && x.max.z >= b.max.z - 0.01f
                                 && (x.size.x * x.size.z > b.size.x * b.size.z || j < i);
                    }
                    if (!inside) kept.Add(b);
                }
                result = kept;
                if (result.Count > 0 && result.Count <= 48) return result;
                result.Clear();
            }
            float minX = float.MaxValue, maxX = float.MinValue, minZ = float.MaxValue, maxZ = float.MinValue;
            foreach (Vector3 p in o.verts)
            {
                if (p.y > sliceTop) continue;
                minX = Mathf.Min(minX, p.x); maxX = Mathf.Max(maxX, p.x);
                minZ = Mathf.Min(minZ, p.z); maxZ = Mathf.Max(maxZ, p.z);
            }
            if (minX > maxX) { minX = o.bounds.min.x; maxX = o.bounds.max.x; minZ = o.bounds.min.z; maxZ = o.bounds.max.z; }
            var single = new Bounds();
            single.SetMinMax(new Vector3(minX, bottom, minZ) - origin, new Vector3(maxX, Mathf.Max(full.max.y + origin.y, bottom + 0.2f), maxZ) - origin);
            if (single.size.x < 0.2f) single.size = new Vector3(0.2f, single.size.y, single.size.z);
            if (single.size.z < 0.2f) single.size = new Vector3(single.size.x, single.size.y, 0.2f);
            result.Add(single);
            return result;
        }

        private static ConsumableData DataFor(Obj o, Transform measured, Dictionary<string, ConsumableData> cache)
        {
            Color a = Color.grey, b = Color.grey;
            bool colors = EatEffectSetup.TryCrumbColors(measured, out a, out b);
            string key = $"{o.kind}_{o.tier}_{ColorUtility.ToHtmlStringRGB(a)}{ColorUtility.ToHtmlStringRGB(b)}";
            if (cache.TryGetValue(key, out ConsumableData data)) return data;
            // Değerler asset oluşturulmadan önce yazılır, hemen diske kaydedilir: önce oluşturup sonra yazınca kayıt
            // kayboluyordu (tier 0 = her boy yer, Bahar: "en miniğken pazarı yiyorum").
            data = ScriptableObject.CreateInstance<ConsumableData>();
            int mass = (int)TierRules.MassFor(o.tier);
            var so = new SerializedObject(data);
            so.FindProperty("_displayName").stringValue = o.kind;
            so.FindProperty("_scoreValue").intValue = mass;
            so.FindProperty("_massValue").floatValue = mass;
            so.FindProperty("_requiredTier").intValue = (int)o.tier;
            if (colors) EatEffectSetup.SetColors(so, a, b);
            so.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.CreateAsset(data, $"{DataFolder}/Crown_{key}.asset");
            EditorUtility.SetDirty(data);
            AssetDatabase.SaveAssetIfDirty(data);
            cache[key] = data;
            return data;
        }

        // ---------- ada kenarı, su ----------

        // z satırı (1 birim) → yürünebilir x aralığı (min, max).
        private const float WaterBelow = -0.45f;    // liman suyu (~-0.36) bununla -0.15 arasında; adanın deniz eteği daha aşağıda

        private static SortedDictionary<float, Vector2> ScanIsland(List<GameObject> groundObjects)
        {
            var temp = new HashSet<Collider>();
            foreach (GameObject g in groundObjects)
            {
                var mc = g.AddComponent<MeshCollider>();
                mc.sharedMesh = g.GetComponent<MeshFilter>().sharedMesh;
                temp.Add(mc);
            }
            Physics.SyncTransforms();
            var rows = new SortedDictionary<float, Vector2>();
            var wetRight = new HashSet<float>();
            var wetLeft = new HashSet<float>();
            try
            {
                Bounds all = new Bounds();
                foreach (Collider c in temp) all.Encapsulate(c.bounds);
                for (float z = Mathf.Floor(all.min.z); z <= all.max.z; z += 1f)
                {
                    float lo = float.MaxValue, hi = float.MinValue, wetLo = float.MaxValue, wetHi = float.MinValue;
                    for (float x = Mathf.Floor(all.min.x); x <= all.max.x; x += 0.5f)
                        foreach (RaycastHit hit in Physics.RaycastAll(new Vector3(x, 40f, z), Vector3.down, 80f))
                        {
                            if (!temp.Contains(hit.collider)) continue;
                            if (hit.point.y > -0.15f)
                            {
                                lo = Mathf.Min(lo, x);
                                hi = Mathf.Max(hi, x);
                                break;
                            }
                            if (hit.point.y > WaterBelow) { wetLo = Mathf.Min(wetLo, x); wetHi = Mathf.Max(wetHi, x); }
                        }
                    if (lo > hi) continue;
                    rows[z] = new Vector2(lo, hi);
                    if (wetHi > hi) wetRight.Add(z);
                    if (wetLo < lo) wetLeft.Add(z);
                }
                // Duvar altında zemin yok (satır daralır): komşu satırların en genişi alınır.
                var raw = new SortedDictionary<float, Vector2>(rows);
                foreach (float z in raw.Keys)
                {
                    // Su kenarında (liman) yumuşatma yok: duvar iskele kenarında kalsın.
                    Vector2 r = raw[z];
                    for (float dz = -1f; dz <= 1f; dz += 1f) // sur 1.4 m kalın: ±1 yeter
                        if (raw.TryGetValue(z + dz, out Vector2 n))
                            r = new Vector2(wetLeft.Contains(z) ? r.x : Mathf.Min(r.x, n.x), wetRight.Contains(z) ? r.y : Mathf.Max(r.y, n.y));
                    rows[z] = r;
                }
            }
            finally
            {
                foreach (Collider c in temp) Object.DestroyImmediate(c);
            }
            return rows;
        }

        // Kral heykeli (hazır prefab, Blender: tools/medieval/king_statue.py): kale avlusunda arenanın güney yarısı, kapıdan
        // girene bakar. Avlu dar: %80 boy.
        private const string KingStatuePrefab = "Assets/_Project/Prefabs/City/B_MedKingStatue.prefab";
        private static readonly Vector3 KingStatuePosition = new Vector3(0f, 0f, 39.2f);
        private const float KingStatueYaw = 0f; // prefab'ın yüzü -z'de: kapıya (güneye) bakar
        // ---------- trafik: at arabaları ----------
        private static readonly string[] CartMeshes = { "V_MedHorseCart", "V_MedHayCart" };
        // Tarla bölgesinin toprak yolları (prototipteki lane(...) çağrıları, Unity'de z ters). Kapıdan geçen yol yok:
        // arabalar ilk bölgede kalır.
        private static readonly (float width, Vector2[] pts)[] CartRoads =
        {
            (5.92f, new[] { new Vector2(0f, -22f), new Vector2(0f, -127.8f) }),
            (2.1f, Ring(25.45f, -31f, -47f)),
            (2.4f, Ring(27.8f, -61f, -92f)),
        };
        // Yolun üstündeki yapılar (x, z, yarıçap): şerit etrafından dolaşır. Kavşak kuyusu, lonca çeşmesi, ring köşesi çamları.
        private static readonly Vector3[] RoadObstacles =
        {
            new Vector3(0f, -31f, 1f), new Vector3(0f, -77.7f, 2.2f), new Vector3(-25.4f, -48f, 0.6f), new Vector3(25.4f, -48f, 0.6f),
        };

        private static Vector2[] Ring(float x, float z0, float z1) => new[]
            { new Vector2(-x, z0), new Vector2(x, z0), new Vector2(x, z1), new Vector2(-x, z1), new Vector2(-x, z0) };

        private static readonly string[] HorseLegs = { "FL", "FR", "BL", "BR" }; // HorseGallop sırası

        // Koşum atının bacakları (<mesh>Leg<FL..BR>, gövdeyle aynı koordinatta) kökte birer menteşeye takılır: menteşe
        // bacağın tepesi (gövdenin içi), yan eksende döner. HorseGallop gidilen yola göre sallar.
        private static void RigHorse(BlobSurvivor.Entities.Vehicles.CarController car, string mesh)
        {
            string path = AssetDatabase.GetAssetPath(car.gameObject);
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            Transform model = root.transform.Find("Model");
            Material material = CityKitPipeline.GetMedievalMaterial();
            var legs = new Transform[HorseLegs.Length];
            for (int i = 0; i < HorseLegs.Length; i++)
            {
                string legMesh = mesh + "Leg" + HorseLegs[i];
                MeshFilter src = CityKitPipeline.LoadSourceMesh(legMesh);
                if (src == null) { PrefabUtility.UnloadPrefabContents(root); return; }
                var leg = new GameObject("Mesh") { layer = root.layer };
                leg.transform.SetParent(root.transform, false);
                CityKitPipeline.ApplyModelTransform(leg.transform, src, legMesh);
                leg.AddComponent<MeshFilter>().sharedMesh = src.sharedMesh;
                var mr = leg.AddComponent<MeshRenderer>();
                mr.sharedMaterial = material;
                Bounds b = mr.bounds; // prefab kökü dünya merkezinde: kök uzayı
                var pivot = new GameObject("Leg" + HorseLegs[i]) { layer = root.layer }.transform;
                pivot.SetParent(root.transform, false);
                pivot.localPosition = new Vector3(b.center.x, b.max.y, b.center.z);
                leg.transform.SetParent(pivot, true);
                legs[i] = pivot;
            }
            var gallop = root.AddComponent<BlobSurvivor.Entities.Vehicles.HorseGallop>();
            var so = new SerializedObject(gallop);
            SerializedProperty arr = so.FindProperty("_legs");
            arr.arraySize = legs.Length;
            for (int i = 0; i < legs.Length; i++) arr.GetArrayElementAtIndex(i).objectReferenceValue = legs[i];
            so.FindProperty("_model").objectReferenceValue = model;
            so.FindProperty("_body").objectReferenceValue = model != null ? model.GetComponent<Renderer>() : null;
            so.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root, path);
            PrefabUtility.UnloadPrefabContents(root);
        }

        [MenuItem("Tools/Blob.io/Crownreach Trafiğini Kur")]
        private static void TrafficMenu()
        {
            if (SceneManager.GetActiveScene().path != ScenePath) { Debug.LogError("[Crownreach] CrownreachScene açık değil."); return; }
            Debug.Log("[Crownreach] Trafik: " + SetupTraffic());
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
        }

        private static string SetupTraffic()
        {
            var loops = new List<Vector3[]>();
            foreach (var road in CartRoads) loops.AddRange(TrafficLanes.Loops(road.pts, road.width / 4f, 0f, RoadObstacles));
            return TrafficLanes.Apply(CartMeshes, CityKitPipeline.GetMedievalMaterial(), loops, 2, RigHorse);
        }

        private const float KingStatueScale = 0.8f;

        private static void PlaceKingStatue(Transform parent)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(KingStatuePrefab);
            if (prefab == null) { Debug.LogWarning("[Crownreach] Kral heykeli prefab'ı yok: " + KingStatuePrefab); return; }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            go.transform.SetPositionAndRotation(KingStatuePosition, Quaternion.Euler(0f, KingStatueYaw, 0f));
            go.transform.localScale = Vector3.one * KingStatueScale;
        }

        private static void BuildEdges(Transform parent, SortedDictionary<float, Vector2> rows)
        {
            var go = new GameObject("IslandEdges") { layer = LayerMask.NameToLayer("Environment") };
            go.transform.SetParent(parent, false);
            // Kalın: iskeleden yana inince arkadaki liman suyuna geçilmesin; liman havuzu ~17 m geniş, duvar havuzun
            // tamamını ve dışındaki denizi kaplar (12 m'de fener tarafından havuza girilebiliyordu).
            const float height = 30f, thick = 40f;
            void Add(Vector3 c, Vector3 s) { var b = go.AddComponent<BoxCollider>(); b.center = c; b.size = s; }
            var keys = rows.Keys.ToList();
            int start = 0;
            for (int i = 1; i <= keys.Count; i++)
            {
                bool same = i < keys.Count && Mathf.Abs(rows[keys[i]].x - rows[keys[start]].x) < 0.01f
                            && Mathf.Abs(rows[keys[i]].y - rows[keys[start]].y) < 0.01f && keys[i] - keys[i - 1] < 1.5f;
                if (same) continue;
                float z0 = keys[start] - 0.5f, z1 = keys[i - 1] + 0.5f;
                Vector2 r = rows[keys[start]];
                Add(new Vector3(r.x - 0.25f - thick / 2f, height / 2f, (z0 + z1) / 2f), new Vector3(thick, height, z1 - z0 + 0.6f));
                Add(new Vector3(r.y + 0.25f + thick / 2f, height / 2f, (z0 + z1) / 2f), new Vector3(thick, height, z1 - z0 + 0.6f));
                start = i;
            }
            float zf = keys[0] - 0.5f, zl = keys[keys.Count - 1] + 0.5f;
            Add(new Vector3(0f, height / 2f, zf - thick / 2f), new Vector3(200f, height, thick));
            Add(new Vector3(0f, height / 2f, zl + thick / 2f), new Vector3(200f, height, thick));
        }

        private static void BuildWater(Transform parent)
        {
            const float e = 200f, y = SeaLevel;
            var mesh = new Mesh { name = "Crownreach_Water" };
            mesh.vertices = new[] { new Vector3(-e, y, -e), new Vector3(-e, y, e), new Vector3(e, y, e), new Vector3(e, y, -e) };
            mesh.uv = new[] { new Vector2(-e, -e) / 4f, new Vector2(-e, e) / 4f, new Vector2(e, e) / 4f, new Vector2(e, -e) / 4f };
            mesh.colors = new[] { Color.white, Color.white, Color.white, Color.white };
            mesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            AssetDatabase.CreateAsset(mesh, $"{GeneratedFolder}/{mesh.name}.asset");
            var go = new GameObject("Water");
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = SeaMaterial(); // mini harita kurulum sırasında çekilir: baştan denizin materyali
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            go.AddComponent<NavMeshModifier>().ignoreFromBuild = true;
        }

        // ---------- görünüm ----------
        // Prototipin (Desktop/Crownreach.html, three.js) ışığı birebir: DirectionalLight 0xffe4b3 × 2.45 (-48, 78, 40),
        // HemisphereLight 0xfff6df / 0x8e9b87 × 1.9, MeshStandard roughness 1, tonemapping yok. three.js Lambert'i π'ye
        // böler, URP bölmez: yoğunluklar /π (güneş 0.78, ortam 0.6, doğrusal uzayda). Deniz = sayfanın arka plan rengi.
        // Kale/şehir ışığına dokunmaz: kendi renk profili ve kendi deniz materyali.
        private static readonly Color SeaColor = new Color(0.29f, 0.4f, 0.396f); // #4a6665
        private const string SeaMaterialPath = Art + "Mat_CrownreachSea.mat";

        [MenuItem("Tools/Blob.io/Crownreach Işığını Uygula")]
        public static void ApplyLookMenu()
        {
            if (SceneManager.GetActiveScene().path != ScenePath) { Debug.LogError("[Crownreach] Önce CrownreachScene'i aç."); return; }
            ApplyLook();
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
            Debug.Log("[Crownreach] Işık uygulandı.");
        }

        private static Color Hemi(Color srgb, float k) => (srgb.linear * k).gamma;

        internal static void ApplyLook()
        {
            const float hemi = 1.9f / Mathf.PI;
            Color sky = new Color(1f, 0.965f, 0.875f), ground = new Color(0.557f, 0.608f, 0.529f);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = Hemi(sky, hemi);
            RenderSettings.ambientEquatorColor = Hemi(Color.Lerp(sky.linear, ground.linear, 0.5f).gamma, hemi);
            RenderSettings.ambientGroundColor = Hemi(ground, hemi);
            RenderSettings.ambientIntensity = 1f;
            // Hafif derinlik: uzak kısımlar sayfanın arka planı gibi denizin rengine kayar.
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = SeaColor;
            RenderSettings.fogDensity = 0.0025f; // oyun kamerası uzakta: daha yoğunu bütün ekranı griye boğuyordu
            DynamicGI.UpdateEnvironment();

            foreach (Light light in Object.FindObjectsByType<Light>(FindObjectsInactive.Include))
            {
                if (light.type != LightType.Directional) continue;
                light.color = new Color(1f, 0.894f, 0.702f);
                light.intensity = 2.45f / Mathf.PI;
                light.shadows = LightShadows.Soft;
                light.shadowStrength = 1f; // gölgede sadece ortam ışığı kalır (three.js gibi)
                // three (x, y, z) → Unity (-x, y, z), sonra dünya 180° döndü: güneş (-48, 78, -40)'ta.
                light.transform.rotation = Quaternion.LookRotation(-new Vector3(-48f, 78f, -40f).normalized);
                break;
            }
            foreach (Camera cam in Object.FindObjectsByType<Camera>(FindObjectsInactive.Include))
                if (cam.clearFlags == CameraClearFlags.SolidColor) cam.backgroundColor = SeaColor;

            // Post-process ve HDR yok (mobil bant genişliği): tonemapping kapalı, renk ayarları sıfırdı; tek katkısı hafif
            // vignette'ti. Kamera post-process çizmez, sahnede volume yok.
            foreach (Camera cam in Object.FindObjectsByType<Camera>(FindObjectsInactive.Include))
            {
                cam.allowHDR = false;
                var data = cam.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
                if (data != null) data.renderPostProcessing = false;
            }
            foreach (var volume in Object.FindObjectsByType<UnityEngine.Rendering.Volume>(FindObjectsInactive.Include))
                Object.DestroyImmediate(volume.gameObject);

            GameObject water = GameObject.Find(RootName + "/Water");
            if (water != null) water.GetComponent<MeshRenderer>().sharedMaterial = SeaMaterial();
            AssetDatabase.SaveAssets();
        }

        // Deniz: uzakta sayfanın deniz rengi, kıyıda sığ su ve köpük (CrownreachSea; kıyı dokusu kurulumda yazılır).
        private static Material SeaMaterial()
        {
            Material sea = AssetDatabase.LoadAssetAtPath<Material>(SeaMaterialPath);
            if (sea == null)
            {
                sea = new Material(Shader.Find("BlobSurvivor/CrownreachSea")) { name = "Mat_CrownreachSea" };
                AssetDatabase.CreateAsset(sea, SeaMaterialPath);
            }
            sea.shader = Shader.Find("BlobSurvivor/CrownreachSea");
            sea.SetColor("_Deep", SeaColor);
            EditorUtility.SetDirty(sea);
            return sea;
        }

        // ---------- sahne ----------

        private static bool OpenScene()
        {
            Scene active = SceneManager.GetActiveScene();
            if (active.path == ScenePath) return true;
            if (active.isDirty)
            {
                Debug.LogError($"[Crownreach] Açık sahne ({active.name}) kaydedilmemiş: önce kaydet, sonra tekrar çalıştır.");
                return false;
            }
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) == null)
            {
                Debug.LogError("[Crownreach] CrownreachScene yok (sahne yerinde yeniden kurulur; kaynak kale sahnesi kaldırıldı).");
                return false;
            }
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            return true;
        }

        private static void ResetFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) AssetDatabase.DeleteAsset(path);
            int slash = path.LastIndexOf('/');
            AssetDatabase.CreateFolder(path.Substring(0, slash), path.Substring(slash + 1));
        }

        // Değirmen kanadı döner: static batching dışı, eksen = mesh'in en ince kenarı (kanat düzleminin normali).
        private const float MillSpinSpeed = 40f;

        private static void AddMillSpin(GameObject blades)
        {
            GameObjectUtility.SetStaticEditorFlags(blades, 0);
            Vector3 e = blades.GetComponent<MeshFilter>().sharedMesh.bounds.size;
            Vector3 axis = e.x <= e.y && e.x <= e.z ? Vector3.right : e.y <= e.z ? Vector3.up : Vector3.forward;
            if (!blades.TryGetComponent(out MillSpin spin)) spin = blades.AddComponent<MillSpin>();
            spin.Setup(axis, MillSpinSpeed);
            EditorUtility.SetDirty(spin);
        }

        // Elle düzenlemeden sonra (bina/eşya taşındı): haritayı yeniden kurmadan NavMesh'i bake eder, mini haritayı çeker.
        // Yeniden kurulum (Crownreach Haritasını Kur) elle yapılan değişiklikleri siler.
        [MenuItem("Tools/Blob.io/Crownreach NavMesh ve Mini Haritayı Yenile")]
        private static void RefreshNavAndMinimap()
        {
            if (EditorSceneManager.GetActiveScene().path != ScenePath) { Debug.LogError("[Crownreach] Önce CrownreachScene'i aç."); return; }
            var minimap = Object.FindAnyObjectByType<MapMinimap>(FindObjectsInactive.Include);
            if (minimap == null) { Debug.LogError("[Crownreach] Sahnede MapMinimap yok: Crownreach Haritasını Kur."); return; }
            CityKitPipeline.BakeNavMesh();
            MapBuildTools.SetupMinimap(minimap.World, MinimapAsset);
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            EditorSceneManager.SaveOpenScenes();
            Debug.Log("[Crownreach] NavMesh ve mini harita yenilendi.");
        }

        // Kurulmuş sahnede kanatları döndürür (haritayı yeniden kurmadan).
        [MenuItem("Tools/Blob.io/Crownreach Değirmenlerini Döndür")]
        private static void MillSpinMenu()
        {
            if (EditorSceneManager.GetActiveScene().path != ScenePath)
            {
                if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
                EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            }
            int n = 0;
            foreach (MeshFilter mf in Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (mf.sharedMesh == null || !mf.sharedMesh.name.StartsWith("MillBlades")) continue;
                AddMillSpin(mf.gameObject);
                n++;
            }
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            EditorSceneManager.SaveOpenScenes();
            Debug.Log($"[Crownreach] {n} değirmen kanadı döner");
        }

        // Zemin yüzeyleri (yol, meydan, tarla) prototipte birkaç cm yüksek; blob, yaya ve yiyecek y = 0'da yürür, gömülü
        // görünüyordu. Sıfırın üstü Flatten ile ezilir (yükseklik sırası korunur: yol çimenin üstünde). Aynı yükseklikteki
        // yüzeylerde (meydan taşı ve çimen titreşiyordu) küçük olan bir tık üstte; bu pay en küçük yükseklik farkından
        // (çimen → yol ~0.009) küçük kalır. Zemine yakın objeler de aynı oranda iner.
        private const float Flatten = 0.15f;
        private const float HiddenTopDrop = 0.02f;
        private const float LayerStep = 0.0008f;    // alan yarıya indikçe bu kadar yukarı
        private const float BaseArea = 300f;
        private const float MaxFlattenBase = 0.6f;

        private static float LayerBias(Comp c) =>
            LayerStep * Mathf.Clamp(Mathf.Log(BaseArea / Mathf.Max(0.01f, c.Area), 2f), 0f, 10f);

        private static void FlattenBase(GameObject go)
        {
            Vector3 p = go.transform.position;
            if (p.y > 0f && p.y < MaxFlattenBase) go.transform.position = new Vector3(p.x, p.y * Flatten, p.z);
        }

        private static void SetInt<T>(string field, int value) where T : Object
        {
            T target = Object.FindAnyObjectByType<T>(FindObjectsInactive.Include);
            if (target == null) return;
            var so = new SerializedObject(target);
            SerializedProperty prop = so.FindProperty(field);
            if (prop == null) return;
            prop.intValue = value;
            so.ApplyModifiedProperties();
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

        // Crownreach prototip: build listesinde şehirden sonra (oyun şehirle açılır).
        private static void AddToBuildSettings()
        {
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            int i = scenes.FindIndex(s => s.path == ScenePath);
            if (i > 0) return;
            if (i == 0) scenes.RemoveAt(0);
            scenes.Add(new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }
}
