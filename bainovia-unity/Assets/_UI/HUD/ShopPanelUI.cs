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
    private Text msgText;
    private Text keyHint;
    private Text detailName;
    private Text detailBonus;
    private Text detailPrice;
    private Button buyBtn;
    private Button sellBtn;
    private Text sellLabel;

    private readonly Button[] rowBtns = new Button[MobaItems.Items.Length];
    private readonly Text[] rowNames = new Text[MobaItems.Items.Length];
    private readonly Text[] rowPrices = new Text[MobaItems.Items.Length];
    private readonly Text[] rowNotes = new Text[MobaItems.Items.Length];

    private readonly Image[] slotImages = new Image[MobaItems.MaxItems];
    private readonly Text[] slotTexts = new Text[MobaItems.MaxItems];

    private int selectedRow = 0;
    private int selectedSlot = 0;
    private float msgTimer;
    private Font font;

    void Awake()
    {
        KeyBindingRegistry.Register("Shop (toggle)", KeyCode.P);
        Instance = this;
        font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        Build();
    }

    private void Build()
    {
        if (panel == null) return;
        var prt = panel.GetComponent<RectTransform>();
        if (prt != null) prt.sizeDelta = new Vector2(860f, 560f);

        // Title
        var titleGo = new GameObject("ShopTitle", typeof(RectTransform), typeof(Text));
        titleGo.transform.SetParent(panel.transform, false);
        var titleRt = (RectTransform)titleGo.transform;
        titleRt.anchorMin = new Vector2(0f, 1f);
        titleRt.anchorMax = new Vector2(0f, 1f);
        titleRt.pivot = new Vector2(0f, 1f);
        titleRt.anchoredPosition = new Vector2(20f, -14f);
        titleRt.sizeDelta = new Vector2(200f, 24f);
        var titleTxt = titleGo.GetComponent<Text>();
        titleTxt.font = font;
        titleTxt.fontSize = 20;
        titleTxt.color = new Color(1f, 0.85f, 0.3f, 1f);
        titleTxt.alignment = TextAnchor.MiddleLeft;
        titleTxt.text = "SHOP";

        // Gold (top right)
        var goldGo = new GameObject("ShopGold", typeof(RectTransform), typeof(Text));
        goldGo.transform.SetParent(panel.transform, false);
        var goldRt = (RectTransform)goldGo.transform;
        goldRt.anchorMin = new Vector2(1f, 1f);
        goldRt.anchorMax = new Vector2(1f, 1f);
        goldRt.pivot = new Vector2(1f, 1f);
        goldRt.anchoredPosition = new Vector2(-20f, -14f);
        goldRt.sizeDelta = new Vector2(220f, 24f);
        goldText = goldGo.GetComponent<Text>();
        goldText.font = font;
        goldText.fontSize = 16;
        goldText.color = new Color(1f, 0.85f, 0.3f, 1f);
        goldText.alignment = TextAnchor.MiddleRight;

        // Message line
        var msgGo = new GameObject("ShopMsg", typeof(RectTransform), typeof(Text));
        msgGo.transform.SetParent(panel.transform, false);
        var msgRt = (RectTransform)msgGo.transform;
        msgRt.anchorMin = new Vector2(0.5f, 1f);
        msgRt.anchorMax = new Vector2(0.5f, 1f);
        msgRt.pivot = new Vector2(0.5f, 1f);
        msgRt.anchoredPosition = new Vector2(0f, -44f);
        msgRt.sizeDelta = new Vector2(820f, 20f);
        msgText = msgGo.GetComponent<Text>();
        msgText.font = font;
        msgText.fontSize = 13;
        msgText.color = new Color(1f, 0.55f, 0.45f, 1f);
        msgText.alignment = TextAnchor.MiddleCenter;

        // Left column: item rows
        float rowY = -74f;
        for (int i = 0; i < MobaItems.Items.Length; i++)
        {
            int idx = i;
            var rowGo = new GameObject("ShopItem" + i, typeof(RectTransform), typeof(Image), typeof(Button));
            rowGo.transform.SetParent(panel.transform, false);
            var rowRt = (RectTransform)rowGo.transform;
            rowRt.anchorMin = new Vector2(0f, 1f);
            rowRt.anchorMax = new Vector2(0f, 1f);
            rowRt.pivot = new Vector2(0f, 1f);
            rowRt.anchoredPosition = new Vector2(20f, rowY);
            rowRt.sizeDelta = new Vector2(390f, 44f);

            var img = rowGo.GetComponent<Image>();
            img.color = new Color(0.06f, 0.08f, 0.14f, 0.95f);

            var btn = rowGo.GetComponent<Button>();
            btn.targetGraphic = img;
            btn.onClick.AddListener(() => { selectedRow = idx; OnBuy(idx); });
            rowBtns[i] = btn;

            // Name
            var nameGo = new GameObject("Name", typeof(RectTransform), typeof(Text));
            nameGo.transform.SetParent(rowGo.transform, false);
            var nameRt = (RectTransform)nameGo.transform;
            nameRt.anchorMin = new Vector2(0f, 0f);
            nameRt.anchorMax = new Vector2(0.62f, 1f);
            nameRt.offsetMin = new Vector2(8f, 0f);
            nameRt.offsetMax = new Vector2(-4f, 0f);
            var nameTxt = nameGo.GetComponent<Text>();
            nameTxt.font = font;
            nameTxt.fontSize = 14;
            nameTxt.color = new Color(0.96f, 0.97f, 1f, 1f);
            nameTxt.alignment = TextAnchor.MiddleLeft;
            nameTxt.text = MobaItems.Items[i].Name;
            rowNames[i] = nameTxt;

            // Price
            var priceGo = new GameObject("Price", typeof(RectTransform), typeof(Text));
            priceGo.transform.SetParent(rowGo.transform, false);
            var priceRt = (RectTransform)priceGo.transform;
            priceRt.anchorMin = new Vector2(0.62f, 0f);
            priceRt.anchorMax = new Vector2(1f, 1f);
            priceRt.offsetMin = new Vector2(4f, 0f);
            priceRt.offsetMax = new Vector2(-8f, 0f);
            var priceTxt = priceGo.GetComponent<Text>();
            priceTxt.font = font;
            priceTxt.fontSize = 14;
            priceTxt.color = new Color(1f, 0.85f, 0.3f, 1f);
            priceTxt.alignment = TextAnchor.MiddleRight;
            priceTxt.text = MobaItems.Items[i].Cost + " g";
            rowPrices[i] = priceTxt;

            // Note (under price, for unaffordable)
            var noteGo = new GameObject("Note", typeof(RectTransform), typeof(Text));
            noteGo.transform.SetParent(rowGo.transform, false);
            var noteRt = (RectTransform)noteGo.transform;
            noteRt.anchorMin = new Vector2(0.62f, 0f);
            noteRt.anchorMax = new Vector2(1f, 0f);
            noteRt.pivot = new Vector2(1f, 0f);
            noteRt.anchoredPosition = new Vector2(-8f, 2f);
            noteRt.sizeDelta = new Vector2(120f, 14f);
            var noteTxt = noteGo.GetComponent<Text>();
            noteTxt.font = font;
            noteTxt.fontSize = 10;
            noteTxt.color = new Color(0.55f, 0.55f, 0.55f, 1f);
            noteTxt.alignment = TextAnchor.MiddleRight;
            noteTxt.text = "";
            rowNotes[i] = noteTxt;

            rowY -= 50f;
        }

        // Right column: detail
        float detailX = 420f;
        var dNameGo = new GameObject("DetailName", typeof(RectTransform), typeof(Text));
        dNameGo.transform.SetParent(panel.transform, false);
        var dNameRt = (RectTransform)dNameGo.transform;
        dNameRt.anchorMin = new Vector2(0f, 1f);
        dNameRt.anchorMax = new Vector2(0f, 1f);
        dNameRt.pivot = new Vector2(0f, 1f);
        dNameRt.anchoredPosition = new Vector2(detailX, -74f);
        dNameRt.sizeDelta = new Vector2(420f, 26f);
        detailName = dNameGo.GetComponent<Text>();
        detailName.font = font;
        detailName.fontSize = 18;
        detailName.color = new Color(1f, 0.85f, 0.3f, 1f);
        detailName.alignment = TextAnchor.MiddleLeft;

        var dBonusGo = new GameObject("DetailBonus", typeof(RectTransform), typeof(Text));
        dBonusGo.transform.SetParent(panel.transform, false);
        var dBonusRt = (RectTransform)dBonusGo.transform;
        dBonusRt.anchorMin = new Vector2(0f, 1f);
        dBonusRt.anchorMax = new Vector2(0f, 1f);
        dBonusRt.pivot = new Vector2(0f, 1f);
        dBonusRt.anchoredPosition = new Vector2(detailX, -104f);
        dBonusRt.sizeDelta = new Vector2(420f, 60f);
        detailBonus = dBonusGo.GetComponent<Text>();
        detailBonus.font = font;
        detailBonus.fontSize = 14;
        detailBonus.color = new Color(0.85f, 0.9f, 1f, 1f);
        detailBonus.alignment = TextAnchor.UpperLeft;
        detailBonus.horizontalOverflow = HorizontalWrapMode.Wrap;
        detailBonus.verticalOverflow = VerticalWrapMode.Overflow;

        var dPriceGo = new GameObject("DetailPrice", typeof(RectTransform), typeof(Text));
        dPriceGo.transform.SetParent(panel.transform, false);
        var dPriceRt = (RectTransform)dPriceGo.transform;
        dPriceRt.anchorMin = new Vector2(0f, 1f);
        dPriceRt.anchorMax = new Vector2(0f, 1f);
        dPriceRt.pivot = new Vector2(0f, 1f);
        dPriceRt.anchoredPosition = new Vector2(detailX, -170f);
        dPriceRt.sizeDelta = new Vector2(420f, 22f);
        detailPrice = dPriceGo.GetComponent<Text>();
        detailPrice.font = font;
        detailPrice.fontSize = 16;
        detailPrice.color = new Color(1f, 0.85f, 0.3f, 1f);
        detailPrice.alignment = TextAnchor.MiddleLeft;

        // Buy button
        var buyGo = new GameObject("BuyBtn", typeof(RectTransform), typeof(Image), typeof(Button));
        buyGo.transform.SetParent(panel.transform, false);
        var buyRt = (RectTransform)buyGo.transform;
        buyRt.anchorMin = new Vector2(0f, 1f);
        buyRt.anchorMax = new Vector2(0f, 1f);
        buyRt.pivot = new Vector2(0f, 1f);
        buyRt.anchoredPosition = new Vector2(detailX, -200f);
        buyRt.sizeDelta = new Vector2(180f, 34f);
        var buyImg = buyGo.GetComponent<Image>();
        buyImg.color = new Color(0.12f, 0.20f, 0.12f, 0.95f);
        buyBtn = buyGo.GetComponent<Button>();
        buyBtn.targetGraphic = buyImg;
        buyBtn.onClick.AddListener(() => OnBuy(selectedRow));
        var buyLblGo = new GameObject("Label", typeof(RectTransform), typeof(Text));
        buyLblGo.transform.SetParent(buyGo.transform, false);
        var buyLblRt = (RectTransform)buyLblGo.transform;
        buyLblRt.anchorMin = Vector2.zero;
        buyLblRt.anchorMax = Vector2.one;
        buyLblRt.offsetMin = Vector2.zero;
        buyLblRt.offsetMax = Vector2.zero;
        var buyLbl = buyLblGo.GetComponent<Text>();
        buyLbl.font = font;
        buyLbl.fontSize = 14;
        buyLbl.color = new Color(0.4f, 1f, 0.5f, 1f);
        buyLbl.alignment = TextAnchor.MiddleCenter;
        buyLbl.text = "Buy";

        // Sell button
        var sellGo = new GameObject("SellBtn", typeof(RectTransform), typeof(Image), typeof(Button));
        sellGo.transform.SetParent(panel.transform, false);
        var sellRt = (RectTransform)sellGo.transform;
        sellRt.anchorMin = new Vector2(0f, 1f);
        sellRt.anchorMax = new Vector2(0f, 1f);
        sellRt.pivot = new Vector2(0f, 1f);
        sellRt.anchoredPosition = new Vector2(detailX + 200f, -200f);
        sellRt.sizeDelta = new Vector2(180f, 34f);
        var sellImg = sellGo.GetComponent<Image>();
        sellImg.color = new Color(0.20f, 0.12f, 0.10f, 0.95f);
        sellBtn = sellGo.GetComponent<Button>();
        sellBtn.targetGraphic = sellImg;
        sellBtn.onClick.AddListener(() => OnSellSelected());
        var sellLblGo = new GameObject("Label", typeof(RectTransform), typeof(Text));
        sellLblGo.transform.SetParent(sellGo.transform, false);
        var sellLblRt = (RectTransform)sellLblGo.transform;
        sellLblRt.anchorMin = Vector2.zero;
        sellLblRt.anchorMax = Vector2.one;
        sellLblRt.offsetMin = Vector2.zero;
        sellLblRt.offsetMax = Vector2.zero;
        sellLabel = sellLblGo.GetComponent<Text>();
        sellLabel.font = font;
        sellLabel.fontSize = 14;
        sellLabel.color = new Color(1f, 0.7f, 0.4f, 1f);
        sellLabel.alignment = TextAnchor.MiddleCenter;
        sellLabel.text = "Sell";

        // Bottom bar: 6 inventory slots
        float slotStartX = 20f;
        float slotW = 136f;
        float slotH = 44f;
        float slotY = -470f;
        for (int i = 0; i < MobaItems.MaxItems; i++)
        {
            int idx = i;
            var slotGo = new GameObject("InvSlot" + i, typeof(RectTransform), typeof(Image), typeof(Button));
            slotGo.transform.SetParent(panel.transform, false);
            var slotRt = (RectTransform)slotGo.transform;
            slotRt.anchorMin = new Vector2(0f, 1f);
            slotRt.anchorMax = new Vector2(0f, 1f);
            slotRt.pivot = new Vector2(0f, 1f);
            slotRt.anchoredPosition = new Vector2(slotStartX + i * (slotW + 6f), slotY);
            slotRt.sizeDelta = new Vector2(slotW, slotH);
            var slotImg = slotGo.GetComponent<Image>();
            slotImg.color = new Color(0.06f, 0.08f, 0.14f, 0.95f);
            slotImages[i] = slotImg;
            var slotBtn = slotGo.GetComponent<Button>();
            slotBtn.targetGraphic = slotImg;
            slotBtn.onClick.AddListener(() => { selectedSlot = idx; });
            var slotTxtGo = new GameObject("Label", typeof(RectTransform), typeof(Text));
            slotTxtGo.transform.SetParent(slotGo.transform, false);
            var slotTxtRt = (RectTransform)slotTxtGo.transform;
            slotTxtRt.anchorMin = Vector2.zero;
            slotTxtRt.anchorMax = Vector2.one;
            slotTxtRt.offsetMin = new Vector2(4f, 0f);
            slotTxtRt.offsetMax = new Vector2(-4f, 0f);
            var slotTxt = slotTxtGo.GetComponent<Text>();
            slotTxt.font = font;
            slotTxt.fontSize = 12;
            slotTxt.color = new Color(0.96f, 0.97f, 1f, 1f);
            slotTxt.alignment = TextAnchor.MiddleCenter;
            slotTxt.text = "empty";
            slotTexts[i] = slotTxt;
        }

        // Key hint
        var hintGo = new GameObject("KeyHint", typeof(RectTransform), typeof(Text));
        hintGo.transform.SetParent(panel.transform, false);
        var hintRt = (RectTransform)hintGo.transform;
        hintRt.anchorMin = new Vector2(0.5f, 0f);
        hintRt.anchorMax = new Vector2(0.5f, 0f);
        hintRt.pivot = new Vector2(0.5f, 0f);
        hintRt.anchoredPosition = new Vector2(0f, 8f);
        hintRt.sizeDelta = new Vector2(820f, 18f);
        keyHint = hintGo.GetComponent<Text>();
        keyHint.font = font;
        keyHint.fontSize = 11;
        keyHint.color = new Color(0.62f, 0.68f, 0.76f, 1f);
        keyHint.alignment = TextAnchor.MiddleCenter;
        keyHint.text = "Up/Down: select item   Enter: buy   Delete/X: sell slot   P/Esc: close";

        panel.SetActive(false);
    }

    void Update()
    {
        if (hero == null)
        {
            heroMotor = FindObjectOfType<NetworkHeroMotor>();
            if (heroMotor != null) hero = heroMotor.transform;
        }

        bool near = hero != null && MobaMap.IsInShopRange(hero.position);
        if (Input.GetKeyDown(KeyCode.P) && panel != null)
        {
            panel.SetActive(!panel.activeSelf);
        }
        else if (Input.GetKeyDown(KeyCode.Escape) && panel != null && panel.activeSelf)
        {
            panel.SetActive(false);
        }
        else if (panel != null)
        {
            if (near && !panel.activeSelf)
            {
                panel.SetActive(true);
            }
            else if (!near && panel.activeSelf)
            {
                panel.SetActive(false);
            }
        }

        // Keyboard nav when open
        if (IsOpen)
        {
            if (Input.GetKeyDown(KeyCode.UpArrow))
                selectedRow = (selectedRow - 1 + MobaItems.Items.Length) % MobaItems.Items.Length;
            if (Input.GetKeyDown(KeyCode.DownArrow))
                selectedRow = (selectedRow + 1) % MobaItems.Items.Length;
            if (Input.GetKeyDown(KeyCode.LeftArrow))
                selectedSlot = (selectedSlot - 1 + MobaItems.MaxItems) % MobaItems.MaxItems;
            if (Input.GetKeyDown(KeyCode.RightArrow))
                selectedSlot = (selectedSlot + 1) % MobaItems.MaxItems;
            if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
                OnBuy(selectedRow);
            if (Input.GetKeyDown(KeyCode.Delete) || Input.GetKeyDown(KeyCode.X))
                SellSlot(selectedSlot);

            if (msgTimer > 0f)
            {
                msgTimer -= Time.deltaTime;
                if (msgTimer <= 0f && msgText != null) msgText.text = "";
            }
            Refresh();
        }
    }

    private void Refresh()
    {
        if (heroMotor == null) heroMotor = FindObjectOfType<NetworkHeroMotor>();
        if (goldText != null)
            goldText.text = "Gold: " + (heroMotor != null ? heroMotor.Gold : 0) + " g";

        // rows
        for (int i = 0; i < MobaItems.Items.Length; i++)
        {
            if (rowBtns[i] == null) continue;
            bool canAfford = heroMotor != null && heroMotor.Gold >= MobaItems.Items[i].Cost;
            bool hasSlot = heroMotor != null && heroMotor.ItemCount < MobaItems.MaxItems;
            bool inRange = hero != null && MobaMap.IsInShopRange(hero.position);
            bool interactable = canAfford && hasSlot && inRange;
            rowBtns[i].interactable = interactable;

            var img = rowBtns[i].targetGraphic as Image;
            if (img != null)
            {
                Color c = new Color(0.06f, 0.08f, 0.14f, 0.95f);
                if (!interactable) c.a = 0.45f;
                if (i == selectedRow) c = new Color(0.16f, 0.22f, 0.34f, 0.95f);
                img.color = c;
            }
            if (rowNames[i] != null)
            {
                rowNames[i].color = interactable ? new Color(0.96f, 0.97f, 1f, 1f) : new Color(0.55f, 0.55f, 0.55f, 1f);
            }
            if (rowPrices[i] != null)
            {
                rowPrices[i].text = MobaItems.Items[i].Cost + " g";
                rowPrices[i].color = canAfford ? new Color(1f, 0.85f, 0.3f, 1f) : new Color(0.55f, 0.55f, 0.55f, 1f);
            }
            if (rowNotes[i] != null)
            {
                if (!canAfford)
                {
                    int missing = MobaItems.Items[i].Cost - (heroMotor != null ? heroMotor.Gold : 0);
                    rowNotes[i].text = "need " + missing + " g";
                }
                else
                {
                    rowNotes[i].text = "";
                }
            }
        }

        // detail column
        if (selectedRow >= 0 && selectedRow < MobaItems.Items.Length)
        {
            var it = MobaItems.Items[selectedRow];
            if (detailName != null) detailName.text = it.Name;
            if (detailBonus != null) detailBonus.text = it.BonusText;
            if (detailPrice != null) detailPrice.text = "Price: " + it.Cost + " g";
        }

        // sell button visibility
        if (sellBtn != null)
        {
            bool inInv = false;
            if (heroMotor != null)
            {
                for (int i = 0; i < heroMotor.Items.Count; i++)
                    if (heroMotor.Items[i] == MobaItems.Items[selectedRow].Name) { inInv = true; break; }
            }
            sellBtn.gameObject.SetActive(inInv);
            if (inInv && sellLabel != null)
            {
                int refund = (int)(MobaItems.Items[selectedRow].Cost * 0.7f);
                sellLabel.text = "Sell (" + refund + " g)";
            }
        }

        // slots
        for (int i = 0; i < MobaItems.MaxItems; i++)
        {
            if (slotTexts[i] == null) continue;
            string name = "empty";
            if (heroMotor != null && i < heroMotor.Items.Count)
                name = heroMotor.Items[i];
            slotTexts[i].text = name;
            if (slotImages[i] != null)
            {
                Color c = new Color(0.06f, 0.08f, 0.14f, 0.95f);
                if (i == selectedSlot) c = new Color(0.20f, 0.26f, 0.40f, 0.95f);
                slotImages[i].color = c;
            }
        }
    }

    private void OnBuy(int index)
    {
        if (heroMotor == null) heroMotor = FindObjectOfType<NetworkHeroMotor>();
        if (heroMotor == null) { ShowMsg("No hero"); return; }
        if (hero == null || !MobaMap.IsInShopRange(hero.position))
        {
            ShowMsg("too far from shop");
            return;
        }
        bool ok = heroMotor.TryBuyItem(index, out string reason);
        if (ok)
        {
            ShowMsg("Bought " + MobaItems.Items[index].Name);
        }
        else
        {
            if (reason == "Not in shop range") ShowMsg("too far from shop");
            else ShowMsg(string.IsNullOrEmpty(reason) ? "Cannot buy" : reason);
        }
    }

    private void OnSellSelected()
    {
        if (heroMotor == null) heroMotor = FindObjectOfType<NetworkHeroMotor>();
        if (heroMotor == null) return;
        if (hero == null || !MobaMap.IsInShopRange(hero.position))
        {
            ShowMsg("too far from shop");
            return;
        }
        // sell first instance of selected item
        int slot = -1;
        for (int i = 0; i < heroMotor.Items.Count; i++)
        {
            if (heroMotor.Items[i] == MobaItems.Items[selectedRow].Name) { slot = i; break; }
        }
        if (slot < 0) { ShowMsg("Not owned"); return; }
        bool ok = heroMotor.TrySellItem(slot, out string reason);
        if (ok) ShowMsg("Sold (70% refund)");
        else ShowMsg(string.IsNullOrEmpty(reason) ? "Cannot sell" : reason);
    }

    private void SellSlot(int slot)
    {
        if (heroMotor == null) heroMotor = FindObjectOfType<NetworkHeroMotor>();
        if (heroMotor == null) return;
        if (hero == null || !MobaMap.IsInShopRange(hero.position))
        {
            ShowMsg("too far from shop");
            return;
        }
        if (slot < 0 || slot >= heroMotor.Items.Count) { ShowMsg("Empty slot"); return; }
        bool ok = heroMotor.TrySellItem(slot, out string reason);
        if (ok) ShowMsg("Sold (70% refund)");
        else ShowMsg(string.IsNullOrEmpty(reason) ? "Cannot sell" : reason);
    }

    private void ShowMsg(string msg)
    {
        if (msgText == null) return;
        msgText.text = msg;
        msgTimer = 3f;
    }
}
