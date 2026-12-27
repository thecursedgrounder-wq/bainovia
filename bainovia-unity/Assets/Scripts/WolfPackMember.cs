using UnityEngine;
using UnityEngine.AI;
using Bainovia.Abilities;
using Bainovia.Combat;
using Bainovia.Heroes;
using Bainovia.Map;

namespace Bainovia.Map
{
    public sealed class WolfPackMember : MonoBehaviour
    {
        private Vector3 _target;
        private float _deathAt;
        private NavMeshAgent _agent;
        private float _nextAttack;
        private Collider _collider;
        private Renderer[] _renderers;
        private Animator _animator;

        public void Init(Vector3 target)
        {
            _target = target;
            _deathAt = Time.time + 60f;
            _agent = GetComponent<NavMeshAgent>();
            if (_agent != null) _agent.speed = 4f;
            _collider = GetComponent<Collider>();
            _renderers = GetComponentsInChildren<Renderer>(true);
            _animator = GetComponentInChildren<Animator>(true);
            if (_animator != null)
            {
                _animator.speed = Random.Range(0.92f, 1.12f);
                _animator.SetBool("IsDead", false);
                _animator.SetBool("IsStunned", false);
            }
        }

        private void Update()
        {
            if (Time.time >= _deathAt) { Destroy(gameObject); return; }
            bool moving = false;
            if (_agent != null && _agent.enabled && _agent.isOnNavMesh)
            {
                if (_agent.isStopped) _agent.isStopped = false;
                _agent.SetDestination(_target);
                moving = _agent.velocity.sqrMagnitude > 0.09f;
            }
            if (_animator != null)
            {
                _animator.SetBool("IsWalking", moving);
                _animator.SetBool("IsRunning", moving);
            }
            // Attack minions/turrets in range.
            if (Time.time >= _nextAttack)
            {
                _nextAttack = Time.time + 1f;
                var cols = Physics.OverlapSphere(transform.position, 2f);
                foreach (var c in cols)
                {
                    if (c == null) continue;
                    if (c.transform.root == transform.root) continue;
                    if (c.TryGetComponent<IDamageable>(out var dmg) && dmg.Team != TeamId.Neutral)
                    {
                        // only attack non-hero structures/minions: skip heroes? wolves attack minions and turrets
                        if (dmg is Bainovia.Heroes.NetworkHeroMotor) continue;
                        DamagePacket packet = new DamagePacket
                        {
                            AttackerObjectId = 0u,
                            TargetObjectId = dmg.NetworkObjectId,
                            RawAmount = 20f,
                            Type = DamageType.Physical,
                            TriggersTowerAggro = false
                        };
                        dmg.ApplyServerDamage(packet, null);
                    }
                }
            }
        }
    }
}
