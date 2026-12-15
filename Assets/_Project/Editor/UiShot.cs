using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using BlobSurvivor.UI;

namespace BlobSurvivor.EditorTools
{
    // Claude'un arayüz kontrolü: Temp/ui.request'e satır satır komut yazılır, sırayla (Play Mode'da da) çalışır,
    // sonuç Temp/ui.done'a eklenir. Komutlar: play · stop · wait <sn> · menu <Tools yolu> · page <Home|Characters|
    // Market|Profile|Guide> · click <obje adı> · gameover · win · levelup (kart ekranı) · shot <genişlik> <yükseklik> <dosya.png> (kök overlay canvas'ları
    // verilen çözünürlükte bir kameraya çizip Temp/<dosya>'ya yazar; dik/yan ekran ölçeklemesi boyuta göre).
    [InitializeOnLoad]
    internal static class UiShot
    {
        private const string RequestPath = "Temp/ui.request";
        private const string DonePath = "Temp/ui.done";
        private static double s_next, s_waitUntil;

        static UiShot() => EditorApplication.update += Poll;

        private static void Poll()
        {
            double now = EditorApplication.timeSinceStartup;
            if (now < s_next || now < s_waitUntil) return;
            s_next = now + 0.25;
            if (!File.Exists(RequestPath) || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            if (EditorApplication.isPlayingOrWillChangePlaymode != EditorApplication.isPlaying) return; // mod değişiyor

            var lines = new List<string>(File.ReadAllLines(RequestPath));
            while (lines.Count > 0 && lines[0].Trim().Length == 0) lines.RemoveAt(0);
            if (lines.Count == 0) { File.Delete(RequestPath); File.AppendAllText(DonePath, "DONE\n"); return; }
            string line = lines[0].Trim();
            lines.RemoveAt(0);
            File.WriteAllLines(RequestPath, lines); // önce yaz: play/refresh domain'i yeniden yükler
            string result;
            try { result = Run(line); }
            catch (System.Exception e) { result = $"HATA\t{line}\t{e.Message}"; }
            File.AppendAllText(DonePath, result + "\n");
        }

        private static string Run(string line)
        {
            string[] p = line.Split(new[] { ' ' }, 2);
            string arg = p.Length > 1 ? p[1].Trim() : "";
            switch (p[0])
            {
                case "play":
                    SessionState.SetBool(BlobSurvivor.UI.StudioSplash.SkipKey, true); // açılış videosu atlanır
                    EditorApplication.isPlaying = true;
                    return "OK\tplay";
                case "stop": EditorApplication.isPlaying = false; return "OK\tstop";
                case "wait":
                    s_waitUntil = EditorApplication.timeSinceStartup + float.Parse(arg, System.Globalization.CultureInfo.InvariantCulture);
                    return $"OK\twait {arg}";
                case "menu": return $"{(EditorApplication.ExecuteMenuItem(arg) ? "OK" : "YOK")}\tmenu {arg}";
                case "page":
                    var lobby = Object.FindAnyObjectByType<LobbyPanel>(FindObjectsInactive.Include);
                    if (lobby == null) return "YOK\tLobbyPanel";
                    lobby.ShowPage((LobbyPanel.Page)System.Enum.Parse(typeof(LobbyPanel.Page), arg));
                    return $"OK\tpage {arg}";
                case "click":
                    foreach (Button b in Object.FindObjectsByType<Button>(FindObjectsSortMode.None))
                        if (b.name == arg && b.isActiveAndEnabled) { b.onClick.Invoke(); return $"OK\tclick {arg}"; }
                    return $"YOK\tclick {arg}";
                case "gameover": BlobSurvivor.Core.GameManager.Instance.TriggerGameOver(); return "OK\tgameover";
                case "levelup": BlobSurvivor.Core.GameEvents.RaiseLevelUp(2); return "OK\tlevelup"; // kart ekranı
                case "boss": // "boss <can> <max> [final]": HUD boss barı (sadece olaylar, boss doğmaz)
                    string[] h = arg.Split(' ');
                    float cur = float.Parse(h[0], System.Globalization.CultureInfo.InvariantCulture);
                    float max = float.Parse(h[1], System.Globalization.CultureInfo.InvariantCulture);
                    if (cur >= max) BlobSurvivor.Core.GameEvents.RaiseBossSpawned("TANK", h.Length > 2);
                    BlobSurvivor.Core.GameEvents.RaiseBossHealthChanged(cur, max);
                    return $"OK\tboss {arg}";
                case "win":
                    BlobSurvivor.Core.GameManager.Instance.TriggerRunComplete(default);
                    return "OK\twin";
                case "shot":
                    string[] a = arg.Split(' ');
                    return Shot(int.Parse(a[0]), int.Parse(a[1]), "Temp/" + a[2]);
                default: return $"BİLİNMİYOR\t{line}";
            }
        }

        private static string Shot(int width, int height, string path)
        {
            var canvases = new List<Canvas>();
            foreach (Canvas c in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))
                if (c.isRootCanvas && c.renderMode == RenderMode.ScreenSpaceOverlay && c.isActiveAndEnabled) canvases.Add(c);
            canvases.Sort((x, y) => x.sortingOrder.CompareTo(y.sortingOrder));

            var rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
            var camGo = new GameObject("UiShotCamera") { hideFlags = HideFlags.HideAndDontSave };
            camGo.transform.position = new Vector3(0f, -50000f, 0f); // Default katmanlı canvas varsa dünya kadraja girmesin
            var cam = camGo.AddComponent<Camera>();
            cam.enabled = false;
            cam.orthographic = true;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            cam.targetTexture = rt;
            cam.nearClipPlane = 0.01f;
            cam.farClipPlane = 100f;
            int mask = 0;
            foreach (Canvas c in canvases) mask |= 1 << c.gameObject.layer;
            cam.cullingMask = mask;

            // Ekran yönü Game görünümüne değil çekim boyuna göre (AdaptiveCanvasScaler ile aynı kural).
            bool landscape = width > height;
            var scalers = new List<(CanvasScaler s, Vector2 res, float match, bool adaptive)>();
            for (int i = 0; i < canvases.Count; i++)
            {
                Canvas c = canvases[i];
                CanvasScaler s = c.GetComponent<CanvasScaler>();
                var adaptive = c.GetComponent<AdaptiveCanvasScaler>();
                if (s != null && s.uiScaleMode == CanvasScaler.ScaleMode.ScaleWithScreenSize)
                {
                    scalers.Add((s, s.referenceResolution, s.matchWidthOrHeight, adaptive != null && adaptive.enabled));
                    if (adaptive != null) adaptive.enabled = false;
                    s.referenceResolution = landscape ? new Vector2(1920f, AdaptiveCanvasScaler.LandscapeHeight) : new Vector2(1080f, 1920f);
                    s.matchWidthOrHeight = landscape ? 1f : 0f;
                }
                c.renderMode = RenderMode.ScreenSpaceCamera;
                c.worldCamera = cam;
                c.planeDistance = 50f - i; // sıralama: sonraki üstte
            }

            try
            {
                for (int k = 0; k < 3; k++) Canvas.ForceUpdateCanvases(); // iç içe layout'lar otursun
                // URP: Camera.Render, Game görünümü çizilmezken (sekme arkada) boş kalabiliyor; render isteği her zaman çizer.
                var request = new UnityEngine.Rendering.RenderPipeline.StandardRequest { destination = rt };
                if (UnityEngine.Rendering.RenderPipeline.SupportsRenderRequest(cam, request))
                    UnityEngine.Rendering.RenderPipeline.SubmitRenderRequest(cam, request);
                else cam.Render();
                RenderTexture prev = RenderTexture.active;
                RenderTexture.active = rt;
                var tex = new Texture2D(width, height, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                tex.Apply();
                RenderTexture.active = prev;
                File.WriteAllBytes(path, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
            }
            finally
            {
                foreach (Canvas c in canvases)
                {
                    c.renderMode = RenderMode.ScreenSpaceOverlay;
                    c.worldCamera = null;
                }
                foreach (var (s, res, match, adaptive) in scalers)
                {
                    s.referenceResolution = res;
                    s.matchWidthOrHeight = match;
                    var a = s.GetComponent<AdaptiveCanvasScaler>();
                    if (a != null) a.enabled = adaptive;
                }
                Object.DestroyImmediate(camGo);
                rt.Release();
                Object.DestroyImmediate(rt);
            }
            var sb = new StringBuilder($"OK\tshot {width}x{height} → {path} ({canvases.Count} canvas)");
            return sb.ToString();
        }
    }
}
