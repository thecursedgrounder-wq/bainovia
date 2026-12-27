using UnityEngine;

namespace Bainovia.Map
{
    /// <summary>
    /// Phase 6 camp/pit reward FX spawner. Templates + saved material assets live
    /// in the scene ("RewardFXPool"), built by BainoviaSceneBuilder, so the player
    /// build never depends on runtime-created materials or shaders.
    /// </summary>
    public sealed class RewardFXLibrary : MonoBehaviour
    {
        public static RewardFXLibrary Instance { get; private set; }

        [SerializeField] private GameObject _goldSparkleTemplate;
        [SerializeField] private GameObject _buffRingTemplate;
        [SerializeField] private GameObject _wolfPackTemplate;

        /// <summary>Inactive Thunder Wolf model used by the Alpha Wolf boss reward pack.</summary>
        public GameObject WolfPackTemplate => _wolfPackTemplate;

        public static readonly Color WolfBuffColor = new Color(1.0f, 0.62f, 0.22f, 1f);
        public static readonly Color RuneBuffColor = new Color(0.72f, 0.50f, 1.0f, 1f);
        public static readonly Color TeamBuffColor = new Color(1.0f, 0.80f, 0.36f, 1f);
        public static readonly Color BossBurstColor = new Color(0.20f, 0.62f, 1.0f, 1f);
        public static readonly Color WolfBurstColor = new Color(1.0f, 0.56f, 0.20f, 1f);

        public void Configure(GameObject goldSparkleTemplate, GameObject buffRingTemplate, GameObject wolfPackTemplate = null)
        {
            _goldSparkleTemplate = goldSparkleTemplate;
            _buffRingTemplate = buffRingTemplate;
            _wolfPackTemplate = wolfPackTemplate;
        }

        private void Awake()
        {
            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        /// <summary>Gold sparkle burst at a world position (camp/boss death).</summary>
        public static void SpawnGold(Vector3 worldPos, int bursts = 1)
        {
            var lib = Instance;
            if (lib == null || lib._goldSparkleTemplate == null) return;
            for (int i = 0; i < Mathf.Max(1, bursts); i++)
            {
                var go = Instantiate(lib._goldSparkleTemplate, worldPos, Quaternion.identity);
                go.SetActive(true);
                var ps = go.GetComponent<ParticleSystem>();
                if (ps != null) ps.Play();
                Destroy(go, 3.5f);
            }
        }

        /// <summary>Expanding ground ring burst at a world position.</summary>
        public static void SpawnBurstRing(Vector3 worldPos, Color color, float endScale = 6.0f, float lifetime = 0.9f)
        {
            var lib = Instance;
            if (lib == null || lib._buffRingTemplate == null) return;
            var go = Instantiate(lib._buffRingTemplate);
            go.transform.position = worldPos + Vector3.up * 0.28f;
            go.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            var fx = go.GetComponent<BuffRingFX>();
            if (fx != null) fx.Setup(color, lifetime, 1.4f, Mathf.Max(1.4f, endScale), false);
            go.SetActive(true);
        }

        /// <summary>Persistent buff ring under a hero for the duration of a buff.</summary>
        public static void SpawnBuffRing(Transform follow, Color color, float lifetime, float scale = 6.4f)
        {
            var lib = Instance;
            if (lib == null || lib._buffRingTemplate == null || follow == null) return;
            var go = Instantiate(lib._buffRingTemplate, follow, false);
            go.transform.localPosition = new Vector3(0f, 0.27f, 0f);
            go.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            var fx = go.GetComponent<BuffRingFX>();
            if (fx != null) fx.Setup(color, lifetime, Mathf.Max(1.2f, scale), scale, true);
            go.SetActive(true);
        }
    }
}
