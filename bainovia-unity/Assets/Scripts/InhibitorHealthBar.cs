using UnityEngine;
using UnityEngine.UI;
using Bainovia.Map;

namespace Bainovia.UI
{
    public sealed class InhibitorHealthBar : MonoBehaviour
    {
        [SerializeField] private InhibitorController _unit;
        [SerializeField] private float _width = 1.6f;
        [SerializeField] private float _height = 0.14f;
        [SerializeField] private float _clearance = 0.4f;
        [SerializeField] private Color _fillColor = new Color(0.95f, 0.3f, 0.25f, 1f);

        private Canvas _canvas;
        private RectTransform _fillRect;
        private Camera _camera;

        private void Start()
        {
            if (_unit == null) _unit = GetComponentInParent<InhibitorController>();
            Build();
            _camera = Camera.main;
        }

        private void Build()
        {
            float top = 2.6f;
            foreach (var r in GetComponentsInChildren<Renderer>(true))
            {
                if (r == null || !r.enabled || !r.gameObject.activeInHierarchy) continue;
                if (r is ParticleSystemRenderer || r is LineRenderer || r is TrailRenderer) continue;
                float y = r.bounds.max.y - transform.position.y;
                if (y > top || top == 2.6f) top = y;
            }

            var canvasGo = new GameObject("InhibitorHealthCanvas", typeof(Canvas), typeof(CanvasScaler));
            _canvas = canvasGo.GetComponent<Canvas>();
            _canvas.renderMode = RenderMode.WorldSpace;
            var rect = canvasGo.GetComponent<RectTransform>();
            rect.SetParent(transform, false);
            rect.sizeDelta = new Vector2(_width * 100f, _height * 100f);
            rect.localScale = Vector3.one * 0.01f;
            rect.localPosition = new Vector3(0f, top + _clearance, 0f);

            var bg = new GameObject("Bg", typeof(RectTransform), typeof(Image));
            var bgRect = (RectTransform)bg.transform;
            bgRect.SetParent(rect, false);
            bgRect.anchorMin = Vector2.zero;
            bgRect.anchorMax = Vector2.one;
            bgRect.offsetMin = Vector2.zero;
            bgRect.offsetMax = Vector2.zero;
            bg.GetComponent<Image>().color = new Color(0.04f, 0.05f, 0.08f, 0.88f);

            var fill = new GameObject("Fill", typeof(RectTransform), typeof(Image));
            _fillRect = (RectTransform)fill.transform;
            _fillRect.SetParent(rect, false);
            _fillRect.anchorMin = new Vector2(0.04f, 0.2f);
            _fillRect.anchorMax = new Vector2(0.96f, 0.8f);
            _fillRect.offsetMin = Vector2.zero;
            _fillRect.offsetMax = Vector2.zero;
            fill.GetComponent<Image>().color = _fillColor;
        }

        private void LateUpdate()
        {
            if (_canvas == null) return;
            if (_camera == null) _camera = Camera.main;
            if (_camera != null) _canvas.transform.rotation = _camera.transform.rotation;
            float hp = _unit != null ? _unit.HealthNormalized : 0f;
            if (_fillRect != null)
                _fillRect.anchorMax = new Vector2(Mathf.Lerp(0.04f, 0.96f, hp), 0.8f);
        }
    }
}
