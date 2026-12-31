using System;
using System.Collections;
using FishNet.Managing;
using FishNet.Object;
using UnityEngine;
using Bainovia.Abilities;
using Bainovia.Combat;
using Bainovia.Data;
using Bainovia.Heroes;
using Bainovia.Map;
using Bainovia.Core;

namespace Bainovia.Netcode
{
    /// <summary>
    /// Smallest runnable hook for the MOBA lane: starts a local FishNet server,
    /// spawns the server objects (hero, towers, wave spawners) and, with
    /// -lanedemo, parks the main camera on the lane for a capture.
    /// </summary>
    public sealed class MatchBootstrap : MonoBehaviour
    {
        public static bool PracticeMode { get; set; }
        [Serializable]
        public struct ServerSpawn
        {
            public NetworkObject Prefab;
            public Vector3 Position;
            public Vector3 Euler;
        }

        [SerializeField] private NetworkManager _networkManager;
        [SerializeField] private ServerSpawn[] _serverSpawns = new ServerSpawn[0];
        [SerializeField] private Vector3 _laneDemoCameraPosition = new Vector3(0f, 72f, -66f);
        [SerializeField] private Vector3 _laneDemoCameraLookAt = new Vector3(0f, 0f, 0f);
        // Mid-lane camera at the central bridge: ~45 deg down, 48 m from target,
        // frames lane action + turrets + river + both ground halves.
        [SerializeField] private Vector3 _laneDemoCameraPosition2 = new Vector3(6f, 30f, -38f);
        [SerializeField] private Vector3 _laneDemoCameraLookAt2 = new Vector3(0f, 0f, -2f);

        private void Start()
        {
            UnityEngine.Scripting.GarbageCollector.incrementalTimeSliceNanoseconds = 3000000;
            if (_networkManager == null || _serverSpawns.Length == 0)
            {
                Debug.LogWarning("MatchBootstrap: NetworkManager or server prefabs are not wired.");
                return;
            }

            bool laneDemo = HasArg("-lanedemo");
            PracticeMode = HasArg("-practice");
            bool mapTest = HasArg("-maptest") || string.Equals(Environment.GetEnvironmentVariable("BAINOVIA_MAPTEST"), "1", StringComparison.OrdinalIgnoreCase) || System.IO.File.Exists("maptest.flag");
            ApplyLaneDemoCamera();

            // FishNet defaults to 30 ticks/s; the combat/ability code assumes 60.
            // Raise it so cooldowns, lockouts and slow durations match real seconds.
            if (_networkManager.TimeManager != null)
                _networkManager.TimeManager.SetTickRate(60);

            if (!_networkManager.IsServerStarted)
                _networkManager.ServerManager.StartConnection();
            if (_networkManager.TimeManager != null && _networkManager.TimeManager.TickRate != 60)
                _networkManager.TimeManager.SetTickRate(60);

            StartCoroutine(SpawnWhenReady());
            if (laneDemo) StartCoroutine(EnterLaneDemoWhenReady());
            if (mapTest) { Debug.Log("MAPTEST: starting maptest mode"); StartCoroutine(EnterMapTestWhenReady()); }
        }

        // -lanedemo goes straight into play (HUD on, timeScale 1) so a capture
        // does not depend on menu input, then re-applies the lane camera.
        private IEnumerator EnterLaneDemoWhenReady()
        {
            yield return null;
            yield return null;

            // Demo only: keep the idle ARPG hero alive so Defeat does not freeze the lane.
            foreach (EnemyAI enemy in FindObjectsByType<EnemyAI>(FindObjectsSortMode.None)) enemy.enabled = false;
            foreach (BossAI boss in FindObjectsByType<BossAI>(FindObjectsSortMode.None)) boss.enabled = false;

            GameScreensUI screens = FindAnyObjectByType<GameScreensUI>();
            if (screens != null) screens.Play();

            // The scene carries the night grade (Moon + AuroraFill + PostFX);
            // no daylight override here any more.
            yield return null;
            yield return null;
            ApplyLaneDemoCamera();
            StartCoroutine(SwitchLaneDemoCameraAfter(8f));
            // Demo only: bring the werebear hero from BlueSpawn up to the blue
            // side of the mid bridge so the lane capture shows the hero
            // silhouette + rune ring pushing with the wave (normal play is
            // untouched: hero still spawns at MobaMap.BlueSpawn).
            StartCoroutine(ParkLaneDemoHero());
        }

        private IEnumerator ParkLaneDemoHero()
        {
            NetworkHeroMotor hero = null;
            float waited = 0f;
            while (hero == null && waited < 8f)
            {
                hero = FindAnyObjectByType<NetworkHeroMotor>();
                if (hero == null) { waited += Time.unscaledDeltaTime; yield return null; }
            }
            if (hero == null) yield break;
            var cc = hero.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;
            hero.transform.SetPositionAndRotation(MobaMap.Ground(new Vector2(-7f, -8f)), Quaternion.Euler(0f, 45f, 0f));
            if (cc != null) cc.enabled = true;
            Debug.Log("LANEDEMO: hero parked at mid lane blue side (-7,-8)");
        }

        private IEnumerator EnterMapTestWhenReady()
        {
            Bainovia.Map.LaneMinionUnit.MapTestWalkOnly = true;
            yield return null;
            yield return null;

            foreach (EnemyAI enemy in FindObjectsByType<EnemyAI>(FindObjectsSortMode.None)) enemy.enabled = false;
            foreach (BossAI boss in FindObjectsByType<BossAI>(FindObjectsSortMode.None)) boss.enabled = false;

            GameScreensUI screens = FindAnyObjectByType<GameScreensUI>();
            if (screens != null) screens.Play();

            // Night grade comes from the scene lights + PostFX (no daylight override).
            yield return new WaitForSeconds(2f);

            NetworkHeroMotor hero = null;
            while (hero == null) { hero = FindAnyObjectByType<NetworkHeroMotor>(); yield return null; }

            CampEnemy camp = null;
            foreach (var c in FindObjectsByType<CampEnemy>(FindObjectsSortMode.None))
            {
                if (c.Kind == CampEnemyKind.ThunderWolf) { camp = c; break; }
            }
            if (camp == null) { Debug.LogError("MAPTEST: no Thunder Wolf camp"); yield break; }

            // Keep camps from killing the hero during the attack-timing test.
            foreach (var c in FindObjectsByType<CampEnemy>(FindObjectsSortMode.None))
            {
                var f = typeof(CampEnemy).GetField("_leashRadius", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                if (f != null) f.SetValue(c, 0f);
            }

            var cc = hero.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;
            hero.transform.SetPositionAndRotation(camp.transform.position + new Vector3(2f, 0f, 0f), Quaternion.LookRotation(camp.transform.position - (camp.transform.position + new Vector3(2f, 0f, 0f))));
            if (cc != null) cc.enabled = true;

            Debug.Log("MAPTEST: hero moved to Thunder Wolf camp, camp HP=" + camp.CurrentHealth);

            // Basic attack timing test: 3 hits with no items.
            Debug.Log("MAPTEST ATTACK: no-item timing start (basic attack auto-targets camp)");
            float noItemStart = Time.time;
            int baselineHits = hero.BasicAttackHitCount;
            while (hero.BasicAttackHitCount < baselineHits + 3 && camp.IsAlive)
                yield return null;
            Debug.Log("MAPTEST ATTACK: 3 no-item hits done in " + (Time.time - noItemStart).ToString("F2") + "s");

            // Buy Wolf Charm and time 3 more hits. Teleport to shop for range check.
            if (cc != null) cc.enabled = false;
            hero.transform.SetPositionAndRotation(MobaMap.Ground(MobaMap.BlueShop), Quaternion.identity);
            if (cc != null) cc.enabled = true;
            hero.AddGold(1200);
            bool boughtCharm = hero.TryBuyItem(5, out string charmReason);
            Debug.Log("MAPTEST ATTACK: buy Wolf Charm=" + boughtCharm + " (" + charmReason + ") gold=" + hero.Gold + " aspd=" + hero.Stats.GetStat(StatType.AttackSpeed));
            if (cc != null) cc.enabled = false;
            hero.transform.SetPositionAndRotation(camp.transform.position + new Vector3(2f, 0f, 0f), Quaternion.identity);
            if (cc != null) cc.enabled = true;
            Debug.Log("MAPTEST ATTACK: Wolf Charm timing start");
            float charmStart = Time.time;
            int baselineHits2 = hero.BasicAttackHitCount;
            yield return new WaitForSeconds(4f);
            Debug.Log("MAPTEST ATTACK: 4s later, charm hits=" + (hero.BasicAttackHitCount - baselineHits2) + " (interval should be ~0.8s)");

            // Confirm gold on camp kill via direct damage (attacker = hero).
            int goldBeforeKill = hero.Gold;
            while (camp.IsAlive)
            {
                DamagePacket pkt = new DamagePacket
                {
                    AttackerObjectId = hero.NetworkObjectId,
                    TargetObjectId = camp.NetworkObjectId,
                    RawAmount = 99999f,
                    Type = DamageType.Physical,
                    TriggersTowerAggro = false
                };
                camp.ApplyServerDamage(pkt, null);
                yield return null;
            }
            Debug.Log("MAPTEST ATTACK: camp dead, goldBefore=" + goldBeforeKill + " goldAfter=" + hero.Gold + " hasWolfBuff=" + hero.HasWolfBuff);

            // Park hero at the blue base shop so the shop panel opens.
            if (cc != null) cc.enabled = false;
            hero.transform.SetPositionAndRotation(MobaMap.Ground(MobaMap.BlueShop), Quaternion.identity);
            if (cc != null) cc.enabled = true;

            // Shop test: give gold, buy 2 items, log gold before/after and stats; refused buy.
            int goldBeforeShop = hero.Gold;
            hero.AddGold(850);
            Debug.Log("MAPTEST SHOP: goldBefore=" + goldBeforeShop + " (after grant=" + hero.Gold + ")");
            bool buy1 = hero.TryBuyItem(0, out string reason1);
            bool buy2 = hero.TryBuyItem(2, out string reason2);
            Debug.Log("MAPTEST SHOP: buy1=" + buy1 + " (" + reason1 + ") buy2=" + buy2 + " (" + reason2 + ")");
            Debug.Log("MAPTEST SHOP: goldAfter=" + hero.Gold + " items=" + hero.ItemCount + " owned=" + string.Join(",", hero.Items));
            Debug.Log("MAPTEST SHOP: might=" + hero.Stats.GetStat(StatType.PhysicalMight) + " maxHp=" + hero.MaxHealth + " moveSpeed=" + hero.Stats.GetStat(StatType.MoveSpeed));
            bool buyRefused = hero.TryBuyItem(1, out string reasonRefused);
            Debug.Log("MAPTEST SHOP: refusedBuy=" + buyRefused + " reason=" + reasonRefused + " gold=" + hero.Gold);

            // Real hero kill with an assist for HUD verification.
            var nm = FindAnyObjectByType<NetworkManager>();
            if (nm != null)
            {
                var victimGo = Instantiate(hero.gameObject, new Vector3(2f, 0f, 2f), Quaternion.identity);
                var victimMotor = victimGo.GetComponent<NetworkHeroMotor>();
                victimMotor.SetTeam(TeamId.SouthSpikslia);
                nm.ServerManager.Spawn(victimGo.GetComponent<NetworkObject>());

                var mateGo = Instantiate(hero.gameObject, new Vector3(-2f, 0f, -2f), Quaternion.identity);
                var mateMotor = mateGo.GetComponent<NetworkHeroMotor>();
                mateMotor.SetTeam(hero.Team);
                nm.ServerManager.Spawn(mateGo.GetComponent<NetworkObject>());

                yield return null;
                yield return null;

                // Local hero damages victim first -> assist credit.
                var assistPkt = new DamagePacket { AttackerObjectId = hero.NetworkObjectId, TargetObjectId = victimMotor.NetworkObjectId, RawAmount = 50f, Type = DamageType.Physical, TriggersTowerAggro = false };
                victimMotor.ApplyServerDamage(assistPkt, null);
                yield return new WaitForSeconds(0.2f);

                // Teammate deals the killing blow.
                var killPkt = new DamagePacket { AttackerObjectId = mateMotor.NetworkObjectId, TargetObjectId = victimMotor.NetworkObjectId, RawAmount = 99999f, Type = DamageType.Physical, TriggersTowerAggro = false };
                victimMotor.ApplyServerDamage(killPkt, null);
                yield return new WaitForSeconds(0.5f);

                if (MobaMatchState.Instance != null)
                {
                    Debug.Log("MAPTEST KILL: blueKills=" + MobaMatchState.Instance.BlueKills + " redKills=" + MobaMatchState.Instance.RedKills);
                    Debug.Log("MAPTEST KILL: killFeed=" + (MobaMatchState.Instance.KillFeed.Count > 0 ? MobaMatchState.Instance.KillFeed[0] : ""));
                    Debug.Log("MAPTEST KILL: announce=" + MobaMatchState.Instance.CurrentAnnounce);
                }
                Debug.Log("MAPTEST KILL: killer K/D/A=" + mateMotor.Kills + "/" + mateMotor.Deaths + "/" + mateMotor.Assists);
                Debug.Log("MAPTEST KILL: assister (local) K/D/A=" + hero.Kills + "/" + hero.Deaths + "/" + hero.Assists);
            }

            yield return new WaitForSeconds(90f);
            CampEnemy respawned = null;
            foreach (var c in FindObjectsByType<CampEnemy>(FindObjectsSortMode.None))
            {
                if (c.Kind == CampEnemyKind.ThunderWolf) { respawned = c; break; }
            }
            if (respawned != null)
                Debug.Log("MAPTEST: camp respawned, HP=" + respawned.CurrentHealth);

            // --- Inhibitor / Crystal chain ---
            yield return new WaitForSeconds(2f);
            // Demonstrate the inhibitor guard (guard turret still alive).
            var inhs0 = new System.Collections.Generic.List<InhibitorController>();
            foreach (var inh in FindObjectsByType<InhibitorController>(FindObjectsSortMode.None))
                if (inh != null && inh.Team == TeamId.NorthStormborn) inhs0.Add(inh);
            if (inhs0.Count > 0)
            {
                var pkt = new DamagePacket { AttackerObjectId = hero.NetworkObjectId, TargetObjectId = inhs0[0].NetworkObjectId, RawAmount = 100f, Type = DamageType.Physical, TriggersTowerAggro = false };
                inhs0[0].ApplyServerDamage(pkt, null);
                yield return new WaitForSeconds(0.5f);
            }
            // Kill ALL turrets (both teams) so minions walk freely and guards are down.
            foreach (var t in FindObjectsByType<TowerController>(FindObjectsSortMode.None))
            {
                if (t == null) continue;
                var pkt = new DamagePacket { AttackerObjectId = hero.NetworkObjectId, TargetObjectId = t.NetworkObjectId, RawAmount = 99999f, Type = DamageType.Physical, TriggersTowerAggro = false };
                t.ApplyServerDamage(pkt, null);
            }
            Debug.Log("MAPTEST: all turrets cleared");
            yield return new WaitForSeconds(1f);

            // Kill all 3 blue inhibitors.
            var inhs = new System.Collections.Generic.List<InhibitorController>();
            foreach (var inh in FindObjectsByType<InhibitorController>(FindObjectsSortMode.None))
                if (inh != null && inh.Team == TeamId.NorthStormborn) inhs.Add(inh);
            foreach (var inh in inhs)
            {
                var pkt = new DamagePacket { AttackerObjectId = hero.NetworkObjectId, TargetObjectId = inh.NetworkObjectId, RawAmount = 99999f, Type = DamageType.Physical, TriggersTowerAggro = false };
                inh.ApplyServerDamage(pkt, null);
                yield return new WaitForSeconds(0.3f);
            }

            // Hit crystal until dead.
            CrystalController crystal = null;
            foreach (var c in FindObjectsByType<CrystalController>(FindObjectsSortMode.None))
                if (c != null && c.Team == TeamId.NorthStormborn) { crystal = c; break; }
            if (crystal != null)
            {
                int chits = 0;
                while (crystal.IsAlive)
                {
                    chits++;
                    var pkt = new DamagePacket { AttackerObjectId = hero.NetworkObjectId, TargetObjectId = crystal.NetworkObjectId, RawAmount = 500f, Type = DamageType.Physical, TriggersTowerAggro = false };
                    crystal.ApplyServerDamage(pkt, null);
                    Debug.Log("MAPTEST: crystal hit " + chits + " HP=" + crystal.CurrentHealth);
                    yield return new WaitForSeconds(0.3f);
                }
                Debug.Log("MAPTEST: crystal destroyed");
            }
        }

        private IEnumerator SpawnWhenReady()
        {
            while (!_networkManager.IsServerStarted)
                yield return null;

            for (int i = 0; i < _serverSpawns.Length; i++)
            {
                ServerSpawn spawn = _serverSpawns[i];
                if (spawn.Prefab == null) continue;
                if (PracticeMode && spawn.Prefab.name.Contains("BotHero")) continue;

                NetworkObject nob = Instantiate(spawn.Prefab, spawn.Position, Quaternion.Euler(spawn.Euler));
                nob.gameObject.SetActive(true);
                _networkManager.ServerManager.Spawn(nob);
            }
        }

        private void ApplyLaneDemoCamera()
        {
            Camera cam = Camera.main;
            if (cam == null)
            {
                Debug.LogWarning("MatchBootstrap: no MainCamera in scene - lane camera not applied.");
                return;
            }

            var controller = cam.GetComponent<CameraController>();
            if (controller != null) controller.enabled = false;

            Vector3 dir = _laneDemoCameraLookAt - _laneDemoCameraPosition;
            if (dir.sqrMagnitude < 0.0001f) dir = Vector3.forward;
            cam.transform.SetPositionAndRotation(_laneDemoCameraPosition, Quaternion.LookRotation(dir));
        }

        private IEnumerator SwitchLaneDemoCameraAfter(float seconds)
        {
            yield return new WaitForSeconds(seconds);
            Camera cam = Camera.main;
            if (cam == null) yield break;
            Vector3 dir = _laneDemoCameraLookAt2 - _laneDemoCameraPosition2;
            if (dir.sqrMagnitude < 0.0001f) dir = Vector3.forward;
            cam.transform.SetPositionAndRotation(_laneDemoCameraPosition2, Quaternion.LookRotation(dir));
        }

        private static bool HasArg(string arg)
        {
            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length; i++)
            {
                if (string.Equals(args[i], arg, StringComparison.OrdinalIgnoreCase)) return true;
            }
            return false;
        }
    }
}
