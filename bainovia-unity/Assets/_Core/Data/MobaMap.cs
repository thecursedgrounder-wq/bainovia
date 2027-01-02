using UnityEngine;

namespace Bainovia.Data
{
    public enum CampEnemyKind : byte { ThunderWolf = 0, RuneStalker = 1, FrostBrute = 2, Spiks = 3 }
    public enum BossKind : byte { AncientSpirit = 0, AlphaWolf = 1 }
    public struct LaneDef
    {
        public string Name;
        public Vector2[] BluePoints;
    }

    public struct PlaceDef
    {
        public string Name;
        public Vector2 Point;
    }

    /// <summary>
    /// 5v5 map blueprint (200 m x 200 m, centre 0,0, x left-right, z bottom-top).
    /// Only the blue side is stored here. Every red place is the mirror (-x, -z).
    /// The scene builder reads this data; gameplay reads positions from MatchConfig,
    /// which the builder fills from this file.
    /// </summary>
    public static class MobaMap
    {
        public struct BossData
        {
            public float MaxHealth;
            public float BaseDamage;
            public float AttackIntervalSeconds;
            public float AttackRange;
            public float MoveSpeed;
            public bool Ranged;
        }

        public struct CampEnemyData
        {
            public float MaxHealth;
            public float BaseDamage;
            public float AttackIntervalSeconds;
            public float MoveSpeed;
            public float AttackRange;
            public bool Ranged;
            public int GoldReward;
            public bool BuffWolf;
            public bool BuffRune;
        }

        public const float HalfSize = 100f;

        // Lanes
        public const float LaneWidth = 8f;
        public const float RoadHeight = 0.2f;
        public const float LipWidth = 0.5f;
        public const float LipHeight = 0.5f;
        public const float BridgeWidth = 12f;
        public const float BridgeDepth = 10f;
        public const float BridgeHeight = 0.6f;

        // Blue keep square: x,z in [KeepMin, KeepMax]
        public const float KeepMin = -100f;
        public const float KeepMax = -55f;
        public const float KeepWallThickness = 1f;
        public const float KeepWallHeight = 2.5f;
        public const float GateWidth = 6f;

        // River and pits
        public const float RiverWidth = 14f;
        public const float PitRadius = 6f;
        public const float PitWallHeight = 3f;

        // Values
        public const float TurretRange = 10f;
        public const float TurretHealth = 2500f;
        public const float TurretFireRate = 1f;
        public const float TurretDamageToMinion = 60f;
        public const float TurretDamageToHero = 90f;
        public const float InhibitorHealth = 1800f;
        public const float CrystalHealth = 4000f;

        // Boss pit timing. First spawn after this many seconds of match time;
        // respawn this many seconds after a boss dies.
        public const float BossFirstSpawnSeconds = 240f;
        public const float BossRespawnSeconds = 180f;
        public const float CampRespawnSeconds = 90f;
        public const float CampDiskRadius = 2.5f;
        public const float MountainSize = 14f;

        // Gold rewards.
        public const int HeroKillGold = 300;
        public const int HeroKillXp = 200;
        public const int MinionGoldMelee = 22;
        public const int MinionGoldRanged = 17;
        public const int MinionGoldSiege = 45;

        // Shop range (blue base shop and traders).
        public const float ShopRadius = 8f;

        // Hero basic attack (one data place for combat numbers).
        public const float HeroBaseDamage = 55f;
        public const float HeroBaseAttackSpeed = 1f;
        public const float HeroAttackRange = 3f;
        public const float HeroAttackFrontDot = 0.3f;

        // Fog of war sight radii (one data place).
        public const float HeroSightRadius = 14f;
        public const float MinionSightRadius = 8f;
        public const float StructureSightRadius = 12f;
        public const float WardSightRadius = 12f;

        public static readonly LaneDef[] BlueLanes =
        {
            new LaneDef { Name = "Top", BluePoints = new[] { new Vector2(-90f, -55f), new Vector2(-90f, 90f), new Vector2(60f, 90f) } },
            new LaneDef { Name = "Mid", BluePoints = new[] { new Vector2(-55f, -55f), new Vector2(0f, 0f), new Vector2(55f, 55f) } },
            new LaneDef { Name = "Bottom", BluePoints = new[] { new Vector2(-55f, -90f), new Vector2(90f, -90f), new Vector2(90f, 60f) } }
        };

        // 3 turrets per lane (outer, inner, inhibitor turret)
        public static readonly Vector2[] BlueTurrets =
        {
            new Vector2(-90f, -20f), new Vector2(-90f, 10f), new Vector2(-90f, 40f),
            new Vector2(-15f, -15f), new Vector2(-30f, -30f), new Vector2(-45f, -45f),
            new Vector2(-20f, -90f), new Vector2(10f, -90f), new Vector2(40f, -90f)
        };

        public static readonly Vector2[] BlueNexusTowers = { new Vector2(-70f, -86f), new Vector2(-86f, -70f) };
        public static readonly Vector2[] BlueInhibitors = { new Vector2(-80f, -60f), new Vector2(-60f, -60f), new Vector2(-60f, -80f) };
        public static readonly Vector2[] BlueGates = { new Vector2(-90f, -55f), new Vector2(-55f, -55f), new Vector2(-55f, -90f) };

        public static readonly Vector2 BlueCrystal = new Vector2(-78f, -78f);
        public static readonly Vector2 BlueSpawn = new Vector2(-90f, -90f);
        public static readonly Vector2 BlueHealPad = new Vector2(-92f, -80f);
        public static readonly Vector2 BlueShop = new Vector2(-80f, -92f);
        public static readonly Vector2 BlueSanctuary = new Vector2(-68f, -68f);

        // 6 live camps + 1 abandoned camp per side
        public static readonly PlaceDef[] BlueCamps =
        {
            new PlaceDef { Name = "ThunderWolf", Point = new Vector2(-60f, -30f) },
            new PlaceDef { Name = "RuneStalker", Point = new Vector2(-40f, 0f) },
            new PlaceDef { Name = "Spikling", Point = new Vector2(-66f, 40f) },
            new PlaceDef { Name = "FrostBrute", Point = new Vector2(-32f, -64f) },
            new PlaceDef { Name = "FrostBrute", Point = new Vector2(12f, -40f) },
            new PlaceDef { Name = "Spikling", Point = new Vector2(36f, -64f) },
            new PlaceDef { Name = "Abandoned", Point = new Vector2(4f, -68f) }
        };

        // Two boss pits (mirror pair, different bosses)
        public static readonly PlaceDef[] Pits =
        {
            new PlaceDef { Name = "AncientSpirit", Point = new Vector2(-48f, 24f) },
            new PlaceDef { Name = "AlphaWolf", Point = new Vector2(48f, -24f) }
        };

        // River traders (blue side trader, red side trader)
        public static readonly PlaceDef[] Traders =
        {
            new PlaceDef { Name = "NorthTrader", Point = new Vector2(-6f, 18f) },
            new PlaceDef { Name = "SouthTrader", Point = new Vector2(6f, -18f) }
        };

        // Phase 95 A1 ground detail data table (blue side only; red twin = Mirror).
        // Cliff edges along the map border (blue half).
        public static readonly Vector2[] BlueCliffEdges =
        {
            new Vector2(-95f, -95f),
            new Vector2(-95f, -50f),
            new Vector2(-50f, -95f),
            new Vector2(-95f, 50f)
        };

        // Low rock groups in the jungle (not on lanes, not in camps).
        public static readonly Vector2[] BlueRockGroups =
        {
            new Vector2(-70f, -20f),
            new Vector2(-50f, -40f),
            new Vector2(-30f, -20f),
            new Vector2(10f, -70f)
        };

        // Ice patches on the blue half (red twin becomes cracked dry ground).
        public static readonly Vector2[] BlueIcePatches =
        {
            new Vector2(-80f, -40f),
            new Vector2(-40f, -60f),
            new Vector2(-20f, -30f),
            new Vector2(20f, -50f)
        };

        // Phase 96 A2 trees and bushes (blue half only; red twin = Mirror).
        // Pine trees (dark green + snow cap on blue; bare dead tree on red).
        public static readonly Vector2[] BlueTrees =
        {
            // Clump 1: left jungle near top lane.
            new Vector2(-80f, -20f),
            new Vector2(-75f, -15f),
            new Vector2(-85f, -25f),
            // Clump 2: left jungle mid.
            new Vector2(-60f, 10f),
            new Vector2(-55f, 5f),
            // Clump 3: bottom-left jungle.
            new Vector2(-40f, -70f),
            new Vector2(-35f, -65f),
            // Clump 4: deep jungle.
            new Vector2(-20f, -45f)
        };

        // Frost shrubs (pale blue on blue; dry scrub on red).
        public static readonly Vector2[] BlueShrubs =
        {
            // Clump 1: near tree clump 1.
            new Vector2(-78f, -22f),
            new Vector2(-72f, -18f),
            // Clump 2: near tree clump 2.
            new Vector2(-58f, 8f),
            // Clump 3: near tree clump 3.
            new Vector2(-42f, -68f),
            // Clump 4: deep jungle.
            new Vector2(-25f, -40f),
            // Clump 5: near mid.
            new Vector2(-10f, -55f)
        };

        // Phase 97 A3 rocks and cliffs (blue half only; red twin = Mirror).
        // Pale stone boulders with blue ice face (blue) / jagged dark rock with rust tint (red).
        public static readonly Vector2[] BlueBoulders =
        {
            new Vector2(-72f, -28f),
            new Vector2(-58f, -42f),
            new Vector2(-45f, -55f),
            new Vector2(-30f, -35f),
            new Vector2(-15f, -60f),
            new Vector2(5f, -48f)
        };

        // Low stepped stone ledges near wood edges.
        public static readonly Vector2[] BlueLedges =
        {
            new Vector2(-68f, -12f),
            new Vector2(-48f, -30f),
            new Vector2(-28f, -50f),
            new Vector2(-8f, -40f)
        };

        // Taller cliff faces along outer jungle boundary.
        public static readonly Vector2[] BlueCliffFaces =
        {
            new Vector2(-92f, -30f),
            new Vector2(-92f, 10f),
            new Vector2(-60f, -92f),
            new Vector2(-30f, -92f)
        };

        // Phase 98 A4 ice and water (blue half only; red twin = Mirror).
        // Ice sheets on blue side of river; mist/glints on red side (mirror).
        public static readonly Vector2[] BlueIceSheets =
        {
            new Vector2(-40f, -5f),
            new Vector2(-20f, -15f),
            new Vector2(-5f, -25f),
            new Vector2(10f, -35f)
        };

        public static readonly Vector2[] BlueCrackLines =
        {
            new Vector2(-38f, -3f),
            new Vector2(-18f, -13f),
            new Vector2(-3f, -23f),
            new Vector2(12f, -33f)
        };

        public static readonly Vector2[] BlueRimPieces =
        {
            new Vector2(-42f, -7f),
            new Vector2(-22f, -17f),
            new Vector2(-7f, -27f),
            new Vector2(8f, -37f)
        };

        public static readonly Vector2[] BlueMistPlanes =
        {
            new Vector2(-40f, -5f),
            new Vector2(-20f, -15f),
            new Vector2(-5f, -25f),
            new Vector2(10f, -35f)
        };

        public static readonly Vector2[] BlueGlints =
        {
            new Vector2(-38f, -3f),
            new Vector2(-18f, -13f),
            new Vector2(-3f, -23f),
            new Vector2(12f, -33f)
        };

        // Phase 99 A5 ember and ash (blue half only; red twin = Mirror).
        // Blue: frost drifts, frozen ground patches, ice glints (blue glow).
        // Red: ash drifts, burnt patches, ember specks (orange glow).
        public static readonly Vector2[] BlueFrostDrifts =
        {
            new Vector2(-50f, -20f),
            new Vector2(-30f, -40f),
            new Vector2(-10f, -50f),
            new Vector2(5f, -45f)
        };

        public static readonly Vector2[] BlueFrozenPatches =
        {
            new Vector2(-45f, -15f),
            new Vector2(-25f, -35f),
            new Vector2(-5f, -48f),
            new Vector2(10f, -40f)
        };

        public static readonly Vector2[] BlueIceGlints =
        {
            new Vector2(-48f, -18f),
            new Vector2(-28f, -38f),
            new Vector2(-8f, -52f),
            new Vector2(8f, -42f)
        };

        public static Vector2 Mirror(Vector2 p) => new Vector2(-p.x, -p.y);

        public static bool IsInShopRange(Vector3 pos)
        {
            Vector3 shop = Ground(BlueShop);
            if (Vector3.Distance(pos, shop) <= ShopRadius) return true;
            Vector3 rshop = Ground(Mirror(BlueShop));
            if (Vector3.Distance(pos, rshop) <= ShopRadius) return true;
            foreach (var t in Traders)
            {
                Vector3 p1 = Ground(t.Point);
                Vector3 p2 = Ground(Mirror(t.Point));
                if (Vector3.Distance(pos, p1) <= ShopRadius) return true;
                if (Vector3.Distance(pos, p2) <= ShopRadius) return true;
            }
            return false;
        }

        public static CampEnemyData GetCampEnemy(CampEnemyKind kind)
        {
            switch (kind)
            {
                case CampEnemyKind.ThunderWolf:
                    return new CampEnemyData { MaxHealth = 900f, BaseDamage = 25f, AttackIntervalSeconds = 1.2f, MoveSpeed = 5f, AttackRange = 2f, Ranged = false, GoldReward = 150, BuffWolf = true, BuffRune = false };
                case CampEnemyKind.RuneStalker:
                    return new CampEnemyData { MaxHealth = 800f, BaseDamage = 30f, AttackIntervalSeconds = 1.5f, MoveSpeed = 0f, AttackRange = 10f, Ranged = true, GoldReward = 150, BuffWolf = false, BuffRune = true };
                case CampEnemyKind.FrostBrute:
                    return new CampEnemyData { MaxHealth = 1400f, BaseDamage = 40f, AttackIntervalSeconds = 1.5f, MoveSpeed = 2.5f, AttackRange = 2f, Ranged = false, GoldReward = 120, BuffWolf = false, BuffRune = false };
                default: // Spiks
                    return new CampEnemyData { MaxHealth = 500f, BaseDamage = 15f, AttackIntervalSeconds = 1f, MoveSpeed = 4f, AttackRange = 2f, Ranged = false, GoldReward = 60, BuffWolf = false, BuffRune = false };
            }
        }

        public static BossData GetBoss(BossKind kind)
        {
            if (kind == BossKind.AncientSpirit)
                return new BossData { MaxHealth = 6000f, BaseDamage = 120f, AttackIntervalSeconds = 2f, AttackRange = 12f, MoveSpeed = 0f, Ranged = true };
            return new BossData { MaxHealth = 6000f, BaseDamage = 90f, AttackIntervalSeconds = 1.2f, AttackRange = 2f, MoveSpeed = 6f, Ranged = false };
        }

        public static CampEnemyKind? CampKindForName(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            string n = name.ToLowerInvariant();
            if (n.Contains("thunder") || n.Contains("wolf")) return CampEnemyKind.ThunderWolf;
            if (n.Contains("rune")) return CampEnemyKind.RuneStalker;
            if (n.Contains("frost") || n.Contains("brute")) return CampEnemyKind.FrostBrute;
            if (n.Contains("spik")) return CampEnemyKind.Spiks;
            if (n.Contains("abandoned")) return null;
            return CampEnemyKind.Spiks;
        }

        public static Vector3 Ground(Vector2 p, float y = 0f) => new Vector3(p.x, y, p.y);
    }
}
