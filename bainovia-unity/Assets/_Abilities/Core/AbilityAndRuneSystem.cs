using System.Collections.Generic;
using FishNet.Object;
using UnityEngine;
using Bainovia.Combat;

namespace Bainovia.Abilities
{
    public enum AbilitySlot : byte
    {
        BasicAttack = 0,
        SkillQ = 1,
        SkillE = 2,
        UltimateR = 3,
        CapstoneActiveF = 4
    }

    public enum AbilityGeometry : byte
    {
        MeleeArc = 0,
        LinearProjectile = 1,
        GroundCircleAoE = 2,
        SelfBuffOrDash = 3
    }

    [CreateAssetMenu(menuName = "Bainovia/Ability Definition")]
    public sealed class AbilityDefinitionSO : ScriptableObject
    {
        public string AbilityId;
        public AbilityGeometry Geometry;
        public DamageType DamageType;
        public float BaseCooldownSeconds = 8f;
        public float EnergyCost = 50f;
        public float CastWindupSeconds = 0.25f;
        public float BaseDamage = 90f;
        public float MightRatio = 0.75f;
        public float ArcaneRatio = 0.0f;
        public float RangeMeters = 4.5f;
        public float RadiusMeters = 2.2f;
        public CCType CrowdControl = CCType.None;
        public float CCDurationSeconds = 0f;
    }

    [CreateAssetMenu(menuName = "Bainovia/Rune Item Definition")]
    public sealed class RuneItemSO : ScriptableObject
    {
        public int RuneId;
        public string RuneName;
        public int ShardCost = 450;
        public bool IsCapstone;
        public List<StatModifier> PassiveStats = new List<StatModifier>();

        [Header("Albion-Style Runtime Ability Mutation")]
        public bool MutatesSlot;
        public AbilitySlot TargetSlot;
        public float CooldownMultiplier = 1f;
        public float RadiusBonusMeters = 0f;
        public float BonusFlatDamage = 0f;
        public CCType OverrideCC = CCType.None;
        public float OverrideCCDuration = 0f;
    }

    public sealed class AbilityCaster : NetworkBehaviour
    {
        [SerializeField] private LayerMask _targetMask;
        [SerializeField] private AbilityDefinitionSO[] _equippedAbilities = new AbilityDefinitionSO[5];

        private readonly uint[] _cooldownReadyTick = new uint[5];
        private readonly List<RuneItemSO> _socketedRunes = new List<RuneItemSO>(5);
        private readonly Collider[] _hitBuffer = new Collider[24];
        private StatContainer _stats;

        public void Initialize(StatContainer stats) => _stats = stats;

        [Server]
        public bool TrySocketRune(RuneItemSO rune)
        {
            if (_socketedRunes.Count >= 5 || rune == null) return false;
            _socketedRunes.Add(rune);

            for (int i = 0; i < rune.PassiveStats.Count; i++)
            {
                StatModifier raw = rune.PassiveStats[i];
                _stats.AddModifier(new StatModifier(rune.RuneId, raw.Stat, raw.Operation, raw.Value, 0));
            }
            return true;
        }

        [ServerRpc]
        public void ServerRequestCast(AbilitySlot slot, Vector3 aimPoint, uint clientCastTick)
        {
            int idx = (int)slot;
            if (idx < 0 || idx >= _equippedAbilities.Length) return;

            AbilityDefinitionSO def = _equippedAbilities[idx];
            if (def == null) return;

            uint now = base.TimeManager.Tick;
            if (now < _cooldownReadyTick[idx]) return;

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
            _cooldownReadyTick[idx] = now + cdTicks;

            ExecuteServerHitDetection(def, aimPoint, clientCastTick, radiusBonus, bonusDmg);
        }

        [Server]
        private void ExecuteServerHitDetection(
            AbilityDefinitionSO def,
            Vector3 aimPoint,
            uint clientTick,
            float radiusBonus,
            float bonusDmg)
        {
            uint serverTick = base.TimeManager.Tick;
            uint rewindTick = (serverTick > clientTick && (serverTick - clientTick) <= 15) ? clientTick : serverTick;

            Vector3 origin = def.Geometry == AbilityGeometry.GroundCircleAoE
                ? Vector3.MoveTowards(transform.position, aimPoint, def.RangeMeters)
                : transform.position + transform.forward * (def.RangeMeters * 0.5f);

            int count = LagCompensatedHitbox.OverlapSphereRewound(
                rewindTick,
                origin,
                def.RadiusMeters + radiusBonus,
                _targetMask,
                _hitBuffer);

            float might = _stats != null ? _stats.GetStat(StatType.PhysicalMight) : 0f;
            float arcane = _stats != null ? _stats.GetStat(StatType.ArcaneRunePower) : 0f;
            float rawDamage = def.BaseDamage + bonusDmg + (might * def.MightRatio) + (arcane * def.ArcaneRatio);

            for (int i = 0; i < count; i++)
            {
                Collider col = _hitBuffer[i];
                if (col.transform.root == transform.root) continue;

                if (col.TryGetComponent<IDamageable>(out var target))
                {
                    DamagePacket packet = new DamagePacket
                    {
                        AttackerObjectId = (uint)base.ObjectId,
                        TargetObjectId = target.NetworkObjectId,
                        RawAmount = rawDamage,
                        Type = def.DamageType,
                        TriggersTowerAggro = true
                    };
                    target.ApplyServerDamage(packet, _stats);
                }
            }
        }
    }

    public interface IDamageable
    {
        uint NetworkObjectId { get; }
        TeamId Team { get; }
        bool IsAlive { get; }
        void ApplyServerDamage(in DamagePacket packet, StatContainer attackerStats);
    }
}
