# Left No Crumbs — Oyunun Güncel Hali

> **Bu dosya oyunun şu anki halini anlatır, geçmişini değil.** Bir şey değişince eski hali silinir, yenisi yazılır (üstü çizili satır, "eskiden şöyleydi" notu yok — geçmiş git commit'lerinde).
> **Bekleyen işler GitHub issue'larında.** Bir iş bitince issue kapanır, sonucu buraya işlenir.
> **Skill, karakter ve boss sayıları `SKILLS.md`'de.** 3B asset üretim kuralları `ASSET_RULES.md`'de, pazarlama planı `DISCOVERY_STRATEGY.md`'de.
> Denge değerleri ScriptableObject'lerde ve sahnede yaşar; buradaki sayılar oradan okunmuştur (4 Kasım 2026).

---

## 1. Künye

| | |
|---|---|
| **Ad** | **Left No Crumbs** ("ate and left no crumbs" deyiminden). Telefonda görünen ad "No Crumbs". Kodda iç çalışma adı Blob.io / `BlobSurvivor` |
| **Stüdyo** | Zorse Studio — Serra (Dev/Design), Bahar (Dev/Design), Hüma (Art/UI-UX) |
| **Tür** | Roguelite / bullet-heaven / survival; "yiyerek büyü" |
| **Platform** | iOS (TestFlight'ta, sürüm 0.1.x — canlıya çıkana kadar 0, son hane = build no). Android sonra; PC/Steam port post-launch |
| **Motor** | Unity 6, URP, New Input System, AI Navigation |
| **Run süresi** | Zaman sınırı yok; hedef ~25 dk. Final boss 10. seviyede (en geç 21. dk) gelir, ne zaman yutulursa run o zaman biter |
| **İş modeli** | F2P + kozmetik IAP + rewarded reklam, **sıfır pay-to-win** (henüz kodda yok) |
| **Referanslar** | Vampire Survivors · Katamari Damacy · Hole.io · Brotato |

**Pitch:** Bir blob'u kontrol et, kendinden küçük her şeyi yutarak büyü — seni avlayan polis sonunda senin yemeğin olsun. Saldırı tuşu yok; tek input hareket.

**Oyunun kalbi — statü tersine dönüşü:** küçükken polisten kaçarsın, büyüyünce aynı polisi yutarsın; sonunda seni gökten avlayan helikoptere uzanacak kadar büyüyüp onu da yutarsın.

---

## 2. İlkeler (taviz verilmez)

1. **Yeme birincil, silah destek.** Silahlar henüz yutamadığını öldürmek ve boss'ları indirmek içindir.
2. **Akıcı büyüme.** Tier atlamak "tak" diye sıçramaz; blob sürekli büyür, kamera büyümeden yavaş uzaklaşır (blob ekranda büyür).
3. **Büyüdükçe yavaşla.** Güç ≠ rahatlık. Ayarlanır, kaldırılmaz.
4. **Tek input.** İkinci tuş isteyen fikir varsayılan olarak reddedilir.
5. **Ölüm = ilerleme.** Ölünce run'da toplanan coin'in %50'si kasaya (kalıcı coin) girer.
6. **Sıfır pay-to-win.**
7. **Frame rate > içerik.** Mobilde 30 FPS kaosun zirvesinde de korunur.
8. **Çocuk yaya yok.** Yiyerek büyüme oyununda çocuk yutmak etik ve mağaza riski; eklenmez.

---

## 3. Run Akışı

0. **Açılış (sadece uygulama ilk açılırken):** Zorse Studio giriş videosu oynar (3 sn, dikey, sesli; koyu gri zemin ekranın kalanını doldurur), bitince söner (`StudioSplash`, video `Resources/UI/zorse-intro.mp4`). Video açılamazsa eski hâl: siyahta logo (`Resources/UI/zorse-logo.png`).
1. **Ana menü** (§10 Menü): ana ekranda seçili karakter, harita ve OYNA; altta sekmeler (OYNA / KARAKTER / MARKET / ROZET / REHBER). Duraklatma ve oyun sonundaki "Ana Menü" de ana ekrana döner (run sıfırlanır).
2. OYNA seçili karakterle (son seçim cihazda saklanır) run'ı başlatır.
3. Şehirde başlarsın; yerdeki çöpleri, sokak eşyalarını, yayaları yiyerek büyürsün. Senden büyük şeyler seni durdurur (katı), hazard'lar hasar verir.
4. Kütle = XP; yenen her şeyin kütlesi genel büyüme hızıyla (×0.35, `BlobGrowth._globalGainScale`) çarpılır. Silahla öldürülen düşman sadece XP verir, kütle vermez (büyüme yemeğe bağlı): robot köpek 0,5, bekçi 0,5, polis 2, motorlu 2, çevik kuvvet 3, elit 7, 1. tank 80, 2. tank 130 (`EnemyData._killXp`). Level atlayınca oyun durur, **3 karttan 1** seçilir. Aynı skill tekrar seçilirse seviye atlar (en fazla 5).
5. Polisler gelir, zamanla ve büyüdükçe baskı artar; boss'lar belirli **seviyelerde** gelir (takılan oyuncuya en geç belirli bir dakikada).
6. Run iki şekilde biter:
   - **Ölüm** → "Game Over!" ekranı, coin'in %50'si kasaya.
   - **Final boss (helikopter) yutulursa** → "KAZANDIN!" ekranı, coin'in %100'ü kasaya.
7. Kasadaki coin Market'te kalıcı statlara ve karakterlere harcanır.

### Zaman çizelgesi

| Zaman | Olay |
|---|---|
| 0–20 sn | Sadece yenebilir objeler, yayalar, arabalar |
| 20. sn | **Bekçiler** gelmeye başlar (zayıf, copsuz; Little'da yenir). Bant: **BEKÇİLER GELDİ!** |
| 1. dk | Robot köpek sürüleri |
| 2. dk → 10. dk | Bekçinin yerini giderek polis alır: 2. dk'da hep bekçi, 3. dk'da ~%12 polis, 6. dk'da yarı yarıya, 10. dk'dan sonra hep polis (`EnemyData_Guard._replacedBy` + `_replaceStart/End`). Toplam düşman tavanı seviyeyle artmaya devam eder |
| 1,5. dk | İlk anlık görev, sonra her görev bittikten 60 sn sonra yenisi (aşağıda) |
| Blob **Medium** olunca (en geç 4. dk) | Elit polisler |
| 2,5. dk (seviye 3+) | İlk kuşatma, sonra ~110 sn'de bir (§6) |
| 5. dk'dan sonra her dakika | Sürü düşmanlarının canı +%8 (10. dk'da ×1,4, 20. dk'da ×2,2; boss'lar hariç; `WaveController._healthPerMinute`, `_healthStartMinute`) |
| 5. dk | Düşman hasarı ×1.2 · **Çevik kuvvet** gelmeye başlar (`Wave_Riot`) |
| 7. dk | **Motorlu polis** gelmeye başlar (`Wave_Motor`) |
| 10. dk | Düşman spawn'ı ×2 hızlı (tavan aynı) |
| 15. dk | Düşman hızı ×1.15 |
| 20. dk | Düşman hasarı ×3 |

Boss'lar seviyeye bağlı ama süre penceresi içinde: seviyeye erken ulaşılsa da en erken süreden önce gelmez, ulaşılamasa da en geç sürede gelir (`BossStage.EarliestTime` / `LatestTime`):

| Boss | Seviye | En erken | En geç |
|---|---|---|---|
| 1. Miniboss (polis tankı) | **5** (~310 kütle, Medium) | 6. dk | 9. dk |
| 2. Miniboss (güçlü tank) | **8** (~1030 kütle, Large) | 11. dk | 15. dk |
| **Final boss: polis helikopteri** | **10** (~2100 kütle, Dev) | 17. dk | 21. dk |

**Boss canı oyuncu seviyesiyle (VS gibi):** boss geldiğinde blob gerekli seviyenin üstündeyse her fazla seviye için +%15 can (1. tank seviye 7'de gelirse ×1,3); Lanet de çarpar (`BossSpawner.BossHealthPerExtraLevel`). Güçlü gelen oyuncuya boss erimesin.

Boss'lar sırayla ve tek tek gelir: biri yaşıyorsa sonraki onun ölmesini bekler; final boss beklemez (miniboss sahnedeyse çekilir). Kart ekranı açıkken boss çıkmaz. Seviye birden ikisini aşarsa sadece sonraki çıkar. Değerler `BossData_Miniboss.asset` → `RequiredLevel` / `LatestTime`.

### Kombo yazısı

0,75 sn içinde art arda gelen öldürmeler (silahla ya da yutarak, boss dahil) zincir sayılır (`UI/ComboPopup`). 3'ten itibaren blob'un üstünde eğik, zıplayan yazı: **ÜÇLÜ / DÖRTLÜ / … / DOKUZLU KOMBO!**, 10'dan sonra **x12 KOMBO!**. Renk sayıyla ısınır: sarı (3–4) → turuncu (5–9) → kırmızı + "MUHTEŞEM!" (10–24) → mor + "DURDURULAMAZ!" (25+), 50+ "EFSANE!". Tek savuruşta 2+ öldürme daha sert zıplar. Titreşim sadece 3, 5 ve 10 eşiklerinde. Zincir bitince 0,55 sn durur, söner. Ödül yok, sadece his.

### Anlık görevler

Run içinde kısa hedef; ekranda hep en fazla bir görev (`MissionSystem`, sahne kurulumu yok, kendini kurar). Başlarken olay bandı (**GÖREV!** + görev), sonra slot şeridinin altında, sola yaslı yarı saydam koyu mor şerit: hardal **GÖREV** etiketi + `Polis indir 3/7 0:32` (sayaç hardal, süre soluk), altında ince ilerleme çizgisi (sayaçsız görevde kalan süre). Boss sahnedeyken ve kuşatmadan sonraki 20 sn içinde yeni görev gelmez (5 sn sonra tekrar dener). Aynı görev üst üste gelmez. Süre dolarsa ceza yok: satırda kısa "Süre doldu", görev kaybolur.

| Görev | Hedef | Süre | Ne zaman çıkar |
|---|---|---|---|
| Bekçi / Polis indir (silahla) | 5 + seviye / 2 | 45 sn | her zaman |
| Bir şeyler ye (düşman dahil her şey) | 15 + seviye × 2 | 45 sn | her zaman |
| Büyük lokma: blob'un bir altı tier'dan ya da daha büyük | 3 | 60 sn | Small+ |
| Hasar alma (kalkanın yuttuğu sayılmaz) | — | 30 sn | her zaman |
| Sandığı kap: 22–38 birim öteye sandık düşer, ekranda ok (sandık ekrandaysa üstünde, değilse kenarda). Ödülü sandığın kendisi (35 coin + ekstra kart), görev ayrıca vermez. Süre dolarsa sandık kaybolur | — | 30 sn | her zaman |

Bekçi, polis ve elit sayılır; robot köpek ve boss sayılmaz. Görev metni o anki çoğunluğa göre "bekçi" ya da "polis" der (Crownreach'te "milis" / "muhafız"). Düşman yutma görevi yok (silahla öldürme görevine karıştığı için) (sıradan düşmanların yarıdan azı polisken bekçi, ~6. dk'ya kadar; `EnemySpawner.PoliceShare`). **Ödül:** `15 + dakika × 3` coin (kasaya giden coin gibi Market coin bonusu da işler) + bir bonus: %25 ekstra kart (sandıktaki gibi), yoksa can %90'ın altındaysa yarı yarıya can +%30 ya da kalkan +25, can doluysa kalkan +25. Bant: **GÖREV TAMAM!** + ödül.
- **Geçici kalkan** (görev ödülü, Geri Dönüşüm'ün can taşması): yenilenmez, hasarı candan önce yer. HUD'da can barının sağ ucunda can ölçeğinde açık mavi uzantı; azaldıkça kısalır.

---

## 4. Büyüme, Tier ve Yeme

- **Ölçek:** `0.5 × (1 + kütle × 0.1) ^ 0.45` = blob'un çapı (birim). Yeme anında kısa şişme (punch): yenen şey 1 tier altındaysa tam (%15), 2 tier altındaysa hafif (%4), 3+ tier altındaysa yok. Polis/boss yutunca hep tam.
- **Hız:** `1 / sıra ^ 0.24` (sıra: Tiny 1, Little 1.5, Small 2 … Dev 6; `TierLayers.SlowdownRank`) × karakter/skill/meta çarpanları.
- **XP eşiği:** `20 + seviye × 15 + seviye² × 2 + max(0, seviye − 4)² × 12` (geç oyunda bina yerken seviye yağmuru olmasın diye karesel; son terim ilk 5 seviyeye dokunmadan ileriki seviyelerin aralığını açar; `BlobGrowth._xpQuadraticPerLevel`, `_xpLateStartLevel`, `_xpLateQuadratic`).

| Tier | Kütle | Blob çapı | Ne yer |
|---|---|---|---|
| 1 Tiny | 0 | 0.5 | Çöp, hidrant, çöp kutusu |
| 2 Little | 15 | 0.76 | Zayıf yayalar (erkek, kadın), bank, çalı |
| 3 Small | 50 | 1.1 | İri yaya, telefon kulübesi, benzin pompası, seyyar arabalar, trafik ışığı |
| 4 Medium | 200 | 2.0 | **Normal polis**, ağaçlar, park etmiş ve hareketli arabalar, dondurma kamyoneti, kamyon, minibüs, lamba, kaydırak, pota |
| 5 Large | 650 | 3.3 | Otobüs, fıskiye, berber, benzinlik, atlıkarınca, dönme dolap |
| 6 Giant | 1100 | 4.1 | **Elit polis**, kafe, kitapçı, fırın, pizzacı, mavi/pembe/tuğla apartman |
| 7 Dev (kodda `Colossal`) | 1650 | 5.0 | Cumbalı/adaçayı apartman, karakol, lokanta, hastane, sinema, büyük otel |

- **Tier boydan gelir** (`Editor/TierRules.cs`): obje, blob o tier'a yeni girdiğindeki çapından en fazla %5 büyükse o tier'da yenir. Boy = kenarların geometrik ortalaması; uzun ince objelerde en uzun kenarın yarısı daha büyükse o. Şehir kurulumu bunu otomatik uygular; elle ayar için `Tools → Blob.io → Tier'ları Boya Göre Kur`. Polis ve elit istisna: tier'ları tasarım gereği `EnemyData`'da. Elle istisnalar `TierRules.TierShift`'te (oyun hissi): sokak lambası (`P_Lamp2`) bir tier aşağı (Small), telefon kulübesi bir tier yukarı (Medium).
- **Şehir objesi kütlesi tier'a göre:** 2 / 3 / 4 / 10 / 25 / 50 / 80. Hareketli araba 15 (otobüs 25), yaya 1 (iri 3), yerdeki yiyecek 1–3. Polis ağırdır, yenebildiği tier kadar: bekçi 3, köpek 2, polis 10, motorlu 15, çevik kuvvet 20, elit 50.
- **Yerdeki yiyecek tier'a göre seyrelir:** tavan 80 × (Tiny 1 · Little 0.85 · Small 0.7 · Medium 0.5 · Large 0.35 · Giant 0.25 · Dev 0.15) — büyüyünce yenen şey zaten büyük (`ConsumableSpawner._tierDensity`). Tier düşerse/restart'ta tekrar dolar.
- **Yeme temasla olur.** Tier'ın yetmediği obje katıdır (çarparsın, içinden geçemezsin); yetince içinden geçip yersin. Katı kısım yerdeki ayak izidir (direk, gövde); havada büyük çıkıntısı olan eşyalarda (pota panosu, ağaç tacı, lamba kolu, durak/benzinlik tentesi) görünür boy kadar bir **yeme alanı** da var: yiyebilecek boydaysan çıkıntıya değince yenir, küçükken altından geçersin.
- **Önle yenir.** Blob'un yüzü gidiş yönüne bakar; arkadaki 120°'lik dilim (popo) yemez. Arkadan değen yenebilir obje içinden geçer, yüz ona dönünce yenir; arkadan çarpan araba yenmez ve hasar da vermez. İstisnalar: vakumla çekilenler, Kara Delik, boss'lar (`BlobConsumption.RearAngle`).
- **Polis yutulurken ısırır:** tier tam yetiyorsa 5, bir tier üstündeysen 2.5, daha büyüksen 0 hasar (robot köpek 2 / 1 / 0). Kırmızı parlama + kamera sarsıntısı + titreşim.
- **Düşmanlar kaçmaz:** blob onları yiyebilecek boyda olsa da saldırmaya devam eder.
- **Yaya tekmesi:** yiyemediğin (senden büyük) yayaya çarparsan seni tekmeler: seke seke yuvarlanarak savrulursun, tepende sersemleme yıldızları, kısa ağır çekim + kamera yakınlaşması. Can gitmez. Ayrıntı `SKILLS.md` §2.
- **Hazard'lar** (ör. araba çarpması) yiyemeyeceğin boydayken hasar verir.
- Final boss istisnadır: tier değil **fiziksel uzanma** gerekir (bkz. §6).

---

### Özel dönüşüm: Dönme Dolap

Haritadaki tek dönme dolabı (`P_FerrisWheel`, Large) yiyince **20 sn dönme dolabı "giyersin"** (`FerrisWheelForm`; Mario Odyssey yakalaması gibi karakter görünür kalır):
- **Yakalama anı (~1 sn, oyun donar):** blob zıplayıp çarkın göbeğine yerleşir, çark etrafında esneyerek açılır ve hızla bir tur döner; parıltı, titreşim, **DÖNME DOLAP! · Ez geç!** bandı.
- **Çark:** ayaksız çark (`X_FerrisWheelRoll`), blob çapının 1,7 katı; blob göbekte dik durur, gözleriyle gidiş yönüne bakar, çark etrafında tekerlek gibi yuvarlanır, arkasında toz. Hız ×1,6, kamera biraz uzaklaşır. Üstünden geçtiği polis/köpek/elit anında ezilip yutulur (kütle verir, yeme görevine sayılır, ısırık hasarı yok; tier'ı bir üstü aşan düşman yine ölür ama yutulmaz), yerdeki boss saniyede 200 hasar alır, bir üst tier'a kadar her şeyi yer (binalar dahil). Hasar alır.
- **Bitiş:** son 3 sn çark yanıp söner; sonra çark dönerek küçülüp kaybolur, blob yere iner. Run başında/ölümde hemen biter.
- Görsel: `Tools → Blob.io → Dönme Dolap Formunu Kur` → `Resources/Transformations/FerrisWheelForm`. Test: Editor'da **T**.

## 5. Skill'ler ve Karakterler

Ayrıntı ve tüm sayılar **`SKILLS.md`**'de. Özet:

- **18 skill, 5 kategori:** Sindirim ve Büyüme (Sindirim, Vakum, Geri Dönüşüm, Hızlı Metabolizma) · Hareket (Hız, Kaygan Zemin) · Saldırı (Sopa, Havai Fişek, Nal Bumerangı, Çöp Fırlatma, Yer Sarsıntısı, Sindirim Gazı, Tetikçi) · Savunma (Zırh, Can Artışı, Rejenerasyon, Yara Öfkesi) · Nadir (Bölünme). Yer Sarsıntısı deneme aşamasında.
- **Slot:** en fazla **3 aktif + 3 pasif**; bir tür dolunca o türden yeni skill gelmez. Nadir ve evrim kartları slot harcamaz. Her skill **en fazla 5 seviye**; ⭐ seviyeler yeni yetenek açar. Garanti kart yok. Kart kalmazsa level atlamak canın %30'unu doldurur.
- **6 evrim** (aktif max + eş en az Sv.1 olunca **kendiliğinden** gelir, ~1.8 sn evrim anıyla: ağır çekim, evrim renginde halka blob'a çöker, patlama, ★ yazı; eş kartta altın ★ ipucu): Vakum + Sindirim → **Kara Delik** (evrim anı: ağır çekim, kasırga blob'a çöker, indigo şok dalgası; sonra siyah olay ufku), Sopa + Yara Öfkesi → **Lamba Direği** (sokak lambası, tam tur, öldürdüğünü yutar: en ağır 3'ü ağza uçar, kalanı kırıntı), Havai Fişek + Tetikçi → **Bayram Gecesi** (roket isabette 3 misket rokete bölünüp yakındaki düşmanlara saçılır), Kaygan Zemin + Hız → **Sabun Sörfü** (eski izde hızlanır, izdeki düşman kayıp savrulur), Geri Dönüşüm + Zırh → **Hurda Kalkanı** (dönen hurda parçaları vurur, darbe yutar), Sindirim Gazı + Hızlı Metabolizma → **Geğirme** (6 sn'de bir gaz patlaması). Ayrıntı `SKILLS.md` §3.
- Max seviyedeki skill havuzdan çıkar; birden çok level aynı anda atlanırsa kartlar sırayla gelir; run bittiyse kart açılmaz.
- **5 karakter**, hepsi top formunda, silahlar otomatik. **Her karakterin kendi silahı** (silah skill'inin seviyesiyle başlar, aktif slot kaplar): Topik ve Dalcık dal (Sopa), Mıknato Nal Bumerangı, Fişek Havai Fişek, Cano Çöp Fırlatma. Dalı olmayan karaktere Sopa kartı YENİ silah olarak gelir. Topik, Mıknato, Fişek ve Cano ayrıca bir avantaj skill'iyle başlar. Ayrıntı `SKILLS.md` §4:
  - **Topik** — silah dal (**Sopa Sv.1**), avantaj: run'a **Hız Sv.2** ile başlar (kaykay baştan var). Baştan açık. Hızlı giderken arkasında hafif rüzgar çizgileri (iki yandan ve tepeden üç ince beyaz iz; `CharacterData._speedTrail`, `SpeedTrail`).
  - **Mıknato** — silah **Nal Bumerangı Sv.1**, avantaj: **Vakum Sv.2** ile başlar. Market'te 500 coin.
  - **Fişek** — siyah korsan (kırmızı göz bandı); silah **Havai Fişek Sv.2**, dal yok, ayrıca **Tetikçi Sv.1** ile başlar; atar baştan omzunda (`CharacterData._startingWeapon`; favori skili de Havai Fişek). Market'te 1.000 coin.
  - **Dalcık** — fıstık yeşili; silah **Sopa Sv.2** (dal) (15 hasar, menzil 2.5, 180° yay). Satılmaz: **5 run bitirince** açılır (ölüm de sayılır). Oyuncuya "oynamaya devam et" hedefi; Market'te ilerlemesi görünür.
  - **Cano** — ahududu kırmızısı, tepede kalp; silah **Çöp Fırlatma Sv.1**, avantaj: run'a **Geri Dönüşüm Sv.2** ile başlar (yediği her cansız nesne +2 can). Market'te 1.500 coin.
- Kilit koşulu `CharacterData`'da: `_marketPrice` (> 0 = Market'te satılır), `_requiredCompletedRuns`, `_saveId` (kayıtta satın alım kimliği).
- **Silahlar:** **sopa** (ağaç dalı = Sopa skill'i, `StickWeapon`): saniyede bir, yüzün baktığı yöne 120°'lik yayla kısa menzilde (gövde yüzeyinden 2, Sopa skill'iyle 3'e kadar) yaydaki herkese vurur, beyaz hilal izi bırakır. Sopa skill'i: Sv.2 yay 180°, Sv.3 arkaya da, Sv.4 hızlı, Sv.5 tam tur. **Havai Fişek** (kart) uzun menzilli (gövde yüzeyinden 8), yavaş (2 sn'de 1), tek hedefe ağır; **her yöne** ateş eder (kurma/nişan yok), önce boss'a sonra elite. **Nal Bumerangı** gidip dönen, delip geçen nal; **Çöp Fırlatma** yediği eşyaları cephane yapıp yay çizerek atar (alan hasarı).
- Silah havadaki hedefe (helikopter) otomatik yukarı nişan alır; menzil yatay ölçülür.
- **Havai Fişek roketi** model + renkli iz (`X_Firework`, `zorse-blender/build_bullets.py`). Blob büyüdükçe roket de büyür (Tiny 1× → Dev ~3×, kamera uzaklaştığı için).
- **Görünür silah** (Sopa skill'iyle form değiştirir; ayrıntı `SKILLS.md`): Sopa'sı olan karakterde ağaç dalı, sadece vururken görünür, yay boyunca savrulur (G_Stick_*). **Havai Fişek atarı** sol omuzda, ana silahın üstünde (sol = saldırı, sağ = kalkan); renkli roketler, isabette renkli kıvılcım.

---

## 6. Düşmanlar ve Boss'lar

Sayılar **`SKILLS.md` Bölüm 5**'te.

| Düşman | Nasıl davranır | Nasıl ölür |
|---|---|---|
| **Robot köpek** (sürü, erken) | 3'lü sürüyle gelir (1. dk'dan), hızlı (3.4; blob'dan yavaş), az canlı (10: ilk sopa vuruşunda ölür), temasta 4 hasar. Açık metalik gri dört bacaklı devriye robotu: polisin mavisinden ve koyu asfalttan ayrılsın diye paletin köpeğe özel kopyası (`RobotDogPalette`, maviler griye; `Tools → Blob.io → Robot Köpek Rengini Uygula`). Model `H_RobotDog` ← `build_robodog.py`; kurulum `Tools → Blob.io → Robot Köpeği Kur`. Görme mesafesi 40: doğduğu andan sana koşar (polis 15). Polis tavanına sayılmaz, kendi tavanı var | Silah ya da **Little**'dan itibaren yutma. %25 olasılıkla 4 coin |
| **Bekçi** (20. sn'den, ilk dakikaların düşmanı) | Copsuz güvenlik görevlisi, yumrukla durdurmaya çalışır. Yavaş (2.0), az canlı (10: temel sopayla tek vuruş), temasta 3 hasar, yutulurken ısırır (Little 3, Small 2, Medium+ 0). Oyuncu ilk dakikada "polisi alt etme"yi tatsın diye. Model `H_Guard` (Blender `build_guard.py`, şimdilik `tools/zorse-blender-pending/`): bej gömlek, sarı reflektörlü yelek, kahve kasket ve pantolon. Polis tavanına ve görevlerde "polis"e sayılır. Blob'u ilk görünce başının üstünde zıplayarak kırmızı **"!"** belirir (~1 sn; `AlertMark`, polislerde de) | Silah ya da **Little**'dan itibaren yutma. %25 olasılıkla 4 coin |
| **Polis** (sürü) | Koşar, temasta coplar (can 30: temel sopayla 3 vuruş; hasar 10). Binaların, eşyaların, arabaların etrafından dolanır; yiyebileceğin boyda olsan da kaçmaz | Silah ya da Medium'dan itibaren yutma |
| **Elit polis** | Durur, nişan lazeriyle takip eder, kilitleyip 3'lü mermi atar. Arada bina varsa ateş etmez | Silah ya da Giant'ta yutma. %35 olasılıkla sandık düşürür (`EnemyData._chestDropChance`) |
| **Çevik kuvvet** (5. dk'dan) | Yavaş (1.8), kalın (can 120, hasar 12). Önünde kalkan: blob önündeki 120°'lik yaydayken (`_frontShieldHalfAngle` 60) gelen hasarın %60'ı kesilir (önden etkin can ~300); yandan/arkadan tam hasar. Sersemleyince (Yer Sarsıntısı Sv.3+, Kaygan Zemin) kalkan iner: kolla birlikte omuzdan dışa açılıp sarkar (`ShieldLower`), sersemlik + 0,4 sn tam hasar alır. Yavaş döner (en fazla 70°/sn, `EnemyData._maxTurnSpeed`): blob etrafında hızlı dolanırsa arkası açılır. Model `H_RiotPolice`: antrasit zırh, beyaz kask + vizör, gövde boyunda açık mavi kalkan | Silah ya da **Large**'dan itibaren yutma. 3 coin |
| **Motorlu polis** (7. dk'dan) | Hızlı (2.6, can 70, hasar 14). 9 birim menzilde ve görüş açıkken durur, 0,6 sn blob'a döner (geri yaslanır), sonra kilitli yönde 8,5 hızla 0,9 sn düz dalar (`DashState`); dalışta bir kez temas hasarı, duvara çarpınca durur; 3 sn bekleme. Model `H_MotorPolice`: beyaz motosiklet (mavi şerit, kırmızı-mavi tepe lambası), mavi üniformalı, beyaz kasklı sürücü | Silah ya da **Large**'dan itibaren yutma. 3 coin |
| **Miniboss: Polis Tankı** (5. ve 8. seviye) | 2.5 kat büyük (model 3 kat: collider/yeme eşiği 2.5'te); nişan lazeri + kilit + tank topu. Üstünden geçtiği arabaları ve sokak eşyalarını ezer (eşya kendi renklerinde kırıntı + tozla dağılır, `CrushFx`), binaların etrafından dolanır. Uzaktaysa yetişmek için hızlanır | Sadece silahla, yutulamaz. Ölünce ~1.3 sn: beyaz parlama, titreme, patlama kırıntıları, yana yatıp yere gömülür |
| **Final Boss: Polis Helikopteri** (10. seviye) | Havada uçar, yukarıdan mini roket serisi atar (alevli, değince patlar: alan hasarı). Vurdukça kademe kademe alçalır (irtifa 8 → 7 → 6 → 5), yerde koyulaşan gölgesi ve dönen pervane gölgesi var. Gelince kamera uzaklaşıp ilk 3 sn ikinizi kadraja alır; sonra uzaklık kalır, kamera blob'u ortalar (boss ölünce normale döner; `CameraController._bossIntroDuration`) | **Silahla ölmez.** Blob'un tepesi helikoptere değdiği an yutulur, hangi irtifada olursa olsun (irtifa 5 ≈ 1340 kütle). **Yutulma sahnesi** (~4 sn, blob hasar almaz): yavaş çekimde helikopter dönerek küçülüp kıvılcım iziyle blob'a emilir, kamera yaklaşır, kocaman yutkunma + patlama + güçlü titreşim; zaman normale döner, ~1.3 sn sonra geğirme (şişme + ağızdan kırıntı bulutu), kısa bekleme; sonra KAZANDIN |

- **Dalgalar** (`WaveController._waves`, sırayla açılır): Guard (20. sn: bekçi 1) → Police (1. dk: bekçi 1, köpek 0.35) → PoliceElite (Medium ya da 4. dk: bekçi 0.85, elit 0.15, köpek 0.25) → Riot (5. dk: bekçi 0.7, elit 0.15, köpek 0.15, çevik kuvvet 0.12) → Motor (7. dk: bekçi 0.55, elit 0.15, köpek 0.1, çevik kuvvet 0.1, motorlu 0.4). Tablodaki "bekçi" spawn anında süreye göre polise döner (yukarıda, 3. → 12. dk). Yeni türler ve dalga tablosu `Tools → Blob.io → Yeni Polis Türlerini Kur` ile kurulur.
- **Eşzamanlı (seviyeye göre):** toplam düşman tavanı `8 + seviye × 2.2`, elit tavanı `2 + (seviye − 5) × 1.5` (en az 1). **Mutlak üst sınır: toplam 30, elit 8** — hiçbir çarpan aşamaz. **Tür tavanı:** çevik kuvvet ilk doğduğunda aynı anda en fazla **1**, her dakika +1, en fazla **5** (tank tipi az ve seyrek; Lanet artırmaz; `_maxAliveStart`, `_maxAliveRampSeconds`). Tavanı dolu tür çekilişe girmez, yerini dalganın diğer türleri doldurur (`EnemyData._maxAlive`, 0 = sınırsız). Robot köpekler bu sayıya dahil değil: ayrı tavan `8 + seviye × 1` (en fazla 18; `EnemySpawner._swarmCap*`). Spawn aralığı seviye başı %10 kısalır (seviye 10'da 2 kat sık). `EnemySpawner._policeCap*`, `_eliteCap*`, `_spawnSpeedupPerLevel`. 25 yaya.
- **Doğuş yeri — kaçış kapanır:** düşmanlar ekranın hemen dışında doğar (blob'dan en az 10 birim), blob hareket ediyorsa %65'i gidiş yönünün ±70°'lik konisinde (`EnemySpawner._aheadChance`, `_aheadSpread`). Kamerasız yedek: blob çevresinde rastgele.
- **Arkada kalan öne taşınır:** gidiş yönünün arkasında ve ekran dışında 3 sn kalan düşman (polis, elit, robot köpek) önündeki ekran kenarına ışınlanır ve 6 sn görüş menzilinden bağımsız kovalar (`_relocateAfter`, `_relocateAlert`). Tavan arkadan gelen kuyrukla dolup önü boş bırakmaz. 50 birimden uzaktaki yine havuza döner.
- **İlk görünüş bandı:** özel tür run'da ilk kez doğunca olay bandı nasıl yenileceğini söyler: çevik kuvvet **KALKANLI POLİS! · Önden vurma · arkasına geç!**, motorlu **MOTORLU POLİS! · Geri yaslanınca yana kaç!** (`EnemyData._introTitle/_introSub`, boş = bant yok; `GameEvents.OnEnemyIntro`).
- **Kuşatma:** 2,5. dk'dan sonra (en az seviye 3, boss yokken) ~110 sn'de bir sıradan polislerden ekran kenarında tam halka: `10 + seviye × 0.6` (en fazla 16). Hepsi 12 sn kovalar; ekranda **KUŞATILDIN! · Yararak çık!** bandı. Polis tavanını en fazla 8 aşabilir (`_encircle*`).
- **Kalabalık kafes olmaz:** düşmanlar (boss hariç) blob'la katı çarpışmaz. Blob içlerine girince yana itilirler, blob itilen düşman başına yavaşlar (`1/(1+0.15×n)`, en az %60 hız; dönme dolap formunda yavaşlamaz). Cana hasar alınca 0,35 sn dokunulmazlık ve blob yüzeyine 1,2 birim yakın düşmanlar 1,1 birim geri sekilir (`BlobHealth.PushEnemiesBack`). Tehlike hasardan gelir, sıkışmaktan değil.
- **Can barı:** polis ve elit vurulunca kafasının üstünde kırmızı can barı belirir (kameraya döner; hiç vurulmamış polisde görünmez). Boss'ların barı HUD'da.
- **Ödüller:** silahla öldürmek XP verir (yukarıda, §3); coin VS gibi her düşmandan değil: bekçi ve robot köpek %25 olasılıkla 4 coin, polis %40 olasılıkla 5 coin (ortalama eskisi gibi 1 / 1 / 2; `EnemyData._coinDropChance` + `_coinOverride`), çevik kuvvet / motorlu / elit / boss her zaman; elit %35 olasılıkla, boss'lar her zaman sandık (ekstra kart + coin; `EnemyData._chestDropChance`); boss'lar bonus coin. Kalp: polis %5, elit %100 (+20 can, max canı aşmaz). Can dolu olsa da değince alınır (boşa gider).
- Coin 20 sn sonra kaybolur (son 3 sn yanıp söner).

---

## 7. Şehrin Canlıları

- **Yayalar** (en fazla 25): Erkek (11 görünüm), Kadın (8), İri (işçi/kurye/taşıyıcı, 3 görünüm — yavaş, 3× kütle). Rastgele dolaşır, yiyebileceğin boydaysan kaçar, eşyalara ve arabalara çarpar. Yürüyüş: bütün görünümler parçalı: bacaklar karşılıklı, kollar karşı bacakla adım ritminde sallanır (gidilen yola bağlı, dururken düzleşir; `PedestrianRig`, `PedestrianData._stepRate/_legSwing/_armSwing`); kolu ayrılamayanlar (kutulu kurye, etekli/paltolu kadınlar) sadece bacakla yürür. Üstüne yukarı-aşağı süzülme. Parçalar `Tools → Blob.io → Yaya Yürüyüş Parçalarını Kur`. Vakumla çekilmez.
- **Arabalar** (en fazla 6): oyuncunun yakınındaki blokların etrafında sağ şeritte döner, uzaklaşınca havuza döner. Önlerinde araba, yaya ya da polis varsa durur. Medium'dan itibaren yenir (otobüs Large); küçükken çarpınca hasar verir. Yanından geçtiği küçük çöpleri iter.
- **Sokak eşyaları** (ağaç, lamba, bank, hidrant, çöp kutusu, trafik ışığı, seyyar arabalar; parkların ortasında ve lunaparkta park etmiş dondurma kamyoneti) ve **binalar** yenebilir; yenen her şey run sonunda geri gelir.
- Yenebilir küçük objeler (en fazla 80) oyuncunun çevresinde sürekli yenilenir.

---

## 8. Harita

- **Şehir haritası (GameScene, ana harita)**, 172×172 birim (11×11 blok). Blok 8×8 kaldırım adası, aralarda **7 birim** geniş yollar (polis sürüsünden kaçmak için; `CityExpansion.BlockPitch` 15 = 8 + 7, Blender `build_city2.py` PITCH ile aynı olmalı). Blok içleri `build_city2.py` mahalle yerleşiminden.
- Şehir bir ada: kenarlar boyunca mazgallı taş sur/rıhtım, köşelerde kuleler, dışı yavaşça kayan su (sadece görsel, yenmez). Sınırı görünmez duvar tutar.
- Bina adalarının zemini kare karo kaldırım (4×4 birimde tekrar eden doku).
- Binalar şehir kitinden (Blender, tek palet dokusu). Uzun binalar oynanış için kısaltılmış (en uzun kule ~6.4).
- Kameranın önüne giren bina saydamlaşır (alfa 0.22, `CityVisualFixes.GhostAlpha`; `BlobSurvivor/OcclusionGhost` önce derinlik yazar: sadece en öndeki yüzey karışır, parlamaz).
- Yol bulma: iki NavMesh — normal ajanlar için ve tank için (geniş). Sokak eşyaları sadece normal ajanın NavMesh'inde engel.

---

### Harita 2: Crownreach (CrownreachScene)

Üç harita var: 1. şehir (ana harita, oyun onunla açılır), 2. Crownreach (KRALLIK), 3. Vesper Coil (GELECEK) (`MapSelection`).

- **Sırayla açılır:** şehir baştan açık; krallık şehri, gelecek krallığı bir kez kazanınca (final boss yutulunca) açılır. Kazanılan haritalar kayıtta (`MetaProgression.wonMaps`, sahne adı). Bir harita ilk kez açılınca KAZANDIN! ekranında skor kartının üstünde hardal **YENİ HARİTA!** bandı çıkar ("Krallık açıldı · ana ekrandan seç"; o run NEREDEYSE AÇILDI kartı gizlenir).
- **Harita düğmesi** (ana ekranda OYNA'nın solunda, gösterilen haritanın adı): sırayla ŞEHİR → KRALLIK → GELECEK → ŞEHİR arasında **yüklemeden, anında** gezer (sadece arka plan çizimi değişir). Sahne OYNA'ya basınca bir kez yüklenir (geçiş perdesi: haritanın çizimi + "yükleniyor") ve run yeni sahnede menü beklemeden başlar. Run'dan "Ana Menü" ile dönünce açık sahnenin haritası gösterilir.
- **Kilitli harita gösterilirken:** çizim hafif kararır, kaidenin üstünde eğik domates "YAKINDA SENİN!" etiketi, OYNA yerine **KİLİTLİ** kutusu (kilit, koşul "Şehir haritasını bir kez kazan", ilerleme 0/1). Kilitli harita yüklenmez.
- Rehber'in Oynanış sekmesinde harita sırası ve koşulları (açık / kilitli). Test build'inde (`PerfOverlay.Enabled`) haritalar açık başlar; DEV panelinde (COIN / KAYIT) "Haritaları kilitle" / "Tüm haritaları aç" (kilitlemek kazanma kayıtlarını siler). Yayında (`Enabled = false`) kilitler hep geçerli.

- **Yapı:** Bahar'ın detaylı low-poly prototipinden (`tools/crownreach/Crownreach-Detayli.html` → `extract_atlas.cjs` → `build_atlas.py` → `Art/Crownreach/0*_*.fbx`) kurulan ada; güneyden kuzeye 6 mahalle: **Güney limanı** (iskeleler, balıkçı tekneleri, ambarlar; havuz suyu yürünmez, iskeleler yürünür) → **Lonca mahallesi** (lonca binası ve çan kulesi, taş meydan, tezgâhlar) → **Tarla** (ekin ve sebze tarlaları, kuyulu meydan, pazar, değirmenler) → **Surlu kasaba** → **Garnizon** → **Kraliyet kalesi**. Blob limanda, ana caddenin balık pazarı kavşağının hemen kuzeyinde doğar (`StartProtoZ` 113); ilk bölgede yol liman → lonca → tarla. Kapılar 3 tane (tarla–kasaba, kasaba–garnizon, garnizon–kale); liman, lonca ve tarla tek bölge. Ada yaklaşık 63 × 190. Objeler prototipin 0,6 katı, yerleşim 1,0 katı (aralar prototipin 1,67 katı: ferah). Zemin düz (teraslar y = 0'a indirilir); dışında deniz. Küçük objeler (hayvan, sandık, fıçı, sepet, bank, araba) altlarındaki yol/meydan yüzeyine oturtulur.
- **Düzen:** her obje bir eve, yola ya da alana ait. **Liman:** bütün yollar toprak; ana yoldan tek yol ayrılır, rıhtım yolunda üçe bölünüp üç iskeleye gider; ambarlar batıda toprak bir halka yolun içinde; balıkçının tezgâhı evinin yanında; rıhtım yolunun iki yanında **balık pazarı** (balık sepeti, balık kasası, fıçı, tezgâh, ağ yığını, çapa: 45 Tiny–Small yiyecek; tezgâh, askı ve teknenin dibinde öbekler hâlinde, sıra değil) ve rıhtımda karaya çekilmiş balık dolu tekne (Medium); ana yol gümrük kulesine giden kolla hizalı biter. **Lonca:** halka yollar toprak, meydan taş; **pazar** meydanı taş döşemeli (surlu kasabanın caddesiyle aynı plakalar), karşılıklı iki sıra 6'şar tezgâh, ortada kuyu ve banklar, köşelerde bayrak; batıda **çömlekçiler** (tuğla kubbeli fırın, çark, kurutma rafı, küp yığınları), doğu yolu boyunca **boyahane** (renkli kumaş askıları, boya tekneleri); lonca ile liman arasında **meyhane bahçesi** (iki sıra masa-sandalye, sarkan fener dizisi, balık ızgarası, musluklu fıçı sehpası). **Tarla:** kasaba kapısının doğusunda arı kovanları ve bal tezgâhı, kuyu meydanında yalak ve kovalar, tarlalarda korkuluklar; batı kıyısında, değirmenin güneyinde çamların arasında **cadı evi** (mor duvar, arduvaz çatı, ışıklı pencereler; yanında oyulmuş balkabakları), yeşil iksirli kazanı ve çevresinde dolanan tek **cadı** (yenebilir); karşı ucunda, doğu kıyısında **şapel** (kum taşı, yan kollu, koyu çatılı, kare çan kuleli) ve küçük **mezarlık**. Kapıdaki iki çiftlik evi kapısında tezgâhla satış yapar; kuzeydeki iki çiftliğin yanında kapalı **ağıl** (koyun; domuz, inek, tavuk), arkasında kırmızı **ahır** (kırık çatı, X kapı), ağılların ve buğday tarlasının yanında saman balyaları. **Surlu kasaba:** kuzey kapının batısında **demirci** (ev + açık atölye, önden görünen ocak; önünde örs kütüğü ve bileği taşı), güneybatı köşede **simyacı** (dönen kule, renkli duman, dışarıda imbik masası), güneydoğu köşede **han** (asılı kupa tabelası; yanında teras masaları ve ateş üstü kazan); meydanın ortasında **saat kulesi** (güney kapıdan girince ilk görülen nirengi; meydan taş döşeli; köşede domatesli **pranga**). Taş sokak ızgarası (ana cadde, iki yan sokak, iki kapının içinde halka sokak, saat kulesi meydanına orta sokak); evler bloklarda, bostanlar evlerin yanında hizalı (toprağı zemin, yenmez; her bitki ayrı yenir, Tiny; çitler parça parça, hepsi Little). Tier boydan, yerdeki en küçük dikdörtgenle ölçülür (döndürülmüş obje büyük sayılmaz: aynı balık kasası hep aynı tier). **Evler** üç tipte (konumdan seçilir, rastgele değil): klasik ahşap çatkılı, çapraz beşikli kulübe (taş temel ve baca, kepenkli pencere), saman çatılı köy evi; büyük binalar klasik kalır. Sandık/fıçı grupları evlerin yanında ya da yol kenarında, çamaşır ipleri ev bahçelerinde. **Yenebilir çeşitlilik** (küçükten büyüğe): halat yumağı, kafes, saksı, su yalağı, balta (kütüğe saplı, ayrı yenir, hep Tiny), kütük ve odun yığını, ekmek tezgâhı, han teras masaları, örs kütüğü, bileği taşı, arı kovanı, bal tezgâhı, korkuluk, kuyu yalağı, cadı kazanı, balık tezgâhı ve kurutma askıları, tavuk kümesi, sokak lambası, cadı evi, han (ahşap direk, kola asılı fener; kasaba caddesi ve ana yol boyunca), samanlık, rıhtım vinci, demirci, taş fırın, saat kulesi, ahır, deniz feneri (limanın güney ucu).
- **Zemin:** çimen, toprak ve kaldırım taşı tek materyalde (`BlobSurvivor/GroundSplat`, `Art/Crownreach/Mat_CrownreachGround.mat`). Çim ve toprak stilize, düşük kontrastlı düz lekeli dokular (`Art/Crownreach/Ground_Grass.png` / `Ground_Dirt.png` ← `tools/crownreach/build_ground_textures.py`; çimde seyrek yonca kümeleri ve beyaz/sarı/pembe minik çiçekler). Çimende büyük koyu/açık yamalar: aynı çim dokusu ~37 birim ölçekte düşük mip'ten okunup tonu değiştirir (açık yama sarıya, koyu maviye; `_GrassMacro*`, pivot dokunun doğrusal ortalama parlaklığı, üretici yazar; yeni doku yok), taş `Art/City/Textures/Med_Flagstone`. Kurulum zemin parçalarından karışım haritasını üretir (`Generated/CrownreachGroundControl.png`): kenarlar gürültüyle dağınık geçer, kavşakta taş toprağın üstünde. Hiyerarşi: başlangıç bölgesinde (liman, lonca, tarla) taş yok, yollar ve meydanlar toprak; surlu kasabanın sokakları, garnizon servis yolları, kale sur içi ve saat kulesi meydanı kaldırım taşı; garnizon talim avlusu ve kale arenası kum (toprak). Tarla, kıyı ve iskele palet. Prototipin meydan/cadde benek taşları kurulmaz (doku taşıyor). Mobil: normal map yok, ağırlığı sıfır olan doku okunmaz, ışık Lambert. Ton/doygunluk/tekrar materyalden ayarlanır, yeniden kurulumda korunur. Zemin parçaları prototipte üst üste binmez (yol kenarları hizalı), titreşme olmaz.
- **Kıyı ve deniz:** kıyı basamaksız, köşeli ama kesintisiz bir çizgi: prototipin 2 birimlik kıyı şeritleri (`terrainStrip`) her katmanda (taban, kum, yamaç, çim, liman suyu) komşu şeridin kenarına eğik üçgen prizmalarla bağlanır (`coastBand`, `shape(...,m)` tam matris); liman havuzunun rıhtım kenarı düz. Deniz yüzeyi y = −0,65 (adanın koyu taban şeridi altında, kum kıyısı üstte). Deniz `BlobSurvivor/CrownreachSea` (unlit, tek doku okuması): kurulum adanın suyun üstündeki zemininden kıyı mesafe dokusu üretir (`Generated/CrownreachShore.png`, basamaklar yumuşatılır); kıyıda hafif açık sığ su, ~3,5 birimde derin deniz rengi; köpük yok. Liman havuzu ve hendek de aynı materyali kullanır (`GroundKind.Water`, prototipin su rengi; üstlerindeki köpük çizgileri kurulmaz): her yerde tek su tonu. Renkler `Mat_CrownreachSea`'de.
- **Ağaçlar:** meyve ağacı köşeli yuvarlak taç (4 ikosahedron) + sivrilen gövde, meyveliyse taç yüzeyinde 7 kırmızı meyve (`tree()` prototipte; `rand()` çağrı sırası korunur); çamlar koni katmanlı.
- **Kral heykeli:** kale avlusunda, arenanın güney yarısının ortasında, kapıdan girene bakar (%80 boy; hazır prefab `Prefabs/City/B_MedKingStatue`, kendi paleti `Mat_KingStatue`, Blender kaynağı `tools/medieval/king_statue.py`). Kurulum yerleştirir (`CrownreachMapBuilder.PlaceKingStatue`).
- **Garnizon ve kale:** garnizonun ortası kuşatma çarpışması için boş; batıda okçuluk hedeflerine saplı oklar, yay rafı ve ok fıçısı, hendek kıyısında ahşap **gözetleme kulesi**; doğuda **sökülmüş mancınık** (Giant; açık ahşap, güvertesiz, bir tekeri çıkmış, kolu yerde: boss mancınığıyla karışmaz), yanında çıkan teker ve kalaslar. Kalenin oval arenasında **mızrak dövüşü pisti** (boyalı bariyer, kalkanlar, iki flama) ve arkada tenteli **tribün**.
- **Kapılar:** bölge sınırlarındaki kapılar boy ister: tarla çıkışı Medium, kasaba Large, garnizon Giant; kale surları Giant. Kemerin altı demir kuşaklı çift kanatlı bir kapıyla kapalı (prototipte `door()`, Unity'de ayrı obje, tek lokma); kanat o bölgenin blob boyunda (tarla kapısı ~2,3 × 2,1 m, Medium blob ~2 m; yanları sabit tahta). Üstünde yazı yok. Küçükken kanada dayanınca **BÜYÜ VE YE!** bandı gelir ("Kapıyı ORTA BOY olunca yiyebilirsin", 6 sn'de bir; `ZoneGate` → `GameEvents.OnGateBlocked`). Kanadı ya da yanındaki duvarı yiyince geçit açılır.
- **Yön:** küçük haritada kapılar (yetince yeşil, sıradaki nabız atar) ve burç (bkz. Arayüz → Küçük harita).
- **Doğma:** düşman, yaya, yerdeki yiyecek ve görev sandığı sadece blob'un bölgesinde ve oyun alanında doğar (`MapRegions`, `CastleMap`). Yaya en fazla 15 (ilk bölge dar); yerdeki yiyecek 20 başlangıç / en fazla 50 (tarla zaten yiyecek dolu).
- **Değirmen kanatları** ekrandayken döner (`MillSpin`).
- **At arabaları** (trafik, en fazla 6): koşum atlı sandık arabası ve saman arabası (`V_MedHorseCart` / `V_MedHayCart` ← `tools/medieval/kit_props.py`; atın bacakları ayrı parça, gidilen yola göre tırısla sallanır, gövde hafif zıplar: `HorseGallop`) sadece ilk bölgenin toprak yollarında gezer: ana yolda gidip uçta döner, iki halka yolda iki yönde döner; kuyunun, lonca çeşmesinin ve köşe çamlarının etrafından dolaşır (`CrownreachMapBuilder.CartRoads`, `CarSpawner` şerit döngüleri). Şehir arabası gibi: küçükken çarpar, Medium'dan yenir, Geri Dönüşüm / Hurda Kalkanı / araba görevlerine sayılır.
- **Hayvanlar** (koyun, domuz, inek, tavuk) ve cadı kendi alanlarında gezinir, ekran dışında durur (`AnimalWander`; alanı kurulum hesaplar: çite, eşyaya ve birbirine girmez).
- **Düşmanlar** (davranış ve denge şehirle aynı, `MedievalSkinSetup` kopyaları): bekçi → milis, polis → muhafız, elit → okçu, çevik kuvvet → kalkanlı şövalye, motorlu → atlı şövalye, robot köpek → savaş kurdu (koyu gri, kızıl göz, açık çene, dikenli tasma), tanklar → kuşatma mancınığı / kuşatma kulesi, helikopter → **ejderha** (helikopterle aynı: uçar, alçalır, boyun yetince yutulur; kanat çırpar, `WingFlap`, ekran dışında poz yazmaz). Ejderhanın saldırısı ateş: nişan lazeri yerine ağzında ateş topu büyür (takipte küçük, kilitte tam boy, `MouthFire`), seri ağızdan çıkan ateş topları (`MedFireballBullet`, değince patlar); alan saldırısında yerde aynı kırmızı daire, ağızdan yay çizen büyük ateş topu. Pervane gölgesi ve projektör lekesi yok. Modeller `tools/medieval/kit_bosses.py` (gövde, iki kanat, ateş topu ayrı FBX). Boss bandı ve can barı kendi adlarını yazar: **MANCINIK / KUŞATMA KULESİ / EJDERHA GELDİ!** (`_hudName`, kurulum yazar; final bandı da boss adından).
- **Köylüler** (yaya): köylü erkek, çiftçi, ozan (bordo tüylü şapka, ud), keşiş, balıkçı, demirci; başörtülü kadın, hasır şapkalı kadın (kırmızı elbise), sepetli kadın (yeşil elbise), şallı yaşlı kadın (baston), sütçü kız (iki kova); tüccar. Çocuk yaya yok. Yeni köylüler sadece kutudan, yumuşatmasız (az yüzey). **Yerdeki yiyecek:** ekmek kabuğu, elma koçanı, kemik, mum, şalgam, peynir, kupa, tavuk budu; şehirdekilerle aynı boyda (`Tools → Blob.io → Ortaçağ Yerdeki Yiyecekleri Yenile`). İki haritada da yerden biraz yüksekte süzülür, hafifçe sekip yavaşça döner (`PickupFloat`; yeme alanı aynı).
- **Metinler** (`CastleMap._texts` → `MapTheme.Texts`): ilk dalga bandı **MİLİSLER GELDİ!**, görevde milis/muhafız, oyun sonu "Muhafızlar seni yakaladı" / "Ejderhayı yuttun, krallıkta kırıntı kalmadı". Şehirde varsayılanlar (bekçi/polis/helikopter).
- **Görünür silah:** dal → tahta kılıç (5. form meşale; kabza gövde yüzeyinde, `SwordGripOffset`), Havai Fişek atarı → omuz arbaleti (`MapTheme`). Havai Fişek mermisi alevli ok (`G_MedFlamingArrow` → `Resources/FX/Weapons/G_MedFireworkShot`, iz ve kıvılcım ateş renklerinde; Bayram Gecesi misketi de küçük alevli ok); havuz sahne değişiminde yaşadığı için görünüm atış anında haritaya göre seçilir.
- **Skill görselleri** (`MapTheme`): Hız kaykayı → tahta kızak, popodaki roket → barut fıçısı; Zırh kalkanları ortaçağ kalkanı (tahta → umbolu → armalı → altın); Yer Sarsıntısı halkası kaldırım taşı + toprak kesekleri; Çöp Fırlatma ortaçağ yerdeki yiyeceklerini atar.
- **Ölüm kırıntıları** ortaçağ modelinin iki ana renginde (`MedievalSkinSetup`, `EatEffectSetup.TryCrumbColors`); mancınık ve kuşatma kulesi de okçunun kesik nişan çizgisini kullanır.
- **Okçu** (elit): ok atar (`MedArrowBullet`, model `G_MedArrow` ← `kit_weapons.py`), nişanı kırmızı lazer yerine sıcak sarı kesik çizgi (`Mat_MedAimLine`, alpha clip). `MedievalSkinSetup` kurar; düşman ve köylü yürüyüş parçalarını da aynı kurulum yeniden böler.
- **Yel değirmeni dönüşümü:** tarladaki iki değirmenden (`mill_*`, `FerrisWheelForm.WindmillSource`) biri yenince dönme dolap dönüşümünün aynısı, çark yerine değirmen kanatları (`Resources/Transformations/WindmillForm`), bant **YEL DEĞİRMENİ! · Ez geç!**; Çark-ı Felek rozetini de açar.

### Harita 3: Vesper Coil (VesperCoilScene)

Distopik gelecek şehri, 172 × 172. Yerleşim prototipten (`~/Developer/distopia-map/vesper-coil-172`, tarayıcıda `src/preview.html`; `node export_unity.cjs` → `Art/City/Future/map3.json`), modeller `zorse-blender/build_future.py` (`--export` → `Art/City/Future`), kurulum `Tools → Blob.io → Vesper Coil Haritasını Kur` (`VesperCoilBuilder`; düzen sadece prototipte değişir).

- **Mahalleler:** kuzeyde surla çevrili **Core** (cam kuleler), çevresinde Rust Stacks gecekonduları, dökümhane, hab blokları, laboratuvarlar. Yollar açılı bulvar + sokak, kavşaklarda meydan. Blob Rust Stacks'te doğar.
- **Yenebilirler:** 445 bina (tier boydan, `TierRules`: Medium 75 · Large 158 · Giant 168 · Colossal 44); en büyük yenebilir Core'un cam kulesi. Çift modül iki bina yan yana, tek lokma. Sokak eşyaları kaldırımda (~300; iki binanın arasındaki geçide düşen eşya kaldırım boyunca boş yere kaydırılır, yer yoksa konmaz), yolda sadece yiyecek (sokaktaki kırıntı izleri + `ConsumableSpawner` 8 gelecek yiyeceği). Kamera ile blob arasına giren bina, sur ve nirengi yapısı yarı saydam olur (şehirdeki gibi).
- **Core suru da yenir** (tier boydan): sur ~4,5 birimlik parçalar hâlinde, köşe direkleri ve gedik uçları ayrı lokma; kontrol noktası kapısı (direkler + kiriş) tek lokma, en büyük tier'da (kiriş görünür boy kadar yeme alanıyla yenir). 4 gedik başta açık.
- **Yenmez:** 5 nirengi yapısı: Aurelion kulesi (halkası döner), Göz (kafası blob'u izler, `TrackBlob`), hologram direği (döner), ikiz bacalar, dinleme çanağı (döner). Hareketli parçalar ekrandayken çalışır.
- **Düşmanlar** (davranış ve denge şehirle aynı, `FutureSkinSetup` kopyaları, boyları şehirdeki karşılıklarına oturtulur): bekçi → devriye androidi, polis → android polis, elit → elit android (tüfekli), çevik kuvvet → kalkanlı android (enerji kalkanı, **KALKANLI ANDROİD!**), motorlu polis → uçan motor (**UÇAN MOTOR!**), robot köpek aynı. Miniboss'lar **YÜRÜYEN ROBOT** ve **UÇAN TANK**, final boss **SAVAŞ DRONU** (dört pervaneli; helikopterin uçuşu ve saldırıları aynı).
- **Yayalar:** işçi, kurye, punk, kapüşonlu.
- **Metinler** (`FutureMap` → `MapTheme.Texts`): **DEVRİYELER GELDİ!**, görevde devriye/android, oyun sonu "Androidler seni yakaladı" / "Savaş dronunu yuttun, Vesper Coil'de kırıntı kalmadı". Haber bandı `Fut_NewsHeadlines.asset` (etiket AKIŞ).
- **Görünür silah ve skill görselleri** (`MapTheme`, modeller `zorse-blender/build_future_fx.py`, FuturePalette materyali `Mat_FutWeapon`): dal → neon cop (çift uçlu, şok çatallı, altın), Lamba Direği → neon lamba direği; Havai Fişek atarı → plazma atar, mermisi plazma oku (neon iz ve kıvılcım); Hız kaykayı → hoverboard, roket → jet; Zırh kalkanları altıgen panel → enerji → bariyer → altın; Hurda Kalkanı parçaları drone pervanesi, devre kartı, batarya, araba sacı; Yer Sarsıntısı halkası metal zemin panelleri; Çöp Fırlatma gelecek yerdeki yiyeceklerini atar.
- **Hover araç trafiği** (en fazla 6): hover araba (iki renk) Medium, hover kamyon ve otobüs Large. Uçtuğu yukarıdan da belli olsun diye gövde yerden kalkık (altında boşluk), gerçek gölgesi yana düşer, altında yerde camgöbeği hover ışığı (`Mat_HoverGlow`), gövde yavaşça iner kalkar (`HoverBob`). Yol çizgilerinden üretilen şerit döngülerinde sağdan gider: açık yolda uçta karşı şeritten döner, Rim halkası iki yönde döner; meydandaki nirengi yapılarının etrafından dolaşır (`TrafficLanes`, `CarSpawner._laneLoops`).

## 9. Ekonomi ve Market

- **Coin** run içinde toplanır; run sonunda **kasaya** girer (kazanınca %100, ölünce %50). Oyuncu tek para görür: coin (kodda kasa `MetaProgression.Credit`).
- **Skor** sadece rekor göstergesi, hiçbir şey satın almaz.

- **Coin kaynakları:** bekçi ve robot köpek ort. 1 (%25 × 4), polis ort. 2 (%40 × 5); anlık görev `15 + dakika × 3` (§3); elit 5–10 + %35 olasılıkla sandık 35 (+ ekstra kart); boss'lar da elit sayılır ama sandık her zaman: 5–10 + sandık 35 + bonus (1. miniboss 15–25, 2. miniboss 25–40, helikopter 60–100). Coin yerde 20 sn kalır. Değerlerin güncel tablosu: `python3 -I .claude/skills/denge/denge_tablosu.py`.

| Market kalemi | Fiyat | Sınır |
|---|---|---|
| Mıknato (karakter) | 500 | tek sefer |
| Fişek (karakter) | 1.000 | tek sefer |
| Cano (karakter) | 1.500 | tek sefer |
| +%5 hız | 200, her alımda +150 | Sv.5 (+%25) |
| +10 max can | 200, her alımda +150 | Sv.5 (+50) |
| +%5 kütle kazancı (XP'yi de artırır) | 300, her alımda +200 | Sv.5 (+%25) |
| +%5 coin kazancı | 300, her alımda +200 | Sv.5 (+%25) |
| XP çarpanı +%25 | 1000 | tek sefer |
| Zırh: gelen her hasar −1 (hasarın en az %30'u geçer) | 400, her alımda +300 | Sv.3 |
| Rejenerasyon: saniyede +0,2 can | 300, +250 | Sv.3 |
| Kalın Deri: polis yutarken ısırık −%20 | 300, +300 | Sv.2 |
| Geniş Ağız: yeme tetikleyicisi +%5 | 250, +200 | Sv.3 |
| Sindirim Direnci: büyüyünce yavaşlama −%10 (Hızlı Metabolizma ile toplanır, en fazla %90) | 300, +250 | Sv.3 |
| Mıknatıs: coin ve kalp gövdenin 1 birim yakınından kendine kayar | 200, +150 | Sv.3 |
| **Lanet** (zorluk, VS "Curse"): düşman sayısı (tavan), spawn sıklığı, canı ve hızı +%10, boss canı +%10, karşılığında coin +%10 (Coin Kazancı'yla toplanır). Mutlak düşman tavanı seviye başı sadece +%5 (30 → en fazla 37; mobil). `WaveController.Curse` | 100, +100 | Sv.5 |

**Sıfırla** (GÜÇLER'in en altında, VS "Refund"): bütün güçlendiriciler (eski statlar dahil, karakterler hariç) sıfırlanır, harcanan coin'in tamamı geri gelir. Yanlışlıkla basılmasın diye iki dokunuş: ilki "EMİN MİSİN?" der, 3 sn içinde ikincisi sıfırlar (`MetaProgression.RefundPowerUps`).

Market üç sekme: **KARAKTERLER**, **GÜÇLER** (kategorili, kaydırmalı: Savunma · Büyüme ve Yeme · Ekonomi · Zorluk, en altta Sıfırla) ve **KİLİTLER** (oynayarak açılan skiller: koşul + ilerleme çubuğu; altında başlangıç skilleri).

**Skill kilitleri (VS gibi, coin'le değil oynayarak):** başlangıçta 8 skill açık (Sopa, Havai Fişek, Vakum, Zırh, Sindirim, Hız, Can Artışı, Rejenerasyon); karakter silahları (Nal Bumerangı, Çöp Fırlatma) kendi karakterinde hep açık, diğer karakterlerin kart havuzuna koşulla girer; diğerleri koşul gerçekleşince kart havuzuna girer (ilk 1–2 run basit skill'lerle geçer, stratejik olanlar normal oynarken ~2.–8. run arasında açılır; evrim eşlerinin çoğu bunlar, evrimler de böylece sonradan gelir), o an **YENİ SKİLL! · <ad> açıldı** bandı çıkar. Karakterin başlangıç ve favori skill'i o karakterle kilitli olsa da çıkar. İlerleme kayıtta (`unlockStats`), sayan `UnlockTracker`; koşullar `SkillUnlocks` (`Systems/Meta/PowerUps.cs`).

| Skill | Açılma koşulu |
|---|---|
| Kaygan Zemin | Bir run'da 5 dakika hayatta kal |
| Geri Dönüşüm | Bir run'da 5 (hareketli) araba ye |
| Çöp Fırlatma | Bir run'da 200 şey ye (yaya ve düşman dahil) |
| Nal Bumerangı | Bir run'da 150 coin topla |
| Hızlı Metabolizma | Büyük (Large) boya ulaş |
| Sindirim Gazı | Bir run'da 10 polis yut |
| Yara Öfkesi | Bir run'da canın %25'in altındayken 15 sn dayan |
| Tetikçi | Toplam 150 polis indir (silahla; köpek sayılmaz) |
| Yer Sarsıntısı | Bir tank yen |
| Bölünme | Helikopteri yut | Güçlendiriciler `Systems/Meta/PowerUps.cs` kataloğunda (id, fiyat, etki), kayıtta id ile tutulur; run başında `GameManager.ApplyMetaProgression` uygular. Saldırı (Güç, Alan, Bekleme, Süre, Ek atış) ve kart güçlendiricileri (Şans, Kart yenile/atla/yasakla, Diriliş) sonraki paketlerde.

Sınıra gelen satırda fiyat yerine MAX yazar. Hepsinin toplamı 16.000 coin (karakterler 3.000). Coin kazancı kesirli birikir (1 coin × 1.05 kaybolmaz). Kayıt yerel JSON'da (`meta_progression.json`).

### Denge hedefleri

Fiyatlar ve ödüller bu hedeflere göre ayarlanır; ölçülen değer hedeften saparsa değer değişir, hedef değil.

| Hedef | Değer |
|---|---|
| Run süresi: yeni oyuncu (Market boş) | ilk run'larda 10–15. dk'da ölür |
| Run süresi: güçlendiriciler açıldıkça | 25–30 dk (final boss / run sonu) |
| Mıknato açılışı | 2.–3. run |
| Fişek / Dalcık / Cano açılışı | ~5. / 5. (run sayısı) / ~7. run |
| Market'in yarısı (~8.000 coin) | ~17. run |
| Market'in tamamı (16.000 coin) | ~45. run |
| Coin'in elit + sandıktan gelen payı | %40–55 (kaçan/toplayan oyun da kazansın) |
| Yerde kaybolan coin | toplananın %15'inden az |
| Run başına kart (ölüm / kazanma) | ~12 / ~30 |

**Ölçüm:** her run `analytics.json`'a yazılır (son 100): süre, karakter, son seviye, seviye zamanları, toplanan / kasaya giren / kaybolan coin, coin'in kaynağa göre dağılımı (polis, elit, boss, sandık, görev), çıkan / tamamlanan görev, öldürülen polis/elit/boss, seçilen kartlar. DEV panelinde (COIN / KAYIT) son 10 ölçülen run'ın ortalaması görünür.

---

## 10. Kontrol, Kamera, Arayüz

- **Dokunmatik:** görünmez sürükleme — parmağın bastığı yerden sürüklediğin yön ve mesafe hareket olur (80 px = tam hız). UI butonuna basınca hareket başlamaz. **Klavye:** WASD / ok tuşları.
- **Kamera:** üstten 60° eğik, dar açılı (FOV 45: perspektif bozulması az, minyatür şehir görünümü), başlangıçta 18 yukarıda (`CameraController._baseHeight` / `_baseTilt` / `_fieldOfView`); gölge mesafesi ve boss kadrajı FOV'a göre ayarlanır; blob büyüdükçe uzaklaşır: yükseklik × (ölçek / başlangıç ölçeği)^0.35 (`CameraController._zoomExponent`; Medium ~×1.6, Dev ~×2.2, en fazla ×4). Blob ekranda yine büyür (Dev'de başlangıçtakinin ~4.5 katı); hasar alınca kısa sarsıntı; final boss gelince ikisini birden kadraja alır.
- **Geri bildirim:** yemede hafif titreşim (iOS haptic), hasarda kırmızı parlama, kalkan vuruşunda kalkan parlar. **Ateş:** her atışta blob ateş yönünün tersine kısa geri teper; mermi namludan iri çıkıp normale iner. **Vuruş:** düşman kısa süre kızarır (boss'lar dahil), boss olmayan geri seker (sopa ve Yer Sarsıntısı). **Ölüm (silahla, boss hariç):** 0,09 sn beyaza parlayıp şişer, sonra kendi renklerinde kırıntılara dağılır (`EnemyData._crumbColorA/B`; köpek gümüş, polis mavi, çevik kuvvet antrasit + kalkan mavisi, motorlu beyaz + mavi) ve ayağından toz kalkar (`DeathFx`, yemedeki kırıntı parçacığı). Coin cesetten yay çizerek fırlar. Hafif titreşim (sürüde en fazla 0,12 sn'de bir); elitte güçlü titreşim + 0,05 sn vuruş durması (`HitStop`, sadece oyun normal hızdayken). **Höpleme:** Medium altındaki lokmanın (yerdeki yiyecek, yaya, bank, çalı, hidrant…) görsel kopyası 0,14 sn'de dönüp küçülerek blob'un ortasına çekilir (`SlurpFx`; şehir eşyasında `CityConsumable._slurpMesh`, `Tools → Blob.io → Höpleme Mesh'lerini Kur`). **Medium ve üstü lokmada** obje kaybolduğu an onun renklerinde kırıntı küpleri fışkırıp blob'a çekilir (boyla ölçekli), görünüm bir an "yutkunur"; Large/Giant'ta orta, Dev'de güçlü titreşim ve hafif kamera sarsıntısı. Kırıntı renkleri modelin palet renklerinden (`Yeme Efektini Kur`).
- **HUD:** menü temasıyla ince (`HUDController`): can barı (kalbin sağında, koyu mor kontur, yeşil dolgu, sağında `86/120`) ve XP barı (hardal; solunda koyu etikette "Sv. N", hemen sağında büyük harfle tier); can barı max canla uzar (100 can = normal boy, sol kenarı sabit, sağa doğru yumuşakça uzar; en fazla ~230 can boyu, Can Artışı/Market), XP barı sabit boyda (yan ekranda uzamaz). Boss varken en üstte (haber bandının yerinde) boss barı: adı konturlu Baloo (final boss altın, diğerleri domates), altında aynı temada tam genişlik bar (domates dolgu); vurulunca giden can krem iz olarak 0,35 sn durup erir. Sol üstte süre, sağ üstte skor + coin: yarı saydam koyu kutular, köşeleri hafif yuvarlak; en sağda duraklatma tuşu (krem kare, mor kontur, iki çubuk). Haber bandı ayrı (`NewsTicker`). Slot şeridi: aktifler turuncu daire, pasifler mavi yuvarlak kare, mor kontur + alt gölge, köşede koyu seviye rozeti (MAX hardal). Olay bandı ve kombo yazısı konturlu Baloo + altında koyu mor kopya (alt satır konturlu Nunito, kutu yok). Boss can barı HUD'da. Skill rozeti / karakter ikonu yok.
- **Ekran yönü:** dik ve yan ekran. UI dik ekrana göre çizili (1080 genişlik); yan ekranda yükseklikten ölçeklenir (canvas 1500 birim yüksek, UI dik ekranın ~%72'si boyunda; `AdaptiveCanvasScaler`, her 1080×1920 CanvasScaler'a run başında kendiliğinden eklenir). Kart ekranı HUD'un altına sığmazsa o alana ortalanıp küçülür.
- **Menü** (`LobbyPanel` + `Scripts/UI/Menu`): HUD'dan ayrı, kendi teması (`UiTheme`/`UiKit`): krem kartlar (#FFF4DF), kalın mor kontur + alt gölge (#2A1B3D), hardal düğmeler (#FFC93C), domates vurgu (#FF5A3C), kâğıt zemin; başlıklar Baloo 2, metin Nunito (`Art/UI/Fonts`, OFL; TMP asset'leri `Tools → Blob.io → Menü Temasını Kur`), ikon ve şekiller `Resources/UI/Theme` (`tools/ui/sprites.py`), coin zebralı coin. Menü açıkken dünya çizilmez (kamera maskesi). Kodla bir kez kurulur; onaylı maket claude.ai Design kanvasında.
  - **Ana ekran:** arkada haritaya göre çizim (`MenuBackdrop`: şehir silueti, krallık tepeleri + kale + dönen değirmen, gelecek kuleleri + gezegen + uçan araçlar; bulutlar kayar). Üstte profil çipi (→ Rozetler), coin + "+" (→ Market), ayarlar. Logo, kaide üstünde seçili karakter (oklar açık karakterler arasında gezer), ad + açıklama kartı, harita düğmesi, OYNA (kilitli harita gösterilirken yerinde KİLİTLİ kutusu, bkz. §8).
  - **Karakterler:** iki sütun kart (portre, ad, açıklama; SEÇİLİ / SEÇ / coin fiyatı / run ilerlemesi). Coin yetmezse coin rozeti sallanır.
  - **Rozetler** (`ProfilePage`): profil kartı (Game Center fotoğrafı ya da Topik, ad, ROZET x/27 · REKOR · EN HIZLI, SIRALAMA, PROFİLİ DÜZENLE / GAME CENTER'A GİR, ARKADAŞ EKLE) + rozet ızgarası (`AchievementCatalog`; açılanlar önce, sonra ilerlemesi yüksek olanlar; sayaçlılarda çubuk; gizliler "???"). Oyunun kendi hesap sistemi yok; kimlik, ad, fotoğraf ve arkadaşlar platformun.
- **Ayarlar** (ana ekranda dişli, duraklatma menüsünde Ayarlar; menü temasıyla ortada kart): Müzik ve Efekt sesi sürgüsü, Titreşim ve Mini harita aç/kapa. Cihazda saklanır (`GameSettings`, PlayerPrefs). Titreşim kapalıyken `Haptics` hiç çalmaz.
- **Küçük harita** (her haritada, sol altta, `MinimapGuide`): sahnenin önceden çekilmiş üstten görüntüsü (`MapMinimap` + `Resources/UI/*Minimap`) blob'un çevresindeki 64 birimlik kare alanda (300'lük kare, blob hep ortada, harita altında kayar); Krallık'ta kapılar ve burç, sıradaki kapı alan dışındaysa kenara yapışıp yön gösterir. Ayarlardan kapanır.
- **Ses:** arka planda döngülü yağmur (`Resources/Audio/Ambience/RainLoop`, 60 sn; Müzik sürgüsüne bağlı, müzik gelince aynı kanal). Açılış videosu bitince yavaşça açılır. `AudioManager` kendiliğinden kurulur; henüz efekt sesi yok. Import kuralı `AudioImportRules`: `Resources/Audio/Ambience|Music` Vorbis + streaming, diğerleri Vorbis + açılışta çöz.
- **Duraklatma:** tuşu sağ üst köşede, skor/coin kutusunun sağında. Panel tüm ekranı koyu perdeyle kaplar (çentik ve alt şerit dahil), menü temasıyla: "MOLA" başlığı, kartta büyük Devam, Yeniden Başla, yan yana Ana Menü / Ayarlar. Yeniden Başla ve Ana Menü iki dokunuşla çalışır (ilki kırmızı "EMİN MİSİN?" sorar, 2,5 sn içinde ikincisi yapar). Ana Menü run'ı terk eder (coin kasaya girmez, run sayılmaz).
- **Yarım kalan run** (`RunRecovery`): uygulama kapanır ya da telefon kapanırsa (şarj) run ölüm gibi sayılır: skor ve coin run sürerken 5 sn'de bir ve arka plana düşerken kaydedilir; sonraki açılışta rekor güncellenir (Game Center'a girişte gider), coin'in ölüm payı (%50) kasaya, run sayısı +1, toplam coin rozet sayacı. Run kaldığı yerden devam etmez; Ana Menü'den terk edilen run sayılmaz.
- **Haber bandı** (üstte, Plague Inc. tarzı): 30 sn'de bir yeni başlık; blob büyüdükçe haberler onunla ilgili olur. Metinler harita başına asset'te: şehir `NewsHeadlines.asset` (etiket HABER), Crownreach `Med_NewsHeadlines.asset` (etiket TELLAL, krallık/köy manşetleri; `MedievalSkinSetup` bağlar).
- Uygulama arka plana atılınca oyun otomatik duraklar.
- **Ekranlar:** Açılış logosu, ana menü (ana ekran, Karakterler, Market, Rozetler, Rehber), kart seçimi, Game Over / KAZANDIN.
- **Market** (menü sekmesi, `MarketPanel`): iki sekme. **Güçler**: grup başlıkları altında satırlar (renkli ikon, ad, etki, seviye noktaları, sağda coin fiyatı; yetmiyorsa gri, dolunca yeşil MAX), en altta güçleri sıfırlama (iki dokunuş). **Skill kilitleri**: kilitli skill'ler (tür, AÇIK/KİLİTLİ, koşul + ilerleme). Market sekmesinde alınabilir bir şey varsa kırmızı nokta.
- **Seviye atlama ekranı:** menü temasıyla, tüm ekranda koyu mor perde; HUD üst bloğu (süre, skor, barlar, slot şeridi) perdenin önünde. Konturlu hardal "SEVİYE ATLADIN!" (Baloo) + "Bir güç seç" + AKTİF/PASİF slot sayacı; 3 krem kart (mor kontur + alt gölge): ad, sağ üstte rozet (YENİ yeşil / mavi Sv. a → b / MAX hardal), altında tür (AKTİF / PASİF / NADİR), seviyeye özel açıklama, altında evrim eşi ya da slot notu; nadir kart altın. Kartlar sırayla belirir; yanlışlıkla seçilmesin diye ilk 0.4 sn dokunulmaz.
- **Rehber** (menü sekmesi, `GuidePanel`): oyunun minik wikisi. Dört sekme: **Oynanış** (kısa kurallar + harita sırası ve açılma koşulları), **Skiller** (Hepsi/Aktif/Pasif/Nadir/Kilitli filtresi; karta dokununca her seviyenin metni, evrim eşi, kilit koşulu + ilerleme açılır), **Evrimler** (tarif, ne yaptığı, en kolay karakter), **Karakter** (açıklama, silah, başlangıç ve favori skill, hedef evrim, kilit koşulu + ilerleme). Metinler `UpgradeData`/`CharacterData`/`SkillUnlocks`/`EvolutionSystem`'den okunur, her açılışta güncellenir.
- **Oyun sonu ekranı** (`GameOverScreen`, menü temasıyla): arkada haritanın çizimi + koyu perde. Konturlu başlık GAME OVER (domates) ya da KAZANDIN! (hardal, kenarlarda renkli konfeti), harita başına alt satır (`MapTheme`), karakter portresi (ölümde soluk). Skor kartı: SKOR (sayarak yükselir), SÜRE · REKOR · SEVİYE, coin şeridi (toplanan, kasaya giden %50 / %100 ve +kazanılan), rekor kırıldıysa köşede eğik YENİ REKOR!. Yeni harita açıldıysa skor kartının üstünde YENİ HARİTA! bandı (§8). Altında **NEREDEYSE AÇILDI** kartı: koşula en çok yaklaşılan 2 kilitli skill + ilerleme çubuğu; hiç ilerleme yoksa SIRADAKİ KİLİT; kilit kalmadıysa kart yok. Altta ANA MENÜ (ana ekrana döner, coin zaten kasaya girmiştir) ve TEKRAR OYNA. Kart yumuşakça açılır; yanlışlıkla basılmasın diye düğmeler ilk 0,4 sn kapalı.
- Ses yok (henüz).

### 10.1 Rozetler ve sıralama (Game Center)

Açılışta Game Center'a giriş istenir; reddeden oyuncuya Rozetler sayfasındaki düğmeye basınca tekrar sorulur. Rozetler ve toplam sayaçlar cihazda da tutulur (`achievements.json`), girişte hepsi Game Center'a tekrar gönderilir. Kod: `Systems/Social` (`AchievementTracker`, id'ler `Achievements.cs`; platform `ISocialService`, iOS'ta Unity Social API + profil/arkadaş ekranları için `Plugins/iOS/GameCenterBridge.mm`). App Store Connect'e rozet + metin + görsel yükleme: `tools/asc_achievements.py` (API anahtarı ortam değişkeninden, repoya girmez). Android (Google Play Games) ve Steam aynı arayüze eklenecek. Gizli rozetler açılana kadar "???" görünür.

**Sıralamalar:** `lnc_high_score` en yüksek skor (her run sonu gönderilir, Game Center en iyisini tutar) · `lnc_fastest_win` en kısa kazanma süresi (salise, küçük olan iyi). İkisinde de dünya ve arkadaş sekmesi Game Center'ın kendisinde.

| Rozet | EN | Koşul | Puan | Id |
|---|---|---|---|---|
| Afiyet Olsun | Bon Appétit | İlk run'ı bitir | 10 | `lnc_first_run` |
| Aperatif (gizli) | Appetizer | İlk dakikada öl | 10 | `lnc_quick_death` |
| Şehir Bana Dar | Too Big to Fail | Dev boyuna ulaş | 20 | `lnc_reach_dev` |
| Kırıntı Bırakmadın | Left No Crumbs | Herhangi bir haritada kazan | 30 | `lnc_first_win` |
| Kılı Bile Kıpırdamadı | Not a Scratch | 10 dakika boyunca hiç hasar alma | 30 | `lnc_no_damage` |
| Tank Tatlısı | Tank You Very Much | Şehirde Polis Tankı'nı alt et | 25 | `lnc_tank` |
| Pervaneli Dürüm | Rotor Rolls | Şehirde Polis Helikopteri'ni yut | 30 | `lnc_helicopter` |
| Karakol Kahvaltısı | Breakfast at the Precinct | Bir run'da 100 polis yut (her haritanın polisi/muhafızı) | 30 | `lnc_police_feast` |
| Kalkan mı? Çatal Bıçak! | Shield Snack | Şehirde çevik kuvvet polisini yut | 20 | `lnc_riot_police` |
| Kask Zorunluymuş | Helmet Optional | Şehirde motorlu polisi yut | 20 | `lnc_motor_police` |
| Mama Saati | Good Boy, Good Bite | Şehirde robot köpek yut | 10 | `lnc_robot_dog` |
| Midede Olay Ufku | Event Horizon Buffet | Kara Delik evrimini aç | 30 | `lnc_black_hole` |
| Kimse Görmedi (gizli) | Silent but Deadly | Sindirim Gazı'yla toplam 50 düşman devir | 30 | `lnc_gas_kills` |
| Dikkat Islak Zemin | Caution: Wet Floor | Şehirde Kaygan Zemin'le (Sabun Sörfü dahil) toplam 20 robot köpek kaydır | 30 | `lnc_slip_dogs` |
| Ben, Ben ve Yine Ben | Me, Myself & Me | Bölünme kartını al | 20 | `lnc_split` |
| Full Paket | Fully Loaded | 3 aktif + 3 pasif slotun hepsi max | 30 | `lnc_fully_loaded` |
| Çark-ı Felek (gizli) | Spin Cycle | Dönme dolaba ya da yel değirmenine dönüş | 20 | `lnc_ferris_wheel` |
| Rüzgar Gibi Geçti | Gone with the Wind | Topik ile kazan | 25 | `lnc_win_topik` |
| Çekim Merkezi | Personal Magnetism | Mıknato ile kazan | 25 | `lnc_win_miknato` |
| Kutlamaya Değer | Something to Celebrate | Fişek ile kazan | 25 | `lnc_win_fisek` |
| Dayak Cennetten Çıkma | Stick to the Plan | Dalcık ile kazan | 25 | `lnc_win_dalcik` |
| Sıfır Atık | Zero Waste | Cano ile kazan | 25 | `lnc_win_cano` |
| Aile Sofrası | Family Dinner | Tüm karakterleri aç | 30 | `lnc_all_characters` |
| Beşi Bir Yerde | Full Course Menu | Beş karakterle de kazan | 40 | `lnc_win_all` |
| Nüfus Sayımı Bozuldu | Census Problem | Toplam 1.000 yaya yut | 20 | `lnc_pedestrians` |
| Trafik Rahatladı | Traffic Cleared | Toplam 500 araç yut (her haritada) | 20 | `lnc_cars` |
| Kumbara Patladı | Piggy Bank Burst | Run'larda toplam 100.000 coin topla | 30 | `lnc_coins` |
| Kentsel Dönüşüm | Urban Renewal | Toplam 5.000 yaya yut (Nüfus Sayımı'yla aynı sayaç) | 25 | `lnc_pedestrians_2` |
| Trafik Tarihe Karıştı | Traffic Is History | Toplam 2.500 araç yut (her haritada) | 25 | `lnc_cars_2` |
| Kumbara Fabrikası | Piggy Bank Factory | Run'larda toplam 500.000 coin topla | 30 | `lnc_coins_2` |
| Ejderha Kebabı | Dragon Kebab | Krallıkta ejderhayı yut | 30 | `lnc_dragon` |
| Kale Kapısı Açık | Gatecrasher | Krallıkta kale surundan bir lokma al (Giant duvar/kule/kapı) | 20 | `lnc_castle_wall` |
| Saman Alerjisi | Hay Fever | Krallıkta toplam 50 at arabası yut | 20 | `lnc_carts` |
| Gelecek Lezzetli | Future Tastes Good | Gelecekte savaş dronunu yut | 30 | `lnc_gunship` |
| Kontrol Ettik, Yedik | Checkpoint Cleared | Gelecekte kontrol noktası kapısını yut | 20 | `lnc_checkpoint` |
| Uçan Atıştırmalık | Hover Snack | Gelecekte toplam 200 hover araç yut | 20 | `lnc_hover_cars` |
| Dünya Turu | World Tour | Üç haritayı da kazan | 50 | `lnc_world_tour` |
| Heykel Kesildin (gizli) | Statue Mode | Bir dakika kıpırdama (0,5 birimden az) | 10 | `lnc_statue` |
| Toplu Taşıma (gizli) | Rush Hour | Bir saniyede 10 düşman devir (silahla ya da yutarak) | 10 | `lnc_combo` |
| Son Lokma (gizli) | Last Bite | Canın %10'un altındayken kazan | 10 | `lnc_last_bite` |
| Yaya Dostu | Pedestrian Friendly | Tek yaya yemeden kazan | 40 | `lnc_no_pedestrians` |

41 rozet, toplam 1.000 puan (Game Center sınırı). Harita: boss, köpek ve özel polis rozetleri (Tank, Helikopter, Çevik kuvvet, Motorlu polis, Robot köpek, Islak Zemin) sadece şehirde sayılır, diğer haritaların kendi rozetleri var; Karakol Kahvaltısı, araç, yaya, coin, skill ve karakter rozetleri her haritada. Harita `MapTheme.Kind`'dan. Toplam sayaçlı rozetler Game Center'da ilerleme çubuğu gösterir. Rozet görselleri oyunun modellerinden render edilir (kategori renginde zemin; mavi ilerleme/yapı, kırmızı boss/polis, mor skill, turkuaz karakter, turuncu toplam (ikinci kademe koyu turuncu), altın kazanma, gece mavisi gizli sürpriz): `zorse-blender/build_badges.py` → `badges/<id>.png` (1024×1024).

---

## 11. Görsel Stil

- **Şehir soft görünüm:** modellere tek kademe kenar yuvarlatma + yumuşak normal + köşe karartması (köşe rengi, `BlobSurvivor/PaletteAO`; `tools/city_soft/soften_city.py` + `Tools → Blob.io → Şehri Soft Görünüme Geçir`). Binaların altında temas gölgesi (lightmap bake yerine: yenince kaybolur). Işık: nötr gün ışığı (`Tools → Blob.io → Şehir Işığını Uygula`). **Crownreach:** prototipin düz yüzlü low-poly görünümü ve kendi ışığı (`Crownreach Işığını Uygula`). Görüntü: 4x MSAA, %90 çözünürlük, yumuşak gölge (`Tools → Blob.io → Görüntü Kalitesini Uygula`). FPS: 60; oynarken 8 sn boyunca 52'nin altında kalan telefonda 30 (`AdaptiveFrameRate`). 30'a inen telefon görüntüde de hafifler: MSAA 2x, çözünürlük %80, daha kısa gölge mesafesi. Gölge mesafesi kamera uzaklığının 1,2 katı (zayıf telefonda 1,0), en fazla 45. Editörde (PC kalite ayarı) SSAO kapalı: telefonla aynı görünsün; özel shader'larda DepthNormals geçişi var.

- 2.5D stilize 3D, low-poly; şehir, insanlar, araçlar, boss'lar ve kalkanlar tek bir palet dokusunu paylaşır.
- Yumuşak post-processing (tonemapping, hafif kontrast/doygunluk, vinyet, FXAA); bloom/SSAO yok (mobil).
- **Yürüyüş (polis, elit, çevik kuvvet):** model gövde + bacak + kol parçalarına bölünmüş; bacaklar karşılıklı, kollar karşı bacakla adım ritminde sallanır (gidilen yola bağlı, vururken/nişan alırken düzleşir; `LimbWalk`). Çevik kuvvette kalkan + onu tutan kol ayrı parça (`H_RiotShield`, pivot omuzda), coplu kol sallanır. Kurulum `Tools → Blob.io → Polis Yürüyüş Parçalarını Kur`. Motorlu polis ve robot köpek henüz yürümüyor.
- Karakterler ara ara göz kırpar (gözler kapalı mesh'i, `BlobTierMeshes`). Animasyon yok; saldırı hissi koddan: polis hamlesi, geri tepme, hasar parlaması, kamera sarsıntısı.
- **Uygulama ikonu:** Topik'in yakın portresi, gece mavisi zeminde, sağ yanağında kırıntılar (`Art/AppIcon/AppIcon.png` ← `zorse-blender/build_app_icon.py`, varyant A). TestFlight aracı her build'de tüm iOS ikon boyutlarına uygular.
- Eksik: skill ikonları, son form VFX'leri (issue'larda).

---

## 12. Performans ve Teknik

| Hedef | Değer |
|---|---|
| Mobil | 30 FPS @ 720p |
| Batarya | 15 dk'lık run'da ≤ %8 |
| Yükleme | < 3 sn |
| PC (port) | 60 FPS @ 1080p |

- Her şey havuzdan gelir (düşman, yaya, araba, coin, mermi, consumable); runtime'da Instantiate/Destroy yok.
- Sürü polisi ve yayalar basit steering kullanır (NavMeshAgent yok); elit ve boss'lar NavMeshAgent. Sürü hareketi kalabalıkta titremesin diye: hız net kuvvetle orantılı (birbirini iten polis yavaşlar, zikzak yapmaz), ivme sınırlı (7 birim/sn²), birbirini itme yumuşak ve sınırlı (yakınlıkla 0→1, toplam en fazla 1, karelere yayılır), gövde hedefe bakar (yana itilme döndürmez), engelden kaçış yönü engel bitene kadar korunur, köşe dibinde düz yol/dolanma arasında hemen gidip gelmez (`EnemyBase.ApplySteeringMovement`, `ComputeAvoidance`).
- AI sorguları 0.1–0.4 sn aralıkla ve kaydırılarak çalışır.
- **Gölge (mobil kalite, `Mobile_RPAsset`):** yumuşak gölge kapalı (sert gölge), 1 cascade, 1024. Gölge mesafesi kamera uzaklığıyla büyür, tavan 30 (`CameraController.MaxShadowDistance`): blob çok büyüyüp kamera uzaklaşınca gölge kalmaz. PC kalitesinde yumuşak gölge açık.
- **Crownreach çizim yükü:** küçük objeler (en uzun kenarı 1,5 birimden kısa: fıçı, sandık, fener, kova...; ~760 tane) gölge atmaz (`CrownreachMapBuilder.MakeSmallProp`); uzakta da çizilir. Her biri tek tek yendiği için tek mesh'e birleştirilmez. Crownreach kamerasında HDR ve post-process kapalı, sahnede volume yok (tonemapping zaten kapalıydı; giden tek şey hafif vignette). Zemin tek karışan materyalde (bkz. §8 Harita 2).
- Kodlama kuralları ve teknik ayrıntılar `CLAUDE.md`'de.

---

## 13. Yön (karar verilmiş, henüz kodda yok)

- **Gelir:** rewarded reklam (kart yeniden çekme, run sonu bonus) + küçük kozmetik set. Para mekanik avantaj satın alamaz.
- **Yayın:** self-publish + organik (TikTok / Reels / Shorts); ana varlık "minik blob polisten kaçar → dev blob polisi yutar" klibi. Önce küçük bir test pazarında soft launch, metrik kapıları D1 ≥ %35, D7 ≥ %12. Ayrıntı `DISCOVERY_STRATEGY.md`.
- **Yeni haritalar** (her biri bir mekanik getirir; mekanik haritanın tamamına değil bölgelere konur, yaya/araç/polis kalabalığı ve "kaç → büyü → yut" döngüsü korunur):
  - **4. Korsan Adaları:** dört ada bir lagünün çevresinde **halka** (Balıkçı → Liman → Orman → Kurukafa → yine Balıkçı); köprüler serbest, **boy kısıtı yok** (o mekanik krallıkta). Her adanın lagüne bakan iskelesinde blob **kayığa dönüşür** (sal → kayık → yelkenli): lagün kestirme, ortasında hazine adacığı; ana yol değil. Final boss lagünün üstünde süzülen hayalet gemi. Plan: issue #104; düzen prototipi `tools/pirate/KorsanAdalari.html` (krallık HTML yöntemi, git'te değil).
  - **5. Buzul:** kaygan zemin sadece bölgelerde (donmuş göl, buzlu yokuş), polisler de kayar.
  - **6. Volkan:** önceden haber veren sabit desenli tehlikeler (lav akıntısı); runtime'da değişen alan yok (NavMesh/doğma/performans).
- **Post-launch içerik:** hava durumu olayları, Grimoire (koleksiyon), NG+ zorlukları, karakter meta ağaçları, yeni boss'lar ve evrimler, PC/Steam premium port.
