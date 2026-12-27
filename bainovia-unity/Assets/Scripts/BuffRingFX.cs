using UnityEngine;

namespace Bainovia.Map
{
    /// <summary>
    /// Ground ring used by camp/pit reward FX. Spawned from RewardFXLibrary:
    /// either a one-shot expanding burst ring at the kill spot, or a pulsing
    /// buff ring that follows a hero for the duration of the buff.
    /// </summary>
    public sealed class BuffRingFX : MonoBehaviour
    {
        private SpriteRenderer _sr;
        private Color _color = Color.white;
        private float _lifetime = 1f;
        private float _age;
        private float _startScale = 1f;
        private float _endScale = 6f;
        private float _phase;
        private bool _follow;

        public void Setup(Color color, float lifetime, float startScale, float endScale, bool follow)
        {
            _sr = GetComponent<SpriteRenderer>();
            _color = color;
            _lifetime = Mathf.Max(0.05f, lifetime);
            _startScale = startScale;
            _endScale = endScale;
            _follow = follow;
            _phase = Random.value * 6.283f;
            Apply(0f);
        }

        private void Update()
        {
            _age += Time.deltaTime;
            float t = Mathf.Clamp01(_age / _lifetime);
            Apply(t);
            if (_age >= _lifetime) Destroy(gameObject);
        }

        private void Apply(float t)
        {
            if (_sr == null) _sr = GetComponent<SpriteRenderer>();
            if (_follow)
            {
                float pulse = 0.84f + 0.16f * Mathf.Sin(Time.time * 4.2f + _phase);
                float fade = t > 0.92f ? Mathf.Clamp01((1f - t) / 0.08f) : 1f;
                if (_sr != null) _sr.color = new Color(_color.r, _color.g, _color.b, _color.a * pulse * fade);
                float s = _startScale * (0.97f + 0.05f * pulse);
                transform.localScale = new Vector3(s, s, 1f);
            }
            else
            {
                float e = 1f - Mathf.Pow(1f - t, 2.4f);
                float s = Mathf.Lerp(_startScale, _endScale, e);
                transform.localScale = new Vector3(s, s, 1f);
                if (_sr != null) _sr.color = new Color(_color.r, _color.g, _color.b, _color.a * Mathf.Pow(1f - t, 1.25f));
            }
        }
    }
}
