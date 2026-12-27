using System.Collections.Generic;
using FishNet.Object;
using FishNet.Object.Prediction;
using FishNet.Transporting;
using UnityEngine;
using Bainovia.Combat;
using Bainovia.Abilities;
using Bainovia.Data;
using Bainovia.Map;
using Bainovia.Core;

namespace Bainovia.Heroes
{
    [RequireComponent(typeof(CharacterController))]
    public sealed class NetworkHeroMotor : NetworkBehaviour, IDamageable
    {
        public struct MoveInputData : IReplicateData
        {
            public Vector2 MoveAxes;
            public float YawDegrees;
            public bool JumpPressed;
            public bool DashPressed;

            private uint _tick;
            public void Dispose() { }
            public uint GetTick() => _tick;
            public void SetTick(uint value) => _tick = value;
        }

        public struct ReconcileState : IReconcileData
        {
            public Vector3 Position;
            public Quaternion Rotation;
            public float VerticalVelocity;
            public uint DashRemainingTicks;
            public Vector3 DashDirection;

            private uint _tick;
            public void Dispose() { }
            public uint GetTick() => _tick;
            public void SetTick(uint value) => _tick = value;
        }

        [Header("Movement Tuning")]
        [SerializeField] private float _gravity = -28f;
        [SerializeField] private float _jumpImpulse = 9.5f;
        [SerializeField] private float _dashSpeed = 16.5f;
        [SerializeField] private uint _dashDurationTicks = 12; // 200ms at 60Hz

        [Header("Combat")]
        [SerializeField] private TeamId _team = TeamId.NorthStormborn;
        [SerializeField] private float _maxHealth = 600f;

        [Header("Respawn")]
        [SerializeField] private float _respawnDelaySeconds = 5f;

        private CharacterController _controller;
        private readonly StatContainer _stats = new StatContainer();
        private float _verticalVelocity;
        private uint _dashRemainingTicks;
        private Vector3 _dashDirection;
        private bool _isRootedOrStunned;
        private float _currentHealth;
        private int _gold;
        private int _kills;
        private int _deaths;
        private int _assists;
        private int _cs;
        private readonly List<string> _items = new List<string>();
        private uint _lastAttackerObjectId;
        private readonly List<(uint attackerId, float time)> _recentDamagers = new List<(uint, float)>();
        private float _teamDamageBuffTimer;
        private float _teamRuneBuffTimer;
        private bool _teamDamageBuffApplied;
        private bool _teamRuneBuffApplied;
        private float _wolfBuffTimer;
        private float _runeBuffTimer;
        private float _attackTimer;
        private float _lastBasicAttackTime;
        private Vector3 _spawnPosition;
        private Quaternion _spawnRotation;
        private bool _respawnPending;
        private uint _respawnTick;

        public StatContainer Stats => _stats;
        public uint NetworkObjectId => (uint)base.ObjectId;
        public TeamId Team => _team;
        public bool IsAlive => _currentHealth > 0f;
        public float CurrentHealth => _currentHealth;
        public float MaxHealth => _maxHealth;
        public int Gold => _gold;
        public int Kills => _kills;
        public int Deaths => _deaths;
        public int Assists => _assists;
        public int CS => _cs;
        public System.Collections.Generic.IReadOnlyList<string> Items => _items;
        public int ItemCount => _items.Count;
        public float RespawnRemaining
        {
            get
            {
                if (!_respawnPending) return 0f;
                if (base.TimeManager == null) return 0f;
                uint cur = base.TimeManager.Tick;
                if (cur >= _respawnTick) return 0f;
                return (_respawnTick - cur) / 60f;
            }
        }
        public bool HasWolfBuff => _wolfBuffTimer > 0f;
        public bool HasRuneBuff => _runeBuffTimer > 0f;
        public bool HasTeamDamageBuff => _teamDamageBuffTimer > 0f;
        public bool HasTeamRuneBuff => _teamRuneBuffTimer > 0f;
        public int BasicAttackHitCount { get; private set; }
        public float LastBasicAttackTimeValue => _lastBasicAttackTime;

        private void Awake()
        {
            _controller = GetComponent<CharacterController>();
            _stats.SetBaseStat(StatType.MoveSpeed, 440f); // 4.4 m/s in Unity meters
            _stats.SetBaseStat(StatType.MaxHealth, _maxHealth);
            _stats.SetBaseStat(StatType.PhysicalMight, MobaMap.HeroBaseDamage);
            _stats.SetBaseStat(StatType.AttackSpeed, MobaMap.HeroBaseAttackSpeed);
            _currentHealth = _maxHealth;
        }

        [Server]
        public void ApplyServerDamage(in DamagePacket packet, StatContainer attackerStats)
        {
            if (!IsAlive) return;

            _lastAttackerObjectId = packet.AttackerObjectId;
            if (packet.AttackerObjectId != 0 && packet.AttackerObjectId != NetworkObjectId)
            {
                // Track recent damagers for assist credit (10 s window).
                float now = Time.time;
                _recentDamagers.RemoveAll(e => now - e.time > 10f);
                _recentDamagers.Add((packet.AttackerObjectId, now));
            }
            float damage = CombatMath.ResolveFinalDamage(packet, attackerStats, _stats);
            _currentHealth = Mathf.Max(0f, _currentHealth - damage);
            if (_currentHealth <= 0f)
                ServerDie();
        }

        [Server]
        private void ServerDie()
        {
            if (_respawnPending) return;

            _respawnPending = true;
            _deaths++;
            // Credit the killer.
            if (_lastAttackerObjectId != 0 && _lastAttackerObjectId != NetworkObjectId)
            {
                foreach (var h in FindObjectsByType<NetworkHeroMotor>(FindObjectsSortMode.None))
                {
                    if (h.NetworkObjectId == _lastAttackerObjectId)
                    {
                        h.AddKill();
                        h.AddGold(MobaMap.HeroKillGold);
                        break;
                    }
                }
            }
            // Assists: distinct teammates of the killer (excluding the killer)
            // who damaged this victim within the last 10 s.
            TeamId killerTeam = _team;
            NetworkHeroMotor killerHero = null;
            foreach (var h in FindObjectsByType<NetworkHeroMotor>(FindObjectsSortMode.None))
            {
                if (h.NetworkObjectId == _lastAttackerObjectId) { killerHero = h; killerTeam = h.Team; break; }
            }
            var assistIds = new HashSet<uint>();
            float now = Time.time;
            if (killerHero != null)
            {
                foreach (var e in _recentDamagers)
                {
                    if (now - e.time > 10f) continue;
                    if (e.attackerId == _lastAttackerObjectId) continue;
                    bool onTeam = false;
                    foreach (var h in FindObjectsByType<NetworkHeroMotor>(FindObjectsSortMode.None))
                    {
                        if (h.NetworkObjectId == e.attackerId && h.Team == killerTeam) { onTeam = true; break; }
                    }
                    if (onTeam) assistIds.Add(e.attackerId);
                }
            }
            foreach (var aid in assistIds)
            {
                foreach (var h in FindObjectsByType<NetworkHeroMotor>(FindObjectsSortMode.None))
                {
                    if (h.NetworkObjectId == aid) { h.AddAssist(); break; }
                }
            }
            _recentDamagers.Clear();

            // Report to match state.
            var ms = MobaMatchState.Instance;
            if (ms != null)
            {
                string deadName = gameObject.name;
                string killerName = "Unknown";
                foreach (var h in FindObjectsByType<NetworkHeroMotor>(FindObjectsSortMode.None))
                {
                    if (h.NetworkObjectId == _lastAttackerObjectId) { killerName = h.gameObject.name; break; }
                }
                ms.OnHeroKilled(_team, deadName, killerName, killerTeam);
                Debug.Log($"HERO KILL: killer={killerName} victim={deadName} assists={assistIds.Count} | killer K/D/A after = { (killerHero != null ? killerHero.Kills : 0)}/{ (killerHero != null ? killerHero.Deaths : 0)}/{ (killerHero != null ? killerHero.Assists : 0)}");
            }
            _isRootedOrStunned = true;
            _dashRemainingTicks = 0;
            _respawnTick = base.TimeManager.Tick + (uint)Mathf.CeilToInt(Mathf.Max(0f, _respawnDelaySeconds) * 60f);
            ObserversRpcOnDied();
        }

        [Server]
        private void ServerRespawn()
        {
            _respawnPending = false;
            _recentDamagers.Clear();
            _currentHealth = _maxHealth;
            _verticalVelocity = 0f;
            _isRootedOrStunned = false;
            _attackTimer = 0f;

            _controller.enabled = false;
            transform.SetPositionAndRotation(_spawnPosition, _spawnRotation);
            _controller.enabled = true;

            ObserversRpcOnRespawned();
        }

        [ObserversRpc]
        private void ObserversRpcOnDied()
        {
            _currentHealth = 0f;
            _isRootedOrStunned = true;
            _dashRemainingTicks = 0;
        }

        [ObserversRpc]
        private void ObserversRpcOnRespawned()
        {
            _respawnPending = false;
            _recentDamagers.Clear();
            _currentHealth = _maxHealth;
            _verticalVelocity = 0f;
            _isRootedOrStunned = false;
            _dashRemainingTicks = 0;

            _controller.enabled = false;
            transform.SetPositionAndRotation(_spawnPosition, _spawnRotation);
            _controller.enabled = true;
        }

        public override void OnStartServer()
        {
            base.OnStartServer();
            _spawnPosition = transform.position;
            _spawnRotation = transform.rotation;
        }

        public override void OnStartNetwork()
        {
            base.OnStartNetwork();
            base.TimeManager.OnTick += OnTick;
        }

        public override void OnStopNetwork()
        {
            base.OnStopNetwork();
            if (base.TimeManager != null)
            {
                base.TimeManager.OnTick -= OnTick;
            }
        }

        public void SetControlLocked(bool locked) => _isRootedOrStunned = locked;
        public void SetTeam(TeamId team) => _team = team;

        public void AddGold(int amount) => _gold += amount;
        public void AddKill() => _kills++;
        public void AddAssist() => _assists++;
        public void AddCS() => _cs++;

        public bool TryBuyItem(int itemIndex, out string reason)
        {
            reason = "";
            if (itemIndex < 0 || itemIndex >= MobaItems.Items.Length)
            {
                reason = "Unknown item";
                return false;
            }
            if (_items.Count >= MobaItems.MaxItems)
            {
                reason = "Item slots full";
                return false;
            }
            if (!MobaMap.IsInShopRange(transform.position))
            {
                reason = "Not in shop range";
                return false;
            }
            var item = MobaItems.Items[itemIndex];
            if (_gold < item.Cost)
            {
                reason = "Not enough gold";
                return false;
            }
            _gold -= item.Cost;
            if (_gold < 0) _gold = 0;
            int sourceId = _items.Count * 100 + itemIndex + 1;
            _items.Add(item.Name);
            ApplyItem(item, sourceId);
            Debug.Log("SHOP BUY: " + gameObject.name + " bought " + item.Name + " goldLeft=" + _gold + " items=" + _items.Count);
            return true;
        }

        private void ApplyItem(MobaItems.ItemDef item, int sourceId)
        {
            var mod = new StatModifier(sourceId, item.Stat, item.Op, item.Value);
            if (item.Stat == StatType.MaxHealth)
            {
                float oldMax = _stats.GetStat(StatType.MaxHealth);
                _stats.AddModifier(in mod);
                float newMax = _stats.GetStat(StatType.MaxHealth);
                _maxHealth = newMax;
                _currentHealth += (newMax - oldMax);
                if (_currentHealth > newMax) _currentHealth = newMax;
                if (_currentHealth < 0f) _currentHealth = 0f;
            }
            else
            {
                _stats.AddModifier(in mod);
            }
        }
        [Server]
        private bool TryBasicAttack()
        {
            IDamageable best = null;
            Transform bestT = null;
            float bestDist = MobaMap.HeroAttackRange;

            // Heroes.
            foreach (var h in FindObjectsByType<NetworkHeroMotor>(FindObjectsSortMode.None))
            {
                if (h == this || !h.IsAlive || h.Team == _team) continue;
                float d = Vector3.Distance(transform.position, h.transform.position);
                if (d > MobaMap.HeroAttackRange || d > bestDist) continue;
                Vector3 dir = h.transform.position - transform.position; dir.y = 0f;
                if (dir.sqrMagnitude < 0.0001f) continue;
                best = h; bestT = h.transform; bestDist = d;
            }
            // Lane minions.
            foreach (var m in FindObjectsByType<LaneMinionUnit>(FindObjectsSortMode.None))
            {
                if (!m.IsAlive || m.Team == _team) continue;
                float d = Vector3.Distance(transform.position, m.transform.position);
                if (d > MobaMap.HeroAttackRange || d > bestDist) continue;
                Vector3 dir = m.transform.position - transform.position; dir.y = 0f;
                if (dir.sqrMagnitude < 0.0001f) continue;
                best = m; bestT = m.transform; bestDist = d;
            }
            // Camp enemies (neutral team counts as enemy).
            foreach (var c in FindObjectsByType<CampEnemy>(FindObjectsSortMode.None))
            {
                if (!c.IsAlive || c.Team == _team) continue;
                float d = Vector3.Distance(transform.position, c.transform.position);
                if (d > MobaMap.HeroAttackRange || d > bestDist) continue;
                Vector3 dir = c.transform.position - transform.position; dir.y = 0f;
                if (dir.sqrMagnitude < 0.0001f) continue;
                best = c; bestT = c.transform; bestDist = d;
            }

            if (best == null || bestT == null) return false;

            Vector3 face = bestT.position - transform.position; face.y = 0f;
            if (face.sqrMagnitude > 0.0001f) transform.rotation = Quaternion.LookRotation(face);

            float damage = _stats.GetStat(StatType.PhysicalMight);
            if (damage <= 0f) damage = 1f;

            DamagePacket packet = new DamagePacket
            {
                AttackerObjectId = NetworkObjectId,
                TargetObjectId = best.NetworkObjectId,
                RawAmount = damage,
                Type = DamageType.Physical,
                TriggersTowerAggro = false
            };
            best.ApplyServerDamage(packet, _stats);

            float now = Time.time;
            float since = _lastBasicAttackTime > 0f ? now - _lastBasicAttackTime : 0f;
            _lastBasicAttackTime = now;
            BasicAttackHitCount++;
            Debug.Log($"BASIC ATTACK: {gameObject.name} hit {bestT.name} dmg={damage:F1} t={now:F3}s sinceLast={since:F3}s aspd={_stats.GetStat(StatType.AttackSpeed):F2}");
            return true;
        }

        public void SetWolfBuff(float seconds) => _wolfBuffTimer = Mathf.Max(_wolfBuffTimer, seconds);
        public void SetRuneBuff(float seconds) => _runeBuffTimer = Mathf.Max(_runeBuffTimer, seconds);
        public void SetTeamDamageBuff(float seconds)
        {
            if (!_teamDamageBuffApplied)
            {
                float baseVal = _stats.GetStat(StatType.PhysicalMight); // current; store original? approximate
                _stats.SetBaseStat(StatType.PhysicalMight, baseVal * 1.25f);
                _teamDamageBuffApplied = true;
            }
            _teamDamageBuffTimer = Mathf.Max(_teamDamageBuffTimer, seconds);
        }
        public void SetTeamRuneBuff(float seconds)
        {
            if (!_teamRuneBuffApplied)
            {
                float baseVal = _stats.GetStat(StatType.ArcaneRunePower);
                _stats.SetBaseStat(StatType.ArcaneRunePower, baseVal * 1.25f);
                _teamRuneBuffApplied = true;
            }
            _teamRuneBuffTimer = Mathf.Max(_teamRuneBuffTimer, seconds);
        }

        private void OnTick()
        {
            if (base.IsServerInitialized && _respawnPending && base.TimeManager.Tick >= _respawnTick)
                ServerRespawn();

            if (base.IsServerInitialized)
            {
                _stats.TickExpirations(base.TimeManager.Tick);
                float dt = (float)base.TimeManager.TickDelta;
                if (_wolfBuffTimer > 0f) _wolfBuffTimer = Mathf.Max(0f, _wolfBuffTimer - dt);
                if (_runeBuffTimer > 0f) _runeBuffTimer = Mathf.Max(0f, _runeBuffTimer - dt);
                if (_teamDamageBuffTimer > 0f)
                {
                    _teamDamageBuffTimer = Mathf.Max(0f, _teamDamageBuffTimer - dt);
                    if (_teamDamageBuffTimer <= 0f && _teamDamageBuffApplied)
                    {
                        float cur = _stats.GetStat(StatType.PhysicalMight);
                        _stats.SetBaseStat(StatType.PhysicalMight, cur / 1.25f);
                        _teamDamageBuffApplied = false;
                    }
                }
                if (_teamRuneBuffTimer > 0f)
                {
                    _teamRuneBuffTimer = Mathf.Max(0f, _teamRuneBuffTimer - dt);
                    if (_teamRuneBuffTimer <= 0f && _teamRuneBuffApplied)
                    {
                        float cur = _stats.GetStat(StatType.ArcaneRunePower);
                        _stats.SetBaseStat(StatType.ArcaneRunePower, cur / 1.25f);
                        _teamRuneBuffApplied = false;
                    }
                }

                // Basic attack on a timer. Attack speed stat shortens the interval.
                if (IsAlive && !_isRootedOrStunned)
                {
                    _attackTimer -= dt;
                    if (_attackTimer <= 0f)
                    {
                        if (TryBasicAttack())
                        {
                            float aspd = Mathf.Max(0.1f, _stats.GetStat(StatType.AttackSpeed));
                            _attackTimer = 1f / aspd;
                        }
                        else
                        {
                            _attackTimer = 0f;
                        }
                    }
                }
            }

            if (!IsAlive)
                return;

            if (base.IsOwner)
            {
                GatherClientInput(out MoveInputData input);
                SimulateMovement(input, ReplicateState.Ticked | ReplicateState.Created);
            }
            else if (base.IsServerInitialized)
            {
                SimulateMovement(default, ReplicateState.Ticked);
            }
        }

        public override void CreateReconcile()
        {
            if (!base.IsServerInitialized) return;

            ReconcileState state = new ReconcileState
            {
                Position = transform.position,
                Rotation = transform.rotation,
                VerticalVelocity = _verticalVelocity,
                DashRemainingTicks = _dashRemainingTicks,
                DashDirection = _dashDirection
            };
            Reconcile(state);
        }

        private void GatherClientInput(out MoveInputData input)
        {
            input = default;
            input.MoveAxes = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
            if (input.MoveAxes.sqrMagnitude > 1f)
                input.MoveAxes.Normalize();

            Camera cam = Camera.main;
            input.YawDegrees = cam != null ? cam.transform.eulerAngles.y : transform.eulerAngles.y;
            input.JumpPressed = Input.GetButton("Jump");
            input.DashPressed = Input.GetKey(KeyCode.LeftShift);
        }

        [Replicate]
        private void SimulateMovement(MoveInputData input, ReplicateState state = ReplicateState.Invalid, Channel channel = Channel.Unreliable)
        {
            float dt = (float)base.TimeManager.TickDelta;

            if (_isRootedOrStunned)
            {
                _dashRemainingTicks = 0;
                ApplyGravityAndMove(Vector3.zero, dt);
                return;
            }

            Quaternion targetYaw = Quaternion.Euler(0f, input.YawDegrees, 0f);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetYaw, 20f * dt);

            Vector3 planarDir = (transform.forward * input.MoveAxes.y + transform.right * input.MoveAxes.x).normalized;

            if (input.DashPressed && _dashRemainingTicks == 0 && planarDir.sqrMagnitude > 0.01f)
            {
                _dashRemainingTicks = _dashDurationTicks;
                _dashDirection = planarDir;
            }

            Vector3 horizontalVelocity;
            if (_dashRemainingTicks > 0)
            {
                _dashRemainingTicks--;
                horizontalVelocity = _dashDirection * _dashSpeed;
            }
            else
            {
                float speedMeters = _stats.GetStat(StatType.MoveSpeed) * 0.01f;
                horizontalVelocity = planarDir * speedMeters;
            }

            if (_controller.isGrounded && _verticalVelocity < 0f)
                _verticalVelocity = -2f;

            if (input.JumpPressed && _controller.isGrounded && _dashRemainingTicks == 0)
                _verticalVelocity = _jumpImpulse;

            ApplyGravityAndMove(horizontalVelocity, dt);
        }

        private void ApplyGravityAndMove(Vector3 horizontalVelocity, float dt)
        {
            _verticalVelocity += _gravity * dt;
            Vector3 displacement = (horizontalVelocity + Vector3.up * _verticalVelocity) * dt;
            _controller.Move(displacement);
        }

        [Reconcile]
        private void Reconcile(ReconcileState state, Channel channel = Channel.Unreliable)
        {
            transform.SetPositionAndRotation(state.Position, state.Rotation);
            _verticalVelocity = state.VerticalVelocity;
            _dashRemainingTicks = state.DashRemainingTicks;
            _dashDirection = state.DashDirection;
        }
    }
}
