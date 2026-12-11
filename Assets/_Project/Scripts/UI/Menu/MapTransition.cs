using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using static BlobSurvivor.UI.UiTheme;

namespace BlobSurvivor.UI
{
    // Harita değişirken perde: gidilen haritanın çizimi + adı + "yükleniyor" belirir, sahne arka planda yüklenir
    // (LoadSceneAsync), yeni menü kurulunca perde açılır. Ekran donmuş gibi görünmesin diye. Sahneler arası yaşar,
    // bir kez kurulur; geçiş sürerken yeni istek yok sayılır.
    public class MapTransition : MonoBehaviour
    {
        private const float FadeIn = 0.18f, FadeOut = 0.3f;
        private static MapTransition s_instance;

        private CanvasGroup _group;
        private MenuBackdrop _backdrop;
        private TMP_Text _title, _dots;
        private bool _busy;

        public static void Go(string scene, int map, string label)
        {
            if (s_instance == null)
            {
                var go = new GameObject("MapTransition");
                DontDestroyOnLoad(go);
                s_instance = go.AddComponent<MapTransition>();
                s_instance.Build();
            }
            if (s_instance._busy) return;
            s_instance.StartCoroutine(s_instance.Run(scene, map, label));
        }

        private IEnumerator Run(string scene, int map, string label)
        {
            _busy = true;
            _backdrop.Show(map);
            _title.text = label;
            gameObject.SetActive(true);
            _group.blocksRaycasts = true;
            yield return Fade(0f, 1f, FadeIn);

            AsyncOperation load = SceneManager.LoadSceneAsync(scene);
            while (!load.isDone) yield return null;
            // Yeni sahnenin menüsü Start'ta kurulur: birkaç kare bekle, kurulum takılması perdenin arkasında kalsın.
            for (int i = 0; i < 3; i++) yield return null;

            yield return Fade(1f, 0f, FadeOut);
            _group.blocksRaycasts = false;
            _busy = false;
        }

        private IEnumerator Fade(float from, float to, float time)
        {
            for (float t = 0f; t < time; t += Time.unscaledDeltaTime)
            {
                _group.alpha = Mathf.Lerp(from, to, t / time);
                yield return null;
            }
            _group.alpha = to;
        }

        private void Update()
        {
            if (!_busy) return;
            int n = (int)(Time.unscaledTime * 3f) % 4;
            _dots.maxVisibleCharacters = n; // "..." yazısı yeniden üretilmez
        }

        private void Build()
        {
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 900; // menü ve HUD'un üstünde, açılış videosunun (1000) altında
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.matchWidthOrHeight = 0f;
            gameObject.AddComponent<AdaptiveCanvasScaler>();
            gameObject.AddComponent<GraphicRaycaster>();
            _group = gameObject.AddComponent<CanvasGroup>();
            _group.alpha = 0f;

            var root = (RectTransform)transform;
            _backdrop = MenuBackdrop.Create(root);
            RectTransform blocker = UiKit.Stretch("Blocker", root); // dokunmayı tutar; çizimin arkasında
            UiKit.Solid(blocker, Paper).raycastTarget = true;
            blocker.SetAsFirstSibling();

            RectTransform card = UiKit.Node("Card", root);
            UiKit.Place(card, new Vector2(0.5f, 0.55f), Vector2.zero, new Vector2(240f, 0f));
            card.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            UiKit.Column(card, 0f);
            RectTransform face = UiKit.Card(card, Cream, 22f, 3f, 6f);
            UiKit.Column(face, 2f, 16f, 14f, 16f, TextAnchor.UpperCenter);
            UiKit.IconImage(face, "Map", 30f, Ink);
            _title = UiKit.Text(face, "", 32f, Ink, UiKit.Font.Display, TextAlignmentOptions.Center);
            RectTransform line = UiKit.Node("Loading", face);
            UiKit.Row(line, 0f, 0f, 0f, TextAnchor.MiddleCenter);
            UiKit.Text(line, "yükleniyor", 14f, Muted, UiKit.Font.Body);
            _dots = UiKit.Text(line, "...", 14f, Muted, UiKit.Font.Body);
            UiKit.Size(_dots, 18f);
        }
    }
}
