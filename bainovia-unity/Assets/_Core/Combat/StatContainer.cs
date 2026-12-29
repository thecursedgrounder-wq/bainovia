using System.Collections.Generic;
using UnityEngine;

namespace Bainovia.Combat
{
    public sealed class StatContainer
    {
        private readonly float[] _baseValues = new float[(int)StatType.COUNT];
        private readonly float[] _cachedValues = new float[(int)StatType.COUNT];
        private readonly bool[] _dirtyFlags = new bool[(int)StatType.COUNT];
        private readonly List<StatModifier> _modifiers = new List<StatModifier>(32);

        public void SetBaseStat(StatType stat, float value)
        {
            int idx = (int)stat;
            _baseValues[idx] = value;
            _dirtyFlags[idx] = true;
        }

        public void AddModifier(in StatModifier mod)
        {
            _modifiers.Add(mod);
            _dirtyFlags[(int)mod.Stat] = true;
        }

        public int RemoveModifiersFromSource(int sourceId)
        {
            int removed = 0;
            for (int i = _modifiers.Count - 1; i >= 0; i--)
            {
                if (_modifiers[i].SourceId == sourceId)
                {
                    _dirtyFlags[(int)_modifiers[i].Stat] = true;
                    _modifiers.RemoveAt(i);
                    removed++;
                }
            }
            return removed;
        }

        /// <summary>True when at least one live modifier from this source is present.</summary>
        public bool HasModifierFromSource(int sourceId)
        {
            for (int i = 0; i < _modifiers.Count; i++)
            {
                if (_modifiers[i].SourceId == sourceId) return true;
            }
            return false;
        }

        /// <summary>Sum of the modifier values a single source currently adds to a stat (0 when absent).</summary>
        public float GetModifierTotal(int sourceId, StatType stat)
        {
            float sum = 0f;
            for (int i = 0; i < _modifiers.Count; i++)
            {
                if (_modifiers[i].SourceId == sourceId && _modifiers[i].Stat == stat)
                    sum += _modifiers[i].Value;
            }
            return sum;
        }

        public void TickExpirations(uint currentServerTick)
        {
            for (int i = _modifiers.Count - 1; i >= 0; i--)
            {
                uint expiry = _modifiers[i].ExpiryTick;
                if (expiry != 0 && currentServerTick >= expiry)
                {
                    _dirtyFlags[(int)_modifiers[i].Stat] = true;
                    _modifiers.RemoveAt(i);
                }
            }
        }

        public float GetStat(StatType stat)
        {
            int idx = (int)stat;
            if (_dirtyFlags[idx])
            {
                _cachedValues[idx] = RecalculateStat(stat);
                _dirtyFlags[idx] = false;
            }
            return _cachedValues[idx];
        }

        private float RecalculateStat(StatType stat)
        {
            float flatSum = _baseValues[(int)stat];
            float percentAddSum = 0f;
            float percentMultProduct = 1f;

            for (int i = 0; i < _modifiers.Count; i++)
            {
                StatModifier mod = _modifiers[i];
                if (mod.Stat != stat) continue;

                switch (mod.Operation)
                {
                    case ModifierOp.FlatAdd:
                        flatSum += mod.Value;
                        break;
                    case ModifierOp.PercentAdd:
                        percentAddSum += mod.Value;
                        break;
                    case ModifierOp.PercentMultiply:
                        percentMultProduct *= (1f + mod.Value);
                        break;
                }
            }

            float finalValue = flatSum * (1f + percentAddSum) * percentMultProduct;
            return ApplyStatClamps(stat, finalValue);
        }

        private static float ApplyStatClamps(StatType stat, float value)
        {
            switch (stat)
            {
                case StatType.AttackSpeed:
                    return Mathf.Clamp(value, 0.2f, 2.5f);
                case StatType.MoveSpeed:
                    if (value > 650f) return 650f + (value - 650f) * 0.5f;
                    if (value > 550f) return 550f + (value - 550f) * 0.8f;
                    return Mathf.Max(0f, value);
                case StatType.PercentPhysicalPen:
                case StatType.PercentArcanePen:
                    return Mathf.Clamp(value, 0f, 0.45f);
                case StatType.DamageReduction:
                    return Mathf.Clamp(value, -0.5f, 0.75f);
                case StatType.DamageAmp:
                    // Phase 8: Rimebind applies DamageAmp -0.30 to the victim
                    // (their outgoing damage drops 30% in CombatMath). CombatMath
                    // already floors the net modifier at 0.1, so a bounded
                    // negative amp is safe.
                    return Mathf.Clamp(value, -0.5f, 1.5f);
                case StatType.HealingReduction:
                    return Mathf.Clamp(value, 0f, 0.9f);
                default:
                    return Mathf.Max(0f, value);
            }
        }
    }
}
