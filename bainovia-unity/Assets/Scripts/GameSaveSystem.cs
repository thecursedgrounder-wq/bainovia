using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Newtonsoft.Json;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// GameSaveSystem - three-slot JSON save system.
/// Saves live in Application.persistentDataPath/Saves/slot1.json .. slot3.json
/// (current company + product folder). Every file carries a version number.
/// Writes are atomic (temp file validated, then swapped in) so a good slot is
/// never overwritten by a broken write. Missing or corrupt files are logged and
/// left untouched; the game starts clean instead.
/// </summary>
public class GameSaveSystem : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private BainoviaCharacterController player;
    [SerializeField] private DialogueSystem dialogueSystem;
    [SerializeField] private FactionSystem factionSystem;
    [SerializeField] private InventorySystem inventorySystem;
    [SerializeField] private QuestSystem questSystem;
    [SerializeField] private SkillTreeSystem skillTreeSystem;
    [SerializeField] private SpiritCompanionSystem spiritCompanionSystem;
    [SerializeField] private RuneMagicSystem runeMagicSystem;
    [SerializeField] private SpiritSanctuary[] sanctuaries;

    [Header("Settings")]
    [SerializeField] private KeyCode saveKey = KeyCode.F5;   // developer shortcut: save active slot
    [SerializeField] private KeyCode loadKey = KeyCode.F9;   // developer shortcut: load active slot
    [SerializeField] private string saveDirectory = "Saves";

    public const int SlotCount = 3;
    public const int CurrentVersion = 2;

    public static event Action OnGameSaved;
    public static event Action OnGameLoaded;

    public class SlotInfo
    {
        public int slot;
        public bool exists;
        public bool corrupt;
        public string summary;
        public string savedAtUtc;
        public float playTimeSeconds;
    }

    static int activeSlot;          // 1..3, 0 = none selected yet this session
    static int pendingLoadSlot;     // set before a scene reload, applied one frame after Start
    static float sessionPlayTime;   // seconds played in the active run

    public static int ActiveSlot => activeSlot;
    public int PendingLoadSlot => pendingLoadSlot;

    public string GetSaveDirectory()
    {
        return Path.Combine(Application.persistentDataPath, saveDirectory);
    }

    public string SlotPath(int slot)
    {
        return Path.Combine(GetSaveDirectory(), "slot" + slot + ".json");
    }

    public static void SaveMatchHistory(string result, float duration, int kills, int deaths, int assists)
    {
        string prev = PlayerPrefs.GetString("bn.matchhistory", "");
        string entry = $"{result}|{duration:F0}|{kills}/{deaths}/{assists}";
        string next = string.IsNullOrEmpty(prev) ? entry : (entry + "\n" + prev);
        string[] lines = next.Split('\n');
        if (lines.Length > 10)
        {
            System.Array.Resize(ref lines, 10);
            next = string.Join("\n", lines);
        }
        PlayerPrefs.SetString("bn.matchhistory", next);
        PlayerPrefs.Save();
    }

    public static int GetMMR() { return PlayerPrefs.GetInt("bn.mmr", 1000); }
    public static void AddMMR(int delta) { PlayerPrefs.SetInt("bn.mmr", GetMMR() + delta); PlayerPrefs.Save(); }
    public static string GetRankTier()
    {
        int m = GetMMR();
        if (m < 900) return "Bronze";
        if (m < 1100) return "Silver";
        if (m < 1300) return "Gold";
        return "Diamond";
    }

    private static float replaySpeed = 1f;
    public static float ReplaySpeed { get { return replaySpeed; } }
    public static void SetReplaySpeed(float s) { replaySpeed = Mathf.Clamp(s, 1f, 4f); Time.timeScale = replaySpeed; }
    public static void SaveReplay(string data)
    {
        var dir = System.IO.Path.Combine(Application.persistentDataPath, "replays");
        System.IO.Directory.CreateDirectory(dir);
        System.IO.File.WriteAllText(System.IO.Path.Combine(dir, "last.replay"), data);
    }
    public static string LoadReplay()
    {
        var path = System.IO.Path.Combine(Application.persistentDataPath, "replays", "last.replay");
        if (!System.IO.File.Exists(path)) return "";
        return System.IO.File.ReadAllText(path);
    }

    public static string[] ListReplays()
    {
        var dir = System.IO.Path.Combine(Application.persistentDataPath, "replays");
        if (!System.IO.Directory.Exists(dir)) return new string[0];
        return System.IO.Directory.GetFiles(dir, "*.replay");
    }

    public static string LoadReplayByName(string name)
    {
        var path = System.IO.Path.Combine(Application.persistentDataPath, "replays", name);
        if (!System.IO.File.Exists(path)) return "";
        return System.IO.File.ReadAllText(path);
    }

    public static bool IsFirstRun()
    {
        return PlayerPrefs.GetInt("bn.firstrun", 1) == 1;
    }

    public static void MarkFirstRunDone()
    {
        PlayerPrefs.SetInt("bn.firstrun", 0);
        PlayerPrefs.Save();
    }

    public string GetSavePath()
    {
        return SlotPath(activeSlot > 0 ? activeSlot : 1);
    }

    void Awake()
    {
        ResolveReferences();
        Directory.CreateDirectory(GetSaveDirectory());
        Debug.Log("SaveSystem: slot directory " + GetSaveDirectory());
    }

    void Start()
    {
        if (pendingLoadSlot > 0)
        {
            int slot = pendingLoadSlot;
            pendingLoadSlot = 0;
            StartCoroutine(ApplyPendingLoadNextFrame(slot));
        }
    }

    IEnumerator ApplyPendingLoadNextFrame(int slot)
    {
        // Let every Start() run first (essence, runes, spawn points, sanctuaries).
        yield return null;
        LoadSlot(slot);
    }

    void ResolveReferences()
    {
        if (player == null) player = FindObjectOfType<BainoviaCharacterController>();
        if (dialogueSystem == null) dialogueSystem = FindObjectOfType<DialogueSystem>();
        if (factionSystem == null) factionSystem = FindObjectOfType<FactionSystem>();
        if (inventorySystem == null) inventorySystem = FindObjectOfType<InventorySystem>();
        if (questSystem == null) questSystem = FindObjectOfType<QuestSystem>();
        if (skillTreeSystem == null) skillTreeSystem = FindObjectOfType<SkillTreeSystem>();
        if (spiritCompanionSystem == null) spiritCompanionSystem = FindObjectOfType<SpiritCompanionSystem>();
        if (runeMagicSystem == null) runeMagicSystem = FindObjectOfType<RuneMagicSystem>();
        if (sanctuaries == null || sanctuaries.Length == 0)
            sanctuaries = FindObjectsOfType<SpiritSanctuary>();
    }

    void Update()
    {
        bool blocked = GameMenuUI.IsOpen || GameScreensUI.IsBlocking;
        if (blocked) return;
        if (player != null && !player.IsDead()) sessionPlayTime += Time.unscaledDeltaTime;

        // Developer shortcuts (do not clash with any gameplay control).
        if (Input.GetKeyDown(saveKey) && player != null && !player.IsDead())
            SaveGame();
        if (Input.GetKeyDown(loadKey) && activeSlot > 0 && player != null && !player.IsDead())
        {
            Debug.Log("SaveSystem: quick load slot " + activeSlot);
            RequestLoadAndReload(activeSlot);
        }
    }

    // ---------------------------------------------------------------- save

    /// <summary>Autosave / checkpoint save / F5. Refuses while a screen is open or the hero is dead.</summary>
    public bool SaveGame()
    {
        if (player != null && player.IsDead())
        {
            Debug.Log("SaveSystem: save refused - hero is dead.");
            return false;
        }
        if (GameMenuUI.IsOpen || GameScreensUI.IsBlocking)
        {
            Debug.Log("SaveSystem: save refused - a menu is open.");
            return false;
        }
        return SaveToSlotInternal(activeSlot > 0 ? activeSlot : 1);
    }

    /// <summary>Save button in the pause menu (the pause screen is open on purpose here).</summary>
    public string SaveFromPauseMenu()
    {
        if (player != null && player.IsDead())
        {
            Debug.Log("SaveSystem: pause save refused - hero is dead.");
            return "Cannot save: Kaelar is dead.";
        }
        int slot = activeSlot > 0 ? activeSlot : 1;
        return SaveToSlotInternal(slot) ? "Saved to slot " + slot + "." : "Save to slot " + slot + " failed. See the log.";
    }

    /// <summary>Starts a fresh run in the chosen slot and writes the initial save there.</summary>
    public bool StartNewGame(int slot)
    {
        if (slot < 1 || slot > SlotCount) return false;
        activeSlot = slot;
        sessionPlayTime = 0f;
        Debug.Log("SaveSystem: new game in slot " + slot);
        return SaveToSlotInternal(slot);
    }

    bool SaveToSlotInternal(int slot)
    {
        if (slot < 1 || slot > SlotCount) slot = 1;
        activeSlot = slot;
        string path = SlotPath(slot);
        string tmp = path + ".tmp";
        try
        {
            SaveFile file = BuildSaveFile(slot);
            string json = JsonConvert.SerializeObject(file, Formatting.Indented);
            // Validate the JSON can be read back before touching the real slot.
            var check = JsonConvert.DeserializeObject<SaveFile>(json);
            if (check == null || check.version != CurrentVersion || check.slot != slot)
                throw new Exception("serialized save failed validation");
            Directory.CreateDirectory(GetSaveDirectory());
            File.WriteAllText(tmp, json);
            if (File.Exists(path)) File.Replace(tmp, path, null);
            else File.Move(tmp, path);
            OnGameSaved?.Invoke();
            Debug.Log($"SaveSystem: saved slot {slot} -> {path} (v{file.version}, playTime={sessionPlayTime:F0}s, health={file.health}, runes={(file.runesUnlocked != null ? file.runesUnlocked.Length : 0)}, progress={file.progress})");
            return true;
        }
        catch (Exception e)
        {
            Debug.LogError("SaveSystem: save to slot " + slot + " failed: " + e.Message + " - existing slot file left untouched.");
            try { if (File.Exists(tmp)) File.Delete(tmp); } catch { }
            return false;
        }
    }

    SaveFile BuildSaveFile(int slot)
    {
        var file = new SaveFile();
        file.version = CurrentVersion;
        file.slot = slot;
        file.savedAtUtc = DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture);
        file.playTimeSeconds = sessionPlayTime;
        file.scene = SceneManager.GetActiveScene().name;

        if (player != null)
        {
            Vector3 pos = player.transform.position;
            Vector3 spawn = player.GetSpawnPoint();
            file.posX = pos.x; file.posY = pos.y; file.posZ = pos.z;
            file.spawnX = spawn.x; file.spawnY = spawn.y; file.spawnZ = spawn.z;
            file.checkpointX = spawn.x; file.checkpointY = spawn.y; file.checkpointZ = spawn.z;
            file.health = player.GetCurrentHealth();
            file.shield = player.GetCurrentShield();
            file.rage = player.GetRageMeterValue();
            file.essence = player.GetSpiritEssenceValue();
            file.isTransformed = player.IsTransformed();
            file.isBerserk = player.IsBerserk();
        }

        if (runeMagicSystem != null)
        {
            var runes = new List<string>();
            foreach (var r in runeMagicSystem.GetAvailableRunes()) runes.Add(r.ToString());
            file.runesUnlocked = runes.ToArray();
            file.runeMagic = runeMagicSystem.SaveData();
        }

        file.dialogue = dialogueSystem != null ? dialogueSystem.SaveData() : null;
        file.faction = factionSystem != null ? factionSystem.SaveData() : null;
        file.inventory = inventorySystem != null ? inventorySystem.SaveData() : null;
        file.quest = questSystem != null ? questSystem.SaveData() : null;
        file.skillTree = skillTreeSystem != null ? skillTreeSystem.SaveData() : null;
        file.spiritCompanion = spiritCompanionSystem != null ? spiritCompanionSystem.SaveData() : null;

        if (sanctuaries != null)
        {
            file.sanctuaryStates = new List<SanctuaryState>();
            foreach (SpiritSanctuary san in sanctuaries)
            {
                if (san != null)
                    file.sanctuaryStates.Add(new SanctuaryState { sanctuaryId = san.SanctuaryId, lit = san.IsLit });
            }
        }

        // Encounter / checkpoint state.
        var boss = FindObjectOfType<BossAI>();
        file.bossAlive = boss != null;
        file.bossDefeated = boss == null;

        int questsDone = questSystem != null ? questSystem.GetCompletedQuests().Count : 0;
        int runeCount = file.runesUnlocked != null ? file.runesUnlocked.Length : 0;
        int gold = inventorySystem != null ? inventorySystem.GetGold() : 0;
        int litCount = 0;
        if (file.sanctuaryStates != null) foreach (var s in file.sanctuaryStates) if (s != null && s.lit) litCount++;
        file.progress = $"{questsDone} quests · {runeCount} runes · {gold} gold · {litCount} checkpoints";
        return file;
    }

    // ---------------------------------------------------------------- load

    /// <summary>Loads a slot and restores state. Missing/corrupt files are logged and left untouched.</summary>
    public bool LoadSlot(int slot)
    {
        if (slot < 1 || slot > SlotCount) return false;
        string path = SlotPath(slot);
        if (!File.Exists(path))
        {
            Debug.Log($"SaveSystem: slot {slot} is empty - starting clean.");
            return false;
        }

        SaveFile file;
        try
        {
            string json = File.ReadAllText(path);
            if (string.IsNullOrWhiteSpace(json)) throw new Exception("file is empty");
            file = JsonConvert.DeserializeObject<SaveFile>(json);
            if (file == null) throw new Exception("could not parse JSON");
            if (file.version <= 0 || file.version > CurrentVersion) throw new Exception("unsupported version " + file.version);
            if (float.IsNaN(file.posX) || float.IsNaN(file.posY) || float.IsNaN(file.posZ) ||
                float.IsInfinity(file.posX) || float.IsInfinity(file.posZ))
                throw new Exception("bad hero position");
            if (file.health <= 0) file.health = 1;
        }
        catch (Exception e)
        {
            Debug.LogWarning($"SaveSystem: slot {slot} is corrupt ({e.Message}). Starting clean; the file was left untouched.");
            return false;
        }

        try
        {
            ApplySaveFile(file);
            activeSlot = slot;
            sessionPlayTime = Mathf.Max(0f, file.playTimeSeconds);
            OnGameLoaded?.Invoke();
            Debug.Log($"SaveSystem: loaded slot {slot} <- {path} (v{file.version}, playTime={sessionPlayTime:F0}s, health={file.health}, runes={(file.runesUnlocked != null ? file.runesUnlocked.Length : 0)}, pos=({file.posX:F1},{file.posZ:F1}))");
            return true;
        }
        catch (Exception e)
        {
            Debug.LogWarning($"SaveSystem: slot {slot} could not be applied ({e.Message}). Starting clean; the file was left untouched.");
            return false;
        }
    }

    void ApplySaveFile(SaveFile file)
    {
        if (player != null)
        {
            Vector3 pos = new Vector3(file.posX, file.posY, file.posZ);
            Vector3 spawn = new Vector3(file.spawnX, file.spawnY, file.spawnZ);
            player.LoadTeleport(pos, spawn);
            player.SetHealth(Mathf.Clamp(file.health, 1, player.GetMaxHealthValue()));
            player.SetShield(Mathf.Max(0, file.shield));
            player.SetRageMeter(Mathf.Max(0f, file.rage));
            player.SetTransformationState(file.isTransformed);   // no-op now: transformation removed (compat only)
            player.SetSpiritEssence(Mathf.Max(0, file.essence));
        }

        if (dialogueSystem != null && file.dialogue != null) dialogueSystem.LoadData(file.dialogue);
        if (factionSystem != null && file.faction != null) factionSystem.LoadData(file.faction);
        if (inventorySystem != null && file.inventory != null) inventorySystem.LoadData(file.inventory);
        if (questSystem != null && file.quest != null) questSystem.LoadData(file.quest);
        if (skillTreeSystem != null && file.skillTree != null) skillTreeSystem.LoadData(file.skillTree);
        if (spiritCompanionSystem != null && file.spiritCompanion != null) spiritCompanionSystem.LoadData(file.spiritCompanion);
        if (runeMagicSystem != null && file.runeMagic != null) runeMagicSystem.LoadData(file.runeMagic);

        if (sanctuaries != null && file.sanctuaryStates != null)
        {
            foreach (SpiritSanctuary san in sanctuaries)
            {
                if (san == null) continue;
                foreach (SanctuaryState state in file.sanctuaryStates)
                {
                    if (state != null && state.sanctuaryId == san.SanctuaryId)
                        san.SetLit(state.lit);
                }
            }
        }

        // Reset enemy aggro and the boss encounter so the hero is not dropped into a hit.
        foreach (var ai in FindObjectsByType<EnemyAI>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            if (ai != null) ai.ResetAggro();
        foreach (var boss in FindObjectsByType<BossAI>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            if (boss != null) boss.ResetEncounter();
    }

    // ---------------------------------------------------------------- slot info / delete

    public SlotInfo GetSlotInfo(int slot)
    {
        var info = new SlotInfo { slot = slot, exists = false, corrupt = false, summary = "Slot " + slot + "  —  Empty", savedAtUtc = "" };
        string path = SlotPath(slot);
        if (!File.Exists(path)) return info;
        info.exists = true;
        try
        {
            string json = File.ReadAllText(path);
            if (string.IsNullOrWhiteSpace(json)) throw new Exception("file is empty");
            var file = JsonConvert.DeserializeObject<SaveFile>(json);
            if (file == null || file.version <= 0 || file.version > CurrentVersion) throw new Exception("invalid or unsupported version");
            if (float.IsNaN(file.posX) || float.IsNaN(file.posZ) || float.IsInfinity(file.posX) || float.IsInfinity(file.posZ)) throw new Exception("bad hero position");
            info.corrupt = false;
            info.savedAtUtc = file.savedAtUtc ?? "";
            info.playTimeSeconds = Mathf.Max(0f, file.playTimeSeconds);
            DateTime when;
            string whenText = DateTime.TryParse(file.savedAtUtc, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out when)
                ? when.ToLocalTime().ToString("dd MMM yyyy  HH:mm", CultureInfo.InvariantCulture) : "unknown date";
            int totalMin = Mathf.FloorToInt(info.playTimeSeconds / 60f);
            string played = (totalMin / 60) + "h " + (totalMin % 60).ToString("00") + "m";
            string progress = string.IsNullOrEmpty(file.progress) ? "" : "  —  " + file.progress;
            info.summary = "Slot " + slot + "  —  Played " + played + "  —  Saved " + whenText + progress;
        }
        catch (Exception e)
        {
            info.corrupt = true;
            info.summary = "Slot " + slot + "  —  Corrupt save (cannot load)";
            Debug.LogWarning($"SaveSystem: slot {slot} is corrupt ({e.Message}). It will not be loaded or overwritten.");
        }
        return info;
    }

    public int FindNewestSlot()
    {
        int best = 0;
        DateTime bestTime = DateTime.MinValue;
        for (int s = 1; s <= SlotCount; s++)
        {
            var info = GetSlotInfo(s);
            if (!info.exists || info.corrupt) continue;
            DateTime t;
            if (!DateTime.TryParse(info.savedAtUtc, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out t)) t = DateTime.MinValue;
            if (best == 0 || t > bestTime) { best = s; bestTime = t; }
        }
        return best;
    }

    public bool DeleteSlot(int slot)
    {
        string path = SlotPath(slot);
        if (!File.Exists(path))
        {
            Debug.Log($"SaveSystem: delete skipped - slot {slot} is empty.");
            return false;
        }
        try
        {
            File.Delete(path);
            if (activeSlot == slot) activeSlot = 0;
            Debug.Log($"SaveSystem: deleted slot {slot} ({path})");
            return true;
        }
        catch (Exception e)
        {
            Debug.LogWarning($"SaveSystem: could not delete slot {slot}: {e.Message}");
            return false;
        }
    }

    /// <summary>Reload the scene and load the slot one frame after Start.</summary>
    public void RequestLoadAndReload(int slot)
    {
        pendingLoadSlot = slot;
        GameScreensUI.SkipMainMenuOnNextLoad();
        Time.timeScale = 1f;
        Debug.Log("SaveSystem: loading slot " + slot + " (scene reload)");
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    // ---------------------------------------------------------------- data

    [Serializable]
    public class SaveFile
    {
        public int version;
        public int slot;
        public string savedAtUtc;
        public float playTimeSeconds;
        public string scene;
        public string progress;
        public float posX, posY, posZ;
        public float spawnX, spawnY, spawnZ;
        public float checkpointX, checkpointY, checkpointZ;
        public int health;
        public int shield;
        public float rage;
        public int essence;
        public bool isTransformed;
        public bool isBerserk;
        public string[] runesUnlocked;
        public bool bossAlive;
        public bool bossDefeated;
        public string dialogue;
        public string faction;
        public string inventory;
        public string quest;
        public string skillTree;
        public string spiritCompanion;
        public string runeMagic;
        public List<SanctuaryState> sanctuaryStates;
    }

    [Serializable]
    public class SanctuaryState
    {
        public string sanctuaryId;
        public bool lit;
    }
}
