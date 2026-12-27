using System.Collections;
using System.IO;
using System.Reflection;
using UnityEngine;
using Bainovia.Combat;
using Bainovia.Data;
using Bainovia.Heroes;

namespace Bainovia.Map
{
    /// <summary>
    /// Phase 6 verification probe: only active when the player is launched with
    /// "-phase6demo [-p6out &lt;dir&gt;]". It stages the hero at each jungle camp and
    /// pit boss, lets them fight, kills the target to show the reward FX, and
    /// writes 1920x1080 frames with ScreenCapture. Inert in normal play and in
    /// the -lanedemo gate captures.
    /// </summary>
    public sealed class Phase6DemoProbe : MonoBehaviour
    {
        private string _outDir;
        private NetworkHeroMotor _hero;
        private Camera _cam;
        private int _frame;
        private FieldInfo _heroHpField;

        private void Start()
        {
            string dir = null;
            bool demo = false;
            string[] args = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length; i++)
            {
                if (string.Equals(args[i], "-phase6demo", System.StringComparison.OrdinalIgnoreCase)) demo = true;
                else if (string.Equals(args[i], "-p6out", System.StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length) dir = args[i + 1];
            }
            if (!demo) { enabled = false; return; }
            if (string.IsNullOrEmpty(dir)) dir = Path.Combine(Application.persistentDataPath, "phase6");
            Directory.CreateDirectory(dir);
            _outDir = dir;
            StartCoroutine(Run());
        }

        private IEnumerator Run()
        {
            yield return new WaitForSecondsRealtime(1.5f);
            var screens = FindAnyObjectByType<GameScreensUI>();
            if (screens != null) screens.Play();
            yield return null;
            yield return null;

            float waited = 0f;
            while (_hero == null && waited < 10f)
            {
                _hero = FindAnyObjectByType<NetworkHeroMotor>();
                waited += Time.unscaledDeltaTime;
                yield return null;
            }
            _cam = Camera.main;
            if (_hero == null || _cam == null)
            {
                Debug.LogWarning("PHASE6DEMO: missing hero or camera");
                Application.Quit();
                yield break;
            }
            var controller = _cam.GetComponent<CameraController>();
            if (controller != null) controller.enabled = false;

            yield return new WaitForSeconds(1.0f);
            Debug.Log("PHASE6DEMO: begin -> " + _outDir);

            // Camps (blue side): ThunderWolf, RuneStalker, FrostBrute (mid), Spiks (bottom).
            yield return CampShot("camp_wolf", MobaMap.BlueCamps[0].Point);
            yield return CampShot("camp_rune", MobaMap.BlueCamps[1].Point);
            yield return CampShot("camp_brute", new Vector2(12f, -40f));
            yield return CampShot("camp_spiks", new Vector2(36f, -64f));

            // Boss pits: Ancient Spirit (ice, blue side) and Alpha Wolf (fire, red side).
            yield return PitShot("pit_ice", BossKind.AncientSpirit, 4.0f);
            yield return PitShot("pit_fire", BossKind.AlphaWolf, 1.85f);

            Debug.Log("PHASE6DEMO: done frames=" + _frame);
            yield return new WaitForSeconds(0.4f);
            Application.Quit();
        }

        private IEnumerator CampShot(string name, Vector2 campPoint)
        {
            CampEnemy target = null;
            Vector3 center = MobaMap.Ground(campPoint);
            foreach (var c in FindObjectsByType<CampEnemy>(FindObjectsSortMode.None))
            {
                if (c == null) continue;
                Vector3 d = c.transform.position - center;
                if (Mathf.Abs(d.x) < 0.6f && Mathf.Abs(d.z) < 0.6f) { target = c; break; }
            }
            if (target == null) { Debug.LogWarning("PHASE6DEMO: camp not found at " + campPoint); yield break; }

            Vector2 out2 = campPoint.sqrMagnitude > 0.01f ? campPoint.normalized : Vector2.up;
            Vector2 in2 = -out2;
            Vector2 right = new Vector2(in2.y, -in2.x);
            Vector3 inw = new Vector3(in2.x, 0f, in2.y);
            Vector3 rightW = new Vector3(right.x, 0f, right.y);
            Vector3 heroPos = center + inw * 1.9f;
            Vector3 camPos = center + inw * 8.0f + rightW * 2.4f + Vector3.up * 4.4f;
            Vector3 lookAt = center + inw * 0.2f + Vector3.up * 1.05f;

            yield return RunShot(name, target.gameObject, heroPos, camPos, lookAt);
        }

        private IEnumerator PitShot(string name, BossKind kind, float heroDist)
        {
            BossEnemy target = null;
            foreach (var b in FindObjectsByType<BossEnemy>(FindObjectsSortMode.None))
                if (b != null && b.Kind == kind) { target = b; break; }
            if (target == null) { Debug.LogWarning("PHASE6DEMO: boss not found " + kind); yield break; }

            // Bosses only auto-spawn after BossFirstSpawnSeconds (4 min) or in
            // -lanedemo. For this probe, trigger the boss's own Spawn() so the
            // fight, death and reward FX all run through the production path.
            if (!target.IsAlive)
            {
                var spawnMethod = typeof(BossEnemy).GetMethod("Spawn", BindingFlags.NonPublic | BindingFlags.Instance);
                if (spawnMethod != null) spawnMethod.Invoke(target, null);
                yield return new WaitForSeconds(0.25f);
            }

            Vector3 center = target.transform.position;
            Vector2 c2 = new Vector2(center.x, center.z);
            Vector2 in2 = c2.sqrMagnitude > 0.01f ? -c2.normalized : Vector2.up;
            Vector2 right = new Vector2(in2.y, -in2.x);
            Vector3 inw = new Vector3(in2.x, 0f, in2.y);
            Vector3 rightW = new Vector3(right.x, 0f, right.y);
            Vector3 heroPos = new Vector3(center.x, 0f, center.z) + inw * heroDist;
            Vector3 camPos = new Vector3(center.x, 0f, center.z) + inw * 9.2f + rightW * 3.0f + Vector3.up * 10.4f;
            Vector3 lookAt = new Vector3(center.x, 1.9f, center.z);

            yield return RunShot(name, target.gameObject, heroPos, camPos, lookAt);
        }

        private IEnumerator RunShot(string name, GameObject victim, Vector3 heroPos, Vector3 camPos, Vector3 lookAt)
        {
            HealHero();
            Vector3 flatDir = victim.transform.position - heroPos;
            flatDir.y = 0f;
            Quaternion heroRot = flatDir.sqrMagnitude > 0.001f ? Quaternion.LookRotation(flatDir) : Quaternion.identity;
            var cc = _hero.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;
            _hero.transform.SetPositionAndRotation(heroPos, heroRot);
            if (cc != null) cc.enabled = true;
            Vector3 camDir = lookAt - camPos;
            _cam.transform.SetPositionAndRotation(camPos, Quaternion.LookRotation(camDir));

            // Let the target acquire the hero and settle into Idle before frames.
            yield return new WaitForSeconds(0.55f);
            Debug.Log("PHASE6DEMO: shot " + name + " target=" + victim.name + " hp=" + _hero.CurrentHealth.ToString("F0"));

            float[] fightT = { 0.75f, 1.35f, 1.95f, 2.55f };
            float t = 0f;
            for (int i = 0; i < fightT.Length; i++)
            {
                while (t < fightT[i]) { t += Time.deltaTime; yield return null; }
                yield return Capture(name + "_fight" + (i + 1));
            }

            // Kill the target (credited to the hero) so the reward FX fires.
            var pkt = new DamagePacket
            {
                AttackerObjectId = _hero.NetworkObjectId,
                TargetObjectId = 0u,
                RawAmount = 99999f,
                Type = DamageType.Physical,
                TriggersTowerAggro = false
            };
            var camp = victim.GetComponent<CampEnemy>();
            var boss = victim.GetComponent<BossEnemy>();
            if (camp != null) camp.ApplyServerDamage(pkt, null);
            else if (boss != null) boss.ApplyServerDamage(pkt, null);
            Debug.Log("PHASE6DEMO: kill " + name);

            yield return new WaitForSeconds(0.08f);
            float[] rewardT = { 0.10f, 0.30f, 0.58f, 0.95f };
            float rt = 0f;
            for (int i = 0; i < rewardT.Length; i++)
            {
                while (rt < rewardT[i]) { rt += Time.deltaTime; yield return null; }
                yield return Capture(name + "_reward" + (i + 1));
            }
            yield return new WaitForSeconds(0.30f);
        }

        private IEnumerator Capture(string baseName)
        {
            _frame++;
            string file = string.Format("{0:00}_{1}.png", _frame, baseName);
            ScreenCapture.CaptureScreenshot(Path.Combine(_outDir, file));
            yield return new WaitForEndOfFrame();
            yield return null;
            yield return null;
        }

        private void HealHero()
        {
            if (_hero == null) return;
            if (_heroHpField == null)
                _heroHpField = typeof(NetworkHeroMotor).GetField("_currentHealth", BindingFlags.NonPublic | BindingFlags.Instance);
            if (_heroHpField != null) _heroHpField.SetValue(_hero, _hero.MaxHealth);
        }
    }
}
