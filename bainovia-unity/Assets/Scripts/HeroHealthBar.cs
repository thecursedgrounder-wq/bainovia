using UnityEngine;
using UnityEngine.UI;
using Bainovia.Heroes;
using Bainovia.Netcode;

public class HeroHealthBar : MonoBehaviour
{
    public float heightAbove = 2.6f;
    // Target on-screen width in pixels at default zoom.
    public float targetWidthPx = 80f;
    public float aspectHeight = 0.2f; // height = width * aspectHeight

    private NetworkHeroMotor _motor;
    private RectTransform _canvasRt;
    private Canvas _canvas;
    private CanvasGroup _canvasGroup;
    private RectTransform _fillRt;
    private Image _fill;
    private Image _bg;
    private Camera _cam;

    // Set by MobaHUDController so enemy bars can fade at full health.
    public static NetworkHeroMotor LocalHero;

    void Start()
    {
        _motor = GetComponent<NetworkHeroMotor>();
        BuildBar();
    }

    void BuildBar()
    {
        var go = new GameObject("HeroHPBar", typeof(RectTransform));
        go.transform.SetParent(transform, false);
        _canvasRt = (RectTransform)go.transform;
        _canvasRt.localPosition = new Vector3(0f, heightAbove, 0f);
        _canvasRt.sizeDelta = new Vector2(100f, 100f * aspectHeight);
        _canvasRt.localScale = Vector3.one * 0.01f;

        _canvas = go.AddComponent<Canvas>();
        _canvas.renderMode = RenderMode.WorldSpace;
        _canvas.sortingOrder = 50;

        _canvasGroup = go.AddComponent<CanvasGroup>();

        // Background (dark outline + fill area)
        var bgGo = new GameObject("Bg", typeof(RectTransform), typeof(Image));
        bgGo.transform.SetParent(go.transform, false);
        var bgRt = (RectTransform)bgGo.transform;
        bgRt.anchorMin = Vector2.zero;
        bgRt.anchorMax = Vector2.one;
        bgRt.offsetMin = Vector2.zero;
        bgRt.offsetMax = Vector2.zero;
        _bg = bgGo.GetComponent<Image>();
        _bg.color = new Color(0.05f, 0.05f, 0.05f, 0.9f);

        // Fill (inset 1 px for the dark outline)
        var fillGo = new GameObject("Fill", typeof(RectTransform), typeof(Image));
        _fillRt = (RectTransform)fillGo.transform;
        _fillRt.SetParent(go.transform, false);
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
        if (_cam == null || _canvasRt == null) return;

        // Billboard only the bar, not the hero model.
        Vector3 toCam = _canvasRt.position - _cam.transform.position;
        if (toCam.sqrMagnitude > 0.0001f)
            _canvasRt.rotation = Quaternion.LookRotation(toCam);

        // Scale by camera distance so on-screen width stays ~targetWidthPx.
        float dist = Vector3.Distance(_cam.transform.position, _canvasRt.position);
        dist = Mathf.Max(1f, dist);
        float halfFov = _cam.fieldOfView * 0.5f * Mathf.Deg2Rad;
        float pxPerMetre = (_cam.pixelHeight * 0.5f) / (dist * Mathf.Tan(halfFov));
        float scale = targetWidthPx / Mathf.Max(1f, pxPerMetre * _canvasRt.sizeDelta.x);
        scale = Mathf.Clamp(scale, 0.004f, 0.04f);
        _canvasRt.localScale = Vector3.one * scale;

        // Update fill
        if (_fillRt != null && _motor.MaxHealth > 0f)
        {
            float pct = Mathf.Clamp01(_motor.CurrentHealth / _motor.MaxHealth);
            _fillRt.anchorMax = new Vector2(pct, 1f);
            _fill.color = Color.Lerp(new Color(0.9f, 0.2f, 0.2f, 1f), new Color(0.2f, 0.8f, 0.3f, 1f), pct);
        }

        // Visibility: own hero always on; enemy faint at full health, solid when damaged.
        bool isEnemy = (LocalHero != null && LocalHero.Team != _motor.Team);
        float alpha = 1f;
        if (isEnemy && _motor.CurrentHealth >= _motor.MaxHealth - 0.01f)
            alpha = 0.35f;
        if (_canvasGroup != null) _canvasGroup.alpha = alpha;
    }

    public RectTransform BarRect => _canvasRt;
}