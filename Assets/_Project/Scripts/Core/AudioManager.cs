using UnityEngine;

namespace BlobSurvivor.Core
{
    // Ses: arka plan döngüsü (şimdilik yağmur; müzik gelince aynı kanal). Efekt sesi henüz yok.
    // Kendiliğinden kurulur (sahne objesi yok). Seviyeler GameSettings'ten (Müzik / Efekt), değişince anında uygulanır.
    // Açılış videosu oynarken (StudioSplash) arka plan bekler, video bitince yavaşça açılır.
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        private const string AmbiencePath = "Audio/Ambience/RainLoop";
        private const float AmbienceLevel = 0.6f;   // tam müzik sesinde yağmurun seviyesi
        private const float FadeInTime = 2.5f;

        private AudioSource _ambience;
        private float _fade;       // 0→1, açılış sonrası
        private int _holds;        // açılış ekranı gibi bekletenler

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Create()
        {
            var go = new GameObject("AudioManager");
            DontDestroyOnLoad(go);
            Instance = go.AddComponent<AudioManager>();
        }

        private void Awake()
        {
            _ambience = gameObject.AddComponent<AudioSource>();
            _ambience.clip = Resources.Load<AudioClip>(AmbiencePath);
            _ambience.loop = true;
            _ambience.playOnAwake = false;
            _ambience.spatialBlend = 0f;
            _ambience.priority = 0;

            GameSettings.Changed += ApplyVolumes;
        }

        private void OnDestroy() => GameSettings.Changed -= ApplyVolumes;

        // Açılış ekranı başında Hold, bitince Release çağırır.
        public void Hold() => _holds++;
        public void Release() => _holds = Mathf.Max(0, _holds - 1);

        private void Update()
        {
            if (_holds > 0 || _ambience.clip == null || _fade >= 1f) return;
            if (!_ambience.isPlaying) _ambience.Play();
            _fade = Mathf.Min(1f, _fade + Time.unscaledDeltaTime / FadeInTime);
            ApplyVolumes();
        }

        private void ApplyVolumes()
        {
            _ambience.volume = AmbienceLevel * GameSettings.MusicVolume * _fade * _fade;
        }
    }
}
