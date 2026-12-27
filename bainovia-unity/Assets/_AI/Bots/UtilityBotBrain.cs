using FishNet.Object;
using UnityEngine;
using UnityEngine.AI;
using Bainovia.Combat;
using Bainovia.Abilities;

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
            ContestColossus = 3
        }

        [SerializeField] private TeamId _team;
        [SerializeField] private Transform _alliedSanctum;
        [SerializeField] private Transform _enemyNexus;
        [SerializeField] private float _retreatHealthPercent = 0.28f;
        [SerializeField] private LayerMask _combatMask;

        private NavMeshAgent _agent;
        private AbilityCaster _caster;
        private float _currentHp = 600f;
        private float _maxHp = 600f;
        private uint _nextDecisionTick;
        private readonly Collider[] _senseBuffer = new Collider[24];

        private void Awake()
        {
            _agent = GetComponent<NavMeshAgent>();
            _caster = GetComponent<AbilityCaster>();
        }

        public override void OnStartServer()
        {
            base.OnStartServer();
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
            uint now = base.TimeManager.Tick;
            if (now < _nextDecisionTick) return;
            _nextDecisionTick = now + 15; // Re-evaluate every 250ms (4Hz)

            if ((_currentHp / _maxHp) <= _retreatHealthPercent && _alliedSanctum != null)
            {
                _agent.SetDestination(_alliedSanctum.position);
                return;
            }

            int count = Physics.OverlapSphereNonAlloc(transform.position, 12f, _senseBuffer, _combatMask);
            IDamageable bestTarget = null;
            float lowestHp = float.MaxValue;

            for (int i = 0; i < count; i++)
            {
                if (!_senseBuffer[i].TryGetComponent<IDamageable>(out var unit)) continue;
                if (!unit.IsAlive || unit.Team == _team || unit.Team == TeamId.Neutral) continue;

                float dist = Vector3.Distance(transform.position, _senseBuffer[i].transform.position);
                if (dist < lowestHp)
                {
                    lowestHp = dist;
                    bestTarget = unit;
                }
            }

            if (bestTarget != null)
            {
                Vector3 targetPos = ((Component)bestTarget).transform.position;
                _agent.SetDestination(targetPos);
                _caster.ServerRequestCast(AbilitySlot.SkillQ, targetPos, now);
                _caster.ServerRequestCast(AbilitySlot.BasicAttack, targetPos, now);
            }
            else if (_enemyNexus != null)
            {
                _agent.SetDestination(_enemyNexus.position);
            }
        }
    }
}
