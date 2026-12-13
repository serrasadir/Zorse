using System;
using BlobSurvivor.Core;

using UnityEngine;

namespace BlobSurvivor.Systems.Meta
{
    // Yarım kalan run (uygulama kapandı, şarj bitti): run sürerken skor + coin birkaç saniyede bir ve arka plana düşerken
    // PlayerPrefs'e yazılır; run normal biterse ya da terk edilirse (Ana Menü) silinir. Sonraki açılışta kayıt varsa run
    // ölüm gibi kapanır: rekor (ScoreSystem Awake'ten önce), coin'in ölüm payı kasaya + run sayısı (MetaProgression),
    // toplam coin sayacı (AchievementTracker). Run kaldığı yerden devam etmez.
    public class RunRecovery : MonoBehaviour
    {
        private const string Key = "pending_run";
        private const string HighScoreKey = "HighScore"; // ScoreSystem ile aynı
        private const float Interval = 5f;

        [Serializable]
        private class Record
        {
            public int score, coins;
        }

        private static int s_creditCoins, s_counterCoins; // önceki oturumdan kalan, bir kez alınır
        public static int RecoveredCoins { get; private set; }

        // Kasaya girecek coin (ölüm payı MetaProgression'da); bir kez döner.
        public static int TakeCreditCoins()
        {
            int c = s_creditCoins;
            s_creditCoins = 0;
            return c;
        }

        // Toplam coin rozeti sayacına eklenecek; bir kez döner.
        public static int TakeCounterCoins()
        {
            int c = s_counterCoins;
            s_counterCoins = 0;
            return c;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Settle()
        {
            s_creditCoins = s_counterCoins = 0;
            RecoveredCoins = 0;
            string json = PlayerPrefs.GetString(Key, "");
            if (string.IsNullOrEmpty(json)) return;
            PlayerPrefs.DeleteKey(Key);
            Record r = null;
            try { r = JsonUtility.FromJson<Record>(json); } catch (ArgumentException) { }
            if (r != null)
            {
                if (r.score > PlayerPrefs.GetInt(HighScoreKey, 0)) PlayerPrefs.SetInt(HighScoreKey, r.score);
                s_creditCoins = s_counterCoins = RecoveredCoins = Mathf.Max(0, r.coins);
            }
            PlayerPrefs.Save();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Create()
        {
            var go = new GameObject("RunRecovery");
            DontDestroyOnLoad(go);
            go.AddComponent<RunRecovery>();
        }

        private ScoreSystem _score;
        private float _timer;
        private bool _saved;

        private void OnEnable()
        {
            GameEvents.OnGameOver += Clear;
            GameEvents.OnRunComplete += OnRunComplete;
        }

        private void OnDisable()
        {
            GameEvents.OnGameOver -= Clear;
            GameEvents.OnRunComplete -= OnRunComplete;
        }

        private void OnRunComplete(RunEndReason _) => Clear();

        private void Update()
        {
            _timer -= Time.unscaledDeltaTime;
            if (_timer > 0f) return;
            _timer = Interval;
            if (InRun()) Write();
            else if (_saved) Clear(); // Ana Menü: run terk edildi
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused && InRun()) Write();
        }

        private void OnApplicationFocus(bool focus)
        {
            if (!focus && InRun()) Write();
        }

#if UNITY_EDITOR
        // Editor'da Play'i run ortasında durdurmak yarım run sayılmasın (yoksa her Play'de coin/run eklenir).
        private void OnApplicationQuit() => Clear();
#endif

        private static bool InRun()
        {
            GameManager gm = GameManager.Instance;
            if (gm == null) return false;
            GameState s = gm.CurrentState;
            return s == GameState.Playing || s == GameState.Paused || s == GameState.LevelUp;
        }

        private void Write()
        {
            if (_score == null) _score = FindAnyObjectByType<ScoreSystem>(); // sahne değişince yeniden
            if (_score == null || (_score.CurrentScore <= 0 && _score.Coins <= 0)) return;
            var r = new Record { score = _score.CurrentScore, coins = _score.Coins };
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(r));
            PlayerPrefs.Save();
            _saved = true;
        }

        private void Clear()
        {
            if (!_saved) return;
            PlayerPrefs.DeleteKey(Key);
            PlayerPrefs.Save();
            _saved = false;
        }
    }
}
