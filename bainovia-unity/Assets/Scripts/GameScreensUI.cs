using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Bainovia.Core;
using Bainovia.Combat;
using Bainovia.Netcode;
using Bainovia.Heroes;

/// <summary>
/// Game screens built at runtime with the same legacy uGUI style as GameMenuUI
/// (LegacyRuntime font, dark navy panels, gold titles, blue buttons):
/// Main menu (shown at start), Pause (Escape), Defeat (hero death) and
/// Ending (boss defeated). While a screen is open timeScale is 0 and the
/// cursor is free. Gameplay input scripts check GameScreensUI.IsBlocking.
/// </summary>
public class GameScreensUI : MonoBehaviour
{
    public enum Screen { None, MainMenu, Pause, Defeat, Ending }

    [Header("References (resolved at runtime if empty)")]
    public BainoviaCharacterController player;
    public GameMenuUI journal;
    public DialogueSystem dialogue;

    /// <summary>True while Main menu, Pause, Defeat or Ending is on screen.</summary>
    public static bool IsBlocking => instance != null && instance.current != Screen.None;
    public static GameObject GetScreenRoot(Screen s) => instance != null && instance.roots.TryGetValue(s, out var r) ? r : null;

    public Screen CurrentScreen => current;

    static GameScreensUI instance;
    static bool skipMainMenuOnce;
    static int journalClosedFrame = -1;

    Screen current = Screen.None;
    readonly Dictionary<Screen, GameObject> roots = new Dictionary<Screen, GameObject>();
    readonly Dictionary<Screen, Button> firstButtons = new Dictionary<Screen, Button>();
    RectTransform canvasRt;
    Font font;

    // ---- save slot panel state ----
    enum SlotsMode { None, NewGame, Load }
    SlotsMode slotsMode = SlotsMode.None;
    Screen slotsReturn = Screen.MainMenu;
    GameObject slotsRoot;
    RectTransform slotsContent;
    Text slotsTitle;
    Text slotsHint;
    GameObject confirmRoot;
    Text confirmText;
    UnityAction confirmYesAction;
    Button slotsFirstButton;
    Button backButton;
    Button continueButton;
    Button newGameButton;
    Text pauseStatus;
    const string PauseSubtitle = "The storm waits.";
    GameSaveSystem saves;

    static readonly Color Gold = new Color(1f, 0.86f, 0.55f, 1f);
    static readonly Color TextCol = new Color(0.90f, 0.93f, 0.97f, 1f);
    static readonly Color Dim = new Color(0.62f, 0.68f, 0.76f, 1f);
    static readonly Color WindowBg = new Color(0.05f, 0.065f, 0.11f, 0.98f);
    static readonly Color HeaderBg = new Color(0.08f, 0.105f, 0.165f, 1f);
    static readonly Color ButtonBg = new Color(0.13f, 0.18f, 0.28f, 1f);
    static readonly Color RuleCol = new Color(0.20f, 0.26f, 0.38f, 1f);

    void Awake()
    {
        instance = this;
    }

    void OnDestroy()
    {
        if (instance == this) instance = null;
    }

    void Start()
    {
        if (player == null) player = FindObjectOfType<BainoviaCharacterController>();
        if (journal == null) journal = FindObjectOfType<GameMenuUI>();
        if (dialogue == null) dialogue = FindObjectOfType<DialogueSystem>();
        saves = FindObjectOfType<GameSaveSystem>();
        BuildAll();
        SetHudVisible(false);
        if (skipMainMenuOnce)
        {
            skipMainMenuOnce = false;
            SetRootsActive(false);
            current = Screen.None;
            SetHudVisible(true);
            Time.timeScale = 1f;
            Debug.Log("GameScreens: restart - straight into play");
        }
        else
        {
            Show(Screen.MainMenu);
        }
    }

    void Update()
    {
        // The journal (Tab / Esc) handles its own keys while it is open.
        if (GameMenuUI.IsOpen) return;
        // The Escape press that closed the journal must not also trigger Pause/Resume.
        if (Time.frameCount == journalClosedFrame) return;

        if (slotsRoot != null && slotsRoot.activeSelf)
        {
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (confirmRoot != null && confirmRoot.activeSelf) HideConfirm();
                else BackFromSlots();
            }
            return;
        }

        if (current == Screen.None)
        {
            // MOBA mode has no legacy ARPG player, so do not gate pause on it.
            if (Input.GetKeyDown(KeyCode.Escape)
                && (dialogue == null || !dialogue.IsDialogueActive()))
            {
                OpenPause();
            }
            return;
        }

        if (current == Screen.Pause && Input.GetKeyDown(KeyCode.Escape))
            Resume();
    }

    /// <summary>Open the pause menu (Escape during play).</summary>
    public void OpenPause()
    {
        if (current == Screen.None && !GameMenuUI.IsOpen) Show(Screen.Pause);
    }

    // ---------------------------------------------------------------- public actions

    public void Play() { HideAndUnfreeze("play"); }
    public void Resume() { HideAndUnfreeze("resume"); }

    // ---------------------------------------------------------------- save slots

    GameSaveSystem Saves
    {
        get
        {
            if (saves == null) saves = FindObjectOfType<GameSaveSystem>();
            return saves;
        }
    }

    public void ContinueGame()
    {
        int slot = Saves != null ? Saves.FindNewestSlot() : 0;
        if (slot <= 0)
        {
            Debug.Log("GameScreens: Continue - no save found.");
            RefreshMainMenuState();
            return;
        }
        Debug.Log("GameScreens: Continue -> slot " + slot);
        Saves.RequestLoadAndReload(slot);
    }

    public void PlayMatch()
    {
        if (Saves != null)
        {
            int slot = Saves.FindNewestSlot();
            if (slot <= 0)
            {
                slot = 1;
                Saves.StartNewGame(slot);
                Debug.Log("GameScreens: PlayMatch - created default slot 1");
            }
        }
        HideAndUnfreeze("play");
    }

    public void OpenNewGameSlots() { OpenSlots(SlotsMode.NewGame); }
    public void OpenLoadSlots() { OpenSlots(SlotsMode.Load); }
    public void OpenLoadSlotsFromPause() { OpenSlots(SlotsMode.Load); }

    public void SaveFromPause()
    {
        string msg = Saves != null ? Saves.SaveFromPauseMenu() : "Save system not found.";
        if (pauseStatus != null) pauseStatus.text = msg;
    }

    void OpenSlots(SlotsMode mode)
    {
        slotsMode = mode;
        slotsReturn = current;
        SetRootsActive(false);
        if (confirmRoot != null) confirmRoot.SetActive(false);
        RefreshSlots();
        if (slotsRoot != null) slotsRoot.SetActive(true);
        AudioManager.Play("ui_menu_open");
        Debug.Log("GameScreens: slots panel " + mode + " (from " + slotsReturn + ")");
    }

    void BackFromSlots()
    {
        if (confirmRoot != null && confirmRoot.activeSelf) { HideConfirm(); return; }
        slotsMode = SlotsMode.None;
        if (slotsRoot != null) slotsRoot.SetActive(false);
        if (slotsReturn != Screen.None) Show(slotsReturn);
    }

    void OnSlotPicked(int slot)
    {
        if (Saves == null) return;
        var info = Saves.GetSlotInfo(slot);
        if (slotsMode == SlotsMode.NewGame)
        {
            if (info.exists)
                AskConfirm("Slot " + slot + " already has a save.\nOverwrite it with a new game?", () => BeginNewGame(slot));
            else
                BeginNewGame(slot);
            return;
        }
        if (!info.exists || info.corrupt)
        {
            Debug.Log("GameScreens: slot " + slot + " cannot be loaded (" + (info.exists ? "corrupt" : "empty") + ")");
            return;
        }
        Debug.Log("GameScreens: loading slot " + slot);
        Saves.RequestLoadAndReload(slot);
    }

    void BeginNewGame(int slot)
    {
        if (Saves != null) Saves.StartNewGame(slot);
        HideAndUnfreeze("new game slot " + slot);
    }

    void AskDelete(int slot)
    {
        AskConfirm("Delete slot " + slot + "?\nThis cannot be undone.", () =>
        {
            if (Saves != null) Saves.DeleteSlot(slot);
            RefreshSlots();
            RefreshMainMenuState();
        });
    }

    void AskConfirm(string text, UnityAction onYes)
    {
        confirmYesAction = onYes;
        if (confirmText != null) confirmText.text = text;
        if (confirmRoot != null)
        {
            confirmRoot.SetActive(true);
            confirmRoot.transform.SetAsLastSibling();
            var yes = confirmRoot.transform.Find("Window/Btn_Yes");
            if (yes != null && EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(yes.gameObject);
        }
    }

    void HideConfirm()
    {
        confirmYesAction = null;
        if (confirmRoot != null) confirmRoot.SetActive(false);
        if (slotsMode != SlotsMode.None && slotsRoot != null && slotsRoot.activeSelf && EventSystem.current != null)
        {
            var sel = slotsFirstButton != null ? slotsFirstButton.gameObject : (backButton != null ? backButton.gameObject : null);
            EventSystem.current.SetSelectedGameObject(sel);
        }
    }

    void RefreshSlots()
    {
        if (slotsContent == null) return;
        for (int i = slotsContent.childCount - 1; i >= 0; i--)
        {
            var child = slotsContent.GetChild(i).gameObject;
            child.SetActive(false);
            Destroy(child);
        }
        slotsFirstButton = null;

        if (slotsTitle != null)
            slotsTitle.text = slotsMode == SlotsMode.NewGame ? "NEW GAME — CHOOSE A SLOT" : "LOAD GAME";
        if (slotsHint != null)
            slotsHint.text = slotsMode == SlotsMode.NewGame
                ? "Pick a slot for the new run. Back returns to the menu."
                : "Pick a save to load, or delete a slot.";

        float rowH = 74f, rowGap = 10f;
        for (int s = 1; s <= GameSaveSystem.SlotCount; s++)
        {
            int slot = s;
            var info = Saves != null
                ? Saves.GetSlotInfo(slot)
                : new GameSaveSystem.SlotInfo { slot = slot, exists = false, corrupt = false, summary = "Slot " + slot + "  —  Empty" };
            bool canPick = slotsMode == SlotsMode.NewGame ? true : (info.exists && !info.corrupt);

            var rowGo = new GameObject("Row" + slot, typeof(RectTransform));
            var rowRt = (RectTransform)rowGo.transform;
            rowRt.SetParent(slotsContent, false);
            rowRt.anchorMin = rowRt.anchorMax = new Vector2(0.5f, 1f);
            rowRt.pivot = new Vector2(0.5f, 1f);
            rowRt.anchoredPosition = new Vector2(0f, -(slot - 1) * (rowH + rowGap));
            rowRt.sizeDelta = new Vector2(960f, rowH);

            var pick = MakeButton(rowRt, "Btn_Slot" + slot, "", () => OnSlotPicked(slot));
            var prt = (RectTransform)pick.transform;
            prt.anchorMin = new Vector2(0f, 0f);
            prt.anchorMax = new Vector2(1f, 1f);
            prt.offsetMin = Vector2.zero;
            prt.offsetMax = info.exists ? new Vector2(-132f, 0f) : Vector2.zero;
            var label = pick.GetComponentInChildren<Text>();
            if (label != null)
            {
                label.text = info.summary;
                label.fontSize = (info.exists && !info.corrupt) ? 17 : 19;
                label.alignment = TextAnchor.MiddleLeft;
                var lrt = (RectTransform)label.transform;
                lrt.offsetMin = new Vector2(20f, 0f);
                lrt.offsetMax = new Vector2(-20f, 0f);
                if (!info.exists || info.corrupt) label.color = Dim;
            }
            pick.interactable = canPick;
            if (slotsFirstButton == null && canPick) slotsFirstButton = pick;

            if (info.exists)
            {
                var del = MakeButton(rowRt, "Btn_Delete" + slot, "Delete", () => AskDelete(slot));
                var drt = (RectTransform)del.transform;
                drt.anchorMin = new Vector2(1f, 0f);
                drt.anchorMax = new Vector2(1f, 1f);
                drt.pivot = new Vector2(1f, 0.5f);
                drt.offsetMin = new Vector2(-120f, 0f);
                drt.offsetMax = new Vector2(0f, 0f);
                var dl = del.GetComponentInChildren<Text>();
                if (dl != null) dl.fontSize = 17;
            }
        }

        if (EventSystem.current != null)
        {
            var sel = slotsFirstButton != null ? slotsFirstButton.gameObject : (backButton != null ? backButton.gameObject : null);
            EventSystem.current.SetSelectedGameObject(sel);
        }
    }

    void RefreshMainMenuState()
    {
        bool hasSave = Saves != null && Saves.FindNewestSlot() > 0;
        if (continueButton != null)
        {
            continueButton.interactable = hasSave;
            var label = continueButton.GetComponentInChildren<Text>();
            if (label != null) label.color = hasSave ? TextCol : Dim;
        }
        if (newGameButton != null)
            firstButtons[Screen.MainMenu] = (continueButton != null && continueButton.interactable) ? continueButton : newGameButton;
        if (roots.TryGetValue(Screen.MainMenu, out var main) && main != null && main.activeSelf && EventSystem.current != null)
        {
            var sel = EventSystem.current.currentSelectedGameObject;
            var selBtn = sel != null ? sel.GetComponent<Button>() : null;
            if (selBtn == null || !selBtn.interactable)
                SelectFirst(Screen.MainMenu);
        }
    }

    public void OpenSettings()
    {
        if (journal == null) journal = FindObjectOfType<GameMenuUI>();
        if (journal == null) return;
        SetRootsActive(false);
        Debug.Log("GameScreens: opening settings from " + current);
        journal.OpenAtSettings();
    }

    public     void OpenControls()
    {
        ControlsPanelUI.Show();
    }

    void CycleDifficulty()
    {
        var cur = GameDifficulty.Current;
        GameDifficulty.Current = (GameDifficulty.Level)(((int)cur + 1) % 3);
        // Rebuild main menu to refresh the label.
        Build(Screen.MainMenu, "BAINOVIA", "Bainovia - 5v5 action MOBA", 46, new (string, UnityAction)[]
        {
            ("Continue", ContinueGame),
            ("Play", PlayMatch),
            ("Controls", OpenControls),
            ("Settings", OpenSettings),
            ("Difficulty: " + GameDifficulty.Current.ToString(), CycleDifficulty),
            ("Quit", QuitGame),
        });
    }

    public void Restart()
    {
        skipMainMenuOnce = true;
        Time.timeScale = 1f;
        Debug.Log("GameScreens: restart scene");
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void QuitToMainMenu()
    {
        skipMainMenuOnce = false;
        Time.timeScale = 1f;
        Debug.Log("GameScreens: quit to main menu");
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void QuitGame()
    {
        Debug.Log("GameScreens: quit");
        Application.Quit();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }

    public void Retry()
    {
        // Rematch: reload scene with timeScale reset.
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void Surrender()
    {
        Time.timeScale = 1f;
        Debug.Log("GameScreens: surrender requested");
        if (MobaMatchState.Instance != null && !MobaMatchState.Instance.MatchOver)
        {
            MobaMatchState.Instance.Surrender(TeamId.NorthStormborn);
        }
    }

    // ---------------------------------------------------------------- static hooks

    public static void NotifyHeroDied()
    {
        if (instance != null) instance.Show(Screen.Defeat);
    }

    public static void NotifyBossDefeated()
    {
        if (instance != null) instance.StartCoroutine(instance.EndingAfterDelay());
    }

    public static void NotifyMatchOver(string winner, string reason = "crystal")
    {
        if (instance == null) return;
        if (instance.roots.TryGetValue(Screen.Defeat, out var root) && root != null)
        {
            // Find the title text (first text in the window).
            var allTexts = root.GetComponentsInChildren<Text>();
            Text titleText = null, subText = null;
            if (allTexts.Length > 0) titleText = allTexts[0];
            if (allTexts.Length > 1) subText = allTexts[1];
            if (titleText != null) titleText.text = (winner == "Blue") ? "VICTORY" : "DEFEAT";
            string reasonText;
            if (reason == "time") reasonText = "Time limit reached.";
            else if (reason == "surrender") reasonText = "Surrender.";
            else reasonText = "The crystal has been destroyed.";
            string stats = winner.ToUpper() + " TEAM WINS - " + reasonText;
            var ms = MobaMatchState.Instance;
            if (ms != null)
            {
                float len = ms.MatchTime;
                int blueKills = ms.BlueKills;
                int redKills = ms.RedKills;
                int blueTowers = ms.BlueTowersFallen;
                int redTowers = ms.RedTowersFallen;
                stats += string.Format("\n\nBlue: {0} kills, {1} towers, {2} gold, {3:F0}s", blueKills, blueTowers, ms.BlueGold, len);
                stats += string.Format("\nRed:  {0} kills, {1} towers, {2} gold", redKills, redTowers, ms.RedGold);
            }
            if (subText != null) subText.text = stats;
        }
        instance.Show(Screen.Defeat);
        // Audio: victory/defeat + stop match bed.
        if (winner == "Blue") AudioManager.Play("victory");
        else AudioManager.Play("defeat");
        AudioManager.StopMatchBed();
        // Update MMR.
        if (winner == "Blue") GameSaveSystem.AddMMR(25);
        else GameSaveSystem.AddMMR(-15);
        // Save replay.
        GameSaveSystem.SaveReplay(winner + "|" + System.DateTime.UtcNow.ToString("o"));
    }

    public static void NotifyJournalClosed()
    {
        journalClosedFrame = Time.frameCount;
        if (instance != null && instance.current != Screen.None)
            instance.Show(instance.current);
    }

    /// <summary>Used before a scene reload that should go straight into play (load game / F9).</summary>
    public static void SkipMainMenuOnNextLoad()
    {
        skipMainMenuOnce = true;
    }

    IEnumerator EndingAfterDelay()
    {
        yield return new WaitForSecondsRealtime(3.2f);
        Show(Screen.Ending);
    }

    // ---------------------------------------------------------------- screen state

    void Show(Screen s)
    {
        current = s;
        slotsMode = SlotsMode.None;
        if (slotsRoot != null) slotsRoot.SetActive(false);
        if (confirmRoot != null) confirmRoot.SetActive(false);
        foreach (var kv in roots) kv.Value.SetActive(kv.Key == s);
        if (s == Screen.MainMenu) RefreshMainMenuState();
        if (s == Screen.Pause && pauseStatus != null) pauseStatus.text = PauseSubtitle;
        if (s == Screen.Defeat || s == Screen.Ending)
        {
            var st = roots.TryGetValue(s, out var r) && r != null ? r.transform.Find("StatsText") : null;
            if (st != null)
            {
                var txt = st.GetComponent<Text>();
                var ms = MobaMatchState.Instance;
                var hero = FindObjectOfType<NetworkHeroMotor>();
                if (txt != null)
                {
                    string dur = ms != null ? $"{ms.MatchTime / 60:0}:{ms.MatchTime % 60:00}" : "0:00";
                    int k = hero != null ? hero.Kills : 0;
                    int d = hero != null ? hero.Deaths : 0;
                    int a = hero != null ? hero.Assists : 0;
                    int cs = hero != null ? hero.CS : 0;
                    int gold = hero != null ? hero.Gold : 0;
                    txt.text = $"Duration {dur}\nK/D/A {k}/{d}/{a}\nCS {cs}  Gold {gold}";
                }
            }
        }
        SetHudVisible(false);
        Time.timeScale = 0f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        SelectFirst(s);
        AudioManager.Play("ui_menu_open");
        Debug.Log("GameScreens: showing " + s + " (timeScale=0)");
    }

    void HideAndUnfreeze(string reason)
    {
        current = Screen.None;
        slotsMode = SlotsMode.None;
        if (slotsRoot != null) slotsRoot.SetActive(false);
        if (confirmRoot != null) confirmRoot.SetActive(false);
        SetRootsActive(false);
        SetHudVisible(!GameMenuUI.IsOpen);
        if (HeroSelectUI.Instance != null) HeroSelectUI.Instance.ApplySelection();
        Time.timeScale = 1f;
        // Cursor locked/hidden during play (Phase 16).
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
        AudioManager.Play("ui_menu_close");
        Debug.Log("GameScreens: " + reason + " (timeScale=1)");
    }

    void SetRootsActive(bool on)
    {
        foreach (var kv in roots) kv.Value.SetActive(on && kv.Key == current);
    }

    void OnJournalClosed()
    {
        if (slotsRoot != null && slotsRoot.activeSelf) return;
        if (current != Screen.None) Show(current);
    }

    Button FindButton(Screen s, string childName)
    {
        if (!roots.TryGetValue(s, out var root) || root == null) return null;
        foreach (var b in root.GetComponentsInChildren<Button>(true))
        {
            if (b != null && b.gameObject.name == childName) return b;
        }
        return null;
    }

    /// <summary>
    /// Shows or hides the gameplay HUD widgets (hidden while a full-screen menu or the
    /// journal is open). The HUD object also hosts GameScreensUI/GameMenuUI, so only its
    /// direct visual children are toggled; ScreensCanvas and TabMenuRoot stay active.
    /// </summary>
    static readonly List<GameObject> hiddenHudWidgets = new List<GameObject>();

    public static void SetHudVisible(bool visible)
    {
        if (!visible)
        {
            // Populate the hidden list only once. Start() hides the HUD and then
            // Show(MainMenu) hides it again; the old code cleared the list on
            // every hide, so HideAndUnfreeze(true) restored nothing and the HUD
            // stayed invisible after Continue / Play.
            if (hiddenHudWidgets.Count == 0)
            {
                var hud = GameObject.Find("HUD");
                if (hud == null) return;
                foreach (Transform child in hud.transform)
                {
                    if (child.name == "ScreensCanvas" || child.name == "TabMenuRoot") continue;
                    if (child.name.StartsWith("SfxVoice") || child.name.StartsWith("AmbienceVoice")) continue;
                    if (child.gameObject.activeSelf)
                    {
                        hiddenHudWidgets.Add(child.gameObject);
                        child.gameObject.SetActive(false);
                    }
                }
            }
            return;
        }
        // Only restore the widgets this method hid (dialogue panels and prompts
        // that start inactive must stay inactive).
        foreach (var go in hiddenHudWidgets)
        {
            if (go != null) go.SetActive(true);
        }
        hiddenHudWidgets.Clear();
    }

    void SelectFirst(Screen s)
    {
        if (EventSystem.current == null) return;
        if (firstButtons.TryGetValue(s, out var b) && b != null)
            EventSystem.current.SetSelectedGameObject(b.gameObject);
    }

    // ---------------------------------------------------------------- build UI

    void BuildAll()
    {
        font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        var canvasGo = new GameObject("ScreensCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasRt = (RectTransform)canvasGo.transform;
        canvasRt.SetParent(transform, false);
        var canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 500;
        var scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        Build(Screen.MainMenu, "BAINOVIA", "Bainovia - 5v5 action MOBA", 46, new (string, UnityAction)[]
        {
            ("Continue", ContinueGame),
            ("Play", PlayMatch),
            ("Controls", OpenControls),
            ("Settings", OpenSettings),
            ("Difficulty: " + GameDifficulty.Current.ToString(), CycleDifficulty),
            ("Quit", QuitGame),
        });

        // Host/Join placeholders (disabled) for future LAN.
        if (roots.TryGetValue(Screen.MainMenu, out var lanRoot) && lanRoot != null)
        {
            var hostGo = new GameObject("HostBtn", typeof(RectTransform), typeof(Image), typeof(Button));
            hostGo.transform.SetParent(lanRoot.transform, false);
            var hRt = (RectTransform)hostGo.transform;
            hRt.anchorMin = new Vector2(0.5f, 0f);
            hRt.anchorMax = new Vector2(0.5f, 0f);
            hRt.pivot = new Vector2(0.5f, 0f);
            hRt.anchoredPosition = new Vector2(-120f, 170f);
            hRt.sizeDelta = new Vector2(120f, 32f);
            var hImg = hostGo.GetComponent<Image>();
            hImg.color = new Color(0.12f, 0.16f, 0.24f, 0.6f);
            var hBtn = hostGo.GetComponent<Button>();
            hBtn.interactable = false;
            var hLbl = new GameObject("Label", typeof(RectTransform), typeof(Text));
            hLbl.transform.SetParent(hostGo.transform, false);
            var hLrt = (RectTransform)hLbl.transform;
            hLrt.anchorMin = Vector2.zero; hLrt.anchorMax = Vector2.one;
            hLrt.offsetMin = Vector2.zero; hLrt.offsetMax = Vector2.zero;
            var hTxt = hLbl.GetComponent<Text>();
            hTxt.font = font; hTxt.fontSize = 12;
            hTxt.color = new Color(0.6f, 0.6f, 0.6f, 1f);
            hTxt.alignment = TextAnchor.MiddleCenter;
            hTxt.text = "Host (soon)";

            var joinGo = new GameObject("JoinBtn", typeof(RectTransform), typeof(Image), typeof(Button));
            joinGo.transform.SetParent(lanRoot.transform, false);
            var jRt = (RectTransform)joinGo.transform;
            jRt.anchorMin = new Vector2(0.5f, 0f);
            jRt.anchorMax = new Vector2(0.5f, 0f);
            jRt.pivot = new Vector2(0.5f, 0f);
            jRt.anchoredPosition = new Vector2(120f, 170f);
            jRt.sizeDelta = new Vector2(120f, 32f);
            var jImg = joinGo.GetComponent<Image>();
            jImg.color = new Color(0.12f, 0.16f, 0.24f, 0.6f);
            var jBtn = joinGo.GetComponent<Button>();
            jBtn.interactable = false;
            var jLbl = new GameObject("Label", typeof(RectTransform), typeof(Text));
            jLbl.transform.SetParent(joinGo.transform, false);
            var jLrt = (RectTransform)jLbl.transform;
            jLrt.anchorMin = Vector2.zero; jLrt.anchorMax = Vector2.one;
            jLrt.offsetMin = Vector2.zero; jLrt.offsetMax = Vector2.zero;
            var jTxt = jLbl.GetComponent<Text>();
            jTxt.font = font; jTxt.fontSize = 12;
            jTxt.color = new Color(0.6f, 0.6f, 0.6f, 1f);
            jTxt.alignment = TextAnchor.MiddleCenter;
            jTxt.text = "Join (soon)";
        }

        // Match history text on main menu.
        if (roots.TryGetValue(Screen.MainMenu, out var mmRoot) && mmRoot != null)
        {
            var mhGo = new GameObject("MatchHistoryText", typeof(RectTransform), typeof(Text));
            mhGo.transform.SetParent(mmRoot.transform, false);
            var mhRt = (RectTransform)mhGo.transform;
            mhRt.anchorMin = new Vector2(0.5f, 0f);
            mhRt.anchorMax = new Vector2(0.5f, 0f);
            mhRt.pivot = new Vector2(0.5f, 0f);
            mhRt.anchoredPosition = new Vector2(0f, 16f);
            mhRt.sizeDelta = new Vector2(480f, 120f);
            var mht = mhGo.GetComponent<Text>();
            mht.font = font;
            mht.fontSize = 11;
            mht.color = new Color(0.7f, 0.85f, 1f, 1f);
            mht.alignment = TextAnchor.UpperCenter;
            mht.text = "Match history:\n" + PlayerPrefs.GetString("bn.matchhistory", "(none)");
        }

        // Version and credits.
        if (roots.TryGetValue(Screen.MainMenu, out var verRoot) && verRoot != null)
        {
            var vGo = new GameObject("VersionText", typeof(RectTransform), typeof(Text));
            vGo.transform.SetParent(verRoot.transform, false);
            var vRt = (RectTransform)vGo.transform;
            vRt.anchorMin = new Vector2(1f, 0f);
            vRt.anchorMax = new Vector2(1f, 0f);
            vRt.pivot = new Vector2(1f, 0f);
            vRt.anchoredPosition = new Vector2(-8f, 8f);
            vRt.sizeDelta = new Vector2(120f, 18f);
            var vt = vGo.GetComponent<Text>();
            vt.font = font;
            vt.fontSize = 10;
            vt.color = new Color(0.5f, 0.6f, 0.7f, 1f);
            vt.alignment = TextAnchor.MiddleRight;
            vt.text = "v0.1.0";

            // Rank display.
            var rGo = new GameObject("RankText", typeof(RectTransform), typeof(Text));
            rGo.transform.SetParent(verRoot.transform, false);
            var rRt = (RectTransform)rGo.transform;
            rRt.anchorMin = new Vector2(0f, 0f);
            rRt.anchorMax = new Vector2(0f, 0f);
            rRt.pivot = new Vector2(0f, 0f);
            rRt.anchoredPosition = new Vector2(8f, 8f);
            rRt.sizeDelta = new Vector2(160f, 18f);
            var rt2 = rGo.GetComponent<Text>();
            rt2.font = font;
            rt2.fontSize = 10;
            rt2.color = new Color(0.9f, 0.85f, 0.4f, 1f);
            rt2.alignment = TextAnchor.MiddleLeft;
            rt2.text = "Rank: " + GameSaveSystem.GetRankTier() + " (" + GameSaveSystem.GetMMR() + ")";

            var cGo = new GameObject("CreditsText", typeof(RectTransform), typeof(Text));
            cGo.transform.SetParent(verRoot.transform, false);
            var cRt = (RectTransform)cGo.transform;
            cRt.anchorMin = new Vector2(0.5f, 0f);
            cRt.anchorMax = new Vector2(0.5f, 0f);
            cRt.pivot = new Vector2(0.5f, 0f);
            cRt.anchoredPosition = new Vector2(0f, 140f);
            cRt.sizeDelta = new Vector2(480f, 18f);
            var ct = cGo.GetComponent<Text>();
            ct.font = font;
            ct.fontSize = 10;
            ct.color = new Color(0.5f, 0.6f, 0.7f, 1f);
            ct.alignment = TextAnchor.MiddleCenter;
            ct.text = "Bainovia - a 5v5 action MOBA";
        }

        // First-run overlay.
        if (GameSaveSystem.IsFirstRun())
        {
            if (roots.TryGetValue(Screen.MainMenu, out var frRoot) && frRoot != null)
            {
                var frGo = new GameObject("FirstRunOverlay", typeof(RectTransform), typeof(Image));
                frGo.transform.SetParent(frRoot.transform, false);
                var frRt = (RectTransform)frGo.transform;
                frRt.anchorMin = new Vector2(0.5f, 0.5f);
                frRt.anchorMax = new Vector2(0.5f, 0.5f);
                frRt.pivot = new Vector2(0.5f, 0.5f);
                frRt.anchoredPosition = Vector2.zero;
                frRt.sizeDelta = new Vector2(420f, 120f);
                var frImg = frGo.GetComponent<Image>();
                frImg.color = new Color(0.04f, 0.06f, 0.11f, 0.95f);
                var frTxtGo = new GameObject("Text", typeof(RectTransform), typeof(Text));
                frTxtGo.transform.SetParent(frGo.transform, false);
                var frTxtRt = (RectTransform)frTxtGo.transform;
                frTxtRt.anchorMin = Vector2.zero;
                frTxtRt.anchorMax = Vector2.one;
                frTxtRt.offsetMin = new Vector2(8f, 8f);
                frTxtRt.offsetMax = new Vector2(-8f, -8f);
                var frt = frTxtGo.GetComponent<Text>();
                frt.font = font;
                frt.fontSize = 13;
                frt.color = new Color(1f, 0.95f, 0.6f, 1f);
                frt.alignment = TextAnchor.MiddleCenter;
                frt.text = "Welcome to Bainovia! Move WASD, attack auto, Q/E/R/F abilities, 1/2 spells, P shop, B recall, Esc pause.";
            }
            GameSaveSystem.MarkFirstRunDone();
        }

        Build(Screen.Pause, "PAUSED", PauseSubtitle, 34, new (string, UnityAction)[]
        {
            ("Resume", Resume),
            ("Save Game", SaveFromPause),
            ("Load Game", OpenLoadSlotsFromPause),
            ("Controls", OpenControls),
            ("Settings", OpenSettings),
            ("Restart", Restart),
            ("Surrender", Surrender),
            ("Quit to Main Menu", QuitToMainMenu),
        });

        Build(Screen.Defeat, "DEFEAT", "Your crystal has fallen.", 34, new (string, UnityAction)[]
        {
            ("Play Again", Restart),
            ("Main Menu", QuitToMainMenu),
        });

        Build(Screen.Ending, "BAINOVIA IS SAFE", "The enemy crystal has fallen. The storm honors you.", 34, new (string, UnityAction)[]
        {
            ("Play Again", Restart),
            ("Main Menu", QuitToMainMenu),
        });

        // Stats text for Defeat/Ending screens.
        foreach (var s in new[] { Screen.Defeat, Screen.Ending })
        {
            if (!roots.TryGetValue(s, out var root) || root == null) continue;
            var statsGo = new GameObject("StatsText", typeof(RectTransform), typeof(Text));
            statsGo.transform.SetParent(root.transform, false);
            var srt = (RectTransform)statsGo.transform;
            srt.anchorMin = new Vector2(0.5f, 0.5f);
            srt.anchorMax = new Vector2(0.5f, 0.5f);
            srt.pivot = new Vector2(0.5f, 0.5f);
            srt.anchoredPosition = new Vector2(0f, -40f);
            srt.sizeDelta = new Vector2(520f, 120f);
            var st = statsGo.GetComponent<Text>();
            st.font = font;
            st.fontSize = 14;
            st.color = new Color(0.85f, 0.9f, 1f, 1f);
            st.alignment = TextAnchor.MiddleCenter;
            st.text = "";
        }

        // Pause subtitle line doubles as the save feedback line.
        var pauseSub = roots[Screen.Pause].transform.Find("Subtitle");
        if (pauseSub != null) pauseStatus = pauseSub.GetComponent<Text>();
        continueButton = FindButton(Screen.MainMenu, "Btn_Continue");
        newGameButton = FindButton(Screen.MainMenu, "Btn_New Game");
        BuildSlotsPanel();
    }

    // ---------------------------------------------------------------- build save slot panel

    void BuildSlotsPanel()
    {
        float w = 1020f, headerH = 76f, rowH = 74f, rowGap = 10f;
        int rows = GameSaveSystem.SlotCount;
        float contentH = rows * rowH + (rows - 1) * rowGap;
        float h = headerH + 12f + contentH + 14f + 54f + 46f;

        var root = new GameObject("SlotsScreen", typeof(RectTransform));
        var rt = (RectTransform)root.transform;
        rt.SetParent(canvasRt, false);
        Stretch(rt);
        slotsRoot = root;

        var dim = MakeImage(rt, "Dim", new Color(0.02f, 0.03f, 0.05f, 0.84f));
        Stretch((RectTransform)dim.transform);
        dim.raycastTarget = true;

        var win = MakeImage(rt, "Window", WindowBg);
        var wrt = (RectTransform)win.transform;
        wrt.anchorMin = wrt.anchorMax = new Vector2(0.5f, 0.5f);
        wrt.pivot = new Vector2(0.5f, 0.5f);
        wrt.anchoredPosition = Vector2.zero;
        wrt.sizeDelta = new Vector2(w, h);

        var header = MakeImage(wrt, "HeaderBar", HeaderBg);
        var hrt = (RectTransform)header.transform;
        hrt.anchorMin = hrt.anchorMax = new Vector2(0.5f, 1f);
        hrt.pivot = new Vector2(0.5f, 1f);
        hrt.anchoredPosition = Vector2.zero;
        hrt.sizeDelta = new Vector2(w, headerH);

        slotsTitle = MakeText(wrt, "Title", "LOAD GAME", 32, Gold, TextAnchor.MiddleCenter, FontStyle.Bold);
        var trt = (RectTransform)slotsTitle.transform;
        trt.anchorMin = trt.anchorMax = new Vector2(0.5f, 1f);
        trt.pivot = new Vector2(0.5f, 1f);
        trt.anchoredPosition = Vector2.zero;
        trt.sizeDelta = new Vector2(w - 40f, headerH);

        var rule = MakeImage(wrt, "Rule", RuleCol);
        var rrt = (RectTransform)rule.transform;
        rrt.anchorMin = rrt.anchorMax = new Vector2(0.5f, 1f);
        rrt.pivot = new Vector2(0.5f, 1f);
        rrt.anchoredPosition = new Vector2(0f, -headerH);
        rrt.sizeDelta = new Vector2(w, 1f);

        var contentGo = new GameObject("Rows", typeof(RectTransform));
        slotsContent = (RectTransform)contentGo.transform;
        slotsContent.SetParent(wrt, false);
        slotsContent.anchorMin = slotsContent.anchorMax = new Vector2(0.5f, 1f);
        slotsContent.pivot = new Vector2(0.5f, 1f);
        slotsContent.anchoredPosition = new Vector2(0f, -(headerH + 12f));
        slotsContent.sizeDelta = new Vector2(w - 60f, contentH);

        backButton = MakeButton(wrt, "Btn_Back", "Back", BackFromSlots);
        var brt = (RectTransform)backButton.transform;
        brt.anchorMin = brt.anchorMax = new Vector2(0.5f, 0f);
        brt.pivot = new Vector2(0.5f, 0f);
        brt.anchoredPosition = new Vector2(0f, 44f);
        brt.sizeDelta = new Vector2(300f, 48f);

        slotsHint = MakeText(wrt, "Hint", "Mouse, or arrow keys and Enter", 13, Dim, TextAnchor.MiddleCenter, FontStyle.Normal);
        var hintRt = (RectTransform)slotsHint.transform;
        hintRt.anchorMin = hintRt.anchorMax = new Vector2(0.5f, 0f);
        hintRt.pivot = new Vector2(0.5f, 0f);
        hintRt.anchoredPosition = new Vector2(0f, 14f);
        hintRt.sizeDelta = new Vector2(w - 40f, 20f);

        BuildConfirm(wrt);
        root.SetActive(false);
    }

    void BuildConfirm(RectTransform parent)
    {
        var root = new GameObject("Confirm", typeof(RectTransform));
        var rt = (RectTransform)root.transform;
        rt.SetParent(parent, false);
        Stretch(rt);
        confirmRoot = root;

        var dim = MakeImage(rt, "Dim", new Color(0.01f, 0.02f, 0.04f, 0.86f));
        Stretch((RectTransform)dim.transform);
        dim.raycastTarget = true;

        float cw = 640f, ch = 250f;
        var win = MakeImage(rt, "Window", WindowBg);
        var wrt = (RectTransform)win.transform;
        wrt.anchorMin = wrt.anchorMax = new Vector2(0.5f, 0.5f);
        wrt.pivot = new Vector2(0.5f, 0.5f);
        wrt.anchoredPosition = Vector2.zero;
        wrt.sizeDelta = new Vector2(cw, ch);

        var bar = MakeImage(wrt, "Bar", HeaderBg);
        var barRt = (RectTransform)bar.transform;
        barRt.anchorMin = new Vector2(0f, 1f);
        barRt.anchorMax = new Vector2(1f, 1f);
        barRt.pivot = new Vector2(0.5f, 1f);
        barRt.anchoredPosition = Vector2.zero;
        barRt.sizeDelta = new Vector2(0f, 8f);

        confirmText = MakeText(wrt, "Text", "", 20, TextCol, TextAnchor.MiddleCenter, FontStyle.Normal);
        var trt = (RectTransform)confirmText.transform;
        trt.anchorMin = trt.anchorMax = new Vector2(0.5f, 1f);
        trt.pivot = new Vector2(0.5f, 1f);
        trt.anchoredPosition = new Vector2(0f, -28f);
        trt.sizeDelta = new Vector2(cw - 70f, 110f);

        var yes = MakeButton(wrt, "Btn_Yes", "Yes", () =>
        {
            var action = confirmYesAction;
            HideConfirm();
            if (action != null) action();
        });
        var yrt = (RectTransform)yes.transform;
        yrt.anchorMin = yrt.anchorMax = new Vector2(0.5f, 0f);
        yrt.pivot = new Vector2(0.5f, 0f);
        yrt.anchoredPosition = new Vector2(-120f, 34f);
        yrt.sizeDelta = new Vector2(200f, 50f);

        var no = MakeButton(wrt, "Btn_Cancel", "Cancel", HideConfirm);
        var nrt = (RectTransform)no.transform;
        nrt.anchorMin = nrt.anchorMax = new Vector2(0.5f, 0f);
        nrt.pivot = new Vector2(0.5f, 0f);
        nrt.anchoredPosition = new Vector2(120f, 34f);
        nrt.sizeDelta = new Vector2(200f, 50f);

        root.SetActive(false);
    }

    void Build(Screen screen, string title, string subtitle, int titleSize, (string label, UnityAction action)[] buttons)
    {
        float w = 680f;
        float headerH = 88f;
        float subH = 56f;
        float btnW = 400f, btnH = 54f, gap = 14f;
        float buttonsH = buttons.Length * btnH + (buttons.Length - 1) * gap;
        float h = headerH + 14f + subH + buttonsH + 56f;

        var root = new GameObject(screen + "Screen", typeof(RectTransform));
        var rt = (RectTransform)root.transform;
        rt.SetParent(canvasRt, false);
        Stretch(rt);

        var dim = MakeImage(rt, "Dim", new Color(0.02f, 0.03f, 0.05f, 0.84f));
        Stretch((RectTransform)dim.transform);
        dim.raycastTarget = true;

        var win = MakeImage(rt, "Window", WindowBg);
        var wrt = (RectTransform)win.transform;
        wrt.anchorMin = wrt.anchorMax = new Vector2(0.5f, 0.5f);
        wrt.pivot = new Vector2(0.5f, 0.5f);
        wrt.anchoredPosition = Vector2.zero;
        wrt.sizeDelta = new Vector2(w, h);

        var header = MakeImage(wrt, "HeaderBar", HeaderBg);
        var hrt = (RectTransform)header.transform;
        hrt.anchorMin = hrt.anchorMax = new Vector2(0.5f, 1f);
        hrt.pivot = new Vector2(0.5f, 1f);
        hrt.anchoredPosition = Vector2.zero;
        hrt.sizeDelta = new Vector2(w, headerH);

        var titleText = MakeText(wrt, "Title", title, titleSize, Gold, TextAnchor.MiddleCenter, FontStyle.Bold);
        var trt = (RectTransform)titleText.transform;
        trt.anchorMin = trt.anchorMax = new Vector2(0.5f, 1f);
        trt.pivot = new Vector2(0.5f, 1f);
        trt.anchoredPosition = Vector2.zero;
        trt.sizeDelta = new Vector2(w - 40f, headerH);

        var rule = MakeImage(wrt, "Rule", RuleCol);
        var rrt = (RectTransform)rule.transform;
        rrt.anchorMin = rrt.anchorMax = new Vector2(0.5f, 1f);
        rrt.pivot = new Vector2(0.5f, 1f);
        rrt.anchoredPosition = new Vector2(0f, -headerH);
        rrt.sizeDelta = new Vector2(w, 1f);

        var sub = MakeText(wrt, "Subtitle", subtitle, 16, TextCol, TextAnchor.UpperCenter, FontStyle.Normal);
        var srt = (RectTransform)sub.transform;
        srt.anchorMin = srt.anchorMax = new Vector2(0.5f, 1f);
        srt.pivot = new Vector2(0.5f, 1f);
        srt.anchoredPosition = new Vector2(0f, -(headerH + 14f));
        srt.sizeDelta = new Vector2(w - 80f, subH);

        Button first = null;
        for (int i = 0; i < buttons.Length; i++)
        {
            var btn = MakeButton(wrt, "Btn_" + buttons[i].label, buttons[i].label, buttons[i].action);
            var brt = (RectTransform)btn.transform;
            brt.anchorMin = brt.anchorMax = new Vector2(0.5f, 1f);
            brt.pivot = new Vector2(0.5f, 1f);
            brt.anchoredPosition = new Vector2(0f, -(headerH + 14f + subH + i * (btnH + gap)));
            brt.sizeDelta = new Vector2(btnW, btnH);
            if (i == 0) first = btn;
        }

        var hint = MakeText(wrt, "Hint", "Mouse, or arrow keys and Enter", 13, Dim, TextAnchor.MiddleCenter, FontStyle.Normal);
        var hintRt = (RectTransform)hint.transform;
        hintRt.anchorMin = hintRt.anchorMax = new Vector2(0.5f, 0f);
        hintRt.pivot = new Vector2(0.5f, 0f);
        hintRt.anchoredPosition = new Vector2(0f, 16f);
        hintRt.sizeDelta = new Vector2(w - 40f, 22f);

        root.SetActive(false);
        roots[screen] = root;
        if (first != null) firstButtons[screen] = first;
    }

    Image MakeImage(RectTransform parent, string name, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        var img = go.GetComponent<Image>();
        img.color = color;
        return img;
    }

    Text MakeText(RectTransform parent, string name, string text, int size, Color color, TextAnchor anchor, FontStyle style)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Text));
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        var t = go.GetComponent<Text>();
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

    Button MakeButton(RectTransform parent, string name, string label, UnityAction onClick)
    {
        var img = MakeImage(parent, name, ButtonBg);
        var rt = (RectTransform)img.transform;
        var btn = img.gameObject.AddComponent<Button>();
        btn.targetGraphic = img;
        var cb = btn.colors;
        cb.normalColor = Color.white;
        cb.highlightedColor = new Color(1.35f, 1.4f, 1.5f, 1f);
        cb.selectedColor = new Color(1.35f, 1.4f, 1.5f, 1f);
        cb.pressedColor = new Color(0.7f, 0.9f, 1.2f, 1f);
        cb.disabledColor = new Color(0.4f, 0.42f, 0.48f, 0.6f);
        cb.colorMultiplier = 1f;
        cb.fadeDuration = 0.05f;
        btn.colors = cb;
        var nav = btn.navigation;
        nav.mode = Navigation.Mode.Automatic;
        btn.navigation = nav;
        btn.onClick.AddListener(() => AudioManager.Play("ui_click"));
        var hover = img.gameObject.AddComponent<EventTrigger>();
        var enter = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
        enter.callback.AddListener(_ => AudioManager.Play("ui_hover"));
        hover.triggers.Add(enter);
        if (onClick != null) btn.onClick.AddListener(onClick);

        var t = MakeText(rt, "Label", label, 20, TextCol, TextAnchor.MiddleCenter, FontStyle.Normal);
        Stretch((RectTransform)t.transform);
        return btn;
    }

    static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }
}
