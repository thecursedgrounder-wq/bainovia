using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using Bainovia.Combat;
using Bainovia.Heroes;
using Bainovia.Map;

namespace Bainovia.Abilities
{
    /// <summary>
    /// Summoner spells (D/F slots). League-inspired: Flash is mandatory on every
    /// hero in v1; the second spell is an original Bainovia design. Fixed
    /// cooldowns, zero energy, never mutated by runes (see megaplan section 10.3).
    /// This file owns the static definition table plus the server-side
    /// validation/targeting helpers; AbilityCaster owns the per-cast orchestration
    /// (cooldown bookkeeping, scheduled burn/heal ticks, FX and logs).
    /// </summary>
    public enum SummonerSpellId : byte
    {
        None = 0,
        Flash = 1,
        CinderBrand = 2,
        Rimebind = 3,
        Wardspark = 4,
        MendersPulse = 5
    }

    public sealed class SummonerSpellDef
    {
        public SummonerSpellId Id;
        public string Name;
        public string Description;
        public float CooldownSeconds;
        public float RangeMeters;
        public float RadiusMeters;
        public float SlowPercent;
        public float SlowSeconds;
        public float DamageAmpDelta;      // negative = target deals less damage (attacker DamageAmp stat)
        public float AmpSeconds;
        public float DamageTakenAmp;      // positive = target takes more damage (applied as -DamageReduction)
        public float DamageTakenSeconds;
        public float DamageAmount;        // direct true damage OR burn damage per tick
        public float BurnSeconds;
        public float BurnTickSeconds;
        public float HealReductionPercent;
        public float KillRefundSeconds;
        public float HealPercent;
        public float HastePercent;
        public float HasteSeconds;
        public float HealDurationSeconds;
    }

    public static class SummonerSpells
    {
        public const int SlotD = 0;
        public const int SlotF = 1;

        // Flash tuning (megaplan 10.3).
        public const float FlashMaxDistance = 6.5f;
        public const float FlashSnapDistance = 1.2f;
        public const float FlashMapBound = 97f;
        // Shared lockout between any two rune abilities / summoner spells.
        public const float GlobalCastLockoutSeconds = 0.35f;
        // Forgiving pick radius for cursor-targeted single-target spells: the
        // aim point is the cursor ground/body hit; the nearest legal target to
        // it inside this radius is chosen.
        public const float SingleTargetPickRadius = 2.6f;

        public static readonly SummonerSpellDef Flash = new SummonerSpellDef
        {
            Id = SummonerSpellId.Flash,
            Name = "Flash",
            Description = "Blink up to 6.5 m toward the cursor. Only lands on walkable ground; blocked casts cost nothing.",
            CooldownSeconds = 90f,
            RangeMeters = FlashMaxDistance,
        };

        public static readonly SummonerSpellDef CinderBrand = new SummonerSpellDef
        {
            Id = SummonerSpellId.CinderBrand,
            Name = "Cinder Brand",
            Description = "Brand an enemy hero or jungle monster within 6.5 m: 40 True damage/s for 3 s and 40% healing reduction. Kills refund 30 s of cooldown.",
            CooldownSeconds = 75f,
            RangeMeters = 6.5f,
            DamageAmount = 40f,
            BurnSeconds = 3f,
            BurnTickSeconds = 1f,
            HealReductionPercent = 0.40f,
            KillRefundSeconds = 30f,
        };

        public static readonly SummonerSpellDef Rimebind = new SummonerSpellDef
        {
            Id = SummonerSpellId.Rimebind,
            Name = "Rimebind",
            Description = "Bind an enemy hero within 6.5 m: 35% slow and -30% damage dealt for 2.5 s.",
            CooldownSeconds = 100f,
            RangeMeters = 6.5f,
            SlowPercent = 0.35f,
            SlowSeconds = 2.5f,
            DamageAmpDelta = -0.30f,
            AmpSeconds = 2.5f,
        };

        public static readonly SummonerSpellDef Wardspark = new SummonerSpellDef
        {
            Id = SummonerSpellId.Wardspark,
            Name = "Wardspark",
            Description = "Strike a jungle monster within 7 m for 350 True damage. If it kills: heal 10% max HP and gain 15 gold.",
            CooldownSeconds = 60f,
            RangeMeters = 7f,
            DamageAmount = 350f,
            HealPercent = 0.10f,
        };

        public static readonly SummonerSpellDef MendersPulse = new SummonerSpellDef
        {
            Id = SummonerSpellId.MendersPulse,
            Name = "Mender's Pulse",
            Description = "Heal yourself and allied heroes within 6 m for 18% max HP over 2 s and grant 25% Move Speed for 1.6 s.",
            CooldownSeconds = 90f,
            RangeMeters = 6f,
            RadiusMeters = 6f,
            HealPercent = 0.18f,
            HealDurationSeconds = 2f,
            HastePercent = 0.25f,
            HasteSeconds = 1.6f,
        };

        public static readonly SummonerSpellDef[] All =
        {
            Flash, CinderBrand, Rimebind, Wardspark, MendersPulse
        };

        public static SummonerSpellDef Get(SummonerSpellId id)
        {
            for (int i = 0; i < All.Length; i++)
                if (All[i].Id == id) return All[i];
            return null;
        }

        /// <summary>
        /// Server-side Flash destination validation (megaplan 10.3 / 10.4):
        /// clamp the aim to 6.5 m, clamp to map bounds (|x|,|z| &lt;= 97), snap
        /// to the NavMesh within 1.2 m and require an unblocked straight
        /// NavMesh.Raycast from the caster. Any failure returns false with a
        /// reason so the caller can log FLASH BLOCKED and keep the cooldown ready.
        /// </summary>
        public static bool ValidateFlashDestination(NetworkHeroMotor motor, Vector3 aimPoint, out Vector3 destination, out string reason)
        {
            destination = default;
            reason = null;
            if (motor == null) { reason = "NoCaster"; return false; }

            Vector3 origin = motor.transform.position;
            if (!NavMesh.SamplePosition(origin, out NavMeshHit selfHit, 1.0f, NavMesh.AllAreas))
            {
                reason = "NoWalkableGround";
                return false;
            }
            Vector3 navOrigin = selfHit.position;

            Vector3 flat = aimPoint - origin;
            flat.y = 0f;
            float aimDist = flat.magnitude;
            Vector3 dir = aimDist > 0.05f ? flat / aimDist : motor.transform.forward;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.0001f) dir = Vector3.forward;
            dir.Normalize();

            float hop = Mathf.Min(aimDist, FlashMaxDistance);
            Vector3 raw = origin + dir * hop;
            raw.y = origin.y;

            // Map bounds clamp (|x|, |z| <= 97).
            Vector3 clamped = new Vector3(
                Mathf.Clamp(raw.x, -FlashMapBound, FlashMapBound),
                origin.y,
                Mathf.Clamp(raw.z, -FlashMapBound, FlashMapBound));

            // A bounds clamp can only shorten the hop, but keep it <= 6.5 m.
            Vector3 cflat = clamped - origin;
            cflat.y = 0f;
            if (cflat.magnitude > FlashMaxDistance)
            {
                cflat = cflat.normalized * FlashMaxDistance;
                clamped = new Vector3(origin.x + cflat.x, origin.y, origin.z + cflat.z);
            }

            if (!NavMesh.SamplePosition(clamped, out NavMeshHit navHit, FlashSnapDistance, NavMesh.AllAreas))
            {
                reason = "NoWalkableGround";
                return false;
            }

            Vector3 snapFlat = navHit.position - navOrigin;
            snapFlat.y = 0f;
            if (snapFlat.magnitude > FlashMaxDistance + 0.05f)
            {
                reason = "NoWalkableGround";
                return false;
            }
            if (snapFlat.magnitude < 0.05f)
            {
                reason = "NoWalkableGround";
                return false;
            }

            // Straight line must stay on the NavMesh (no walls, gaps or tower
            // holes crossed). Blocked => rejected, no cooldown, no movement.
            if (NavMesh.Raycast(navOrigin, navHit.position, out NavMeshHit _, NavMesh.AllAreas))
            {
                reason = "RayBlocked";
                return false;
            }

            destination = navHit.position;
            return true;
        }

        /// <summary>Nearest legal single target to the cursor aim point, within range of the caster.</summary>
        public static bool FindSingleTarget(NetworkHeroMotor motor, Vector3 aimPoint, bool allowHeroes, bool allowMonsters, float range, out IDamageable target)
        {
            target = null;
            if (motor == null) return false;
            Vector3 origin = motor.transform.position;
            Vector3 aimFlat = new Vector3(aimPoint.x, 0f, aimPoint.z);
            float best = SingleTargetPickRadius * SingleTargetPickRadius;
            float rangeSq = range * range;

            if (allowHeroes)
            {
                foreach (var h in Object.FindObjectsByType<NetworkHeroMotor>(FindObjectsSortMode.None))
                {
                    if (h == null || h == motor || !h.IsAlive || h.Team == motor.Team) continue;
                    Vector3 p = h.transform.position;
                    if (PlanarSqr(origin, p) > rangeSq) continue;
                    float d = PlanarSqr(aimFlat, new Vector3(p.x, 0f, p.z));
                    if (d < best) { best = d; target = h; }
                }
            }

            if (allowMonsters)
            {
                foreach (var c in Object.FindObjectsByType<CampEnemy>(FindObjectsSortMode.None))
                {
                    if (c == null || !c.IsAlive) continue;
                    Vector3 p = c.transform.position;
                    if (PlanarSqr(origin, p) > rangeSq) continue;
                    float d = PlanarSqr(aimFlat, new Vector3(p.x, 0f, p.z));
                    if (d < best) { best = d; target = c; }
                }
                foreach (var b in Object.FindObjectsByType<BossEnemy>(FindObjectsSortMode.None))
                {
                    if (b == null || !b.IsAlive) continue;
                    Vector3 p = b.transform.position;
                    if (PlanarSqr(origin, p) > rangeSq) continue;
                    float d = PlanarSqr(aimFlat, new Vector3(p.x, 0f, p.z));
                    if (d < best) { best = d; target = b; }
                }
            }

            return target != null;
        }

        /// <summary>Living allied heroes (caster included) within radius on the ground plane.</summary>
        public static void CollectAlliesInRadius(NetworkHeroMotor motor, float radius, List<NetworkHeroMotor> allies)
        {
            allies.Clear();
            if (motor == null) return;
            Vector3 origin = motor.transform.position;
            float r2 = radius * radius;
            foreach (var h in Object.FindObjectsByType<NetworkHeroMotor>(FindObjectsSortMode.None))
            {
                if (h == null || !h.IsAlive || h.Team != motor.Team) continue;
                if (PlanarSqr(origin, h.transform.position) <= r2) allies.Add(h);
            }
        }

        public static string SummonerCastLogName(SummonerSpellId id)
        {
            // Stable, space-free token used by the QA log gate (e.g. "CinderBrand").
            switch (id)
            {
                case SummonerSpellId.Flash: return "Flash";
                case SummonerSpellId.CinderBrand: return "CinderBrand";
                case SummonerSpellId.Rimebind: return "Rimebind";
                case SummonerSpellId.Wardspark: return "Wardspark";
                case SummonerSpellId.MendersPulse: return "MendersPulse";
                default: return "None";
            }
        }

        private static float PlanarSqr(Vector3 a, Vector3 b)
        {
            float dx = a.x - b.x;
            float dz = a.z - b.z;
            return dx * dx + dz * dz;
        }
    }

    /// <summary>
    /// Stat modifier source ids owned by the Phase 8 kit. Re-applying the same
    /// source refreshes the modifier instead of stacking it.
    /// </summary>
    public static class KitSourceIds
    {
        public const int FrostSlow = 7201;              // Frost Bloom: MoveSpeed -0.35, 1.5 s
        public const int SpiritVerdictMark = 7202;      // Spirit Verdict: DamageReduction -0.12 (= takes +12% dmg), 3 s
        public const int RimebindDamageAmp = 7203;      // Rimebind: DamageAmp -0.30 on the victim, 2.5 s
        public const int RimebindSlow = 7204;           // Rimebind: MoveSpeed -0.35, 2.5 s
        public const int WindSurgeHaste = 7205;         // Wind Surge: MoveSpeed +0.35, 2.5 s
        public const int MendersHaste = 7206;           // Mender's Pulse: MoveSpeed +0.25, 1.6 s
        public const int WindSurgeChargedSlow = 7207;   // Wind Surge charged hit: MoveSpeed -0.15, 1.0 s
        public const int SpiritVerdictSlow = 7208;      // Spirit Verdict: MoveSpeed -0.30, 1.2 s
        public const int CinderBrandHealReduction = 7209; // Cinder Brand: HealingReduction 0.40, 3 s

        /// <summary>All slow sources. A new slow only lands when it is at least as strong as the current one (strongest wins; same source refreshes).</summary>
        public static readonly int[] AllSlowSources = { FrostSlow, RimebindSlow, WindSurgeChargedSlow, SpiritVerdictSlow };

        public static readonly int[] AllKitSources =
        {
            FrostSlow, SpiritVerdictMark, RimebindDamageAmp, RimebindSlow, WindSurgeHaste,
            MendersHaste, WindSurgeChargedSlow, SpiritVerdictSlow, CinderBrandHealReduction
        };
    }
}
