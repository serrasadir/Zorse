using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using BlobSurvivor.Core;
using BlobSurvivor.Data;
using BlobSurvivor.Entities.Blob;
using BlobSurvivor.Systems.Meta;
using BlobSurvivor.UI;

namespace BlobSurvivor.Systems.Social
{
    [Serializable]
    public class AchievementSaveData
    {
        public List<string> unlocked = new List<string>();
        public List<string> wonWith = new List<string>(); // kazanılan karakterler (CharacterData.SaveId)
        public int pedestrians, cars, coins, gasKills, slips, carts, hoverCars;
        public long bestWinCentis; // en hızlı kazanma (salise), 0 = yok
    }

    // Rozet koşullarını oyun olaylarından sayar, Game Center'a (ISocialService) rozet ve skor gönderir.
    // Açılan rozetler ve toplam sayaçlar yerelde (achievements.json) tutulur; Game Center'a girişte hepsi
    // tekrar gönderilir (çevrimdışı açılanlar kaybolmaz). Sahne kurulumu gerekmez: HUD olan sahnede kendini kurar.
    public class AchievementTracker : MonoBehaviour
    {
        public static AchievementTracker Instance { get; private set; }

        private const string FileName = "achievements.json";
        private string FilePath => Path.Combine(Application.persistentDataPath, FileName);

        private ISocialService _service;
        private AchievementSaveData _data = new AchievementSaveData();
        private bool _dirty;

        private ScoreSystem _score;
        private CharacterData[] _characters;

        // Run içi
        private string _character;
        private int _policeEaten;
        private float _lastHealth = -1f, _lastHealthRatio = 1f, _lastDamageTime;
        private bool _runEnded, _wonThisRun;
        private int _pedestriansThisRun;
        private Transform _blob;
        private Vector3 _stillAnchor;
        private float _stillSince;
        private readonly float[] _defeatTimes = new float[Achievements.ComboCount]; // son devrilenlerin zamanı (halka)
        private int _defeatIndex;

        private static bool s_sceneHooked;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            // Harita değişince (MapSelection.Switch → LoadScene) yeni sahnede de kurulsun: AfterSceneLoad sadece ilk sahnede çalışır.
            if (!s_sceneHooked) { s_sceneHooked = true; UnityEngine.SceneManagement.SceneManager.sceneLoaded += (_, __) => Install(); }
            if (FindAnyObjectByType<AchievementTracker>() != null) return;
            if (FindAnyObjectByType<HUDController>(FindObjectsInactive.Include) == null) return;
            new GameObject("AchievementTracker").AddComponent<AchievementTracker>();
        }

        private void Awake()
        {
            Instance = this;
#if UNITY_IOS && !UNITY_EDITOR
            _service = new GameCenterService();
#else
            _service = new OfflineSocialService();
#endif
            Load();
        }

        private void Start()
        {
            _score = FindAnyObjectByType<ScoreSystem>();
            LobbyPanel lobby = FindAnyObjectByType<LobbyPanel>(FindObjectsInactive.Include);
            _characters = lobby != null ? lobby.Characters : null;
            if (MetaProgression.Instance != null) MetaProgression.Instance.Changed += CheckAllCharacters;
            CheckAllCharacters();
            if (MapsWon() >= MapSelection.Count) Unlock(Achievements.WorldTour); // güncellemeden önce kazanılmış haritalar
            _service.Authenticate(OnAuthenticated);
        }

        private void OnDestroy()
        {
            if (MetaProgression.Instance != null) MetaProgression.Instance.Changed -= CheckAllCharacters;
            Save();
            if (Instance == this) Instance = null;
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused) Save();
        }

        private void OnEnable()
        {
            GameEvents.OnCharacterSelected += OnRunStarted;
            GameEvents.OnHealthChanged += OnHealthChanged;
            GameEvents.OnSurvivalTimeUpdated += OnSurvivalTime;
            GameEvents.OnBlobTierChanged += OnTierChanged;
            GameEvents.OnEnemyDefeated += OnEnemyDefeated;
            GameEvents.OnFinalBossConsumed += OnFinalBossConsumed;
            GameEvents.OnGasKill += OnGasKill;
            GameEvents.OnEnemySlipped += OnEnemySlipped;
            GameEvents.OnUpgradeApplied += OnUpgradeApplied;
            GameEvents.OnTransformation += OnTransformation;
            GameEvents.OnVehicleEaten += OnVehicleEaten;
            GameEvents.OnBigObjectEaten += OnBigObjectEaten;
            GameEvents.OnPedestrianEaten += OnPedestrianEaten;
            GameEvents.OnGameOver += OnGameOver;
            GameEvents.OnRunComplete += OnRunComplete;
        }

        private void OnDisable()
        {
            GameEvents.OnCharacterSelected -= OnRunStarted;
            GameEvents.OnHealthChanged -= OnHealthChanged;
            GameEvents.OnSurvivalTimeUpdated -= OnSurvivalTime;
            GameEvents.OnBlobTierChanged -= OnTierChanged;
            GameEvents.OnEnemyDefeated -= OnEnemyDefeated;
            GameEvents.OnFinalBossConsumed -= OnFinalBossConsumed;
            GameEvents.OnGasKill -= OnGasKill;
            GameEvents.OnEnemySlipped -= OnEnemySlipped;
            GameEvents.OnUpgradeApplied -= OnUpgradeApplied;
            GameEvents.OnTransformation -= OnTransformation;
            GameEvents.OnVehicleEaten -= OnVehicleEaten;
            GameEvents.OnBigObjectEaten -= OnBigObjectEaten;
            GameEvents.OnPedestrianEaten -= OnPedestrianEaten;
            GameEvents.OnGameOver -= OnGameOver;
            GameEvents.OnRunComplete -= OnRunComplete;
        }

        // ---------------------------------------------------------------- lobi ve profil

        // Giriş durumu değişince (ana ekrandaki profil çipi ve Rozetler sayfası tazelenir).
        public event Action SignInChanged;

        public bool IsSignedIn => _service.IsAuthenticated;
        public string PlayerName => _service.PlayerName;
        public string PlayerId => _service.PlayerId;
        public Texture2D Avatar => _service.Avatar;
        public int UnlockedCount => _data.unlocked.Count;
        public int BestScore => _score != null ? _score.HighScore : 0;
        public float BestWinSeconds => _data.bestWinCentis / 100f; // 0 = henüz kazanılmadı
        public bool IsUnlocked(string id) => _data.unlocked.Contains(id);

        // Rozetler sayfası: run'lar arası sayaçlı rozetin değeri (hedef AchievementCatalog'da); sayaçsızsa -1.
        public int CounterFor(string id)
        {
            switch (id)
            {
                case Achievements.Pedestrians: case Achievements.Pedestrians2: return _data.pedestrians;
                case Achievements.Cars: case Achievements.Cars2: return _data.cars;
                case Achievements.Coins: case Achievements.Coins2: return _data.coins;
                case Achievements.GasKills: return _data.gasKills;
                case Achievements.SlipDogs: return _data.slips;
                case Achievements.WinAll: return _data.wonWith.Count;
                case Achievements.Carts: return _data.carts;
                case Achievements.HoverCars: return _data.hoverCars;
                case Achievements.WorldTour: return MapsWon();
                default: return -1;
            }
        }

        public void ShowAchievements() => WithLogin(_service.ShowAchievements);
        public void ShowLeaderboards() => WithLogin(_service.ShowLeaderboards);
        public void ShowProfile() => WithLogin(_service.ShowProfile);
        public void ShowAddFriends() => WithLogin(_service.ShowAddFriends);
        public void SignIn() => WithLogin(() => { });

        // Game Center ekranı açılamadı (giriş yok ya da reddedildi; Editor'da hep): menü Rozetler sayfasını açar.
        public event Action Unavailable;

        // Açılışta girişi atlayan oyuncu düğmeye basınca tekrar sorulur. iOS reddedilen girişi aynı oturumda
        // bir daha göstermez; o zaman Unavailable (Rozetler sayfası Ayarlar → Game Center yolunu yazar).
        private void WithLogin(Action show)
        {
            if (_service.IsAuthenticated) { show(); return; }
            _service.Authenticate(ok =>
            {
                OnAuthenticated(ok);
                if (ok) show();
                else Unavailable?.Invoke();
            });
        }

        private void OnAuthenticated(bool ok)
        {
            SignInChanged?.Invoke();
            if (!ok) return;
            foreach (string id in _data.unlocked) _service.UnlockAchievement(id);
            ReportTotals();
            if (_score != null) _service.ReportScore(Leaderboards.HighScore, _score.HighScore);
            if (_data.bestWinCentis > 0) _service.ReportScore(Leaderboards.FastestWin, _data.bestWinCentis);
        }

        // ---------------------------------------------------------------- olaylar

        private static float SurvivalTime => GameManager.Instance != null ? GameManager.Instance.SurvivalTime : 0f;

        private void OnRunStarted(CharacterData character)
        {
            _character = character != null ? character.SaveId : null;
            _policeEaten = 0;
            // Run başı can olayları (ResetHealth, Market canı) bu olaydan önce gelir: ilk hasar
            // başlangıç sanılıp kaçmasın diye taban şimdiki can.
            GameObject blob = GameObject.FindWithTag("Blob");
            BlobHealth health = blob != null ? blob.GetComponent<BlobHealth>() : null;
            _lastHealth = health != null ? health.CurrentHealth : -1f;
            _lastHealthRatio = 1f;
            _lastDamageTime = 0f;
            _runEnded = false;
            _pedestriansThisRun = 0;
            _blob = blob != null ? blob.transform : null;
            _stillAnchor = _blob != null ? _blob.position : Vector3.zero;
            _stillSince = 0f;
            Array.Fill(_defeatTimes, float.NegativeInfinity);
            _defeatIndex = 0;
            _wonThisRun = false;
        }

        private void OnHealthChanged(float current, float max)
        {
            if (_lastHealth >= 0f && current < _lastHealth - 0.01f) _lastDamageTime = SurvivalTime;
            _lastHealth = current;
            _lastHealthRatio = max > 0f ? current / max : 1f;
        }

        private void OnSurvivalTime(float t)
        {
            if (t - _lastDamageTime >= Achievements.NoDamageSeconds) Unlock(Achievements.NoDamage);
            if (_blob != null)
            {
                Vector3 p = _blob.position;
                if ((p - _stillAnchor).sqrMagnitude > Achievements.StatueMoveSqr) { _stillAnchor = p; _stillSince = t; }
                else if (t - _stillSince >= Achievements.StatueSeconds) Unlock(Achievements.Statue);
            }
        }

        private void OnTierChanged(BlobTier tier)
        {
            if (tier >= BlobTier.Colossal) Unlock(Achievements.ReachDev);
        }

        private void OnEnemyDefeated(EnemyData data, bool eaten)
        {
            if (data == null) return;
            // Toplu Taşıma: halkadaki en eski devrilme ComboSeconds içindeyse son ComboCount düşman o sürede gitti.
            float now = SurvivalTime;
            _defeatTimes[_defeatIndex] = now;
            _defeatIndex = (_defeatIndex + 1) % _defeatTimes.Length;
            if (now - _defeatTimes[_defeatIndex] <= Achievements.ComboSeconds) Unlock(Achievements.Combo);
            // Boss, köpek ve özel polis rozetleri şehre özel; Karakol Kahvaltısı her haritanın polisini sayar.
            bool city = MapTheme.Kind == MapKind.City;
            if (data.PreventConsumption) // boss; final boss OnFinalBossConsumed'da
            {
                if (city && !data.RequiresConsumptionToDie) Unlock(Achievements.Tank);
                return;
            }
            if (!eaten) return;
            if (data.IsSwarm) { if (city) Unlock(Achievements.RobotDog); return; }

            if (++_policeEaten >= Achievements.PoliceFeastTarget) Unlock(Achievements.PoliceFeast);
            if (!city) return;
            if (data.FrontShieldHalfAngle > 0f) Unlock(Achievements.RiotPolice);
            if (data.DashRange > 0f) Unlock(Achievements.MotorPolice);
        }

        private void OnFinalBossConsumed() =>
            Unlock(MapTheme.Kind == MapKind.Medieval ? Achievements.Dragon
                : MapTheme.Kind == MapKind.Future ? Achievements.Gunship : Achievements.Helicopter);

        private void OnGasKill() => Count(ref _data.gasKills, Achievements.GasKillsTarget, Achievements.GasKills);
        private void OnEnemySlipped(EnemyData data)
        {
            if (data != null && data.IsSwarm && MapTheme.Kind == MapKind.City)
                Count(ref _data.slips, Achievements.SlipDogsTarget, Achievements.SlipDogs);
        }

        private void OnVehicleEaten()
        {
            Count(ref _data.cars, Achievements.CarsTarget, Achievements.Cars);
            if (_data.cars >= Achievements.Cars2Target) Unlock(Achievements.Cars2);
            if (MapTheme.Kind == MapKind.Medieval) Count(ref _data.carts, Achievements.CartsTarget, Achievements.Carts);
            else if (MapTheme.Kind == MapKind.Future) Count(ref _data.hoverCars, Achievements.HoverCarsTarget, Achievements.HoverCars);
        }

        // Kale suru: Crownreach'te Giant duvar/kule/kapı parçası (kale bölgesi ve kale kapısı). Kontrol noktası: Vesper Coil kapısı.
        private void OnBigObjectEaten(string objName, BlobTier tier)
        {
            if (MapTheme.Kind == MapKind.Medieval)
            {
                if (tier >= BlobTier.Giant && (objName.StartsWith("wall") || objName.StartsWith("gate") || objName.StartsWith("tower")))
                    Unlock(Achievements.CastleWall);
            }
            else if (MapTheme.Kind == MapKind.Future && objName.StartsWith("Checkpoint")) Unlock(Achievements.Checkpoint);
        }
        private void OnPedestrianEaten()
        {
            _pedestriansThisRun++;
            Count(ref _data.pedestrians, Achievements.PedestriansTarget, Achievements.Pedestrians);
            if (_data.pedestrians >= Achievements.Pedestrians2Target) Unlock(Achievements.Pedestrians2);
        }

        private void OnUpgradeApplied(UpgradeData data, int level)
        {
            if (data == null) return;
            if (data.Id == "kara_delik") Unlock(Achievements.BlackHole);
            else if (data.Id == "bolunme") Unlock(Achievements.Split);
            if (IsFullyLoaded()) Unlock(Achievements.FullyLoaded);
        }

        private static bool IsFullyLoaded()
        {
            UpgradeSystem upgrades = UpgradeSystem.Instance;
            if (upgrades == null) return false;
            if (upgrades.OwnedActives.Count < upgrades.ActiveSlots || upgrades.OwnedPassives.Count < upgrades.PassiveSlots) return false;
            foreach (UpgradeData u in upgrades.OwnedActives) if (upgrades.GetLevel(u) < u.MaxLevel) return false;
            foreach (UpgradeData u in upgrades.OwnedPassives) if (upgrades.GetLevel(u) < u.MaxLevel) return false;
            return true;
        }

        private void OnTransformation(string title, string sub)
        {
            if (title == FerrisWheelForm.BannerTitle || title == FerrisWheelForm.WindmillTitle) Unlock(Achievements.FerrisWheel);
        }

        private void OnGameOver() => EndRun(false);
        private void OnRunComplete(RunEndReason reason) => EndRun(true);

        private void EndRun(bool won)
        {
            if (_runEnded) return;
            _runEnded = true;
            _wonThisRun = won;
            float time = SurvivalTime;

            Unlock(Achievements.FirstRun);
            if (!won && time < Achievements.QuickDeathSeconds) Unlock(Achievements.QuickDeath);

            if (_score != null)
            {
                _service.ReportScore(Leaderboards.HighScore, _score.CurrentScore);
                Count(ref _data.coins, Achievements.CoinsTarget, Achievements.Coins, _score.Coins);
                if (_data.coins >= Achievements.Coins2Target) Unlock(Achievements.Coins2);
            }

            if (won)
            {
                Unlock(Achievements.FirstWin);
                long centis = (long)Math.Round(time * 100.0);
                if (centis > 0 && (_data.bestWinCentis == 0 || centis < _data.bestWinCentis)) _data.bestWinCentis = centis;
                _service.ReportScore(Leaderboards.FastestWin, centis);

                if (!string.IsNullOrEmpty(_character))
                {
                    if (!_data.wonWith.Contains(_character)) _data.wonWith.Add(_character);
                    Unlock(Achievements.WinWith(_character));
                }
                if (WonWithAll()) Unlock(Achievements.WinAll);
                if (_lastHealthRatio < Achievements.LastBiteHealth) Unlock(Achievements.LastBite);
                if (_pedestriansThisRun == 0) Unlock(Achievements.NoPedestrians);
            }
            if (MapsWon() >= MapSelection.Count) Unlock(Achievements.WorldTour);

            CheckAllCharacters();
            ReportTotals();
            _dirty = true;
            Save();
        }

        // Kazanılmış harita sayısı (MetaProgression.wonMaps; run sonu dinleyici sırası belirsiz olduğundan açık harita
        // bu run kazanıldıysa ayrıca sayılır).
        private int MapsWon()
        {
            MetaProgression meta = MetaProgression.Instance;
            int current = MapSelection.CurrentIndex, won = 0;
            for (int i = 0; i < MapSelection.Count; i++)
                if ((i == current && _runEnded && _wonThisRun) || (meta != null && meta.IsMapWon(MapSelection.SceneName(i)))) won++;
            return won;
        }

        private bool WonWithAll()
        {
            if (_characters == null || _characters.Length == 0) return false;
            foreach (CharacterData c in _characters)
                if (c != null && !_data.wonWith.Contains(c.SaveId)) return false;
            return true;
        }

        private void CheckAllCharacters()
        {
            MetaProgression meta = MetaProgression.Instance;
            if (meta == null || _characters == null || _characters.Length == 0) return;
            foreach (CharacterData c in _characters)
                if (c != null && !meta.IsCharacterUnlocked(c)) return;
            Unlock(Achievements.AllCharacters);
        }

        // Toplam sayaçların ilerlemesi (Game Center'da çubuk olarak görünür).
        private void ReportTotals()
        {
            if (!_service.IsAuthenticated) return;
            Progress(Achievements.Pedestrians, _data.pedestrians, Achievements.PedestriansTarget);
            Progress(Achievements.Cars, _data.cars, Achievements.CarsTarget);
            Progress(Achievements.Coins, _data.coins, Achievements.CoinsTarget);
            Progress(Achievements.Pedestrians2, _data.pedestrians, Achievements.Pedestrians2Target);
            Progress(Achievements.Cars2, _data.cars, Achievements.Cars2Target);
            Progress(Achievements.Coins2, _data.coins, Achievements.Coins2Target);
            Progress(Achievements.GasKills, _data.gasKills, Achievements.GasKillsTarget);
            Progress(Achievements.SlipDogs, _data.slips, Achievements.SlipDogsTarget);
            Progress(Achievements.Carts, _data.carts, Achievements.CartsTarget);
            Progress(Achievements.HoverCars, _data.hoverCars, Achievements.HoverCarsTarget);
            Progress(Achievements.WorldTour, MapsWon(), MapSelection.Count);
            if (_characters != null && _characters.Length > 0)
                Progress(Achievements.WinAll, _data.wonWith.Count, _characters.Length);
        }

        private void Progress(string id, int value, int target)
        {
            if (!_data.unlocked.Contains(id) && value > 0) _service.ReportProgress(id, 100.0 * value / target);
        }

        // ---------------------------------------------------------------- kayıt

        private void Count(ref int counter, int target, string id, int delta = 1)
        {
            if (delta <= 0) return;
            counter += delta;
            _dirty = true;
            if (counter >= target) Unlock(id);
        }

        private void Unlock(string id)
        {
            if (string.IsNullOrEmpty(id) || _data.unlocked.Contains(id)) return;
            _data.unlocked.Add(id);
            _dirty = true;
            _service.UnlockAchievement(id);
        }

        private void Save()
        {
            if (!_dirty) return;
            _dirty = false;
            try
            {
                SafeJsonFile.Write(FilePath, JsonUtility.ToJson(_data));
            }
            catch (Exception e)
            {
                EditorWarning($"Kayıt yazılamadı: {e.Message}");
            }
        }

        private void Load()
        {
            if (!SafeJsonFile.TryRead(FilePath, out AchievementSaveData loaded, m => EditorWarning(m))) { AddRecoveredCoins(); return; }
            _data = loaded;
            _data.unlocked ??= new List<string>();
            _data.wonWith ??= new List<string>();
            AddRecoveredCoins();
        }

        // Yarım kalan run'ın coin'i toplam coin rozetlerine (dosya yoksa da çağrılır: Load'un başında dönülür).
        private void AddRecoveredCoins()
        {
            int coins = Meta.RunRecovery.TakeCounterCoins();
            Count(ref _data.coins, Achievements.CoinsTarget, Achievements.Coins, coins);
            if (_data.coins >= Achievements.Coins2Target) Unlock(Achievements.Coins2);
        }

        [System.Diagnostics.Conditional("UNITY_EDITOR")]
        private static void EditorWarning(string message) => Debug.LogWarning($"[AchievementTracker] {message}");
    }
}
