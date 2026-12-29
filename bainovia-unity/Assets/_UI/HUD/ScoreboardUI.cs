using System.Collections.Generic;

using UnityEngine;

using UnityEngine.UI;

using Bainovia.Data;



public class ScoreboardUI : MonoBehaviour

{

    public static ScoreboardUI Instance;

    private GameObject panel;

    private Text body;

    private Font font;



    void Awake()
    {
        KeyBindingRegistry.Register("Scoreboard", KeyCode.Tab);

        Instance = this;

        font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        Build();

    }



    private void Build()

    {

        var canvas = FindObjectOfType<Canvas>();

        if (canvas == null) return;

        panel = new GameObject("ScoreboardPanel", typeof(RectTransform), typeof(Image));

        panel.transform.SetParent(canvas.transform, false);

        var rt = (RectTransform)panel.transform;

        rt.anchorMin = new Vector2(0.5f, 0.5f);

        rt.anchorMax = new Vector2(0.5f, 0.5f);

        rt.pivot = new Vector2(0.5f, 0.5f);

        rt.sizeDelta = new Vector2(720f, 420f);

        var img = panel.GetComponent<Image>();

        img.color = new Color(0.04f, 0.06f, 0.11f, 0.92f);

        panel.SetActive(false);



        var title = MakeText(panel.transform, "ScoreboardTitle", "SCOREBOARD", 20, new Color(1f, 0.85f, 0.3f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -12), new Vector2(700, 24));

        title.alignment = TextAnchor.MiddleCenter;



        var bodyGo = new GameObject("ScoreboardBody", typeof(RectTransform), typeof(Text));

        bodyGo.transform.SetParent(panel.transform, false);

        var bodyRt = (RectTransform)bodyGo.transform;

        bodyRt.anchorMin = new Vector2(0f, 0f);

        bodyRt.anchorMax = new Vector2(1f, 1f);

        bodyRt.offsetMin = new Vector2(12f, 12f);

        bodyRt.offsetMax = new Vector2(-12f, -40f);

        body = bodyGo.GetComponent<Text>();

        body.font = font;

        body.fontSize = 12;

        body.color = new Color(0.9f, 0.92f, 0.98f, 1f);

        body.alignment = TextAnchor.UpperLeft;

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



    void Update()

    {

        if (Bainovia.Core.MobaMatchState.Instance == null) return;

        if (Input.GetKeyDown(KeyCode.Tab))

        {

            if (panel != null) panel.SetActive(!panel.activeSelf);

        }

        if (panel != null && panel.activeSelf)

        {

            Refresh();

        }

    }



    private void Refresh()

    {

        if (body == null) return;

        var sb = new System.Text.StringBuilder();

        sb.AppendLine("Hero               K  D  A  CS  Gold  Lvl");
        var heroes = new System.Collections.Generic.List<Bainovia.Heroes.NetworkHeroMotor>();
        foreach (var h in FindObjectsOfType<Bainovia.Heroes.NetworkHeroMotor>())
            heroes.Add(h);
        heroes.Sort((a, b) => a.NetworkObjectId.CompareTo(b.NetworkObjectId));
        foreach (var h in heroes)
        {
            string name = h.gameObject.name;
            if (name.Length > 16) name = name.Substring(0, 16);
            sb.AppendLine(string.Format("{0,-16} {1,2} {2,2} {3,2} {4,3} {5,5}  {6,2}",
                name, h.Kills, h.Deaths, h.Assists, h.CS, h.Gold, h.Level));
        }
        body.text = sb.ToString();

    }

}