using System;

namespace Bainovia.Combat
{
    public enum TeamId : byte
    {
        Neutral = 0,
        NorthStormborn = 1,
        SouthSpikslia = 2
    }

    public enum StatType : byte
    {
        MaxHealth = 0,
        HealthRegen = 1,
        MaxRuneEnergy = 2,
        EnergyRegen = 3,
        PhysicalMight = 4,
        ArcaneRunePower = 5,
        FrostFortitude = 6,
        SunWard = 7,
        AttackSpeed = 8,
        AbilityHaste = 9,
        MoveSpeed = 10,
        FlatPhysicalPen = 11,
        PercentPhysicalPen = 12,
        FlatArcanePen = 13,
        PercentArcanePen = 14,
        DamageAmp = 15,
        DamageReduction = 16,
        HealingReduction = 17, // Phase 8: 0..0.9 incoming-heal cut (Cinder Brand = 0.40)
        COUNT = 18
    }

    public enum ModifierOp : byte
    {
        FlatAdd = 0,
        PercentAdd = 1,
        PercentMultiply = 2
    }

    public enum DamageType : byte
    {
        Physical = 0,
        Arcane = 1,
        True = 2
    }

    public enum CCType : byte
    {
        None = 0,
        Slow = 1,
        Root = 2,
        Silence = 3,
        Stun = 4,
        Knockup = 5,
        Fear = 6,
        Suppress = 7
    }

    [Serializable]
    public struct StatModifier : IEquatable<StatModifier>
    {
        public readonly int SourceId;
        public readonly StatType Stat;
        public readonly ModifierOp Operation;
        public readonly float Value;
        public readonly uint ExpiryTick; // 0 = permanent until explicitly removed

        public StatModifier(int sourceId, StatType stat, ModifierOp operation, float value, uint expiryTick = 0)
        {
            SourceId = sourceId;
            Stat = stat;
            Operation = operation;
            Value = value;
            ExpiryTick = expiryTick;
        }

        public bool Equals(StatModifier other) =>
            SourceId == other.SourceId && Stat == other.Stat && Operation == other.Operation;
    }

    public struct DamagePacket
    {
        public uint AttackerObjectId;
        public uint TargetObjectId;
        public float RawAmount;
        public DamageType Type;
        public float FlatPenetration;
        public float PercentPenetration;
        public bool TriggersTowerAggro;
    }
}
