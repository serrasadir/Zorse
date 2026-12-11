using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BlobSurvivor.Core
{
    // Time.timeScale'in tek sahibi. Her ağır çekim/duraklatma kendi adına bir hız ister, bitince bırakır;
    // geçerli hız isteklerin en yavaşıdır (yoksa 1). Biri bitince ötekinin ağır çekimini kesmez.
    // Time.timeScale'e başka yerden yazma.
    public static class SlowMotion
    {
        private static readonly Dictionary<object, float> s_requests = new Dictionary<object, float>();

        // Duraklatma ya da başka bir ağır çekim sürüyor mu.
        public static bool Active => s_requests.Count > 0;

        public static void Request(object owner, float scale)
        {
            s_requests[owner] = scale;
            Apply();
        }

        public static void Release(object owner)
        {
            if (s_requests.Remove(owner)) Apply();
        }

        // Run başı / sahne yüklenince: yarıda kalan bütün istekler düşer.
        public static void ReleaseAll()
        {
            s_requests.Clear();
            Apply();
        }

        private static void Apply()
        {
            float scale = 1f;
            foreach (float s in s_requests.Values)
                if (s < scale) scale = s;
            Time.timeScale = scale;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Init() => SceneManager.sceneLoaded += (_, _) => ReleaseAll();
    }
}
