using UnityEngine;

namespace BlobSurvivor.Entities
{
    // Harita 3'ün gözetleme kulesi (The Eye): göz blob'a döner. Pivot gözün merkezinde, iris yerel -Z'de.
    // Ekranda değilken çalışmaz; dönüş yumuşak (kamera ani dönmeyi okuyamıyor).
    public class TrackBlob : MonoBehaviour
    {
        [SerializeField] private float _turnSpeed = 90f; // derece/sn

        private Renderer _renderer;
        private Transform _blob;

        private void Awake() => _renderer = GetComponentInChildren<Renderer>(); // model pivotun child'ı

        private void Start()
        {
            GameObject blob = GameObject.FindWithTag("Blob");
            if (blob != null) _blob = blob.transform;
        }

        private void Update()
        {
            if (_blob == null || (_renderer != null && !_renderer.isVisible)) return;
            Vector3 toBlob = _blob.position - transform.position;
            if (toBlob.sqrMagnitude < 0.01f) return;
            Quaternion target = Quaternion.LookRotation(-toBlob, Vector3.up); // iris -Z: ters yöne bakan rotasyon
            transform.rotation = Quaternion.RotateTowards(transform.rotation, target, _turnSpeed * Time.deltaTime);
        }
    }
}
