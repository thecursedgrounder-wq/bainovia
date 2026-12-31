using FishNet.Object;
using UnityEngine;
using UnityEngine.AI;
using Bainovia.Combat;
using Bainovia.Abilities;
using Bainovia.Data;

namespace Bainovia.Map
{
    public sealed class MinionWaveSpawner : NetworkBehaviour
    {
        [SerializeField] private TeamId _team;
        [SerializeField] private NetworkObject _minionPrefab;
        [SerializeField] private Vector3 _laneGoal = Vector3.zero;
        [SerializeField] private Vector3[] _laneWaypoints = new Vector3[0];
        [SerializeField] private int _laneIndex = 0;
        [SerializeField] private float _firstWaveDelaySeconds = 10f;
        [SerializeField] private float _waveIntervalSeconds = 30f;
        [SerializeField] private int _meleePerWave = 3;
        [SerializeField] private int _rangedPerWave = 2;
        [SerializeField] private int _siegeEveryWaves = 3;
        [SerializeField] private int _siegeCount = 1;
        [SerializeField] private float _spawnSpacing = 1.6f;

        private Vector3 _laneGoalPosition;
        private bool _hasLaneGoal;
        private uint _nextWaveTick;
        private int _waveIndex;
        private bool _missingWiringLogged;

        public TeamId Team => _team;
        public void SetStressMode()
        {
            _firstWaveDelaySeconds = 1f;
            _waveIntervalSeconds = 10f;
            if (base.TimeManager != null)
                _nextWaveTick = base.TimeManager.Tick + SecondsToTicks(1f);
        }

        public override void OnStartServer()
        {
            base.OnStartServer();
            MatchConfig cfg = MatchConfig.Load();
            if (cfg != null && cfg.TryGetWaveTeam(_team, out WaveTeamData data))
            {
                _firstWaveDelaySeconds = data.FirstWaveDelaySeconds;
                _waveIntervalSeconds = data.WaveIntervalSeconds;
                _meleePerWave = data.MeleePerWave;
                _rangedPerWave = data.RangedPerWave;
                _siegeEveryWaves = data.SiegeEveryWaves;
                _siegeCount = data.SiegeCount;
                _spawnSpacing = data.SpawnSpacing;
                _laneGoalPosition = _laneGoal != Vector3.zero ? _laneGoal : data.LaneGoal;
                _hasLaneGoal = true;
            }
            if (_laneGoal != Vector3.zero) { _laneGoalPosition = _laneGoal; _hasLaneGoal = true; }
            _nextWaveTick = base.TimeManager.Tick + SecondsToTicks(Mathf.Max(0f, _firstWaveDelaySeconds));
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
            if (base.TimeManager.Tick < _nextWaveTick) return;
            _nextWaveTick = base.TimeManager.Tick + SecondsToTicks(Mathf.Max(1f, _waveIntervalSeconds));
            SpawnWave();
        }

        private uint SecondsToTicks(float seconds) => (uint)Mathf.CeilToInt(seconds * 60f);

        [Server]
        public void SpawnWave()
        {
            _waveIndex++;

            if (_minionPrefab == null)
            {
                if (!_missingWiringLogged)
                {
                    _missingWiringLogged = true;
                    Debug.LogWarning($"MinionWaveSpawner '{name}': no minion prefab, wave not spawned.");
                }
                return;
            }

            Vector3 origin = transform.position;
            Vector3 goal = _hasLaneGoal ? _laneGoalPosition : origin + transform.forward * 10f;
            bool siege = _siegeEveryWaves > 0 && _waveIndex % _siegeEveryWaves == 0;
            int total = _meleePerWave + _rangedPerWave + (siege ? Mathf.Max(1, _siegeCount) : 0);

            var kinds = new System.Collections.Generic.List<MinionKind>(total);
            for (int i = 0; i < _meleePerWave; i++) kinds.Add(MinionKind.Melee);
            for (int i = 0; i < _rangedPerWave; i++) kinds.Add(MinionKind.Ranged);
            if (siege)
                for (int i = 0; i < Mathf.Max(1, _siegeCount); i++) kinds.Add(MinionKind.Siege);

            int slot = 0;
            foreach (var kind in kinds)
            {
                MinionSpawnQueue.Enqueue(new MinionSpawnRequest
                {
                    Spawner = this,
                    Kind = kind,
                    Origin = origin,
                    Slot = slot,
                    Total = total,
                    Goal = goal
                });
                slot++;
            }
            MinionSpawnQueue.EnsureProcessing(this);
        }

        private void SpawnMinion(MinionKind kind, Vector3 origin, int slot, int total, Vector3 goal)
        {
            float lateral = (slot - (total - 1) * 0.5f) * _spawnSpacing;
            Vector3 pos = origin + new Vector3(0f, 0.1f, lateral) + transform.forward * (slot * 0.4f);
            NetworkObject nob = base.NetworkManager != null
                ? base.NetworkManager.GetPooledInstantiated(_minionPrefab, pos, transform.rotation, asServer: true)
                : null;
            if (nob == null) nob = Instantiate(_minionPrefab, pos, transform.rotation);
            nob.gameObject.SetActive(true);
            nob.transform.SetPositionAndRotation(pos, transform.rotation);

            base.ServerManager.Spawn(nob);
            var unit = nob.GetComponent<LaneMinionUnit>();
            if (unit != null) unit.ConfigureServer(_team, kind, goal, _laneWaypoints, _laneIndex);
        }

        private struct MinionSpawnRequest
        {
            public MinionWaveSpawner Spawner;
            public MinionKind Kind;
            public Vector3 Origin;
            public int Slot;
            public int Total;
            public Vector3 Goal;
        }

        private static class MinionSpawnQueue
        {
            private static readonly System.Collections.Generic.Queue<MinionSpawnRequest> _q = new System.Collections.Generic.Queue<MinionSpawnRequest>();
            private static bool _processing;
            public static void Enqueue(MinionSpawnRequest r) { _q.Enqueue(r); }
            public static void EnsureProcessing(MinionWaveSpawner host)
            {
                if (_processing) return;
                _processing = true;
                host.StartCoroutine(Process(host));
            }
            private static System.Collections.IEnumerator Process(MinionWaveSpawner host)
            {
                const int perFrame = 2;
                while (true)
                {
                    if (_q.Count == 0)
                    {
                        yield return null;
                        if (_q.Count == 0) break;
                        continue;
                    }
                    int n = 0;
                    while (n < perFrame && _q.Count > 0)
                    {
                        var r = _q.Dequeue();
                        r.Spawner.SpawnMinion(r.Kind, r.Origin, r.Slot, r.Total, r.Goal);
                        n++;
                    }
                    yield return null;
                }
                _processing = false;
            }
        }
    }
}
