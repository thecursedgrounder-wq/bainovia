using System;
using UnityEngine;
using Bainovia.Abilities;
using Bainovia.Combat;
using Bainovia.Map;

namespace Bainovia.Data
{
    [Serializable]
    public struct MinionKindData
    {
        public MinionKind Kind;
        public float MaxHealth;
        public float BaseDamage;
        public float AttackRange;
        public float AttackIntervalSeconds;
        public float MoveSpeed;
    }

    [Serializable]
    public struct TowerData
    {
        public TeamId Team;
        public Vector3 Position;
        public float MaxHealth;
        public float BaseDamage;
        public float DamageToMinion;
        public float DamageToHero;
        public float ScanRadius;
        public float AttackIntervalSeconds;
    }

    [Serializable]
    public struct WaveTeamData
    {
        public TeamId Team;
        public Vector3 SpawnPosition;
        public Vector3 LaneGoal;
        public int MeleePerWave;
        public int RangedPerWave;
        public int SiegeEveryWaves;
        public int SiegeCount;
        public float FirstWaveDelaySeconds;
        public float WaveIntervalSeconds;
        public float SpawnSpacing;
    }

    /// <summary>
    /// Single data place for the lane, wave, minion, tower and hero numbers.
    /// The scene builder creates and fills the asset; gameplay reads it at runtime.
    /// </summary>
    [CreateAssetMenu(fileName = "MatchConfig", menuName = "Bainovia/Match Config")]
    public sealed class MatchConfig : ScriptableObject
    {
        public const string AssetPath = "Assets/Resources/MatchConfig.asset";
        public const string ResourceName = "MatchConfig";

        [Header("Hero")]
        public TeamId HeroTeam = TeamId.NorthStormborn;
        public float HeroMaxHealth = 600f;
        public Vector3 HeroSpawnPosition = new Vector3(-28f, 0f, 0f);
        public float HeroSpawnYaw = 90f;

        [Header("Phase 8 hero kit")]
        public float HeroMaxMana = 300f;
        public float HeroManaRegen = 6f;
        public float HeroArcanePower = 50f;
        // D/F summoner spells. Flash is always one of them in v1; F defaults
        // to Cinder Brand and can be switched here (Rimebind / Wardspark / Mender's Pulse).
        public SummonerSpellId[] SummonerSpells = new SummonerSpellId[] { SummonerSpellId.Flash, SummonerSpellId.CinderBrand };

        [Header("Lane")]
        public MinionKindData[] MinionKinds = new MinionKindData[0];
        public WaveTeamData[] WaveTeams = new WaveTeamData[0];
        public TowerData[] Towers = new TowerData[0];

        public static MatchConfig Load() => Resources.Load<MatchConfig>(ResourceName);

        public MinionKindData GetMinionKind(MinionKind kind)
        {
            for (int i = 0; i < MinionKinds.Length; i++)
            {
                if (MinionKinds[i].Kind == kind) return MinionKinds[i];
            }
            return default;
        }

        public bool TryGetWaveTeam(TeamId team, out WaveTeamData data)
        {
            for (int i = 0; i < WaveTeams.Length; i++)
            {
                if (WaveTeams[i].Team == team)
                {
                    data = WaveTeams[i];
                    return true;
                }
            }
            data = default;
            return false;
        }
    }
}
