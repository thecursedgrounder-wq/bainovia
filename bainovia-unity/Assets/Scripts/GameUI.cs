using UnityEngine;
using UnityEngine.UI;
using Bainovia.Heroes;

/// <summary>
/// Game UI - Manages all HUD elements and menus
/// </summary>
public class GameUI : MonoBehaviour
{
    // MOBA mode: the scene has no legacy ARPG player; the HUD reads the
    // networked hero spawned by MatchBootstrap instead.
    private NetworkHeroMotor heroMotor;
    private bool mobaHud;

    [Header("Health UI")]
    public Slider healthBar;
    public Text healthText;

    [Header("Spirit Essence UI")]
    public Slider spiritBar;
    public Text spiritText;

    [Header("Rage Meter UI")]
    public Slider rageBar;
    public Text rageText;
    public GameObject berserkIndicator;

    [Header("Spirit Shield UI")]
    public Slider shieldBar;
    public Text shieldText;

    [Header("Rune Cooldown UI")]
    public Image[] runeCooldownImages;
    public Text[] runeCooldownTexts;

    [Header("Quest UI")]
    public GameObject questPanel;
    public Text questTitle;
    public Text questDescription;
    public Text questObjectiveText;
    public Slider questProgress;

    [Header("References")]
    public BainoviaCharacterController player;
    public RuneMagicSystem runeSystem;
    public QuestSystem questSystem;

    static Sprite whiteSprite;
    static Sprite WhiteSprite
    {
        get
        {
            if (whiteSprite == null)
            {
                var tex = Texture2D.whiteTexture;
                whiteSprite = Sprite.Create(tex, new Rect(0f, 0f, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
                whiteSprite.name = "RuntimeWhiteUISprite";
            }
            return whiteSprite;
        }
    }

    void Start()
    {
        if (player == null)
            player = FindObjectOfType<BainoviaCharacterController>();

        if (runeSystem == null)
            runeSystem = FindObjectOfType<RuneMagicSystem>();

        if (questSystem == null)
            questSystem = FindObjectOfType<QuestSystem>();

        if (player == null)
            heroMotor = FindObjectOfType<NetworkHeroMotor>();
        mobaHud = player == null;
        if (mobaHud)
        {
            // Legacy ARPG systems are gone in the MOBA scene: no quests, no rune
            // cooldowns, no spirit/rage/shield sources. Hide what has no data and
            // label the rest honestly instead of showing stale 100% bars.
            if (questPanel != null) questPanel.SetActive(false);
            if (spiritText != null) spiritText.text = "SP —";
            if (rageText != null) rageText.text = "Rage —";
            if (shieldText != null) shieldText.text = "Shield —";
            if (berserkIndicator != null) berserkIndicator.SetActive(false);
        }

        // Image.Type.Filled ignores fillAmount without a sprite (it falls back to
        // a full quad), which made resource bars look stuck/full. Give every bar
        // fill a runtime white sprite so Slider.fillAmount renders correctly.
        EnsureBarVisual(healthBar);
        EnsureBarVisual(spiritBar);
        EnsureBarVisual(rageBar);
        EnsureBarVisual(shieldBar);
        EnsureBarVisual(questProgress);

        AddBuildWatermark();
    }

    static void EnsureBarVisual(Slider bar)
    {
        if (bar == null || bar.fillRect == null) return;
        var img = bar.fillRect.GetComponent<Image>();
        if (img == null) return;
        if (img.sprite == null) img.sprite = WhiteSprite;
        img.type = Image.Type.Filled;
        img.fillMethod = Image.FillMethod.Horizontal;
        img.fillOrigin = 0;
    }

    void AddBuildWatermark()
    {
        var go = new GameObject("BuildWatermark", typeof(RectTransform), typeof(Text));
        var rt = (RectTransform)go.transform;
        rt.SetParent(transform, false);
        rt.anchorMin = new Vector2(1f, 0f);
        rt.anchorMax = new Vector2(1f, 0f);
        rt.pivot = new Vector2(1f, 0f);
        rt.anchoredPosition = new Vector2(-16f, 12f);
        rt.sizeDelta = new Vector2(240f, 20f);
        var t = go.GetComponent<Text>();
        t.text = $"BAINOVIA v{Application.version}";
        t.fontSize = 12;
        t.alignment = TextAnchor.MiddleRight;
        t.color = new Color(0.78f, 0.86f, 1f, 0.38f);
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (font != null) t.font = font;
        go.transform.SetAsLastSibling();
    }

    void Update()
    {
        UpdateHealthUI();
        UpdateSpiritEssenceUI();
        UpdateRageMeterUI();
        UpdateShieldUI();
        UpdateRuneCooldownUI();
        UpdateQuestUI();
    }

    void UpdateHealthUI()
    {
        if (healthBar == null) return;

        float healthPercent;
        if (player != null)
        {
            healthPercent = player.GetHealthPercent();
        }
        else
        {
            // MOBA hero: spawned a few frames after the scene loads.
            if (heroMotor == null) heroMotor = FindObjectOfType<NetworkHeroMotor>();
            if (heroMotor == null) return;
            healthPercent = heroMotor.MaxHealth > 0f ? Mathf.Clamp01(heroMotor.CurrentHealth / heroMotor.MaxHealth) : 0f;
        }
        healthBar.value = healthPercent;

        if (healthText != null)
        {
            healthText.text = $"HP {Mathf.Round(healthPercent * 100)}%";
        }
    }

    void UpdateSpiritEssenceUI()
    {
        if (runeSystem == null || spiritBar == null) return;

        float spiritPercent = runeSystem.GetSpiritEssencePercent();
        spiritBar.value = spiritPercent;

        if (spiritText != null)
        {
            spiritText.text = $"SP {Mathf.Round(spiritPercent * 100)}%";
        }
    }

    void UpdateRageMeterUI()
    {
        if (player == null || rageBar == null) return;

        float ragePercent = player.GetRageMeterPercent();
        rageBar.value = ragePercent;

        if (rageText != null)
        {
            rageText.text = $"Rage {Mathf.Round(ragePercent * 100)}%";
        }

        if (berserkIndicator != null)
        {
            berserkIndicator.SetActive(player.IsBerserk());
        }
    }

    void UpdateShieldUI()
    {
        if (player == null || shieldBar == null) return;

        float shieldPercent = player.GetShieldPercent();
        shieldBar.value = shieldPercent;

        if (shieldText != null)
        {
            shieldText.text = $"Shield {Mathf.Round(shieldPercent * 100)}%";
        }
    }

    void UpdateRuneCooldownUI()
    {
        if (runeSystem == null) return;

        var availableRunes = runeSystem.GetAvailableRunes();
        for (int i = 0; i < runeCooldownImages.Length && i < availableRunes.Count; i++)
        {
            RuneMagicSystem.RuneType runeType = availableRunes[i];
            float cooldown = runeSystem.GetRuneCooldown(runeType);
            float maxCooldown = runeSystem.GetRuneCooldownMax(runeType);

            if (runeCooldownImages[i] != null)
            {
                runeCooldownImages[i].fillAmount = cooldown > 0 ? cooldown / maxCooldown : 0f;
            }

            if (runeCooldownTexts[i] != null)
            {
                runeCooldownTexts[i].text = cooldown > 0 ? Mathf.Ceil(cooldown).ToString() : "";
            }
        }
    }

    void UpdateQuestUI()
    {
        if (questSystem == null || questPanel == null) return;

        var activeQuests = questSystem.GetActiveQuests();

        if (activeQuests.Count > 0)
        {
            QuestSystem.Quest currentQuest = activeQuests[0];
            float progress = questSystem.GetQuestProgress(currentQuest.questId);

            if (questTitle != null)
                questTitle.text = currentQuest.questName;

            if (questDescription != null)
                questDescription.text = currentQuest.description;

            if (questObjectiveText != null)
                questObjectiveText.text = questSystem.GetObjectiveText(currentQuest.questId);

            if (questProgress != null)
                questProgress.value = progress;

            questPanel.SetActive(true);
        }
        else
        {
            questPanel.SetActive(false);
        }
    }

    public void ShowQuestPanel()
    {
        if (questPanel != null)
            questPanel.SetActive(true);
    }

    public void HideQuestPanel()
    {
        if (questPanel != null)
            questPanel.SetActive(false);
    }
}
