using UnityEngine;

namespace BlobSurvivor.Entities
{
    // Crownreach hayvanları kendi alanlarında gezinir, durur. Alanı kurulum hesaplar (CrownreachMapBuilder.AnimalArea:
    // çite, eşyaya ve diğer hayvanların alanına girmez): fizik sorgusu yok. Obje static değil. Ekran dışında durur;
    // yenip geri açılınca (run sonu) başlangıç yerine döner.
    public class AnimalWander : MonoBehaviour
    {
        [SerializeField] private Vector2 _areaMin, _areaMax;          // dünya xz, hayvanın ortası
        [SerializeField] private Vector3 _forward = Vector3.forward;  // modelin yüzü (kök dönmemişken)
        [SerializeField] private float _speed = 0.7f;

        private const float HopHeight = 0.04f;
        private const float HopRate = 12f;
        private const float TurnSpeed = 240f;

        private Vector3 _home;
        private Quaternion _faceFix;
        private Vector3 _target;
        private float _wait;
        private bool _moving;
        private Transform _model;
        private Vector3 _modelPos;
        private Renderer _renderer;

        public void Setup(Rect area, Vector3 forward, float speed)
        {
            _areaMin = area.min;
            _areaMax = area.max;
            _forward = forward;
            _speed = speed;
        }

        private void Awake()
        {
            _home = transform.position;
            _faceFix = Quaternion.Inverse(Quaternion.LookRotation(_forward));
            _model = transform.GetChild(0);
            _modelPos = _model.localPosition;
            _renderer = _model.GetComponent<Renderer>();
        }

        private void OnEnable()
        {
            transform.SetPositionAndRotation(_home, Quaternion.identity);
            _model.localPosition = _modelPos;
            _moving = false;
            _wait = Random.Range(0.3f, 2.5f);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f || !_renderer.isVisible) return;
            if (!_moving)
            {
                _wait -= dt;
                if (_wait > 0f) return;
                _target = new Vector3(Random.Range(_areaMin.x, _areaMax.x), _home.y, Random.Range(_areaMin.y, _areaMax.y));
                _moving = true;
                return;
            }

            Vector3 to = _target - transform.position;
            float sqr = to.sqrMagnitude;
            if (sqr < 0.0025f)
            {
                _model.localPosition = _modelPos;
                _moving = false;
                _wait = Random.Range(0.8f, 3f);
                return;
            }
            float dist = Mathf.Sqrt(sqr);
            Vector3 dir = to / dist;
            Quaternion look = Quaternion.LookRotation(dir) * _faceFix;
            transform.SetPositionAndRotation(transform.position + dir * Mathf.Min(dist, _speed * dt),
                Quaternion.RotateTowards(transform.rotation, look, TurnSpeed * dt));
            _model.localPosition = _modelPos + Vector3.up * (Mathf.Abs(Mathf.Sin(Time.time * HopRate)) * HopHeight);
        }
    }
}
