using System.Collections.Generic;
using UnityEngine;
using Bainovia.Combat;
using Bainovia.Data;
using Bainovia.Heroes;

namespace Bainovia.Core
{
    public class MobaMatchState : MonoBehaviour
    {
        public static MobaMatchState Instance;

        public float MatchTime;
        public bool MatchOver;
        public int BlueKills;
        public int RedKills;
        public float NextBossSpawnTime = MobaMap.BossFirstSpawnSeconds;
        public string CurrentAnnounce = "";
        public float AnnounceTimer;
        public readonly List<string> KillFeed = new List<string>();
        public readonly List<float> KillFeedTimers = new List<float>();

        void Awake() { Instance = this; }

        void Update()
        {
            if (!MatchOver)
                MatchTime += Time.deltaTime;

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
            if (killerTeam == TeamId.NorthStormborn) BlueKills++;
            else RedKills++;

            string announce;
            if (!_firstBloodShown)
            {
                _firstBloodShown = true;
                announce = "FIRST BLOOD!";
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
            CurrentAnnounce = $"{bossName} slain!";
            AnnounceTimer = 4f;
            NextBossSpawnTime = MatchTime + MobaMap.BossRespawnSeconds;
        }

        public void OnInhibitorDown(TeamId team, int lane)
        {
            string t = team == TeamId.NorthStormborn ? "Blue" : "Red";
            CurrentAnnounce = $"{t} inhibitor down!";
            AnnounceTimer = 4f;
        }

        public void OnCrystalDestroyed(TeamId team)
        {
            MatchOver = true;
            string t = team == TeamId.NorthStormborn ? "Blue" : "Red";
            CurrentAnnounce = $"{t} crystal destroyed!";
            AnnounceTimer = 999f;
        }
    }
}