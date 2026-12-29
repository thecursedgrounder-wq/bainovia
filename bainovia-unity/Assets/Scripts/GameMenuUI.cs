using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Tab menu and settings window.
/// Tab opens/closes the journal. Tabs: Character, Inventory, Quests, Skills,
/// Factions, Spirits, Settings. The Settings tab shows all four windows at once
/// (Display, Audio, Gameplay, Controls). Built at runtime with legacy uGUI.
/// Gameplay is paused (timeScale 0) while the menu is open.
/// </summary>
public class GameMenuUI : MonoBehaviour
{
    public static bool IsOpen { get; private set; }

    [Header("References (resolved at runtime if empty)")]
    public BainoviaCharacterController player;
    public RuneMagicSystem runeSystem;
    public InventorySystem inventory;
    public QuestSystem questSystem;
    public SkillTreeSystem skillSystem;
    public FactionSystem factionSystem;
    public SpiritCompanionSystem spiritSystem;
    public CameraController cameraController;
    public DialogueSystem dialogueSystem;

    const int TabCharacter = 0;
    const int TabInventory = 1;
    const int TabQuests = 2;
    const int TabSkills = 3;
    const int TabFactions = 4;
    const int TabSpirits = 5;
    const int TabSettings = 6;
    static readonly string[] TabNames = { "Character", "Inventory", "Quests", "Skills", "Factions", "Spirits", "Settings" };

    static readonly Color Gold = new Color(1f, 0.86f, 0.55f, 1f);
    static readonly Color TextCol = new Color(0.90f, 0.93f, 0.97f, 1f);
    static readonly Color Dim = new Color(0.62f, 0.68f, 0.76f, 1f);
    static readonly Color Accent = new Color(0.42f, 0.70f, 1f, 1f);
    static readonly Color SectionBg = new Color(0.09f, 0.115f, 0.175f, 1f);

    Font font;
    GameObject root;
    RectTransform contentRoot;
    Text tabTitle;
    readonly List<Button> tabButtons = new List<Button>();
    int currentTab = TabCharacter;
    float savedTimeScale = 1f;

    // Settings state
    readonly List<Vector2Int> resolutions = new List<Vector2Int>();
    int resIndex;
    int qualityIndex;
    bool fullscreen;
    bool vsync;
    bool invertY;
    bool showHealthBars;
    float masterVolume = 0.8f;
    float sfxVolume = 1f;
    float ambienceVolume = 0.7f;
    float sensitivity = 100f;

    void Start()
    {
        if (player == null) player = FindObjectOfType<BainoviaCharacterController>();
        if (runeSystem == null) runeSystem = FindObjectOfType<RuneMagicSystem>();
        if (inventory == null) inventory = FindObjectOfType<InventorySystem>();
        if (questSystem == null) questSystem = FindObjectOfType<QuestSystem>();
        if (skillSystem == null) skillSystem = FindObjectOfType<SkillTreeSystem>();
        if (factionSystem == null) factionSystem = FindObjectOfType<FactionSystem>();
        if (spiritSystem == null) spiritSystem = FindObjectOfType<SpiritCompanionSystem>();
        if (cameraController == null) cameraController = FindObjectOfType<CameraController>();
        if (dialogueSystem == null) dialogueSystem = FindObjectOfType<DialogueSystem>();

        font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        BuildResolutions();
        LoadSettings();
        BuildUI();
        ApplySettings();
        root.SetActive(false);
    }

    void OnDestroy()
    {
        if (IsOpen)
        {
            IsOpen = false;
            Time.timeScale = GameScreensUI.IsBlocking ? 0f : savedTimeScale;
        }
    }

    private bool IsMobaMatch()
    {
        return Bainovia.Core.MobaMatchState.Instance != null;
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Tab))
        {
            if (IsOpen) CloseMenu();
            else if (!GameScreensUI.IsBlocking && (dialogueSystem == null || !dialogueSystem.IsDialogueActive()) && !IsMobaMatch()) OpenMenu();
        }
        else if (IsOpen && Input.GetKeyDown(KeyCode.Escape))
        {
            CloseMenu();
        }
    }

    public void OpenMenu()
    {
        if (IsOpen) return;
        IsOpen = true;
        // When opened over a full-screen menu (main menu / pause) the game
        // must stay frozen after the journal closes again.
        savedTimeScale = (Time.timeScale > 0f && !GameScreensUI.IsBlocking) ? Time.timeScale : 1f;
        Time.timeScale = 0f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        RebuildContent();
        root.SetActive(true);
        GameScreensUI.SetHudVisible(false);
    }

    /// <summary>Open the journal directly on the Settings tab (from the main / pause menu).</summary>
    public void OpenAtSettings()
    {
        currentTab = TabSettings;
        if (IsOpen) { RebuildContent(); return; }
        OpenMenu();
    }

    public void CloseMenu()
    {
        if (!IsOpen) return;
        IsOpen = false;
        root.SetActive(false);
        Time.timeScale = GameScreensUI.IsBlocking ? 0f : savedTimeScale;
        SaveSettings();
        if (GameScreensUI.IsBlocking) GameScreensUI.NotifyJournalClosed();
        else GameScreensUI.SetHudVisible(true);
    }

    // ---------------------------------------------------------------- visual helpers

    RectTransform MakeRect(Transform parent, string name, float x, float y, float w, float h)
    {
        var go = new GameObject(name, typeof(RectTransform));
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = new Vector2(x, -y);
        rt.sizeDelta = new Vector2(w, h);
        return rt;
    }

    void Stretch(RectTransform rt, float left, float right, float top, float bottom)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.offsetMin = new Vector2(left, bottom);
        rt.offsetMax = new Vector2(-right, -top);
    }

    Image MakeImage(Transform parent, string name, Color color, float x, float y, float w, float h)
    {
        var rt = MakeRect(parent, name, x, y, w, h);
        var img = rt.gameObject.AddComponent<Image>();
        img.color = color;
        return img;
    }

    Text MakeText(Transform parent, string name, string text, int size, Color color, float x, float y, float w, float h, TextAnchor anchor = TextAnchor.UpperLeft, FontStyle style = FontStyle.Normal)
    {
        var rt = MakeRect(parent, name, x, y, w, h);
        var t = rt.gameObject.AddComponent<Text>();
        t.font = font;
        t.text = text;
        t.fontSize = size;
        t.color = color;
        t.alignment = anchor;
        t.fontStyle = style;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.supportRichText = false;
        t.raycastTarget = false;
        return t;
    }

    Button MakeButton(Transform parent, string name, string label, float x, float y, float w, float h, UnityEngine.Events.UnityAction onClick, int fontSize = 16)
    {
        var img = MakeImage(parent, name, new Color(0.13f, 0.18f, 0.28f, 1f), x, y, w, h);
        var btn = img.gameObject.AddComponent<Button>();
        btn.targetGraphic = img;
        var cb = btn.colors;
        cb.normalColor = Color.white;
        cb.highlightedColor = new Color(1.35f, 1.4f, 1.5f, 1f);
        cb.pressedColor = new Color(0.7f, 0.9f, 1.2f, 1f);
        cb.disabledColor = new Color(0.4f, 0.42f, 0.48f, 0.6f);
        cb.colorMultiplier = 1f;
        btn.colors = cb;
        btn.navigation = new Navigation { mode = Navigation.Mode.None };
        btn.onClick.AddListener(() => AudioManager.Play("ui_click"));
        var hover = img.gameObject.AddComponent<UnityEngine.EventSystems.EventTrigger>();
        var enter = new UnityEngine.EventSystems.EventTrigger.Entry { eventID = UnityEngine.EventSystems.EventTriggerType.PointerEnter };
        enter.callback.AddListener(_ => AudioManager.Play("ui_hover"));
        hover.triggers.Add(enter);
        if (onClick != null) btn.onClick.AddListener(onClick);
        var t = MakeText(img.transform, "Label", label, fontSize, TextCol, 0, 0, w, h, TextAnchor.MiddleCenter);
        Stretch((RectTransform)t.transform, 6, 6, 0, 0);
        return btn;
    }

    Slider MakeSlider(Transform parent, string name, float x, float y, float w, float h, float min, float max, float value, UnityEngine.Events.UnityAction<float> onChange)
    {
        var rootRt = MakeRect(parent, name, x, y, w, h);
        var slider = rootRt.gameObject.AddComponent<Slider>();

        var bg = MakeImage(rootRt, "Background", new Color(0.04f, 0.055f, 0.09f, 1f), 0, 0, w, h);
        Stretch((RectTransform)bg.transform, 0, 0, 0, 0);

        var fillArea = new GameObject("Fill Area", typeof(RectTransform));
        var fa = (RectTransform)fillArea.transform;
        fa.SetParent(rootRt, false);
        fa.anchorMin = new Vector2(0f, 0.3f);
        fa.anchorMax = new Vector2(1f, 0.7f);
        fa.offsetMin = new Vector2(4f, 0f);
        fa.offsetMax = new Vector2(-4f, 0f);

        var fill = new GameObject("Fill", typeof(RectTransform), typeof(Image));
        var fr = (RectTransform)fill.transform;
        fr.SetParent(fa, false);
        fr.anchorMin = Vector2.zero;
        fr.anchorMax = Vector2.one;
        fr.offsetMin = Vector2.zero;
        fr.offsetMax = Vector2.zero;
        var fillImg = fill.GetComponent<Image>();
        fillImg.color = Accent;

        var handleArea = new GameObject("Handle Slide Area", typeof(RectTransform));
        var ha = (RectTransform)handleArea.transform;
        ha.SetParent(rootRt, false);
        ha.anchorMin = Vector2.zero;
        ha.anchorMax = Vector2.one;
        ha.offsetMin = new Vector2(8f, 0f);
        ha.offsetMax = new Vector2(-8f, 0f);

        var handle = new GameObject("Handle", typeof(RectTransform), typeof(Image));
        var hr = (RectTransform)handle.transform;
        hr.SetParent(ha, false);
        hr.anchorMin = new Vector2(0f, 0f);
        hr.anchorMax = new Vector2(0f, 1f);
        hr.sizeDelta = new Vector2(16f, 0f);
        var handleImg = handle.GetComponent<Image>();
        handleImg.color = new Color(0.85f, 0.9f, 1f, 1f);

        slider.fillRect = fr;
        slider.handleRect = hr;
        slider.targetGraphic = handleImg;
        slider.direction = Slider.Direction.LeftToRight;
        slider.minValue = min;
        slider.maxValue = max;
        slider.wholeNumbers = false;
        slider.value = value;
        if (onChange != null) slider.onValueChanged.AddListener(onChange);
        return slider;
    }

    // ---------------------------------------------------------------- main window

    void BuildUI()
    {
        var rootRt = (RectTransform)new GameObject("TabMenuRoot", typeof(RectTransform)).transform;
        rootRt.SetParent(transform, false);
        Stretch(rootRt, 0, 0, 0, 0);
        root = rootRt.gameObject;

        var dim = MakeImage(rootRt, "Dim", new Color(0.02f, 0.03f, 0.05f, 0.78f), 0, 0, 0, 0);
        Stretch((RectTransform)dim.transform, 0, 0, 0, 0);

        var win = MakeImage(rootRt, "Window", new Color(0.05f, 0.065f, 0.11f, 0.98f), 0, 0, 1500, 860);
        var wrt = (RectTransform)win.transform;
        wrt.anchorMin = wrt.anchorMax = new Vector2(0.5f, 0.5f);
        wrt.pivot = new Vector2(0.5f, 0.5f);
        wrt.anchoredPosition = Vector2.zero;
        wrt.sizeDelta = new Vector2(1500, 860);

        // header
        MakeImage(wrt, "HeaderBar", new Color(0.08f, 0.105f, 0.165f, 1f), 0, 0, 1500, 62);
        tabTitle = MakeText(wrt, "Title", "BAINOVIA  —  JOURNAL", 24, Gold, 28, 14, 700, 34, TextAnchor.MiddleLeft, FontStyle.Bold);
        MakeText(wrt, "CloseHint", "TAB / ESC to close", 14, Dim, 1120, 20, 350, 24, TextAnchor.MiddleRight);

        // left tab column
        MakeImage(wrt, "TabColumnBg", new Color(0.065f, 0.085f, 0.14f, 1f), 0, 62, 260, 798);
        for (int i = 0; i < TabNames.Length; i++)
        {
            int idx = i;
            var b = MakeButton(wrt, "Tab_" + TabNames[i], TabNames[i], 16, 86 + i * 62, 228, 50,
                () => SelectTab(idx), 18);
            var rt = (RectTransform)b.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(16, -(86 + i * 62));
            tabButtons.Add(b);
        }
        contentRoot = MakeRect(wrt, "Content", 280, 78, 1200, 760);
        root.SetActive(false);
    }

    void SelectTab(int idx)
    {
        currentTab = idx;
        RebuildContent();
    }

    void RebuildContent()
    {
        for (int i = 0; i < tabButtons.Count; i++)
        {
            var img = tabButtons[i].targetGraphic as Image;
            if (img != null)
                img.color = i == currentTab ? new Color(0.16f, 0.30f, 0.48f, 1f) : new Color(0.13f, 0.18f, 0.28f, 1f);
        }
        tabTitle.text = "BAINOVIA  —  " + TabNames[currentTab].ToUpperInvariant();

        for (int i = contentRoot.childCount - 1; i >= 0; i--)
            Destroy(contentRoot.GetChild(i).gameObject);

        switch (currentTab)
        {
            case TabCharacter: BuildCharacterTab(); break;
            case TabInventory: BuildInventoryTab(); break;
            case TabQuests: BuildQuestsTab(); break;
            case TabSkills: BuildSkillsTab(); break;
            case TabFactions: BuildFactionsTab(); break;
            case TabSpirits: BuildSpiritsTab(); break;
            case TabSettings: BuildSettingsTab(); break;
        }
    }

    RectTransform MakeWindow(string title, float x, float y, float w, float h)
    {
        var bg = MakeImage(contentRoot, title + "Window", SectionBg, x, y, w, h);
        MakeText(bg.transform, "Title", title, 15, Gold, 16, 10, w - 32, 22, TextAnchor.MiddleLeft, FontStyle.Bold);
        MakeImage(bg.transform, "TitleRule", new Color(0.20f, 0.26f, 0.38f, 1f), 16, 36, w - 32, 1);
        return (RectTransform)bg.transform;
    }

    // ---------------------------------------------------------------- tabs

    void BuildCharacterTab()
    {
        var left = MakeWindow("STATUS", 0, 0, 580, 760);
        var right = MakeWindow("RUNE MAGIC", 600, 0, 600, 760);

        if (player == null)
        {
            MakeText(left, "NoPlayer", "Player not found.", 16, Dim, 18, 56, 540, 24);
            return;
        }

        string[] rows =
        {
            "Name: Kaelar \"Storm-Breaker\" Vane",
            "Form: " + (player.IsTransformed() ? "Werebear" : "Human"),
            "Health: " + player.GetCurrentHealth() + " / " + player.GetMaxHealthValue(),
            "Spirit Shield: " + player.GetCurrentShield() + " / " + player.GetMaxShieldValue(),
            "Spirit Essence: " + player.GetSpiritEssenceValue() + " / " + player.maxSpiritEssence,
            "Rage: " + Mathf.RoundToInt(player.GetRageMeterPercent() * 100f) + "%",
            "Berserk: " + (player.IsBerserk() ? "Active" : "Ready"),
            "Light Attack: " + player.lightAttackDamage + "   Heavy Attack: " + player.heavyAttackDamage,
            "Move Speed: walk " + player.walkSpeed.ToString("0.0") + " / run " + player.runSpeed.ToString("0.0"),
            "Rune Cooldown: " + (runeSystem != null ? runeSystem.runeCooldown.ToString("0") : "-") + "s   Spirit Cooldown: " + (runeSystem != null ? runeSystem.spiritCooldown.ToString("0") : "-") + "s",
            "Berserk Duration: " + player.berserkDuration.ToString("0") + "s   Transformation Cooldown: " + player.transformationCooldown.ToString("0") + "s"
        };
        for (int i = 0; i < rows.Length; i++)
            MakeText(left, "Stat" + i, rows[i], 17, i < 2 ? TextCol : (i == 0 ? Gold : TextCol), 20, 54 + i * 40, 540, 30, TextAnchor.MiddleLeft);

        float y = 54f;
        if (runeSystem != null)
        {
            foreach (var rune in runeSystem.GetAvailableRunes())
            {
                string name = rune.ToString();
                float cd = runeSystem.GetRuneCooldown(rune);
                string line = name + "\nCost " + runeSystem.GetSpiritCost(rune) + "   Damage " + runeSystem.GetDamage(rune).ToString("0") +
                              "   Range " + runeSystem.GetRange(rune).ToString("0") + "m   Cooldown " + runeSystem.GetRuneCooldownMax(rune).ToString("0") + "s" +
                              (cd > 0 ? "   (on cooldown " + cd.ToString("0.0") + "s)" : "   Ready");
                MakeText(right, "Rune_" + name, line, 16, TextCol, 20, y, 560, 60);
                MakeImage(right, "RuneSep_" + name, new Color(0.18f, 0.22f, 0.32f, 1f), 20, y + 66, 560, 1);
                y += 86f;
            }
            MakeText(right, "RuneHint", "Keys: Q Storm  W Frost  E Wind  R Spirit  F Blood  D Forbidden  (hold ` to target-cast)", 13, Dim, 20, y + 8, 560, 40);
        }
        else
        {
            MakeText(right, "NoRunes", "No rune system found.", 16, Dim, 20, 54, 560, 24);
        }
    }

    void BuildInventoryTab()
    {
        var left = MakeWindow("PACK", 0, 0, 760, 760);
        var right = MakeWindow("EQUIPMENT & GOLD", 780, 0, 420, 760);

        if (inventory == null)
        {
            MakeText(left, "NoInv", "Inventory not found.", 16, Dim, 18, 56, 700, 24);
            return;
        }

        MakeText(left, "SlotInfo", "Slots: " + inventory.GetInventoryCount() + " / " + inventory.maxSlots, 15, Dim, 20, 50, 700, 22, TextAnchor.MiddleLeft);

        float y = 82f;
        if (inventory.inventory.Count == 0)
        {
            MakeText(left, "Empty", "Your pack is empty. Pick up items in the world.", 16, Dim, 20, y, 700, 24);
        }
        else
        {
            foreach (var item in inventory.inventory)
            {
                if (item == null) continue;
                string line = item.itemName + "  x" + item.currentStack + (item.isEquipped ? "  [equipped]" : "");
                MakeText(left, "ItemName_" + item.itemId, line, 17, item.isEquipped ? Gold : TextCol, 20, y, 720, 24, TextAnchor.MiddleLeft);
                string sub = item.type + (string.IsNullOrEmpty(item.description) ? "" : "  —  " + item.description) + "  (value " + item.value + ")";
                MakeText(left, "ItemDesc_" + item.itemId, sub, 13, Dim, 20, y + 23, 720, 20, TextAnchor.MiddleLeft);
                y += 54f;
                if (y > 720f) break;
            }
        }

        MakeText(right, "GoldLine", "Gold: " + inventory.GetGold(), 20, Gold, 20, 54, 380, 28, TextAnchor.MiddleLeft);
        MakeText(right, "EquipTitle", "Equipped", 15, Accent, 20, 104, 380, 22, TextAnchor.MiddleLeft);
        string[] slots =
        {
            "Primary Weapon: " + (inventory.primaryWeapon != null ? inventory.primaryWeapon.itemName : "—"),
            "Secondary Weapon: " + (inventory.secondaryWeapon != null ? inventory.secondaryWeapon.itemName : "—"),
            "Armor: " + (inventory.armor != null ? inventory.armor.itemName : "—"),
            "Accessory 1: " + (inventory.accessory1 != null ? inventory.accessory1.itemName : "—"),
            "Accessory 2: " + (inventory.accessory2 != null ? inventory.accessory2.itemName : "—")
        };
        for (int i = 0; i < slots.Length; i++)
            MakeText(right, "Slot" + i, slots[i], 16, TextCol, 20, 136 + i * 34, 380, 26, TextAnchor.MiddleLeft);
        MakeText(right, "InvHint", "Equip, use, and craft through item interactions in the world.", 13, Dim, 20, 330, 380, 60);
    }

    void BuildQuestsTab()
    {
        if (questSystem == null)
        {
            var w = MakeWindow("QUESTS", 0, 0, 1200, 760);
            MakeText(w, "NoQuests", "Quest system not found.", 16, Dim, 20, 54, 1160, 24);
            return;
        }

        var active = MakeWindow("ACTIVE QUESTS", 0, 0, 590, 760);
        var more = MakeWindow("AVAILABLE & COMPLETED", 610, 0, 590, 760);

        float y = 54f;
        var activeQuests = questSystem.GetActiveQuests();
        if (activeQuests.Count == 0)
            MakeText(active, "NoneActive", "No active quests. Talk to the Rune Scholar near camp.", 15, Dim, 20, y, 550, 40);
        foreach (var q in activeQuests)
        {
            MakeText(active, "QName_" + q.questId, (q.isMainQuest ? "[Main] " : "[Side] ") + q.questName, 18, Gold, 20, y, 550, 26, TextAnchor.MiddleLeft);
            MakeText(active, "QDesc_" + q.questId, q.description, 14, TextCol, 20, y + 28, 550, 40);
            string obj = "";
            if (q.objectives != null)
                foreach (var o in q.objectives)
                    obj += "• " + o.description + "  (" + o.currentCount + " / " + o.targetCount + ")\n";
            MakeText(active, "QObj_" + q.questId, obj.TrimEnd(), 14, new Color(0.8f, 0.92f, 1f, 1f), 20, y + 72, 550, 44);
            y += 130f;
            if (y > 690f) break;
        }

        float y2 = 54f;
        MakeText(more, "AvailableTitle", "Available", 15, Accent, 20, y2, 550, 22, TextAnchor.MiddleLeft);
        y2 += 28f;
        var avail = questSystem.GetAvailableQuests();
        int shown = 0;
        foreach (var q in avail)
        {
            string state = q.isActive ? "(active)" : q.isCompleted ? "(completed)" : "";
            string line = (q.isMainQuest ? "[Main] " : "[Side] ") + q.questName + " " + state;
            MakeText(more, "Avail_" + q.questId, line, 16, q.isCompleted ? Dim : TextCol, 20, y2, 550, 24, TextAnchor.MiddleLeft);
            y2 += 28f;
            shown++;
        }
        if (shown == 0) { MakeText(more, "NoAvail", "None at your reputation level.", 14, Dim, 20, y2, 550, 22); y2 += 28f; }

        y2 += 16f;
        MakeText(more, "CompletedTitle", "Completed", 15, Accent, 20, y2, 550, 22, TextAnchor.MiddleLeft);
        y2 += 28f;
        var done = questSystem.GetCompletedQuests();
        if (done.Count == 0)
            MakeText(more, "NoDone", "No completed quests yet.", 14, Dim, 20, y2, 550, 22);
        foreach (var q in done)
        {
            MakeText(more, "Done_" + q.questId, q.questName, 16, Dim, 20, y2, 550, 24, TextAnchor.MiddleLeft);
            y2 += 28f;
            if (y2 > 700f) break;
        }
    }

    int PointsFor(SkillTreeSystem.Skill s, int level)
    {
        if (s == null || s.skillPointsPerLevel == null || s.skillPointsPerLevel.Length == 0) return 1;
        int idx = Mathf.Clamp(level - 1, 0, s.skillPointsPerLevel.Length - 1);
        return s.skillPointsPerLevel[idx];
    }

    void BuildSkillsTab()
    {
        if (skillSystem == null)
        {
            var w = MakeWindow("SKILLS", 0, 0, 1200, 760);
            MakeText(w, "NoSkills", "Skill system not found.", 16, Dim, 20, 54, 1160, 24);
            return;
        }

        MakeText(contentRoot, "SkillPoints", "Available Skill Points: " + skillSystem.GetAvailableSkillPoints() + "     (total earned: " + skillSystem.GetTotalSkillPoints() + ")", 18, Gold, 0, -4, 1200, 30, TextAnchor.MiddleLeft);

        float colW = 390f;
        for (int b = 0; b < 3; b++)
        {
            var branch = (SkillTreeSystem.SkillBranch)b;
            var panel = MakeWindow(branch + " Branch", b * (colW + 15f), 34, colW, 720);
            float y = 48f;
            var skills = skillSystem.GetSkillsByBranch(branch);
            if (skills.Count == 0)
            {
                MakeText(panel, "Empty_" + branch, "No skills in this branch yet.", 14, Dim, 16, y, colW - 32, 22);
            }
            foreach (var s in skills)
            {
                if (s == null) continue;
                string status = !s.isUnlocked
                    ? (s.skillPointsToUnlock <= skillSystem.GetAvailableSkillPoints() ? "Unlock (" + s.skillPointsToUnlock + " pt)" : "Needs " + s.skillPointsToUnlock + " pt")
                    : s.currentLevel >= s.maxLevel
                        ? "Level " + s.currentLevel + " / " + s.maxLevel + " (max)"
                        : "Level " + s.currentLevel + " / " + s.maxLevel + " — Upgrade (" + PointsFor(s, s.currentLevel) + " pt)";
                MakeText(panel, "SkillName_" + s.skillId, s.skillName, 17, s.isUnlocked ? Gold : TextCol, 16, y, colW - 32, 24, TextAnchor.MiddleLeft);
                MakeText(panel, "SkillDesc_" + s.skillId, s.description, 13, Dim, 16, y + 25, colW - 32, 40);
                var btn = MakeButton(panel, "SkillBtn_" + s.skillId, status, 16, y + 68, colW - 32, 32, () =>
                {
                    if (!s.isUnlocked) skillSystem.UnlockSkill(s.skillId);
                    else skillSystem.UpgradeSkill(s.skillId);
                    RebuildContent();
                }, 14);
                bool canAct = !s.isUnlocked
                    ? s.skillPointsToUnlock <= skillSystem.GetAvailableSkillPoints()
                    : (s.currentLevel < s.maxLevel && PointsFor(s, s.currentLevel) <= skillSystem.GetAvailableSkillPoints());
                btn.interactable = canAct;
                y += 110f;
                if (y > 660f) break;
            }
        }
    }

    void BuildFactionsTab()
    {
        var win = MakeWindow("FACTIONS & REPUTATION", 0, 0, 1200, 760);
        if (factionSystem == null)
        {
            MakeText(win, "NoFaction", "Faction system not found.", 16, Dim, 20, 54, 1160, 24);
            return;
        }
        float y = 56f;
        var factions = factionSystem.GetAllFactions();
        if (factions == null || factions.Count == 0)
            MakeText(win, "NoFactions", "No factions registered.", 15, Dim, 20, y, 1160, 24);
        else
            foreach (var f in factions)
            {
                if (f == null) continue;
                int rep = factionSystem.GetReputation(f.factionId);
                string level = factionSystem.GetReputationLevel(f.factionId);
                MakeText(win, "FactionName_" + f.factionId, f.factionName, 19, Gold, 20, y, 360, 26, TextAnchor.MiddleLeft);
                MakeText(win, "FactionRep_" + f.factionId, "Reputation " + rep + " / " + f.maxReputation + "  (" + level + ")", 16, TextCol, 390, y, 420, 26, TextAnchor.MiddleLeft);
                var barBg = MakeImage(win, "FactionBarBg_" + f.factionId, new Color(0.04f, 0.055f, 0.09f, 1f), 830, y + 7, 320, 14);
                float pct = Mathf.Clamp01(factionSystem.GetReputationPercent(f.factionId));
                MakeImage(barBg.transform, "Fill", pct >= 0 ? new Color(0.35f, 0.7f, 1f, 1f) : new Color(0.9f, 0.3f, 0.3f, 1f), 0, 0, 320 * pct, 14);
                MakeImage(win, "FactionSep_" + f.factionId, new Color(0.18f, 0.22f, 0.32f, 1f), 20, y + 38, 1160, 1);
                y += 54f;
            }
    }

    void BuildSpiritsTab()
    {
        var win = MakeWindow("SPIRIT COMPANIONS", 0, 0, 1200, 760);
        if (spiritSystem == null)
        {
            MakeText(win, "NoSpirit", "Spirit system not found.", 16, Dim, 20, 54, 1160, 24);
            return;
        }
        MakeText(win, "SpiritCount", "Collected: " + spiritSystem.GetCollectedCount() + "     Max active: " + spiritSystem.maxActiveSpirits, 15, Dim, 20, 48, 1160, 22, TextAnchor.MiddleLeft);
        float y = 80f;
        if (spiritSystem.collectedSpirits.Count == 0)
            MakeText(win, "NoSpirits", "You have no spirit companions yet.", 16, Dim, 20, y, 1160, 24);
        foreach (var s in spiritSystem.collectedSpirits)
        {
            if (s == null) continue;
            MakeText(win, "SpiritName_" + s.spiritId, (s.isActive ? "[active] " : "") + s.spiritName, 19, Gold, 20, y, 500, 26, TextAnchor.MiddleLeft);
            string ability = s.ability != null
                ? s.ability.abilityName + " (power " + s.ability.power.ToString("0") + ", cooldown " + s.ability.cooldown.ToString("0") + "s, duration " + s.ability.duration.ToString("0") + "s)"
                : "No ability";
            MakeText(win, "SpiritAbility_" + s.spiritId, ability, 15, TextCol, 540, y, 640, 24, TextAnchor.MiddleLeft);
            MakeText(win, "SpiritDesc_" + s.spiritId, s.description + "   Relationship " + s.relationshipLevel + " / " + s.maxRelationshipLevel, 13, Dim, 20, y + 28, 1160, 22, TextAnchor.MiddleLeft);
            MakeImage(win, "SpiritSep_" + s.spiritId, new Color(0.18f, 0.22f, 0.32f, 1f), 20, y + 58, 1160, 1);
            y += 76f;
        }
        MakeText(win, "SpiritHint", "Summon spirits with 1-3, use a spirit ability with Z.", 13, Dim, 20, y + 12, 1160, 22, TextAnchor.MiddleLeft);
    }

    // ---------------------------------------------------------------- settings (all windows)

    void BuildSettingsTab()
    {
        // Four visible windows at once: Display, Audio, Gameplay, Controls.
        var display = MakeWindow("DISPLAY", 0, 0, 590, 340);
        var audio = MakeWindow("AUDIO", 0, 356, 590, 404);
        var gameplay = MakeWindow("GAMEPLAY", 610, 0, 590, 430);
        var controls = MakeWindow("CONTROLS", 610, 446, 590, 314);

        // --- Display
        float x1 = 20f, x2 = 240f;
        float y = 56f;

        MakeText(display, "ResLabel", "Resolution", 16, TextCol, x1, y + 6, 170, 26, TextAnchor.MiddleLeft);
        MakeButton(display, "ResPrev", "<", x2, y, 40, 36, () => { resIndex = (resIndex + resolutions.Count - 1) % resolutions.Count; ApplyDisplay(); RebuildContent(); }, 18);
        MakeText(display, "ResValue", ResText(), 16, Gold, x2 + 46, y + 6, 220, 26, TextAnchor.MiddleCenter);
        MakeButton(display, "ResNext", ">", x2 + 272, y, 40, 36, () => { resIndex = (resIndex + 1) % resolutions.Count; ApplyDisplay(); RebuildContent(); }, 18);

        y += 54f;
        MakeText(display, "FullLabel", "Fullscreen", 16, TextCol, x1, y + 6, 200, 26, TextAnchor.MiddleLeft);
        MakeButton(display, "FullBtn", fullscreen ? "On" : "Off", x2, y, 120, 36, () => { fullscreen = !fullscreen; ApplyDisplay(); RebuildContent(); }, 16);

        y += 54f;
        MakeText(display, "VsyncLabel", "V-Sync", 16, TextCol, x1, y + 6, 200, 26, TextAnchor.MiddleLeft);
        MakeButton(display, "VsyncBtn", vsync ? "On" : "Off", x2, y, 120, 36, () => { vsync = !vsync; ApplyDisplay(); RebuildContent(); }, 16);

        y += 54f;
        MakeText(display, "QualLabel", "Quality", 16, TextCol, x1, y + 6, 170, 26, TextAnchor.MiddleLeft);
        MakeButton(display, "QualPrev", "<", x2, y, 40, 36, () => { qualityIndex = (qualityIndex + QualitySettings.names.Length - 1) % QualitySettings.names.Length; ApplyDisplay(); RebuildContent(); }, 18);
        MakeText(display, "QualValue", QualText(), 16, Gold, x2 + 46, y + 6, 220, 26, TextAnchor.MiddleCenter);
        MakeButton(display, "QualNext", ">", x2 + 272, y, 40, 36, () => { qualityIndex = (qualityIndex + 1) % QualitySettings.names.Length; ApplyDisplay(); RebuildContent(); }, 18);

        y += 66f;
        MakeButton(display, "DefaultsBtn", "Restore Default Settings", x1, y, 300, 36, RestoreDefaults, 15);

        // --- Audio
        y = 52f;
        MakeText(audio, "MasterLabel", "Master Volume", 16, TextCol, x1, y, 200, 26, TextAnchor.MiddleLeft);
        var masterVal = MakeText(audio, "MasterValue", Mathf.RoundToInt(masterVolume * 100f) + "%", 16, Gold, 470, y, 100, 26, TextAnchor.MiddleRight);
        MakeSlider(audio, "MasterSlider", 20, y + 32, 550, 24, 0f, 1f, masterVolume, v => { masterVolume = v; masterVal.text = Mathf.RoundToInt(v * 100f) + "%"; ApplyAudio(); });

        y += 82f;
        MakeText(audio, "SfxLabel", "Effects Volume", 16, TextCol, x1, y, 200, 26, TextAnchor.MiddleLeft);
        var sfxVal = MakeText(audio, "SfxValue", Mathf.RoundToInt(sfxVolume * 100f) + "%", 16, Gold, 470, y, 100, 26, TextAnchor.MiddleRight);
        MakeSlider(audio, "SfxSlider", 20, y + 32, 550, 24, 0f, 1f, sfxVolume, v => { sfxVolume = v; sfxVal.text = Mathf.RoundToInt(v * 100f) + "%"; ApplyAudio(); });

        y += 82f;
        MakeText(audio, "AmbLabel", "Ambience Volume", 16, TextCol, x1, y, 200, 26, TextAnchor.MiddleLeft);
        var ambVal = MakeText(audio, "AmbValue", Mathf.RoundToInt(ambienceVolume * 100f) + "%", 16, Gold, 470, y, 100, 26, TextAnchor.MiddleRight);
        MakeSlider(audio, "AmbSlider", 20, y + 32, 550, 24, 0f, 1f, ambienceVolume, v => { ambienceVolume = v; ambVal.text = Mathf.RoundToInt(v * 100f) + "%"; ApplyAudio(); });

        y += 86f;
        MakeText(audio, "AudioHint", "Volume changes apply immediately and are saved when you close the menu. Ambience drops while a menu is open.", 13, Dim, x1, y, 550, 44);

        // --- Gameplay
        y = 56f;
        MakeText(gameplay, "SensLabel", "Camera Sensitivity", 16, TextCol, x1, y, 240, 26, TextAnchor.MiddleLeft);
        var sensVal = MakeText(gameplay, "SensValue", Mathf.RoundToInt(sensitivity) + "", 16, Gold, 470, y, 100, 26, TextAnchor.MiddleRight);
        MakeSlider(gameplay, "SensSlider", 20, y + 34, 550, 24, 10f, 200f, sensitivity, v => { sensitivity = v; sensVal.text = Mathf.RoundToInt(v) + ""; ApplyGameplay(); });

        y += 92f;
        MakeText(gameplay, "InvertLabel", "Invert Camera Y", 16, TextCol, x1, y + 6, 240, 26, TextAnchor.MiddleLeft);
        MakeButton(gameplay, "InvertBtn", invertY ? "On" : "Off", x2, y, 120, 36, () => { invertY = !invertY; ApplyGameplay(); RebuildContent(); }, 16);

        y += 54f;
        MakeText(gameplay, "BarsLabel", "Enemy Health Bars", 16, TextCol, x1, y + 6, 240, 26, TextAnchor.MiddleLeft);
        MakeButton(gameplay, "BarsBtn", showHealthBars ? "On" : "Off", x2, y, 120, 36, () => { showHealthBars = !showHealthBars; ApplyGameplay(); RebuildContent(); }, 16);

        y += 54f;
        MakeText(gameplay, "GameHint", "Changes apply immediately. Sensitivity scales Alt + right-drag camera orbit.", 13, Dim, x1, y + 6, 550, 40);

        // --- Controls (read-only reference)
        var lines = new List<string>
        {
            "Right Mouse  —  Move / attack-move / heavy attack",
            "Left Mouse  —  Attack target under cursor",
            "Q W E R F D  —  Storm, Frost, Wind, Spirit, Blood, Forbidden runes",
            "Hold `  —  Target-only cast    1-3 / Z  —  Spirit summon / ability",
            "Space  —  Hold to lock camera on hero    Home  —  Recenter camera",
            "Alt + Drag  —  Orbit camera    Left Shift  —  Dodge    T  —  Interact",
        };
        // Developer shortcuts: the keys work in every build, but the line is
        // listed only in a development build (editor play / Development player).
        if (Debug.isDebugBuild)
            lines.Add("F5  —  Dev: save slot    F9  —  Dev: load slot");
        lines.Add("TAB  —  Open / close this journal    ESC  —  Close menu");
        for (int i = 0; i < lines.Count; i++)
            MakeText(controls, "Ctrl" + i, lines[i], 14, TextCol, 20, 52 + i * 30, 550, 24, TextAnchor.MiddleLeft);
    }

    // ---------------------------------------------------------------- settings apply / persist

    void BuildResolutions()
    {
        resolutions.Clear();
        var seen = new HashSet<string>();
        foreach (var r in Screen.resolutions)
        {
            if (r.width < 1024 || r.height < 576) continue;
            string key = r.width + "x" + r.height;
            if (seen.Add(key)) resolutions.Add(new Vector2Int(r.width, r.height));
        }
        if (resolutions.Count == 0)
        {
            resolutions.Add(new Vector2Int(1280, 720));
            resolutions.Add(new Vector2Int(1600, 900));
            resolutions.Add(new Vector2Int(1920, 1080));
            resolutions.Add(new Vector2Int(2560, 1440));
        }
        resolutions.Sort((a, b) => a.x != b.x ? a.x.CompareTo(b.x) : a.y.CompareTo(b.y));
    }

    string ResText()
    {
        if (resolutions.Count == 0) return "—";
        var r = resolutions[Mathf.Clamp(resIndex, 0, resolutions.Count - 1)];
        return r.x + " x " + r.y;
    }

    string QualText()
    {
        var names = QualitySettings.names;
        if (names == null || names.Length == 0) return "—";
        return names[Mathf.Clamp(qualityIndex, 0, names.Length - 1)];
    }

    void LoadSettings()
    {
        masterVolume = PlayerPrefs.GetFloat("bn.master", 0.8f);
        sfxVolume = PlayerPrefs.GetFloat("bn.sfx", 1f);
        ambienceVolume = PlayerPrefs.GetFloat("bn.amb", 0.7f);
        sensitivity = PlayerPrefs.GetFloat("bn.sens", 100f);
        invertY = PlayerPrefs.GetInt("bn.inverty", 0) == 1;
        showHealthBars = PlayerPrefs.GetInt("bn.bars", 1) == 1;
        fullscreen = PlayerPrefs.GetInt("bn.fullscreen", Screen.fullScreen ? 1 : 0) == 1;
        vsync = PlayerPrefs.GetInt("bn.vsync", QualitySettings.vSyncCount > 0 ? 1 : 0) == 1;
        qualityIndex = Mathf.Clamp(PlayerPrefs.GetInt("bn.quality", QualitySettings.GetQualityLevel()), 0, Mathf.Max(0, QualitySettings.names.Length - 1));

        resIndex = resolutions.Count - 1;
        int savedW = PlayerPrefs.GetInt("bn.resw", 0);
        int savedH = PlayerPrefs.GetInt("bn.resh", 0);
        if (savedW > 0 && savedH > 0)
        {
            for (int i = 0; i < resolutions.Count; i++)
                if (resolutions[i].x == savedW && resolutions[i].y == savedH) { resIndex = i; break; }
        }
        else
        {
            for (int j = 0; j < resolutions.Count; j++)
                if (resolutions[j].x == Screen.width && resolutions[j].y == Screen.height) { resIndex = j; break; }
        }
    }

    void SaveSettings()
    {
        PlayerPrefs.SetFloat("bn.master", masterVolume);
        PlayerPrefs.SetFloat("bn.sfx", sfxVolume);
        PlayerPrefs.SetFloat("bn.amb", ambienceVolume);
        PlayerPrefs.SetFloat("bn.sens", sensitivity);
        PlayerPrefs.SetInt("bn.inverty", invertY ? 1 : 0);
        PlayerPrefs.SetInt("bn.bars", showHealthBars ? 1 : 0);
        PlayerPrefs.SetInt("bn.fullscreen", fullscreen ? 1 : 0);
        PlayerPrefs.SetInt("bn.vsync", vsync ? 1 : 0);
        PlayerPrefs.SetInt("bn.quality", qualityIndex);
        if (resolutions.Count > 0)
        {
            var r = resolutions[Mathf.Clamp(resIndex, 0, resolutions.Count - 1)];
            PlayerPrefs.SetInt("bn.resw", r.x);
            PlayerPrefs.SetInt("bn.resh", r.y);
        }
        PlayerPrefs.Save();
    }

    void ApplySettings()
    {
        ApplyDisplay(true);
        ApplyAudio();
        ApplyGameplay();
    }

    void ApplyDisplay(bool applyResolution = true)
    {
        if (applyResolution && resolutions.Count > 0 && !Application.isEditor)
        {
            var r = resolutions[Mathf.Clamp(resIndex, 0, resolutions.Count - 1)];
            Screen.SetResolution(r.x, r.y, fullscreen);
        }
        Screen.fullScreen = fullscreen;
        if (QualitySettings.names.Length > 0)
            QualitySettings.SetQualityLevel(Mathf.Clamp(qualityIndex, 0, QualitySettings.names.Length - 1), true);
        QualitySettings.vSyncCount = vsync ? 1 : 0;
    }

    void ApplyAudio()
    {
        // Master / SFX / Ambience buses live in AudioManager; it also sets
        // AudioListener.volume (master) and ducks ambience in menus.
        AudioManager.SetVolumes(masterVolume, sfxVolume, ambienceVolume);
        AudioListener.volume = Mathf.Clamp01(masterVolume);
    }

    void ApplyGameplay()
    {
        if (cameraController != null)
        {
            cameraController.SetSensitivity(sensitivity);
            cameraController.invertY = invertY;
        }
        foreach (var bar in FindObjectsByType<EnemyHealthBar>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            bar.enabled = showHealthBars;
    }

    void RestoreDefaults()
    {
        masterVolume = 0.8f;
        sfxVolume = 1f;
        ambienceVolume = 0.7f;
        sensitivity = 100f;
        invertY = false;
        showHealthBars = true;
        fullscreen = true;
        vsync = true;
        qualityIndex = Mathf.Max(0, QualitySettings.names.Length - 1);
        resIndex = resolutions.Count - 1;
        ApplySettings();
        RebuildContent();
    }
}
