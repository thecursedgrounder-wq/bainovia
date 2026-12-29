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
            FarmCamp = 4
        }

        [SerializeField] private TeamId _team;
        [SerializeField] private int _laneIndex = -1;
        [SerializeField] private float _retreatHealthPercent = 0.30f;
        public enum BotDifficulty { Easy = 0, Normal = 1, Hard = 2 }
        [SerializeField] private BotDifficulty _difficulty = BotDifficulty.Normal;
        public BotDifficulty Difficulty => _difficulty;
        public float DecisionIntervalSeconds => _difficulty == BotDifficulty.Easy ? 0.5f : (_difficulty == BotDifficulty.Hard ? 0.15f : 0.25f);
        public float Aggression => _difficulty == BotDifficulty.Easy ? 0.6f : (_difficulty == BotDifficulty.Hard ? 1.4f : 1.0f);

        private NavMeshAgent _agent;
        private AbilityCaster _caster;
        private NetworkHeroMotor _motor;
        private uint _nextDecisionTick;
        private readonly Collider[] _senseBuffer = new Collider[24];

        public int LaneIndex => _laneIndex;
        public TeamId Team => _team;
        public BotState State { get; private set; } = BotState.PushLane;
        public bool GroupPush { get; private set; }
        public bool BoughtItem { get; private set; }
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
            _nextDecisionTick = now + 15;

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
            if (hpPct <= _retreatHealthPercent)
            {
                State = BotState.RetreatToSanctum;
                Vector3 sanctum = _team == TeamId.NorthStormborn
                    ? MobaMap.Ground(MobaMap.BlueSpawn)
                    : MobaMap.Ground(MobaMap.Mirror(MobaMap.BlueSpawn));
                if (_agent != null && _agent.isOnNavMesh) _agent.SetDestination(sanctum);
                TryBuyItem();
                return;
            }

            NetworkHeroMotor best = null;
            float bestDist = float.MaxValue;
            Vector3 bestPos = Vector3.zero;
            foreach (var h in FindObjectsByType<NetworkHeroMotor>(FindObjectsSortMode.None))
            {
                if (h == _motor || !h.IsAlive || h.Team == _team) continue;
                float d = Vector3.Distance(transform.position, h.transform.position);
                if (d < bestDist) { bestDist = d; best = h; bestPos = h.transform.position; }
            }

            if (best != null && bestDist <= 12f)
            {
                State = BotState.EngageHero;
                if (_agent != null && _agent.isOnNavMesh) _agent.SetDestination(bestPos);
                if (bestDist <= 8f)
                {
                    _caster.ServerTryCast(AbilitySlot.SkillQ, bestPos, 0u);
                }
                return;
            }

            // Try to buy an item if near shop and gold allows.
            TryBuyItem();

            // Farm a camp if one is alive nearby.
            var camp = FindNearestCamp();
            if (camp != null && Vector3.Distance(transform.position, camp.transform.position) < 25f)
            {
                State = BotState.FarmCamp;
                FarmedCamp = true;
                if (_agent != null && _agent.isOnNavMesh) _agent.SetDestination(camp.transform.position);
                return;
            }

            State = BotState.PushLane;
            // Group push: bots in the same lane move together.
            GroupPush = false;
            foreach (var b in FindObjectsByType<UtilityBotBrain>(FindObjectsSortMode.None))
            {
                if (b == this || b.LaneIndex != _laneIndex || b.Team != _team) continue;
                if (Vector3.Distance(transform.position, b.transform.position) < 30f) { GroupPush = true; break; }
            }
            Vector3 pushTarget = _team == TeamId.NorthStormborn
                ? MobaMap.Ground(MobaMap.Mirror(MobaMap.BlueSpawn))
                : MobaMap.Ground(MobaMap.BlueSpawn);
            if (_agent != null && _agent.isOnNavMesh) _agent.SetDestination(pushTarget);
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