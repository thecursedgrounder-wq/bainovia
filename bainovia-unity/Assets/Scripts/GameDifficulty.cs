using UnityEngine;

public static class GameDifficulty
{
    public enum Level { Easy = 0, Normal = 1, Hard = 2 }

    public static Level Current
    {
        get => (Level)Mathf.Clamp(PlayerPrefs.GetInt("bn.difficulty", 1), 0, 2);
        set { PlayerPrefs.SetInt("bn.difficulty", (int)value); PlayerPrefs.Save(); }
    }

    // Decision interval in ticks (lower = faster).
    public static uint DecisionInterval(Level l) => l == Level.Easy ? 10u : (l == Level.Hard ? 3u : 5u);
    // Chase range in units.
    public static float ChaseRange(Level l) => l == Level.Easy ? 12f : (l == Level.Hard ? 24f : 18f);
    // Retreat health threshold.
    public static float RetreatThreshold(Level l) => l == Level.Easy ? 0.30f : (l == Level.Hard ? 0.20f : 0.25f);
    // Ability usage: Easy only Q, Normal Q+W, Hard all.
    public static bool UseW(Level l) => l != Level.Easy;
    public static bool UseE(Level l) => l == Level.Hard;
    public static bool UseR(Level l) => l == Level.Hard;
    // Defense radius: how close an enemy must be to an own tower to trigger defense.
    public static float DefenseRadius(Level l) => l == Level.Easy ? 10f : (l == Level.Hard ? 18f : 14f);
    // Minimum allies (excluding self) needed before pushing an inhibitor/crystal.
    public static int GroupPushMinAllies(Level l) => l == Level.Easy ? 1 : 2;
    // HP threshold at which a retreating bot returns to lane.
    public static float RetreatHealThreshold(Level l) => l == Level.Easy ? 0.6f : (l == Level.Hard ? 0.8f : 0.75f);
    // Max range at which the ultimate may be cast on an enemy hero.
    public static float UltCastRange(Level l) => l == Level.Hard ? 10f : 8f;
}