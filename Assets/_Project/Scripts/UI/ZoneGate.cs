using System.Collections.Generic;
using BlobSurvivor.Core;
using BlobSurvivor.Entities;
using UnityEngine;

namespace BlobSurvivor.UI
{
    // Crownreach'te bölge kapısının kanadı (CrownreachMapBuilder kapı kanatlarına ekler). Küçük harita (MinimapGuide)
    // sıradaki kapıyı buradan bulur. Blob küçükken kanada dayanınca "BÜYÜ VE YE!" bandı (GameEvents.OnGateBlocked).
    // Kanat yenince obje kapanır; kayıt Awake/OnDestroy'da tutulur ki ok hâlâ geçidi gösterebilsin.
    public class ZoneGate : MonoBehaviour
    {
        public static readonly List<ZoneGate> All = new List<ZoneGate>();

        private const float CheckInterval = 0.2f;
        private const float TouchSlack = 0.35f;    // blob yüzeyi kanada bu kadar yakınsa çarpmış say
        private const float HintCooldown = 6f;     // aynı uyarı arka arkaya gelmesin (kapılar ortak)
        private static float s_nextHint;

        [SerializeField] private int _zone;          // bu kapı hangi bölgenin çıkışı (0 = köy)

        private ConsumableBase _consumable;
        private Collider _body;
        private float _timer;

        public int Zone => _zone;
        public Vector3 Position => transform.position;
        public BlobTier RequiredTier => _consumable != null ? _consumable.RequiredTier : BlobTier.Little;
        public bool Ready => GameEvents.CurrentBlobTier >= RequiredTier;

        private void Awake()
        {
            _consumable = GetComponent<ConsumableBase>();
            _body = GetComponent<Collider>();
            _timer = Random.Range(0f, CheckInterval);
            All.Add(this);
        }

        private void OnDestroy() => All.Remove(this);

        private void Update()
        {
            _timer -= Time.deltaTime;
            if (_timer > 0f) return;
            _timer = CheckInterval;
            if (_body == null || Ready || Time.time < s_nextHint) return;
            if (GameManager.Instance == null || !GameManager.Instance.IsPlaying) return;
            Vector3 blob = MapRegions.BlobPosition;
            float reach = MapRegions.BlobRadius + TouchSlack;
            if ((_body.ClosestPoint(blob) - blob).sqrMagnitude > reach * reach) return;
            s_nextHint = Time.time + HintCooldown;
            GameEvents.RaiseGateBlocked(RequiredTier);
        }

        // Blob'un bölgesinin çıkış kapısı (son bölgede yok).
        public static ZoneGate NextFor(Vector3 position)
        {
            int zone = MapRegions.ZoneOf(position);
            foreach (ZoneGate g in All)
                if (g != null && g._zone == zone) return g;
            return null;
        }

#if UNITY_EDITOR
        public void EditorSetup(int zone) => _zone = zone;
#endif
    }
}
