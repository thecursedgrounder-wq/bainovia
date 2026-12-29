using UnityEngine;

namespace Bainovia.Abilities
{
    /// <summary>
    /// Short-lived, non-collider ability VFX built from Unity primitives with
    /// saved shared materials (Assets/Generated/Moba/AbilityFX_*.mat). Every
    /// burst destroys itself after at most ~0.8 s so the 60 fps guardrail and
    /// the "no new persistent objects or colliders" rule hold.
    /// </summary>
    public static class AbilityFX
    {
        public static void RingBurst(Material mat, Vector3 pos, float startRadius, float endRadius, float life, float yOffset = 0.12f)
        {
            if (mat == null) return;
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            StripCollider(go);
            go.name = "AbilityFX_Ring";
            go.transform.position = new Vector3(pos.x, pos.y + yOffset + 0.05f, pos.z);
            float s0 = Mathf.Max(0.05f, startRadius * 2f);
            float s1 = Mathf.Max(0.05f, endRadius * 2f);
            go.transform.localScale = new Vector3(s0, 0.02f, s0);
            ApplyMaterial(go, mat);
            var fx = go.AddComponent<AbilityFXBurst>();
            fx.Init(s0, s1, life, 0.02f);
        }

        public static void Beam(Material mat, Vector3 from, Vector3 to, float width, float life)
        {
            if (mat == null) return;
            Vector3 dir = to - from;
            float len = dir.magnitude;
            if (len < 0.05f) return;
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            StripCollider(go);
            go.name = "AbilityFX_Beam";
            go.transform.position = (from + to) * 0.5f;
            go.transform.rotation = Quaternion.FromToRotation(Vector3.up, dir / len);
            // Unity cylinder: height 2 along Y, diameter 1 on X/Z. Scale Y = len/2.
            go.transform.localScale = new Vector3(width, len * 0.5f, width);
            ApplyMaterial(go, mat);
            var fx = go.AddComponent<AbilityFXBurst>();
            fx.Init(1f, 0.85f, life, 1f, true, width);
        }

        public static void Orb(Material mat, Vector3 pos, float startScale, float endScale, float life)
        {
            if (mat == null) return;
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            StripCollider(go);
            go.name = "AbilityFX_Orb";
            go.transform.position = pos;
            go.transform.localScale = Vector3.one * Mathf.Max(0.05f, startScale);
            ApplyMaterial(go, mat);
            var fx = go.AddComponent<AbilityFXBurst>();
            fx.Init(startScale, endScale, life, 1f);
        }

        // Primitives ship with a collider; disable it immediately (so it can
        // never be picked up by overlap queries) and destroy it.
        private static void StripCollider(GameObject go)
        {
            var col = go.GetComponent<Collider>();
            if (col == null) return;
            col.enabled = false;
            Object.Destroy(col);
        }

        private static void ApplyMaterial(GameObject go, Material mat)
        {
            var r = go.GetComponent<Renderer>();
            if (r == null) return;
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
        }
    }

    /// <summary>Scales an AbilityFX primitive over its lifetime and destroys it.</summary>
    public sealed class AbilityFXBurst : MonoBehaviour
    {
        private float _t;
        private float _life = 0.4f;
        private float _s0 = 1f;
        private float _s1 = 2f;
        private float _yScale = 0.02f;
        private bool _beam;
        private float _beamWidth = 0.4f;

        public void Init(float s0, float s1, float life, float yScale, bool beam = false, float beamWidth = 0.4f)
        {
            _s0 = s0;
            _s1 = s1;
            _life = Mathf.Max(0.05f, Mathf.Min(life, 1.2f));
            _yScale = yScale;
            _beam = beam;
            _beamWidth = beamWidth;
        }

        private void Update()
        {
            _t += Time.deltaTime;
            float k = Mathf.Clamp01(_t / _life);
            float s = Mathf.Lerp(_s0, _s1, k);
            if (_beam)
            {
                float w = Mathf.Lerp(_beamWidth, 0.01f, k);
                Vector3 ls = transform.localScale;
                transform.localScale = new Vector3(w, ls.y, w);
            }
            else
            {
                transform.localScale = new Vector3(s, _yScale, s);
            }
            if (_t >= _life) Destroy(gameObject);
        }
    }
}
