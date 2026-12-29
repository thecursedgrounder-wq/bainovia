using System.Collections;
using UnityEngine;
using Bainovia.Abilities;
using Bainovia.Combat;
using Bainovia.Data;
using Bainovia.Map;
using Bainovia.UI;
using Bainovia.Core;

namespace Bainovia.Map
{
    /// <summary>
    /// Inhibitor structure. Non-networked, runs on host.
    /// Can only be damaged once the guard turret in its lane is dead.
    /// When it dies, the lane's minion spawn stops and it respawns after 3 min.
    /// </summary>
    public sealed class InhibitorController : MonoBehaviour, IDamageable
    {
        [SerializeField] private TeamId _team = TeamId.NorthStormborn;
        [SerializeField] private int _laneIndex = 0;

        private float _maxHp = MobaMap.InhibitorHealth;
        private float _hp;
        private bool _dead;
        private float _respawnAt;
        private TowerController _guardTurret;
        private Collider _collider;
        private Renderer[] _renderers;
        private MinionWaveSpawner[] _laneSpawners;

        public uint NetworkObjectId => 0u;
        public TeamId Team => _team;
        public bool IsAlive => !_dead && _hp > 0f;
        public float CurrentHealth => _hp;
        public float MaxHealth => _maxHp;
        public float HealthNormalized => _maxHp > 0f ? Mathf.Clamp01(_hp / _maxHp) : 0f;
        public int LaneIndex => _laneIndex;
        public bool IsDark => _dead;
        public float RespawnAt => _respawnAt;

        public void Init(TeamId team, int laneIndex)
        {
            _team = team;
            _laneIndex = laneIndex;
            _maxHp = MobaMap.InhibitorHealth;
            _hp = _maxHp;
        }

        private void Awake()
        {
            if (_hp <= 0f) { _hp = _maxHp; }
            _collider = GetComponent<Collider>();
            if (_collider != null) { _collider.enabled = true; _collider.isTrigger = true; } // always passable, scannable
            _renderers = GetComponentsInChildren<Renderer>(true);
        }

        private void Start()
        {
            // Find guard turret: nearest LANE tower on same team.
            // Nexus towers (very close to the base, ~12 units from inhibitor)
            // are excluded so the inhibitor becomes damageable when its lane
            // tower falls, not when the nexus (last tower) falls.
            TowerController best = null; float bestD = float.MaxValue;
            foreach (var t in FindObjectsByType<TowerController>(FindObjectsSortMode.None))
            {
                if (t == null || t.Team != _team) continue;
                float d = Vector3.Distance(t.transform.position, transform.position);
                if (d < 15f) continue; // skip nexus towers (too close to base)
                if (d < bestD) { best = t; bestD = d; }
            }
            _guardTurret = best;
        }

        public void ApplyServerDamage(in DamagePacket packet, StatContainer attackerStats)
        {
            if (_dead) return;

            if (_guardTurret == null)
            {
                TowerController best = null; float bestD = float.MaxValue;
                foreach (var t in FindObjectsByType<TowerController>(FindObjectsSortMode.None))
                {
                    if (t == null || t.Team != _team) continue;
                    float d = Vector3.Distance(t.transform.position, transform.position);
                    if (d < 15f) continue; // skip nexus towers (too close to base)
                    if (d < bestD) { best = t; bestD = d; }
                }
                _guardTurret = best;
            }
            // Keep guard: inhibitor can only be damaged if the guard turret is dead.
            if (_guardTurret != null && _guardTurret.IsAlive)
            {
                return;
            }

            _hp = Mathf.Max(0f, _hp - packet.RawAmount);
            if (_hp <= 0f) Die();
        }

        private void Die()
        {
            _dead = true;
            _hp = 0f;
            if (_collider != null) _collider.enabled = false;
            foreach (var r in _renderers) if (r != null) r.enabled = false;
            var hb = GetComponent<InhibitorHealthBar>();
            if (hb != null) hb.enabled = false;
            var canvas = transform.Find("InhibitorHealthCanvas");
            if (canvas != null) canvas.gameObject.SetActive(false);
            // Stop lane minion spawn for this lane.
            StopLaneSpawn(true);
            Debug.Log($"INHIBITOR DARK: {_team} inhibitor (lane {_laneIndex}) destroyed; lane spawn stopped.");
            AudioManager.Play("inhibitor_break");
            if (MobaMatchState.Instance != null) MobaMatchState.Instance.OnInhibitorDown(_team, _laneIndex);
            _respawnAt = Time.time + 180f;
        }

        private void Update()
        {
            if (_dead)
            {
                if (Time.time >= _respawnAt) Respawn();
                return;
            }
        }

        private void Respawn()
        {
            _dead = false;
            _hp = _maxHp;
            if (_collider != null) _collider.enabled = true;
            foreach (var r in _renderers) if (r != null) r.enabled = true;
            var hb = GetComponent<InhibitorHealthBar>();
            if (hb != null) hb.enabled = true;
            var canvas = transform.Find("InhibitorHealthCanvas");
            if (canvas != null) canvas.gameObject.SetActive(true);
            StopLaneSpawn(false);
            Debug.Log($"INHIBITOR RESPAWN: {_team} inhibitor (lane {_laneIndex}) restored.");
        }

        private void StopLaneSpawn(bool stop)
        {
            // Find the spawner for this lane at call time (spawners are spawned at runtime).
            Vector2[] gates = (_team == TeamId.NorthStormborn) ? new[] { new Vector2(-90f, -55f), new Vector2(-55f, -55f), new Vector2(-55f, -90f) } : new[] { new Vector2(90f, 55f), new Vector2(55f, 55f), new Vector2(55f, 90f) };
            Vector3 gate = MobaMap.Ground(gates[Mathf.Clamp(_laneIndex, 0, 2)]);
            MinionWaveSpawner target = null; float bestD = float.MaxValue;
            foreach (var sp in FindObjectsByType<MinionWaveSpawner>(FindObjectsSortMode.None))
            {
                if (sp == null || sp.Team != _team) continue;
                float d = Vector3.Distance(sp.transform.position, gate);
                if (d < bestD) { target = sp; bestD = d; }
            }
            if (target != null) target.enabled = !stop;
        }
    }
}
