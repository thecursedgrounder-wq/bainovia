using System;
using UnityEngine;
using UnityEngine.EventSystems;
using Bainovia.Abilities;
using Bainovia.Map;

namespace Bainovia.Heroes
{
    /// <summary>
    /// Owner-only keyboard/mouse input for the Phase 8 kit:
    ///   Q / W / E / R  -> rune abilities (AbilitySlot.SkillQ / SkillW / SkillE / UltimateR)
    ///   D / F          -> summoner spells (AbilitySlot.SpellD / SpellF)
    /// The cursor is projected onto the ground plane at the hero's feet height
    /// (single-target spells first try to hit an enemy hero / monster collider
    /// under the cursor so clicking the body picks that unit). Input is ignored
    /// while a game screen is open, the shop is open, the Tab menu is open or a
    /// text field is focused. This script never moves the hero and only sends a
    /// request; AbilityCaster validates and applies everything on the server.
    /// </summary>
    [RequireComponent(typeof(NetworkHeroMotor), typeof(AbilityCaster))]
    public sealed class HeroAbilityInput : MonoBehaviour
    {
        private NetworkHeroMotor _motor;
        private AbilityCaster _caster;
        private Camera _cam;

        private void Awake()
        {
            _motor = GetComponent<NetworkHeroMotor>();
            _caster = GetComponent<AbilityCaster>();
            KeyBindingRegistry.Register("Q - Storm Lance", KeyCode.Q);
            KeyBindingRegistry.Register("E - Frost Bloom", KeyCode.E);
            KeyBindingRegistry.Register("R - Wind Surge", KeyCode.R);
            KeyBindingRegistry.Register("F - Spirit Verdict", KeyCode.F);
            KeyBindingRegistry.Register("1 - Flash", KeyCode.Alpha1);
            KeyBindingRegistry.Register("2 - Cinder Brand", KeyCode.Alpha2);
            KeyBindingRegistry.Register("Recall (channel 8s)", KeyCode.B);
        }

        private void Update()
        {
            if (_motor == null || _caster == null) return;
            // v1 is a local FishNet server with no client connection (owner
            // unset): IsController is true for the locally played hero and for
            // remote-style owned heroes when a client exists.
            if (!_caster.IsController) return;
            if (GameScreensUI.IsBlocking) return;
            if (GameMenuUI.IsOpen) return;
            if (ShopPanelUI.Instance != null && ShopPanelUI.Instance.IsOpen) return;
            if (TextFieldFocused()) return;
            if (!_motor.IsAlive) return;

            Camera cam = _cam != null ? _cam : (_cam = Camera.main);
            if (cam == null) return;

            // B starts a recall (League-style).
            if (Input.GetKeyDown(KeyCode.B)) _motor.StartRecall();

            TrySlot(KeyCode.Q, AbilitySlot.SkillQ, false, cam);
            TrySlot(KeyCode.E, AbilitySlot.SkillW, false, cam);
            TrySlot(KeyCode.R, AbilitySlot.SkillE, false, cam);
            TrySlot(KeyCode.F, AbilitySlot.UltimateR, false, cam);
            // Summoner spells: cursor-picked single target if one is under the cursor.
            TrySlot(KeyCode.Alpha1, AbilitySlot.SpellD, true, cam);
            TrySlot(KeyCode.Alpha2, AbilitySlot.SpellF, true, cam);
        }

        private void TrySlot(KeyCode key, AbilitySlot slot, bool bodyPick, Camera cam)
        {
            if (!Input.GetKeyDown(key)) return;
            // Casting a spell cancels an active recall.
            if (_motor.IsRecalling) _motor.CancelRecall();
            bool picked = false;
            Vector3 pickedPos = Vector3.zero;
            Vector3 aim = bodyPick ? ResolveAimWithBody(cam, out picked, out pickedPos) : ResolveGroundAim(cam);
            if (bodyPick && picked) aim = pickedPos;
            // v1 plays on the in-process FishNet server with no client
            // connection, so the local hero's cast goes straight to the
            // server-authoritative entry point; remote clients use the RPC.
            if (_caster.IsServerInitialized) _caster.ServerTryCast(slot, aim, 0u);
            else _caster.ServerRequestCast(slot, aim, 0u);
        }

        private Vector3 ResolveGroundAim(Camera cam)
        {
            Ray ray = cam.ScreenPointToRay(Input.mousePosition);
            Plane ground = new Plane(Vector3.up, new Vector3(0f, transform.position.y, 0f));
            if (ground.Raycast(ray, out float enter))
                return ray.GetPoint(enter);
            return transform.position + transform.forward * 4f;
        }

        /// <summary>
        /// Single-target aim: if the cursor ray hits the collider of an enemy
        /// hero or jungle monster / boss, use that unit's position. Otherwise
        /// fall back to the ground-plane point (the server then picks the
        /// nearest legal target to it within a forgiving radius).
        /// </summary>
        private Vector3 ResolveAimWithBody(Camera cam, out bool picked, out Vector3 pickedPos)
        {
            picked = false;
            pickedPos = Vector3.zero;
            Ray ray = cam.ScreenPointToRay(Input.mousePosition);
            if (Physics.Raycast(ray, out RaycastHit hit, 300f, ~0, QueryTriggerInteraction.Ignore))
            {
                NetworkHeroMotor h = hit.collider.GetComponentInParent<NetworkHeroMotor>();
                if (h != null && h != _motor && h.Team != _motor.Team)
                {
                    picked = true;
                    pickedPos = h.transform.position;
                    return pickedPos;
                }
                CampEnemy c = hit.collider.GetComponentInParent<CampEnemy>();
                if (c != null)
                {
                    picked = true;
                    pickedPos = c.transform.position;
                    return pickedPos;
                }
                BossEnemy b = hit.collider.GetComponentInParent<BossEnemy>();
                if (b != null)
                {
                    picked = true;
                    pickedPos = b.transform.position;
                    return pickedPos;
                }
            }
            return ResolveGroundAim(cam);
        }

        private static bool TextFieldFocused()
        {
            EventSystem es = EventSystem.current;
            if (es == null || es.currentSelectedGameObject == null) return false;
            Component[] comps = es.currentSelectedGameObject.GetComponents<Component>();
            for (int i = 0; i < comps.Length; i++)
            {
                if (comps[i] == null) continue;
                string name = comps[i].GetType().Name;
                if (name.IndexOf("InputField", StringComparison.Ordinal) >= 0) return true;
            }
            return false;
        }
    }
}
