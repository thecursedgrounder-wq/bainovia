using System.Text;
using UnityEngine;
using UnityEngine.UI;

public class ControlsPanelUI : MonoBehaviour
{
    public static ControlsPanelUI Instance { get; private set; }
    public static bool IsOpen { get; private set; }

    GameObject root;
    Text bodyText;
    Font font;

    void Awake() { Instance = this; font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); BuildUI(); root.SetActive(false); }

    void BuildUI()
    {
        var canvas = FindObjectOfType<Canvas>();
        if (canvas == null) return;
        root = new GameObject("ControlsPanel", typeof(RectTransform), typeof(Image));
        root.transform.SetParent(canvas.transform, false);
        var rt = (RectTransform)root.transform;
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = Vector2.zero;
        rt.sizeDelta = new Vector2(420f, 520f);
        var img = root.GetComponent<Image>();
        img.color = new Color(0.05f, 0.07f, 0.12f, 0.95f);

        var titleGo = new GameObject("Title", typeof(RectTransform), typeof(Text));
        titleGo.transform.SetParent(root.transform, false);
        var trt = (RectTransform)titleGo.transform;
        trt.anchorMin = new Vector2(0f, 1f);
        trt.anchorMax = new Vector2(1f, 1f);
        trt.pivot = new Vector2(0.5f, 1f);
        trt.anchoredPosition = new Vector2(0f, -8f);
        trt.sizeDelta = new Vector2(0f, 30f);
        var title = titleGo.GetComponent<Text>();
        title.font = font;
        title.fontSize = 18;
        title.color = Color.white;
        title.alignment = TextAnchor.MiddleCenter;
        title.text = "Controls";

        var bodyGo = new GameObject("Body", typeof(RectTransform), typeof(Text));
        bodyGo.transform.SetParent(root.transform, false);
        var brt = (RectTransform)bodyGo.transform;
        brt.anchorMin = new Vector2(0f, 0f);
        brt.anchorMax = new Vector2(1f, 1f);
        brt.offsetMin = new Vector2(16f, 40f);
        brt.offsetMax = new Vector2(-16f, -44f);
        bodyText = bodyGo.GetComponent<Text>();
        bodyText.font = font;
        bodyText.fontSize = 14;
        bodyText.color = Color.white;
        bodyText.alignment = TextAnchor.UpperLeft;

        var closeGo = new GameObject("Close", typeof(RectTransform), typeof(Button), typeof(Image));
        closeGo.transform.SetParent(root.transform, false);
        var crt = (RectTransform)closeGo.transform;
        crt.anchorMin = new Vector2(0.5f, 0f);
        crt.anchorMax = new Vector2(0.5f, 0f);
        crt.pivot = new Vector2(0.5f, 0f);
        crt.anchoredPosition = new Vector2(0f, 8f);
        crt.sizeDelta = new Vector2(120f, 28f);
        var closeImg = closeGo.GetComponent<Image>();
        closeImg.color = new Color(0.2f, 0.3f, 0.5f, 1f);
        var closeBtn = closeGo.GetComponent<Button>();
        closeBtn.onClick.AddListener(Hide);
        var closeTxtGo = new GameObject("Label", typeof(RectTransform), typeof(Text));
        closeTxtGo.transform.SetParent(closeGo.transform, false);
        var ctrl = (RectTransform)closeTxtGo.transform;
        ctrl.anchorMin = Vector2.zero;
        ctrl.anchorMax = Vector2.one;
        ctrl.offsetMin = Vector2.zero;
        ctrl.offsetMax = Vector2.zero;
        var closeTxt = closeTxtGo.GetComponent<Text>();
        closeTxt.font = font;
        closeTxt.fontSize = 14;
        closeTxt.color = Color.white;
        closeTxt.alignment = TextAnchor.MiddleCenter;
        closeTxt.text = "Close";
    }

    public static void Show()
    {
        if (Instance == null)
        {
            var go = new GameObject("ControlsPanelUI");
            go.AddComponent<ControlsPanelUI>();
        }
        if (Instance == null) return;
        Instance.root.SetActive(true);
        IsOpen = true;
        Instance.RebuildText();
    }

    public static void Hide()
    {
        if (Instance == null) return;
        Instance.root.SetActive(false);
        IsOpen = false;
    }

    void RebuildText()
    {
        if (bodyText == null) return;
        var sb = new StringBuilder();
        foreach (var b in KeyBindingRegistry.GetAll())
            sb.AppendLine(KeyBindingRegistry.FormatKey(b.Key).PadRight(16) + " " + b.Action);
        bodyText.text = sb.ToString();
        // Print to log for verification.
        Debug.Log("CONTROLS PANEL BUILT:\n" + bodyText.text);
    }
}