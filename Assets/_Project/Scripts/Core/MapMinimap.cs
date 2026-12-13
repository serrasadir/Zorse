using UnityEngine;

namespace BlobSurvivor.Core
{
    // Sahnenin küçük haritası: önceden çekilmiş üstten görüntü (Resources yolu) ve kapsadığı dünya dikdörtgeni (x, z).
    // Kurulum: Tools → Blob.io → Mini Haritayı Çek (Crownreach / Vesper kurulumları da). MinimapGuide çizer.
    public class MapMinimap : MonoBehaviour
    {
        [SerializeField] private string _resource;
        [SerializeField] private Rect _world;

        public static MapMinimap Instance { get; private set; }
        public string Resource => _resource;
        public Rect World => _world;

        private void Awake() => Instance = this;

        // Sahne değişiminde yeni haritanın Awake'i önce gelebilir: sadece kendini sil.
        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

#if UNITY_EDITOR
        public void EditorSet(string resource, Rect world)
        {
            _resource = resource;
            _world = world;
        }
#endif
    }
}
