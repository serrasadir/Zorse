using UnityEngine;
using BlobSurvivor.Data;
using BlobSurvivor.Entities.Blob;
using BlobSurvivor.Entities.Weapons;
using BlobSurvivor.Systems.Meta;

namespace BlobSurvivor.Core
{
    public enum GameState
    {
        Menu,
        Playing,
        Paused,
        LevelUp,
        GameOver,
        RunComplete
    }

    // A17 (GDD_v2.md Karar 1): run'ın GameOver'dan (oyuncu ölümü) ayrı, "başarıyla" kapandığı yol.
    // 2026-11-04 (Serra): 15. dk zaman sınırı (TimeSurvived) kaldırıldı — boss savaşı uzayabilir;
    // run sadece ölümle ya da final boss yutulunca biter.
    public enum RunEndReason
    {
        FinalBossConsumed
    }

    public class GameManager : MonoBehaviour
    {

        public static GameManager Instance { get; private set; }

        [SerializeField] private CharacterData _defaultCharacter;
        [Tooltip("Sopa skill'inin silahı (Prefabs/Weapons/StickWeapon): WeaponUpgradeEffect Sv.1'de kurar.")]
        [SerializeField] private GameObject _stickWeaponPrefab;
        public GameObject StickWeaponPrefab => _stickWeaponPrefab;

        private CharacterData _lastCharacter;
        // 2026-09-06 (Serra): RaiseSurvivalTimeUpdated her frame ateşleniyordu — HUD (her frame string
        // alloc, CLAUDE.md kuralına aykırı), WaveController ve BossSpawner'a gereksiz sıklıkta yayılıyordu.
        // Hiçbir tüketicisi frame-hassas çözünürlük istemiyor (en dar eşik dakika bazlı); 0.1s'e throttle
        // edildi. `SurvivalTime` property'si hâlâ her frame doğru güncelleniyor, sadece event daha seyrek.
        private const float SurvivalTimeEventInterval = 0.1f;
        private float _survivalTimeEventTimer;

        private Vector3 _blobSpawnPosition;
        private bool _hasBlobSpawnPosition;

        public GameState CurrentState { get; private set; }
        public float SurvivalTime { get; private set; }
        public bool IsPlaying => CurrentState == GameState.Playing;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            if (transform.parent == null) DontDestroyOnLoad(gameObject); // child ise uyarı basar; tek sahne, gerekmiyor
        }

        private void Start()
        {
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
        }

        private void OnEnable()
        {
            GameEvents.OnFinalBossConsumed += HandleFinalBossConsumed;
        }

        private void OnDisable()
        {
            GameEvents.OnFinalBossConsumed -= HandleFinalBossConsumed;
        }

        private void Update()
        {
            if (CurrentState != GameState.Playing) return;

            SurvivalTime += Time.deltaTime;

            _survivalTimeEventTimer -= Time.deltaTime;
            if (_survivalTimeEventTimer <= 0f)
            {
                _survivalTimeEventTimer = SurvivalTimeEventInterval;
                GameEvents.RaiseSurvivalTimeUpdated(SurvivalTime);
            }
        }

        private void HandleFinalBossConsumed() => TriggerRunComplete(RunEndReason.FinalBossConsumed);

        public void StartGame()
        {
            StartGame(_lastCharacter != null ? _lastCharacter : _defaultCharacter);
        }

        public void StartGame(CharacterData character)
        {
            FindAnyObjectByType<Systems.ScoreSystem>()?.ResetScore();
            SurvivalTime = 0f;
            _survivalTimeEventTimer = 0f;
            Time.timeScale = 1f; // GameOver/RunComplete 0'da bırakır, restart bunu açmazsa oyun donuk başlar
            ChangeState(GameState.Playing);

            if (character != null)
            {
                _lastCharacter = character;
                ApplyCharacter(character);
            }
        }

        private void ApplyCharacter(CharacterData character)
        {
            GameObject blob = GameObject.FindWithTag("Blob");
            if (blob == null) return;

            // Restart aynı blob instance'ını yeniden kullanır (sahne reload yok) — önceki run'dan
            // kalan silah/pasif bileşenlerini temizlemeden ApplyCharacter tekrar çağrılırsa
            // silah çiftlenir ve pasifler (örn. VacuumComponent.Reach) stack'lenir.
            ClearPreviousRunState(blob);
            ApplyMetaProgression(blob, character);

            // 2026-11-04: karaktere özel görünüm (Topik = yüzlü turuncu top); boşsa varsayılan küre.
            BlobVisual visual = blob.GetComponent<BlobVisual>();
            if (visual == null) visual = blob.AddComponent<BlobVisual>();
            visual.Apply(character.BlobVisualPrefab);
            ArmorShield.OnHead = character.ArmorOnHead; // Zırh kalkanı kafada mı (Fişek)
            if (character.SpeedTrail)
                blob.AddComponent<SpeedTrail>(); // Topik: rüzgar izi (eskisi ClearPreviousRunState'te kare sonunda silinir)
            WeaponVisual weaponVisual = blob.GetComponent<WeaponVisual>();
            if (weaponVisual == null) weaponVisual = blob.AddComponent<WeaponVisual>();
            // Ağaç dalı (G_Stick_*) görünümü: sadece Sopa varken ve vururken görünür.
            weaponVisual.Setup(visual.ModelRenderer, StickModel, true);
            weaponVisual.HideWhenIdle = true;

            // Karakterin silahı (Sopa = dal) ve avantajı: UpgradeSystem OnCharacterSelected'da verir.

            GameEvents.RaiseCharacterSelected(character);
        }

        private const string StickModel = "Stick"; // Resources/FX/Weapons/G_Stick_1..4

        // Destroy kare sonunda: başlangıç skill'i bu karede eskisini bulmasın diye önce ayrılır.
        private void DetachAndDestroy(GameObject go, GameObject blob)
        {
            if (go == blob) return;
            go.transform.SetParent(null);
            Destroy(go);
        }

        private void ClearPreviousRunState(GameObject blob)
        {
            // Hemen silinir: Mıknato'nun başlangıç Vakum'u aynı karede verilir, kare sonunda silinecek eskisini bulmasın.
            VacuumComponent oldVacuum = blob.GetComponent<VacuumComponent>();
            if (oldVacuum != null) DestroyImmediate(oldVacuum);

            // Sopa + skill'le kurulan Havai Fişek (ikisi de blob'un child'ı).
            foreach (StickWeapon oldStick in blob.GetComponentsInChildren<StickWeapon>())
                DetachAndDestroy(oldStick.gameObject, blob);
            foreach (WeaponBase oldWeapon in blob.GetComponentsInChildren<WeaponBase>())
                DetachAndDestroy(oldWeapon.gameObject, blob);
            foreach (HorseshoeWeapon oldNal in blob.GetComponentsInChildren<HorseshoeWeapon>())
                DetachAndDestroy(oldNal.gameObject, blob);
            foreach (TrashWeapon oldTrash in blob.GetComponentsInChildren<TrashWeapon>())
                DetachAndDestroy(oldTrash.gameObject, blob);

            // Skill bileşenleri hemen silinir: başlangıç skill'i (BlobSkills'e yazan Hız vb.) aynı karede yenisini kurar;
            // kare sonuna kalan eski bileşen (Kara Delik'in evrim anı zaman ölçeğini) yeni run'da bir kare daha yazabilir.
            DestroyNow<BlackHoleComponent>(blob);
            DestroyNow<SpeedVisual>(blob); // Hız kaykayı/roketi (Topik'in başlangıç Hız'ı aynı olayda yenisini kurar)
            DestroyNow<BlobSkills>(blob); // OnDestroy hız çarpanını ve ölüm kancasını sıfırlar
            DestroyNow<SlipTrail>(blob);
            DestroyNow<GroundQuake>(blob);
            DestroyNow<DigestGas>(blob);
            DestroyNow<ScrapOrbit>(blob); // Hurda Kalkanı (BlobHealth.AbsorbHit kancası OnDestroy'da bırakılır)
            DestroyNow<SplitDrops>(blob);
            BlobSkills.ResetStatics();
            DestroyNow<DizzyStars>(blob); // tekme yıldızları
            RemoveComponent<SpeedTrail>(blob);
            RemoveComponent<ArmorShield>(blob); // Zırh baloncuğu + dikenler (kalkan havuzunu ResetHealth sıfırlar)

            blob.GetComponent<BlobController>()?.ResetRunState();
            blob.GetComponent<BlobGrowth>()?.ResetGrowth();
            blob.GetComponent<BlobHealth>()?.ResetHealth();

            ResetBlobPosition(blob);
        }

        private static void DestroyNow<T>(GameObject blob) where T : Component
        {
            T component = blob.GetComponent<T>();
            if (component != null) DestroyImmediate(component);
        }

        private static void RemoveComponent<T>(GameObject blob) where T : Component
        {
            T component = blob.GetComponent<T>();
            if (component != null) Destroy(component);
        }

        // İlk StartGame'deki konum spawn noktasıdır; sonraki run'lar oraya döner.
        private void ResetBlobPosition(GameObject blob)
        {
            if (!_hasBlobSpawnPosition)
            {
                _blobSpawnPosition = blob.transform.position;
                _hasBlobSpawnPosition = true;
                return;
            }

            blob.transform.position = _blobSpawnPosition;
            Rigidbody rigidbody = blob.GetComponent<Rigidbody>();
            if (rigidbody == null) return;
            rigidbody.position = _blobSpawnPosition;
            rigidbody.linearVelocity = Vector3.zero;
        }

        // M22 (GDD §8): Market'te satın alınan kalıcı statlar her run başında (fresh start + restart)
        // uygulanır. ClearPreviousRunState'ten SONRA çağrılmalı — Reset*() metodları önce temiz tabana
        // dönmeli, meta bonusu ondan sonra üzerine binmeli (aksi halde restart'ta katlanır).
        private void ApplyMetaProgression(GameObject blob, CharacterData character)
        {
            MetaProgression meta = MetaProgression.Instance;
            float speedBonus = meta != null ? meta.SpeedBonus : 0f;
            float maxHealthBonus = meta != null ? meta.MaxHealthBonus : 0f;
            float massGainBonus = meta != null ? meta.MassGainBonus : 0f;
            float coinGainBonus = meta != null ? meta.CoinGainBonus : 0f;
            float xpBonus = meta != null ? meta.XpMultiplierBonus : 0f;

            blob.GetComponent<BlobController>()?.SetSpeedMultiplier(1f + speedBonus);

            if (maxHealthBonus > 0f)
                blob.GetComponent<BlobHealth>()?.IncreaseMaxHealth(maxHealthBonus);

            blob.GetComponent<BlobGrowth>()?.ApplyMetaBonuses(massGainBonus, xpBonus);

            float curse = meta != null ? meta.GetValue(PowerUps.Curse) : 0f;
            Systems.WaveController.Curse = curse;
            FindAnyObjectByType<Systems.ScoreSystem>()?.SetCoinGainMultiplier(1f + coinGainBonus + curse);

            // Güçlendiriciler (PowerUps): her run başında baştan yazılır.
            BlobHealth health = blob.GetComponent<BlobHealth>();
            if (health != null)
            {
                health.MetaArmor = meta != null ? meta.GetValue(PowerUps.Armor) : 0f;
                health.MetaRegenPerSecond = meta != null ? meta.GetValue(PowerUps.Regen) : 0f;
            }
            BlobConsumption consumption = blob.GetComponent<BlobConsumption>();
            if (consumption != null)
            {
                consumption.BiteResist = meta != null ? meta.GetValue(PowerUps.ThickSkin) : 0f;
                consumption.SetMouthScale(1f + (meta != null ? meta.GetValue(PowerUps.WideMouth) : 0f));
            }
            BlobController controller = blob.GetComponent<BlobController>();
            if (controller != null) controller.MetaSlowdownReduction = meta != null ? meta.GetValue(PowerUps.DigestResist) : 0f;
            PickupMagnet.Blob = blob.transform;
            PickupMagnet.Radius = meta != null ? meta.GetValue(PowerUps.Magnet) : 0f;
        }

        public void PauseGame()
        {
            if (CurrentState != GameState.Playing) return;
            ChangeState(GameState.Paused);
            Time.timeScale = 0f;
            GameEvents.RaiseGamePaused();
        }

        public void ResumeGame()
        {
            if (CurrentState != GameState.Paused && CurrentState != GameState.LevelUp) return;
            ChangeState(GameState.Playing);
            Time.timeScale = 1f;
            GameEvents.RaiseGameResumed();
        }

        // Duraklatma menüsünün "Devam" butonu: seviye atlama ekranı açıkken oyunu kart seçmeden sürdürmesin.
        public void ResumeFromPause()
        {
            if (CurrentState == GameState.Paused) ResumeGame();
        }

        // Duraklatma menüsünden "Ana Menü": run terk edilir (ödül/coin kredisi yok, ölüm sayılmaz). Dünya donuk kalır
        // (timeScale 0) — lobi arkasında düşman vurmasın; karakter seçilince StartGame her şeyi sıfırlar.
        public void ReturnToMenu()
        {
            if (CurrentState != GameState.Paused) return;
            ChangeState(GameState.Menu);
            Time.timeScale = 0f;
        }

        // Oyun sonu ekranından "Ana Menü": run zaten bitti (kredi MetaProgression'da verildi), sadece lobiye dönülür.
        public void ReturnToMenuFromRunEnd()
        {
            if (CurrentState != GameState.GameOver && CurrentState != GameState.RunComplete) return;
            ChangeState(GameState.Menu);
            Time.timeScale = 0f;
        }

        // Giriş ekranı (TitleScreen): run'ın her şeyi sıfırlanır (OnCharacterSelected dinleyicileri: şehir, düşman,
        // boss, coin...), blob varsayılan karakterle (Topik) başlangıçta durur. Menü durumunda kalır: blob hareket
        // etmez, düşman doğmaz, ama dünya akar (arabalar/yayalar) — arka plan canlı.
        public void EnterTitle()
        {
            if (CurrentState == GameState.Playing || CurrentState == GameState.LevelUp) return;
            ChangeState(GameState.Menu);
            Time.timeScale = 1f;
            FindAnyObjectByType<Systems.ScoreSystem>()?.ResetScore();
            SurvivalTime = 0f;
            if (_defaultCharacter != null) ApplyCharacter(_defaultCharacter);
        }

        // 2026-11-02: seviye atlama eskiden PauseGame kullanıyordu; artık duraklatma menüsü OnGamePaused'u
        // dinlediği için kart ekranının üstüne açılmasın diye ayrı bir state. OnGamePaused ateşlenmez.
        public void BeginLevelUp()
        {
            if (CurrentState != GameState.Playing) return;
            ChangeState(GameState.LevelUp);
            Time.timeScale = 0f;
        }

        public void TriggerGameOver()
        {
            // Run bittiyse (ölüm/zafer) ya da menüdeyse ikinci kez sayılmasın (FinishRun kredisi çiftlenir).
            if (CurrentState is GameState.GameOver or GameState.RunComplete or GameState.Menu) return;
            ChangeState(GameState.GameOver);
            Time.timeScale = 0f;
            GameEvents.RaiseGameOver();
        }

        // A17: final boss yutulunca ya da run-timeout'a ulaşılınca — normal GameOver'dan (ölüm)
        // bilinçli olarak ayrı bir state. UI tarafı (B18/Sprint 5) OnRunComplete'i dinleyip
        // kendi "run tamamlandı" ekranını gösterecek; bu issue sadece state/event kontratını kurar.
        public void TriggerRunComplete(RunEndReason reason)
        {
            if (CurrentState != GameState.Playing) return;
            ChangeState(GameState.RunComplete);
            Time.timeScale = 0f;
            GameEvents.RaiseRunComplete(reason);
        }

        private void ChangeState(GameState newState)
        {
            CurrentState = newState;

#if UNITY_EDITOR
            Debug.Log($"[GameManager] State: {newState}");
#endif
        }

        // Arka plana atılınca (veya iOS'ta bildirim/kontrol merkezi çekilince) oyun duraklar.
        // 2026-11-02: eskiden de duruyordu ama devam ettirecek hiçbir UI yoktu — oyun dönüşte donuk kalıyordu.
        // Artık PauseMenu OnGamePaused'u dinleyip "Devam" butonunu gösteriyor; otomatik devam bilinçli olarak yok.
        private void OnApplicationPause(bool paused)
        {
            if (paused) PauseGame();
        }

        private void OnApplicationFocus(bool hasFocus)
        {
#if !UNITY_EDITOR
            if (!hasFocus) PauseGame();
#endif
        }

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }
    }
}
