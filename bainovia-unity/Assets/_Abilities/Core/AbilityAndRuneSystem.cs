using System.Collections.Generic;
using FishNet.Object;
using UnityEngine;
using Bainovia.Combat;
using Bainovia.Heroes;
using Bainovia.Map;

namespace Bainovia.Abilities
{
    public enum AbilitySlot : byte
    {
        BasicAttack = 0,
        SkillQ = 1,
        SkillE = 2,
        UltimateR = 3,
        CapstoneActiveF = 4,
        // Phase 8 additions (existing values above are unchanged on purpose:
        // rune assets and the bot code reference them by value).
        SkillW = 5,
        SpellD = 6,
        SpellF = 7
    }

    public enum AbilityGeometry : byte
    {
        MeleeArc = 0,
        LinearProjectile = 1,
        GroundCircleAoE = 2,
        SelfBuffOrDash = 3,
        // Phase 8 additions.
        LinePierce = 4,
        SelfBuff = 5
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

        [Header("Phase 8 rune kit riders")]
        public float SlowPercent = 0f;              // 0..1 slow applied to enemy heroes hit
        public float DamageAmpPercent = 0f;         // 0..1 "takes more damage" mark (applied as -DamageReduction)
        public float DamageAmpSeconds = 0f;
        public float SelfHastePercent = 0f;         // 0..1 self MoveSpeed buff
        public float SelfHasteSeconds = 0f;
        public float NextAttackBonusFlat = 0f;      // flat Arcane damage added to the next basic attack
        public float NextAttackBonusSeconds = 0f;   // window to land that attack
        public float NextAttackSlowPercent = 0f;    // slow applied by that charged attack
        public float NextAttackSlowSeconds = 0f;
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

    /// <summary>
    /// Server-authoritative caster for the hero kit (Phase 8, megaplan section 10).
    /// Rune abilities Q/W/E/R come from AbilityDefinitionSO assets; summoner
    /// spells D/F are a fixed pair configured by MatchConfig (Flash is always
    /// one of them). Every request is validated on the server; invalid requests
    /// do nothing and cost nothing. Structures (towers / inhibitors / crystals)
    /// are never legal targets.
    /// </summary>
}
