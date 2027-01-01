using FishNet.Object;
using UnityEngine;
using UnityEngine.AI;
using Bainovia.Abilities;
using Bainovia.Combat;
using Bainovia.Heroes;
using Bainovia.Data;
using Bainovia.Map;

namespace Bainovia.AI
{
    [RequireComponent(typeof(NavMeshAgent), typeof(AbilityCaster))]
    public sealed class UtilityBotBrain : NetworkBehaviour
    {
        public enum BotState : byte
        {
            PushLane = 0,
            EngageHero = 1,
            RetreatToSanctum = 2,
            ContestColossus = 3,
            FarmCamp = 4,
            DefendTower = 5,
            GroupUp = 6
        }

        [SerializeField] private TeamId _team;
        [SerializeField] private int _laneIndex = -1;
        [SerializeField] private float _retreatHealthPercent = 0.20f;
        public enum BotDifficulty { Easy = 0, Normal = 1, Hard = 2 }
        [SerializeField] private BotDifficulty _difficulty = BotDifficulty.Normal;
        public BotDifficulty Difficulty => _difficulty;
        public float DecisionIntervalSeconds => _difficulty == BotDifficulty.Easy ? 0.5f : (_difficulty == BotDifficulty.Hard ? 0.15f : 0.25f);
        public float Aggression => _difficulty == BotDifficulty.Easy ? 0.6f : (_difficulty == BotDifficulty.Hard ? 1.4f : 1.0f);

        private NavMeshAgent _agent;
        private AbilityCaster _caster;
        private NetworkHeroMotor _motor;
        private uint _nextDecisionTick;
        private bool _groupPushCounted;
        private readonly Collider[] _senseBuffer = new Collider[24];

        public int LaneIndex => _laneIndex;
        public TeamId Team => _team;
        public BotState State { get; private set; } = BotState.PushLane;
        public bool GroupPush { get; private set; }
        public bool BoughtItem { get; private set; }

        public static int RetreatCount;
        public static int DefendCount;
        public static int GroupPushCount;
        public static int UltOnHeroCount;
        public static void ResetBehaviourCounts() { RetreatCount = 0; DefendCount = 0; GroupPushCount = 0; UltOnHeroCount = 0; }
        public bool SocketedRune { get; private set; }
        public bool FarmedCamp { get; private set; }

        private void Awake()
        {
            _agent = GetComponent<NavMeshAgent>();
            _caster = GetComponent<AbilityCaster>();
            _motor = GetComponent<NetworkHeroMotor>();
            var cc = GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;
        }

        public override void OnStartServer()
        {
            base.OnStartServer();
            if (base.TimeManager != null)
                base.TimeManager.OnTick += EvaluateUtilityTick;
        }

        public override void OnStopServer()
        {
            base.OnStopServer();
            if (base.TimeManager != null)
                base.TimeManager.OnTick -= EvaluateUtilityTick;
        }

        private void EvaluateUtilityTick()
        {
            if (!IsServerInitialized || _motor == null || !_motor.IsAlive) return;
            uint now = base.TimeManager.Tick;
            if (now < _nextDecisionTick) return;
            var diff = GameDifficulty.Current;
            _nextDecisionTick = now + GameDifficulty.DecisionInterval(diff);
            // React to ping: move toward pinged point if same team.
            if (PingState.Active && PingState.Team == _team)
            {
                float pd = Vector3.Distance(transform.position, PingState.Target);
                if (pd < 60f)
                {
                    if (_agent != null && _agent.isOnNavMesh) _agent.SetDestination(PingState.Target);
                    State = BotState.PushLane;
                    if (_motor != null) _motor.PreferStructures = false;
                    return;
                }
            }

            // Socket 2 runes once at base.
            if (!SocketedRune && _caster != null)
            {
                var r1 = ScriptableObject.CreateInstance<RuneItemSO>();
                r1.RuneId = 201; r1.RuneName = "Bot Storm"; r1.MutatesSlot = true; r1.TargetSlot = AbilitySlot.SkillQ; r1.BonusFlatDamage = 15f;
                var r2 = ScriptableObject.CreateInstance<RuneItemSO>();
                r2.RuneId = 202; r2.RuneName = "Bot Frost"; r2.MutatesSlot = true; r2.TargetSlot = AbilitySlot.SkillQ; r2.RadiusBonusMeters = 0.5f; r2.BonusFlatDamage = 8f;
                if (_caster.TrySocketRune(r1) || _caster.TrySocketRune(r2)) SocketedRune = true;
                if (_caster.TrySocketRune(r2)) SocketedRune = true;
            }

            float hpPct = _motor.CurrentHealth / Mathf.Max(1f, _motor.MaxHealth);
            // Recovered from retreat: return to lane.
            if (State == BotState.RetreatToSanctum && hpPct >= GameDifficulty.RetreatHealThreshold(diff))
            {
                State = BotState.PushLane;
            }
            if (hpPct <= GameDifficulty.RetreatThreshold(diff))
            {
                if (State != BotState.RetreatToSanctum) RetreatCount++;
                if (_motor != null) _motor.PreferStructures = false;
                State = BotState.RetreatToSanctum;
                Vector3 sanctum = _team == TeamId.NorthStormborn
                    ? MobaMap.Ground(MobaMap.BlueSpawn)
                    : MobaMap.Ground(MobaMap.Mirror(MobaMap.BlueSpawn));
                if (_agent != null && _agent.isOnNavMesh) _agent.SetDestination(sanctum);
                TryBuyItem();
                return;
            }

            // Defense: protect an own tower that is under attack.
            TowerController defendTower = null;
            float bestDefDist = float.MaxValue;
            float defRadius = GameDifficulty.DefenseRadius(diff);
            foreach (var t in FindObjectsByType<TowerController>(FindObjectsSortMode.None))
            {
                if (t == null || !t.IsAlive || t.Team != _team) continue;
                bool threatened = false;
                foreach (var h in FindObjectsByType<NetworkHeroMotor>(FindObjectsSortMode.None))
                {
                    if (h == _motor || !h.IsAlive || h.Team == _team) continue;
                    if (Vector3.Distance(h.transform.position, t.transform.position) <= defRadius) { threatened = true; break; }
                }
                if (!threatened)
                {
                    foreach (var m in FindObjectsByType<LaneMinionUnit>(FindObjectsSortMode.None))
                    {
                        if (!m.IsAlive || m.Team == _team) continue;
                        if (Vector3.Distance(m.transform.position, t.transform.position) <= defRadius) { threatened = true; break; }
                    }
                }
                if (threatened)
                {
                    float d = Vector3.Distance(transform.position, t.transform.position);
                    if (d < bestDefDist) { bestDefDist = d; defendTower = t; }
                }
            }
            if (defendTower != null)
            {
                if (State != BotState.DefendTower) DefendCount++;
                if (_motor != null) _motor.PreferStructures = false;
                State = BotState.DefendTower;
                if (_agent != null && _agent.isOnNavMesh) _agent.SetDestination(defendTower.transform.position);
                NetworkHeroMotor dbest = null; float dbestDist = float.MaxValue;
                foreach (var h in FindObjectsByType<NetworkHeroMotor>(FindObjectsSortMode.None))
                {
                    if (h == _motor || !h.IsAlive || h.Team == _team) continue;
                    if (Vector3.Distance(h.transform.position, defendTower.transform.position) > defRadius + 4f) continue;
                    float d = Vector3.Distance(transform.position, h.transform.position);
                    if (d < dbestDist) { dbestDist = d; dbest = h; }
                }
                if (dbest != null)
                {
                    _caster.ServerTryCast(AbilitySlot.SkillQ, dbest.transform.position, 0u);
                    float d = Vector3.Distance(transform.position, dbest.transform.position);
                    if (GameDifficulty.UseW(diff) && d <= 6f) _caster.ServerTryCast(AbilitySlot.SkillW, dbest.transform.position, 0u);
                    if (GameDifficulty.UseE(diff) && d > 4f && d <= 12f) _caster.ServerTryCast(AbilitySlot.SkillE, dbest.transform.position, 0u);
                    if (GameDifficulty.UseR(diff) && _motor.Mana >= 100f && d <= GameDifficulty.UltCastRange(diff))
                    {
                        if (_caster.ServerTryCast(AbilitySlot.UltimateR, dbest.transform.position, 0u)) UltOnHeroCount++;
                    }
                    if (_agent != null && _agent.isOnNavMesh) _agent.SetDestination(dbest.transform.position);
                }
                return;
            }

            // Push toward the nearest enemy structure (tower, inhibitor, or crystal).
            Vector3 pushTarget = FindPushTarget();

            // Grouping: when pushing into the base (inhibitor/crystal), wait for allies.
            bool isBasePush = false;
            // Count standing enemy towers.
            int standingEnemyTowers = 0;
            foreach (var t in FindObjectsByType<TowerController>(FindObjectsSortMode.None))
            {
                if (t == null || !t.IsAlive || t.Team == _team) continue;
                standingEnemyTowers++;
            }
            // Base push if few enemy towers remain, or an inhibitor/crystal is closer than any tower.
            float nearestTowerDist = float.MaxValue;
            foreach (var t in FindObjectsByType<TowerController>(FindObjectsSortMode.None))
            {
                if (t == null || !t.IsAlive || t.Team == _team) continue;
                float d = Vector3.Distance(transform.position, t.transform.position);
                if (d < nearestTowerDist) nearestTowerDist = d;
            }
            float nearestInhDist = float.MaxValue;
            foreach (var inh in FindObjectsByType<InhibitorController>(FindObjectsSortMode.None))
            {
                if (inh == null || !inh.IsAlive || inh.Team == _team) continue;
                float d = Vector3.Distance(transform.position, inh.transform.position);
                if (d < nearestInhDist) nearestInhDist = d;
            }
            float nearestCrystalDist = float.MaxValue;
            foreach (var c in FindObjectsByType<CrystalController>(FindObjectsSortMode.None))
            {
                if (c == null || !c.IsAlive || c.Team == _team) continue;
                float d = Vector3.Distance(transform.position, c.transform.position);
                if (d < nearestCrystalDist) nearestCrystalDist = d;
            }
            // Count nearby allies for grouping decisions.
            int nearbyAllies = 0;
            foreach (var b in FindObjectsByType<UtilityBotBrain>(FindObjectsSortMode.None))
            {
                if (b == this || b.Team != _team) continue;
                if (Vector3.Distance(b.transform.position, transform.position) <= 25f) nearbyAllies++;
            }
            if (standingEnemyTowers <= 9 || nearbyAllies >= 1) isBasePush = true;
            else if (nearestInhDist <= 80f || nearestCrystalDist <= 80f) isBasePush = true;
            else if (nearestInhDist < nearestTowerDist || nearestCrystalDist < nearestTowerDist) isBasePush = true;
            else
            {
                foreach (var inh in FindObjectsByType<InhibitorController>(FindObjectsSortMode.None))
                {
                    if (inh == null || inh.Team == _team) continue;
                    if (Vector3.Distance(pushTarget, inh.transform.position) < 5f) { isBasePush = true; break; }
                }
                if (!isBasePush)
                {
                    foreach (var c in FindObjectsByType<CrystalController>(FindObjectsSortMode.None))
                    {
                        if (c == null || !c.IsAlive || c.Team == _team) continue;
                        if (Vector3.Distance(pushTarget, c.transform.position) < 5f) { isBasePush = true; break; }
                    }
                }
            }
            if (isBasePush)
            {
                int allies = 0;
                foreach (var b in FindObjectsByType<UtilityBotBrain>(FindObjectsSortMode.None))
                {
                    if (b == this || b.Team != _team) continue;
                    if (Vector3.Distance(b.transform.position, transform.position) <= 20f) allies++;
                }
                if (!_groupPushCounted)
                {
                    GroupPushCount++;
                    _groupPushCounted = true;
                }
                int needed = GameDifficulty.GroupPushMinAllies(diff) - 1;
                if (needed > 0 && allies < needed)
                {
                    State = BotState.GroupUp;
                    Vector3 regroup = transform.position;
                    float bestD = float.MaxValue;
                    foreach (var b in FindObjectsByType<UtilityBotBrain>(FindObjectsSortMode.None))
                    {
                        if (b == this || b.Team != _team) continue;
                        float d = Vector3.Distance(b.transform.position, transform.position);
                        if (d < bestD && d > 2f) { bestD = d; regroup = b.transform.position; }
                    }
                    if (_agent != null && _agent.isOnNavMesh) _agent.SetDestination(regroup);
                    if (_motor != null) _motor.PreferStructures = false;
                    return;
                }
            }
            else
            {
                _groupPushCounted = false;
            }

            // Engage enemy hero if within 12 units and weaker or equal.
            NetworkHeroMotor best = null;
            float bestDist = float.MaxValue;
            foreach (var h in FindObjectsByType<NetworkHeroMotor>(FindObjectsSortMode.None))
            {
                if (h == _motor || !h.IsAlive || h.Team == _team) continue;
                float d = Vector3.Distance(transform.position, h.transform.position);
                if (d > GameDifficulty.ChaseRange(diff)) continue;
                // Engage any enemy hero within range (retreat handles low HP).
                if (d < bestDist) { bestDist = d; best = h; }
            }
            if (best != null)
            {
                if (_motor != null) _motor.PreferStructures = false;
                State = BotState.EngageHero;
                if (_agent != null && _agent.isOnNavMesh) _agent.SetDestination(best.transform.position);
                // Cast abilities: Q always, W when close, E to close gap, R when mana allows.
                _caster.ServerTryCast(AbilitySlot.SkillQ, best.transform.position, 0u);
                float d = Vector3.Distance(transform.position, best.transform.position);
                if (GameDifficulty.UseW(diff) && d <= 6f)
                    _caster.ServerTryCast(AbilitySlot.SkillW, best.transform.position, 0u);
                if (GameDifficulty.UseE(diff) && d > 4f && d <= 12f)
                    _caster.ServerTryCast(AbilitySlot.SkillE, best.transform.position, 0u);
                if (GameDifficulty.UseR(diff) && _motor.Mana >= 100f && d <= GameDifficulty.UltCastRange(diff))
                {
                    if (_caster.ServerTryCast(AbilitySlot.UltimateR, best.transform.position, 0u)) UltOnHeroCount++;
                }
                return;
            }
            // Buy items: go to shop if we can afford something and have an empty slot.
            bool canBuy = false;
            for (int i = 0; i < MobaItems.Items.Length; i++)
            {
                if (_motor.Gold >= MobaItems.Items[i].Cost && _motor.ItemCount < MobaItems.MaxItems)
                { canBuy = true; break; }
            }
            if (canBuy)
            {
                if (MobaMap.IsInShopRange(transform.position))
                    TryBuyItem();
                else
                {
                    Vector3 shop = _team == TeamId.NorthStormborn
                        ? MobaMap.Ground(MobaMap.BlueShop)
                        : MobaMap.Ground(MobaMap.Mirror(MobaMap.BlueShop));
                    if (_agent != null && _agent.isOnNavMesh) _agent.SetDestination(shop);
                    return;
                }
            }

            State = BotState.PushLane;
            if (_motor != null) _motor.PreferStructures = true;

            if (_agent != null)
            {
                if (_agent.isOnNavMesh)
                {
                    _agent.SetDestination(pushTarget);
                }
            }
        }


        private void TryBuyItem()
        {
            if (_motor == null) return;
            if (!MobaMap.IsInShopRange(transform.position))
            {
                Vector3 shop = _team == TeamId.NorthStormborn
                    ? MobaMap.Ground(MobaMap.BlueShop)
                    : MobaMap.Ground(MobaMap.Mirror(MobaMap.BlueShop));
                if (_agent != null && _agent.isOnNavMesh) _agent.SetDestination(shop);
                return;
            }
            for (int i = 0; i < MobaItems.Items.Length; i++)
            {
                if (_motor.Gold >= MobaItems.Items[i].Cost && _motor.ItemCount < MobaItems.MaxItems)
                {
                    if (_motor.TryBuyItem(i, out _)) { return; }
                }
            }
        }

        // Shared push lane for the team (0=Top, 1=Mid, 2=Bottom).
        private static int _bluePushLane = -1;
        private static int _redPushLane = -1;

        private static int GetLaneIndex(Vector3 pos)
        {
            if (pos.x < 0)
            {
                // Blue side.
                if (pos.x < -80f) return 0;  // Top (far left)
                if (pos.z < -80f) return 2;  // Bottom (far bottom)
                return 1; // Mid
            }
            else
            {
                // Red side (mirrored).
                if (pos.z > 80f) return 0;    // Top (far top, mirrored from blue bottom)
                if (pos.x > 80f) return 2;    // Bottom (far right, mirrored from blue top)
                return 1; // Mid
            }
        }

        private static int PickPushLane(TeamId team)
        {
            // Count standing enemy towers per lane.
            int[] counts = new int[3];
            foreach (var t in FindObjectsByType<TowerController>(FindObjectsSortMode.None))
            {
                if (t == null || !t.IsAlive || t.Team == team) continue;
                int lane = GetLaneIndex(t.transform.position);
                counts[lane]++;
            }
            // Pick lane with fewest standing towers.
            int bestLane = 1;
            int bestCount = counts[1];
            for (int i = 0; i < 3; i++)
            {
                if (counts[i] < bestCount) { bestCount = counts[i]; bestLane = i; }
            }
            return bestLane;
        }

        private int GetTeamPushLane()
        {
            if (_team == TeamId.NorthStormborn)
            {
                if (_bluePushLane < 0) { _bluePushLane = PickPushLane(_team); }
                return _bluePushLane;
            }
            else
            {
                if (_redPushLane < 0) { _redPushLane = PickPushLane(_team); }
                return _redPushLane;
            }
        }

        private void ResetPushLaneIfNeeded()
        {
            int lane = GetTeamPushLane();
            // If all towers in the push lane are down AND the inhibitor is down, reset.
            int standing = 0;
            foreach (var t in FindObjectsByType<TowerController>(FindObjectsSortMode.None))
            {
                if (t == null || !t.IsAlive || t.Team == _team) continue;
                if (GetLaneIndex(t.transform.position) == lane) standing++;
            }
            bool inhDown = true;
            foreach (var inh in FindObjectsByType<InhibitorController>(FindObjectsSortMode.None))
            {
                if (inh == null || inh.Team == _team) continue;
                if (GetLaneIndex(inh.transform.position) == lane && inh.IsAlive) { inhDown = false; break; }
            }
            if (standing == 0)
            {
                if (_team == TeamId.NorthStormborn) _bluePushLane = -1;
                else _redPushLane = -1;
            }
        }

        private Vector3 FindPushTarget()
        {
            // If all enemy inhibitors are dark, go straight to crystal.
            bool allInhDark = true;
            foreach (var inh in FindObjectsByType<InhibitorController>(FindObjectsSortMode.None))
            {
                if (inh == null || inh.Team == _team) continue;
                if (inh.IsAlive) { allInhDark = false; break; }
            }
            if (allInhDark)
            {
                foreach (var c in FindObjectsByType<CrystalController>(FindObjectsSortMode.None))
                {
                    if (c == null || !c.IsAlive || c.Team == _team) continue;
                    return c.transform.position;
                }
            }

            Vector3 best = Vector3.zero;
            float bestDist = float.MaxValue;
            bool found = false;

            // Towers first (nearest).
            foreach (var t in FindObjectsByType<TowerController>(FindObjectsSortMode.None))
            {
                if (t == null || !t.IsAlive || t.Team == _team) continue;
                float d = Vector3.Distance(transform.position, t.transform.position);
                if (d < bestDist) { bestDist = d; best = t.transform.position; found = true; }
            }

            // Only if no towers, look for inhibitors.
            if (!found)
            {
                foreach (var inh in FindObjectsByType<InhibitorController>(FindObjectsSortMode.None))
                {
                    if (inh == null || !inh.IsAlive || inh.Team == _team) continue;
                    float d = Vector3.Distance(transform.position, inh.transform.position);
                    if (d < bestDist) { bestDist = d; best = inh.transform.position; found = true; }
                }
            }

            // Only if no inhibitors, look for crystal.
            if (!found)
            {
                foreach (var c in FindObjectsByType<CrystalController>(FindObjectsSortMode.None))
                {
                    if (c == null || !c.IsAlive || c.Team == _team) continue;
                    float d = Vector3.Distance(transform.position, c.transform.position);
                    if (d < bestDist) { bestDist = d; best = c.transform.position; found = true; }
                }
            }

            if (!found)
            {
                best = _team == TeamId.NorthStormborn
                    ? MobaMap.Ground(MobaMap.Mirror(MobaMap.BlueSpawn))
                    : MobaMap.Ground(MobaMap.BlueSpawn);
            }
            return best;
        }

        private CampEnemy FindNearestCamp()
        {
            CampEnemy best = null;
            float bestD = float.MaxValue;
            foreach (var c in FindObjectsByType<CampEnemy>(FindObjectsSortMode.None))
            {
                if (c == null || !c.IsAlive) continue;
                float d = Vector3.Distance(transform.position, c.transform.position);
                if (d < bestD) { bestD = d; best = c; }
            }
            return best;
        }
    }
}