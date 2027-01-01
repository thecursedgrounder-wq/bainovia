using UnityEngine;
using Bainovia.Heroes;
using Bainovia.Combat;
using Bainovia.Data;
using Bainovia.Map;

namespace Bainovia.Netcode
{
    public static class MobaFogOfWar
    {
        private const int MaxSources = 1024;
        private static readonly Vector3[] _pos = new Vector3[MaxSources];
        private static readonly float[] _rad = new float[MaxSources];
        private static int _count;
        private static TeamId _team;
        private static int _lastCount;

        public static int LastSightSourceCount => _lastCount;

        public static int RebuildSight(TeamId viewerTeam)
        {
            _count = 0;
            _team = viewerTeam;

            // Heroes.
            foreach (var h in Object.FindObjectsByType<NetworkHeroMotor>(FindObjectsSortMode.None))
            {
                if (h == null || !h.IsAlive || h.Team != viewerTeam) continue;
                Add(h.transform.position, MobaMap.HeroSightRadius);
            }
            // Minions.
            foreach (var m in Object.FindObjectsByType<LaneMinionUnit>(FindObjectsSortMode.None))
            {
                if (m == null || !m.IsAlive || m.Team != viewerTeam) continue;
                Add(m.transform.position, MobaMap.MinionSightRadius);
            }
            // Structures.
            foreach (var t in Object.FindObjectsByType<TowerController>(FindObjectsSortMode.None))
            {
                if (t == null || !t.IsAlive || t.Team != viewerTeam) continue;
                Add(t.transform.position, MobaMap.StructureSightRadius);
            }
            foreach (var i in Object.FindObjectsByType<InhibitorController>(FindObjectsSortMode.None))
            {
                if (i == null || !i.IsAlive || i.Team != viewerTeam) continue;
                Add(i.transform.position, MobaMap.StructureSightRadius);
            }
            foreach (var c in Object.FindObjectsByType<CrystalController>(FindObjectsSortMode.None))
            {
                if (c == null || !c.IsAlive || c.Team != viewerTeam) continue;
                Add(c.transform.position, MobaMap.StructureSightRadius);
            }
            // Wards.
            foreach (var w in Object.FindObjectsByType<WardController>(FindObjectsSortMode.None))
            {
                if (w == null || !w.IsAlive || w.Team != viewerTeam) continue;
                Add(w.transform.position, MobaMap.WardSightRadius);
            }

            _lastCount = _count;
            return _count;
        }

        private static void Add(Vector3 pos, float rad)
        {
            if (_count >= MaxSources) return;
            _pos[_count] = pos;
            _rad[_count] = rad;
            _count++;
        }

        public static bool IsVisible(Vector3 pos)
        {
            for (int i = 0; i < _count; i++)
            {
                float dx = pos.x - _pos[i].x;
                float dz = pos.z - _pos[i].z;
                float r = _rad[i];
                if (dx * dx + dz * dz <= r * r) return true;
            }
            return false;
        }

        // Helper for probe: count sight sources for a team without clobbering? Rebuilds and returns.
        public static int CountSources(TeamId viewerTeam)
        {
            return RebuildSight(viewerTeam);
        }
    }
}