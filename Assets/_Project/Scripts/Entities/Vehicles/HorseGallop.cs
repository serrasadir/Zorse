using UnityEngine;

namespace BlobSurvivor.Entities.Vehicles
{
    // At arabasının koşum atı: dört bacak (menteşe pivotları) gidilen yola bağlı çapraz adımla sallanır, gövde hafif
    // zıplar. Ekran dışında ve dururken poz yazmaz. Kurulum: CrownreachMapBuilder (HorseCartRig).
    public class HorseGallop : MonoBehaviour
    {
        [SerializeField] private Transform[] _legs = new Transform[4]; // sıra: ön-sol, ön-sağ, arka-sol, arka-sağ
        [SerializeField] private Transform _model;
        [SerializeField] private Renderer _body;
        [SerializeField] private float _stride = 1.1f;     // bir adım döngüsünde alınan yol
        [SerializeField] private float _swing = 32f;       // bacak açısı (derece)
        [SerializeField] private float _bob = 0.04f;

        private Quaternion[] _rest;
        private Vector3 _modelRest;
        private Vector3 _lastPos;
        private float _phase;

        private void Awake()
        {
            _rest = new Quaternion[_legs.Length];
            for (int i = 0; i < _legs.Length; i++) _rest[i] = _legs[i].localRotation;
            if (_model != null) _modelRest = _model.localPosition;
        }

        private void OnEnable() => _lastPos = transform.position;

        private void LateUpdate()
        {
            Vector3 pos = transform.position;
            Vector3 d = pos - _lastPos;
            _lastPos = pos;
            d.y = 0f;
            float moved = d.magnitude;
            if (moved < 0.0001f || (_body != null && !_body.isVisible)) return;

            _phase = (_phase + moved / _stride * Mathf.PI * 2f) % (Mathf.PI * 2f);
            float s = Mathf.Sin(_phase);
            // Tırıs: çaprazlar birlikte (ön-sol + arka-sağ, ön-sağ + arka-sol).
            for (int i = 0; i < _legs.Length; i++)
            {
                float sign = (i == 0 || i == 3) ? 1f : -1f;
                _legs[i].localRotation = _rest[i] * Quaternion.AngleAxis(sign * s * _swing, Vector3.right);
            }
            if (_model != null) _model.localPosition = _modelRest + Vector3.up * (Mathf.Abs(Mathf.Cos(_phase)) * _bob);
        }
    }
}
