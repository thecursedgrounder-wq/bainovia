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
using Bainovia.Netcode;

namespace Bainovia.Heroes
{
    // Server-authoritative hero motor (Phase 12 seam): all gameplay state lives on the host.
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

        [Header("Phase 8 kit - rune resource")]
        [SerializeField] private float _maxMana = 300f;
        [SerializeField] private float _manaRegenPerSecond = 6f;
        [SerializeField] private float _baseArcanePower = 50f;

        private CharacterController _controller;
        private Animator _animator;
        [SerializeField] private RuntimeAnimatorController _animatorController;

        // Autoplay support for soak tests.
        public bool AutoplayEnabled;
        public Vector2 _autoplayMove;
        public float _autoplayYaw;
        public bool _autoplayJump;
        public bool _autoplayDash;
        private readonly StatContainer _stats = new StatContainer();
        private float _verticalVelocity;
        private uint _dashRemainingTicks;
        private Vector3 _dashDirection;
        private bool _isRootedOrStunned;
        public bool PreferStructures;
        private float _currentHealth;
        private float _mana;
        private uint _rootedUntilTick;
        private uint _silencedUntilTick;
        private uint _windSurgeUntilTick;
        private float _windSurgeBonusFlat;
        private float _windSurgeSlowPercent;
        private float _windSurgeSlowSeconds;
        private int _gold;
        private int _kills;
        private int _deaths;
        private int _assists;
        private int _cs;
        private int _xp;
        private float _passiveGoldAccum;
        private int _level = 1;
        private const int MaxLevel = 10;
        private readonly List<string> _items = new List<string>();
        private readonly List<int> _itemSourceIds = new List<int>();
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
        public uint LastAttackerId => _lastAttackerObjectId;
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
        public float Mana => _mana;
        public float MaxMana => _stats.GetStat(StatType.MaxRuneEnergy);
        public bool IsStunnedOrRooted => _isRootedOrStunned;
        public bool IsSilenced => _silencedUntilTick != 0u && base.TimeManager != null && base.TimeManager.Tick < _silencedUntilTick;
        public bool HasWindSurgeCharge => _windSurgeUntilTick != 0u && base.TimeManager != null && base.TimeManager.Tick < _windSurgeUntilTick;
        // Recall (Phase 87): B key channels 8 s back to spawn.
        private bool _recallActive;
        private float _recallStartTime;
        private const float RecallChannelSeconds = 8f;
        private float _recallCancelledUntil;
        public bool IsRecalling => _recallActive;
        public float RecallTimeLeft => _recallActive ? Mathf.Max(0f, RecallChannelSeconds - (Time.time - _recallStartTime)) : 0f;
        public bool RecallCancelledVisible => Time.time < _recallCancelledUntil;
        public int WindSurgeConsumeCount { get; private set; }

        private void Awake()
        {
            _controller = GetComponent<CharacterController>();
            if (_animator == null) _animator = GetComponentInChildren<Animator>();
            if (_animator != null && _animator.runtimeAnimatorController == null && _animatorController != null)
                _animator.runtimeAnimatorController = _animatorController;
            if (_animator != null && _animator.runtimeAnimatorController == null)
            {
                var resCtrl = Resources.Load<RuntimeAnimatorController>("WerebearAnimator");
                if (resCtrl != null) _animator.runtimeAnimatorController = resCtrl;
            }
            _stats.SetBaseStat(StatType.MoveSpeed, 440f); // 4.4 m/s in Unity meters
            _stats.SetBaseStat(StatType.MaxHealth, _maxHealth);
            _stats.SetBaseStat(StatType.PhysicalMight, MobaMap.HeroBaseDamage);
            _stats.SetBaseStat(StatType.AttackSpeed, MobaMap.HeroBaseAttackSpeed);
            _stats.SetBaseStat(StatType.MaxRuneEnergy, _maxMana);
            _stats.SetBaseStat(StatType.EnergyRegen, _manaRegenPerSecond);
            _stats.SetBaseStat(StatType.ArcaneRunePower, _baseArcanePower);
            _currentHealth = _maxHealth;
            _mana = _maxMana;
        }

        [Server]
        public void KillForProbe()
        {
            _currentHealth = 0f;
            _lastAttackerObjectId = 0u;
            ServerDie();
        }

        public void ApplyServerDamage(in DamagePacket packet, StatContainer attackerStats)
        {
            if (!IsAlive) return;
            // Recall cancels instantly on damage.
            if (_recallActive) CancelRecall();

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
            // Phase 22: combat feedback — damage number + hit reaction.
            SpawnDamageNumber(damage, new Color(1f, 0.3f, 0.3f, 1f));
            if (_currentHealth <= 0f)
                ServerDie();
        }

        [Server]
        private void ServerDie()
        {
            if (_respawnPending) return;

            _respawnPending = true;
            _deaths++;
            // Sound: own death.
            if (base.IsOwner) AudioManager.Play("own_death");
            // Credit the killer.
            if (_lastAttackerObjectId != 0 && _lastAttackerObjectId != NetworkObjectId)
            {
                foreach (var h in FindObjectsByType<NetworkHeroMotor>(FindObjectsSortMode.None))
                {
                    if (h.NetworkObjectId == _lastAttackerObjectId)
                    {
                        h.AddKill();
                        h.AddGold(MobaMap.HeroKillGold);
                        h.AddXP(MobaMap.HeroKillXp);
                        AudioManager.Play("hero_kill");
                        // Assist gold: nearby teammates of the killer get a share.
                        foreach (var ally in FindObjectsByType<NetworkHeroMotor>(FindObjectsSortMode.None))
                        {
                            if (ally == h || ally.Team != h.Team || !ally.IsAlive) continue;
                            float dist = Vector3.Distance(ally.transform.position, transform.position);
                            if (dist <= 20f) { ally.AddGold(MobaMap.HeroKillGold / 4); ally.AddXP(MobaMap.HeroKillXp / 4); }
                        }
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

            }
            _isRootedOrStunned = true;
            _dashRemainingTicks = 0;
            _windSurgeUntilTick = 0u;
            ClearKitModifierSourcesServer();
            float respawnSec = 5f + (_level - 1) * (20f / 9f);
            _respawnTick = base.TimeManager.Tick + (uint)Mathf.CeilToInt(Mathf.Max(0f, respawnSec) * 60f);

            ObserversRpcOnDied();
        }

        [Server]
        private void ServerRespawn()
        {
            _respawnPending = false;
            _recentDamagers.Clear();
            _currentHealth = _maxHealth;
            _mana = MaxMana;
            _verticalVelocity = 0f;
            _isRootedOrStunned = false;
            _rootedUntilTick = 0u;
            _attackTimer = 0f;
            _windSurgeUntilTick = 0u;
            _silencedUntilTick = 0u;
            ClearKitModifierSourcesServer();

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
            _windSurgeUntilTick = 0u;
        }

        [ObserversRpc]
        private void ObserversRpcOnRespawned()
        {
            _respawnPending = false;
            _recentDamagers.Clear();
            _currentHealth = _maxHealth;
            _mana = MaxMana;
            _verticalVelocity = 0f;
            _isRootedOrStunned = false;
            _dashRemainingTicks = 0;
            _windSurgeUntilTick = 0u;

            _controller.enabled = false;
            transform.SetPositionAndRotation(_spawnPosition, _spawnRotation);
            _controller.enabled = true;
        }

        private static readonly System.Collections.Generic.List<NetworkHeroMotor> _allHeroes = new System.Collections.Generic.List<NetworkHeroMotor>();
        public static System.Collections.Generic.IReadOnlyList<NetworkHeroMotor> AllHeroes => _allHeroes;

        public override void OnStartServer()
        {
            base.OnStartServer();
            _spawnPosition = transform.position;
            _spawnRotation = transform.rotation;
            if (!_allHeroes.Contains(this)) _allHeroes.Add(this);
        }

        public override void OnStopServer()
        {
            base.OnStopServer();
            _allHeroes.Remove(this);
        }

        public override void OnStartNetwork()
        {
            base.OnStartNetwork();
            if (_spawnPosition == Vector3.zero) _spawnPosition = transform.position;
            if (_spawnRotation == Quaternion.identity) _spawnRotation = transform.rotation;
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

        // Recall (Phase 87).
        public bool StartRecall()
        {
            if (!IsAlive) return false;
            if (_recallActive) return false;
            _recallActive = true;
            _recallStartTime = Time.time;
            _isRootedOrStunned = true;
            return true;
        }

        public void CancelRecall()
        {
            if (!_recallActive) return;
            _recallActive = false;
            _isRootedOrStunned = false;
            _recallCancelledUntil = Time.time + 2f;
        }

        private void CompleteRecall()
        {
            if (!_recallActive) return;
            _recallActive = false;
            _isRootedOrStunned = false;
            _verticalVelocity = 0f;
            _dashRemainingTicks = 0;
            Vector2 spawn2 = (_team == TeamId.NorthStormborn) ? MobaMap.BlueSpawn : MobaMap.Mirror(MobaMap.BlueSpawn);
            Vector3 spawn = MobaMap.Ground(spawn2);
            if (_controller != null) _controller.enabled = false;
            transform.position = spawn;
            if (_controller != null) _controller.enabled = true;
            _currentHealth = _maxHealth;
            _mana = MaxMana;
        }

        private void Update()
        {
            if (!base.IsServerInitialized) return;
            if (!IsAlive) { if (_recallActive) CancelRecall(); return; }
            if (!_recallActive) return;
            Vector2 axes;
            if (AutoplayEnabled) axes = _autoplayMove;
            else axes = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
            if (axes.sqrMagnitude > 0.01f) { CancelRecall(); return; }
            if (Time.time - _recallStartTime >= RecallChannelSeconds)
                CompleteRecall();
        }

        private static uint SecondsToTicks(float seconds) => (uint)Mathf.Max(0, Mathf.CeilToInt(seconds * 60f));

        [Server]
        public void ApplyStunOrRootServer(float seconds)
        {
            if (base.TimeManager == null || seconds <= 0f) return;
            _isRootedOrStunned = true;
            _dashRemainingTicks = 0;
            uint until = base.TimeManager.Tick + SecondsToTicks(seconds);
            _rootedUntilTick = (uint)Mathf.Max(_rootedUntilTick, until);
        }

        [Server]
        public void ApplySilenceServer(float seconds)
        {
            if (base.TimeManager == null || seconds <= 0f) return;
            _silencedUntilTick = (uint)Mathf.Max(_silencedUntilTick, base.TimeManager.Tick + SecondsToTicks(seconds));
        }

        /// <summary>Spend rune energy for an ability cast. Returns false (and spends nothing) when short.</summary>
        [Server]
        public bool TrySpendMana(float amount)
        {
            if (amount <= 0f) return true;
            if (_mana + 0.001f < amount) return false;
            _mana = Mathf.Max(0f, _mana - amount);
            return true;
        }

        [Server]
        public void RestoreManaServer(float amount)
        {
            _mana = Mathf.Clamp(_mana + Mathf.Max(0f, amount), 0f, MaxMana);
        }

        /// <summary>Heal on the server. Incoming healing is cut by the HealingReduction stat (Cinder Brand).</summary>
        [Server]
        public float HealServer(float amount)
        {
            if (!IsAlive || amount <= 0f) return 0f;
            float cut = Mathf.Clamp(_stats.GetStat(StatType.HealingReduction), 0f, 0.9f);
            float eff = amount * (1f - cut);
            float before = _currentHealth;
            _currentHealth = Mathf.Min(_maxHealth, _currentHealth + eff);
            float healed = _currentHealth - before;
            return healed;
        }

        /// <summary>
        /// Apply (or refresh) a timed kit modifier. Refreshing never stacks: any
        /// previous modifier from the same kit source is removed first.
        /// </summary>
        [Server]
        public void ApplyKitModifierServer(int sourceId, StatType stat, ModifierOp op, float value, float seconds, bool refreshOnly = true)
        {
            if (base.TimeManager == null || seconds <= 0f) return;
            uint expiry = base.TimeManager.Tick + SecondsToTicks(seconds);
            _stats.RemoveModifiersFromSource(sourceId);
            _stats.AddModifier(new StatModifier(sourceId, stat, op, value, expiry));
        }

        /// <summary>
        /// Apply a kit slow (negative MoveSpeed percent). Strongest slow wins:
        /// a weaker slow never overwrites a stronger active one; the same or a
        /// stronger slow replaces every other slow source so slows never stack.
        /// </summary>
        [Server]
        public void ApplyKitSlowServer(int sourceId, float slowPercent, float seconds)
        {
            if (base.TimeManager == null || slowPercent <= 0f || seconds <= 0f) return;
            float newSlow = Mathf.Clamp(slowPercent, 0f, 0.9f);
            for (int i = 0; i < KitSourceIds.AllSlowSources.Length; i++)
            {
                int s = KitSourceIds.AllSlowSources[i];
                if (s == sourceId) continue;
                if (!_stats.HasModifierFromSource(s)) continue;
                float cur = Mathf.Abs(_stats.GetModifierTotal(s, StatType.MoveSpeed));
                if (cur > newSlow + 0.0001f)
                {
                    return;
                }
            }
            uint now = base.TimeManager.Tick;
            for (int i = 0; i < KitSourceIds.AllSlowSources.Length; i++)
            {
                int s = KitSourceIds.AllSlowSources[i];
                if (s != sourceId) _stats.RemoveModifiersFromSource(s);
            }
            _stats.RemoveModifiersFromSource(sourceId);
            _stats.AddModifier(new StatModifier(sourceId, StatType.MoveSpeed, ModifierOp.PercentAdd, -newSlow, now + SecondsToTicks(seconds)));
        }

        [Server]
        public int ClearKitSlowsServer()
        {
            int removed = 0;
            for (int i = 0; i < KitSourceIds.AllSlowSources.Length; i++)
                removed += _stats.RemoveModifiersFromSource(KitSourceIds.AllSlowSources[i]);
            return removed;
        }

        [Server]
        private void ClearKitModifierSourcesServer()
        {
            for (int i = 0; i < KitSourceIds.AllKitSources.Length; i++)
                _stats.RemoveModifiersFromSource(KitSourceIds.AllKitSources[i]);
        }

        /// <summary>Wind Surge: charge the next basic attack within the window.</summary>
        [Server]
        public void ChargeWindSurge(float windowSeconds, float bonusFlatArcane, float slowPercent, float slowSeconds)
        {
            if (base.TimeManager == null || windowSeconds <= 0f) return;
            _windSurgeUntilTick = base.TimeManager.Tick + SecondsToTicks(windowSeconds);
            _windSurgeBonusFlat = Mathf.Max(0f, bonusFlatArcane);
            _windSurgeSlowPercent = Mathf.Clamp(slowPercent, 0f, 0.9f);
            _windSurgeSlowSeconds = Mathf.Max(0f, slowSeconds);
        }

        /// <summary>
        /// Server-side Flash landing: teleport with the CharacterController
        /// disabled (so it cannot be blocked) and replicate the landing to
        /// observers. The caller (AbilityCaster) has already validated the spot.
        /// </summary>
        [Server]
        public void ServerBlink(Vector3 destination)
        {
            _verticalVelocity = 0f;
            _dashRemainingTicks = 0;
            if (_controller != null) _controller.enabled = false;
            transform.position = destination;
            if (_controller != null) _controller.enabled = true;
            ObserversRpcBlink(destination);
        }

        [ObserversRpc]
        private void ObserversRpcBlink(Vector3 destination)
        {
            if (_controller == null) _controller = GetComponent<CharacterController>();
            if (_animator == null) _animator = GetComponentInChildren<Animator>();
            if (_animator != null && _animator.runtimeAnimatorController == null && _animatorController != null)
                _animator.runtimeAnimatorController = _animatorController;
            if (_animator != null && _animator.runtimeAnimatorController == null)
            {
                var resCtrl = Resources.Load<RuntimeAnimatorController>("WerebearAnimator");
                if (resCtrl != null) _animator.runtimeAnimatorController = resCtrl;
            }
            _verticalVelocity = 0f;
            _dashRemainingTicks = 0;
            if (_controller != null) _controller.enabled = false;
            transform.position = destination;
            if (_controller != null) _controller.enabled = true;
        }

        public void AddGold(int amount)
        {
            _gold += amount;
            if (MobaMatchState.Instance != null)
            {
                if (_team == TeamId.NorthStormborn) MobaMatchState.Instance.BlueGold += amount;
                else if (_team == TeamId.SouthSpikslia) MobaMatchState.Instance.RedGold += amount;
            }
        }
        public void AddKill() => _kills++;
        public void AddAssist() => _assists++;
        public void AddCS() => _cs++;
        public void AddXP(int amount)
        {
            _xp += amount;
            int xpNeeded = XpForLevel(_level + 1);
            while (_level < MaxLevel && _xp >= xpNeeded)
            {
                _xp -= xpNeeded;
                _level++;
                LevelUp();

                AudioManager.Play("level_up");
                xpNeeded = XpForLevel(_level + 1);
            }
        }
        private int XpForLevel(int lvl) => lvl <= 1 ? 0 : 100 + (lvl - 2) * 75;
        private void LevelUp()
        {
            _maxHealth += 40f;
            _currentHealth = Mathf.Min(_currentHealth + 40f, _maxHealth);
            float newMaxMana = _stats.GetStat(StatType.MaxRuneEnergy) + 20f;
            _stats.SetBaseStat(StatType.MaxRuneEnergy, newMaxMana);
            _mana = Mathf.Min(_mana + 20f, newMaxMana);
            _stats.SetBaseStat(StatType.PhysicalMight, _stats.GetStat(StatType.PhysicalMight) + 3f);
            _stats.SetBaseStat(StatType.ArcaneRunePower, _stats.GetStat(StatType.ArcaneRunePower) + 4f);
            _stats.SetBaseStat(StatType.DamageReduction, _stats.GetStat(StatType.DamageReduction) + 0.01f);
        }
        public int Xp => _xp;
        public int Level => _level;
        public int XpNeeded => XpForLevel(_level + 1);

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
            _itemSourceIds.Add(sourceId);
            ApplyItem(item, sourceId);

            AudioManager.Play("purchase");
            return true;
        }

        public bool TrySellItem(int slotIndex, out string reason)
        {
            reason = "";
            if (slotIndex < 0 || slotIndex >= _items.Count)
            {
                reason = "Invalid slot";
                return false;
            }
            if (!MobaMap.IsInShopRange(transform.position))
            {
                reason = "Not in shop range";
                return false;
            }
            string name = _items[slotIndex];
            int itemIndex = -1;
            for (int i = 0; i < MobaItems.Items.Length; i++)
            {
                if (MobaItems.Items[i].Name == name) { itemIndex = i; break; }
            }
            if (itemIndex < 0)
            {
                reason = "Unknown item";
                return false;
            }
            var item = MobaItems.Items[itemIndex];
            int refund = (int)(item.Cost * 0.7f);
            _gold += refund;
            int src = (slotIndex >= 0 && slotIndex < _itemSourceIds.Count) ? _itemSourceIds[slotIndex] : -1;
            if (src >= 0)
            {
                if (item.Stat == StatType.MaxHealth)
                {
                    float oldMax = _stats.GetStat(StatType.MaxHealth);
                    _stats.RemoveModifiersFromSource(src);
                    float newMax = _stats.GetStat(StatType.MaxHealth);
                    _maxHealth = newMax;
                    _currentHealth -= (oldMax - newMax);
                    if (_currentHealth > newMax) _currentHealth = newMax;
                    if (_currentHealth < 1f) _currentHealth = 1f;
                }
                else
                {
                    _stats.RemoveModifiersFromSource(src);
                }
            }
            _items.RemoveAt(slotIndex);
            if (slotIndex >= 0 && slotIndex < _itemSourceIds.Count) _itemSourceIds.RemoveAt(slotIndex);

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

            // Heroes (skip if preferring structures).
            if (!PreferStructures)
            {
                foreach (var h in FindObjectsByType<NetworkHeroMotor>(FindObjectsSortMode.None))
                {
                    if (h == this || !h.IsAlive || h.Team == _team) continue;
                    float d = Vector3.Distance(transform.position, h.transform.position);
                    if (d > MobaMap.HeroAttackRange || d > bestDist) continue;
                    Vector3 dir = h.transform.position - transform.position; dir.y = 0f;
                    if (dir.sqrMagnitude < 0.0001f) continue;
                    best = h; bestT = h.transform; bestDist = d;
                }
            }
            // Lane minions (skip if preferring structures).
            if (!PreferStructures)
            {
                foreach (var m in FindObjectsByType<LaneMinionUnit>(FindObjectsSortMode.None))
                {
                    if (!m.IsAlive || m.Team == _team) continue;
                    float d = Vector3.Distance(transform.position, m.transform.position);
                    if (d > MobaMap.HeroAttackRange || d > bestDist) continue;
                    Vector3 dir = m.transform.position - transform.position; dir.y = 0f;
                    if (dir.sqrMagnitude < 0.0001f) continue;
                    best = m; bestT = m.transform; bestDist = d;
                }
            }
                        // Towers (enemy structures) - use a slightly larger range.
            foreach (var tw in FindObjectsByType<TowerController>(FindObjectsSortMode.None))
            {
                if (tw == null || !tw.IsAlive || tw.Team == _team) continue;
                float d = Vector3.Distance(transform.position, tw.transform.position);
                if (d > MobaMap.HeroAttackRange + 2f || d > bestDist) continue;
                Vector3 dir = tw.transform.position - transform.position; dir.y = 0f;
                if (dir.sqrMagnitude < 0.0001f) continue;
                best = tw; bestT = tw.transform; bestDist = d;
            }
            // Crystals (enemy nexus).
            foreach (var cr in FindObjectsByType<CrystalController>(FindObjectsSortMode.None))
            {
                if (cr == null || !cr.IsAlive || cr.Team == _team) continue;
                // Only attack crystal if all its inhibitors are dark.
                int total = 0; int dark = 0;
                foreach (var inh in FindObjectsByType<InhibitorController>(FindObjectsSortMode.None))
                {
                    if (inh.Team != cr.Team) continue;
                    total++;
                    if (inh.IsDark) dark++;
                }
                if (!(total >= 3 && dark >= 3)) continue;
                float d = Vector3.Distance(transform.position, cr.transform.position);
                if (d > MobaMap.HeroAttackRange + 2f || d > bestDist) continue;
                Vector3 dir = cr.transform.position - transform.position; dir.y = 0f;
                if (dir.sqrMagnitude < 0.0001f) continue;
                best = cr; bestT = cr.transform; bestDist = d;
            }
            // Inhibitors (enemy structures).
            foreach (var inh in FindObjectsByType<InhibitorController>(FindObjectsSortMode.None))
            {
                if (inh == null || !inh.IsAlive || inh.Team == _team) continue;
                float d = Vector3.Distance(transform.position, inh.transform.position);
                if (d > MobaMap.HeroAttackRange + 2f || d > bestDist) continue;
                Vector3 dir = inh.transform.position - transform.position; dir.y = 0f;
                if (dir.sqrMagnitude < 0.0001f) continue;
                best = inh; bestT = inh.transform; bestDist = d;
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
            CombatVisuals.SpawnDamageNumber(bestT.position, damage, new Color(1f, 0.85f, 0.2f, 1f));

            // Phase 19: basic attack feedback.
            if (_animator != null) _animator.SetTrigger("Attack");
            AudioManager.Play("melee_swing");
            AudioManager.Play("melee_hit");
            // Hit flash: briefly tint the target white.
            StartCoroutine(HitFlash(bestT.gameObject));
            if (!best.IsAlive)
            {
                var cam = FindAnyObjectByType<MobaCameraRig>();
                if (cam != null) cam.TriggerCombatShake();
                HitStop.Pause(0.05f);
            }

            // Phase 8: Wind Surge charge is consumed by this basic attack:
            // +40 flat Arcane damage and a 15% slow for 1 s on enemy heroes.
            if (HasWindSurgeCharge)
            {
                _windSurgeUntilTick = 0u;
                float bonus = _windSurgeBonusFlat;
                if (bonus > 0f)
                {
                    DamagePacket windPkt = new DamagePacket
                    {
                        AttackerObjectId = NetworkObjectId,
                        TargetObjectId = best.NetworkObjectId,
                        RawAmount = bonus,
                        Type = DamageType.Arcane,
                        TriggersTowerAggro = false
                    };
                    best.ApplyServerDamage(windPkt, _stats);
                }
                if (_windSurgeSlowPercent > 0f && best is NetworkHeroMotor hitHero && hitHero.IsAlive)
                    hitHero.ApplyKitSlowServer(KitSourceIds.WindSurgeChargedSlow, _windSurgeSlowPercent, _windSurgeSlowSeconds);
                WindSurgeConsumeCount++;

            }

            float now = Time.time;
            float since = _lastBasicAttackTime > 0f ? now - _lastBasicAttackTime : 0f;
            _lastBasicAttackTime = now;
            BasicAttackHitCount++;
            return true;
        }

        private System.Collections.IEnumerator HitFlash(GameObject target)
        {
            if (target == null) yield break;
            var renderers = target.GetComponentsInChildren<Renderer>();
            var originalColors = new Color[renderers.Length];
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] != null && renderers[i].material != null)
                {
                    originalColors[i] = renderers[i].material.color;
                    renderers[i].material.color = new Color(1f, 0.85f, 0.4f, 1f);
                }
            }
            yield return new WaitForSeconds(0.08f);
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] != null && renderers[i].material != null)
                {
                    renderers[i].material.color = originalColors[i];
                }
            }
        }

        private void SpawnDamageNumber(float amount, Color color)
        {
            if (amount <= 0f) return;
            if (!CombatVisuals.DamageNumbersEnabled) return;
            var go = new GameObject("DamageNumber");
            go.transform.position = transform.position + Vector3.up * 2.2f;
            var tm = go.AddComponent<TextMesh>();
            tm.text = Mathf.RoundToInt(amount).ToString();
            tm.fontSize = 48;
            tm.color = color;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            var mr = go.GetComponent<MeshRenderer>();
            if (mr != null) mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            StartCoroutine(FloatAndDestroy(go, 1.2f));
        }

        private System.Collections.IEnumerator FloatAndDestroy(GameObject go, float life)
        {
            float t = 0f;
            Vector3 start = go.transform.position;
            while (t < life && go != null)
            {
                t += Time.deltaTime;
                go.transform.position = start + Vector3.up * (t * 1.5f);
                var tm = go.GetComponent<TextMesh>();
                if (tm != null)
                {
                    var c = tm.color;
                    c.a = 1f - (t / life);
                    tm.color = c;
                }
                yield return null;
            }
            if (go != null) Destroy(go);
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
                // Phase 8: rune energy regenerates while alive (6/s base).
                if (IsAlive)
                {
                    float maxMana = MaxMana;
                    if (_mana < maxMana)
                        _mana = Mathf.Min(maxMana, _mana + _stats.GetStat(StatType.EnergyRegen) * dt);
                    // Phase 10: passive gold trickle (~2 g/s).
                    _passiveGoldAccum += 2f * dt;
                    if (_passiveGoldAccum >= 1f)
                    {
                        int g = (int)_passiveGoldAccum;
                        _gold += g;
                        _passiveGoldAccum -= g;
                    }
                }
                // Timed stun/root from ApplyStunOrRootServer expires on its own.
                if (_rootedUntilTick != 0u && IsAlive && base.TimeManager.Tick >= _rootedUntilTick)
                {
                    _rootedUntilTick = 0u;
                    _isRootedOrStunned = false;
                }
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

            // v1 has no FishNet client connection (server-only in-process), so
            // the hero has no owner: treat the server-initialized unowned hero
            // as locally controlled so WASD / jump / dash input drives it.
            if (base.IsOwner || (base.IsServerInitialized && !base.Owner.IsValid))
            {
                MoveInputData input;
                if (AutoplayEnabled)
                {
                    input = new MoveInputData { MoveAxes = _autoplayMove, YawDegrees = _autoplayYaw, JumpPressed = _autoplayJump, DashPressed = _autoplayDash };
                }
                else
                {
                    GatherClientInput(out input);
                }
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

            if (_currentHealth <= 0f)
            {
                return;
            }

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
            if (_controller == null || !_controller.enabled || !gameObject.activeInHierarchy) return;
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
