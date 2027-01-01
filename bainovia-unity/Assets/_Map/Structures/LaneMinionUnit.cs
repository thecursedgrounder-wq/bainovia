using FishNet.Object;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.UI;
using Bainovia.Combat;
using Bainovia.Abilities;
using Bainovia.Data;
using Bainovia.Heroes;

namespace Bainovia.Map
{
    public enum MinionKind : byte { Melee = 0, Ranged = 1, Siege = 2 }

    [RequireComponent(typeof(NavMeshAgent))]
    public sealed class LaneMinionUnit : NetworkBehaviour, IDamageable
    {
        public static bool MapTestWalkOnly;
        private static int _aliveMinionCount;
        public static int AliveMinionCount => _aliveMinionCount;
        private static LaneMinionUnit[] _cachedAllies;
        private static float _allyCacheTime;
        private static InhibitorController[] _cachedInhibitors;
        private static float _inhCacheTime;
        private static TowerController[] _cachedTowers;
        private static float _towerCacheTime;
        private static MatchConfig _cachedMatchConfig;
        private static bool _matchConfigLoaded;
        [SerializeField] private TeamId _team;
        [SerializeField] private MinionKind _kind;
        [SerializeField] private float _maxHealth = 450f;
        [SerializeField] private float _baseDamage = 24f;
        [SerializeField] private float _attackRange = 1.8f;
        [SerializeField] private float _attackIntervalSeconds = 1.0f;
        [SerializeField] private float _aggroRadius = 8f;
        [SerializeField] private float _leashRadius = 12f;
        [SerializeField] private LayerMask _enemyMask = ~0;
        [SerializeField] private GameObject[] _kindModels = new GameObject[0];

        private float _hp;
        private NavMeshAgent _agent;
        private Canvas _healthCanvas;
        private RectTransform _healthFill;
        private Camera _healthCamera;
        private Vector3 _laneGoal;
        private Vector3[] _waypoints = new Vector3[0];
        private int _wpIndex;
        private int _laneIndex;
        private float _walkSpeed;
        private float _cornerReachedAt = -1f;
        private float _goalReachedAt = -1f;
        private float _maxLaneDeviation;
        private static readonly System.Collections.Generic.HashSet<string> _loggedLanes = new System.Collections.Generic.HashSet<string>();
        private IDamageable _target;
        private Transform _targetTransform;
        private uint _nextScanTick;
        private uint _nextAttackTick;
        private readonly Collider[] _scanBuffer = new Collider[24];

        public uint NetworkObjectId => (uint)base.ObjectId;
        public TeamId Team => _team;
        public MinionKind Kind => _kind;
        public bool IsAlive => _hp > 0f;
        public float CurrentHealth => _hp;
        public float MaxHealth => _maxHealth;
        public float HealthNormalized => _maxHealth > 0f ? Mathf.Clamp01(_hp / _maxHealth) : 0f;

        private void Awake()
        {
            _agent = GetComponent<NavMeshAgent>();
            _agent.updateRotation = false;
            _agent.updatePosition = false;
            _hp = _maxHealth;
            SetKindModel(-1);
            BuildHealthBar();
        }

        private void BuildHealthBar()
        {
            float top = 1.8f;

            var canvasGo = new GameObject("MinionHealthCanvas", typeof(Canvas), typeof(CanvasScaler));
            _healthCanvas = canvasGo.GetComponent<Canvas>();
            _healthCanvas.renderMode = RenderMode.WorldSpace;
            var rect = canvasGo.GetComponent<RectTransform>();
            rect.SetParent(transform, false);
            rect.sizeDelta = new Vector2(0.95f * 100f, 0.12f * 100f);
            rect.localScale = Vector3.one * 0.01f;
            rect.localPosition = new Vector3(0f, top + 0.45f, 0f);

            var bg = new GameObject("Bg", typeof(RectTransform), typeof(Image));
            var bgRect = (RectTransform)bg.transform;
            bgRect.SetParent(rect, false);
            bgRect.anchorMin = Vector2.zero;
            bgRect.anchorMax = Vector2.one;
            bgRect.offsetMin = Vector2.zero;
            bgRect.offsetMax = Vector2.zero;
            bg.GetComponent<Image>().color = new Color(0.04f, 0.05f, 0.08f, 0.88f);

            var fill = new GameObject("Fill", typeof(RectTransform), typeof(Image));
            _healthFill = (RectTransform)fill.transform;
            _healthFill.SetParent(rect, false);
            _healthFill.anchorMin = new Vector2(0.04f, 0.2f);
            _healthFill.anchorMax = new Vector2(0.96f, 0.8f);
            _healthFill.offsetMin = Vector2.zero;
            _healthFill.offsetMax = Vector2.zero;
            var fillImg = fill.GetComponent<Image>();
            if (_team == TeamId.NorthStormborn) fillImg.color = new Color(0.35f, 0.65f, 1f, 1f);
            else if (_team == TeamId.SouthSpikslia) fillImg.color = new Color(0.95f, 0.20f, 0.22f, 1f);
            else fillImg.color = new Color(0.30f, 0.80f, 0.45f, 1f);
        }

        private void LateUpdate()
        {
            if (_healthCanvas == null) return;
            if (_healthCamera == null) _healthCamera = Camera.main;
            if (_healthCamera != null)
            {
                _healthCanvas.transform.rotation = _healthCamera.transform.rotation;
                // Scale so on-screen width stays ~40 px.
                float dist = Vector3.Distance(_healthCamera.transform.position, _healthCanvas.transform.position);
                dist = Mathf.Max(1f, dist);
                float halfFov = _healthCamera.fieldOfView * 0.5f * Mathf.Deg2Rad;
                float pxPerMetre = (_healthCamera.pixelHeight * 0.5f) / (dist * Mathf.Tan(halfFov));
                var mrt = _healthCanvas.GetComponent<RectTransform>();
                float scale = 40f / Mathf.Max(1f, pxPerMetre * mrt.sizeDelta.x);
                scale = Mathf.Clamp(scale, 0.003f, 0.03f);
                _healthCanvas.transform.localScale = Vector3.one * scale;
            }
            if (_healthFill != null)
            {
                float hp = HealthNormalized;
                _healthFill.anchorMax = new Vector2(Mathf.Lerp(0.04f, 0.96f, hp), 0.8f);
            }
        }

        private void SetKindModel(int kindIndex)
        {
            for (int i = 0; i < _kindModels.Length; i++)
            {
                if (_kindModels[i] != null) _kindModels[i].SetActive(i == kindIndex);
            }
        }

        [Server]
        public void ConfigureServer(TeamId team, MinionKind kind, Vector3 laneGoal, Vector3[] waypoints, int laneIndex)
        {
            _team = team;
            _kind = kind;
            _laneGoal = laneGoal;
            _waypoints = waypoints != null && waypoints.Length > 0 ? waypoints : new[] { laneGoal };
            _laneIndex = laneIndex;
            _wpIndex = 0;
            _target = null;
            _targetTransform = null;
            _nextScanTick = 0;
            _nextAttackTick = 0;
            _cornerReachedAt = -1f;
            _goalReachedAt = -1f;
            _maxLaneDeviation = 0f;
            if (_agent != null) { _agent.isStopped = true; _agent.ResetPath(); _agent.updatePosition = false; }
            // Start at the first waypoint if we are already there.
            if (_waypoints.Length > 0 && Vector3.Distance(transform.position, _waypoints[0]) < 1f) _wpIndex = 1;

            if (!_matchConfigLoaded) { _cachedMatchConfig = MatchConfig.Load(); _matchConfigLoaded = true; }
            MatchConfig cfg = _cachedMatchConfig;
            MinionKindData data = cfg != null ? cfg.GetMinionKind(kind) : default;
            if (data.MaxHealth > 0f)
            {
                _maxHealth = data.MaxHealth;
                _baseDamage = data.BaseDamage;
                _attackRange = data.AttackRange;
                _attackIntervalSeconds = data.AttackIntervalSeconds;
                if (_agent != null && data.MoveSpeed > 0f) { _agent.speed = data.MoveSpeed; _walkSpeed = data.MoveSpeed; }
            if (_walkSpeed <= 0f)             _walkSpeed = 3.5f;
            }
            if (_agent != null) _agent.stoppingDistance = Mathf.Min(0.6f, _attackRange * 0.5f);
            _hp = _maxHealth;
            SetKindModel((int)kind);
        }

        public override void OnStartServer()
        {
            base.OnStartServer();
            System.Threading.Interlocked.Increment(ref _aliveMinionCount);
            if (base.TimeManager != null) base.TimeManager.OnTick += ServerTick;
        }

        public override void OnStopServer()
        {
            base.OnStopServer();
            if (_hp > 0f) System.Threading.Interlocked.Decrement(ref _aliveMinionCount);
            if (base.TimeManager != null)
                base.TimeManager.OnTick -= ServerTick;
        }

        private void ServerTick()
        {
            if (!IsAlive) return;
            uint now = base.TimeManager.Tick;

            // Keep the current target until it dies, disappears or leaves the leash.
            // Without this, the minion would flip targets on every scan.
            // If a tower is within aggro range, drop the current target so the
            // minion re-scans and picks the tower (highest priority).
            if (_target != null && _target is not TowerController)
            {
                var cachedTowers = _cachedTowers;
                if (cachedTowers == null || Time.time - _towerCacheTime > 0.5f)
                {
                    cachedTowers = FindObjectsByType<TowerController>(FindObjectsSortMode.None);
                    _cachedTowers = cachedTowers;
                    _towerCacheTime = Time.time;
                }
                foreach (var tw in cachedTowers)
                {
                    if (tw == null || !tw.IsAlive || tw.Team == _team) continue;
                    if (PlanarDistanceSqr(tw.transform.position) <= _aggroRadius * _aggroRadius)
                    {
                        _target = null;
                        _targetTransform = null;
                        break;
                    }
                }
            }
            if (_target != null && (!_target.IsAlive || _targetTransform == null || PlanarDistanceSqr(_targetTransform.position) > _leashRadius * _leashRadius))
            {
                _target = null;
                _targetTransform = null;
            }

            if (MapTestWalkOnly)
            {
                _target = null;
                _targetTransform = null;
                WalkWaypoints();
                return;
            }

            if (_target == null)
            {
                if (now < _nextScanTick)
                {
                    WalkWaypoints();
                    return;
                }
                _nextScanTick = now + 10; // 166.7ms scan at 60Hz
                AcquireTarget();
                if (_target == null)
                {
                    WalkWaypoints();
                    return;
                }
            }

            Vector3 targetPos = _targetTransform.position;
            if (PlanarDistanceSqr(targetPos) <= _attackRange * _attackRange)
            {
                MoveAgent(null);
                FaceTowards(targetPos);
                if (now >= _nextAttackTick)
                {
                    _nextAttackTick = now + (uint)Mathf.Max(1, Mathf.RoundToInt(_attackIntervalSeconds * 60f));
                    FireMinionAttack();
                }
            }
            else
            {
                MoveAgent(targetPos);
                FaceTowards(targetPos);
            }
        }

        private float PlanarDistanceSqr(Vector3 worldPoint)
        {
            Vector3 delta = worldPoint - transform.position;
            delta.y = 0f;
            return delta.sqrMagnitude;
        }

        private void AcquireTarget()
        {
            int count = Physics.OverlapSphereNonAlloc(transform.position, _aggroRadius, _scanBuffer, _enemyMask);
            IDamageable best = null;
            Transform bestTransform = null;
            int bestScore = int.MaxValue;
            float bestDistSqr = float.MaxValue;

            // Check if allied wave is nearby (minions stay behind their wave).
            bool alliedWaveNearby = false;
            var cachedAllies = _cachedAllies;
            if (cachedAllies == null || Time.time - _allyCacheTime > 0.5f)
            {
                cachedAllies = FindObjectsByType<LaneMinionUnit>(FindObjectsSortMode.None);
                _cachedAllies = cachedAllies;
                _allyCacheTime = Time.time;
            }
            foreach (var ally in cachedAllies)
            {
                if (ally == this || !ally.IsAlive || ally.Team != _team) continue;
                if ((ally.transform.position - transform.position).sqrMagnitude <= _aggroRadius * _aggroRadius)
                {
                    alliedWaveNearby = true;
                    break;
                }
            }

            for (int i = 0; i < count; i++)
            {
                Collider col = _scanBuffer[i];
                if (col == null) continue;
                if (!col.TryGetComponent<IDamageable>(out var candidate)) continue;
                if (!candidate.IsAlive || candidate.Team == _team || candidate.Team == TeamId.Neutral) continue;
                // Skip dead towers (still in scene as rubble).
                if (candidate is TowerController t && !t.IsAlive) continue;
                // When the allied wave is pushing, skip enemy minions so minions
                // walk past them to towers/inhibitors/crystal.
                if (alliedWaveNearby && candidate is LaneMinionUnit) continue;

                float d2 = (col.transform.position - transform.position).sqrMagnitude;
                int score;
                if (candidate is CrystalController cc)
                {
                    int total = 0; int dark = 0;
                    var cachedInhs = _cachedInhibitors;
                    if (cachedInhs == null || Time.time - _inhCacheTime > 0.5f)
                    {
                        cachedInhs = FindObjectsByType<InhibitorController>(FindObjectsSortMode.None);
                        _cachedInhibitors = cachedInhs;
                        _inhCacheTime = Time.time;
                    }
                    foreach (var inh in cachedInhs)
                    {
                        if (inh.Team != cc.Team) continue;
                        total++;
                        if (inh.IsDark) dark++;
                    }
                    if (total >= 3 && dark >= 3) score = 0;
                    else score = 3;
                }
                else if (candidate is TowerController || candidate is InhibitorController) score = alliedWaveNearby ? 0 : 3;
                else if (candidate is LaneMinionUnit && d2 <= _attackRange * _attackRange) score = 1;
                else if (candidate is LaneMinionUnit) score = 2;
                else score = 3;
                float distSqr = (col.transform.position - transform.position).sqrMagnitude;
                if (score < bestScore || (score == bestScore && distSqr < bestDistSqr))
                {
                    best = candidate;
                    bestTransform = col.transform;
                    bestScore = score;
                    bestDistSqr = distSqr;
                }
            }

            _target = best;
            _targetTransform = bestTransform;

        }

        private void FaceTowards(Vector3 worldPoint)
        {
            Vector3 dir = worldPoint - transform.position;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.0001f) return;
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), 12f * (float)base.TimeManager.TickDelta);
        }

        private void WalkWaypoints()
        {
            if (_agent != null) { _agent.updatePosition = false; if (_agent.hasPath) _agent.ResetPath(); _agent.isStopped = true; }

            if (_waypoints == null || _waypoints.Length == 0) { MoveAgent(_laneGoal); FaceTowards(_laneGoal); return; }
            if (_wpIndex >= _waypoints.Length) _wpIndex = _waypoints.Length - 1;
            Vector3 target = _waypoints[_wpIndex];
            // Track deviation from lane centre line (polyline through waypoints).
            float dev = DistanceToLanePolyline(transform.position);
            if (dev > _maxLaneDeviation) _maxLaneDeviation = dev;

            Vector3 flat = target - transform.position;
            flat.y = 0f;
            float dist = flat.magnitude;
            if (dist < 1.0f)
            {
                // Reached this waypoint.
                if (_wpIndex == 1 && _cornerReachedAt < 0f) _cornerReachedAt = Time.time;
                _wpIndex++;
                if (_wpIndex >= _waypoints.Length)
                {
                    _wpIndex = _waypoints.Length - 1;
                    if (_goalReachedAt < 0f)
                    {
                        _goalReachedAt = Time.time;
                        LogLaneArrival();
                    }
                    return;
                }
                target = _waypoints[_wpIndex];
                flat = target - transform.position;
                flat.y = 0f;
                dist = flat.magnitude;
            }

            // Move straight along the lane line (no NavMesh shortcut).
            if (dist > 0.01f)
            {
                Vector3 dir = flat / dist;
                float step = _walkSpeed * (float)base.TimeManager.TickDelta * Time.timeScale;
                if (step > dist) step = dist;
                Vector3 np = transform.position + dir * step;
                np.y = transform.position.y;
                transform.position = np;
            }
            FaceTowards(target);
        }

        private float DistanceToLanePolyline(Vector3 p)
        {
            if (_waypoints == null || _waypoints.Length < 2) return 0f;
            float best = float.MaxValue;
            for (int i = 0; i < _waypoints.Length - 1; i++)
            {
                Vector3 a = _waypoints[i]; a.y = p.y;
                Vector3 b = _waypoints[i + 1]; b.y = p.y;
                Vector3 ab = b - a;
                float t = Vector3.Dot(p - a, ab) / Mathf.Max(0.0001f, ab.sqrMagnitude);
                t = Mathf.Clamp01(t);
                Vector3 closest = a + ab * t;
                float d = Vector3.Distance(p, closest);
                if (d < best) best = d;
            }
            return best == float.MaxValue ? 0f : best;
        }

        private void LogLaneArrival()
        {
            string key = _team.ToString() + "_" + _laneIndex;
            if (_loggedLanes.Contains(key)) return;
            _loggedLanes.Add(key);
            string cornerTime = _cornerReachedAt >= 0f ? _cornerReachedAt.ToString("F1") : "n/a";
        }

        private void MoveAgent(Vector3? destination)
        {
            if (_agent == null) return;
            if (!_agent.enabled) _agent.enabled = true;
            if (!_agent.isOnNavMesh) return;
            if (destination.HasValue)
            {
                _agent.updatePosition = true;
                if (_agent.isStopped) _agent.isStopped = false;
                _agent.SetDestination(destination.Value);
            }
            else if (!_agent.isStopped)
            {
                _agent.isStopped = true;
                _agent.ResetPath();
            }
        }

        private void FireMinionAttack()
        {
            DamagePacket packet = new DamagePacket
            {
                AttackerObjectId = NetworkObjectId,
                TargetObjectId = _target.NetworkObjectId,
                RawAmount = _baseDamage,
                Type = _kind == MinionKind.Ranged ? DamageType.Arcane : DamageType.Physical,
                TriggersTowerAggro = false
            };
            _target.ApplyServerDamage(packet, null);
        }

        // Minions and structures take raw damage. Heroes apply CombatMath in NetworkHeroMotor.
        [Server]
        public void ApplyServerDamage(in DamagePacket packet, StatContainer attackerStats)
        {
            if (!IsAlive) return;
            _hp = Mathf.Max(0f, _hp - packet.RawAmount);
            if (_hp <= 0f)
            {
                // Credit CS and gold to the killing hero.
                if (packet.AttackerObjectId != 0)
                {
                    foreach (var h in NetworkHeroMotor.AllHeroes)
                    {
                        if (h == null || h.NetworkObjectId != packet.AttackerObjectId) continue;
                        h.AddCS();
                        h.AddXP(20);
                        int gold = _kind == MinionKind.Melee ? MobaMap.MinionGoldMelee
                                 : _kind == MinionKind.Ranged ? MobaMap.MinionGoldRanged
                                 : MobaMap.MinionGoldSiege;
                        h.AddGold(gold);
                        break;
                    }
                }
                System.Threading.Interlocked.Decrement(ref _aliveMinionCount);
                AudioManager.Play("enemy_death");
                if (base.IsSpawned) base.Despawn();
                else Destroy(gameObject);
            }
        }
    }
}
