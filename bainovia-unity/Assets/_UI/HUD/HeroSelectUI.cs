using UnityEngine;
using UnityEngine.UI;
using Bainovia.Heroes;

public class HeroSelectUI : MonoBehaviour
{
    public static HeroSelectUI Instance;
    public static string SelectedHero = "Hero";
    private GameObject panel;
    private Font font;

    void Awake()
    {
        Instance = this;
        font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        Build();
        ApplySelection();
    }

    void Update()
    {
        if (Bainovia.Core.MobaMatchState.Instance != null)
        {
            if (panel != null && panel.activeSelf) panel.SetActive(false);
            return;
        }
        if (panel == null || panel.activeSelf) return;
        // Show hero select before a match (not during lanedemo).
        string[] args = System.Environment.GetCommandLineArgs();
        bool lanedemo = System.Array.IndexOf(args, "-lanedemo") >= 0;
        if (lanedemo) return;
        panel.SetActive(true);
    }

    private void Build()
    {
        var canvas = FindObjectOfType<Canvas>();
        if (canvas == null) return;
        panel = new GameObject("HeroSelectPanel", typeof(RectTransform), typeof(Image));
        panel.transform.SetParent(canvas.transform, false);
        var rt = (RectTransform)panel.transform;
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(420f, 260f);
        var img = panel.GetComponent<Image>();
        img.color = new Color(0.04f, 0.06f, 0.11f, 0.95f);
        panel.SetActive(false);

        var title = MakeText(panel.transform, "HeroSelectTitle", "CHOOSE YOUR HERO", 20, new Color(1f, 0.85f, 0.3f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -12), new Vector2(400, 24));
        title.alignment = TextAnchor.MiddleCenter;

        MakeButton(panel.transform, "KaelarBtn", "Kaelar", new Vector2(-100f, -60f), () => Select("Hero"));
        var kDesc = MakeText(panel.transform, "KaelarDesc", "Storm werebear. Tanky bruiser.", 12, new Color(0.7f, 0.85f, 1f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-100f, -95f), new Vector2(150, 30));
        kDesc.alignment = TextAnchor.MiddleCenter;
        MakeButton(panel.transform, "SpiksBtn", "Spiks", new Vector2(100f, -60f), () => Select("SpiksHero"));
        var sDesc = MakeText(panel.transform, "SpiksDesc", "Lion assassin. Fast striker.", 12, new Color(1f, 0.7f, 0.4f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(100f, -95f), new Vector2(150, 30));
        sDesc.alignment = TextAnchor.MiddleCenter;
        MakeButton(panel.transform, "BackBtn", "Back", new Vector2(0f, -170f), () => { if (panel != null) panel.SetActive(false); });
    }

    private Text MakeText(Transform parent, string name, string txt, int size, Color color, Vector2 aMin, Vector2 aMax, Vector2 pos, Vector2 sizeDelta)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Text));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = aMin;
        rt.anchorMax = aMax;
        rt.pivot = new Vector2(0.5f, 1f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = sizeDelta;
        var t = go.GetComponent<Text>();
        t.font = font;
        t.fontSize = size;
        t.color = color;
        t.text = txt;
        return t;
    }

    private void MakeButton(Transform parent, string name, string label, Vector2 pos, UnityEngine.Events.UnityAction onClick)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = new Vector2(160f, 40f);
        var img = go.GetComponent<Image>();
        img.color = new Color(0.12f, 0.16f, 0.24f, 0.95f);
        var btn = go.GetComponent<Button>();
        btn.targetGraphic = img;
        btn.onClick.AddListener(onClick);
        var tgo = new GameObject("Label", typeof(RectTransform), typeof(Text));
        tgo.transform.SetParent(go.transform, false);
        var trt = (RectTransform)tgo.transform;
        trt.anchorMin = Vector2.zero;
        trt.anchorMax = Vector2.one;
        trt.offsetMin = Vector2.zero;
        trt.offsetMax = Vector2.zero;
        var t = tgo.GetComponent<Text>();
        t.font = font;
        t.fontSize = 16;
        t.color = new Color(0.96f, 0.97f, 1f, 1f);
        t.alignment = TextAnchor.MiddleCenter;
        t.text = label;
    }

    private void Select(string hero)
    {
        SelectedHero = hero;
        ApplySelection();
        if (panel != null) panel.SetActive(false);
    }

    public void ApplySelection()
    {
        foreach (var h in FindObjectsByType<NetworkHeroMotor>(FindObjectsSortMode.None))
        {
            if (h == null) continue;
            bool isSpiks = h.gameObject.name.Contains("Spiks");
            if (SelectedHero == "Hero")
            {
                if (isSpiks) h.gameObject.SetActive(false);
                else h.gameObject.SetActive(true);
            }
            else
            {
                if (isSpiks) h.gameObject.SetActive(true);
                else h.gameObject.SetActive(false);
            }
        }
    }

    public void Show()
    {
        if (panel != null) panel.SetActive(true);
    }
}