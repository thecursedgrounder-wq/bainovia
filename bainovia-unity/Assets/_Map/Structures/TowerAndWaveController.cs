using System.Collections.Generic;
using FishNet.Object;
using UnityEngine;
using UnityEngine.AI;
using Bainovia.Combat;
using Bainovia.Abilities;
using Bainovia.Data;
using Bainovia.UI;
using Bainovia.Core;

namespace Bainovia.Map
{
    public sealed class TowerController : NetworkBehaviour, IDamageable
    {
        [SerializeField] private TeamId _team;
        [SerializeField] private float _scanRadius = 11.5f;
        [SerializeField] private float _baseDamage = 60f;
        [SerializeField] private float _damageToMinion = 60f;
        [SerializeField] private float _damageToHero = 90f;
        [SerializeField] private float _attackIntervalSeconds = 1f;
        [SerializeField] private LayerMask _unitMask;

        private float _currentHealth = 2500f;
        private bool _isDead;
        private uint _nextScanTick;
        private uint _nextShotTick;
        private IDamageable _currentTarget;
        private readonly Collider[] _scanBuffer = new Collider[32];

        public uint NetworkObjectId => (uint)base.ObjectId;
        public TeamId Team => _team;
        public bool IsAlive => _currentHealth > 0f;
        public float CurrentHealth => _currentHealth;
        public float MaxHealth => 2500f;

        public override void OnStartServer()
        {
            base.OnStartServer();
            MatchConfig cfg = MatchConfig.Load();
            if (cfg != null)
            {
                for (int i = 0; i < cfg.Towers.Length; i++)
                {
                    if (cfg.Towers[i].Team != _team) continue;
                    // Match by nearest position to this tower.
                    if (Vector3.SqrMagnitude(cfg.Towers[i].Position - transform.position) > 4f) continue;
                    _currentHealth = cfg.Towers[i].MaxHealth;
                    _baseDamage = cfg.Towers[i].DamageToMinion > 0f ? cfg.Towers[i].DamageToMinion : cfg.Towers[i].BaseDamage;
                    _damageToMinion = cfg.Towers[i].DamageToMinion > 0f ? cfg.Towers[i].DamageToMinion : _baseDamage;
                    _damageToHero = cfg.Towers[i].DamageToHero > 0f ? cfg.Towers[i].DamageToHero : _baseDamage;
                    _scanRadius = cfg.Towers[i].ScanRadius;
                    _attackIntervalSeconds = cfg.Towers[i].AttackIntervalSeconds;
                    break;
                }
            }
            base.TimeManager.OnTick += ServerTick;
        }

        public override void OnStopServer()
        {
            base.OnStopServer();
            if (base.TimeManager != null)
                base.TimeManager.OnTick -= ServerTick;
        }

        private void ServerTick()
        {
            if (_isDead || !IsAlive) return;
            uint now = base.TimeManager.Tick;

            if (now >= _nextScanTick)
            {
                _nextScanTick = now + 10; // Scan every 166.7ms
                AcquireStrictPriorityTarget(now);
            }

            if (_currentTarget != null && _currentTarget.IsAlive && now >= _nextShotTick)
            {
                _nextShotTick = now + (uint)Mathf.RoundToInt(_attackIntervalSeconds * 60f);
                FireTowerBolt();
            }
        }

        private void AcquireStrictPriorityTarget(uint now)
        {
            int count = Physics.OverlapSphereNonAlloc(transform.position, _scanRadius, _scanBuffer, _unitMask);
            IDamageable bestTarget = null;
            int bestPriority = int.MaxValue;
            float bestDistSqr = float.MaxValue;

            for (int i = 0; i < count; i++)
            {
                if (!_scanBuffer[i].TryGetComponent<IDamageable>(out var candidate)) continue;
                if (!candidate.IsAlive || candidate.Team == _team || candidate.Team == TeamId.Neutral) continue;

                int priority = ClassifyTargetPriority(candidate, now);
                float distSqr = (_scanBuffer[i].transform.position - transform.position).sqrMagnitude;

                if (priority < bestPriority || (priority == bestPriority && distSqr < bestDistSqr))
                {
                    bestPriority = priority;
                    bestDistSqr = distSqr;
                    bestTarget = candidate;
                }
            }

            _currentTarget = bestTarget;
        }

        private int ClassifyTargetPriority(IDamageable candidate, uint now)
        {
            if (candidate is LaneMinionUnit)
                return 2; // Minions first.
            if (candidate is Heroes.NetworkHeroMotor)
                return 5; // Hero after minions.
            return 4;
        }

        private void FireTowerBolt()
        {
            bool isHero = _currentTarget is Heroes.NetworkHeroMotor;
            float dmg = isHero ? _damageToHero : _damageToMinion;

            DamagePacket packet = new DamagePacket
            {
                AttackerObjectId = NetworkObjectId,
                TargetObjectId = _currentTarget.NetworkObjectId,
                RawAmount = dmg,
                Type = DamageType.Physical,
                PercentPenetration = 0f
            };
            _currentTarget.ApplyServerDamage(packet, null);

            // Shot visual: a small sphere travelling from the turret top to the target.
            Vector3 from = transform.position + Vector3.up * 4f;
            Vector3 to = _currentTarget is Component c ? c.transform.position + Vector3.up * 1f : transform.position;
            StartCoroutine(ShotVisual(from, to));
            AudioManager.Play("tower_shot");
        }

        [Server]
        public void ApplyServerDamage(in DamagePacket packet, StatContainer attackerStats)
        {
            if (_isDead) return;
            _currentHealth = Mathf.Max(0f, _currentHealth - packet.RawAmount);
            if (_currentHealth <= 0f)
            {
                _isDead = true;
                _currentTarget = null;
                // Track tower falls in match state.
                if (MobaMatchState.Instance != null)
                {
                    if (_team == TeamId.NorthStormborn) MobaMatchState.Instance.BlueTowersFallen++;
                    else MobaMatchState.Instance.RedTowersFallen++;
                    string t = _team == TeamId.NorthStormborn ? "Blue" : "Red";
                    MobaMatchState.Instance.CurrentAnnounce = t + " tower fell!";
                    MobaMatchState.Instance.AnnounceTimer = 4f;
                }
                AudioManager.Play("tower_fall");
                // Bot chat on tower fall.
                try
                {
                    string team = _team == TeamId.NorthStormborn ? "Blue" : "Red";
                    Bainovia.UI.MobaHUDController.SendBotChat(team + " team", team + " tower fell!",
                        _team == TeamId.NorthStormborn ? new Color(0.4f, 0.8f, 1f, 1f) : new Color(1f, 0.4f, 0.3f, 1f));
                }
                catch { }
                // Turn dark grey and stay as rubble.
                Material grey = new Material(Shader.Find("Standard"));
                grey.color = new Color(0.18f, 0.18f, 0.20f, 1f);
                foreach (Renderer r in GetComponentsInChildren<Renderer>())
                    r.material = grey;
                Collider col = GetComponent<Collider>();
                if (col != null) col.enabled = false;
            }
        }

        private System.Collections.IEnumerator ShotVisual(Vector3 from, Vector3 to)
        {
            var sphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Object.DestroyImmediate(sphere.GetComponent<Collider>());
            sphere.transform.position = from;
            sphere.transform.localScale = Vector3.one * 0.6f;
            var rend = sphere.GetComponent<Renderer>();
            if (rend != null) rend.material = new Material(Shader.Find("Standard")) { color = Color.yellow };
            float dur = 0.15f;
            float t = 0f;
            while (t < dur)
            {
                t += Time.deltaTime;
                sphere.transform.position = Vector3.Lerp(from, to, t / dur);
                yield return null;
            }
            Object.Destroy(sphere);
        }
    }
}
