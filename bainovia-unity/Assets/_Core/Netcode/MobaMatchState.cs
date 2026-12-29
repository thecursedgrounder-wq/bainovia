using System.Collections.Generic;
using UnityEngine;
using Bainovia.Combat;
using Bainovia.Data;
using Bainovia.Heroes;
using Bainovia.UI;

namespace Bainovia.Core
{
    public class MobaMatchState : MonoBehaviour
    {
        public static MobaMatchState Instance;

        public float MatchTime;
        public float MatchTimeLimit = 600f;
        public bool MatchOver;
        public TeamId WinnerTeam;
        public int BlueKills;
        public int RedKills;
        public int BlueTowersFallen;
        public int RedTowersFallen;
        public int BlueGold;
        public int RedGold;
        public float NextBossSpawnTime = MobaMap.BossFirstSpawnSeconds;
        public string CurrentAnnounce = "";
        public float AnnounceTimer;
        public readonly List<string> KillFeed = new List<string>();
        public readonly List<float> KillFeedTimers = new List<float>();

        // Replay events: each entry is "time|event text".
        public readonly List<string> ReplayEvents = new List<string>();

        private void RecordEvent(string text)
        {
            ReplayEvents.Add(MatchTime.ToString("F1") + "|" + text);
        }

        void Awake() { Instance = this; }

        void Update()
        {
            if (!MatchOver)
            {
                MatchTime += Time.deltaTime;
                if (MatchTime >= MatchTimeLimit)
                {
                    EndMatchByTimeLimit();
                }
            }

            if (AnnounceTimer > 0f)
            {
                AnnounceTimer -= Time.deltaTime;
                if (AnnounceTimer <= 0f) CurrentAnnounce = "";
            }

            for (int i = KillFeedTimers.Count - 1; i >= 0; i--)
            {
                KillFeedTimers[i] -= Time.deltaTime;
                if (KillFeedTimers[i] <= 0f)
                {
                    KillFeedTimers.RemoveAt(i);
                    KillFeed.RemoveAt(i);
                }
            }
        }

        private bool _firstBloodShown;
        private string _lastKiller;
        private float _lastKillerTime;

        public void OnHeroKilled(TeamId deadTeam, string deadName, string killerName, TeamId killerTeam)
        {
            RecordEvent(killerName + " killed " + deadName);
            if (killerTeam == TeamId.NorthStormborn) BlueKills++;
            else RedKills++;

            string announce;
            if (!_firstBloodShown)
            {
                _firstBloodShown = true;
                announce = "FIRST BLOOD!";
                try
                {
                    Bainovia.UI.MobaHUDController.SendBotChat(killerName, "First blood!",
                        killerTeam == TeamId.NorthStormborn ? new Color(0.4f, 0.8f, 1f, 1f) : new Color(1f, 0.4f, 0.3f, 1f));
                }
                catch { }
            }
            else if (_lastKiller == killerName && (MatchTime - _lastKillerTime) <= 10f)
            {
                announce = "DOUBLE KILL!";
            }
            else
            {
                announce = $"{killerName} killed {deadName}";
            }
            _lastKiller = killerName;
            _lastKillerTime = MatchTime;

            string line = $"{killerName} killed {deadName}";
            KillFeed.Insert(0, line);

            // Bot chat: send a kill message.
            try
            {
                Bainovia.UI.MobaHUDController.SendBotChat(killerName, "got a kill on " + deadName + "!",
                    killerTeam == TeamId.NorthStormborn ? new Color(0.4f, 0.8f, 1f, 1f) : new Color(1f, 0.4f, 0.3f, 1f));
            }
            catch { }
            KillFeedTimers.Insert(0, 4f);
            if (KillFeed.Count > 4)
            {
                KillFeed.RemoveAt(KillFeed.Count - 1);
                KillFeedTimers.RemoveAt(KillFeedTimers.Count - 1);
            }

            CurrentAnnounce = announce;
            AnnounceTimer = 3f;
        }

        public void OnBossKilled(string bossName)
        {
            RecordEvent(bossName + " slain");
            CurrentAnnounce = $"{bossName} slain!";
            AnnounceTimer = 4f;
            NextBossSpawnTime = MatchTime + MobaMap.BossRespawnSeconds;
        }

        public void OnInhibitorDown(TeamId team, int lane)
        {
            string t = team == TeamId.NorthStormborn ? "Blue" : "Red";
            RecordEvent(t + " inhibitor down (lane " + lane + ")");
            try
            {
                Bainovia.UI.MobaHUDController.SendBotChat(t + " team", t + " inhibitor down in lane " + lane + "!",
                    team == TeamId.NorthStormborn ? new Color(0.4f, 0.8f, 1f, 1f) : new Color(1f, 0.4f, 0.3f, 1f));
            }
            catch { }
            CurrentAnnounce = $"{t} inhibitor down!";
            AnnounceTimer = 4f;
        }

        public void OnCrystalDestroyed(TeamId team)
        {
            MatchOver = true;
            WinnerTeam = team == TeamId.NorthStormborn ? TeamId.SouthSpikslia : TeamId.NorthStormborn;
            string t = team == TeamId.NorthStormborn ? "Blue" : "Red";
            RecordEvent(t + " crystal destroyed - match over");
            // Save replay.
            SaveReplayToFile();
            CurrentAnnounce = $"{t} crystal destroyed!";
            AnnounceTimer = 999f;
        }

        public void EndMatchByTimeLimit()
        {
            if (MatchOver) return;
            MatchOver = true;
            // Winner: more towers standing (fewer fallen), then more kills.
            int blueStanding = 11 - BlueTowersFallen; // 11 towers per side
            int redStanding = 11 - RedTowersFallen;
            if (blueStanding != redStanding)
                WinnerTeam = blueStanding > redStanding ? TeamId.NorthStormborn : TeamId.SouthSpikslia;
            else if (BlueKills != RedKills)
                WinnerTeam = BlueKills > RedKills ? TeamId.NorthStormborn : TeamId.SouthSpikslia;
            else
                WinnerTeam = TeamId.NorthStormborn; // tie-break: blue
            RecordEvent("Time limit reached - match over");
            SaveReplayToFile();
            CurrentAnnounce = "Time limit!";
            AnnounceTimer = 999f;
            try { GameScreensUI.NotifyMatchOver(WinnerTeam == TeamId.NorthStormborn ? "Blue" : "Red", "time"); } catch { }
        }

        public void Surrender(TeamId surrenderingTeam)
        {
            if (MatchOver) return;
            MatchOver = true;
            WinnerTeam = surrenderingTeam == TeamId.NorthStormborn ? TeamId.SouthSpikslia : TeamId.NorthStormborn;
            string t = surrenderingTeam == TeamId.NorthStormborn ? "Blue" : "Red";
            RecordEvent(t + " surrendered");
            SaveReplayToFile();
            CurrentAnnounce = t + " surrendered!";
            AnnounceTimer = 999f;
            try { GameScreensUI.NotifyMatchOver(WinnerTeam == TeamId.NorthStormborn ? "Blue" : "Red", "surrender"); } catch { }
        }

        private void SaveReplayToFile()
        {
            try
            {
                string data = string.Join("\n", ReplayEvents);
                data = "MATCH_REPLAY\n" + data;
                GameSaveSystem.SaveReplay(data);
                Debug.Log("REPLAY: saved " + ReplayEvents.Count + " events");
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("REPLAY: save failed: " + e.Message);
            }
        }
    }
}