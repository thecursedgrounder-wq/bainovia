using UnityEngine;
using UnityEngine.UI;
using Bainovia.Heroes;

public class RecallBarUI : MonoBehaviour
{
    public static RecallBarUI Instance;

    private NetworkHeroMotor _hero;
    private GameObject _root;
    private Text _title;
    private Text _seconds;
    private Image _fill;
    private Text _cancelled;
    private float _cancelledUntil;
    private Font _font;

    void Awake()
    {
        Instance = this;
        _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        Build();
    }

    private void Build()
    {
        var canvas = FindObjectOfType<Canvas>();
        if (canvas == null) return;
        _root = new GameObject("RecallBar", typeof(RectTransform), typeof(Image));
        _root.transform.SetParent(canvas.transform, false);
        var rt = (RectTransform)_root.transform;
        rt.anchorMin = new Vector2(0.5f, 0.45f);
        rt.anchorMax = new Vector2(0.5f, 0.45f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(260f, 28f);
        var bg = _root.GetComponent<Image>();
        bg.color = new Color(0.05f, 0.07f, 0.12f, 0.85f);

        // Title
        var tGo = new GameObject("Title", typeof(RectTransform), typeof(Text));
        tGo.transform.SetParent(_root.transform, false);
        var trt = (RectTransform)tGo.transform;
        trt.anchorMin = new Vector2(0f, 0.5f);
        trt.anchorMax = new Vector2(0.5f, 1f);
        trt.offsetMin = new Vector2(8f, 0f);
        trt.offsetMax = new Vector2(0f, 0f);
        _title = tGo.GetComponent<Text>();
        _title.font = _font;
        _title.fontSize = 14;
        _title.color = Color.white;
        _title.alignment = TextAnchor.MiddleLeft;
        _title.text = "Recalling";

        // Seconds
        var sGo = new GameObject("Seconds", typeof(RectTransform), typeof(Text));
        sGo.transform.SetParent(_root.transform, false);
        var srt = (RectTransform)sGo.transform;
        srt.anchorMin = new Vector2(0.5f, 0.5f);
        srt.anchorMax = new Vector2(1f, 1f);
        srt.offsetMin = new Vector2(0f, 0f);
        srt.offsetMax = new Vector2(-8f, 0f);
        _seconds = sGo.GetComponent<Text>();
        _seconds.font = _font;
        _seconds.fontSize = 14;
        _seconds.color = new Color(1f, 0.85f, 0.3f, 1f);
        _seconds.alignment = TextAnchor.MiddleRight;

        // Fill bar background
        var barBg = new GameObject("BarBg", typeof(RectTransform), typeof(Image));
        barBg.transform.SetParent(_root.transform, false);
        var brt = (RectTransform)barBg.transform;
        brt.anchorMin = new Vector2(0f, 0f);
        brt.anchorMax = new Vector2(1f, 0.45f);
        brt.offsetMin = new Vector2(6f, 4f);
        brt.offsetMax = new Vector2(-6f, -2f);
        var barBgImg = barBg.GetComponent<Image>();
        barBgImg.color = new Color(0.12f, 0.14f, 0.2f, 1f);

        var fillGo = new GameObject("Fill", typeof(RectTransform), typeof(Image));
        fillGo.transform.SetParent(barBg.transform, false);
        var frt = (RectTransform)fillGo.transform;
        frt.anchorMin = Vector2.zero;
        frt.anchorMax = new Vector2(0f, 1f);
        frt.offsetMin = Vector2.zero;
        frt.offsetMax = Vector2.zero;
        _fill = fillGo.GetComponent<Image>();
        _fill.color = new Color(0.3f, 0.7f, 1f, 1f);

        // Cancelled text
        var cGo = new GameObject("Cancelled", typeof(RectTransform), typeof(Text));
        cGo.transform.SetParent(canvas.transform, false);
        var crt = (RectTransform)cGo.transform;
        crt.anchorMin = new Vector2(0.5f, 0.4f);
        crt.anchorMax = new Vector2(0.5f, 0.4f);
        crt.pivot = new Vector2(0.5f, 0.5f);
        crt.sizeDelta = new Vector2(300f, 24f);
        _cancelled = cGo.GetComponent<Text>();
        _cancelled.font = _font;
        _cancelled.fontSize = 16;
        _cancelled.color = new Color(1f, 0.4f, 0.4f, 1f);
        _cancelled.alignment = TextAnchor.MiddleCenter;
        _cancelled.text = "";
        cGo.SetActive(false);

        _root.SetActive(false);
    }

    void Update()
    {
        if (_hero == null)
        {
            var heroes = FindObjectsByType<NetworkHeroMotor>(FindObjectsSortMode.None);
            foreach (var h in heroes)
            {
                if (h.gameObject.activeInHierarchy && !h.gameObject.name.Contains("Bot")) { _hero = h; break; }
            }
            if (_hero == null && heroes.Length > 0) _hero = heroes[0];
        }
        if (_hero == null) return;

        bool recalling = _hero.IsRecalling;
        if (_root != null) _root.SetActive(recalling);
        if (recalling)
        {
            float left = _hero.RecallTimeLeft;
            float total = 8f;
            float progress = 1f - (left / total);
            if (_seconds != null) _seconds.text = left.ToString("F1") + "s";
            if (_fill != null)
            {
                var frt = _fill.GetComponent<RectTransform>();
                frt.anchorMax = new Vector2(Mathf.Clamp01(progress), 1f);
            }
        }

        // Cancelled message.
        if (_cancelled != null)
        {
            bool show = _hero.RecallCancelledVisible;
            _cancelled.gameObject.SetActive(show);
            if (show) _cancelled.text = "Recall cancelled";
        }
    }
}