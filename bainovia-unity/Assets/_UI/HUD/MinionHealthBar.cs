using UnityEngine;
using UnityEngine.UI;
using Bainovia.Map;
using Bainovia.Combat;

namespace Bainovia.UI
{
    /// <summary>
    /// Small world-space health bar over a lane minion. Builds its own canvas
    /// at Start, follows the camera and reads LaneMinionUnit.HealthNormalized.
    /// </summary>
    public sealed class MinionHealthBar : MonoBehaviour
    {
        [SerializeField] private LaneMinionUnit _unit;
        [SerializeField] private float _width = 0.95f;
        [SerializeField] private float _height = 0.12f;
        [SerializeField] private float _clearance = 0.45f;
        [SerializeField] private Color _allyFill = new Color(0.35f, 0.65f, 1f, 1f);   // blue
        [SerializeField] private Color _ownFill = new Color(0.30f, 0.80f, 0.45f, 1f);   // green
        [SerializeField] private Color _enemyFill = new Color(0.95f, 0.20f, 0.22f, 1f); // red
        [SerializeField] private bool _teamColour = true;

        private Canvas _canvas;
        private RectTransform _fillRect;
        private Camera _camera;

        private void Start()
        {
            if (_unit == null) _unit = GetComponentInParent<LaneMinionUnit>();
            Build();
            _camera = Camera.main;
        }

        private void Build()
        {
            float top = 2f;
            foreach (var r in GetComponentsInChildren<Renderer>(true))
            {
                if (r == null || !r.enabled || !r.gameObject.activeInHierarchy) continue;
                if (r is ParticleSystemRenderer || r is LineRenderer || r is TrailRenderer) continue;
                float y = r.bounds.max.y - transform.position.y;
                if (y > top || top == 2f) top = y;
            }

            var canvasGo = new GameObject("MinionHealthCanvas", typeof(Canvas), typeof(CanvasScaler));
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
            fill.GetComponent<Image>().color = _allyFill;

            // Team-coloured fill: ally blue, own green, enemy red.
            if (_teamColour && _unit != null)
            {
                var img = fill.GetComponent<Image>();
                if (_unit.Team == TeamId.NorthStormborn) img.color = _allyFill;
                else if (_unit.Team == TeamId.SouthSpikslia) img.color = _enemyFill;
                else img.color = _ownFill;
            }
        }

        private void LateUpdate()
        {
            if (_canvas == null) return;

            if (_camera == null) _camera = Camera.main;
            if (_camera != null) _canvas.transform.rotation = _camera.transform.rotation;

            float hp = _unit != null ? _unit.HealthNormalized : 0f;
            _fillRect.anchorMax = new Vector2(Mathf.Lerp(0.04f, 0.96f, hp), 0.8f);
        }
    }
}
