using System.Collections;
using UnityEngine;
using Bainovia.Combat;
using Bainovia.Data;

namespace Bainovia.Heroes
{
    public static class CombatVisuals
    {
        public static bool DamageNumbersEnabled = true;

        public static void SpawnDamageNumber(Vector3 worldPos, float amount, Color color)
        {
            if (!DamageNumbersEnabled) return;
            var go = new GameObject("DmgNum");
            go.transform.position = worldPos + new Vector3(0f, 1.5f, 0f);
            var tm = go.AddComponent<TextMesh>();
            tm.text = Mathf.Abs(amount).ToString("0");
            tm.color = color;
            tm.fontSize = 24;
            tm.characterSize = 0.15f;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            go.AddComponent<DamageNumberAnim>();
        }
    }

    public class DamageNumberAnim : MonoBehaviour
    {
        private float _t;
        private Vector3 _start;
        private TextMesh _tm;
        private Color _base;
        void Start() { _start = transform.position; _tm = GetComponent<TextMesh>(); if (_tm != null) _base = _tm.color; }
        void Update()
        {
            _t += Time.deltaTime;
            transform.position = _start + new Vector3(0f, _t * 2f, 0f);
            if (_tm != null)
            {
                var c = _base; c.a = Mathf.Clamp01(1f - _t / 1f); _tm.color = c;
            }
            if (_t >= 1f) Destroy(gameObject);
        }
    }
}