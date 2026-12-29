using System.Collections;
using UnityEngine;
using Bainovia.Abilities;
using Bainovia.Combat;
using Bainovia.Data;
using Bainovia.UI;
using Bainovia.Core;
using Bainovia.Netcode;

namespace Bainovia.Map
{
    /// <summary>
    /// Crystal (nexus). Non-networked, runs on host.
    /// Can only be damaged once all 3 inhibitors on its team are dark.
    /// When it dies, the match ends.
    /// </summary>
    public sealed class CrystalController : MonoBehaviour, IDamageable
    {
        [SerializeField] private TeamId _team = TeamId.NorthStormborn;

        private float _maxHp = MobaMap.CrystalHealth;
        private float _hp;
        private bool _dead;
        private Collider _collider;
        private Renderer[] _renderers;

        public uint NetworkObjectId => 0u;
        public TeamId Team => _team;
        public bool IsAlive => !_dead && _hp > 0f;
        public float CurrentHealth => _hp;
        public float MaxHealth => _maxHp;
        public float HealthNormalized => _maxHp > 0f ? Mathf.Clamp01(_hp / _maxHp) : 0f;

        public void Init(TeamId team)
        {
            _team = team;
            _maxHp = MobaMap.CrystalHealth;
            _hp = _maxHp;
        }

        private void Awake()
        {
            if (_hp <= 0f) _hp = _maxHp;
            _collider = GetComponent<Collider>();
            _renderers = GetComponentsInChildren<Renderer>(true);
            if (_collider != null && !_collider.enabled)
            {
                Debug.Log($"CRYSTAL COLLIDER OFF AT START: {_team} crystal collider was disabled, re-enabling");
                _collider.enabled = true;
            }
        }

        public void ApplyServerDamage(in DamagePacket packet, StatContainer attackerStats)
        {
            if (_dead) return;

            // Guard: crystal can only be damaged once all 3 inhibitors on this team are dark.
            if (!AllInhibitorsDark())
            {
                int total = 0; int dark = 0;
                foreach (var inh in FindObjectsByType<InhibitorController>(FindObjectsSortMode.None))
                {
                    if (inh.Team != _team) continue;
                    total++;
                    if (inh.IsDark) dark++;
                }
                Debug.Log($"CRYSTAL HIT BLOCKED: {_team} crystal damage refused, inhibitors still alive ({total - dark} of {total} alive)");
                return;
            }

            _hp = Mathf.Max(0f, _hp - packet.RawAmount);
            Debug.Log($"CRYSTAL HIT: {_team} crystal took {packet.RawAmount} damage, hp now {_hp:F0}/{_maxHp:F0}");
            if (_hp <= 0f) Die();
        }

        private bool AllInhibitorsDark()
        {
            int total = 0; int dark = 0;
            var allInh = FindObjectsByType<InhibitorController>(FindObjectsSortMode.None);
            foreach (var inh in allInh)
            {
                if (inh == null) continue;
                if (inh.Team != _team) continue;
                total++;
                if (inh.IsDark) dark++;
            }
            return total >= 3 && dark >= 3;
        }

        private void Die()
        {
            _dead = true;
            _hp = 0f;
            if (_collider != null) _collider.enabled = false;
            foreach (var r in _renderers) if (r != null) r.enabled = false;
            var hb = GetComponent<CrystalHealthBar>();
            if (hb != null) hb.gameObject.SetActive(false);
            string winner = (_team == TeamId.NorthStormborn) ? "Red" : "Blue";
            Debug.Log($"MATCH OVER: {_team} crystal destroyed");
            AudioManager.Play("crystal_break");
            AudioManager.StopAmbience();
            var cam = FindAnyObjectByType<MobaCameraRig>();
            if (cam != null) cam.TriggerCombatShake();
            HitStop.Pause(0.08f);
            if (MobaMatchState.Instance != null) MobaMatchState.Instance.OnCrystalDestroyed(_team);
            // Freeze match.
            foreach (var sp in FindObjectsByType<MinionWaveSpawner>(FindObjectsSortMode.None))
                if (sp != null) sp.enabled = false;
            foreach (var t in FindObjectsByType<TowerController>(FindObjectsSortMode.None))
                if (t != null) t.enabled = false;
            Time.timeScale = 0f;
            // Show banner (reuse existing game over screen).
            GameScreensUI.NotifyMatchOver(winner);
        }
    }
}
