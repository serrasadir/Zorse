using UnityEngine;

namespace BlobSurvivor.Entities.Vehicles
{
    // Hover aracın gövdesi yerdeki sahte gölgenin üstünde yavaşça iner kalkar: yukarıdan bakınca da uçtuğu belli olsun.
    // Ekran dışındayken poz yazmaz. Kurulum: VesperCoilBuilder (RigHover).
    public class HoverBob : MonoBehaviour
    {
        [SerializeField] private Transform _model;
        [SerializeField] private Renderer _body;
        [SerializeField] private float _amplitude = 0.07f;
        [SerializeField] private float _speed = 3.2f; // rad/sn

        private Vector3 _rest;
        private float _phase;

        private void Awake() => _rest = _model.localPosition;

        private void OnEnable() => _phase = Random.Range(0f, Mathf.PI * 2f); // aynı anda doğanlar birlikte inip kalkmasın

        private void LateUpdate()
        {
            if (!_body.isVisible) return;
            _phase += Time.deltaTime * _speed;
            _model.localPosition = _rest + Vector3.up * (Mathf.Sin(_phase) * _amplitude);
        }
    }
}
