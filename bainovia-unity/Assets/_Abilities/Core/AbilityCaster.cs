using System.Collections.Generic;
using FishNet.Object;
using UnityEngine;
using Bainovia.Combat;
using Bainovia.Heroes;
using Bainovia.Map;

namespace Bainovia.Abilities
{
    public sealed class AbilityCaster : NetworkBehaviour
    {
        public const int SlotCount = 8;
        public static readonly AbilitySlot[] HudAbilitySlots =
        {
            AbilitySlot.SkillQ, AbilitySlot.SkillW, AbilitySlot.SkillE, AbilitySlot.UltimateR
        };
        public static readonly AbilitySlot[] HudSpellSlots = { AbilitySlot.SpellD, AbilitySlot.SpellF };

        private const int FxStormLance = 1;
        private const int FxFrostBloom = 2;
        private const int FxWindSurge = 3;
        private const int FxSpiritTelegraph = 4;
        private const int FxSpiritImpact = 5;
        private const int FxFlash = 6;
        private const int FxCinderBrand = 7;
        private const int FxRimebind = 8;
        private const int FxWardspark = 9;
        private const int FxMendersPulse = 10;

        private struct PendingBurn
        {
            public IDamageable Target;
            public int SlotIdx;
            public uint NextTickTick;
            public uint IntervalTicks;
            public int TicksLeft;
            public int TickIndex;
            public int TickTotal;
            public float AmountPerTick;
            public float KillRefundSeconds;
        }

        private struct PendingHeal
        {
            public NetworkHeroMotor Target;
            public uint NextTickTick;
            public uint IntervalTicks;
            public int TicksLeft;
            public float AmountPerTick;
        }

        private struct PendingGround
        {
            public Vector3 Center;
            public float Radius;
            public float RawDamage;
            public uint TriggerTick;
            public float SlowPercent;
            public int SlowSourceId;
            public float SlowSeconds;
            public float MarkPercent;
            public float MarkSeconds;
        }

        // Megaplan 10.5: only unit layers are scanned for ability targets.
        // Layer 0 = Default (heroes, bot heroes, lane minions, pit bosses),
        // layer 7 = Enemy (jungle camps). Structures live on layer 10
        // "Structure" (towers, inhibitors, nexus crystals) and are therefore
        // excluded at the physics query itself; TryResolveEnemy keeps the
        // NetworkHeroMotor / LaneMinionUnit / CampEnemy / BossEnemy whitelist
        // as a second, independent guard.
        public const int UnitTargetLayerMask = (1 << 0) | (1 << 7);
        [SerializeField] private LayerMask _targetMask = UnitTargetLayerMask;
        [SerializeField] private AbilityDefinitionSO[] _equippedAbilities = new AbilityDefinitionSO[SlotCount];
        [SerializeField] private SummonerSpellId _spellD = SummonerSpellId.Flash;
        [SerializeField] private SummonerSpellId _spellF = SummonerSpellId.CinderBrand;

        [Header("Ability FX materials (saved assets under Assets/Generated/Moba)")]
        [SerializeField] private Material _fxStorm;
        [SerializeField] private Material _fxFrost;
        [SerializeField] private Material _fxWind;
        [SerializeField] private Material _fxSpirit;
        [SerializeField] private Material _fxStormRed;
        [SerializeField] private Material _fxFrostRed;
        [SerializeField] private Material _fxWindRed;
        [SerializeField] private Material _fxSpiritRed;
        [SerializeField] private Material _fxFlash;
        [SerializeField] private Material _fxCinder;
        [SerializeField] private Material _fxRimebind;
        [SerializeField] private Material _fxWardspark;
        [SerializeField] private Material _fxMenders;

        private readonly uint[] _cooldownReadyTick = new uint[SlotCount];
        private readonly float[] _cooldownDurationSec = new float[SlotCount];
        // HUD clock estimate (unscaled time when the cooldown ends). Written on
        // the server at cast time and on remote clients when the sync RPC lands.
        private readonly float[] _cooldownEndTime = new float[SlotCount];
        private readonly List<RuneItemSO> _socketedRunes = new List<RuneItemSO>(5);
        private readonly Collider[] _hitBuffer = new Collider[48];
        private readonly List<IDamageable> _targets = new List<IDamageable>(8);
        private readonly List<NetworkHeroMotor> _allies = new List<NetworkHeroMotor>(6);
        private readonly List<PendingBurn> _burns = new List<PendingBurn>(8);
        private readonly List<PendingHeal> _heals = new List<PendingHeal>(12);
        private readonly List<PendingGround> _grounds = new List<PendingGround>(4);
        private StatContainer _stats;
        private NetworkHeroMotor _motor;
        private uint _globalLockoutTick;
        private bool _tickHooked;
        public int LastRejectedSlot = -1;
        public float LastRejectedTime = -1f;

        private string CasterName => gameObject != null ? gameObject.name : "Hero";

        /// <summary>Equipped summoner spells (D and F slots). Read by the HUD.</summary>
        public SummonerSpellId SpellD => _spellD;
        public SummonerSpellId SpellF => _spellF;
        public bool IsWindSurgeCharged => _motor != null && _motor.HasWindSurgeCharge;

        private void Awake()
        {
            EnsureRefs();
        }

        public void Initialize(StatContainer stats) => _stats = stats;

        private void EnsureRefs()
        {
            if (_motor == null) _motor = GetComponent<NetworkHeroMotor>();
            if (_stats == null && _motor != null) _stats = _motor.Stats;
        }

        public override void OnStartNetwork()
        {
            base.OnStartNetwork();
            EnsureRefs();
            if (base.TimeManager != null && !_tickHooked)
            {
                base.TimeManager.OnTick += OnTick;
                _tickHooked = true;
            }
        }

        public override void OnStopNetwork()
        {
            if (_tickHooked && base.TimeManager != null)
                base.TimeManager.OnTick -= OnTick;
            _tickHooked = false;
            base.OnStopNetwork();
        }

        // ------------------------------------------------------------ HUD queries

        /// <summary>Seconds until the slot is ready again (0 = ready).</summary>
        public float GetCooldownRemaining(int slotIdx)
        {
            if (slotIdx < 0 || slotIdx >= SlotCount) return 0f;
            return Mathf.Max(0f, _cooldownEndTime[slotIdx] - Time.unscaledTime);
        }

        /// <summary>Radial overlay fill: 1 right after a cast, 0 when ready.</summary>
        public float GetCooldownFraction(int slotIdx)
        {
            if (slotIdx < 0 || slotIdx >= SlotCount) return 0f;
            if (_equippedAbilities[slotIdx] == null) return 1f; // not equipped: show as not ready
            float rem = GetCooldownRemaining(slotIdx);
            if (rem <= 0f) return 0f;
            return Mathf.Clamp01(rem / Mathf.Max(0.01f, _cooldownDurationSec[slotIdx]));
        }

        public bool IsSlotEquipped(int slotIdx)
        {
            if (slotIdx < 0 || slotIdx >= SlotCount) return false;
            return _equippedAbilities[slotIdx] != null;
        }

        public string GetAbilityId(int slotIdx)
        {
            if (slotIdx < 0 || slotIdx >= _equippedAbilities.Length) return "";
            var def = _equippedAbilities[slotIdx];
            return def != null ? def.AbilityId : "";
        }

        public float GetManaCost(int slotIdx)
        {
            if (slotIdx < 0 || slotIdx >= SlotCount) return 0f;
            var def = _equippedAbilities[slotIdx];
            return def != null ? def.EnergyCost : 0f;
        }

        // ------------------------------------------------------------ runes

        [Server]
        public bool TrySocketRune(RuneItemSO rune)
        {
            if (_socketedRunes.Count >= 5 || rune == null) return false;
            EnsureRefs();
            _socketedRunes.Add(rune);
            AudioManager.Play("rune_socket");

            for (int i = 0; i < rune.PassiveStats.Count; i++)
            {
                StatModifier raw = rune.PassiveStats[i];
                if (_stats != null)
                    _stats.AddModifier(new StatModifier(rune.RuneId, raw.Stat, raw.Operation, raw.Value, 0));
            }
            return true;
        }

        // ------------------------------------------------------------ entry points

        /// <summary>Client request entry point (kept signature-compatible with the Phase 4 caster).</summary>
        [ServerRpc]
        public void ServerRequestCast(AbilitySlot slot, Vector3 aimPoint, uint clientCastTick)
        {
            ServerTryCast(slot, aimPoint, clientCastTick);
        }

        /// <summary>
        /// Server-side cast attempt for both rune abilities (Q/W/E/R) and
        /// summoner spells (D/F). Returns true only when the cast was accepted
        /// and paid for. Also called directly by the -kitprobe self test.
        /// </summary>
        [Server]
        public bool ServerTryCast(AbilitySlot slot, Vector3 aimPoint, uint clientCastTick = 0u)
        {
            EnsureRefs();
            if (!base.IsServerInitialized || base.TimeManager == null || _motor == null) return false;
            uint now = base.TimeManager.Tick;

            if (slot == AbilitySlot.SpellD || slot == AbilitySlot.SpellF)
                return ServerTryCastSummoner(slot, (int)slot, aimPoint, now);

            if (slot != AbilitySlot.SkillQ && slot != AbilitySlot.SkillW && slot != AbilitySlot.SkillE && slot != AbilitySlot.UltimateR)
                return false;

            int idx = (int)slot;
            if (idx < 0 || idx >= _equippedAbilities.Length) return false;
            AbilityDefinitionSO def = _equippedAbilities[idx];
            if (def == null) return false;

            string key = SlotKey(slot);
            if (!CanCast(now, out string blockReason))
            {
                LastRejectedSlot = idx; LastRejectedTime = Time.unscaledTime;
                AudioManager.Play("ability_refused");
                Debug.Log($"ABILITY REJECTED: {CasterName} {key} {def.AbilityId} reason={blockReason}");
                return false;
            }
            if (now < _cooldownReadyTick[idx])
            {
                float remaining = (_cooldownReadyTick[idx] - now) / 60f;
                LastRejectedSlot = idx; LastRejectedTime = Time.unscaledTime;
                AudioManager.Play("ability_refused");
                Debug.Log($"ABILITY REJECTED: {CasterName} {key} {def.AbilityId} reason=Cooldown remaining={remaining:F1}s");
                return false;
            }
            // Validate the geometry before any resource (mana, cooldown, global
            // lockout) is committed so an unsupported ability asset can never
            // burn mana or start a cooldown without producing an effect.
            if (!IsSupportedGeometry(def.Geometry))
            {
                AudioManager.Play("ability_refused");
                Debug.LogWarning($"ABILITY REJECTED: {CasterName} {key} {def.AbilityId} reason=UnsupportedGeometry({def.Geometry})");
                return false;
            }
            if (!_motor.TrySpendMana(def.EnergyCost))
            {
                LastRejectedSlot = idx; LastRejectedTime = Time.unscaledTime;
                AudioManager.Play("ability_refused");
                Debug.Log($"ABILITY REJECTED: {CasterName} {key} {def.AbilityId} reason=NotEnoughMana need={def.EnergyCost:F0} have={_motor.Mana:F0}");
                return false;
            }

            float cdMult = 1f;
            float radiusBonus = 0f;
            float bonusDmg = 0f;
            for (int i = 0; i < _socketedRunes.Count; i++)
            {
                RuneItemSO r = _socketedRunes[i];
                if (r.MutatesSlot && r.TargetSlot == slot)
                {
                    cdMult *= r.CooldownMultiplier;
                    radiusBonus += r.RadiusBonusMeters;
                    bonusDmg += r.BonusFlatDamage;
                }
            }

            float haste = _stats != null ? _stats.GetStat(StatType.AbilityHaste) : 0f;
            uint cdTicks = CombatMath.ComputeEffectiveCooldownTicks(def.BaseCooldownSeconds * cdMult, haste);
            SetCooldown(idx, now, now + cdTicks, cdTicks / 60f);
            _globalLockoutTick = now + LockoutTicks();

            string manaPart = $"manaSpent={def.EnergyCost:F0} manaLeft={_motor.Mana:F0} cdTicks={cdTicks}";

            switch (def.Geometry)
            {
                case AbilityGeometry.LinePierce:
                case AbilityGeometry.LinearProjectile:
                {
                    Vector3 dir = FlatForwardTo(aimPoint);
                    Vector3 origin = FlatPos(transform.position);
                    float length = Mathf.Max(1f, def.RangeMeters);
                    Vector3 end = origin + dir * length;
                    float raw = ComputeRawDamage(def, bonusDmg);
                    int hits;
                    float dealt;
                    ExecuteLineBurst(origin, dir, length, def.RadiusMeters + radiusBonus, raw, def.DamageType, out hits, out dealt);
                    PlayFx(FxStormLance, transform.position, end, def.RadiusMeters);
                    Debug.Log($"ABILITY CAST: {CasterName} {key} {def.AbilityId} aim={Fmt(aimPoint)} {manaPart} hits={hits} dmg={dealt:F1}");
                    return true;
                }
                case AbilityGeometry.GroundCircleAoE:
                {
                    Vector3 center = ClampCircleCenter(aimPoint, def.RangeMeters);
                    float radius = Mathf.Max(0.5f, def.RadiusMeters + radiusBonus);
                    if (def.CastWindupSeconds > 0.01f)
                    {
                        // Delayed eruption (Spirit Verdict): telegraphed ring now,
                        // resolved on a server tick 0.6 s later.
                        float raw = ComputeRawDamage(def, bonusDmg);
                        uint windupTicks = SecondsToTicks(def.CastWindupSeconds);
                        if (_grounds.Count >= 4) _grounds.RemoveAt(0);
                        _grounds.Add(new PendingGround
                        {
                            Center = center,
                            Radius = radius,
                            RawDamage = raw,
                            TriggerTick = now + windupTicks,
                            SlowPercent = def.SlowPercent,
                            SlowSourceId = KitSourceIds.SpiritVerdictSlow,
                            SlowSeconds = def.CCDurationSeconds,
                            MarkPercent = def.DamageAmpPercent,
                            MarkSeconds = def.DamageAmpSeconds
                        });
                        PlayFx(FxSpiritTelegraph, center, Vector3.zero, radius);
                        Debug.Log($"ABILITY CAST: {CasterName} {key} {def.AbilityId} aim={Fmt(aimPoint)} center={Fmt(center)} {manaPart} windup={def.CastWindupSeconds:F2}s radius={radius:F1} telegraph=1");
                        return true;
                    }

                    float rawNow = ComputeRawDamage(def, bonusDmg);
                    int hits;
                    float dealt;
                    ExecuteGroundBurst(center, radius, rawNow, def.DamageType, def.SlowPercent,
                        KitSourceIds.FrostSlow, def.CCDurationSeconds, def.DamageAmpPercent, def.DamageAmpSeconds,
                        out hits, out dealt);
                    PlayFx(FxFrostBloom, center, Vector3.zero, radius);
                    Debug.Log($"ABILITY CAST: {CasterName} {key} {def.AbilityId} aim={Fmt(aimPoint)} center={Fmt(center)} {manaPart} hits={hits} dmg={dealt:F1} slow={def.SlowPercent * 100f:F0}%x{def.CCDurationSeconds:F1}s");
                    return true;
                }
                case AbilityGeometry.SelfBuff:
                case AbilityGeometry.SelfBuffOrDash:
                {
                    // Wind Surge cleanses active slows before applying its haste.
                    int slowsCleared = _motor.ClearKitSlowsServer();
                    if (def.SelfHastePercent > 0f && def.SelfHasteSeconds > 0f)
                    {
                        _motor.ApplyKitModifierServer(KitSourceIds.WindSurgeHaste, StatType.MoveSpeed, ModifierOp.PercentAdd,
                            def.SelfHastePercent, def.SelfHasteSeconds, true);
                    }
                    if (def.NextAttackBonusSeconds > 0f && (def.NextAttackBonusFlat > 0f || def.NextAttackSlowPercent > 0f))
                    {
                        _motor.ChargeWindSurge(def.NextAttackBonusSeconds, def.NextAttackBonusFlat, def.NextAttackSlowPercent, def.NextAttackSlowSeconds);
                    }
                    PlayFx(FxWindSurge, transform.position, Vector3.zero, 2.6f);
                    Debug.Log($"ABILITY CAST: {CasterName} {key} {def.AbilityId} aim={Fmt(aimPoint)} {manaPart} hits=1 dmg=0.0 haste=+{def.SelfHastePercent * 100f:F0}%x{def.SelfHasteSeconds:F1}s nextAttack=+{def.NextAttackBonusFlat:F0}Arcane/{def.NextAttackBonusSeconds:F1}s slowsCleared={slowsCleared} moveSpeed={_motor.Stats.GetStat(StatType.MoveSpeed):F1}");
                    return true;
                }
                default:
                    // Unreachable: IsSupportedGeometry() rejected the cast before
                    // mana / cooldown were committed. Kept as a defensive return.
                    return false;
            }
        }

        private static bool IsSupportedGeometry(AbilityGeometry geometry)
        {
            switch (geometry)
            {
                case AbilityGeometry.LinePierce:
                case AbilityGeometry.LinearProjectile:
                case AbilityGeometry.GroundCircleAoE:
                case AbilityGeometry.SelfBuff:
                case AbilityGeometry.SelfBuffOrDash:
                    return true;
                default:
                    return false;
            }
        }

        // ------------------------------------------------------------ summoner spells (D/F)

        [Server]
        private bool ServerTryCastSummoner(AbilitySlot slot, int idx, Vector3 aimPoint, uint now)
        {
            SummonerSpellId id = slot == AbilitySlot.SpellD ? _spellD : _spellF;
            string token = SummonerSpells.SummonerCastLogName(id);
            SummonerSpellDef def = SummonerSpells.Get(id);
            if (def == null) return false;

            if (id == SummonerSpellId.Flash)
            {
                // Flash is blocked by CC / death before anything else and never
                // costs a cooldown when blocked (megaplan 10.3).
                if (!_motor.IsAlive)
                {
                    Debug.Log($"FLASH BLOCKED caster={CasterName} reason=Dead from={Fmt(transform.position)} target={Fmt(aimPoint)}");
                    return false;
                }
                if (_motor.IsStunnedOrRooted)
                {
                    Debug.Log($"FLASH BLOCKED caster={CasterName} reason=StunnedOrRooted from={Fmt(transform.position)} target={Fmt(aimPoint)}");
                    return false;
                }
                if (_motor.IsSilenced)
                {
                    Debug.Log($"FLASH BLOCKED caster={CasterName} reason=Silenced from={Fmt(transform.position)} target={Fmt(aimPoint)}");
                    return false;
                }
                if (now < _cooldownReadyTick[idx])
                {
                    float remaining = (_cooldownReadyTick[idx] - now) / 60f;
                    Debug.Log($"SUMMONER REJECTED: Flash caster={CasterName} reason=Cooldown remaining={remaining:F1}s");
                    return false;
                }
                if (now < _globalLockoutTick)
                {
                    Debug.Log($"SUMMONER REJECTED: Flash caster={CasterName} reason=GlobalLockout");
                    return false;
                }
                if (!SummonerSpells.ValidateFlashDestination(_motor, aimPoint, out Vector3 dest, out string reason))
                {
                    Debug.Log($"FLASH BLOCKED caster={CasterName} reason={reason} from={Fmt(transform.position)} target={Fmt(aimPoint)}");
                    return false;
                }

                Vector3 from = transform.position;
                float dist = Vector3.Distance(new Vector3(from.x, 0f, from.z), new Vector3(dest.x, 0f, dest.z));
                uint cdTicks = SecondsToTicks(def.CooldownSeconds);
                SetCooldown(idx, now, now + cdTicks, def.CooldownSeconds);
                _globalLockoutTick = now + LockoutTicks();
                _motor.ServerBlink(dest);
                PlayFx(FxFlash, from, dest, 0f);
                Debug.Log($"SUMMONER CAST: Flash caster={CasterName} from={Fmt(from)} to={Fmt(dest)} dist={dist:F2}m cdTicks={cdTicks} manaSpent=0");
                return true;
            }

            if (!CanCast(now, out string blockReason))
            {
                Debug.Log($"SUMMONER REJECTED: {token} caster={CasterName} reason={blockReason}");
                return false;
            }
            if (now < _cooldownReadyTick[idx])
            {
                float remaining = (_cooldownReadyTick[idx] - now) / 60f;
                Debug.Log($"SUMMONER REJECTED: {token} caster={CasterName} reason=Cooldown remaining={remaining:F1}s");
                return false;
            }

            switch (id)
            {
                case SummonerSpellId.CinderBrand:
                {
                    if (!SummonerSpells.FindSingleTarget(_motor, aimPoint, true, true, def.RangeMeters, out IDamageable target))
                    {
                        Debug.Log($"SUMMONER REJECTED: CinderBrand caster={CasterName} reason=NoValidTarget need=enemyHeroOrJungleMonster within={def.RangeMeters:F1}m");
                        return false;
                    }
                    Vector3 targetPos = ((Component)target).transform.position;
                    string targetName = ((Component)target).gameObject.name;
                    uint cdTicks = SecondsToTicks(def.CooldownSeconds);
                    SetCooldown(idx, now, now + cdTicks, def.CooldownSeconds);
                    _globalLockoutTick = now + LockoutTicks();

                    int tickTotal = Mathf.Max(1, Mathf.RoundToInt(def.BurnSeconds / Mathf.Max(0.1f, def.BurnTickSeconds)));
                    float before = GetHealth(target);
                    ApplyAbilityDamage(target, def.DamageAmount, DamageType.True);
                    float dealt = Mathf.Max(0f, before - GetHealth(target));

                    if (target is NetworkHeroMotor heroTarget && heroTarget.IsAlive)
                    {
                        heroTarget.ApplyKitModifierServer(KitSourceIds.CinderBrandHealReduction, StatType.HealingReduction,
                            ModifierOp.FlatAdd, def.HealReductionPercent, def.BurnSeconds);
                    }

                    PlayFx(FxCinderBrand, transform.position, targetPos, 0f);
                    Debug.Log($"SUMMONER CAST: CinderBrand caster={CasterName} target={targetName} ticks={tickTotal} dmgPerTick={def.DamageAmount:F1} total={def.DamageAmount * tickTotal:F1} healReduction={def.HealReductionPercent * 100f:F0}%x{def.BurnSeconds:F1}s cdTicks={cdTicks} manaSpent=0");
                    Debug.Log($"CINDER BRAND TICK: caster={CasterName} target={targetName} tick=1/{tickTotal} dmg={dealt:F1} hpLeft={GetHealth(target):F1} targetAlive={target.IsAlive}");

                    if (!target.IsAlive)
                    {
                        ApplyKillRefund(idx, def.KillRefundSeconds);
                    }
                    else if (tickTotal > 1)
                    {
                        if (_burns.Count >= 8) _burns.RemoveAt(0);
                        _burns.Add(new PendingBurn
                        {
                            Target = target,
                            SlotIdx = idx,
                            NextTickTick = now + SecondsToTicks(def.BurnTickSeconds),
                            IntervalTicks = SecondsToTicks(def.BurnTickSeconds),
                            TicksLeft = tickTotal - 1,
                            TickIndex = 1,
                            TickTotal = tickTotal,
                            AmountPerTick = def.DamageAmount,
                            KillRefundSeconds = def.KillRefundSeconds
                        });
                    }
                    return true;
                }
                case SummonerSpellId.Rimebind:
                {
                    if (!SummonerSpells.FindSingleTarget(_motor, aimPoint, true, false, def.RangeMeters, out IDamageable target))
                    {
                        Debug.Log($"SUMMONER REJECTED: Rimebind caster={CasterName} reason=NoValidTarget need=enemyHero within={def.RangeMeters:F1}m");
                        return false;
                    }
                    Vector3 targetPos = ((Component)target).transform.position;
                    string targetName = ((Component)target).gameObject.name;
                    uint cdTicks = SecondsToTicks(def.CooldownSeconds);
                    SetCooldown(idx, now, now + cdTicks, def.CooldownSeconds);
                    _globalLockoutTick = now + LockoutTicks();

                    if (target is NetworkHeroMotor heroTarget && heroTarget.IsAlive)
                    {
                        heroTarget.ApplyKitSlowServer(KitSourceIds.RimebindSlow, def.SlowPercent, def.SlowSeconds);
                        heroTarget.ApplyKitModifierServer(KitSourceIds.RimebindDamageAmp, StatType.DamageAmp, ModifierOp.FlatAdd,
                            def.DamageAmpDelta, def.AmpSeconds);
                    }
                    PlayFx(FxRimebind, transform.position, targetPos, 0f);
                    Debug.Log($"SUMMONER CAST: Rimebind caster={CasterName} target={targetName} slow={def.SlowPercent * 100f:F0}%x{def.SlowSeconds:F1}s damageDealt={def.DamageAmpDelta * 100f:F0}%x{def.AmpSeconds:F1}s cdTicks={cdTicks} manaSpent=0");
                    return true;
                }
                case SummonerSpellId.Wardspark:
                {
                    if (!SummonerSpells.FindSingleTarget(_motor, aimPoint, false, true, def.RangeMeters, out IDamageable target))
                    {
                        Debug.Log($"SUMMONER REJECTED: Wardspark caster={CasterName} reason=NoValidTarget need=jungleMonster within={def.RangeMeters:F1}m");
                        return false;
                    }
                    Vector3 targetPos = ((Component)target).transform.position;
                    string targetName = ((Component)target).gameObject.name;
                    uint cdTicks = SecondsToTicks(def.CooldownSeconds);
                    SetCooldown(idx, now, now + cdTicks, def.CooldownSeconds);
                    _globalLockoutTick = now + LockoutTicks();

                    float before = GetHealth(target);
                    ApplyAbilityDamage(target, def.DamageAmount, DamageType.True);
                    float dealt = Mathf.Max(0f, before - GetHealth(target));
                    bool kill = !target.IsAlive;
                    float healed = 0f;
                    int goldBonus = 0;
                    if (kill)
                    {
                        healed = _motor.HealServer(_motor.MaxHealth * def.HealPercent);
                        goldBonus = 15;
                        _motor.AddGold(goldBonus);
                    }
                    PlayFx(FxWardspark, transform.position, targetPos, 0f);
                    Debug.Log($"SUMMONER CAST: Wardspark caster={CasterName} target={targetName} dmg={dealt:F1} kill={kill} heal={healed:F1} gold=+{goldBonus} cdTicks={cdTicks} manaSpent=0");
                    return true;
                }
                case SummonerSpellId.MendersPulse:
                {
                    uint cdTicks = SecondsToTicks(def.CooldownSeconds);
                    SetCooldown(idx, now, now + cdTicks, def.CooldownSeconds);
                    _globalLockoutTick = now + LockoutTicks();

                    SummonerSpells.CollectAlliesInRadius(_motor, def.RadiusMeters, _allies);
                    uint interval = SecondsToTicks(0.5f);
                    int ticks = Mathf.Max(1, Mathf.RoundToInt(def.HealDurationSeconds / 0.5f));
                    for (int i = 0; i < _allies.Count; i++)
                    {
                        NetworkHeroMotor ally = _allies[i];
                        ally.ApplyKitModifierServer(KitSourceIds.MendersHaste, StatType.MoveSpeed, ModifierOp.PercentAdd,
                            def.HastePercent, def.HasteSeconds);
                        if (_heals.Count >= 12) _heals.RemoveAt(0);
                        _heals.Add(new PendingHeal
                        {
                            Target = ally,
                            NextTickTick = now + interval,
                            IntervalTicks = interval,
                            TicksLeft = ticks,
                            AmountPerTick = ally.MaxHealth * def.HealPercent / ticks
                        });
                    }
                    PlayFx(FxMendersPulse, transform.position, Vector3.zero, def.RadiusMeters, CasterName);
                    Debug.Log($"SUMMONER CAST: MendersPulse caster={CasterName} targets={_allies.Count} heal={def.HealPercent * 100f:F0}%maxHp over {def.HealDurationSeconds:F1}s haste=+{def.HastePercent * 100f:F0}%x{def.HasteSeconds:F1}s cdTicks={cdTicks} manaSpent=0");
                    return true;
                }
                default:
                    return false;
            }
        }

        private void PlayFx(int kind, Vector3 a, Vector3 b, float radius) => PlayFx(kind, a, b, radius, "");

        private void PlayFx(int kind, Vector3 a, Vector3 b, float radius, string _unused)
        {
            // v1 runs the server in-process with the local view (server-only
            // FishNet, no client connection), so ObserversRpc never fires for
            // the local screen; play the burst locally on the server as well.
            if (base.IsServerInitialized) PlayFxLocal(kind, a, b, radius);
            ObserversRpcFx(kind, a, b, radius);
        }

        // ------------------------------------------------------------ server tick effects

        private void OnTick()
        {
            if (base.TimeManager == null || !base.IsServerInitialized) return;
            uint now = base.TimeManager.Tick;
            ProcessGrounds(now);
            ProcessBurns(now);
            ProcessHeals(now);
        }

        private void ProcessGrounds(uint now)
        {
            for (int i = _grounds.Count - 1; i >= 0; i--)
            {
                PendingGround g = _grounds[i];
                if (now < g.TriggerTick) continue;
                _grounds.RemoveAt(i);

                int hits;
                float dealt;
                ExecuteGroundBurst(g.Center, g.Radius, g.RawDamage, DamageType.Arcane, g.SlowPercent,
                    g.SlowSourceId, g.SlowSeconds, g.MarkPercent, g.MarkSeconds, out hits, out dealt);
                PlayFx(FxSpiritImpact, g.Center, Vector3.zero, g.Radius);
                Debug.Log($"ABILITY HIT: {CasterName} R SpiritVerdict center={Fmt(g.Center)} radius={g.Radius:F1} hits={hits} dmg={dealt:F1} slow={g.SlowPercent * 100f:F0}%x{g.SlowSeconds:F1}s mark=+{g.MarkPercent * 100f:F0}%x{g.MarkSeconds:F1}s");
            }
        }

        private void ProcessBurns(uint now)
        {
            for (int i = _burns.Count - 1; i >= 0; i--)
            {
                PendingBurn b = _burns[i];
                if (now < b.NextTickTick) continue;
                IDamageable target = b.Target;
                if (target == null || !target.IsAlive)
                {
                    // Cinder Brand refunds 30 s of cooldown whenever its branded
                    // victim dies while the brand is still burning, regardless
                    // of who landed the killing blow. The burn tick path below
                    // refunds kills caused directly by the burn; this branch
                    // covers a victim finished by any other damage source (or a
                    // monster credited to another attacker) before the next tick.
                    if (target != null) ApplyKillRefund(b.SlotIdx, b.KillRefundSeconds);
                    _burns.RemoveAt(i);
                    continue;
                }

                b.TickIndex++;
                float before = GetHealth(target);
                ApplyAbilityDamage(target, b.AmountPerTick, DamageType.True);
                float dealt = Mathf.Max(0f, before - GetHealth(target));
                string targetName = target is Component c ? c.gameObject.name : "?";
                Debug.Log($"CINDER BRAND TICK: caster={CasterName} target={targetName} tick={b.TickIndex}/{b.TickTotal} dmg={dealt:F1} hpLeft={GetHealth(target):F1} targetAlive={target.IsAlive}");

                if (!target.IsAlive)
                {
                    ApplyKillRefund(b.SlotIdx, b.KillRefundSeconds);
                    _burns.RemoveAt(i);
                    continue;
                }
                b.TicksLeft--;
                if (b.TicksLeft <= 0)
                {
                    _burns.RemoveAt(i);
                    continue;
                }
                b.NextTickTick += b.IntervalTicks;
                _burns[i] = b;
            }
        }

        private void ProcessHeals(uint now)
        {
            for (int i = _heals.Count - 1; i >= 0; i--)
            {
                PendingHeal h = _heals[i];
                if (now < h.NextTickTick) continue;
                NetworkHeroMotor target = h.Target;
                if (target == null || !target.IsAlive)
                {
                    _heals.RemoveAt(i);
                    continue;
                }
                float healed = target.HealServer(h.AmountPerTick);
                Debug.Log($"MENDERS PULSE TICK: target={target.name} heal={healed:F1} hp={target.CurrentHealth:F1}/{target.MaxHealth:F1}");
                h.TicksLeft--;
                if (h.TicksLeft <= 0)
                {
                    _heals.RemoveAt(i);
                    continue;
                }
                h.NextTickTick += h.IntervalTicks;
                _heals[i] = h;
            }
        }

        private void ApplyKillRefund(int slotIdx, float refundSeconds)
        {
            if (refundSeconds <= 0f || base.TimeManager == null) return;
            uint now = base.TimeManager.Tick;
            uint refundTicks = SecondsToTicks(refundSeconds);
            uint ready = _cooldownReadyTick[slotIdx];
            uint newReady = ready > now + refundTicks ? ready - refundTicks : now;
            SetCooldown(slotIdx, now, newReady, _cooldownDurationSec[slotIdx]);
            Debug.Log($"CINDER BRAND KILL: caster={CasterName} cooldownRefund={refundSeconds:F1}s cooldownRemaining={(newReady > now ? (newReady - now) / 60f : 0f):F1}s");
        }

        // ------------------------------------------------------------ geometry helpers

        private void ExecuteLineBurst(Vector3 originFlat, Vector3 dir, float length, float halfWidth, float rawDamage, DamageType type, out int hits, out float dealtTotal)
        {
            hits = 0;
            dealtTotal = 0f;
            float width = Mathf.Max(0.2f, halfWidth);
            Vector3 axisCenter = originFlat + Vector3.up * 1.0f;
            Vector3 p1 = axisCenter + dir * Mathf.Min(width, length * 0.5f);
            Vector3 p2 = axisCenter + dir * Mathf.Max(width, length - width);
            int count = Physics.OverlapCapsuleNonAlloc(p1, p2, width, _hitBuffer, _targetMask, QueryTriggerInteraction.Ignore);
            CollectValidTargets(count, _motor.Team, _targets);
            for (int i = 0; i < _targets.Count; i++)
            {
                IDamageable target = _targets[i];
                float before = GetHealth(target);
                ApplyAbilityDamage(target, rawDamage, type);
                float dealt = Mathf.Max(0f, before - GetHealth(target));
                dealtTotal += dealt;
                hits++;
            }
        }

        private void ExecuteGroundBurst(Vector3 centerFlat, float radius, float rawDamage, DamageType type,
            float slowPercent, int slowSourceId, float slowSeconds, float markPercent, float markSeconds,
            out int hits, out float dealtTotal)
        {
            hits = 0;
            dealtTotal = 0f;
            // Strict ground radius: the overlap query is padded by 1.2 m only so
            // edge colliders can be collected, then the exact centre-to-target
            // distance is filtered against the ability radius (no forgiveness).
            float filterRadius = radius;
            float filterSq = filterRadius * filterRadius;
            int count = Physics.OverlapSphereNonAlloc(centerFlat + Vector3.up * 1.0f, radius + 1.2f, _hitBuffer, _targetMask, QueryTriggerInteraction.Ignore);
            CollectValidTargets(count, _motor.Team, _targets);
            for (int i = 0; i < _targets.Count; i++)
            {
                IDamageable target = _targets[i];
                if (!(target is Component comp)) continue;
                Vector3 p = comp.transform.position;
                float dx = p.x - centerFlat.x;
                float dz = p.z - centerFlat.z;
                if (dx * dx + dz * dz > filterSq) continue;

                float before = GetHealth(target);
                ApplyAbilityDamage(target, rawDamage, type);
                float dealt = Mathf.Max(0f, before - GetHealth(target));
                dealtTotal += dealt;
                hits++;

                // Timed debuffs (slow / DamageAmp mark) are StatModifiers on the
                // victim's StatContainer: enemy heroes (incl. bot heroes) carry
                // one, so they receive them; lane minions, jungle camps and
                // bosses have no StatContainer and take damage only. No unit is
                // displaced or hard-CC'd (megaplan 10.3 / 10.4).
                if (target is NetworkHeroMotor heroTarget && heroTarget.IsAlive)
                {
                    if (slowPercent > 0f && slowSeconds > 0f)
                        heroTarget.ApplyKitSlowServer(slowSourceId, slowPercent, slowSeconds);
                    if (markPercent > 0f && markSeconds > 0f)
                        heroTarget.ApplyKitModifierServer(KitSourceIds.SpiritVerdictMark, StatType.DamageReduction,
                            ModifierOp.FlatAdd, -markPercent, markSeconds);
                }
            }
        }

        private Vector3 ClampCircleCenter(Vector3 aimPoint, float maxRange)
        {
            Vector3 origin = transform.position;
            Vector3 flat = aimPoint - origin;
            flat.y = 0f;
            float dist = flat.magnitude;
            if (maxRange > 0f && dist > maxRange)
                flat = flat / dist * maxRange;
            return new Vector3(origin.x + flat.x, origin.y, origin.z + flat.z);
        }

        private Vector3 FlatForwardTo(Vector3 aimPoint)
        {
            Vector3 flat = aimPoint - transform.position;
            flat.y = 0f;
            if (flat.sqrMagnitude < 0.0001f)
            {
                flat = transform.forward;
                flat.y = 0f;
            }
            if (flat.sqrMagnitude < 0.0001f) flat = Vector3.forward;
            return flat.normalized;
        }

        private static Vector3 FlatPos(Vector3 p) => new Vector3(p.x, p.y, p.z);

        private float ComputeRawDamage(AbilityDefinitionSO def, float bonusDmg)
        {
            float might = _stats != null ? _stats.GetStat(StatType.PhysicalMight) : 0f;
            float arcane = _stats != null ? _stats.GetStat(StatType.ArcaneRunePower) : 0f;
            return def.BaseDamage + bonusDmg + (might * def.MightRatio) + (arcane * def.ArcaneRatio);
        }

        /// <summary>
        /// Resolves the colliders touched by an overlap query into legal enemy
        /// combat units only: enemy heroes, enemy lane minions, jungle camps
        /// and bosses. Towers / inhibitors / crystals (and anything else that
        /// implements IDamageable) are never returned.
        /// </summary>
        private void CollectValidTargets(int count, TeamId team, List<IDamageable> outList)
        {
            outList.Clear();
            for (int i = 0; i < count; i++)
            {
                Collider col = _hitBuffer[i];
                if (col == null) continue;
                if (!TryResolveEnemy(col, team, out IDamageable dmg)) continue;
                bool dup = false;
                for (int j = 0; j < outList.Count; j++)
                {
                    if (ReferenceEquals(outList[j], dmg)) { dup = true; break; }
                }
                if (!dup) outList.Add(dmg);
            }
        }

        private bool TryResolveEnemy(Collider col, TeamId team, out IDamageable dmg)
        {
            dmg = null;
            if (col.transform.root == transform.root) return false;

            NetworkHeroMotor h = col.GetComponentInParent<NetworkHeroMotor>();
            if (h != null)
            {
                if (h == _motor || h.Team == team || !h.IsAlive) return false;
                dmg = h;
                return true;
            }
            LaneMinionUnit m = col.GetComponentInParent<LaneMinionUnit>();
            if (m != null)
            {
                if (m.Team == team || !m.IsAlive) return false;
                dmg = m;
                return true;
            }
            CampEnemy c = col.GetComponentInParent<CampEnemy>();
            if (c != null)
            {
                if (!c.IsAlive) return false;
                dmg = c;
                return true;
            }
            BossEnemy b = col.GetComponentInParent<BossEnemy>();
            if (b != null)
            {
                if (!b.IsAlive) return false;
                dmg = b;
                return true;
            }
            return false;
        }

        private void ApplyAbilityDamage(IDamageable target, float rawDamage, DamageType type)
        {
            if (target == null || rawDamage <= 0f) return;
            DamagePacket packet = new DamagePacket
            {
                AttackerObjectId = _motor.NetworkObjectId,
                TargetObjectId = target.NetworkObjectId,
                RawAmount = rawDamage,
                Type = type,
                TriggersTowerAggro = false
            };
            target.ApplyServerDamage(packet, _stats);
        }

        private static float GetHealth(IDamageable d)
        {
            if (d is NetworkHeroMotor h) return h.CurrentHealth;
            if (d is LaneMinionUnit m) return m.CurrentHealth;
            if (d is CampEnemy c) return c.CurrentHealth;
            if (d is BossEnemy b) return b.CurrentHealth;
            return 0f;
        }

        // ------------------------------------------------------------ cooldown + validation helpers

        private bool CanCast(uint now, out string reason)
        {
            reason = null;
            if (_motor == null || !_motor.IsAlive) { reason = "Dead"; return false; }
            if (_motor.IsSilenced) { reason = "Silenced"; return false; }
            if (_motor.IsStunnedOrRooted) { reason = "StunnedOrRooted"; return false; }
            if (now < _globalLockoutTick) { reason = "GlobalLockout"; return false; }
            return true;
        }

        private void SetCooldown(int slotIdx, uint now, uint readyTick, float displayDurationSec)
        {
            _cooldownReadyTick[slotIdx] = readyTick;
            _cooldownDurationSec[slotIdx] = Mathf.Max(0.01f, displayDurationSec);
            uint rem = readyTick > now ? readyTick - now : 0u;
            _cooldownEndTime[slotIdx] = Time.unscaledTime + rem / 60f;
            ObserversRpcSyncCooldown(slotIdx, readyTick, now, _cooldownDurationSec[slotIdx]);
        }

        [ObserversRpc]
        private void ObserversRpcSyncCooldown(int slotIdx, uint readyTick, uint serverTick, float displayDurationSec)
        {
            if (slotIdx < 0 || slotIdx >= SlotCount) return;
            _cooldownReadyTick[slotIdx] = readyTick;
            _cooldownDurationSec[slotIdx] = Mathf.Max(0.01f, displayDurationSec);
            if (!base.IsServerInitialized)
            {
                uint rem = readyTick > serverTick ? readyTick - serverTick : 0u;
                _cooldownEndTime[slotIdx] = Time.unscaledTime + rem / 60f;
            }
        }

        /// <summary>Server-only cooldown reset for the self-test probe / sandbox. Never called in normal play.</summary>
        [Server]
        public void ServerClearCooldown(int slotIdx)
        {
            if (slotIdx < 0 || slotIdx >= SlotCount || base.TimeManager == null) return;
            uint now = base.TimeManager.Tick;
            _cooldownReadyTick[slotIdx] = 0u;
            _cooldownDurationSec[slotIdx] = 0.01f;
            _cooldownEndTime[slotIdx] = 0f;
            _globalLockoutTick = now;
            ObserversRpcSyncCooldown(slotIdx, now, now, 0.01f);
        }

        /// <summary>Server-side remaining cooldown in ticks for a slot (0 = ready).</summary>
        public uint GetCooldownRemainingTicks(int slotIdx)
        {
            if (slotIdx < 0 || slotIdx >= SlotCount || base.TimeManager == null) return 0u;
            uint now = base.TimeManager.Tick;
            return _cooldownReadyTick[slotIdx] > now ? _cooldownReadyTick[slotIdx] - now : 0u;
        }

        /// <summary>Server-only loadout switch used by the probe now and by the Phase 11 loadout UI later.</summary>
        [Server]
        public void ServerEquipSummonerSpell(int slotIndex, SummonerSpellId id)
        {
            if (id == SummonerSpellId.None) return;
            if (slotIndex == SummonerSpells.SlotD) _spellD = id;
            else if (slotIndex == SummonerSpells.SlotF) _spellF = id;
            else return;
            int idx = slotIndex == SummonerSpells.SlotD ? (int)AbilitySlot.SpellD : (int)AbilitySlot.SpellF;
            uint now = base.TimeManager != null ? base.TimeManager.Tick : 0u;
            SetCooldown(idx, now, now, 0.01f);
        }

        [ObserversRpc]
        private void ObserversRpcFx(int kind, Vector3 a, Vector3 b, float radius)
        {
            PlayFxLocal(kind, a, b, radius);
        }

        private bool IsRedTeam => _motor != null && _motor.Team == TeamId.SouthSpikslia;

        private Material FxStormMat => IsRedTeam && _fxStormRed != null ? _fxStormRed : _fxStorm;
        private Material FxFrostMat => IsRedTeam && _fxFrostRed != null ? _fxFrostRed : _fxFrost;
        private Material FxWindMat => IsRedTeam && _fxWindRed != null ? _fxWindRed : _fxWind;
        private Material FxSpiritMat => IsRedTeam && _fxSpiritRed != null ? _fxSpiritRed : _fxSpirit;

        private void PlayFxLocal(int kind, Vector3 a, Vector3 b, float radius)
        {
            // Every burst plays through the shared AudioManager clip table so
            // abilities and summoner spells are audible (ids are wired by the
            // scene builder's WireAudioManager; missing ids warn once). Burst
            // lifetimes stay well under the 1.2 s VFX budget (AbilityFX).
            switch (kind)
            {
                case FxStormLance:
                    AbilityFX.Beam(FxStormMat, a + Vector3.up * 1.1f, b + Vector3.up * 1.1f, 0.36f, 0.32f);
                    AbilityFX.Orb(FxStormMat, b + Vector3.up * 1.1f, 0.7f, 0.15f, 0.3f);
                    // trailing streak + bright tip
                    AbilityFX.Orb(FxStormMat, a + Vector3.up * 1.1f, 0.25f, 0.05f, 0.32f);
                    AbilityFX.Orb(FxStormMat, (a + b) * 0.5f + Vector3.up * 1.1f, 0.18f, 0.04f, 0.32f);
                    AudioManager.Play("rune_cast", 0.8f);
                    break;
                case FxFrostBloom:
                    AbilityFX.RingBurst(FxFrostMat, a, 0.5f, radius, 0.45f);
                    AbilityFX.Orb(FxFrostMat, a + Vector3.up * 0.6f, 0.6f, 1.9f, 0.38f);
                    // ice shards at rim
                    for (int i = 0; i < 6; i++)
                    {
                        float ang = i * 60f * Mathf.Deg2Rad;
                        Vector3 sp = a + new Vector3(Mathf.Cos(ang) * radius * 0.9f, 0.4f, Mathf.Sin(ang) * radius * 0.9f);
                        AbilityFX.Orb(FxFrostMat, sp, 0.25f, 0.08f, 0.45f);
                    }
                    AudioManager.Play("rune_cast", 0.9f);
                    break;
                case FxWindSurge:
                    AbilityFX.RingBurst(FxWindMat, a, 0.65f, 2.6f, 0.45f);
                    AbilityFX.Orb(FxWindMat, a + Vector3.up * 1.2f, 0.8f, 1.7f, 0.35f);
                    // dust streaks
                    for (int i = 0; i < 4; i++)
                    {
                        float ang = i * 90f * Mathf.Deg2Rad;
                        Vector3 sp = a + new Vector3(Mathf.Cos(ang) * 1.3f, 0.8f, Mathf.Sin(ang) * 1.3f);
                        AbilityFX.Orb(FxWindMat, sp, 0.2f, 0.05f, 0.45f);
                    }
                    AudioManager.Play("rune_cast", 0.7f);
                    break;
                case FxSpiritTelegraph:
                    AbilityFX.RingBurst(FxSpiritMat, a, radius, radius, 0.6f);
                    AbilityFX.Orb(FxSpiritMat, a + Vector3.up * 0.5f, 0.4f, 1.2f, 0.6f);
                    AudioManager.Play("rune_cast", 1.0f);
                    break;
                case FxSpiritImpact:
                    AbilityFX.RingBurst(FxSpiritMat, a, 0.6f, radius * 1.12f, 0.45f);
                    AbilityFX.Orb(FxSpiritMat, a + Vector3.up * 0.9f, 1.0f, 3.4f, 0.42f);
                    // heavier strike beam (vertical pillar)
                    AbilityFX.Beam(FxSpiritMat, a + Vector3.up * 0.5f, a + Vector3.up * 4.0f, 0.4f, 0.42f);
                    AudioManager.Play("combo_stormfrost", 0.9f);
                    break;
                case FxFlash:
                    AbilityFX.Beam(_fxFlash, a + Vector3.up * 1.0f, b + Vector3.up * 1.0f, 0.5f, 0.22f);
                    AbilityFX.RingBurst(_fxFlash, a, 0.6f, 1.5f, 0.32f);
                    AbilityFX.RingBurst(_fxFlash, b, 1.4f, 0.4f, 0.32f);
                    // after-image
                    AbilityFX.Orb(_fxFlash, a + Vector3.up * 1.0f, 0.6f, 0.1f, 0.22f);
                    AudioManager.Play("combo_stormfrost", 0.7f);
                    break;
                case FxCinderBrand:
                    AbilityFX.Beam(_fxCinder, a + Vector3.up * 1.2f, b + Vector3.up * 1.2f, 0.3f, 0.28f);
                    AbilityFX.RingBurst(_fxCinder, b, 0.35f, 1.15f, 0.35f);
                    // sparks
                    for (int i = 0; i < 5; i++)
                    {
                        float ang = i * 72f * Mathf.Deg2Rad;
                        Vector3 sp = b + new Vector3(Mathf.Cos(ang) * 0.6f, 1.2f, Mathf.Sin(ang) * 0.6f);
                        AbilityFX.Orb(_fxCinder, sp, 0.12f, 0.03f, 0.35f);
                    }
                    AudioManager.Play("rune_cast", 0.85f);
                    break;
                case FxRimebind:
                    AbilityFX.RingBurst(_fxRimebind, b, 0.35f, 1.35f, 0.4f);
                    AbilityFX.Orb(_fxRimebind, b + Vector3.up * 1.0f, 0.9f, 0.2f, 0.35f);
                    AudioManager.Play("rune_cast", 0.75f);
                    break;
                case FxWardspark:
                    AbilityFX.Beam(_fxWardspark, a + Vector3.up * 1.2f, b + Vector3.up * 1.2f, 0.45f, 0.28f);
                    AbilityFX.Orb(_fxWardspark, b + Vector3.up * 1.0f, 0.5f, 1.9f, 0.35f);
                    AudioManager.Play("rune_cast", 0.85f);
                    break;
                case FxMendersPulse:
                    AbilityFX.RingBurst(_fxMenders, a, 0.5f, radius, 0.5f);
                    AudioManager.Play("rune_cast", 0.65f);
                    break;
            }
        }

        private static uint SecondsToTicks(float seconds) => (uint)Mathf.Max(0, Mathf.CeilToInt(seconds * 60f));
        private static uint LockoutTicks() => SecondsToTicks(SummonerSpells.GlobalCastLockoutSeconds);

        private static string SlotKey(AbilitySlot slot)
        {
            switch (slot)
            {
                case AbilitySlot.SkillQ: return "Q";
                case AbilitySlot.SkillW: return "W";
                case AbilitySlot.SkillE: return "E";
                case AbilitySlot.UltimateR: return "R";
                case AbilitySlot.SpellD: return "D";
                case AbilitySlot.SpellF: return "F";
                default: return "?";
            }
        }

        private static string Fmt(Vector3 v) => $"({v.x:F2},{v.y:F2},{v.z:F2})";
    }

    public interface IDamageable
    {
        uint NetworkObjectId { get; }
        TeamId Team { get; }
        bool IsAlive { get; }
        void ApplyServerDamage(in DamagePacket packet, StatContainer attackerStats);
    }
}
