using UnityEngine;
using UnityEngine.UI;
using Bainovia.Heroes;
using Bainovia.Netcode;

public class HeroHealthBar : MonoBehaviour
{
    public float heightAbove = 2.6f;
    public float width = 1.6f;
    public float height = 0.18f;

    private NetworkHeroMotor _motor;
    private RectTransform _fillRt;
    private Image _fill;
    private Canvas _canvas;
    private Camera _cam;

    void Start()
    {
        _motor = GetComponent<NetworkHeroMotor>();
        BuildBar();
    }

    void BuildBar()
    {
        var go = new GameObject("HeroHPBar", typeof(RectTransform));
        go.transform.SetParent(transform, false);
        var rt = (RectTransform)go.transform;
        rt.localPosition = new Vector3(0f, heightAbove, 0f);
        rt.sizeDelta = new Vector2(width * 100f, height * 100f);

        _canvas = go.AddComponent<Canvas>();
        _canvas.renderMode = RenderMode.WorldSpace;
        _canvas.sortingOrder = 50;

        // Background
        var bgGo = new GameObject("Bg", typeof(RectTransform), typeof(Image));
        bgGo.transform.SetParent(go.transform, false);
        var bgRt = (RectTransform)bgGo.transform;
        bgRt.anchorMin = Vector2.zero;
        bgRt.anchorMax = Vector2.one;
        bgRt.offsetMin = Vector2.zero;
        bgRt.offsetMax = Vector2.zero;
        var bg = bgGo.GetComponent<Image>();
        bg.color = new Color(0.1f, 0.1f, 0.1f, 0.8f);

        // Fill
        var fillGo = new GameObject("Fill", typeof(RectTransform), typeof(Image));
        fillGo.transform.SetParent(go.transform, false);
        _fillRt = (RectTransform)fillGo.transform;
        _fillRt.anchorMin = new Vector2(0f, 0f);
        _fillRt.anchorMax = new Vector2(1f, 1f);
        _fillRt.offsetMin = new Vector2(1f, 1f);
        _fillRt.offsetMax = new Vector2(-1f, -1f);
        _fill = fillGo.GetComponent<Image>();
        _fill.color = new Color(0.2f, 0.8f, 0.3f, 1f);
    }

    void Update()
    {
        if (_motor == null) return;
        if (_cam == null) _cam = Camera.main;
        // Face camera
        if (_cam != null)
        {
            transform.rotation = Quaternion.LookRotation(transform.position - _cam.transform.position);
        }
        // Update fill
        if (_fillRt != null && _motor.MaxHealth > 0f)
        {
            float pct = Mathf.Clamp01(_motor.CurrentHealth / _motor.MaxHealth);
            _fillRt.anchorMax = new Vector2(pct, 1f);
            _fill.color = Color.Lerp(new Color(0.9f, 0.2f, 0.2f, 1f), new Color(0.2f, 0.8f, 0.3f, 1f), pct);
        }
    }
}