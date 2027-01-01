using UnityEngine;
using Bainovia.Heroes;

namespace Bainovia.Combat
{
    public sealed class WardController : MonoBehaviour
    {
        public TeamId Team;
        public bool IsAlive = true;
        public float Lifetime = 90f;
        private float _spawnTime;

        private void Awake() { _spawnTime = Time.time; }

        private void Update()
        {
            if (Time.time - _spawnTime >= Lifetime) { IsAlive = false; Destroy(gameObject); }
        }
    }
}