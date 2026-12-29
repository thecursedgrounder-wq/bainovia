using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Bainovia.Data;
using Bainovia.Heroes;

public class ShopPanelUI : MonoBehaviour
{
    public static ShopPanelUI Instance;
    public GameObject panel;
    public bool IsOpen => panel != null && panel.activeSelf;

    private Transform hero;
    private NetworkHeroMotor heroMotor;
    private Text goldText;
    private Text ownedText;
    private Text msgText;
    private readonly Button[] itemButtons = new Button[MobaItems.Items.Length];
    private readonly Text[] itemLabels = new Text[MobaItems.Items.Length];
    private float msgTimer;
    private Font font;
    private bool _manualToggle;

    void Awake()
    {
        KeyBindingRegistry.Register("Shop (toggle)", KeyCode.B);
        Instance = this;
        font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        Build();
    }

    private void Build()
    {
        if (panel == null) return;
        var prt = panel.GetComponent<RectTransform>();
        if (prt != null) prt.sizeDelta = new Vector2(520f, 560f);

        // Gold
        var goldGo = new GameObject("ShopGold", typeof(RectTransform), typeof(Text));
        goldGo.transform.SetParent(panel.transform, false);
        var goldRt = (RectTransform)goldGo.transform;
        goldRt.anchorMin = new Vector2(0f, 1f);
        goldRt.anchorMax = new Vector2(1f, 1f);
        goldRt.pivot = new Vector2(0.5f, 1f);
        goldRt.anchoredPosition = new Vector2(0f, -46f);
        goldRt.sizeDelta = new Vector2(-24f, 22f);
        goldText = goldGo.GetComponent<Text>();
        goldText.font = font;
        goldText.fontSize = 16;
        goldText.color = new Color(1f, 0.85f, 0.3f, 1f);
        goldText.alignment = TextAnchor.MiddleCenter;

        // Message
        var msgGo = new GameObject("ShopMsg", typeof(RectTransform), typeof(Text));
        msgGo.transform.SetParent(panel.transform, false);
        var msgRt = (RectTransform)msgGo.transform;
        msgRt.anchorMin = new Vector2(0f, 1f);
        msgRt.anchorMax = new Vector2(1f, 1f);
        msgRt.pivot = new Vector2(0.5f, 1f);
        msgRt.anchoredPosition = new Vector2(0f, -72f);
        msgRt.sizeDelta = new Vector2(-24f, 20f);
        msgText = msgGo.GetComponent<Text>();
        msgText.font = font;
        msgText.fontSize = 13;
        msgText.color = new Color(1f, 0.55f, 0.45f, 1f);
        msgText.alignment = TextAnchor.MiddleCenter;

        // Item rows
        float y = -104f;
        for (int i = 0; i < MobaItems.Items.Length; i++)
        {
            int idx = i;
            var rowGo = new GameObject("ShopItem" + i, typeof(RectTransform), typeof(Image), typeof(Button));
            rowGo.transform.SetParent(panel.transform, false);
            var rowRt = (RectTransform)rowGo.transform;
            rowRt.anchorMin = new Vector2(0f, 1f);
            rowRt.anchorMax = new Vector2(1f, 1f);
            rowRt.pivot = new Vector2(0.5f, 1f);
            rowRt.anchoredPosition = new Vector2(0f, y);
            rowRt.sizeDelta = new Vector2(-24f, 52f);

            var img = rowGo.GetComponent<Image>();
            img.color = new Color(0.06f, 0.08f, 0.14f, 0.95f);

            var btn = rowGo.GetComponent<Button>();
            btn.targetGraphic = img;
            btn.onClick.AddListener(() => OnBuy(idx));
            itemButtons[i] = btn;

            // Item icon (simple colored square).
            var iconGo = new GameObject("Icon", typeof(RectTransform), typeof(Image));
            iconGo.transform.SetParent(rowGo.transform, false);
            var iconRt = (RectTransform)iconGo.transform;
            iconRt.anchorMin = new Vector2(0f, 0.5f);
            iconRt.anchorMax = new Vector2(0f, 0.5f);
            iconRt.pivot = new Vector2(0f, 0.5f);
            iconRt.anchoredPosition = new Vector2(4f, 0f);
            iconRt.sizeDelta = new Vector2(28f, 28f);
            var iconImg = iconGo.GetComponent<Image>();
            Color[] iconColors = { new Color(0.9f,0.3f,0.3f,1f), new Color(0.9f,0.6f,0.2f,1f), new Color(0.3f,0.9f,0.4f,1f), new Color(0.3f,0.7f,0.9f,1f), new Color(0.7f,0.7f,0.7f,1f), new Color(0.9f,0.9f,0.3f,1f) };
            iconImg.color = iconColors[i % iconColors.Length];

            var nameGo = new GameObject("Name", typeof(RectTransform), typeof(Text));
            nameGo.transform.SetParent(rowGo.transform, false);
            var nameRt = (RectTransform)nameGo.transform;
            nameRt.anchorMin = new Vector2(0f, 0.5f);
            nameRt.anchorMax = new Vector2(0.7f, 1f);
            nameRt.offsetMin = new Vector2(36f, 0f);
            nameRt.offsetMax = new Vector2(-4f, -4f);
            var nameTxt = nameGo.GetComponent<Text>();
            nameTxt.font = font;
            nameTxt.fontSize = 14;
            nameTxt.color = new Color(0.96f, 0.97f, 1f, 1f);
            nameTxt.alignment = TextAnchor.MiddleLeft;
            nameTxt.text = MobaItems.Items[i].Name;

            var bonusGo = new GameObject("Bonus", typeof(RectTransform), typeof(Text));
            bonusGo.transform.SetParent(rowGo.transform, false);
            var bonusRt = (RectTransform)bonusGo.transform;
            bonusRt.anchorMin = new Vector2(0f, 0f);
            bonusRt.anchorMax = new Vector2(0.7f, 0.5f);
            bonusRt.offsetMin = new Vector2(36f, 4f);
            bonusRt.offsetMax = new Vector2(-4f, 0f);
            var bonusTxt = bonusGo.GetComponent<Text>();
            bonusTxt.font = font;
            bonusTxt.fontSize = 11;
            bonusTxt.color = new Color(0.62f, 0.68f, 0.76f, 1f);
            bonusTxt.alignment = TextAnchor.MiddleLeft;
            bonusTxt.text = MobaItems.Items[i].BonusText;

            var costGo = new GameObject("Cost", typeof(RectTransform), typeof(Text));
            costGo.transform.SetParent(rowGo.transform, false);
            var costRt = (RectTransform)costGo.transform;
            costRt.anchorMin = new Vector2(0.7f, 0f);
            costRt.anchorMax = new Vector2(1f, 1f);
            costRt.offsetMin = new Vector2(4f, 0f);
            costRt.offsetMax = new Vector2(-8f, 0f);
            var costTxt = costGo.GetComponent<Text>();
            costTxt.font = font;
            costTxt.fontSize = 14;
            costTxt.color = new Color(1f, 0.85f, 0.3f, 1f);
            costTxt.alignment = TextAnchor.MiddleRight;
            costTxt.text = MobaItems.Items[i].Cost + " g";
            itemLabels[i] = costTxt;

            y -= 58f;
        }

        // Owned
        var ownedGo = new GameObject("ShopOwned", typeof(RectTransform), typeof(Text));
        ownedGo.transform.SetParent(panel.transform, false);
        var ownedRt = (RectTransform)ownedGo.transform;
        ownedRt.anchorMin = new Vector2(0f, 0f);
        ownedRt.anchorMax = new Vector2(1f, 0f);
        ownedRt.pivot = new Vector2(0.5f, 0f);
        ownedRt.anchoredPosition = new Vector2(0f, 8f);
        ownedRt.sizeDelta = new Vector2(-24f, 60f);
        ownedText = ownedGo.GetComponent<Text>();
        ownedText.font = font;
        ownedText.fontSize = 12;
        ownedText.color = new Color(0.85f, 0.9f, 1f, 1f);
        ownedText.alignment = TextAnchor.UpperLeft;
        ownedText.horizontalOverflow = HorizontalWrapMode.Wrap;

        // Sell button
        var sellGo = new GameObject("ShopSell", typeof(RectTransform), typeof(Image), typeof(Button));
        sellGo.transform.SetParent(panel.transform, false);
        var sellRt = (RectTransform)sellGo.transform;
        sellRt.anchorMin = new Vector2(0.5f, 0f);
        sellRt.anchorMax = new Vector2(0.5f, 0f);
        sellRt.pivot = new Vector2(0.5f, 0f);
        sellRt.anchoredPosition = new Vector2(0f, 72f);
        sellRt.sizeDelta = new Vector2(160f, 30f);
        var sellImg = sellGo.GetComponent<Image>();
        sellImg.color = new Color(0.16f, 0.12f, 0.10f, 0.95f);
        var sellBtn = sellGo.GetComponent<Button>();
        sellBtn.targetGraphic = sellImg;
        sellBtn.onClick.AddListener(() =>
        {
            if (heroMotor != null && heroMotor.Items.Count > 0)
            {
                bool ok = heroMotor.TrySellItem(heroMotor.Items.Count - 1, out string r);
                msgText.text = ok ? "Sold (70% refund)" : r;
                msgTimer = 2f;
            }
        });
        var sellLbl = new GameObject("Label", typeof(RectTransform), typeof(Text));
        sellLbl.transform.SetParent(sellGo.transform, false);
        var sellLrt = (RectTransform)sellLbl.transform;
        sellLrt.anchorMin = Vector2.zero;
        sellLrt.anchorMax = Vector2.one;
        sellLrt.offsetMin = Vector2.zero;
        sellLrt.offsetMax = Vector2.zero;
        var sellTxt = sellLbl.GetComponent<Text>();
        sellTxt.font = font;
        sellTxt.fontSize = 13;
        sellTxt.color = new Color(1f, 0.7f, 0.4f, 1f);
        sellTxt.alignment = TextAnchor.MiddleCenter;
        sellTxt.text = "Sell last item";
    }

    void Update()
    {
        if (hero == null)
        {
            heroMotor = FindObjectOfType<NetworkHeroMotor>();
            if (heroMotor != null) hero = heroMotor.transform;
        }

        bool near = hero != null && MobaMap.IsInShopRange(hero.position);
        // B key toggles the shop panel manually.
        if (Input.GetKeyDown(KeyCode.B) && panel != null)
        {
            panel.SetActive(!panel.activeSelf);
            _manualToggle = panel.activeSelf;
        }
        else if (panel != null)
        {
            if (near && !panel.activeSelf && !_manualToggle)
            {
                panel.SetActive(true);
            }
            else if (!near && panel.activeSelf && !_manualToggle)
            {
                panel.SetActive(false);
            }
            if (!near) _manualToggle = false;
        }

        if (msgTimer > 0f)
        {
            msgTimer -= Time.deltaTime;
            if (msgTimer <= 0f && msgText != null) msgText.text = "";
        }

        // Number keys buy items while shop is open.
        if (IsOpen)
        {
            for (int i = 0; i < MobaItems.Items.Length && i < 6; i++)
            {
                if (Input.GetKeyDown(KeyCode.Alpha1 + i))
                {
                    OnBuy(i);
                }
            }
            Refresh();
        }
    }

    private void Refresh()
    {
        if (heroMotor == null) heroMotor = FindObjectOfType<NetworkHeroMotor>();
        if (goldText != null)
            goldText.text = "Gold: " + (heroMotor != null ? heroMotor.Gold : 0) + " g";

        if (ownedText != null)
        {
            int count = heroMotor != null ? heroMotor.ItemCount : 0;
            string list = (heroMotor != null && heroMotor.Items.Count > 0)
                ? string.Join(", ", heroMotor.Items)
                : "none";
            ownedText.text = "Owned (" + count + "/" + MobaItems.MaxItems + "): " + list;
        }

        for (int i = 0; i < MobaItems.Items.Length; i++)
        {
            if (itemButtons[i] == null) continue;
            bool canAfford = heroMotor != null && heroMotor.Gold >= MobaItems.Items[i].Cost;
            bool hasSlot = heroMotor != null && heroMotor.ItemCount < MobaItems.MaxItems;
            bool inRange = hero != null && MobaMap.IsInShopRange(hero.position);
            bool interactable = canAfford && hasSlot && inRange;
            itemButtons[i].interactable = interactable;

            var img = itemButtons[i].targetGraphic as Image;
            if (img != null)
            {
                Color c = img.color;
                c.a = interactable ? 0.95f : 0.45f;
                img.color = c;
            }
            if (itemLabels[i] != null)
            {
                if (canAfford)
                {
                    itemLabels[i].text = MobaItems.Items[i].Cost + " g";
                    itemLabels[i].color = new Color(1f, 0.85f, 0.3f, 1f);
                }
                else
                {
                    int missing = MobaItems.Items[i].Cost - (heroMotor != null ? heroMotor.Gold : 0);
                    itemLabels[i].text = "need " + missing + " g";
                    itemLabels[i].color = new Color(0.55f, 0.55f, 0.55f, 1f);
                }
            }
        }
    }

    private void OnBuy(int index)
    {
        if (heroMotor == null) heroMotor = FindObjectOfType<NetworkHeroMotor>();
        if (heroMotor == null) { ShowMsg("No hero"); return; }
        bool ok = heroMotor.TryBuyItem(index, out string reason);
        if (ok)
        {
            ShowMsg("Bought " + MobaItems.Items[index].Name);
        }
        else
        {
            ShowMsg(string.IsNullOrEmpty(reason) ? "Cannot buy" : reason);
        }
    }

    private void ShowMsg(string msg)
    {
        if (msgText == null) return;
        msgText.text = msg;
        msgTimer = 3f;
    }
}
