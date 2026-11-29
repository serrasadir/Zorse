# Crownreach Değerlendirme Kurulu Raporu (29 Kasım 2026)

Kurul (sanat yönetmeni, oyun/seviye tasarımcısı, tema ve anlatı sorumlusu, oyuncu, teknik/performans) tek oturumda yürütüldü.

**Okunanlar:** OYUN.md, SKILLS.md, `MedievalSkinSetup.cs`, `MapTheme.cs`, `CastleMap.cs`, `ScrapOrbit.cs`, `FerrisWheelForm.cs`, `BlobConsumption.cs`, `EventBanner.cs`, `MissionSystem.cs`, `GameOverScreen.cs`, `AchievementTracker.cs`, ortaçağ prefab ve veri asset'leri, açık issue'lar. Unity açıkken her bölgeden ve haritanın tamamından editör fotoğrafı çekildi (liman, lonca, tarla, kasaba, garnizon, kale, genel). Sahnedeki objeler bölge bölge sayıldı.

**Doğrulanamayanlar:** Play Mode'da düşman ve yaya hareketi görülmedi; yürümedikleri bulgusu prefab ve asset verisinden çıkarım. Yeni objelerin tier/boy uyumu ölçülmedi (bkz. iş listesi 17).

---

## 1. Kısa özet: en önemli 5 bulgu

1. **Ortaçağ düşmanları ve köylüler muhtemelen yürümüyor, kayıyor.** `Enemy_MedTownGuard`, `MedArcher`, `MedShieldKnight` ve `MedMilitia` prefab'larında `LimbWalk` bileşeni var ama `_legL/_legR/_armL/_armR` boş, `LegL/ArmL` parçaları yok. Sebep: `MedievalSkinSetup` prefab'ı her seferinde şehirden taze kopyalıyor, `EnemyWalkSetup.Setup("Enemy_Med")` ise hiçbir yerden çağrılmıyor (çağrı 1a91d839'da eski kale kurulumuyla birlikte gitmiş). Köylülerde de durum aynı: `PedestrianData_Med*` içinde `_rigs: []`, şehirdeki `PedestrianData_Man`'de 66 kayıt var.
2. **Yel değirmeni dönüşümü hiç tetiklenmiyor.** `BlobConsumption` adı `P_MedWindmill` ile başlayan objeyi arıyor (`BlobConsumption.cs:216`), sahnedeki değirmenlerin adı ise `mill_0009` ve `mill_0011`; sahnede `P_MedWindmill` hiç yok. Ayrıca rozet `title == FerrisWheelForm.BannerTitle` ("DÖNME DOLAP!") ile açılıyor; değirmen dönüşümü düzeltilse bile **Çark-ı Felek** rozeti açılmaz.
3. **Skill görselleri hâlâ şehirli.** Kaykay ve popodaki roket, çöp kapağı/tabela/menhol kalkanı, kırık asfalt sarsıntı halkası, arbaletten çıkan renkli havai fişek roketi ve Çöp Fırlatma'nın şehir çöpleri (`J_*`) yerinde duruyor. `MapTheme` sadece silah mesh'ini ve hurdayı değiştiriyor (#89 kapsamı).
4. **Arayüz metinleri sabit yazılmış ve şehirli:** "BEKÇİLER GELDİ!" (`EventBanner.cs:170`), görevde "Polis indir / Bekçi indir" (`MissionSystem.cs:197`), oyun sonunda "Polis seni yakaladı" ve "Helikopteri yuttun, şehirde kırıntı kalmadı" (`GameOverScreen.cs:77`). Ayrıca okçu kırmızı nişan lazeriyle küre mermi atıyor. Ölen düşmanlar da polis mavisi ya da robot gümüşü kırıntıya dağılıyor (Med verisi şehir renklerini kopyalamış).
5. **Görsel doluluk:** liman, lonca, tarla çevresi ve kasaba bloklarında büyük, tek renk ve boş çimen alanları var. Kale arenası neredeyse boş bir kum oval. Garnizon artık iyi okunuyor (#86'nın garnizon kısmı işe yaramış). Su iki farklı tonda: hendek ve liman havuzu açık turkuaz, deniz koyu petrol rengi.

---

## 2. Üyelerin bulguları

### 2.1 Sanat yönetmeni
- **Stil tutarlı.** Düz yüzlü low-poly, sıcak güneş, sert gölge ve kiremit/petrol/hardal çatılar tek bir aile gibi okunuyor. Arnavut ve kaldırım dokuları iyi. Haritadaki asıl sırıtan şey binalar değil, blob'un üstündeki şehir eşyaları: kaykay, menhol, roket.
- **Çimen düz bir yeşil tabla gibi.** Bölge sayımı (duvar, çit ve detay hariç): kale 24 obje, garnizon 64, kasaba 60, tarla 93, lonca 118, liman 99. Kale ve kasaba alanına göre en seyrek iki bölge. Liman ve tarlanın blok içleri, ağaçların kıyıya yığılmasıyla boş kalıyor: 68 ağacın ve 46 çamın çoğu kıyı şeridinde.
- **Su tutarsız:** hendek ve liman havuzu doygun turkuaz, açık deniz `CrownreachSea` koyu petrol. Fotoğraflarda iki farklı oyundan gelmiş gibi duruyor.
- **Ana cadde** (liman → pazar → kasaba kapısı) çok geniş ve sadece fenerlerle süslü; uzun düz taş şeridi tekrarlı görünüyor.
- **Kasaba:** her blokta bir ev ve bir bostan var, ızgara "yerleştirilmiş" okunuyor. Blok kenarında çit, alçak taş duvar ya da çalı yok, evlerin arkası boş çimen.
- **Kale:** kale binası ve kuleler güzel. Kalenin tepesindeki ejderha (`PerchedDragon`) final boss'u önceden haber veriyor, bu da güzel. Arena büyük, düz bir kum oval: tribün tek, mızrak dövüşü bariyeri ince bir çizgi gibi kalıyor. Kral heykeli ortada küçük duruyor.
- **Ölçek:** fotoğraflardan bakınca ev, tezgâh ve fener oranları birbirine uyuyor. Kapı tier'ları kurulumdan geliyor. Yeni gelen yenebilir objelerin (fener, demirci, fırın, han, samanlık…) tier'ları ölçülmedi; `Yenebilir Boyut Raporu` Crownreach'te çalıştırılıp "aynı tier'da boyu farklı" sapmalara bakılmalı.

**Bölge bölge süsleme önerileri** (#86'nın devamı; düzen değişmiyor, sadece blok içine ve kenara):

| Bölge | Obje listesi | Yaklaşık konum |
|---|---|---|
| Liman (z −128..−99) | Ağ askısı ve şamandıra yığını, ters çevrilmiş sandal, halat makarası, balık sepetleri, yelken bezi, martı (statik), iskele babaları, rıhtım çan direği | İskele başları ve rıhtım yolu; batıdaki ambar halkasının içi |
| Lonca (z −93..−60) | Lonca arması sancak direkleri, kumaş topu yığınları, el arabası, tabelalı direkler, alçak taş duvarla çevrili küçük bahçe | Pazar meydanının dört köşesi ve doğu/batı blok içleri |
| Tarla (z −55..−19) | Taş çit hatları (tarlaların dış kenarı), yol kenarında mil taşı, kabak yığını, saman tırmığı ve dirgen, kuş korkuluğunun yanında karga, yaban çiçeği tarhları | Tarlaların ve ağılların çevresi; kuyu meydanından çıkan yolların ağzı |
| Kasaba (z −19..8) | Blok kenarlarında çit veya alçak taş duvar, ev arkasında odun yığını + tuvalet kulübesi + tavuk, saksı sıraları, kapı önü fıçı, dükkân tabelaları | Her 4 bloğun içi ve saat kulesi meydanına bakan cepheler |
| Garnizon (z 8..32) | Mevcutlar yeterli; ek olarak ok hedeflerinin yanında saman manken, at yalağı | Batı kenarı. Ortadaki boşluk kuşatma için korunur |
| Kale (z 33..56) | Arena dışındaki taş halkaya renkli turnuva pavyonları (2–3 çadır), mızrak rafları, sancak direği sırası, ikinci tribün; kale binasının önüne çeşme ve kesme çit bahçe | Arenanın dış çevresi ve kale binasının önü. Arenanın içi boş kalır (bkz. §5) |

### 2.2 Oyun / seviye tasarımcısı
- **İlerleme iyi okunuyor:** tarladan kasaba suruna, oradan hendekli garnizona ve kaleye; kapılardaki "BOY" etiketi, `GateGuide` oku ve mini harita bir arada iyi çalışıyor.
- **Liman → lonca → tarla tek bölge.** Blob tarlanın ortasında doğuyor, liman ve lonca ise güneyde ve **geriye doğru** kalıyor. Oyuncu bu iki bölgeyi keşfetmek için hiçbir sebep görmüyor. İçerikle çözülebilir: limanda Small/Medium yiyecek yoğunluğu (fıçı, sandık, ağ) ya da deniz feneri gibi Large bir "ödül obje".
- **Büyüme akışı:** tarla Tiny/Little yiyecekle dolu, bu iyi. Kasabada blok başına tek ev olunca Medium–Large lokma az kalıyor; oyuncu Large kapısında beklemeye düşebilir. Aynı tier'daki obje sayısını artırmak (kulübe, ahır, samanlık) hem görsel boşluğu hem büyüme kıtlığını birlikte çözer.
- **Garnizondaki statik kuşatma aracı** (`siege`) tank/mancınık silüetinde ve boss mancınığıyla aynı renkte. Oyuncu onu düşman sanabilir (bkz. 2.4).
- **Kale arenası final dövüş alanı:** ejderhanın kırmızı dairelerinden kaçmak için açık alan gerekiyor. Süsleme dışarıda kalmalı.
- **Mekanik ölü noktalar:** Geri Dönüşüm'ün kilidi ("5 araba ye"), Hurdacı (Sv.3), Hurda Kalkanı'nın parça artışı ve "Trafik Rahatladı" rozeti Crownreach'te çalışmıyor (#93). Yel değirmeni dönüşümü de çalışmıyor (bulgu 2). Bu haliyle Crownreach'te dönüşüm hiç yok.

### 2.3 Tema ve anlatı sorumlusu
- Şehirden kalanların tamamı §3'teki tabloda. En çok sırıtanlar: kaykay ve roket, çöp kapağı ve menhol kalkanı, arbaletten çıkan havai fişek, asfalt sarsıntı halkası, okçunun lazeri, polis mavisi kırıntılar, "Polis seni yakaladı" yazısı.
- **İsimler:** "Lamba Direği" evrimi Crownreach'te meşale olarak görünüyor ama bantta ★ LAMBA DİREĞİ yazıyor. "Havai Fişek" kartıyla arbalet arasında da aynı uyumsuzluk var. Görünüm değişsin mi, isim de değişsin mi konusunda kurul anlaşamadı (§5).
- **Sabit kalabilecekler:** coin, kalp, sandık, nal (ortaçağın kendisi), dal/kılıç, gaz, jöle damlası, kasırga, Kara Delik (büyülü okunuyor), kombo yazısı, yaya tekmesi.
- **Rozet metinleri** ("Polis Tankı'nı alt et", "Helikopteri yut") Game Center'da tek metin olarak duruyor; mekanik olarak mancınık ve ejderhayla da açılıyorlar. Toplam puan 1.000'de, yani yeni ortaçağ rozetine yer yok. Bu yüzden metinlere dokunulmaması öneriliyor.

### 2.4 Oyuncu (mobil, casual)
- **İlk 5 dakika eğlenceli:** tarla yiyecekle dolu, köylüler renkli, pazar ve saat kulesi akılda kalıyor.
- **Kafa karıştıranlar:**
  - "BEKÇİLER GELDİ!" bandı çıkıyor ama gelen milis.
  - Görev "Polis indir" diyor, ekranda polis yok.
  - Kaygan bir kızak gibi kayan şövalyeler (yürüme yok) "bozuk" hissi veriyor. En çok fark edilecek kusur bu.
  - Garnizondaki büyük kahverengi kuşatma aracı boss'a benziyor.
  - Ölünce "Polis seni yakaladı" yazıyor.
- **"Uymuyor ama komik" olanlar:** kaykay ve popodaki roket. Bir kısmı bunu sevimli bir anakronizm olarak görecek (§5).
- **Liman ve lonca:** geri dönmek için sebep yok, çoğu oyuncu hiç görmeyecek.

### 2.5 Teknik ve performans
- **Görsel mesh değişimleri** (kaykay, kalkan, roket/ok, sarsıntı halkası, çöp): hepsi run başında bir kez yükleniyor (`ScrapOrbit.Build` gibi), havuz aynı kalıyor, runtime'da maliyet sıfır. `Mat_MedWeapon` tek paleti paylaştığı için batching bozulmaz. Öneri: `MapTheme`'i "Resources'ta `Med` önekli varyant varsa onu yükle" diye genelleştirmek; tek kod yolu, her skill'e ayrı dal yazılmaz.
- **Yürüme rig'leri:** şehirle aynı `LimbWalk` maliyeti (ekran dışında poz yazmıyor). Kurulum zincirine eklenince ek iş yok. At ve köpek için 4 bacaklı rig gerekir: Blender'da parçaları ayrı çıkarmak, geometriden bölmeye göre daha temiz olur.
- **Süsleme:**
  - **Yenmeyen** süsler (çiçek, taş, çit, yabani ot) ayrı GameObject olmamalı; `GroundAndDetails` düz parçasına ya da bölge detay mesh'ine pişirilmeli. Bu yol sıfır ek draw call getirir.
  - **Yenebilir** küçük objeler `MakeSmallProp` kuralıyla (gölge yok, %1,5'te cull) eklenebilir.
  - Kabaca bütçe: sahnede şu an ~4.960 GameObject ve ~760 küçük prop var. Bölge başına +30–50 yenebilir obje kabul edilebilir. Daha fazlası static batching belleğini ve yeme taramalarını büyütür.
- **Zemin varyasyonu** (çiçek/yonca lekesi, koyu çim yaması): `GroundSplat` kontrol haritasında yeni bir doku yerine mevcut çim dokusunun ton gürültüsüyle yapılırsa maliyeti sıfır. Yeni bir kanal ise +1 doku okuması demek; mobilde kabul edilebilir ama gerekli değil.
- **Su:** hendek ve liman havuzunun materyalini `CrownreachSea` paletine yaklaştırmak sadece renk ayarı.
- **Nişan çizgisi:** okçu ve mancınık için `_aimLineMaterial` değiştirmek (kesik çizgi ya da yerde iz) sadece materyal değişikliği. Ok mermisi `EnemyBullet` havuzunda mesh değişimi.
- **Değirmen düzeltmesi:** isim eşlemesi tek satırlık bir kod değişikliği.
- **Kurulum hattı:** kırıntı renkleri ve metinler veri olarak `MedievalSkinSetup` / `CastleMap` üzerinden verilmeli; sahneyi elle düzenlemek yeniden kurulumda kaybolur.

---

## 3. (B) Tema tutarlılığı tablosu

✓ uyuyor · ⚠ kısmen · ✗ uymuyor

| Unsur | Şehirde ne | Crownreach'te şu an ne görünüyor | Uyuyor mu | Önerilen ortaçağ karşılığı | Kaynak dosya |
|---|---|---|---|---|---|
| **Vakum** | Açık mavi kasırga | Aynı | ✓ | Gerek yok (rüzgar) | `Resources/FX/Vacuum` |
| **Kaygan Zemin** | Turkuaz sabunlu su, `FX_Slime` | Aynı | ✓/⚠ | Kalabilir. İstenirse bal/yağ sarısı | `Resources/FX/Slime`, `SlipTrail` |
| **Sopa** | Dal → topuz → çivili → altın (`G_Stick_*`) | Tahta kılıç → meşale (`G_MedStick_*`) | ✓ | Yapıldı. #88 (gövdeden geçme) açık | `MedievalSkinSetup.BakeWeapons`, `WeaponVisual` |
| **Havai Fişek atarı** | Omuzda tüp | Omuz arbaleti | ✓ | Yapıldı | `G_MedFirework_*` |
| **Havai Fişek mermisi** | Renkli roket + iz | **Aynı roket**, arbaletten çıkıyor | ✗ | Renkli tüylü arbalet oku; iz ve kıvılcım kalabilir | `FireworkRocket.prefab`, `X_Firework` |
| **Nal Bumerangı** | Kırmızı nal | Aynı | ✓ | Ortaçağın kendisi | `X_Horseshoe` |
| **Çöp Fırlatma** | Şehir çöpleri (`J_*`) | Şehir çöpleri (kutu, şişe) | ✗ | Ortaçağ yerdeki yiyecek mesh'leri (`P_Med*`, zaten var) | `TrashThrowEffect`, `TrashWeapon.Setup` |
| **Yer Sarsıntısı** | Kırık asfalt halkası + şok dalgası | Asfalt halkası (çimen/taşta) | ✗ | Kırık kaldırım taşı/toprak kesekleri | `QuakeRingFx`, `Resources/FX/Quake` |
| **Sindirim Gazı** | Mor gaz bulutu | Aynı | ✓ | — | `Resources/FX/Gas` |
| **Zırh** | Çöp kapağı → tabela → menhol → altın menhol | Aynı | ✗ | Tahta kalkan → umbolu yuvarlak → armalı → altın kalkan | `ArmorShield`, `Resources/FX/Shield`, `build_armor_shields.py` |
| **Hız** | Kaykay → alevli kaykay → +popoda roket | Aynı | ✗ (tartışmalı, §5) | Tahta kızak/kalkan-kızak → kıvılcımlı → +popoda barut fıçısı | `SpeedVisual`, `Resources/FX/Speed`, `build_speed.py` (#89) |
| **Topik rüzgar izi** | Beyaz çizgiler | Aynı | ✓ | — | `SpeedTrail` |
| **Bölünme** | Jöle damlaları | Aynı | ✓ | — | `Resources/FX/Split` |
| **Pasifler** (Sindirim, Geri Dönüşüm, Hızlı Metabolizma, Tetikçi, Can, Rejen, Yara Öfkesi) | Görselsiz | Aynı | ✓ | — (Geri Dönüşüm metni "araba" diyor, bkz. mekanik) | `SkillSetSetup` |
| **★ Kara Delik** | Siyah-lacivert kasırga, olay ufku | Aynı | ✓ | Büyülü okunuyor | `Resources/FX/Vacuum` |
| **★ Lamba Direği** | Sokak lambası | Meşale görünüyor, bant "LAMBA DİREĞİ" | ⚠ | Görsel tamam; ad tartışmalı (§5) | `G_MedStick_5`, `EvolutionMoment` |
| **★ Bayram Gecesi** | Misket roketler | Şehir misket roketleri | ✗ | Üçe bölünen ateşli oklar | `FireworkProjectile.SetCluster` |
| **★ Sabun Sörfü** | Sabun izi | Aynı | ✓ | — | `SlipTrail` |
| **★ Hurda Kalkanı** | Lastik, kapı, tampon, kaput | Teker, kalkan, miğfer, fıçı kapağı | ✓ | Yapıldı; parça artışı #93'e bağlı | `ScrapOrbit`, `FX_MedScrap*` |
| **★ Geğirme** | Gaz patlaması | Aynı | ✓ | — | `DigestGas` |
| **Karakterler** (Topik, Mıknato, Fişek, Dalcık, Cano) | Blob'lar | Aynı | ✓ | Fişek'in fitilli bombası ortaçağa da uyuyor; Mıknato'nun mıknatısı hafif anakronik, sorun değil | `BlobVisual_*` |
| **Bekçi** | Güvenlik görevlisi | Milis | ✓ (model) / ✗ (bant) | Bant: "MİLİSLER GELDİ!" | `EventBanner.cs:170` |
| **Polis** | Polis | Muhafız | ✓ | — | `EnemyData_MedTownGuard` |
| **Elit** | Lazer + 3'lü mermi | Okçu, **kırmızı lazer + küre mermi** | ✗ | Yay germe + kesik nişan çizgisi, ok mermisi | `EnemyData_MedArcher` (`_aimLineMaterial`, `_projectilePrefab`) |
| **Çevik kuvvet** | Kalkanlı polis | Kalkanlı şövalye + intro bandı | ✓ | Yürüme ve kalkan indirme rig'i yok (bulgu 1) | `Enemy_MedShieldKnight` |
| **Motorlu** | Motosiklet | Atlı şövalye + intro bandı | ⚠ | At bacakları hareket etmeli | `Enemy_MedMountedKnight` |
| **Robot köpek** | Gümüş robot | Av köpeği, **gümüş kırıntı** | ⚠ | Kahve/bej kırıntı | `EnemyData_MedHound._crumbColor*` |
| **Ölüm kırıntıları** | Polis mavisi | Milis/muhafız/okçu da polis mavisi | ✗ | Model paletinden renk | `EnemyData_Med*._crumbColorA/B` |
| **Yürüyüş** | `LimbWalk` parçaları | Ortaçağ düşmanlarında parça yok | ✗ | Kurulum zincirine `EnemyWalkSetup.Setup("Enemy_Med")` | `EnemyWalkSetup.cs:37-40` |
| **1./2. miniboss** | Tank + lazer + top mermisi | Mancınık / kuşatma kulesi + taş gülle, **lazer** | ⚠ | Mermi #87. Lazer yerine yerde hedef izi / kesik yay | `EnemyData_MedCatapult/SiegeTower` |
| **Final boss** | Helikopter, roket, projektör | Ejderha, kanat, ateş topu, kırmızı daire | ✓ | Yapıldı (#91) | `SkinDragon`, `BuildFireAttack` |
| **Boss bantları / HUD adları** | "… GELDİ!" | MANCINIK / KUŞATMA KULESİ / EJDERHA | ✓ | — | `_hudName` |
| **Köylüler** | Yaya | Köylüler, **kayarak** | ⚠ | Yürüyüş parçaları | `PedestrianData_Med*._rigs` |
| **Yaya tekmesi** | Tekme + yıldızlar | Aynı | ✓ | — | `PedestrianController` |
| **Haber bandı** | HABER | TELLAL, ortaçağ manşetleri | ✓ | Yapıldı (#92) | `Med_NewsHeadlines.asset` |
| **Görev metni** | "Polis/Bekçi indir" | Aynı | ✗ | "Muhafız/Milis indir" | `MissionSystem.cs:197` |
| **Oyun sonu** | "Polis seni yakaladı" / "Helikopteri yuttun, şehirde kırıntı kalmadı" | Aynı | ✗ | "Muhafızlar seni yakaladı" / "Ejderhayı yuttun, krallıkta kırıntı kalmadı" | `GameOverScreen.cs:77` |
| **Kuşatma bandı** | KUŞATILDIN! | Aynı | ✓ | — | `EventBanner` |
| **Dönüşüm** | Dönme dolap | Yel değirmeni kodda var, **tetiklenmiyor** | ✗ | `mill_*` adını tanı; rozet başlığı | `BlobConsumption.cs:216`, `AchievementTracker.cs:243` |
| **Kart/Rehber metinleri** | "araba", "polis", "Lamba Direği" | Aynı | ⚠ | İki haritada tek metin kalsın (§5) | `SkillSetSetup.cs` |
| **Rozetler** | Tank, helikopter, araba, robot köpek | Mekanik olarak açılıyor, metin şehirli | ⚠ | Dokunma (Game Center tek metin, puan dolu) | `Achievements.cs` |
| **Kilit koşulları** | "5 araba ye", "Bir tank yen", "10 polis yut" | Araba yok; tank = mancınık | ✗ / ⚠ | #93 | `PowerUps.cs:101` |
| **Ses** | Yağmur döngüsü | Güneşli haritada yağmur | ⚠ | Harita başına ambiyans (kuş, rüzgar, uzak çan) | `AudioManager`, #77 |
| **Coin, kalp, sandık, yerdeki yiyecek** | — | Altın, kalp, sandık, ortaçağ yiyecekleri | ✓ | — | — |
| **Mini harita, kapı oku** | — | Crownreach'e özel | ✓ | — | `GateGuide` |

**Mekanik bağımlılıklar** (Crownreach'te hiç tetiklenmeyenler):
- Geri Dönüşüm kilidi, Hurdacı ve Hurda Kalkanı parça artışı, "Trafik Rahatladı" rozeti: #93.
- Yel değirmeni dönüşümü ve Çark-ı Felek rozeti: yeni bulgu (bulgu 2).
- Bunların dışında görev ve rozet mantığı veri bayraklarıyla çalışıyor (`IsSwarm`, `FrontShieldHalfAngle`, `DashRange`, `PreventConsumption`), yani ortaçağ düşmanlarında doğru tetikleniyorlar.

---

## 4. Önceliklendirilmiş iş listesi

✅ = yapıldı (parantezde commit), ◐ = kısmen; §1–3 rapor günündeki durumu anlatır.

### Yüksek
1. ✅ (cbb58e16) **Crownreach: ortaçağ düşmanları ve köylüler yürümüyor (rig kurulumu siliniyor)**
   - Ne: `MedievalSkinSetup.Apply` sonunda `EnemyWalkSetup.Setup("Enemy_Med")` ve `PedestrianRigSetup.Setup("Med")` otomatik çağrılsın. Sonra Play'de yürüyüş kontrol edilir.
   - Dosya/menü: `Editor/MedievalSkinSetup.cs`, `Editor/EnemyWalkSetup.cs`, `Editor/PedestrianRigSetup.cs`.
   - Blender gerekmez. Mobil etki şehirle aynı (sıfır ek).
2. ✅ (cbb58e16) **Crownreach: yel değirmeni dönüşümü tetiklenmiyor + Çark-ı Felek rozeti**
   - Ne: `mill_*` değirmeni dönüşüme bağlansın; rozet hem `BannerTitle` hem `WindmillTitle` ile açılsın. OYUN.md'deki "henüz yok" satırı güncellenir.
   - Dosya: `BlobConsumption.cs:216`, `AchievementTracker.cs:243`, gerekirse `CrownreachMapBuilder` (isim/etiket).
   - Blender gerekmez (`WindmillForm` hazır). Mobil etki yok.
3. ✅ (cbb58e16) **Crownreach: arayüz metinleri haritaya göre**
   - Ne: bekçi bandı, görevdeki düşman adı, oyun sonu alt yazıları. Metinler `CastleMap`'e ya da bir asset'e taşınır.
   - Dosya: `EventBanner.cs:170`, `MissionSystem.cs:197`, `GameOverScreen.cs:77`.
   - Blender gerekmez. Mobil etki yok (metin değer değişince güncelleniyor).
4. ✅ (cbb58e16) **#89 alt maddeleri: Hız görseli + Havai Fişek mermisi/Bayram Gecesi**
   - Ne: kaykay → kızak (Sv.1–4), roket → barut fıçısı (Sv.5); havai fişek roketi → renkli arbalet oku; misket → küçük ateşli ok. `MapTheme` "Med önekli Resources varyantı" yükleyecek şekilde genelleşir.
   - Dosya: `SpeedVisual`, `FireworkProjectile`, `MapTheme.cs`, `tools/medieval/kit_*.py`.
   - **Blender gerekir.** Mobil etki sıfır (run başında mesh değişimi, havuz aynı).
5. ✅ (cbb58e16) **Crownreach: okçu nişanı ve mermisi**
   - Ne: kırmızı lazer → kesik/soluk ok yolu çizgisi materyali; küre mermi → ok mesh'i (`EnemyBullet` kopyası `MedArrowBullet`). #87 sadece miniboss mermilerini kapsıyor, bu ayrı iş.
   - Dosya: `MedievalSkinSetup` (`EnemyData_MedArcher`).
   - **Blender gerekir** (ok). Mobil etki yok.

### Orta
6. ✅ (8cb6357d) **#89 alt maddeleri: Zırh kalkanları, Yer Sarsıntısı halkası**
   - Ne: tahta → umbolu → armalı → altın kalkan; asfalt halkası → kaldırım taşı/toprak kesekleri.
   - Dosya: `ArmorShield`, `QuakeRingFx`, `Resources/FX/Shield|Quake`.
   - **Blender gerekir.** Mobil etki sıfır.
7. ✅ (8cb6357d) **Çöp Fırlatma Crownreach'te ortaçağ yiyeceklerini atsın**
   - Ne: `TrashWeapon.Setup`'a giden mesh listesi haritaya göre `LitterMed` mesh'leri olsun.
   - Dosya: `TrashThrowEffect`, `MapTheme`.
   - Blender gerekmez (mesh'ler var). Mobil etki yok.
8. ✅ (8cb6357d) **Ortaçağ düşman kırıntı renkleri**
   - Ne: `EnemyData_Med*._crumbColorA/B` model paletinden (milis kahve, muhafız kırmızı/gri, okçu yeşil, köpek kahve…); `SkinEnemy` yazar.
   - Blender gerekmez. Mobil etki yok.
9. ✅ (8cb6357d) **Mancınık ve kuşatma kulesinde lazer yerine ortaçağ telegraph'ı**
   - Ne: `_aimLineMaterial` → kesik yay çizgisi ya da yerde hedef işareti. Mermi modelleri #87'de.
   - Blender gerekmez (materyal). Mobil etki yok.
10. ◐ **#86 devamı: liman, lonca, tarla, kasaba, kale süslemesi** (liman ve tarla yapıldı; lonca, kasaba, kale #86'da)
    - Ne: §2.1'deki tablo. Yenmeyen süsler detay mesh'ine pişirilir; yenebilirler `MakeSmallProp` ile, bölge başına en fazla ~+40.
    - Dosya: `Crownreach-Detayli.html` → `extract_atlas.cjs` → `build_atlas.py` → `Crownreach Haritasını Kur`.
    - **Blender gerekir** (yeni kit parçaları). Mobil etki: yenmeyenler sıfır, yenebilirler düşük.
11. ✅ (9397c0f2) **Çimen yüzeyinde ton/çiçek varyasyonu**
    - Ne: `GroundSplat` çim dokusunda ya da kontrol haritasında yonca/çiçek lekeleri ve koyu çim yamaları.
    - Dosya: `build_ground_textures.py`, `Mat_CrownreachGround`.
    - Blender gerekmez. Mobil etki sıfır (aynı doku) ya da +1 doku okuması.
12. **Atlı şövalye ve kurt bacak animasyonu** (#96)
    - Ne: 4 bacaklı `LimbWalk` varyantı; Blender'da bacaklar ayrı parça çıkar.
    - Dosya: `EnemyWalkSetup`, `kit_*.py`.
    - **Blender gerekir.** Mobil etki şehir polisiyle aynı.

### Düşük
13. ✅ (d20d2573) **Su renklerini birleştir:** hendek ve liman havuzu materyali deniz paletine yaklaştırılır (ya da deniz açılır). Blender gerekmez. Mobil etki yok.
14. ✅ (d20d2573) **Garnizondaki statik kuşatma aracı boss'la karışmasın:** rengi ve silüeti farklılaşsın (açık ahşap, örtü) ya da yerine kırık/sökülmüş bir mancınık. Blender: küçük iş.
15. ✅ (d20d2573) **Liman ve lonca için "geri dön" sebebi:** limanda deniz feneri dışında Large/Giant bir ödül obje ya da yoğun Small yiyecek kümesi. Düzen değişmez, sadece içerik.
16. **Harita başına ambiyans sesi:** #77'de.
17. **`Yenebilir Boyut Raporu`'nu Crownreach'te çalıştırıp tier sapmalarını listele** (ölçüm işi, #97).

---

## 5. Kurulun anlaşamadığı noktalar

1. **Skill ve evrim adları haritaya göre değişsin mi?** (Lamba Direği → Meşale, Havai Fişek → Arbalet)
   - Tema sorumlusu **evet** diyor: görsel meşaleyken bantta LAMBA DİREĞİ yazması uyumsuz.
   - Tasarımcı ve oyuncu **hayır** diyor: kart, Rehber, kilit koşulları ve rozetler tek isimle öğreniliyor. Fişek karakterinin adı da Havai Fişek'e bağlı. İki isim öğrenme yükü getirir.
   - Ara çözüm: adlar aynı kalır, görsel değişir; sadece evrim anı bandı haritaya göre ad gösterebilir.
2. **Kaykay ve popodaki roket değişsin mi?**
   - Sanat ve tema **değişsin** diyor: blob'un üstündeki en büyük anakronizm bu.
   - Oyuncu bunu **sevimli bir şaka** olarak görüyor; kaykay oyunun kimliğinin parçası, iki haritada tanınır kalsın.
   - Teknik açıdan iki yolun maliyeti aynı. Karar Serra'nın.
3. **Kale arenası doldurulsun mu?**
   - Sanat **evet** diyor: kum oval boş ve "yerleştirilmiş" duruyor.
   - Tasarım ve oyuncu **hayır** diyor: ejderhanın kırmızı dairelerinden kaçış alanı. Arenadaki yenebilir objeler final büyümesini de bozabilir.
   - Ara çözüm: süsleme arenanın dışına (pavyon, raf, sancak), arenanın içine sadece zemin detayı (kum deseni, at izi).
4. **Ana caddeye obje konsun mu?**
   - Sanat **evet** diyor: uzun boş taş şerit tekrarlı.
   - Tasarım **hayır** diyor: sürüden kaçış koridoru.
   - Teknik: katı obje NavMesh'i ve steering'i etkiler.
   - Ara çözüm: sadece kenarlara, Tiny/Little ve yenebilir objeler.
5. **Rozet metinleri** ("Polis Tankı", "Helikopter"):
   - Tema, ortaçağa ayrı rozet istiyor.
   - Teknik açıdan Game Center'da yayınlanmış id silinemez, metin tek ve 1.000 puan dolu.
   - Kurulun çoğunluğu dokunmamaktan yana.
