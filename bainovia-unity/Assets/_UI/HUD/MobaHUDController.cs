using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Bainovia.Abilities;
using Bainovia.Combat;
using Bainovia.Heroes;
using Bainovia.Core;
using Bainovia.Map;
using Bainovia.Data;
using Bainovia.Netcode;

namespace Bainovia.UI
{
    public class MobaHUDController : MonoBehaviour
    {
        private Text matchClock, blueScore, redScore, kda, cs, gold, bossCd, campTimer, waveTimer, inhibitorTimer;
        private Text announceText;
        private GameObject announceBanner;
        private float _announceFadeIn;
        private Text[] killFeedLines;
        private Slider[] blueHealth, redHealth;
        private Text[] blueLevel, redLevel, blueRespawn, redRespawn, blueName, redName;
        private Image[] blueFrame, redFrame;
        private NetworkHeroMotor localHero;
        private GameObject deathOverlay;
        private Text deathCountdown;
        private Text deathKiller;
        private float logTimer;
        // Phase 8 kit feed: only drives the existing cooldown-overlay fills
        // (Cooldown0..3 on Q/W/E/R, SpellCD0..1 on D/F) and the mana bar/text.
        // Layout and colours are unchanged.
        private Image[] abilityCooldown;
        private Image[] spellCooldown;
        private Text[] spellKeyText;
        private Text[] abilityKeyText;
        private Text[] abilityCdText;
        private Text[] abilityManaText;
        private Text[] abilityNameText;
        private Text[] spellNameText;
        private Text[] itemTexts;
        private Text heroHealthText;
        private Text heroLevelText;
        private Text heroXpText;
        private Slider manaBar;
        private Text manaText;
        private AbilityCaster localCaster;
        // Minimap live markers: hero dot + pooled minion dots (map coords
        // [-100,100] map 1:1 to pixels around the 200x200 MinimapPanel centre).
        private RectTransform minimapRt;
        private Image[] heroDots;
        private Image cameraBox;
        private Image[] towerDots;
        private Image[] inhibitorDots;
        private Image[] crystalDots;
        private Image[] bossDots;
        private Image[] campDots;
        private RawImage fogOverlay;
        private Texture2D fogTexture;
        private Color32[] fogPixels;
        private float _fogUpdateTimer;
        private float _fogSightTimer;
        private float _fogFrameTimer;
        private static readonly System.Collections.Generic.Dictionary<int, Renderer[]> _rendererCache = new System.Collections.Generic.Dictionary<int, Renderer[]>();
        private static readonly System.Collections.Generic.Dictionary<int, bool> _lastEnemyHeroVisible = new System.Collections.Generic.Dictionary<int, bool>();
        public static int EnemyHeroHideCount;
        private LineRenderer _rangeRing;
        private GameObject _targetMarker;
        // Cached object lists, refreshed periodically to avoid per-frame FindObjectsByType.
        private NetworkHeroMotor[] _cachedHeroes;
        private Bainovia.Map.TowerController[] _cachedTowers;
        private InhibitorController[] _cachedInhibitors;
        private CrystalController[] _cachedCrystals;
        private BossEnemy[] _cachedBosses;
        private CampEnemy[] _cachedCamps;
        private LaneMinionUnit[] _cachedMinions;
        private float _cacheTimer;
        public static float LastAttackRange;
        public static float LastRingRadius;
        public static Vector3 LastMarkedTarget;
        private Image[] wardDots;
        private Image[] laneMarkers;
        private Text tutorialHint;
        private Text countdownText;
        private float countdownTimer = 3f;
        private bool countdownActive = true;
        private float particleCleanupTimer;
        private float spectatorTimer;
        private int _lastChatCount = -1;
        private bool _lastChatOpen;
        private Text chatHistory;
        private readonly List<string> chatMessages = new List<string>();
        private readonly List<Color> chatColors = new List<Color>();
        private static MobaHUDController _instance;
        private Text spectatorList;
        private GameObject replayPanel;
        private Text replayInfo;
        private List<string> replayEvents = new List<string>();
        private float replayTimer;
        private bool replayPlaying;
        private int replayIndex;
        private List<string> savedReplays = new List<string>();
        private int selectedReplay;
        private Text muteIndicator;
        private bool chatOpen;
        private string chatBuffer = "";
        private bool _heroBarsAttached;
        private float tutorialTimer;
        private const int WardSpotCount = 5;
        private Image heroDot;
        private Image pingMarker;
        private float pingTimer;
        public bool PingVisible => pingMarker != null && pingMarker.gameObject.activeSelf;
        public string GetAbilityKeyLetter(int i) => (abilityKeyText != null && i >= 0 && i < abilityKeyText.Length && abilityKeyText[i] != null) ? abilityKeyText[i].text : "";

        public static void SendBotChat(string sender, string message, Color color)
        {
            if (_instance == null) return;
            _instance.chatMessages.Add(sender + ": " + message);
            _instance.chatColors.Add(color);
            if (!AudioManager.IsMuted) AudioManager.Play("ui_click");
            if (_instance.chatMessages.Count > 20)
            {
                _instance.chatMessages.RemoveAt(0);
                _instance.chatColors.RemoveAt(0);
            }
        }
        private Image[] minionDots;
        private const int MinionDotPool = 48;
        private static readonly Color BlueDotColor = new Color(0.35f, 0.80f, 1f, 1f);
        private static readonly Color RedDotColor = new Color(1f, 0.42f, 0.25f, 1f);

        void Start()
        {
            _instance = this;
            KeyBindingRegistry.Register("Chat", KeyCode.Return);
            KeyBindingRegistry.Register("Ping", KeyCode.G);
            KeyBindingRegistry.Register("Toggle Damage Numbers", KeyCode.V);
            SetupMinimapDots();
            killFeedLines = new Text[4];
            blueHealth = new Slider[5]; redHealth = new Slider[5];
            blueLevel = new Text[5]; redLevel = new Text[5];
            blueRespawn = new Text[5]; redRespawn = new Text[5];
            blueName = new Text[5]; redName = new Text[5];
            blueFrame = new Image[5]; redFrame = new Image[5];
            BindHudRefs();
            CreateDeathOverlay();
            SetupChatPanel();
            SetupSpectatorList();
            SetupMuteIndicator();
            SetupReplayViewer();
        }

        private void SetupChatPanel()
        {
            var canvas = FindObjectOfType<Canvas>();
            if (canvas == null) return;
            var go = new GameObject("ChatPanel", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(canvas.transform, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = new Vector2(0f, 0f);
            rt.anchorMax = new Vector2(0f, 0f);
            rt.pivot = new Vector2(0f, 0f);
            rt.anchoredPosition = new Vector2(8f, 8f);
            rt.sizeDelta = new Vector2(320f, 160f);
            var img = go.GetComponent<Image>();
            img.color = new Color(0.04f, 0.06f, 0.11f, 0.7f);
            var txtGo = new GameObject("ChatHistory", typeof(RectTransform), typeof(Text));
            txtGo.transform.SetParent(go.transform, false);
            var txtRt = (RectTransform)txtGo.transform;
            txtRt.anchorMin = Vector2.zero;
            txtRt.anchorMax = Vector2.one;
            txtRt.offsetMin = new Vector2(6f, 6f);
            txtRt.offsetMax = new Vector2(-6f, -6f);
            chatHistory = txtGo.GetComponent<Text>();
            chatHistory.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            chatHistory.fontSize = 12;
            chatHistory.color = new Color(0.85f, 0.9f, 1f, 1f);
            chatHistory.alignment = TextAnchor.LowerLeft;
            chatHistory.horizontalOverflow = HorizontalWrapMode.Wrap;
            chatHistory.verticalOverflow = VerticalWrapMode.Overflow;
            chatHistory.supportRichText = true;
            chatHistory.text = "Press Enter to chat";
        }

        private void SetupMuteIndicator()
        {
            var canvas = FindObjectOfType<Canvas>();
            if (canvas == null) return;
            var go = new GameObject("MuteIndicator", typeof(RectTransform), typeof(Text));
            go.transform.SetParent(canvas.transform, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = new Vector2(1f, 0f);
            rt.anchorMax = new Vector2(1f, 0f);
            rt.pivot = new Vector2(1f, 0f);
            rt.anchoredPosition = new Vector2(-8f, 8f);
            rt.sizeDelta = new Vector2(80f, 24f);
            muteIndicator = go.GetComponent<Text>();
            muteIndicator.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            muteIndicator.fontSize = 14;
            muteIndicator.color = new Color(1f, 0.4f, 0.4f, 1f);
            muteIndicator.alignment = TextAnchor.MiddleRight;
            muteIndicator.text = "";
        }

        private void SetupReplayViewer()
        {
            var canvas = FindObjectOfType<Canvas>();
            if (canvas == null) return;
            replayPanel = new GameObject("ReplayPanel", typeof(RectTransform), typeof(Image));
            replayPanel.transform.SetParent(canvas.transform, false);
            var rt = (RectTransform)replayPanel.transform;
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(400f, 200f);
            var img = replayPanel.GetComponent<Image>();
            img.color = new Color(0.04f, 0.06f, 0.11f, 0.85f);
            var txtGo = new GameObject("ReplayInfo", typeof(RectTransform), typeof(Text));
            txtGo.transform.SetParent(replayPanel.transform, false);
            var txtRt = (RectTransform)txtGo.transform;
            txtRt.anchorMin = Vector2.zero;
            txtRt.anchorMax = Vector2.one;
            txtRt.offsetMin = new Vector2(10f, 10f);
            txtRt.offsetMax = new Vector2(-10f, -10f);
            replayInfo = txtGo.GetComponent<Text>();
            replayInfo.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            replayInfo.fontSize = 13;
            replayInfo.color = new Color(0.85f, 0.9f, 1f, 1f);
            replayInfo.alignment = TextAnchor.UpperLeft;
            replayInfo.horizontalOverflow = HorizontalWrapMode.Wrap;
            replayInfo.verticalOverflow = VerticalWrapMode.Overflow;
            replayInfo.supportRichText = true;
            replayInfo.text = "Replay Viewer\nNo replay loaded.";
            replayPanel.SetActive(false);
        }

        private void SetupSpectatorList()
        {
            var canvas = FindObjectOfType<Canvas>();
            if (canvas == null) return;
            var go = new GameObject("SpectatorList", typeof(RectTransform), typeof(Text));
            go.transform.SetParent(canvas.transform, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = new Vector2(1f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(1f, 1f);
            rt.anchoredPosition = new Vector2(-8f, -8f);
            rt.sizeDelta = new Vector2(200f, 200f);
            spectatorList = go.GetComponent<Text>();
            spectatorList.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            spectatorList.fontSize = 11;
            spectatorList.color = new Color(0.9f, 0.9f, 0.9f, 1f);
            spectatorList.alignment = TextAnchor.UpperRight;
            spectatorList.text = "Spectator (F1)";
        }

        // GameObject.Find only returns ACTIVE objects. A scene can start with the
        // main menu open (HUD hidden), e.g. the -lanedemo capture path, so Start()
        // cannot bind the HUD widgets then; without a retry the clock, boss
        // countdown, KDA/CS/gold and team frame bars stay frozen at their
        // placeholder values. Retry each frame until the HUD becomes active.
        void BindHudRefs()
        {
            matchClock = FindText("MatchClock");
            if (matchClock == null) return;
            blueScore = FindText("BlueScore");
            redScore = FindText("RedScore");
            kda = FindText("KDA");
            cs = FindText("CreepScore");
            gold = FindText("GoldCount");
            itemTexts = new Text[6];
            for (int i = 0; i < 6; i++)
            {
                var go = GameObject.Find("ItemName" + i);
                itemTexts[i] = go != null ? go.GetComponent<Text>() : null;
            }
            manaBar = FindSlider("ManaBar");
            manaText = FindText("ManaText");
            // Hero health number and level text (created at runtime).
            var hb = FindSlider("HealthBar");
            if (hb != null)
            {
                heroHealthText = MakeSlotText(hb.gameObject, "HeroHP", "", 12, TextAnchor.MiddleLeft, new Vector2(0, 0));
                var rt = (RectTransform)heroHealthText.transform;
                rt.anchoredPosition = new Vector2(0, 0);
                rt.sizeDelta = new Vector2(80f, 16f);
            }
            heroLevelText = FindText("LevelText");
            if (heroLevelText == null)
            {
                var canvas = FindObjectOfType<Canvas>();
                if (canvas != null)
                {
                    var go = new GameObject("LevelText", typeof(RectTransform), typeof(Text));
                    go.transform.SetParent(canvas.transform, false);
                    var rt = (RectTransform)go.transform;
                    rt.anchorMin = new Vector2(0.5f, 0f);
                    rt.anchorMax = new Vector2(0.5f, 0f);
                    rt.pivot = new Vector2(0.5f, 0f);
                    rt.anchoredPosition = new Vector2(0, 80f);
                    rt.sizeDelta = new Vector2(60f, 20f);
                    heroLevelText = go.GetComponent<Text>();
                    heroLevelText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                    heroLevelText.fontSize = 14;
                    heroLevelText.color = Color.white;
                    heroLevelText.alignment = TextAnchor.MiddleCenter;
                }
            }
            // XP progress text.
            if (heroXpText == null)
            {
                var canvas = FindObjectOfType<Canvas>();
                if (canvas != null)
                {
                    var go = new GameObject("XpText", typeof(RectTransform), typeof(Text));
                    go.transform.SetParent(canvas.transform, false);
                    var rt = (RectTransform)go.transform;
                    rt.anchorMin = new Vector2(0.5f, 0f);
                    rt.anchorMax = new Vector2(0.5f, 0f);
                    rt.pivot = new Vector2(0.5f, 0f);
                    rt.anchoredPosition = new Vector2(0, 60f);
                    rt.sizeDelta = new Vector2(120f, 16f);
                    heroXpText = go.GetComponent<Text>();
                    heroXpText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                    heroXpText.fontSize = 11;
                    heroXpText.color = Color.white;
                    heroXpText.alignment = TextAnchor.MiddleCenter;
                }
            }
            abilityCooldown = new Image[4];
            abilityKeyText = new Text[4];
            abilityCdText = new Text[4];
            abilityManaText = new Text[4];
            abilityNameText = new Text[4];
            string[] keys = { "Q", "W", "E", "R" };
            for (int i = 0; i < 4; i++)
            {
                var cdGo = GameObject.Find("Cooldown" + i);
                abilityCooldown[i] = cdGo != null ? cdGo.GetComponent<Image>() : null;
                if (cdGo == null) continue;
                // Key letter (top-left).
                abilityKeyText[i] = MakeSlotText(cdGo, "Key", keys[i], 14, TextAnchor.UpperLeft, new Vector2(4, -2));
                // Cooldown seconds (center).
                abilityCdText[i] = MakeSlotText(cdGo, "Cd", "", 16, TextAnchor.MiddleCenter, Vector2.zero);
                // Mana cost (bottom).
                abilityManaText[i] = MakeSlotText(cdGo, "Mana", "", 11, TextAnchor.LowerCenter, new Vector2(0, 4));
                // Ability name (from scene slot).
                var nameGo = GameObject.Find("AbilityName" + i);
                abilityNameText[i] = nameGo != null ? nameGo.GetComponent<Text>() : null;
            }
            spellCooldown = new Image[2];
            spellKeyText = new Text[2];
            spellNameText = new Text[2];
            string[] spellKeys = { "1", "2" };
            for (int i = 0; i < 2; i++)
            {
                var cdGo = GameObject.Find("SpellCD" + i);
                spellCooldown[i] = cdGo != null ? cdGo.GetComponent<Image>() : null;
                if (cdGo != null)
                {
                    spellKeyText[i] = MakeSlotText(cdGo, "Key", spellKeys[i], 14, TextAnchor.UpperLeft, new Vector2(4, -2));
                    var nameGo = GameObject.Find("SpellName" + i);
                    spellNameText[i] = nameGo != null ? nameGo.GetComponent<Text>() : null;
                }
            }
            bossCd = FindText("BossCountdown");
        campTimer = FindText("CampTimer");
        waveTimer = FindText("WaveTimer");
        inhibitorTimer = FindText("InhibitorTimer");
            announceText = FindText("AnnounceText");
            announceBanner = GameObject.Find("AnnounceBanner");
            if (announceBanner != null) announceBanner.SetActive(false);

            for (int i = 0; i < 4; i++) killFeedLines[i] = FindText("KillFeedLine" + i);

            for (int i = 0; i < 5; i++)
            {
                blueHealth[i] = FindSlider("BlueHealth" + i);
                redHealth[i] = FindSlider("RedHealth" + i);
                blueLevel[i] = FindText("BlueLevel" + i);
                redLevel[i] = FindText("RedLevel" + i);
                blueRespawn[i] = FindText("BlueRespawn" + i);
                redRespawn[i] = FindText("RedRespawn" + i);
                blueName[i] = FindText("BlueName" + i);
                redName[i] = FindText("RedName" + i);
                var bf = GameObject.Find("BlueFrame" + i);
                blueFrame[i] = bf != null ? bf.GetComponent<Image>() : null;
                var rf = GameObject.Find("RedFrame" + i);
                redFrame[i] = rf != null ? rf.GetComponent<Image>() : null;
            }
        }

        void CreateDeathOverlay()
        {
            var canvas = GetComponentInParent<Canvas>();
            if (canvas == null) canvas = FindAnyObjectByType<Canvas>();
            if (canvas == null) return;
            deathOverlay = new GameObject("DeathOverlay");
            deathOverlay.transform.SetParent(canvas.transform, false);
            var rt = deathOverlay.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            var img = deathOverlay.AddComponent<Image>();
            img.color = new Color(0f, 0f, 0f, 0.6f);
            img.raycastTarget = false;
            deathOverlay.SetActive(false);

            var cdGo = new GameObject("DeathCountdown");
            cdGo.transform.SetParent(deathOverlay.transform, false);
            var cdRt = cdGo.AddComponent<RectTransform>();
            cdRt.anchorMin = new Vector2(0.5f, 0.5f); cdRt.anchorMax = new Vector2(0.5f, 0.5f);
            cdRt.sizeDelta = new Vector2(400, 60);
            deathCountdown = cdGo.AddComponent<Text>();
            deathCountdown.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            deathCountdown.fontSize = 32; deathCountdown.alignment = TextAnchor.MiddleCenter;
            deathCountdown.color = Color.white;
            deathCountdown.text = "";

            var kGo = new GameObject("DeathKiller");
            kGo.transform.SetParent(deathOverlay.transform, false);
            var kRt = kGo.AddComponent<RectTransform>();
            kRt.anchorMin = new Vector2(0.5f, 0.6f); kRt.anchorMax = new Vector2(0.5f, 0.6f);
            kRt.sizeDelta = new Vector2(400, 40);
            deathKiller = kGo.AddComponent<Text>();
            deathKiller.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            deathKiller.fontSize = 20; deathKiller.alignment = TextAnchor.MiddleCenter;
            deathKiller.color = new Color(1f, 0.4f, 0.4f);
            deathKiller.text = "";
        }

        void Update()
        {
            if (matchClock == null) BindHudRefs();
            if (localHero != null) HeroHealthBar.LocalHero = localHero;
            // Refresh cached object lists periodically.
            _cacheTimer -= Time.deltaTime;
            if (_cacheTimer <= 0f || _cachedHeroes == null)
            {
                _cachedHeroes = FindObjectsByType<NetworkHeroMotor>(FindObjectsSortMode.None);
                _cachedTowers = FindObjectsByType<Bainovia.Map.TowerController>(FindObjectsSortMode.None);
                _cachedInhibitors = FindObjectsByType<InhibitorController>(FindObjectsSortMode.None);
                _cachedCrystals = FindObjectsByType<CrystalController>(FindObjectsSortMode.None);
                _cachedBosses = FindObjectsByType<BossEnemy>(FindObjectsSortMode.None);
                _cachedCamps = FindObjectsByType<CampEnemy>(FindObjectsSortMode.None);
                _cachedMinions = FindObjectsByType<LaneMinionUnit>(FindObjectsSortMode.None);
                _cacheTimer = 1.0f;
            }
            // Death overlay.
            if (localHero == null)
            {
                var heroes = _cachedHeroes ?? FindObjectsByType<NetworkHeroMotor>(FindObjectsSortMode.None);
                foreach (var h in heroes)
                {
                    if (h.gameObject.activeInHierarchy && !h.gameObject.name.Contains("Bot")) { localHero = h; break; }
                }
                if (localHero == null && heroes.Length > 0) localHero = heroes[0];
            }
            if (deathOverlay != null)
            {
                bool dead = localHero != null && !localHero.IsAlive;
                deathOverlay.SetActive(dead);
                if (dead && deathCountdown != null)
                {
                    float rem = localHero.RespawnRemaining;
                    deathCountdown.text = $"Respawn in {Mathf.CeilToInt(rem)}";
                    if (deathKiller != null)
                    {
                        string killer = "Unknown";
                        var heroes = _cachedHeroes ?? FindObjectsByType<NetworkHeroMotor>(FindObjectsSortMode.None);
                        foreach (var h in heroes)
                            if (h.NetworkObjectId == localHero.LastAttackerId) { killer = h.gameObject.name; break; }
                        deathKiller.text = $"Killed by {killer}";
                    }
                }
            }
            // Attach world-space health bars to heroes once.
            if (!_heroBarsAttached)
            {
                var heroes = _cachedHeroes ?? FindObjectsByType<NetworkHeroMotor>(FindObjectsSortMode.None);
                foreach (var h in heroes)
                {
                    if (h.GetComponent<HeroHealthBar>() == null)
                        h.gameObject.AddComponent<HeroHealthBar>();
                }
                if (heroes.Length > 0) _heroBarsAttached = true;
            }
            // Tutorial hint card on first match.
            if (tutorialHint == null)
            {
                var canvas = FindObjectOfType<Canvas>();
                if (canvas != null)
                {
                    var go = new GameObject("TutorialHint", typeof(RectTransform), typeof(Text));
                    go.transform.SetParent(canvas.transform, false);
                    var rt = (RectTransform)go.transform;
                    rt.anchorMin = new Vector2(0.5f, 0.5f);
                    rt.anchorMax = new Vector2(0.5f, 0.5f);
                    rt.pivot = new Vector2(0.5f, 0.5f);
                    rt.anchoredPosition = new Vector2(0f, 120f);
                    rt.sizeDelta = new Vector2(520f, 60f);
                    tutorialHint = go.GetComponent<Text>();
                    tutorialHint.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                    tutorialHint.fontSize = 16;
                    tutorialHint.color = new Color(1f, 0.95f, 0.6f, 1f);
                    tutorialHint.alignment = TextAnchor.MiddleCenter;
                    tutorialHint.text = $"Difficulty: {GameDifficulty.Current}. Follow the minions down a lane. Move WASD - attack auto - Q/E/R/F abilities, 1/2 spells - P shop - B recall - Esc pause\nObjective: push towers, destroy inhibitors, break the enemy crystal";
                    if (PlayerPrefs.GetInt("bn.tutorialshown", 0) == 1)
                    {
                        tutorialHint.gameObject.SetActive(false);
                        tutorialTimer = 0f;
                    }
                    else
                    {
                        tutorialTimer = 30f;
                        PlayerPrefs.SetInt("bn.tutorialshown", 1);
                        PlayerPrefs.Save();
                    }
                }
            }
            if (tutorialHint != null && tutorialTimer > 0f)
            {
                tutorialTimer -= Time.deltaTime;
                if (tutorialTimer <= 0f)
                {
                    tutorialHint.gameObject.SetActive(false);
                }
            }

            // Match start countdown.
            if (countdownText == null)
            {
                var canvas = FindObjectOfType<Canvas>();
                if (canvas != null)
                {
                    var go = new GameObject("CountdownText", typeof(RectTransform), typeof(Text));
                    go.transform.SetParent(canvas.transform, false);
                    var rt = (RectTransform)go.transform;
                    rt.anchorMin = new Vector2(0.5f, 0.5f);
                    rt.anchorMax = new Vector2(0.5f, 0.5f);
                    rt.pivot = new Vector2(0.5f, 0.5f);
                    rt.anchoredPosition = new Vector2(0f, 150f);
                    rt.sizeDelta = new Vector2(200f, 100f);
                    countdownText = go.GetComponent<Text>();
                    countdownText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                    countdownText.fontSize = 64;
                    countdownText.color = new Color(1f, 0.95f, 0.3f, 1f);
                    countdownText.alignment = TextAnchor.MiddleCenter;
                    countdownText.text = "3";
                    // Lock controls during countdown.
                    var heroes = _cachedHeroes ?? FindObjectsByType<NetworkHeroMotor>(FindObjectsSortMode.None);
                    foreach (var h in heroes)
                        h.SetControlLocked(true);
                }
            }
            if (countdownActive && countdownText != null)
            {
                countdownTimer -= Time.deltaTime;
                if (countdownTimer > 2f)
                    countdownText.text = "3";
                else if (countdownTimer > 1f)
                    countdownText.text = "2";
                else if (countdownTimer > 0f)
                    countdownText.text = "1";
                else if (countdownTimer > -1f)
                {
                    countdownText.text = "GO!";
                    if (countdownTimer <= 0f && countdownTimer > -0.1f)
                    {
                        // Unlock controls once.
                        var heroes = _cachedHeroes ?? FindObjectsByType<NetworkHeroMotor>(FindObjectsSortMode.None);
                        foreach (var h in heroes)
                            h.SetControlLocked(false);
                    }
                }
                else
                {
                    countdownText.gameObject.SetActive(false);
                    countdownActive = false;
                }
            }
            // Chat toggle and send.
            if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
            {
                if (!chatOpen)
                {
                    chatOpen = true;
                    chatBuffer = "";
                }
                else
                {
                    if (!string.IsNullOrEmpty(chatBuffer))
                    {
                        chatMessages.Add("You: " + chatBuffer);
                        chatColors.Add(new Color(0.4f, 0.8f, 1f, 1f));
                        if (chatMessages.Count > 20) { chatMessages.RemoveAt(0); chatColors.RemoveAt(0); }
                        if (!AudioManager.IsMuted) AudioManager.Play("ui_click");
                        chatBuffer = "";
                    }
                    chatOpen = false;
                }
            }
            if (chatOpen)
            {
                string input = Input.inputString;
                foreach (char c in input)
                {
                    if (c == '\b')
                    {
                        if (chatBuffer.Length > 0) chatBuffer = chatBuffer.Substring(0, chatBuffer.Length - 1);
                    }
                    else if (c == '\n' || c == '\r') { }
                    else { chatBuffer += c; }
                }
            }
            if (chatHistory != null && (chatOpen || _lastChatOpen != chatOpen || _lastChatCount != chatMessages.Count))
            {
                _lastChatOpen = chatOpen;
                _lastChatCount = chatMessages.Count;
                // Build display with sender colours (rich text).
                string display = "";
                for (int i = 0; i < chatMessages.Count; i++)
                {
                    if (i > 0) display += "\n";
                    Color c = i < chatColors.Count ? chatColors[i] : Color.white;
                    string hex = ColorUtility.ToHtmlStringRGB(c);
                    display += "<color=#" + hex + ">" + chatMessages[i] + "</color>";
                }
                if (chatOpen) display += (display.Length > 0 ? "\n" : "") + "> " + chatBuffer;
                chatHistory.text = string.IsNullOrEmpty(display) ? "Press Enter to chat" : display;
            }
            else if (chatHistory != null && chatOpen)
            {
                // Update buffer line while typing without full rebuild.
                // (no-op: buffer already shown; skip to save alloc)
            }

            // Replay viewer toggle (R key).
            if (Input.GetKeyDown(KeyCode.R) && replayPanel != null)
            {
                bool show = !replayPanel.activeSelf;
                replayPanel.SetActive(show);
                if (show)
                {
                    // Load replay list from files.
                    savedReplays.Clear();
                    string[] files = GameSaveSystem.ListReplays();
                    foreach (string f in files)
                    {
                        savedReplays.Add(System.IO.Path.GetFileName(f));
                    }
                    if (savedReplays.Count == 0)
                    {
                        savedReplays.Add("last.replay");
                    }
                    selectedReplay = 0;
                    replayEvents.Clear();
                    string data = GameSaveSystem.LoadReplay();
                    if (string.IsNullOrEmpty(data))
                    {
                        replayInfo.text = "Replay Viewer\nNo replay saved.\n[Up/Down] Select [Enter] Load";
                    }
                    else
                    {
                        string[] lines = data.Split('\n');
                        foreach (string line in lines)
                        {
                            if (!string.IsNullOrEmpty(line) && !line.StartsWith("MATCH_REPLAY"))
                                replayEvents.Add(line);
                        }
                        replayTimer = 0f;
                        replayIndex = 0;
                        replayPlaying = false;
                        replayInfo.text = "Replay Viewer (paused)\nReplays: " + savedReplays.Count + "\n[Up/Down] Select [Enter] Load [Space] Play";
                    }
                }
                else
                {
                    replayPlaying = false;
                }
            }
            // Replay picker: Up/Down select, Enter load.
            if (replayPanel != null && replayPanel.activeSelf)
            {
                if (Input.GetKeyDown(KeyCode.UpArrow))
                {
                    selectedReplay = Mathf.Max(0, selectedReplay - 1);
                }
                if (Input.GetKeyDown(KeyCode.DownArrow))
                {
                    selectedReplay = Mathf.Min(savedReplays.Count - 1, selectedReplay + 1);
                }
                if (Input.GetKeyDown(KeyCode.Return) && savedReplays.Count > 0)
                {
                    string name = savedReplays[selectedReplay];
                    string data = GameSaveSystem.LoadReplayByName(name);
                    if (!string.IsNullOrEmpty(data))
                    {
                        replayEvents.Clear();
                        string[] lines = data.Split('\n');
                        foreach (string line in lines)
                        {
                            if (!string.IsNullOrEmpty(line) && !line.StartsWith("MATCH_REPLAY"))
                                replayEvents.Add(line);
                        }
                        replayTimer = 0f;
                        replayIndex = 0;
                        replayPlaying = false;
                    }
                }
            }
            // Replay step controls.
            if (replayPanel != null && replayPanel.activeSelf)
            {
                if (Input.GetKeyDown(KeyCode.RightArrow))
                {
                    replayIndex = Mathf.Min(replayIndex + 1, replayEvents.Count - 1);
                    if (replayIndex >= 0 && replayIndex < replayEvents.Count)
                    {
                        string[] parts = replayEvents[replayIndex].Split('|');
                        if (parts.Length >= 2) float.TryParse(parts[0], out replayTimer);
                    }
                }
                if (Input.GetKeyDown(KeyCode.LeftArrow))
                {
                    replayIndex = Mathf.Max(replayIndex - 1, 0);
                    if (replayIndex >= 0 && replayIndex < replayEvents.Count)
                    {
                        string[] parts = replayEvents[replayIndex].Split('|');
                        if (parts.Length >= 2) float.TryParse(parts[0], out replayTimer);
                    }
                }
            }
            // Replay speed keys when panel is open.
            if (replayPanel != null && replayPanel.activeSelf)
            {
                if (Input.GetKeyDown(KeyCode.Alpha1)) { GameSaveSystem.SetReplaySpeed(1f); }
                if (Input.GetKeyDown(KeyCode.Alpha2)) { GameSaveSystem.SetReplaySpeed(2f); }
                if (Input.GetKeyDown(KeyCode.Alpha3)) { GameSaveSystem.SetReplaySpeed(4f); }
                if (Input.GetKeyDown(KeyCode.Space)) { replayPlaying = !replayPlaying; }
            }

            // Replay playback / paused display.
            if (replayPanel != null && replayPanel.activeSelf && replayEvents.Count > 0)
            {
                if (replayPlaying)
                {
                    replayTimer += Time.unscaledDeltaTime * GameSaveSystem.ReplaySpeed;
                }
                // Show events up to replayTimer (or up to replayIndex when paused).
                string display = "Replay (" + (replayPlaying ? "playing" : "paused") + ")\n";
                int shown = 0;
                int limit = replayPlaying ? replayEvents.Count : replayIndex + 1;
                for (int i = 0; i < Mathf.Min(limit, replayEvents.Count); i++)
                {
                    string ev = replayEvents[i];
                    string[] parts = ev.Split('|');
                    if (parts.Length >= 2)
                    {
                        float t = 0f;
                        float.TryParse(parts[0], out t);
                        if (replayPlaying && t > replayTimer) break;
                        display += "[" + parts[0] + "s] " + parts[1] + "\n";
                        shown++;
                    }
                }
                if (shown == 0) display += "Waiting for first event...\n";
                display += "\n[Space] Play/Pause [Left/Right] Step [1/2/3] Speed";
                replayInfo.text = display;
                return;
            }
            // Mute indicator update.
            if (muteIndicator != null)
            {
                muteIndicator.text = AudioManager.IsMuted ? "MUTED (M)" : "";
            }

            // Spectator player list update (throttled to cut per-frame string alloc).
            spectatorTimer -= Time.deltaTime;
            if (spectatorList != null && spectatorTimer <= 0f)
            {
                spectatorTimer = 0.5f;
                var cachedHeroes = _cachedHeroes ?? FindObjectsByType<NetworkHeroMotor>(FindObjectsSortMode.None);
                int heroes = cachedHeroes.Length;
                // Show real player stats in spectator list.
            string list = "Spectator (F1)\n";
            var rig = FindAnyObjectByType<MobaCameraRig>();
            if (rig != null && !string.IsNullOrEmpty(rig.FollowName))
            {
                list = "Following: " + rig.FollowName + " (Esc = free cam)\n" + list;
            }
            foreach (var h in cachedHeroes)
            {
                if (h == null) continue;
                string name = h.gameObject.name;
                float hp = h.CurrentHealth;
                float maxHp = h.MaxHealth;
                int lvl = h.Level;
                list += $"{name} Lv{lvl} HP {hp:F0}/{maxHp:F0}\n";
            }
            spectatorList.text = list;
            }

            // Particle cleanup.
            particleCleanupTimer -= Time.deltaTime;
            if (particleCleanupTimer <= 0f)
            {
                particleCleanupTimer = 2f;
                foreach (var ps in FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None))
                {
                    if (ps != null && !ps.IsAlive()) Destroy(ps.gameObject);
                }
            }
                            if (localHero == null)
                {
                    foreach (var h in FindObjectsByType<NetworkHeroMotor>(FindObjectsSortMode.None))
                    {
                        if (h.IsOwner) { localHero = h; break; }
                    }
                    if (localHero == null)
                    {
                        foreach (var h in FindObjectsByType<NetworkHeroMotor>(FindObjectsSortMode.None))
                        {
                            if (h.gameObject.activeInHierarchy && !h.gameObject.name.Contains("Bot") && h.gameObject.name.StartsWith(HeroSelectUI.SelectedHero))
                            { localHero = h; break; }
                        }
                        if (localHero == null)
                        {
                            foreach (var h in FindObjectsByType<NetworkHeroMotor>(FindObjectsSortMode.None))
                            {
                                if (h.gameObject.activeInHierarchy && !h.gameObject.name.Contains("Bot"))
                                { localHero = h; break; }
                            }
                        }
                    }
                    if (localHero == null)
                    {
                        var all = FindObjectsByType<NetworkHeroMotor>(FindObjectsSortMode.None);
                        if (all.Length > 0) localHero = all[0];
                    }
                }

            var state = MobaMatchState.Instance;
            if (state != null)
            {
                if (matchClock != null)
                {
                    int t = Mathf.FloorToInt(state.MatchTime);
                    matchClock.text = $"{t / 60:00}:{t % 60:00}";
                }
                if (blueScore != null) blueScore.text = state.BlueKills.ToString();
                if (redScore != null) redScore.text = state.RedKills.ToString();

                if (bossCd != null)
                {
                    float rem = Mathf.Max(0f, state.NextBossSpawnTime - state.MatchTime);
                    bossCd.text = $"Boss {Mathf.FloorToInt(rem / 60):0}:{Mathf.FloorToInt(rem) % 60:00}";
                }
                if (campTimer != null)
                {
                    float nextCamp = float.MaxValue;
                    foreach (var c in (_cachedCamps ?? FindObjectsByType<CampEnemy>(FindObjectsSortMode.None)))
                    {
                        if (!c.IsAlive && c.RespawnAt < nextCamp) nextCamp = c.RespawnAt;
                    }
                    if (nextCamp == float.MaxValue) campTimer.text = "Camps clear";
                    else
                    {
                        float rem = Mathf.Max(0f, nextCamp - Time.time);
                        campTimer.text = $"Camps {Mathf.FloorToInt(rem / 60):0}:{Mathf.FloorToInt(rem) % 60:00}";
                    }
                }
                if (waveTimer != null)
                {
                    float nextWave;
                    if (state.MatchTime < 10f) nextWave = 10f;
                    else nextWave = 10f + 30f * (Mathf.Floor((state.MatchTime - 10f) / 30f) + 1f);
                    float rem = Mathf.Max(0f, nextWave - state.MatchTime);
                    waveTimer.text = $"Wave {Mathf.FloorToInt(rem / 60):0}:{Mathf.FloorToInt(rem) % 60:00}";
                }
                if (inhibitorTimer != null)
                {
                    float nextInh = float.MaxValue;
                    foreach (var inh in (_cachedInhibitors ?? FindObjectsByType<InhibitorController>(FindObjectsSortMode.None)))
                    {
                        if (!inh.IsAlive && inh.RespawnAt < nextInh) nextInh = inh.RespawnAt;
                    }
                    if (nextInh == float.MaxValue) inhibitorTimer.text = "Inh clear";
                    else
                    {
                        float rem = Mathf.Max(0f, nextInh - Time.time);
                        inhibitorTimer.text = $"Inh {Mathf.FloorToInt(rem / 60):0}:{Mathf.FloorToInt(rem) % 60:00}";
                    }
                }

                if (announceBanner != null)
                {
                    bool show = !string.IsNullOrEmpty(state.CurrentAnnounce) && state.AnnounceTimer > 0f;
                    if (announceBanner.activeSelf != show)
                    {
                        announceBanner.SetActive(show);
                        if (show) _announceFadeIn = 0f;
                    }
                    if (show)
                    {
                        _announceFadeIn = Mathf.Min(1f, _announceFadeIn + Time.deltaTime * 4f);
                        float fadeOut = Mathf.Clamp01(state.AnnounceTimer / 0.4f);
                        float alpha = _announceFadeIn * fadeOut;
                        var cg = announceBanner.GetComponent<CanvasGroup>();
                        if (cg != null) cg.alpha = alpha;
                        else
                        {
                            var img = announceBanner.GetComponent<Image>();
                            if (img != null) { var c = img.color; c.a = 0.92f * alpha; img.color = c; }
                        }
                        if (announceText != null) announceText.text = state.CurrentAnnounce;
                    }
                }

                for (int i = 0; i < 4; i++)
                {
                    if (killFeedLines[i] == null) continue;
                    if (i < state.KillFeed.Count)
                        killFeedLines[i].text = state.KillFeed[i];
                    else
                        killFeedLines[i].text = "";
                }
            }

            if (localHero != null)
            {
                if (kda != null) kda.text = $"{localHero.Kills}/{localHero.Deaths}/{localHero.Assists}";
                if (cs != null) cs.text = $"CS {localHero.CS}";
                if (gold != null) gold.text = $"{localHero.Gold} g";
                if (itemTexts != null && localHero != null)
                {
                    var items = localHero.Items;
                    for (int i = 0; i < 6; i++)
                    {
                        if (itemTexts[i] == null) continue;
                        string name = (items != null && i < items.Count) ? items[i] : "";
                        // Show single letter if name present.
                        itemTexts[i].text = string.IsNullOrEmpty(name) ? "" : (name.Length <= 3 ? name : name.Substring(0, 1));
                    }
                }
                UpdateKitFeed();
            }

            // team frames
            UpdateTeamFrames(TeamId.NorthStormborn, blueHealth, blueLevel, blueRespawn, blueFrame, blueName, true);
            UpdateTeamFrames(TeamId.SouthSpikslia, redHealth, redLevel, redRespawn, redFrame, redName, false);
            UpdateFogOfWar();
            UpdateMinimapDots();
            UpdateCombatVisuals();
            // Minimap ping on G key: pick a spot via cursor raycast to ground.
            if (Input.GetKeyDown(KeyCode.G))
            {
                Vector3 pingWorld = localHero != null ? localHero.transform.position : Vector3.zero;
                if (Camera.main != null)
                {
                    Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
                    Plane ground = new Plane(Vector3.up, Vector3.zero);
                    if (ground.Raycast(ray, out float dist))
                        pingWorld = ray.GetPoint(dist);
                }
                if (pingMarker != null && minimapRt != null)
                {
                    pingMarker.gameObject.SetActive(true);
                    pingTimer = 3f;
                    pingMarker.rectTransform.anchoredPosition = WorldToMinimap(pingWorld);
                }
                // Record ping for bots.
                PingState.Target = pingWorld;
                PingState.Team = localHero != null ? localHero.Team : TeamId.NorthStormborn;
                PingState.TimeSet = Time.time;
                // World marker.
                var wm = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                wm.name = "PingWorld";
                wm.transform.position = pingWorld + Vector3.up * 0.5f;
                wm.transform.localScale = Vector3.one * 1.5f;
                var mr = wm.GetComponent<MeshRenderer>();
                if (mr != null) mr.material.color = new Color(1f, 0.3f, 0.3f, 0.8f);
                Destroy(wm.GetComponent<Collider>());
                Destroy(wm, 3f);
            }
            if (pingTimer > 0f)
            {
                pingTimer -= Time.deltaTime;
                if (pingTimer <= 0f && pingMarker != null) pingMarker.gameObject.SetActive(false);
            }

            // maptest logging every 15s for 60s
            if (state != null && !state.MatchOver)
            {
                logTimer += Time.deltaTime;
                if (logTimer >= 15f && state.MatchTime <= 60f)
                {
                    logTimer = 0f;
                    string shopState = ShopPanelUI.Instance != null && ShopPanelUI.Instance.IsOpen ? "open" : "closed";
                    string kdaStr = localHero != null ? (localHero.Kills + "/" + localHero.Deaths + "/" + localHero.Assists) : "-";
                    int csVal = localHero != null ? localHero.CS : 0;
                    int goldVal = localHero != null ? localHero.Gold : 0;

                }
            }
        }

        // Phase 8: rune energy text/bar + Q/W/E/R and D/F cooldown overlays.
        private void UpdateKitFeed()
        {
            float maxMana = Mathf.Max(1f, localHero.MaxMana);
            float mana = Mathf.Clamp(localHero.Mana, 0f, maxMana);
            if (manaBar != null) manaBar.value = mana / maxMana;
            if (manaText != null) manaText.text = $"MP {Mathf.FloorToInt(mana)} / {Mathf.FloorToInt(maxMana)}";
            if (heroHealthText != null && localHero != null)
                heroHealthText.text = $"HP {Mathf.FloorToInt(localHero.CurrentHealth)} / {Mathf.FloorToInt(localHero.MaxHealth)}";
            if (heroLevelText != null && localHero != null)
                heroLevelText.text = $"Lv {localHero.Level}";
            if (heroXpText != null && localHero != null)
                heroXpText.text = $"XP {localHero.Xp} / {localHero.XpNeeded}";


            if (abilityCooldown == null || spellCooldown == null) return;
            if (localCaster == null || localCaster.gameObject != localHero.gameObject)
                localCaster = localHero.GetComponent<AbilityCaster>();
            if (localCaster == null) return;
            for (int i = 0; i < 4; i++)
            {
                int slot = (int)AbilityCaster.HudAbilitySlots[i];
                if (abilityCooldown[i] != null)
                {
                    float cdRem = localCaster.GetCooldownRemaining(slot);
                    abilityCooldown[i].fillAmount = localCaster.GetCooldownFraction(slot);
                    // Grey out when on cooldown or mana too low.
                    bool onCd = cdRem > 0f;
                    float manaCost = localCaster.GetManaCost(slot);
                    bool lowMana = localHero.Mana < manaCost;
                    bool equipped = localCaster.IsSlotEquipped(slot);
                    Color c = abilityCooldown[i].color;
                    // Flash red briefly when a cast was rejected on this slot.
                    if (localCaster.LastRejectedSlot == slot && Time.unscaledTime - localCaster.LastRejectedTime < 0.35f)
                        c = new Color(1f, 0.2f, 0.2f, 1f);
                    else if (!equipped || onCd || lowMana)
                        c.a = 0.35f;
                    else
                        c.a = 1f;
                    abilityCooldown[i].color = c;
                }
                // Update text: cooldown seconds and mana cost.
                if (abilityCdText[i] != null)
                {
                    float cdRem2 = localCaster.GetCooldownRemaining(slot);
                    abilityCdText[i].text = cdRem2 > 0.05f ? Mathf.CeilToInt(cdRem2).ToString() : "";
                }
                if (abilityManaText[i] != null)
                {
                    abilityManaText[i].text = localCaster.GetManaCost(slot) > 0 ? ((int)localCaster.GetManaCost(slot)).ToString() : "";
                }
                if (abilityNameText[i] != null)
                {
                    abilityNameText[i].text = localCaster.GetAbilityId(slot);
                }
            }
            for (int i = 0; i < 2; i++)
            {
                if (spellCooldown[i] != null)
                    spellCooldown[i].fillAmount = localCaster.GetCooldownFraction((int)AbilityCaster.HudSpellSlots[i]);
            }
        }

        private void UpdateTeamFrames(TeamId team, Slider[] healths, Text[] levels, Text[] respawns, Image[] frames, Text[] names, bool blue)
        {
            var heroes = new List<NetworkHeroMotor>();
            foreach (var h in FindObjectsByType<NetworkHeroMotor>(FindObjectsSortMode.None))
                if (h.Team == team) heroes.Add(h);
            // your own champion first, then stable by ObjectId
            heroes.Sort((a, b) =>
            {
                bool aLocal = (localHero != null && a == localHero);
                bool bLocal = (localHero != null && b == localHero);
                if (aLocal != bLocal) return aLocal ? -1 : 1;
                return a.NetworkObjectId.CompareTo(b.NetworkObjectId);
            });

            for (int i = 0; i < 5; i++)
            {
                if (i < heroes.Count)
                {
                    var h = heroes[i];
                    if (healths[i] != null)
                    {
                        healths[i].value = h.MaxHealth > 0f ? Mathf.Clamp01(h.CurrentHealth / h.MaxHealth) : 0f;
                        healths[i].gameObject.SetActive(true);
                    }
                    if (levels[i] != null) levels[i].text = "Lv" + h.Level;
                    if (names[i] != null) names[i].text = h.gameObject.name;
                    if (respawns[i] != null)
                    {
                        if (!h.IsAlive)
                        {
                            float rem = h.RespawnRemaining;
                            respawns[i].text = rem > 0f ? $"Respawn {Mathf.CeilToInt(rem)}s" : "Dead";
                        }
                        else
                        {
                            respawns[i].text = "";
                        }
                    }
                    if (frames[i] != null)
                    {
                        var c = frames[i].color;
                        c.a = h.IsAlive ? 1f : 0.4f;
                        frames[i].color = c;
                    }
                    if (names[i] != null)
                    {
                        names[i].color = h.IsAlive ? new Color(0.85f, 0.92f, 1f, 1f) : new Color(0.5f, 0.5f, 0.5f, 0.8f);
                    }
                    if (levels[i] != null)
                    {
                        levels[i].color = h.IsAlive ? new Color(1f, 0.85f, 0.3f, 1f) : new Color(0.5f, 0.5f, 0.5f, 0.8f);
                    }
                }
                else
                {
                    if (healths[i] != null) healths[i].gameObject.SetActive(false);
                    if (respawns[i] != null) respawns[i].text = "";
                }
            }
        }


        public bool MinimapFoggedEnemyDotHidden()
        {
            if (localHero == null || heroDots == null) return true;
            var heroes = _cachedHeroes ?? FindObjectsByType<NetworkHeroMotor>(FindObjectsSortMode.None);
            int hi = 0;
            foreach (var h in heroes)
            {
                if (hi >= heroDots.Length) break;
                var dot = heroDots[hi++];
                if (dot == null || h == null) continue;
                if (localHero != null && h.Team != localHero.Team && !MobaFogOfWar.IsVisible(h.transform.position))
                {
                    if (dot.gameObject.activeSelf) return false;
                }
            }
            return true;
        }

        public int ActiveTowerDotCount
        {
            get
            {
                if (towerDots == null) return 0;
                int c = 0;
                foreach (var d in towerDots) if (d != null && d.gameObject.activeSelf) c++;
                return c;
            }
        }
        public Vector2 WorldToMinimap(Vector3 world)
        {
            // Map coords [-100,100] -> pixels around 200x200 minimap centre.
            float x = (world.x / 100f) * (minimapRt != null ? minimapRt.sizeDelta.x * 0.5f : 100f);
            float y = (world.z / 100f) * (minimapRt != null ? minimapRt.sizeDelta.y * 0.5f : 100f);
            return new Vector2(x, y);
        }

        private void SetupMinimapDots()
        {
            var mm = GameObject.Find("MinimapPanel");
            if (mm == null) return;
            minimapRt = mm.GetComponent<RectTransform>();
            if (minimapRt == null) return;
            // Fog overlay (drawn under markers).
            var fogGo = new GameObject("MinimapFog", typeof(RectTransform), typeof(RawImage));
            fogGo.transform.SetParent(minimapRt, false);
            fogGo.transform.SetAsFirstSibling();
            var fogRt = (RectTransform)fogGo.transform;
            fogRt.anchorMin = Vector2.zero;
            fogRt.anchorMax = Vector2.one;
            fogRt.offsetMin = Vector2.zero;
            fogRt.offsetMax = Vector2.zero;
            fogOverlay = fogGo.GetComponent<RawImage>();
            fogOverlay.raycastTarget = false;
            fogTexture = new Texture2D(100, 100, TextureFormat.RGBA32, false);
            fogTexture.filterMode = FilterMode.Bilinear;
            fogTexture.wrapMode = TextureWrapMode.Clamp;
            fogPixels = new Color32[100 * 100];
            fogOverlay.texture = fogTexture;
            heroDot = MakeMinimapDot("MinimapHeroDot", new Color(1f, 0.92f, 0.55f, 1f), 8f);
            pingMarker = MakeMinimapDot("MinimapPing", new Color(1f, 0.3f, 0.3f, 1f), 10f);
            if (pingMarker != null) pingMarker.gameObject.SetActive(false);
            minionDots = new Image[MinionDotPool];
            for (int i = 0; i < minionDots.Length; i++)
                minionDots[i] = MakeMinimapDot("MinimapMinionDot" + i, BlueDotColor, 4.5f);
            // Ward spots: fixed gray dots on the minimap.
            wardDots = new Image[WardSpotCount];
            Vector2[] wardSpots = { new Vector2(-40f, 20f), new Vector2(40f, -20f), new Vector2(0f, 0f), new Vector2(-20f, -40f), new Vector2(20f, 40f) };
            for (int i = 0; i < wardDots.Length; i++)
            {
                wardDots[i] = MakeMinimapDot("MinimapWardSpot" + i, new Color(0.6f, 0.6f, 0.6f, 0.6f), 5f);
                if (wardDots[i] != null && i < wardSpots.Length)
                {
                    wardDots[i].rectTransform.anchoredPosition = wardSpots[i];
                    wardDots[i].gameObject.SetActive(true);
                }
            }
            // Lane markers on minimap.
            laneMarkers = new Image[3];
            Vector2[] laneMid = { new Vector2(-40f, 42f), new Vector2(0f, 0f), new Vector2(42f, -40f) };
            for (int i = 0; i < 3; i++)
            {
                laneMarkers[i] = MakeMinimapDot("MinimapLane" + i, new Color(1f, 1f, 0.4f, 0.7f), 6f);
                if (laneMarkers[i] != null)
                {
                    laneMarkers[i].rectTransform.anchoredPosition = laneMid[i];
                    laneMarkers[i].gameObject.SetActive(true);
                }
            }
            // Hero dots for all 10 heroes.
            heroDots = new Image[10];
            for (int i = 0; i < heroDots.Length; i++)
                heroDots[i] = MakeMinimapDot("MinimapHeroDotAll" + i, BlueDotColor, 6f);
            // Camera view box.
            var cbGo = new GameObject("MinimapCameraBox", typeof(RectTransform), typeof(Image));
            cbGo.transform.SetParent(minimapRt, false);
            cameraBox = cbGo.GetComponent<Image>();
            cameraBox.color = new Color(1f, 1f, 1f, 0.25f);
            var cbRt = cbGo.GetComponent<RectTransform>();
            cbRt.sizeDelta = new Vector2(20f, 20f);
            // Structure/camp/boss pools.
            towerDots = new Image[20];
            for (int i = 0; i < towerDots.Length; i++) towerDots[i] = MakeMinimapDot("MMTower" + i, new Color(0.8f, 0.8f, 0.8f, 1f), 5f);
            inhibitorDots = new Image[6];
            for (int i = 0; i < inhibitorDots.Length; i++) inhibitorDots[i] = MakeMinimapDot("MMInh" + i, new Color(0.9f, 0.9f, 0.3f, 1f), 6f);
            crystalDots = new Image[2];
            for (int i = 0; i < crystalDots.Length; i++) crystalDots[i] = MakeMinimapDot("MMCrystal" + i, new Color(1f, 1f, 1f, 1f), 8f);
            bossDots = new Image[2];
            for (int i = 0; i < bossDots.Length; i++) bossDots[i] = MakeMinimapDot("MMBoss" + i, new Color(0.8f, 0.3f, 0.9f, 1f), 7f);
            campDots = new Image[12];
            for (int i = 0; i < campDots.Length; i++) campDots[i] = MakeMinimapDot("MMCamp" + i, new Color(0.5f, 0.9f, 0.5f, 1f), 4f);
            // Minimap camera control.
            if (minimapRt != null && minimapRt.GetComponent<MinimapCameraController>() == null)
                minimapRt.gameObject.AddComponent<MinimapCameraController>();
        }

        private Image MakeMinimapDot(string dotName, Color col, float size)
        {
            var go = new GameObject(dotName, typeof(RectTransform), typeof(Image));
            var rt = (RectTransform)go.transform;
            rt.SetParent(minimapRt, false);
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(size, size);
            var img = go.GetComponent<Image>();
            img.color = col;
            img.raycastTarget = false;
            go.SetActive(false);
            return img;
        }

        private void UpdateStructureDots<T>(Image[] dots, T[] objs, System.Func<T, bool> alive, System.Func<T, Color> color, System.Func<T, Vector3> pos, System.Func<T, bool> visible = null) where T : Component
        {
            if (dots == null) return;
            int i = 0;
            foreach (var o in objs)
            {
                if (i >= dots.Length) break;
                var dot = dots[i++];
                if (dot == null) continue;
                if (o == null) { if (dot.gameObject.activeSelf) dot.gameObject.SetActive(false); continue; }
                if (!alive(o)) { if (dot.gameObject.activeSelf) dot.gameObject.SetActive(false); continue; }
                if (visible != null && !visible(o)) { if (dot.gameObject.activeSelf) dot.gameObject.SetActive(false); continue; }
                if (!dot.gameObject.activeSelf) dot.gameObject.SetActive(true);
                dot.rectTransform.anchoredPosition = new Vector2(pos(o).x, pos(o).z);
                dot.color = color(o);
            }
            for (int j = i; j < dots.Length; j++)
                if (dots[j] != null && dots[j].gameObject.activeSelf) dots[j].gameObject.SetActive(false);
        }

        private void UpdateCombatVisuals()
        {
            if (localHero == null) return;
            // Toggle damage numbers.
            if (Input.GetKeyDown(KeyCode.V)) CombatVisuals.DamageNumbersEnabled = !CombatVisuals.DamageNumbersEnabled;
            // Create range ring once.
            if (_rangeRing == null)
            {
                var go = new GameObject("AttackRangeRing");
                _rangeRing = go.AddComponent<LineRenderer>();
                _rangeRing.useWorldSpace = true;
                _rangeRing.loop = true;
                _rangeRing.positionCount = 32;
                _rangeRing.startWidth = 0.05f;
                _rangeRing.endWidth = 0.05f;
                var mat = new Material(Shader.Find("Sprites/Default"));
                mat.color = new Color(1f, 1f, 1f, 0.4f);
                _rangeRing.material = mat;
                _rangeRing.startColor = new Color(1f, 1f, 1f, 0.4f);
                _rangeRing.endColor = new Color(1f, 1f, 1f, 0.4f);
            }
            if (_targetMarker == null)
            {
                _targetMarker = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                _targetMarker.name = "TargetMarker";
                var r = _targetMarker.GetComponent<Renderer>();
                if (r != null) r.material.color = new Color(1f, 0.3f, 0.3f, 0.9f);
                var col = _targetMarker.GetComponent<Collider>();
                if (col != null) Destroy(col);
                _targetMarker.transform.localScale = new Vector3(0.8f, 0.8f, 0.8f);
            }
            // Update ring.
            float radius = MobaMap.HeroAttackRange;
            LastAttackRange = MobaMap.HeroAttackRange;
            LastRingRadius = radius;
            Vector3 center = localHero.transform.position;
            for (int i = 0; i < 32; i++)
            {
                float a = (float)i / 32f * Mathf.PI * 2f;
                _rangeRing.SetPosition(i, center + new Vector3(Mathf.Cos(a) * radius, 0.05f, Mathf.Sin(a) * radius));
            }
            // Find nearest valid enemy in range.
            IDamageable best = null;
            Vector3 bestPos = Vector3.zero;
            float bestDist = radius;
            foreach (var h in (_cachedHeroes ?? FindObjectsByType<NetworkHeroMotor>(FindObjectsSortMode.None)))
            {
                if (h == localHero || !h.IsAlive || h.Team == localHero.Team) continue;
                float d = Vector3.Distance(center, h.transform.position);
                if (d > radius || d > bestDist) continue;
                best = h; bestPos = h.transform.position; bestDist = d;
            }
            foreach (var m in (_cachedMinions ?? FindObjectsByType<LaneMinionUnit>(FindObjectsSortMode.None)))
            {
                if (!m.IsAlive || m.Team == localHero.Team) continue;
                float d = Vector3.Distance(center, m.transform.position);
                if (d > radius || d > bestDist) continue;
                best = m; bestPos = m.transform.position; bestDist = d;
            }
            foreach (var c in (_cachedCamps ?? FindObjectsByType<CampEnemy>(FindObjectsSortMode.None)))
            {
                if (!c.IsAlive || c.Team == localHero.Team) continue;
                float d = Vector3.Distance(center, c.transform.position);
                if (d > radius || d > bestDist) continue;
                best = c; bestPos = c.transform.position; bestDist = d;
            }
            LastMarkedTarget = best != null ? bestPos : Vector3.zero;
            if (best != null)
            {
                _targetMarker.SetActive(true);
                _targetMarker.transform.position = bestPos + new Vector3(0f, 1f, 0f);
            }
            else
            {
                _targetMarker.SetActive(false);
            }
            // Probe hook: print range and marker target once.
            if (!_printedRangeCheck)
            {
                _printedRangeCheck = true;

            }
        }

        private bool _printedRangeCheck;

        private void UpdateFogOfWar()
        {
            if (localHero == null) return;
            _fogFrameTimer -= Time.deltaTime;
            if (_fogFrameTimer > 0f) return;
            _fogFrameTimer = 0.1f;
            // Throttle sight rebuild to ~10 Hz to keep it cheap.
            _fogSightTimer -= Time.deltaTime;
            if (_fogSightTimer <= 0f)
            {
                _fogSightTimer = 0.1f;
                MobaFogOfWar.RebuildSight(localHero.Team);
            }
            // Own and enemy visibility.
            var heroes = _cachedHeroes ?? FindObjectsByType<NetworkHeroMotor>(FindObjectsSortMode.None);
            foreach (var h in heroes)
            {
                if (h == null) continue;
                if (h == localHero || h.Team == localHero.Team) { SetRenderersVisible(h.gameObject, true); continue; }
                bool vis = MobaFogOfWar.IsVisible(h.transform.position);
                int hid = h.GetHashCode();
                bool wasVis = _lastEnemyHeroVisible.TryGetValue(hid, out var wv) && wv;
                if (wasVis && !vis) EnemyHeroHideCount++;
                _lastEnemyHeroVisible[hid] = vis;
                SetRenderersVisible(h.gameObject, vis);
            }
            var minions = _cachedMinions ?? FindObjectsByType<LaneMinionUnit>(FindObjectsSortMode.None);
            foreach (var m in minions)
            {
                if (m == null) continue;
                if (m.Team == localHero.Team) { SetRenderersVisible(m.gameObject, true); continue; }
                SetRenderersVisible(m.gameObject, MobaFogOfWar.IsVisible(m.transform.position));
            }
            var camps = _cachedCamps ?? FindObjectsByType<CampEnemy>(FindObjectsSortMode.None);
            foreach (var c in camps)
            {
                if (c == null) continue;
                SetRenderersVisible(c.gameObject, MobaFogOfWar.IsVisible(c.transform.position));
            }
            var bosses = _cachedBosses ?? FindObjectsByType<BossEnemy>(FindObjectsSortMode.None);
            foreach (var b in bosses)
            {
                if (b == null) continue;
                SetRenderersVisible(b.gameObject, MobaFogOfWar.IsVisible(b.transform.position));
            }
            // Fog texture (throttled).
            _fogUpdateTimer -= Time.deltaTime;
            if (_fogUpdateTimer <= 0f && fogTexture != null && fogPixels != null)
            {
                _fogUpdateTimer = 0.5f;
                int w = fogTexture.width; int h = fogTexture.height;
                for (int y = 0; y < h; y++)
                {
                    for (int x = 0; x < w; x++)
                    {
                        // world coords: pixel (x,y) -> world ( (x/(w-1))*200-100, (y/(h-1))*200-100 )
                        float wx = (x / (float)(w - 1)) * 200f - 100f;
                        float wz = (y / (float)(h - 1)) * 200f - 100f;
                        bool vis = MobaFogOfWar.IsVisible(new Vector3(wx, 0f, wz));
                        fogPixels[y * w + x] = vis ? new Color32(0, 0, 0, 0) : new Color32(0, 0, 0, 150);
                    }
                }
                fogTexture.SetPixels32(fogPixels);
                fogTexture.Apply(false);
            }
        }

        private static readonly System.Collections.Generic.Dictionary<int, bool> _lastVisibleState = new System.Collections.Generic.Dictionary<int, bool>();
        private static void SetRenderersVisible(GameObject go, bool visible)
        {
            if (go == null) return;
            int id = go.GetHashCode();
            if (_lastVisibleState.TryGetValue(id, out var last) && last == visible) return;
            _lastVisibleState[id] = visible;
            if (!_rendererCache.TryGetValue(id, out var rends))
            {
                rends = go.GetComponentsInChildren<Renderer>(true);
                _rendererCache[id] = rends;
            }
            for (int i = 0; i < rends.Length; i++)
                if (rends[i] != null) rends[i].enabled = visible;
        }

        private void UpdateMinimapDots()
        {
            // The HUD is hidden behind the play/menu screens at Start(), so the
            // minimap may not be findable yet in Start(): retry until it is.
            if (minimapRt == null || heroDot == null || minionDots == null)
            {
                SetupMinimapDots();
                if (minimapRt == null || heroDot == null || minionDots == null) return;
            }
            bool showHero = localHero != null && localHero.IsAlive;
            if (heroDot.gameObject.activeSelf != showHero) heroDot.gameObject.SetActive(showHero);
            if (showHero)
            {
                Vector3 hp = localHero.transform.position;
                heroDot.rectTransform.anchoredPosition = new Vector2(hp.x, hp.z);
            }
            // All hero dots.
            if (heroDots != null)
            {
                var heroes = _cachedHeroes ?? FindObjectsByType<NetworkHeroMotor>(FindObjectsSortMode.None);
                int hi = 0;
                foreach (var h in heroes)
                {
                    if (hi >= heroDots.Length) break;
                    var dot = heroDots[hi++];
                    if (dot == null) continue;
                    bool isEnemy = localHero != null && h.Team != localHero.Team;
                    if (isEnemy && !MobaFogOfWar.IsVisible(h.transform.position))
                    {
                        if (dot.gameObject.activeSelf) dot.gameObject.SetActive(false);
                        continue;
                    }
                    if (!dot.gameObject.activeSelf) dot.gameObject.SetActive(true);
                    dot.rectTransform.anchoredPosition = new Vector2(h.transform.position.x, h.transform.position.z);
                    Color c = (h.Team == TeamId.NorthStormborn) ? BlueDotColor : RedDotColor;
                    if (localHero != null && h == localHero) c = new Color(1f, 1f, 1f, 1f);
                    if (!h.IsAlive) { c.a = 0.35f; }
                    dot.color = c;
                }
                for (int i = hi; i < heroDots.Length; i++)
                    if (heroDots[i] != null && heroDots[i].gameObject.activeSelf) heroDots[i].gameObject.SetActive(false);
            }
            // Camera view box.
            if (cameraBox != null && Camera.main != null)
            {
                Vector3 camFocus = Camera.main.transform.position;
                if (cameraBox != null) cameraBox.rectTransform.anchoredPosition = new Vector2(camFocus.x, camFocus.z);
            }
            // Towers.
            UpdateStructureDots(towerDots, _cachedTowers, (o) => o.IsAlive, (o) => o.Team == TeamId.NorthStormborn ? BlueDotColor : RedDotColor, (o) => o.transform.position, (o) => o.Team == (localHero != null ? localHero.Team : TeamId.NorthStormborn) || MobaFogOfWar.IsVisible(o.transform.position));
            // Inhibitors.
            UpdateStructureDots(inhibitorDots, _cachedInhibitors, (o) => o.IsAlive, (o) => o.Team == TeamId.NorthStormborn ? BlueDotColor : RedDotColor, (o) => o.transform.position, (o) => o.Team == (localHero != null ? localHero.Team : TeamId.NorthStormborn) || MobaFogOfWar.IsVisible(o.transform.position));
            // Crystals.
            UpdateStructureDots(crystalDots, _cachedCrystals, (o) => o.IsAlive, (o) => o.Team == TeamId.NorthStormborn ? BlueDotColor : RedDotColor, (o) => o.transform.position, (o) => o.Team == (localHero != null ? localHero.Team : TeamId.NorthStormborn) || MobaFogOfWar.IsVisible(o.transform.position));
            // Bosses.
            UpdateStructureDots(bossDots, _cachedBosses, (o) => o.IsAlive, (o) => new Color(0.8f, 0.3f, 0.9f, 1f), (o) => o.transform.position, (o) => MobaFogOfWar.IsVisible(o.transform.position));
            // Camps.
            UpdateStructureDots(campDots, _cachedCamps, (o) => o.IsAlive, (o) => new Color(0.5f, 0.9f, 0.5f, 1f), (o) => o.transform.position, (o) => MobaFogOfWar.IsVisible(o.transform.position));

            int n = 0;
            foreach (var m in FindObjectsByType<LaneMinionUnit>(FindObjectsSortMode.None))
            {
                if (n >= minionDots.Length) break;
                if (m == null || !m.IsAlive) continue;
                if (localHero != null && m.Team != localHero.Team && !MobaFogOfWar.IsVisible(m.transform.position)) continue;
                Vector3 p = m.transform.position;
                var dot = minionDots[n++];
                if (!dot.gameObject.activeSelf) dot.gameObject.SetActive(true);
                dot.rectTransform.anchoredPosition = new Vector2(p.x, p.z);
                dot.color = m.Team == TeamId.NorthStormborn ? BlueDotColor : RedDotColor;
            }
            for (int i = n; i < minionDots.Length; i++)
                if (minionDots[i].gameObject.activeSelf) minionDots[i].gameObject.SetActive(false);
        }

        private Text FindText(string name)
        {
            var go = GameObject.Find(name);
            return go != null ? go.GetComponent<Text>() : null;
        }
        private Text MakeSlotText(GameObject parent, string name, string text, int size, TextAnchor anchor, Vector2 pos)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent.transform, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(50f, 20f);
            var t = go.GetComponent<Text>();
            t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            t.fontSize = size;
            t.color = Color.white;
            t.alignment = anchor;
            t.text = text;
            t.raycastTarget = false;
            return t;
        }
        private Slider FindSlider(string name)
        {
            var go = GameObject.Find(name);
            return go != null ? go.GetComponent<Slider>() : null;
        }
    }
}
