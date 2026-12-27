using UnityEngine;

namespace Bainovia.Combat
{
    public static class CombatMath
    {
        private const float ArmorConstant = 100f;
        private const uint DRWindowTicks = 480; // 8.0s at 60Hz

        public static float ResolveFinalDamage(in DamagePacket packet, StatContainer attacker, StatContainer target)
        {
            if (packet.RawAmount <= 0f) return 0f;

            float mitigationMultiplier = 1f;

            if (packet.Type != DamageType.True)
            {
                float baseResist = packet.Type == DamageType.Physical
                    ? target.GetStat(StatType.FrostFortitude)
                    : target.GetStat(StatType.SunWard);

                float flatPen = packet.FlatPenetration + (attacker != null
                    ? (packet.Type == DamageType.Physical
                        ? attacker.GetStat(StatType.FlatPhysicalPen)
                        : attacker.GetStat(StatType.FlatArcanePen))
                    : 0f);

                float pctPen = Mathf.Clamp01(packet.PercentPenetration + (attacker != null
                    ? (packet.Type == DamageType.Physical
                        ? attacker.GetStat(StatType.PercentPhysicalPen)
                        : attacker.GetStat(StatType.PercentArcanePen))
                    : 0f));

                float effectiveResist = Mathf.Max(0f, (baseResist - flatPen) * (1f - pctPen));
                mitigationMultiplier = ArmorConstant / (ArmorConstant + effectiveResist);
            }

            float amp = attacker != null ? attacker.GetStat(StatType.DamageAmp) : 0f;
            float reduction = target != null ? target.GetStat(StatType.DamageReduction) : 0f;
            float netModifier = Mathf.Max(0.1f, 1f + amp - reduction);

            return packet.RawAmount * mitigationMultiplier * netModifier;
        }

        public static uint ComputeEffectiveCooldownTicks(float baseCooldownSeconds, float abilityHaste, uint tickRate = 60)
        {
            float hasteFactor = 100f / (100f + Mathf.Max(0f, abilityHaste));
            float effectiveSeconds = Mathf.Max(0.1f, baseCooldownSeconds * hasteFactor);
            return (uint)Mathf.CeilToInt(effectiveSeconds * tickRate);
        }

        public static uint ResolveCCDurationTicks(
            CCType type,
            uint baseTicks,
            uint currentTick,
            ref byte drStackCount,
            ref uint lastHardCCTick)
        {
            if (type == CCType.None || type == CCType.Slow)
                return baseTicks;

            if (currentTick - lastHardCCTick > DRWindowTicks)
                drStackCount = 0;

            float multiplier = drStackCount switch
            {
                0 => 1.00f,
                1 => 0.65f,
                2 => 0.35f,
                _ => 0.00f
            };

            if (type == CCType.Suppress)
                multiplier = 1.00f;

            drStackCount = (byte)Mathf.Min(255, drStackCount + 1);
            lastHardCCTick = currentTick;

            return (uint)Mathf.RoundToInt(baseTicks * multiplier);
        }
    }
}
