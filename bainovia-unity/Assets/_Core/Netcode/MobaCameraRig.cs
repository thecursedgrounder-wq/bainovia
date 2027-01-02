using System;
using System.Collections.Generic;
using UnityEngine;
using Bainovia.Heroes;

namespace Bainovia.Netcode
{
    /// <summary>
    /// League-style follow camera for normal play (Phase 8). Sits on MainCamera
    /// next to BainoviaPostFX and never touches the grade.
    ///   - Disabled entirely when launched with -lanedemo / -maptest so the
    ///     frozen section-6 gate cameras and captures stay byte-for-byte on
    ///     their old path.
    ///   - While any menu / pause / defeat screen is blocking (GameScreensUI)
    ///     it leaves the camera at the scene's overview framing, so the main
    ///     menu background still shows the whole map.
    ///   - During play it follows the local hero at a fixed ~52 degree pitch
    ///     and fixed yaw (0), mouse wheel zooms 26..56 m.
    /// </summary>
    public sealed class MobaCameraRig : MonoBehaviour
    {
        [SerializeField] private float _pitchDegrees = 65f;
        [SerializeField] private float _distance = 26f;
        [SerializeField] private float _minDistance = 20f;
        [SerializeField] private float _maxDistance = 36f;
        [SerializeField] private float _zoomStep = 3f;
        [SerializeField] private float _minHeight = 10f;
        [SerializeField] private float _followSharpness = 8f;
        [SerializeField] private Vector3 _followOffset = new Vector3(0f, 0f, 4f);
        [SerializeField] private float _yawDegrees = 0f;
        [SerializeField] private float _orbitSensitivity = 2f;
        private float _minPitch = 15f;
        private float _maxPitch = 80f;

        private NetworkHeroMotor _target;
        private bool _following;
        private bool _spectator;
        private NetworkHeroMotor _followTarget;
        private string _followName = "";
        public string FollowName => _followName;
        public float CameraDistance => _distance;
        public float MinCameraDistance => _minDistance;
        public float MaxCameraDistance => _maxDistance;
        public Vector3 CameraFocus => _focus;
        public void SetCameraDistance(float d) { _distance = Mathf.Clamp(d, _minDistance, _maxDistance); }
        public void ZoomByWheel(float wheel) { _distance = Mathf.Clamp(_distance - wheel * _zoomStep, _minDistance, _maxDistance); }
        public void ForceSpaceSnap() { if (_target != null) { _focus = _target.transform.position + _followOffset; ApplyPose(_focus, true); } }
        public void PanTo(Vector3 worldPos, bool dragging) { _focus = worldPos; _minimapPanning = dragging; ApplyPose(_focus, true); }
        public void EndMinimapPan() { _minimapPanning = false; }
        private GameObject _highlightRing;
        private readonly List<GameObject> _ringSegments = new List<GameObject>();
        private Vector3 _focus;
        private bool _minimapPanning;
        private float _shakeTimer;
        public void TriggerCombatShake() { _shakeTimer = 0.25f; }
        private float _cullTimer;

        private void Awake()
        {
            KeyBindingRegistry.Register("Move Forward", KeyCode.W);
            KeyBindingRegistry.Register("Move Back", KeyCode.S);
            KeyBindingRegistry.Register("Move Left", KeyCode.A);
            KeyBindingRegistry.Register("Move Right", KeyCode.D);
            KeyBindingRegistry.Register("Attack (left click)", KeyCode.Mouse0);
            KeyBindingRegistry.Register("Camera orbit (right click)", KeyCode.Mouse1);
            KeyBindingRegistry.Register("Pause", KeyCode.Escape);
            KeyBindingRegistry.Register("Dash (hold)", KeyCode.LeftShift);
            KeyBindingRegistry.Register("Camera snap to hero", KeyCode.Space);
            if (HasArg("-lanedemo") || HasArg("-maptest"))
            {
                enabled = false;
                return;
            }
            // The legacy ARPG orbit controller must never fight this rig.
            var legacy = GetComponent<CameraController>();
            if (legacy != null) legacy.enabled = false;
            // Load saved zoom.
            _distance = Mathf.Clamp(PlayerPrefs.GetFloat("bn.camdist", _distance), _minDistance, _maxDistance);
        }

        private NetworkHeroMotor FindTarget()
        {
            NetworkHeroMotor first = null;
            foreach (var h in FindObjectsByType<NetworkHeroMotor>(FindObjectsSortMode.None))
            {
                if (h == null) continue;
                if (h.IsOwner) return h;
                if (first == null) first = h;
            }
            return first;
        }

        private void LateUpdate()
        {
            if (GameScreensUI.IsBlocking)
            {
                _following = false;
                return;
            }
            if (Input.GetKeyDown(KeyCode.F1))
            {
                _spectator = !_spectator;
                if (!_spectator) { _following = false; _followTarget = null; _followName = ""; foreach (var seg in _ringSegments) if (seg != null) seg.SetActive(false); }
            }
            if (_target == null)
            {
                _target = FindTarget();
                if (_target == null) return;
            }

            if (_spectator)
            {
                // Click-to-follow: left click picks the nearest hero under cursor.
                if (Input.GetMouseButtonDown(0))
                {
                    Ray ray = Camera.main != null ? Camera.main.ScreenPointToRay(Input.mousePosition) : default;
                    NetworkHeroMotor nearest = null;
                    float bestDist = 5f;
                    foreach (var h in FindObjectsByType<NetworkHeroMotor>(FindObjectsSortMode.None))
                    {
                        if (h == null) continue;
                        float d = Vector3.Distance(ray.origin, h.transform.position);
                        // Project onto ray.
                        Vector3 toHero = h.transform.position - ray.origin;
                        float t = Vector3.Dot(toHero, ray.direction);
                        if (t < 0f) continue;
                        Vector3 closest = ray.origin + ray.direction * t;
                        float perpDist = Vector3.Distance(closest, h.transform.position);
                        if (perpDist < bestDist) { bestDist = perpDist; nearest = h; }
                    }
                    if (nearest != null)
                    {
                        _followTarget = nearest;
                        _followName = nearest.gameObject.name;
                    }
                }
                // Escape returns to free camera.
                if (Input.GetKeyDown(KeyCode.Escape))
                {
                    _followTarget = null;
                    _followName = "";
                }
                if (_followTarget != null && _followTarget.gameObject.activeInHierarchy)
                {
                    // Create or update highlight ring (a ring of small cubes).
                    if (_ringSegments.Count == 0)
                    {
                        int segCount = 16;
                        float radius = 1.5f;
                        for (int i = 0; i < segCount; i++)
                        {
                            float angle = (float)i / segCount * Mathf.PI * 2f;
                            var seg = GameObject.CreatePrimitive(PrimitiveType.Cube);
                            seg.name = "RingSeg" + i;
                            Destroy(seg.GetComponent<Collider>());
                            var mr = seg.GetComponent<MeshRenderer>();
                            var mat = new Material(Shader.Find("Standard"));
                            mat.color = new Color(1f, 0.85f, 0.2f, 0.8f);
                            mr.material = mat;
                            seg.transform.localScale = new Vector3(0.25f, 0.15f, 0.25f);
                            _ringSegments.Add(seg);
                        }
                    }
                    for (int i = 0; i < _ringSegments.Count; i++)
                    {
                        if (_ringSegments[i] == null) continue;
                        float angle = (float)i / _ringSegments.Count * Mathf.PI * 2f;
                        float radius = 1.5f;
                        Vector3 pos = _followTarget.transform.position + new Vector3(Mathf.Cos(angle) * radius, 0.1f, Mathf.Sin(angle) * radius);
                        _ringSegments[i].transform.position = pos;
                        _ringSegments[i].SetActive(true);
                    }

                    Vector3 followDesired = _followTarget.transform.position;
                    float followK = 1f - Mathf.Exp(-_followSharpness * Time.unscaledDeltaTime);
                    _focus = Vector3.Lerp(_focus, followDesired, followK);
                    ApplyPose(_focus, false);
                    return;
                }
                // Hide ring when not following.
                foreach (var seg in _ringSegments)
                    if (seg != null) seg.SetActive(false);
                float hh = 0f, vv = 0f;
                if (Input.GetKey(KeyCode.W)) vv += 1f;
                if (Input.GetKey(KeyCode.S)) vv -= 1f;
                if (Input.GetKey(KeyCode.A)) hh -= 1f;
                if (Input.GetKey(KeyCode.D)) hh += 1f;
                Vector3 move = new Vector3(hh, 0f, vv) * 20f * Time.unscaledDeltaTime;
                _focus += move;
                ApplyPose(_focus, false);
                return;
            }

            if (_minimapPanning)
            {
                ApplyPose(_focus, true);
                return;
            }

            if (!_following)
            {
                // First frame of play: snap so the camera does not sweep in
                // from the menu overview across the map.
                _following = true;
                _focus = _target.transform.position + _followOffset;
                ApplyPose(_focus, true);
                return;
            }

            // Right-click drag orbits.
            if (Input.GetMouseButton(1))
            {
                _yawDegrees += Input.GetAxis("Mouse X") * _orbitSensitivity;
                _pitchDegrees = Mathf.Clamp(_pitchDegrees - Input.GetAxis("Mouse Y") * _orbitSensitivity, _minPitch, _maxPitch);
            }
            // Space snaps camera to hero and holds it there.
            bool spaceHeld = Input.GetKey(KeyCode.Space);
            if (ShopPanelUI.Instance == null || !ShopPanelUI.Instance.IsOpen)
            {
                float wheel = Input.mouseScrollDelta.y;
                if (Mathf.Abs(wheel) > 0.001f)
                {
                    _distance = Mathf.Clamp(_distance - wheel * _zoomStep, _minDistance, _maxDistance);
                    PlayerPrefs.SetFloat("bn.camdist", _distance);
                    PlayerPrefs.Save();
                }
            }
            if (spaceHeld && _target != null)
            {
                _focus = _target.transform.position + _followOffset;
                ApplyPose(_focus, true);
                // Skip the follow lerp below.
                _cullTimer -= Time.unscaledDeltaTime;
                if (_cullTimer <= 0f)
                {
                    _cullTimer = 0.5f;
                }
                return;
            }

            Vector3 desired = _target.transform.position + _followOffset;
            float k = 1f - Mathf.Exp(-_followSharpness * Time.unscaledDeltaTime);
            _focus = Vector3.Lerp(_focus, desired, k);
            ApplyPose(_focus, false);

            // Camera culling removed: Unity handles frustum culling; manual renderer toggling iterated ~2300 renderers every 0.5s and caused frame spikes.
        }

        private void ApplyPose(Vector3 focus, bool snap)
        {
            Quaternion rot = Quaternion.Euler(_pitchDegrees, _yawDegrees, 0f);
            Vector3 pos = focus - (rot * Vector3.forward) * _distance;
            if (pos.y < _minHeight) pos.y = _minHeight;
            if (_shakeTimer > 0f)
            {
                _shakeTimer -= Time.unscaledDeltaTime;
                Vector3 off = UnityEngine.Random.insideUnitSphere * 0.4f;
                off.y *= 0.5f;
                pos += off;
            }
            transform.SetPositionAndRotation(pos, rot);
        }

        private static bool HasArg(string arg)
        {
            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length; i++)
            {
                if (string.Equals(args[i], arg, StringComparison.OrdinalIgnoreCase)) return true;
            }
            return false;
        }
    }
}
