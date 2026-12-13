using UnityEngine;

namespace BlobSurvivor.Core
{
    // Bölgeli harita (Crownreach; CrownreachMapBuilder kurar): bölge sınırlarını MapRegions'a, görünür silah ve metin temasını MapTheme'e,
    // küçük haritaya burcun yerini verir. Şehirde yok.
    public class CastleMap : MonoBehaviour
    {
        [SerializeField] private float[] _zLines = { -24f, 6f, 32f };
        [SerializeField] private float _side = 24f;
        [SerializeField] private Vector2 _keep = new Vector2(0f, 45f);
        [SerializeField] private MapTexts _texts = new MapTexts
        {
            GuardName = "milis",
            PoliceName = "muhafız",
            GuardsArrived = "MİLİSLER GELDİ!",
            LoseLine = "Muhafızlar seni yakaladı",
            WinLine = "Ejderhayı yuttun, krallıkta kırıntı kalmadı",
        };

        public static CastleMap Instance { get; private set; }

        public Vector3 Keep => new Vector3(_keep.x, 0f, _keep.y);

        private void Awake()
        {
            Instance = this;
            MapRegions.Set((float[])_zLines.Clone(), _side);
            MapTheme.Set(MapKind.Medieval, "Med", Resources.Load<Material>("FX/Weapons/Mat_MedWeapon"), _texts); // materyali MedievalSkinSetup pişirir
        }

        // Sahne değişiminde yeni haritanın Awake'i önce gelebilir: sadece kendi yazdığını sil.
        private void OnDestroy()
        {
            if (Instance != this) return;
            Instance = null;
            MapRegions.Clear();
            if (MapTheme.Kind == MapKind.Medieval) MapTheme.Clear();
        }

#if UNITY_EDITOR
        public void EditorSetup(float[] zLines, float side, Vector2 keep)
        {
            _zLines = zLines;
            _side = side;
            _keep = keep;
        }
#endif
    }
}
