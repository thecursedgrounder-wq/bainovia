using UnityEngine;
using Bainovia.Combat;

public static class PingState
{
    public static Vector3 Target;
    public static TeamId Team;
    public static float TimeSet;
    public static bool Active => Time.time - TimeSet < 5f;
}