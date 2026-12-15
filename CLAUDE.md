# Left No Crumbs (Zorse Studio) — CLAUDE.md

Claude Code bu dosyayı her oturumda otomatik okur. **Burada sadece çalışma kuralları ve teknik notlar var.**

## Önce oku

| Dosya | İçerik |
|---|---|
| `OYUN.md` | Oyunun **güncel hali** (döngü, sistemler, değerler). Tasarımla ilgili tek kaynak |
| `SKILLS.md` | Skill, karakter, düşman/boss sayıları |
| `ASSET_RULES.md` | 3B asset üretim kuralları (Blender script'leri) |
| `.claude/skills/denge` | Denge/ekonomi kontrolü (`denge` skill'i + değerleri okuyan `denge_tablosu.py`). Hedefler `OYUN.md` §9 |
| `DISCOVERY_STRATEGY.md` | Pazarlama / tanınma planı |
| GitHub issues | **Bekleyen işler** (`gh issue list`) |

**Belge kuralları:**
- Bir şey değişince `OYUN.md` / `SKILLS.md` güncellenir: eski hali silinir, yenisi yazılır. Üstü çizili satır, tarihli "eskiden şöyleydi" notu yok — geçmiş git commit'lerinde.
- Bekleyen iş için yeni md açılmaz, issue açılır. İş bitince issue kapanır, sonucu `OYUN.md`'ye işlenir.
- Bu dosyaya tarihçe yazılmaz; sadece kalıcı kural / tuzak eklenir.
- Kodda "neden böyle" yorumu kısa tutulur.

## Çalışma şekli

- Claude tüm C# kodunu yazar; Serra sadece Unity Editor adımlarını uygular. Editor adımı gerekiyorsa **önce bir `Tools → Blob.io → ...` menüsü yazmayı** düşün (elle sürükleme yerine) ve net adım ver.
- **Unity açıkken** `ProjectSettings/*.asset` ya da açık sahneyi (`GameScene.unity`) dışarıdan düzenleme — Unity üstüne yazar. Bunlar editör menüsüyle (SerializedObject) değiştirilir. ScriptableObject asset'leri ve kapalı prefab'lar YAML'dan düzenlenebilir.
- Unity açık mı: `pgrep -x Unity`. Derleme hataları: `~/Library/Logs/Unity/Editor.log` (`error CS`).
- **Unity dışında derleme:** Unity'nin ürettiği `Assembly-CSharp.csproj` / `Assembly-CSharp-Editor.csproj` ile `dotnet build`, ya da bu csproj'lardan üretilmiş bir response dosyasıyla Roslyn `csc.dll`. Her kod değişikliğinden sonra derle.
- Performans açısından pahalı bir istek gelirse kullanıcıya söyle.
- Commit/push sadece istenince. TMP `LiberationSans SDF - Fallback.asset` dinamik atlas — commit'leme.
- Oturum sonu: commit + push, `OYUN.md`/`SKILLS.md` güncel mi, test edilen issue'ları kapat, yeni bilinen işler için issue aç.

## Performans kuralları (mobil hedef)

- `FindAnyObjectByType`, `GetComponent` Update/FixedUpdate/OnCollision içinde yok → Awake/Start/olay anında cache'le.
- Fizik sorguları (Overlap/Raycast/SphereCast) her kare değil, 0.1–0.4 sn throttle + `Random.Range` stagger. Her zaman LayerMask ver; NonAlloc kullan.
- Mesafe karşılaştırmada `sqrMagnitude`.
- Her kare string üretme; değer değişince güncelle.
- **Runtime'da Instantiate/Destroy yok** — her spawn havuzdan (`PoolManager.Instance.CreatePool(prefab, n)` / `GetPool<T>(prefab).Get(...)` / `pool.Return(x)`). Prefab başına tek seferlik runtime kurulum (bileşen ekleme vb.) kabul.
- NavMeshAgent pahalı: sadece elit/boss; sürü polisi ve yayalar steering.

```csharp
private float _timer; private const float Interval = 0.15f;
void Start() => _timer = Random.Range(0f, Interval);
void Update() { _timer -= Time.deltaTime; if (_timer > 0f) return; _timer = Interval; /* pahalı sorgu */ }
```

## Unity 6 notları

- `rigidbody.linearDamping` / `angularDamping` / `linearVelocity` (drag/velocity değil); `FindAnyObjectByType` (FindObjectOfType değil); `GetInstanceID` yerine referans anahtar.
- New Input System — `UnityEngine.Input` kullanılamaz.
- Unity filename = classname. `ObjectPool<T>` sıradan generic sınıf (`ObjectPool.cs`), `PoolManager` ayrı MonoBehaviour.
- Enter Play Mode'da domain reload açık (statikler sıfırlanır).

## Mimari

**Namespace'ler:** `BlobSurvivor.Core` (GameManager, GameEvents, kamera, Haptics, DevCheats) · `.Entities` (Blob, Consumables, Enemies, Pedestrians, Vehicles, Weapons, Coins, Loot) · `.Systems` (Pool, Score, Wave, Upgrade, Meta, Spawning, Steering) · `.UI` · `.Data` (ScriptableObject'ler) · `.Input` · `.EditorTools` (Editor/).

**Katmanlar:**

| Index | Layer | Not |
|---|---|---|
| 8 | Blob | Bir trigger (yeme, r 0.6) + bir katı (r 0.5) SphereCollider |
| 9–13 | ConsumableTiny, Small, Medium, Large, Giant | `TierLayers.For(tier)`; yayalar da bu katmanlarda. Tier yetmezse collider katı, yetince trigger. Maske için `TierLayers.ConsumableMask`, elle `1 << 9..13` yazma |
| 14 | Enemy | |
| 15 | Hazard | Arabalar |
| 16 | Environment | Bina engel kutuları (`EnvironmentObstacle` child), harita duvarı. Mermi/görüş/kamera saydamlığı buna bakar |
| 17 | Ground | |
| 18 | Projectile | |
| 19 | PropObstacle | Sokak eşyası yürüyüş engeli; hiçbir şeyle çarpışmaz, sadece yaya/sürü polisi yürüyüş sorguları görür |
| 20 | ConsumableColossal | Dev (`BlobTier.Colossal`) — sonradan eklendi, 14 Enemy dolu olduğu için ayrı |
| 21 | ConsumableLittle | `BlobTier.Little` (Tiny ile Small arası, sonradan eklendi). Tier sayısal değeri katman sırası değil; hız/yüz dizisi için `SlowdownRank`/`LegacyIndex` |

**Olay veriyolu:** `GameEvents` (statik). Önemlileri: `OnBlobTierChanged` + `CurrentBlobTier`, `OnLevelUp`, `OnUpgradeChoicesReady/Selected/Applied`, `OnHealthChanged`, `OnSurvivalTimeUpdated` (0.1 sn), `OnCharacterSelected` (= run başı/restart), `OnGameOver` (ölüm), `OnRunComplete` (final boss yutuldu), `OnBossHealthChanged` (max ≤ 0 = boss yok).

**GameState:** Menu / Playing / Paused / LevelUp / GameOver / RunComplete.

## Tuzaklar (bilinmesi gerekenler)

- **Restart sahneyi yeniden yüklemez.** Run'a ait her durum `GameManager.ClearPreviousRunState()` ya da `OnCharacterSelected` dinleyicisinde sıfırlanmalı; skill bileşenleri orada silinir (`RemoveComponent<T>`). Yeni run-scoped şey eklerken buraya ekle. Skill'in blob'a eklediği bileşen kendini `OnCharacterSelected`'da sıfırlamasın: başlangıç skill'i (Topik'in Hız'ı) aynı olayda verilir ve dinleyici sırası belirsizdir; `ClearPreviousRunState`'te `DestroyNow` ile silinir.
- **Oyun hızı ve sinematik kadraj tek sahipli:** `Time.timeScale`'e doğrudan yazma; `SlowMotion.Request(this, hız)` / `Release(this)` (geçerli hız en yavaş istek, duraklatma da bir istek). Kamera yakınlaştırması da öyle: `CameraController.SetCinematicZoom(this, z)` / `ReleaseCinematicZoom(this)` (en son isteyen geçerli). Efekt yarıda kalırsa (restart, OnDestroy) isteğini bırakmalı. Evrim anı başka ağır çekim sürerken beklemede.
- **Havuz:** `Get()` `OnEnable`'ı `SetData()`'dan önce tetikler — veriye bağlı kurulumu `SetData`'da ya da ilk Update'te yap. `ObjectPool.Return` pasif nesneyi tekrar kuyruğa almaz (çift tetiklenme koruması).
- **İki NavMesh var** (Humanoid + geniş "Tank" ajanı). Her NavMesh sorgusunda filtre ver: `SpawnPositionUtility.HumanoidFilter` — filtresiz `NavMesh.AllAreas` "hangi ajan tipi" uyarısı basar. Sokak eşyaları sadece Humanoid NavMesh'te engel (`m_AffectedAgents = [0]`), tank onları ezer.
- **Blender çıktısı ön yüzü ters çeviriyor:** `H_`/`V_`/`B_` modellere 180° düzeltme (`CityKitPipeline.ApplyModelTransform`). Prefab model kuralları (ölçek, yön, collider) orada; `Şehir Görsel Düzeltmeleri` tekrar çalışınca ezilmez.
- **Şehir objeleri static batching'de** — runtime'da taşınmaz (collider kayar, görsel kalır). Yenen şehir objesi gizlenir, `CityLevel` run sonunda geri açar.
- **`Art/City` altına giren dokular** palet ayarına zorlanır (Point, Clamp, mipmap yok: `CityKitPipeline` ön işlemcisi). Tekrar eden desen dokuları `Art/City/Textures/`'a konur (Repeat + mipmap).
- **Saydam/özel materyaller** build'de ayıklanmasın diye prefab'da referanslı ya da `Resources/` altında olmalı; runtime'da shader'dan materyal üretme.
- Steering birimleri (sürü polisi) collider'sız hareket eder: her adım `ClampStepAgainstEnvironment`'tan geçmeli (geri sekme dahil), sonra `MapBounds.Clamp` (CityBounds iç yüzü). Yeni hareket kaynağı eklerken ikisini de uygula.
- Final boss'un collider'ı havada (`EnemyBase.AirborneHeight`/`AimPoint`); kök yerde NavMesh'te.
- `FindAnyObjectByType<T>()` pasif objeleri bulmaz: menü (`LobbyPanel`, kendi paneliyle aynı obje) run sırasında pasif. Paneli/ekranı arıyorsan `FindObjectsInactive.Include` ver.
- UnityEvent (OnClick) slotuna Project penceresinden script değil, **Hierarchy'den GameObject** sürüklenir.
- Proje `~/Developer/zorse`'ta (iCloud dışı). `../zorse-ios-build` ve `~/Developer/zorse-blender` (model kaynakları, `build_*.py`; ayrı private repo `serrasadir/zorse-blender`, `.blend`/render'lar git'e girmez) yan yana durmalı. Script değişince o repo da commit'lenir.
- graphify repo kökünde çalıştırılır (`graphify-out/` gitignore'da).

## Editör araçları (`Tools → Blob.io → ...`)

| Menü | Ne yapar |
|---|---|
| Şehir Kur (Level01) / Şehir Kur (Büyük) | Blender kitinden şehri kurar (`CityKitPipeline`, `CityExpansion`) |
| Şehir Görsel Düzeltmeleri | Model yönü/ölçeği, bina kısaltma, collider ayak izleri, NavMesh engelleri, PropObstacle katmanı, ghost materyaller, **iki NavMesh'i bake eder**. Tekrar çalıştırmak güvenli; sonra Cmd+S |
| Polis Modellerini Uygula · Miniboss Tank Modelini Uygula · Final Boss Helikopterini Uygula · Coin Modelini Uygula | Prefab modellerini kurar |
| Yeni Polis Türlerini Kur | `EnemyVariantSetup`: Bekçi (zayıf, copsuz), Çevik kuvvet (ön kalkan) ve Motorlu polis (dalış) — polis prefab/verisinden kopya, model `Art/City/H_Guard` / `H_RiotPolice` (+ ayrı `H_RiotShield`) / `H_MotorPolice` (Blender: `build_guard.py`, `build_police_variants.py`, şimdilik `tools/zorse-blender-pending/`; zorse-blender'a taşınacak), polis ölçeği; bütün dalga tablosunu (Guard 20 sn → Motor 7. dk) yazıp WaveController'a zamana göre sıralı koyar. GameScene açıkken; sahneyi kaydeder |
| Tank NavMesh'ini Kur | "Tank" ajan tipi + ikinci NavMeshSurface |
| Yaya Varyantlarını Bağla | PedestrianData varyant listeleri + spawner havuzu |
| Robot Köpek Rengini Uygula | `CityPalette`'in doygun mavilerini açık metalik griye çeviren köpek paleti (`Art/City/RobotDogPalette.png`) + `Mat_RobotDog` → `Enemy_RobotDog.prefab`. Robot Köpeği Kur da bu materyali kullanır |
| Sandık Modelini Uygula | `Art/City/C_Chest.fbx` (Blender: `build_chest.py`) → Chest.prefab modeli |
| **Şehir Kur (v2)** | Yeni şehir (yol genişliği `CityExpansion.BlockPitch`/`RoadHalf` ↔ Blender `build_city2.py` PITCH; arabalar ve yiyecek sınırı kurulumda bağlanır; sonra Şehir Kıyısını Kur): `Art/City/Kit2/city_v2.json` (Blender: `build_kit2.py --export` binalar, `build_props2.py --export` eşya + blok zeminleri, `build_city2.py --export` mahalle yerleşimi). Yollar/kaldırım/yaya/araba/NavMesh büyük şehirle aynı. Sonra Şehir Görsel Düzeltmeleri + Cmd+S |
| Crownreach Haritasını Kur | 2. harita: `CrownreachScene`'i yerinde yeniden kurar (sahne yoksa hata; ortaçağ düşman/yaya verisi sahnede hazır), `Art/Crownreach/0*_*.fbx` (kaynak `tools/crownreach/Crownreach-Detayli.html`: `node extract_atlas.cjs <html> <json>` → `Blender --background --python build_atlas.py -- <json>`; Blender ara dosyası `blender/Crownreach.blend` git'e girmez) → 180° döner (tarla güneyde), teraslar y=0'a iner, yerleşim 1.0 / obje 0.6 ölçek (ferah; enine genişleme prototipte `cityX`). Düzen sadece HTML'de değişir (sahnedeki elle değişiklik yeniden kurulumda silinir): yollar `lane(x0,z0,x1,z1)` ile dünya biriminde kenardan, üst üste binmeden; `pen`/`hay`/`laundry`/`crates` yardımcıları; `rand()` çağıran bir şey eklemek sonraki rastgele detayları kaydırır. Zemin: tek karışan materyal (`GroundSplat`, karışım haritası kurulumda üretilir; çim/toprak dokusu `tools/crownreach/build_ground_textures.py`): başlangıç bölgesi (liman, lonca, tarla) tamamen toprak, dar yol toprak, kasaba sokakları/garnizon yolu/kale avlusu/saat kulesi meydanı kaldırım, garnizon avlusu ve arena kum; deniz `CrownreachSea` (kurulum kıyı mesafe dokusunu yazar: sığ su), kıyı prototipte eğik prizmalarla basamaksız (`coastBand`), GroundAndDetails parçalara bölünür (düz = zemin, yüksek = yenebilir küme), havadaki objeler altındakine bağlanır; kapılar sınır (Medium / Large / Giant; kemer altındaki kanat `door()` ayrı obje, `ZoneGate` onda), kale surları Giant; ada kenarı duvarı, deniz, mini harita (`MapBuildTools.SetupMinimap` → `Resources/UI/CrownreachMinimap`), en fazla 15 yaya (ilk bölge dar), yerdeki yiyecek 20 başlangıç / en fazla 50 (tarla var), prototipin duran insan figürleri (`person_*`) kurulmaz, değirmen kanatları (`MillBlades_*`) static değil, `MillSpin` ile ekrandayken döner (kurulmuş sahnede: `Crownreach Değirmenlerini Döndür`), NavMesh bake. Sonra Ctrl+S |
| Vesper Coil Haritasını Kur | 3. harita: `VesperCoilScene` (yoksa GameScene kopyası) ← `Art/City/Future/map3.json` (prototip `~/Developer/distopia-map/vesper-coil-172`: `node export_unity.cjs`), modeller `Art/City/Future/*.fbx` + `FuturePalette` (Blender: `build_future.py --export`). Zemin tek mesh (`Future/Generated`), binalar sahne objesi (prototip boyutuna ölçekli, tier boydan, veri `ScriptableObjects/Consumables/VesperCoil/Buildings` her kurulumda silinip yazılır), eşyalar `BuildPrefab` prefab'ı, sur parça parça + kontrol noktası kapıları yenir (tier boydan), nirengi yenmez (Environment), yerdeki yiyecek havuzu, hover araç trafiği (Vesper Coil Trafiğini Kur ile aynı), NavMesh bake, build listesine ekler, sonunda Gelecek Düşmanlarını ve Yayalarını Kur'u çağırır. Rapor `Temp/vesper_build.txt` |
| Vesper Coil Trafiğini Kur · Crownreach Trafiğini Kur | Açık sahnenin `CarSpawner`'ına araç prefab'ları (`CityKitPipeline.BuildCarPrefab`, tier boydan, kırıntı rengi modelden) + şerit döngüleri (`TrafficLanes`: yol çizgisinin sağ şeridi, açık yolda uçta dönüş, kapalı yol iki yönde, engel çemberlerinin etrafından). Vesper: `map3.json` yolları + hover araçlar; Crownreach: tarla yolları (`CrownreachMapBuilder.CartRoads`, HTML `lane(...)`'den elle, z ters) + at arabaları (`V_MedHorseCart`/`V_MedHayCart` + bacaklar `...Leg{FL,FR,BL,BR}` gövdeyle aynı koordinatta ← `tools/medieval/kit_props.py`; menteşe bacağın tepesi, `HorseGallop`). Harita kurulumları da çağırır; sahneyi kaydeder |
| Gelecek Düşmanlarını ve Yayalarını Kur | `FutureSkinSetup` (VesperCoilScene açıkken): şehir düşman/boss/dalga/yaya verisinin "Fut" kopyaları (davranış aynı, model `Art/City/Future/H_Fut*`/`V_Fut*`, boy şehirdeki karşılığına oturtulur), final boss helikopter kopyası + gunship gövdesi ve dört dönen pervane, yürüyüş parçaları ve kalkan (`EnemyWalkSetup` "Enemy_Fut"), haber bandı `Fut_NewsHeadlines`; sahnedeki referansları kopyalara çevirir. Ayrı parçalar (kalkan, pervane, halka...) FBX'te taban modeline göre yerinde dışa aktarılır (`kit2.export_fbx` location) |
| Mini Haritayı Çek | Açık sahnenin küçük haritası (`MapMinimap` + üstten ortografik çekim → `Resources/UI/<Sahne>Minimap.png`, birim başına 6 px, en çok 2048). Alan sahnedeki `MapMinimap`'ten, yoksa `CityBounds`'tan. Crownreach ve Vesper kurulumları kendisi çeker; şehir yeniden kurulunca elle çalıştır |
| Vesper Coil Işığını Uygula | Vesper'ın kendi ışığı: düşük soğuk ortam, doğu-güneydoğudan sıcak güneş (yüzler ayrışır, gölge görünür yana düşer), gölge 0.8. Kurulum da çağırır. Zemin `FutureGround` shader'ı (palet × dokusuz desen: kaldırım karosu tek dünya ızgarasında, asfalt/arsa lekesi; `Mat_FutureGround._Pattern` gücü) |
| Crownreach Işığını Uygula | Prototipin three.js ışığı (güneş 0xffe4b3, hemisfer, /π), deniz materyali; kamerada HDR ve post-process kapalı, sahnedeki volume silinir (mobil). Kurulum da çağırır |
| Blob'u Düz Yüzlü Yap | `BlobVisual_*` prefab'larının bütün mesh'lerinin düz gölgeli kopyası (`Art/City/Characters/Flat`) bağlanır (low-poly uyumu). Geri almak: Karakter Görünümlerini Uygula |
| Ortaçağ Düşmanlarını ve Yayalarını Kur | `MedievalSkinSetup`: şehir düşman/boss/dalga/yaya verisinin "Med" kopyaları (davranış aynı, model ortaçağ), Crownreach sahnesindeki referansları onlara çevirir; yerdeki yiyecek, görünür silah (kılıç/arbalet, `Resources/FX/Weapons/G_Med*`), yel değirmeni dönüşümü (`Resources/Transformations/WindmillForm`); ejderha kanatları (pivot mesh'leri `Art/City/Medieval/Rigs`) + ağız ateşi + ateş topu mermisi |
| Gelecek Skill Görsellerini Kur | `FutureSkinSetup.SetupFx`: `Mat_FutWeapon` (FuturePalette kopyası, `FutureMap` yükler) + plazma mermisi (`G_FutPlasmaShot` → `G_FutFireworkShot`). Modeller `zorse-blender/build_future_fx.py --export` → `Resources/FX/*` (`Fut` önekli; kod `MapTheme.Pick` / `FxMaterial` ile seçer). Gelecek Düşmanlarını ve Yayalarını Kur da çağırır |
| Ortaçağ Silahlarını Pişir | Sadece görünür ortaçağ silahları (`MedievalSkinSetup.BakeWeapons`): kılıç/meşale ve arbalet şehir silahının boyuna yeniden oturur (meşalenin ucu lamba direğininkiyle aynı yerde). Sahneye dokunmaz; şehir `G_Stick_*`/`G_Firework_*` değişince çalıştır |
| Ortaçağ Yerdeki Yiyecekleri Yenile | Sadece ortaçağ yerdeki yiyecek prefab'ları (`MedievalSkinSetup.BuildLitter`): modeller ortak çarpanla şehir yiyecekleri boyuna (en uzun kenar ort. 0,55) büyür. Sahneye dokunmaz; Ortaçağ Düşmanlarını ve Yayalarını Kur da aynısını yapar |
| Skill Setini Kur | Skill seti (`Editor/SkillSetSetup.cs`): 16 skill + efekt asset'ini oluşturur/günceller (tür, 5 seviye, kart metinleri, ağırlık) ve `UpgradeSystem._allUpgrades` kart havuzuna yazar; evrimleri (`SetupEvolutions`: Lamba Direği asset'i, koşullar) `EvolutionSystem._evolutions`'a yazar. GameScene açıkken; sahneyi kaydeder. Kart metni değişince tekrar çalıştır |
| Karakter Görünümlerini Uygula | `Art/City/Characters/CH_*.fbx` (Blender: `build_blobs.py`, karakter ve tier başına `CH_<Karakter>_T1..T5`) → `Prefabs/Blob/BlobVisual_*` (+ `BlobTierMeshes`) + `CharacterData._blobVisualPrefab`. Runtime'da `BlobVisual` takar, gidiş yönüne çevirir; boş = varsayılan küre |
| Yerdeki Yiyecekleri Kur | `Art/City/Litter/J_*.fbx` (Blender: `build_litter.py`) → prefab + ConsumableData, ConsumableSpawner havuzunu bunlarla değiştirir. GameScene açıkken; sonra Cmd+S |
| Mermi Modellerini Uygula | `Art/City/X_Firework.fbx` (Blender: `build_bullets.py`) → Havai Fişek roketi prefab'ı: `Spin/Model` + renkli `TrailRenderer` (`Mat_BulletTrail`). Ucu +Z'ye otomatik çevrilir |
| Yeme Alanlarını Kur | Ayak izi görünür boyundan çok küçük `P_` prefab'larına (pota, ağaç, lamba, tente) görünür boy kadar tetikleyici `EatZone` child + `CityConsumable._eatZone`. Görsel Düzeltmeler ve şehir kurulumu da yapar |
| Dönme Dolap Formunu Kur | Dönme dolap dönüşümünün çarkı: `Art/City/X_FerrisWheelRoll.fbx` (ayaksız; Blender `build_ferris_roll.py`, şimdilik `tools/zorse-blender-pending/`) → `Resources/Transformations/FerrisWheelForm.prefab` (aks X, pivot merkez, `FormInfo.Diameter`) |
| Yaya Yürüyüş Parçalarını Kur | Bütün `PedestrianData` varyantlarını gövde + bacak + kol mesh'ine böler (`Art/City/People/Rigs`), eklemleri `PedestrianData._rigs`'e yazar; yürürken bacak/kol sallanır, kolu ayrılamayan sadece bacakla. Kural geometriden (kalça, gövde genişliği, omuz hizası); kalıcı çözüm `build_people.py`'ın parçaları ayrı çıkarması |
| Polis Yürüyüş Parçalarını Kur | `EnemyWalkSetup`: polis, elit, çevik kuvvet, bekçi prefab'ında Model'i gövde + bacak + kol mesh'ine böler; çevik kuvvete ayrı kalkan parçası (`H_RiotShield`, omuzdan) + `ShieldLower` (sersemleyince iner). FBX'te x aynalı: Blender'daki sol kol Unity'de `ArmR` (`Art/City/EnemyRigs`, yaya ile aynı kural), parçaları Model'in child'ı yapar (gölge çizmez: gövdenin gölgesi yeter), köke `LimbWalk` (ekran dışındayken poz yazmaz). Şehir kurulumu (ApplyEnemyModel) Model'i yeniden takarsa tekrar çalıştır |
| Höpleme Mesh'lerini Kur | Her `Prefabs/City` `CityConsumable`'ına modelin orijinal mesh'i (`_slurpMesh`): static batching mesh'leri birleştirdiği için höpleme (`SlurpFx`) şehir eşyasında bunu kullanır. Şehir kurulumu da yazar |
| Rüzgar İzini Kur | Topik'in rüzgar izi (`SpeedTrail`) için saydam materyal → `Resources/FX/SpeedTrail` |
| Vakum Efektini Kur | Vakum kasırgası (iki spiral rüzgar dokusu, açık mavi; Kara Delik için ayrı siyah + lacivert, 1.5 kat çizgi) ve Kara Delik olay ufku (siyah disk, indigo halka, şok dalgası): dokular + saydam materyaller → `Resources/FX/Vacuum` (`VacuumComponent` runtime'da yükler) |
| Polis Can Barlarını Kur | Polis + elit prefab'ına kafa üstü can barı (`EnemyHealthBar`, iki quad, `Mat_EnemyHealthBar_*`). Vurulunca görünür; `_onlyWhenDamaged` kapatılırsa hep görünür |
| Kalp Prefab'ını Kur · Haber Bandını Kur · Duraklatma Menüsünü Kur | İlgili sahne/prefab kurulumu |
| Görsel Ayarları Uygula | Post-processing, ışık, ortam |
| Menü Temasını Kur | Menü fontlarının TMP asset'leri (`Art/UI/Fonts` Baloo 2 + Nunito → `Resources/UI/Fonts`, Türkçe önceden pişmiş, statik) + logonun konturlu materyali. Font değişince tekrar çalıştır. İkon/şekil sprite'ları: `python3 tools/ui/sprites.py` |
| Helikopter Mermi Roketini Kur | Final boss mermisi: alan saldırısının roket şablonundan küçük `HeliRocketBullet` (alev titrer, değince patlar, alan hasarı) → `EnemyData_FinalBoss._projectilePrefab`. Elit polis `EnemyBullet`'ta kalır |
| Tier'ları Boya Göre Kur | Tüketilebilir katman adları + Little/Colossal çarpışması, sahnedeki tier eşikleri, tüm yenebilirlerin tier'ı boydan (`TierRules`: blob çapının %5 fazlasına kadar yenir). Polis/elit hariç. Şehir kurulumu da aynı kuralı kullanır. Sonra Cmd+S |
| Şehir Kıyısını Kur | Şehrin dışı: `CityShore` kökü (W_SeaWall sur parçaları + köşede W_WallTower, Blender: `build_seawall.py`), alçakta su (`WaterScroll` kaydırır), gri Ground plane'in renderer'ını kapatır (collider kalır), Ground'u ve kıyıyı NavMesh'ten çıkarır (`NavMeshModifier`; sonra Görsel Düzeltmeler bake eder), kaldırım karosunu zemine uygular. Dokular: `build_textures.py`. Sonra Cmd+S |
| Yeme Efektini Kur | `Resources/FX/EatCrumbs` (kırıntı parçacığı + materyali) ve her yenebilirin/arabanın kırıntı renkleri (modelin palet renkleri). Şehir kurulumu renkleri kendisi de yazar. Sonra Cmd+S |
| Yenebilir Boyut Raporu | Yenebilir her şeyin oyundaki boyu + kurala göre tier'ı → `Temp/tier_sizes.txt` |
| (Claude) `Temp/menu.request` · `Temp/snapshot.request` | `MenuRequest`: satır başına menü yolu yazılır, sırayla çalışır → `Temp/menu.done`; `set <Tip> <_alan> <değer>` sahne bileşeni alanı yazar, `save` açık sahneyi kaydeder, `open <sahne yolu>` sahneyi açar (kaydedilmemiş sahne varsa açmaz), `refresh` Unity arka plandayken dosyaları içe aktarıp derler (tek başına gönder, derleme bitince sonraki istek), `prefabshot <prefab yolu> [kalkan pozu 0..1]` prefab'ı boş sahnede çeker → `Temp/prefab_front.png` + `prefab_top.png` (`PrefabShot`). `SceneSnapshot`: "x z mesafe [yaw] [eat t]" → sahnenin oyun açısıyla `Temp/snapshot.png` (görsel kontrol; `eat t` en yakın Medium+ objenin yeme kırıntılarını t sn ilerletip çeker) |
| (Claude) `Temp/ui.request` | `UiShot` (Play Mode'da da çalışır): `play` · `stop` · `wait <sn>` · `menu <yol>` · `page <Home\|Characters\|Market\|Profile\|Guide>` · `click <obje adı>` · `gameover` · `win` (kayda işler) · `levelup` (kart ekranı) · `boss <can> <max> [final]` (HUD boss barı, sadece olay) · `shot <g> <y> <dosya.png>` (overlay canvas'ları o çözünürlükte `Temp/`'e çeker; dünya çizilmez) → `Temp/ui.done` (bitince DONE) |
| Blob Çevresini Raporla | Play'de blob çevresini `Temp/blob_probe.txt`'ye yazar (`Temp/blob_probe.request` ile de tetiklenir) |
| TestFlight Xcode Projesi Üret | Release iOS build, TestFlight için (build no +1) |
| iOS Xcode Projesi Üret | Geliştirme build'i, cihaza doğrudan kurmak için |
| Android APK Üret · Android: Telefona Kur (USB) | Android build (`AndroidBuildTool`); performans testi için orta segment cihaza |

**Performans göstergesi** (`PerfOverlay`, telefonda da): 3 parmakla dokun (Editor'da F3) → FPS, en kötü kare, +500 kütle ve **DEV** düğmesi. DEV paneli (açıkken oyun durur, uGUI tıklaması kapanır; parmakla kaydırılır): en üstte coin +1.000 / +10.000, karakterleri kilitle (alımlar + run sayısı sıfır), tüm karakterleri aç, kaydı sıfırla, tüm haritaları aç / haritaları kilitle; run içinde skill +1 / MAX, kütle, can, sıradaki boss, final boss −%25. Test API'leri (`UpgradeSystem.DebugGrant`, `BossSpawner.DebugSpawnNextStage`, `MetaProgression.Dev*`) build'de de derlenir. **Yayın öncesi `PerfOverlay.Enabled = false`.**

**Editor test tuşları** (`DevCheats`, sadece Editor): **M** +500 kütle (XP'siz) · **B** final boss −%25 can · **H** can doldur · **N** sıradaki boss aşamasını hemen çıkar (aktif boss kalkar) · **L** kuşatma (koşulları atlar) · **Y** ikişer çevik kuvvet + motorlu polis · **T** dönme dolap dönüşümü · **O** yeni anlık görev · **P** görevi tamamla · **V** Vakum skill'i +1 seviye (kart açılmaz) · evrimler (aktif max + eş Sv.1 → evrim anı): **K** Kara Delik · **X** Lamba Direği · **F** Bayram Gecesi · **R** Sabun Sörfü · **Q** Hurda Kalkanı · **E** Geğirme · **Z** Zırh skill'i +1 seviye · **G** Sopa +1 seviye · **J** Hız +1 seviye · **U** Havai Fişek +1 seviye · **C** +500 coin, kasaya (kayda yazılır).

## iOS / TestFlight

1. Sürüm otomatik: TestFlight aracı build no'yu +1 yapar ve sürümü `0.1.<build>` yazar (`TestFlightBuildTool.VersionPrefix`; canlıya çıkınca önek değişir). Elle girilmez.
2. `Tools → Blob.io → TestFlight Xcode Projesi Üret` → log `[TestFlightBuildTool] Succeeded ... version=... build=...` ve `[ShaderStripGuard] OK`. Guard build'i durdurursa (gri ekran riski) Unity'yi yeniden başlatıp tekrar al.
3. Arşiv:
   `cd ../zorse-ios-build && xcodebuild -project Unity-iPhone.xcodeproj -scheme Unity-iPhone -configuration Release -destination generic/platform=iOS -archivePath ~/Library/Developer/Xcode/Archives/<tarih>/LeftNoCrumbs-<sürüm>-<build>.xcarchive -derivedDataPath ~/Library/Developer/Xcode/DerivedData/zorse-dd -allowProvisioningUpdates archive`
4. Yükleme: `xcodebuild -exportArchive -archivePath <arşiv> -exportOptionsPlist ../zorse/tools/ExportOptions.plist -exportPath /tmp/export -allowProvisioningUpdates` — plist (`tools/ExportOptions.plist`): `method=app-store-connect`, `destination=upload`, `teamID=66ZS86R987`, `signingStyle=automatic`, `manageAppVersionAndBuildNumber=false`. `UnityRuntime.framework` dSYM uyarısı zararsız.
- Bundle id `com.zorsestudio.leftnocrumbs`, Team `66ZS86R987` (sadece `Unity-iPhone` hedefine). Cihaza doğrudan: `xcrun devicectl device install app --device <id> <app>`.
- **Game Center:** yetki build sonrası otomatik eklenir (`TestFlightBuildTool.AddGameCenter`). Rozet ve sıralama id'leri (`Systems/Social/Achievements.cs`, liste `OYUN.md` §10.1) App Store Connect'teki kayıtlarla birebir aynı olmalı; yayınlanmış id silinemez. Editor'da Game Center yok (`OfflineSocialService` konsola yazar), test cihazda sandbox hesabıyla.
