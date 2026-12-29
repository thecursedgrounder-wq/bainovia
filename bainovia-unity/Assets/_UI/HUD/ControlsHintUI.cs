using UnityEngine;
using UnityEngine.UI;

public class ControlsHintUI : MonoBehaviour
{
    public static ControlsHintUI Instance;
    private GameObject panel;
    private Font font;

    void Awake()
    {
        Instance = this;
        font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        Build();
    }

    private void Build()
    {
        var canvas = FindObjectOfType<Canvas>();
        if (canvas == null) return;
        panel = new GameObject("ControlsHintPanel", typeof(RectTransform), typeof(Image));
        panel.transform.SetParent(canvas.transform, false);
        var rt = (RectTransform)panel.transform;
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(420f, 300f);
        var img = panel.GetComponent<Image>();
        img.color = new Color(0.04f, 0.06f, 0.11f, 0.92f);
        panel.SetActive(false);

        string[] lines = new string[]
        {
            "CONTROLS",
            "WASD - Move     Mouse - Aim",
            "Q/W/E/R - Abilities",
            "D/F - Summoner spells",
            "Shift - Dash     B - Shop",
            "Tab - Scoreboard     Esc - Pause",
            "",
            "Press any key to close"
        };
        float y = -20f;
        foreach (var line in lines)
        {
            var go = new GameObject("HintLine", typeof(RectTransform), typeof(Text));
            go.transform.SetParent(panel.transform, false);
            var lrt = (RectTransform)go.transform;
            lrt.anchorMin = new Vector2(0f, 1f);
            lrt.anchorMax = new Vector2(1f, 1f);
            lrt.pivot = new Vector2(0.5f, 1f);
            lrt.anchoredPosition = new Vector2(0f, y);
            lrt.sizeDelta = new Vector2(-20f, 24f);
            var t = go.GetComponent<Text>();
            t.font = font;
            t.fontSize = 14;
            t.color = new Color(0.9f, 0.92f, 0.98f, 1f);
            t.alignment = TextAnchor.MiddleCenter;
            t.text = line;
            y -= 26f;
        }
    }

    void Update()
    {
        if (Bainovia.Core.MobaMatchState.Instance == null) return;
        if (panel == null) return;
        // Show once per match.
        if (Bainovia.Core.MobaMatchState.Instance != lastInstance)
        {
            lastInstance = Bainovia.Core.MobaMatchState.Instance;
            shown = false;
        }
        // Only show in a real match, not in lanedemo capture mode.
        if (!shown && Bainovia.Core.MobaMatchState.Instance != null && !isLanedemo)
        {
            panel.SetActive(true);
            shown = true;
        }
        if (panel.activeSelf && (Input.anyKeyDown))
        {
            panel.SetActive(false);
        }
    }

    private bool shown = false;
    private Bainovia.Core.MobaMatchState lastInstance;
    private bool isLanedemo = (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-lanedemo") >= 0);
}