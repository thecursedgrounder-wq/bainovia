using System.Collections;
using UnityEngine;
using UnityEngine.AI;
using Bainovia.Abilities;
using Bainovia.Combat;
using Bainovia.Data;
using Bainovia.Heroes;
using Bainovia.Map;
using Bainovia.UI;

namespace Bainovia.Map
{
    /// <summary>
    /// Simple jungle camp enemy. Data-driven from MobaMap.CampEnemyData.
    /// Runs on the host; attacks any hero that enters the 10 m leash.
    /// </summary>
    public sealed class CampEnemy : MonoBehaviour, IDamageable
    {
        [SerializeField] private CampEnemyKind _kind = CampEnemyKind.Spiks;
        [SerializeField] private Vector3 _campPoint;
        [SerializeField] private float _leashRadius = 10f;

        private Bainovia.Data.MobaMap.CampEnemyData _data;
        private float _hp;
        private float _maxHp;
        private float _nextAttackTime;
        private float _healTimer;
        private bool _dead;
        private float _respawnAt;
        private NavMeshAgent _agent;
        private NetworkHeroMotor _target;
        private Collider _collider;
        private Renderer[] _renderers;
        private Animator _animator;
        private bool _moving;

        public uint NetworkObjectId => 0u;
        public TeamId Team => TeamId.Neutral;
        public bool IsAlive => !_dead && _hp > 0f;
        public float CurrentHealth => _hp;
        public float MaxHealth => _maxHp;
        public float HealthNormalized => _maxHp > 0f ? Mathf.Clamp01(_hp / _maxHp) : 0f;
        public CampEnemyKind Kind => _kind;
        public float RespawnAt => _respawnAt;
        public void KillForProbe() { _hp = 0f; _dead = true; _respawnAt = Time.time + MobaMap.CampRespawnSeconds; }

        public void Init(CampEnemyKind kind, Vector3 campPoint, Bainovia.Data.MobaMap.CampEnemyData data)
        {
            _kind = kind;
            _campPoint = campPoint;
            _data = data;
            _maxHp = _data.MaxHealth;
            _hp = _maxHp;
            if (_agent != null)
            {
                _agent.speed = _data.MoveSpeed;
                _agent.stoppingDistance = Mathf.Min(0.6f, _data.AttackRange * 0.5f);
            }
        }

        private void Awake()
        {
            if (_maxHp <= 0f)
            {
                _data = MobaMap.GetCampEnemy(_kind);
                _maxHp = _data.MaxHealth;
                _hp = _maxHp;
            }
            _agent = GetComponent<NavMeshAgent>();
            _collider = GetComponent<Collider>();
            _renderers = GetComponentsInChildren<Renderer>(true);
            _animator = GetComponentInChildren<Animator>(true);
            if (_agent != null)
            {
                _agent.speed = _data.MoveSpeed;
                _agent.stoppingDistance = Mathf.Min(0.6f, _data.AttackRange * 0.5f);
            }
            if (_campPoint == Vector3.zero) _campPoint = transform.position;
        }

        private void Update()
        {
            if (_dead)
            {
                if (Time.time >= _respawnAt) Respawn();
                return;
            }

            // Find a hero target within the leash.
            if (_target == null || !_target.IsAlive || PlanarDist(_target.transform.position, _campPoint) > _leashRadius)
            {
                _target = FindHeroInLeash();
            }

            if (_target != null)
            {
                float distToHero = Vector3.Distance(transform.position, _target.transform.position);
                if (distToHero <= _data.AttackRange)
                {
                    StopAgent();
                    Face(_target.transform.position);
                    if (Time.time >= _nextAttackTime)
                    {
                        _nextAttackTime = Time.time + _data.AttackIntervalSeconds;
                        Attack(_target);
                    }
                }
                else if (_data.MoveSpeed > 0f && !_data.Ranged)
                {
                    MoveTo(_target.transform.position);
                }
                _healTimer = 0f;
            }
            else
            {
                // Walk back to camp and heal.
                if (Vector3.Distance(transform.position, _campPoint) > 0.5f)
                    MoveTo(_campPoint);
                else
                {
                    StopAgent();
                    _healTimer += Time.deltaTime;
                    if (_healTimer >= 3f) { _hp = _maxHp; _healTimer = 0f; }
                    else { _hp = Mathf.Min(_maxHp, _hp + (_maxHp / 3f) * Time.deltaTime); }
                }
            }
            SyncAnimator();
        }

        private void SyncAnimator()
        {
            if (_animator == null) return;
            bool moving = _moving && _agent != null && _agent.enabled && _agent.isOnNavMesh && !_agent.isStopped
                && _agent.hasPath && _agent.remainingDistance > Mathf.Max(0.05f, _agent.stoppingDistance);
            _animator.SetBool("IsWalking", moving);
            _animator.SetBool("IsRunning", false);
            _animator.SetBool("IsAttacking", false);
            _animator.SetBool("IsStunned", false);
            _animator.SetBool("IsDead", _dead);
        }

        private NetworkHeroMotor FindHeroInLeash()
        {
            NetworkHeroMotor best = null;
            float bestDist = float.MaxValue;
            foreach (var h in FindObjectsByType<NetworkHeroMotor>(FindObjectsSortMode.None))
            {
                if (h == null || !h.IsAlive) continue;
                float d = PlanarDist(h.transform.position, _campPoint);
                if (d <= _leashRadius && d < bestDist)
                {
                    best = h; bestDist = d;
                }
            }
            return best;
        }

        private void Attack(NetworkHeroMotor hero)
        {
            DamagePacket packet = new DamagePacket
            {
                AttackerObjectId = 0u,
                TargetObjectId = hero.NetworkObjectId,
                RawAmount = _data.BaseDamage,
                Type = DamageType.Physical,
                TriggersTowerAggro = false
            };
            hero.ApplyServerDamage(packet, null);
            if (_animator != null) _animator.SetTrigger("Attack");
        }

        public void ApplyServerDamage(in DamagePacket packet, StatContainer attackerStats)
        {
            if (!IsAlive) return;
            _hp = Mathf.Max(0f, _hp - packet.RawAmount);
            if (_hp <= 0f) Die(packet.AttackerObjectId);
        }

        private void Die(uint attackerId)
        {
            _dead = true;
            _hp = 0f;
            // Grant reward to killer.
            NetworkHeroMotor killer = null;
            if (attackerId != 0u)
            {
                foreach (var h in FindObjectsByType<NetworkHeroMotor>(FindObjectsSortMode.None))
                {
                    if (h != null && h.NetworkObjectId == attackerId) { killer = h; break; }
                }
            }
            if (killer == null)
            {
                // Fallback: nearest hero.
                killer = FindNearestHero(transform.position);
            }
            if (killer != null)
            {
                killer.AddGold(_data.GoldReward);
                killer.AddXP(50);
                if (_data.BuffWolf) killer.SetWolfBuff(60f);
                if (_data.BuffRune) killer.SetRuneBuff(60f);
            }

            // Death pose + Phase 6 reward FX: gold sparkle burst, then a buff ring
            // burst at the camp and a pulsing buff ring under the killer hero.
            _moving = false;
            if (_animator != null)
            {
                _animator.SetBool("IsWalking", false);
                _animator.SetBool("IsRunning", false);
                _animator.SetBool("IsAttacking", false);
                _animator.SetBool("IsDead", true);
            }
            RewardFXLibrary.SpawnGold(transform.position + Vector3.up * 1.1f, 1);
            if (_data.BuffWolf)
            {
                RewardFXLibrary.SpawnBurstRing(transform.position, RewardFXLibrary.WolfBurstColor, 6.0f, 0.9f);
                if (killer != null) RewardFXLibrary.SpawnBuffRing(killer.transform, RewardFXLibrary.WolfBuffColor, 60f, 6.4f);
            }
            if (_data.BuffRune)
            {
                RewardFXLibrary.SpawnBurstRing(transform.position, RewardFXLibrary.RuneBuffColor, 6.0f, 0.9f);
                if (killer != null) RewardFXLibrary.SpawnBuffRing(killer.transform, RewardFXLibrary.RuneBuffColor, 60f, 6.4f);
            }

            // Hide.
            if (_collider != null) _collider.enabled = false;
            foreach (var r in _renderers) if (r != null) r.enabled = false;
            var hb = GetComponent<CampEnemyHealthBar>();
            if (hb != null) hb.gameObject.SetActive(false);
            _respawnAt = Time.time + MobaMap.CampRespawnSeconds;
        }

        private void Respawn()
        {
            _dead = false;
            _hp = _maxHp;
            _healTimer = 0f;
            _moving = false;
            if (_animator != null)
            {
                _animator.Rebind();
                _animator.SetBool("IsDead", false);
                _animator.SetBool("IsWalking", false);
                _animator.SetBool("IsRunning", false);
                _animator.SetBool("IsAttacking", false);
                _animator.SetBool("IsStunned", false);
            }
            if (_collider != null) _collider.enabled = true;
            foreach (var r in _renderers) if (r != null) r.enabled = true;
            var hb = GetComponent<CampEnemyHealthBar>();
            if (hb != null) hb.gameObject.SetActive(true);
        }

        private void MoveTo(Vector3 dest)
        {
            if (_agent == null || !_agent.enabled || !_agent.isOnNavMesh) return;
            if (_agent.isStopped) _agent.isStopped = false;
            _agent.SetDestination(dest);
            _moving = true;
        }

        private void StopAgent()
        {
            _moving = false;
            if (_agent == null || !_agent.enabled || !_agent.isOnNavMesh) return;
            if (!_agent.isStopped) { _agent.isStopped = true; _agent.ResetPath(); }
        }

        private void Face(Vector3 worldPoint)
        {
            Vector3 dir = worldPoint - transform.position; dir.y = 0f;
            if (dir.sqrMagnitude < 0.0001f) return;
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), 12f * Time.deltaTime);
        }

        private static float PlanarDist(Vector3 a, Vector3 b)
        {
            Vector3 d = a - b; d.y = 0f; return d.magnitude;
        }

        private NetworkHeroMotor FindNearestHero(Vector3 pos)
        {
            NetworkHeroMotor best = null; float bestD = float.MaxValue;
            foreach (var h in FindObjectsByType<NetworkHeroMotor>(FindObjectsSortMode.None))
            {
                if (h == null || !h.IsAlive) continue;
                float d = Vector3.Distance(h.transform.position, pos);
                if (d < bestD) { best = h; bestD = d; }
            }
            return best;
        }
    }
}
