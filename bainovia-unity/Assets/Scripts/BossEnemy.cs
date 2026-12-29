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
    public sealed class BossEnemy : MonoBehaviour, IDamageable
    {
        [SerializeField] private BossKind _kind = BossKind.AncientSpirit;
        [SerializeField] private Vector3 _pitCenter;
        [SerializeField] private bool _blueSide = true;

        private Bainovia.Data.MobaMap.BossData _data;
        private float _hp;
        private float _maxHp;
        private float _nextAttackTime;
        private bool _dead;
        private float _respawnAt;
        private bool _spawned;
        private float _matchStart;
        private Light _glow;
        private Collider _collider;
        private Renderer[] _renderers;
        private NavMeshAgent _agent;
        private GameObject _shardParent;
        private Animator _animator;

        public uint NetworkObjectId => 0u;
        public TeamId Team => TeamId.Neutral;
        public bool IsAlive => !_dead && _hp > 0f && _spawned;
        public float CurrentHealth => _hp;
        public float MaxHealth => _maxHp;
        public float HealthNormalized => _maxHp > 0f ? Mathf.Clamp01(_hp / _maxHp) : 0f;
        public float RespawnAt => _respawnAt;
        public BossKind Kind => _kind;

        public void Init(BossKind kind, Vector3 pitCenter, bool blueSide, Light glow)
        {
            _kind = kind;
            _pitCenter = pitCenter;
            _blueSide = blueSide;
            _glow = glow;
            _data = MobaMap.GetBoss(kind);
            _maxHp = _data.MaxHealth;
            _hp = _maxHp;
            _collider = GetComponent<Collider>();
            _renderers = GetComponentsInChildren<Renderer>(true);
            _agent = GetComponent<NavMeshAgent>();
            if (_agent != null) { _agent.speed = 0f; _agent.isStopped = true; }
        }

        // Init() runs in the editor when the scene is built, and its runtime
        // assignments (_data/_maxHp/_renderers/_glow/_shardParent) are not
        // serialized. Re-resolve them at runtime before the first Spawn().
        private void EnsureInitialized()
        {
            if (_renderers == null || _renderers.Length == 0) _renderers = GetComponentsInChildren<Renderer>(true);
            if (_collider == null) _collider = GetComponent<Collider>();
            if (_agent == null) _agent = GetComponent<NavMeshAgent>();
            if (_animator == null) _animator = GetComponentInChildren<Animator>(true);
            if (_agent != null) { _agent.speed = 0f; _agent.isStopped = true; }
            if (_shardParent == null)
            {
                Transform shards = transform.Find("Shards");
                if (shards != null) _shardParent = shards.gameObject;
            }
            if (_glow == null && transform.parent != null)
            {
                Transform glow = transform.parent.Find(name.Replace("_Boss", "_Glow"));
                if (glow != null) _glow = glow.GetComponent<Light>();
            }
            if (_maxHp <= 0f || _data.MaxHealth <= 0f)
            {
                _data = MobaMap.GetBoss(_kind);
                _maxHp = _data.MaxHealth;
                _hp = _maxHp;
            }
        }

        private void Start()
        {
            EnsureInitialized();
            _matchStart = Time.time;
            // Spawn immediately in -lanedemo (capture) mode, else at 4 min.
            bool laneDemo = false;
            foreach (var a in System.Environment.GetCommandLineArgs())
                if (string.Equals(a, "-lanedemo", System.StringComparison.OrdinalIgnoreCase)) laneDemo = true;
            if (laneDemo) Spawn();
            else StartCoroutine(DelayedSpawn(MobaMap.BossFirstSpawnSeconds));
            UpdateGlow();
        }

        private IEnumerator DelayedSpawn(float delay)
        {
            yield return new WaitForSeconds(delay);
            Spawn();
        }

        private void Spawn()
        {
            _spawned = true;
            _dead = false;
            _hp = _maxHp;
            if (_collider != null) _collider.enabled = true;
            foreach (var r in _renderers) if (r != null) r.enabled = true;
            if (_animator != null)
            {
                _animator.Rebind();
                _animator.SetBool("IsDead", false);
                _animator.SetBool("IsStunned", false);
                _animator.SetBool("IsWalking", false);
                _animator.SetBool("IsRunning", false);
            }
            UpdateGlow();
            // Start shard rotation for Ancient Spirit.
            if (_kind == BossKind.AncientSpirit && _shardParent != null)
                StartCoroutine(RotateShards());
        }

        private IEnumerator RotateShards()
        {
            while (IsAlive)
            {
                if (_shardParent != null) _shardParent.transform.Rotate(0f, 30f * Time.deltaTime, 0f);
                yield return null;
            }
        }

        private void Update()
        {
            if (!_spawned || _dead) 
            {
                if (_dead && Time.time >= _respawnAt) Spawn();
                return;
            }

            // Attack nearest hero in range.
            NetworkHeroMotor target = FindHero();
            if (target != null)
            {
                float d = Vector3.Distance(transform.position, target.transform.position);
                if (d <= _data.AttackRange)
                {
                    if (Time.time >= _nextAttackTime)
                    {
                        _nextAttackTime = Time.time + _data.AttackIntervalSeconds;
                        DamagePacket packet = new DamagePacket
                        {
                            AttackerObjectId = 0u,
                            TargetObjectId = target.NetworkObjectId,
                            RawAmount = _data.BaseDamage,
                            Type = DamageType.Arcane,
                            TriggersTowerAggro = false
                        };
                        target.ApplyServerDamage(packet, null);
                        if (_animator != null) _animator.SetTrigger("Attack");
                    }
                }
            }
        }

        private NetworkHeroMotor FindHero()
        {
            NetworkHeroMotor best = null; float bestD = float.MaxValue;
            foreach (var h in FindObjectsByType<NetworkHeroMotor>(FindObjectsSortMode.None))
            {
                if (h == null || !h.IsAlive) continue;
                float d = Vector3.Distance(h.transform.position, _pitCenter);
                if (d <= _data.AttackRange + 2f && d < bestD) { best = h; bestD = d; }
            }
            return best;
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
            if (_animator != null) _animator.SetBool("IsDead", true);
            if (_collider != null) _collider.enabled = false;
            foreach (var r in _renderers) if (r != null) r.enabled = false;
            var hb = GetComponent<BossHealthBar>();
            if (hb != null) hb.gameObject.SetActive(false);
            UpdateGlow();
            _respawnAt = Time.time + MobaMap.BossRespawnSeconds;

            // Reward.
            NetworkHeroMotor killer = FindHeroById(attackerId);
            if (killer == null) killer = FindNearestHero(transform.position);
            if (killer != null)
            {
                if (_kind == BossKind.AncientSpirit)
                {
                    foreach (var h in FindObjectsByType<NetworkHeroMotor>(FindObjectsSortMode.None))
                    {
                        if (h == null || !h.IsAlive) continue;
                        if (h.Team != killer.Team) continue;
                        h.SetTeamDamageBuff(90f);
                        h.SetTeamRuneBuff(90f);
                        RewardFXLibrary.SpawnBuffRing(h.transform, RewardFXLibrary.TeamBuffColor, 90f, 6.6f);
                    }
                    RewardFXLibrary.SpawnBurstRing(transform.position, RewardFXLibrary.BossBurstColor, 9.5f, 1.15f);
                }
                else
                {
                    SpawnWolfPack(_blueSide);
                    RewardFXLibrary.SpawnBuffRing(killer.transform, RewardFXLibrary.WolfBuffColor, 90f, 6.6f);
                    RewardFXLibrary.SpawnBurstRing(transform.position, RewardFXLibrary.WolfBurstColor, 9.5f, 1.15f);
                }
            }
            // Phase 6 reward FX: gold sparkle burst at the pit centre.
            RewardFXLibrary.SpawnGold(transform.position + Vector3.up * 1.5f, 2);
        }

        private void UpdateGlow()
        {
            if (_glow != null)
            {
                _glow.intensity = IsAlive ? 1.6f : 0.2f;
            }
        }

        private NetworkHeroMotor FindHeroById(uint id)
        {
            if (id == 0u) return null;
            foreach (var h in FindObjectsByType<NetworkHeroMotor>(FindObjectsSortMode.None))
                if (h != null && h.NetworkObjectId == id) return h;
            return null;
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

        private void SpawnWolfPack(bool blueSide)
        {
            // Blue side pit sends wolves down bottom lane, red side down top lane.
            Vector2[] lanePoints;
            if (blueSide)
            {
                // bottom lane (blue side) -> toward red base
                lanePoints = MobaMap.BlueLanes[2].BluePoints; // bottom lane
            }
            else
            {
                lanePoints = MobaMap.BlueLanes[0].BluePoints; // top lane
            }
            Vector3 target = blueSide ? new Vector3(78f, 0f, 78f) : new Vector3(-78f, 0f, -78f);
            // reverse direction for red side (walk toward blue base)
            if (!blueSide) target = new Vector3(-78f, 0f, -78f);

            // Phase 6: real Thunder Wolf models from the reward FX pool; the
            // old primitive capsule remains only as a fallback.
            GameObject template = RewardFXLibrary.Instance != null ? RewardFXLibrary.Instance.WolfPackTemplate : null;
            for (int i = 0; i < 6; i++)
            {
                Vector3 pos = _pitCenter + new Vector3(i * 0.5f, 0f, 0f);
                GameObject go;
                if (template != null)
                {
                    go = Instantiate(template, pos, Quaternion.Euler(0f, 180f, 0f));
                    go.name = "WolfPack_" + i;
                    go.SetActive(true);
                }
                else
                {
                    go = new GameObject("WolfPack_" + i);
                    go.transform.position = pos;
                    var body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                    body.transform.SetParent(go.transform, false);
                    body.transform.localScale = new Vector3(0.6f, 0.6f, 0.6f);
                }
                var agent = go.AddComponent<NavMeshAgent>();
                agent.speed = 4f;
                agent.radius = 0.35f;
                agent.height = 1.4f;
                agent.baseOffset = 0f;
                agent.stoppingDistance = 0.3f;
                var wpm = go.AddComponent<WolfPackMember>();
                wpm.Init(target);
            }
        }

        public void SetShardParent(GameObject sp) => _shardParent = sp;
    }
}
