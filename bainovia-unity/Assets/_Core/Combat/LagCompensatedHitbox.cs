using System.Collections.Generic;
using FishNet.Object;
using UnityEngine;

namespace Bainovia.Combat
{
    [RequireComponent(typeof(CapsuleCollider))]
    public sealed class LagCompensatedHitbox : NetworkBehaviour
    {
        private struct Snapshot
        {
            public uint Tick;
            public Vector3 Position;
            public Quaternion Rotation;
        }

        private const int BufferSize = 16; // 266.7ms at 60Hz
        private static readonly List<LagCompensatedHitbox> ActiveHitboxes = new List<LagCompensatedHitbox>(32);

        private readonly Snapshot[] _history = new Snapshot[BufferSize];
        private Vector3 _savedPosition;
        private Quaternion _savedRotation;

        public override void OnStartServer()
        {
            base.OnStartServer();
            ActiveHitboxes.Add(this);
            base.TimeManager.OnTick += RecordSnapshot;
        }

        public override void OnStopServer()
        {
            base.OnStopServer();
            ActiveHitboxes.Remove(this);
            if (base.TimeManager != null)
                base.TimeManager.OnTick -= RecordSnapshot;
        }

        private void RecordSnapshot()
        {
            uint tick = base.TimeManager.Tick;
            int slot = (int)(tick % BufferSize);
            _history[slot] = new Snapshot
            {
                Tick = tick,
                Position = transform.position,
                Rotation = transform.rotation
            };
        }

        public static int OverlapSphereRewound(
            uint targetTick,
            Vector3 origin,
            float radius,
            LayerMask mask,
            Collider[] resultsBuffer)
        {
            for (int i = 0; i < ActiveHitboxes.Count; i++)
                ActiveHitboxes[i].RewindTo(targetTick);

            Physics.SyncTransforms();
            int hitCount = Physics.OverlapSphereNonAlloc(origin, radius, resultsBuffer, mask, QueryTriggerInteraction.Collide);

            for (int i = 0; i < ActiveHitboxes.Count; i++)
                ActiveHitboxes[i].RestoreLive();

            Physics.SyncTransforms();
            return hitCount;
        }

        private void RewindTo(uint targetTick)
        {
            _savedPosition = transform.position;
            _savedRotation = transform.rotation;

            int slot = (int)(targetTick % BufferSize);
            if (_history[slot].Tick == targetTick)
                transform.SetPositionAndRotation(_history[slot].Position, _history[slot].Rotation);
        }

        private void RestoreLive()
        {
            transform.SetPositionAndRotation(_savedPosition, _savedRotation);
        }
    }
}
