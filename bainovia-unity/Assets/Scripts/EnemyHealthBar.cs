using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Enemy Health Bar - World-space overhead HP bar for enemies.
/// Attached to enemies by the scene builder; builds its own canvas at runtime.
/// </summary>
public class EnemyHealthBar : MonoBehaviour
{
    [Header("Settings")]
    [Tooltip("Fallback height above the enemy root when no renderer bounds are available.")]
    public float heightAbove = 2.6f;
    [Tooltip("World-space bar width in metres.")]
    public float width = 2.2f;
    [Tooltip("World-space bar height in metres.")]
    public float height = 0.24f;
    [Tooltip("Clearance above the highest renderer bound in metres.")]
    public float clearance = 0.50f;

    [Header("References")]
    public Health health;

    const float CanvasScale = 0.01f; // 100 UI units per world metre => 2.4m x 0.32m bar

    private RectTransform barRect;
    private Image fill;
    private Text label;

    static Sprite whiteSprite;
    static Sprite panelSprite;
    static Sprite frameSprite;
    static bool styleSpritesLoaded;

    static void LoadStyleSprites()
    {
        if (styleSpritesLoaded) return;
        styleSpritesLoaded = true;
        panelSprite = Resources.Load<Sprite>("UI/RoundedPanel");
        frameSprite = Resources.Load<Sprite>("UI/RoundedFrame");
    }

    static Sprite WhiteSprite
    {
        get
        {
            if (whiteSprite == null)
            {
                var tex = Texture2D.whiteTexture;
                whiteSprite = Sprite.Create(tex, new Rect(0f, 0f, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
                whiteSprite.name = "RuntimeWhiteUISprite";
            }
            return whiteSprite;
        }
    }

    void Start()
    {
        if (health == null) health = GetComponent<Health>();
        BuildBar();

        if (health != null)
        {
            health.onHealthChanged.AddListener(_ => Refresh());
            health.onDeath.AddListener(Hide);
        }
    }

    float ComputeBarWorldHeight()
    {
        // Sit the whole canvas above every visible mesh of this enemy: wolves,
        // knights and the Frost Brute / Alpha all differ in height, so a fixed
        // 2.6m offset left some bars behind their own heads/shoulders.
        float highest = float.MinValue;
        foreach (var r in GetComponentsInChildren<Renderer>(true))
        {
            if (r == null || !r.enabled || !r.gameObject.activeInHierarchy) continue;
            if (r is ParticleSystemRenderer || r is LineRenderer || r is TrailRenderer) continue;
            float top = r.bounds.max.y - transform.position.y;
            if (top > highest) highest = top;
        }
        return highest > 0.2f ? highest + clearance : heightAbove;
    }

    void BuildBar()
    {
        var canvasGo = new GameObject("HealthBarCanvas", typeof(Canvas), typeof(CanvasScaler));
        var canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        var scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
        scaler.scaleFactor = 1f;
        scaler.dynamicPixelsPerUnit = 10f;

        float worldHeight = ComputeBarWorldHeight();

        var canvasRect = canvasGo.GetComponent<RectTransform>();
        canvasRect.SetParent(transform, false);
        float parentY = Mathf.Max(0.001f, Mathf.Abs(transform.lossyScale.y));
        canvasRect.localPosition = new Vector3(0f, worldHeight / parentY, 0f);
        canvasRect.sizeDelta = new Vector2(width * 100f, height * 100f);

        // Keep the overhead bar at a fixed world size regardless of the enemy
        // root's scale. 100 UI units are mapped to 1 metre, so a 2.4m bar is
        // 240 units scaled by 0.01 (the previous version forgot the 0.01 factor
        // and built 200-metre-wide canvases that read as giant dark slabs).
        float inverseScale = 1f;
        Vector3 lossy = transform.lossyScale;
        float maxScale = Mathf.Max(Mathf.Abs(lossy.x), Mathf.Max(Mathf.Abs(lossy.y), Mathf.Abs(lossy.z)));
        if (maxScale > 0.001f) inverseScale = 1f / maxScale;
        float s = inverseScale * CanvasScale;
        canvasRect.localScale = new Vector3(s, s, s);

        LoadStyleSprites();

        var bgGo = new GameObject("Background", typeof(RectTransform), typeof(Image));
        var bgRect = (RectTransform)bgGo.transform;
        bgRect.SetParent(canvasRect, false);
        bgRect.anchorMin = Vector2.zero;
        bgRect.anchorMax = Vector2.one;
        bgRect.offsetMin = Vector2.zero;
        bgRect.offsetMax = Vector2.zero;
        var bgImg = bgGo.GetComponent<Image>();
        bgImg.color = new Color(0.035f, 0.048f, 0.075f, 0.82f);
        if (panelSprite != null)
        {
            bgImg.sprite = panelSprite;
            bgImg.type = Image.Type.Sliced;
        }

        var fillGo = new GameObject("Fill", typeof(RectTransform), typeof(Image));
        var fillRect = (RectTransform)fillGo.transform;
        fillRect.SetParent(canvasRect, false);
        fillRect.anchorMin = Vector2.zero;
        fillRect.anchorMax = Vector2.one;
        fillRect.offsetMin = new Vector2(3f, 3f);
        fillRect.offsetMax = new Vector2(-3f, -3f);
        fill = fillGo.GetComponent<Image>();
        // A Filled Image ignores fillAmount when it has no sprite (it falls back
        // to a full quad), so give it the runtime white sprite.
        fill.sprite = WhiteSprite;
        fill.type = Image.Type.Filled;
        fill.fillMethod = Image.FillMethod.Horizontal;
        fill.fillOrigin = 0;
        fill.fillAmount = 1f;
        // Muted dried-blood crimson: reads as damage without the neon red
        // blocks that used to overpower the characters in a crowd.
        fill.color = new Color(0.66f, 0.13f, 0.16f, 0.96f);

        if (frameSprite != null)
        {
            var frameGo = new GameObject("Frame", typeof(RectTransform), typeof(Image));
            var frameRect = (RectTransform)frameGo.transform;
            frameRect.SetParent(canvasRect, false);
            frameRect.anchorMin = Vector2.zero;
            frameRect.anchorMax = Vector2.one;
            frameRect.offsetMin = Vector2.zero;
            frameRect.offsetMax = Vector2.zero;
            var frameImg = frameGo.GetComponent<Image>();
            frameImg.sprite = frameSprite;
            frameImg.type = Image.Type.Sliced;
            frameImg.color = new Color(0.50f, 0.62f, 0.80f, 0.55f);
            frameImg.raycastTarget = false;
        }

        barRect = canvasRect;

        // Name + percentage sits centered inside the bar, drawn above the fill
        // and frame, with a dark outline + drop shadow so it stays readable on
        // both the red fill and the dark background when the bar is empty.
        var labelGo = new GameObject("HealthLabel", typeof(RectTransform), typeof(Text));
        var labelRect = (RectTransform)labelGo.transform;
        labelRect.SetParent(canvasRect, false);
        labelRect.anchorMin = Vector2.zero;
        labelRect.anchorMax = Vector2.one;
        labelRect.offsetMin = new Vector2(6f, 0f);
        labelRect.offsetMax = new Vector2(-6f, 0f);
        label = labelGo.GetComponent<Text>();
        label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        label.fontSize = 13;
        label.alignment = TextAnchor.MiddleCenter;
        label.color = new Color(0.92f, 0.95f, 1f, 1f);
        label.horizontalOverflow = HorizontalWrapMode.Overflow;
        label.verticalOverflow = VerticalWrapMode.Overflow;
        var outline = labelGo.AddComponent<Outline>();
        outline.effectColor = new Color(0f, 0f, 0f, 0.95f);
        outline.effectDistance = new Vector2(1.0f, -1.0f);
        var shadow = labelGo.AddComponent<Shadow>();
        shadow.effectColor = new Color(0f, 0f, 0f, 0.65f);
        shadow.effectDistance = new Vector2(0f, -1.2f);

        Refresh();
    }

    public void Refresh()
    {
        if (fill != null && health != null)
            fill.fillAmount = health.GetHealthPercent();
        if (label != null && health != null)
            label.text = $"{gameObject.name}  {Mathf.CeilToInt(health.GetHealthPercent() * 100f)}%";
    }

    void Hide()
    {
        if (barRect != null)
            barRect.gameObject.SetActive(false);
    }

    void LateUpdate()
    {
        if (barRect != null && Camera.main != null)
            barRect.rotation = Camera.main.transform.rotation;
    }
}
