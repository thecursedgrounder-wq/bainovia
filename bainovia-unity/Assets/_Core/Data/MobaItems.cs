using UnityEngine;
using Bainovia.Combat;

namespace Bainovia.Data
{
    /// <summary>
    /// Shop item list (blue side only). One place for all item names, costs and stat bonuses.
    /// The shop panel and hero buying logic read this list; nothing else stores item numbers.
    /// </summary>
    public static class MobaItems
    {
        public struct ItemDef
        {
            public string Name;
            public int Cost;
            public StatType Stat;
            public ModifierOp Op;
            public float Value;
            public string BonusText;
        }

        public const int MaxItems = 6;

        public static readonly ItemDef[] Items =
        {
            new ItemDef { Name = "Small Sword",    Cost = 350,  Stat = StatType.PhysicalMight,  Op = ModifierOp.FlatAdd, Value = 15f,   BonusText = "+15 damage" },
            new ItemDef { Name = "Big Sword",      Cost = 1200, Stat = StatType.PhysicalMight,  Op = ModifierOp.FlatAdd, Value = 45f,   BonusText = "+45 damage" },
            new ItemDef { Name = "Health Crystal", Cost = 450,  Stat = StatType.MaxHealth,      Op = ModifierOp.FlatAdd, Value = 150f,  BonusText = "+150 max health" },
            new ItemDef { Name = "Speed Boots",    Cost = 400,  Stat = StatType.MoveSpeed,      Op = ModifierOp.FlatAdd, Value = 45f,   BonusText = "+45 move speed" },
            new ItemDef { Name = "Armor Plate",    Cost = 500,  Stat = StatType.DamageReduction, Op = ModifierOp.FlatAdd, Value = 0.10f, BonusText = "+10% less damage taken" },
            new ItemDef { Name = "Wolf Charm",     Cost = 1100, Stat = StatType.AttackSpeed,    Op = ModifierOp.FlatAdd, Value = 0.25f, BonusText = "+0.25 attack speed" }
        };
    }
}
