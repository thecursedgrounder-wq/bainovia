using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Bainovia.Combat;
using Bainovia.Heroes;
using Bainovia.Core;
using Bainovia.Map;

namespace Bainovia.UI
{
    public class MobaHUDController : MonoBehaviour
    {
        private Text matchClock, blueScore, redScore, kda, cs, gold, bossCd;
        private Text announceText;
        private GameObject announceBanner;
        private Text[] killFeedLines;
        private Slider[] blueHealth, redHealth;
        private Text[] blueLevel, redLevel, blueRespawn, redRespawn;
        private Image[] blueFrame, redFrame;
        private NetworkHeroMotor localHero;
        private float logTimer;
        // Minimap live markers: hero dot + pooled minion dots (map coords
        // [-100,100] map 1:1 to pixels around the 200x200 MinimapPanel centre).
        private RectTransform minimapRt;
        private Image heroDot;
        private Image[] minionDots;
        private const int MinionDotPool = 48;
        private static readonly Color BlueDotColor = new Color(0.35f, 0.80f, 1f, 1f);
        private static readonly Color RedDotColor = new Color(1f, 0.42f, 0.25f, 1f);

        void Start()
        {
            SetupMinimapDots();
            matchClock = FindText("MatchClock");
            blueScore = FindText("BlueScore");
            redScore = FindText("RedScore");
            kda = FindText("KDA");
            cs = FindText("CreepScore");
            gold = FindText("GoldCount");
            bossCd = FindText("BossCountdown");
            announceText = FindText("AnnounceText");
            announceBanner = GameObject.Find("AnnounceBanner");
            if (announceBanner != null) announceBanner.SetActive(false);

            killFeedLines = new Text[4];
            for (int i = 0; i < 4; i++) killFeedLines[i] = FindText("KillFeedLine" + i);

            blueHealth = new Slider[5]; redHealth = new Slider[5];
            blueLevel = new Text[5]; redLevel = new Text[5];
            blueRespawn = new Text[5]; redRespawn = new Text[5];
            blueFrame = new Image[5]; redFrame = new Image[5];
            for (int i = 0; i < 5; i++)
            {
                blueHealth[i] = FindSlider("BlueHealth" + i);
                redHealth[i] = FindSlider("RedHealth" + i);
                blueLevel[i] = FindText("BlueLevel" + i);
                redLevel[i] = FindText("RedLevel" + i);
                blueRespawn[i] = FindText("BlueRespawn" + i);
                redRespawn[i] = FindText("RedRespawn" + i);
                var bf = GameObject.Find("BlueFrame" + i);
                if (bf != null) blueFrame[i] = bf.GetComponent<Image>();
                var rf = GameObject.Find("RedFrame" + i);
                if (rf != null) redFrame[i] = rf.GetComponent<Image>();
            }
        }

        void Update()
        {
            if (localHero == null)
            {
                foreach (var h in FindObjectsByType<NetworkHeroMotor>(FindObjectsSortMode.None))
                {
                    if (h.IsOwner) { localHero = h; break; }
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

                if (announceBanner != null)
                {
                    bool show = !string.IsNullOrEmpty(state.CurrentAnnounce) && state.AnnounceTimer > 0f;
                    if (announceBanner.activeSelf != show) announceBanner.SetActive(show);
                    if (show && announceText != null) announceText.text = state.CurrentAnnounce;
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
            }

            // team frames
            UpdateTeamFrames(TeamId.NorthStormborn, blueHealth, blueLevel, blueRespawn, blueFrame, true);
            UpdateTeamFrames(TeamId.SouthSpikslia, redHealth, redLevel, redRespawn, redFrame, false);
            UpdateMinimapDots();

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
                    Debug.Log("HUD LIVE: t=" + state.MatchTime.ToString("F1") + "s blueKills=" + state.BlueKills + " redKills=" + state.RedKills + " K/D/A=" + kdaStr + " CS=" + csVal + " gold=" + goldVal + " shop=" + shopState);
                }
            }
        }

        private void UpdateTeamFrames(TeamId team, Slider[] healths, Text[] levels, Text[] respawns, Image[] frames, bool blue)
        {
            var heroes = new List<NetworkHeroMotor>();
            foreach (var h in FindObjectsByType<NetworkHeroMotor>(FindObjectsSortMode.None))
                if (h.Team == team) heroes.Add(h);
            // stable order by ObjectId
            heroes.Sort((a, b) => a.NetworkObjectId.CompareTo(b.NetworkObjectId));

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
                    if (levels[i] != null) levels[i].text = "1";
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
                }
                else
                {
                    if (healths[i] != null) healths[i].gameObject.SetActive(false);
                    if (respawns[i] != null) respawns[i].text = "";
                }
            }
        }

        private void SetupMinimapDots()
        {
            var mm = GameObject.Find("MinimapPanel");
            if (mm == null) return;
            minimapRt = mm.GetComponent<RectTransform>();
            if (minimapRt == null) return;
            heroDot = MakeMinimapDot("MinimapHeroDot", new Color(1f, 0.92f, 0.55f, 1f), 8f);
            minionDots = new Image[MinionDotPool];
            for (int i = 0; i < minionDots.Length; i++)
                minionDots[i] = MakeMinimapDot("MinimapMinionDot" + i, BlueDotColor, 4.5f);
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

            int n = 0;
            foreach (var m in FindObjectsByType<LaneMinionUnit>(FindObjectsSortMode.None))
            {
                if (n >= minionDots.Length) break;
                if (m == null || !m.IsAlive) continue;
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
        private Slider FindSlider(string name)
        {
            var go = GameObject.Find(name);
            return go != null ? go.GetComponent<Slider>() : null;
        }
    }
}
