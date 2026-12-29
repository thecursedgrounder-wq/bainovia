using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UI;
using Bainovia.Combat;
using Bainovia.Data;
using Bainovia.Heroes;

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
        rt.pivot = new Vector2(0.5f, 1f);
        rt.sizeDelta = new Vector2(760f, 520f);
        var img = panel.GetComponent<Image>();
        img.color = new Color(0.04f, 0.06f, 0.11f, 0.92f);
        panel.SetActive(false);

        var title = MakeText(panel.transform, "ScoreboardTitle", "SCOREBOARD", 20, new Color(1f, 0.85f, 0.3f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -12), new Vector2(740, 24));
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
        body.supportRichText = true;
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
        body.text = BuildScoreboardText();
    }

    public string GetScoreboardText()
    {
        return BuildScoreboardText();
    }

    private string BuildScoreboardText()
    {
        var sb = new StringBuilder();
        var heroes = new List<NetworkHeroMotor>();
        foreach (var h in FindObjectsOfType<NetworkHeroMotor>()) heroes.Add(h);
        // Sort by team then network id (lane/role order).
        heroes.Sort((a, b) =>
        {
            int t = a.Team.CompareTo(b.Team);
            if (t != 0) return t;
            return a.NetworkObjectId.CompareTo(b.NetworkObjectId);
        });

        sb.AppendLine("Hero                Lvl  K  D  A  CS   Gold  Items");
        TeamId? currentTeam = null;
        foreach (var h in heroes)
        {
            if (currentTeam == null || h.Team != currentTeam)
            {
                currentTeam = h.Team;
                string teamName = h.Team == TeamId.NorthStormborn ? "BLUE TEAM" : "RED TEAM";
                string color = h.Team == TeamId.NorthStormborn ? "#4FC3F7" : "#EF5350";
                sb.AppendLine($"<color={color}>{teamName}</color>");
            }
            string name = h.gameObject.name;
            if (name.Length > 16) name = name.Substring(0, 16);
            string lvlStr;
            if (!h.IsAlive)
            {
                lvlStr = $"R{Mathf.CeilToInt(h.RespawnRemaining)}";
            }
            else
            {
                lvlStr = h.Level.ToString();
            }
            string items = h.Items != null && h.Items.Count > 0 ? string.Join(",", h.Items) : "-";
            string colorTag = h.Team == TeamId.NorthStormborn ? "#4FC3F7" : "#EF5350";
            sb.AppendLine(string.Format("<color={0}>{1,-18} {2,3} {3,2} {4,2} {5,2} {6,3} {7,5}  {8}</color>",
                colorTag, name, lvlStr, h.Kills, h.Deaths, h.Assists, h.CS, h.Gold, items));
        }
        return sb.ToString();
    }
}
