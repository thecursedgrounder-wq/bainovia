using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// TEMPORARY diagnostic (only active when the player is launched with
/// "-bainovia-runprobe"). Quietens every enemy AI, warps the hero to an open
/// lane on the NavMesh, drives one straight run, and logs the Animator state /
/// blend weights / torso lean + hips offsets. Removed after verification.
/// </summary>
public class BainoviaRunProbe : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        bool on = false;
        foreach (var a in System.Environment.GetCommandLineArgs())
            if (a == "-bainovia-runprobe") on = true;
        if (!on) return;
        var go = new GameObject("BainoviaRunProbe");
        DontDestroyOnLoad(go);
        go.AddComponent<BainoviaRunProbe>();
    }

    IEnumerator Start()
    {
        // Let the scene finish Awake/Start first, then immediately silence AI.
        yield return null;
        var ctrl = FindFirstObjectByType<BainoviaCharacterController>();
        if (ctrl == null) { Debug.Log("RUNPROBE2 no controller"); yield break; }
        var playerGo = ctrl.gameObject;
        int quiet = 0;
        foreach (var mb in FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (mb == null || mb.gameObject == playerGo) continue;
            string tn = mb.GetType().Name;
            if (tn.Contains("AI") || tn.Contains("Enemy") && tn.Contains("Brain")) { mb.enabled = false; quiet++; }
        }
        foreach (var ag in FindObjectsByType<NavMeshAgent>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (ag == null || ag.gameObject == playerGo) continue;
            ag.isStopped = true; ag.enabled = false; quiet++;
        }

        var agent = playerGo.GetComponent<NavMeshAgent>();
        Animator anim = null;
        var f = typeof(BainoviaCharacterController).GetField("animator", BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Public);
        if (f != null) anim = f.GetValue(ctrl) as Animator;
        if (anim == null) anim = playerGo.GetComponentInChildren<Animator>(true);
        Debug.Log($"RUNPROBE2 begin quiet={quiet} anim={(anim != null ? anim.name : "null")} ctrl={(anim != null && anim.runtimeAnimatorController != null ? anim.runtimeAnimatorController.name : "-")} avatar={(anim != null && anim.avatar != null && anim.avatar.isHuman ? "human" : "?")} agent={agent != null}");

        // Find a straight, clear lane on the NavMesh (start + 22 m toward the arena center).
        Vector3 start = Vector3.zero, target = Vector3.zero; bool found = false;
        Vector3[] cands = {
            new Vector3(-26, 0, -26), new Vector3(-26, 0, 26), new Vector3(26, 0, 26), new Vector3(26, 0, -26),
            new Vector3(0, 0, -34), new Vector3(0, 0, 34), new Vector3(-34, 0, 0), new Vector3(34, 0, 0),
            new Vector3(-18, 0, -30), new Vector3(18, 0, -30), new Vector3(-30, 0, -12), new Vector3(30, 0, 12)
        };
        var path = new NavMeshPath();
        foreach (var c in cands)
        {
            if (!NavMesh.SamplePosition(c, out var h1, 6f, NavMesh.AllAreas)) continue;
            Vector3 dir = (-h1.position); dir.y = 0; if (dir.sqrMagnitude < 4f) continue; dir.Normalize();
            if (!NavMesh.SamplePosition(h1.position + dir * 24f, out var h2, 6f, NavMesh.AllAreas)) continue;
            if (!NavMesh.CalculatePath(h1.position, h2.position, NavMesh.AllAreas, path)) continue;
            if (path.status != NavMeshPathStatus.PathComplete || path.corners.Length > 4) continue;
            float len = 0f; for (int i = 1; i < path.corners.Length; i++) len += Vector3.Distance(path.corners[i - 1], path.corners[i]);
            if (len < 18f) continue;
            float straight = Vector3.Distance(path.corners[0], path.corners[path.corners.Length - 1]);
            if (straight / len < 0.9f) continue;
            start = path.corners[0]; target = path.corners[path.corners.Length - 1]; found = true; break;
        }
        Debug.Log($"RUNPROBE2 lane found={found} start=({start.x:F1},{start.z:F1}) target=({target.x:F1},{target.z:F1})");
        if (!found) { start = playerGo.transform.position; target = start + Vector3.forward * 10f; }

        if (agent != null)
        {
            agent.enabled = true;
            agent.Warp(start + Vector3.up * 0.05f);
            playerGo.transform.position = start + Vector3.up * 0.05f;
            agent.SetDestination(target);
            Debug.Log($"RUNPROBE2 warped pos=({playerGo.transform.position.x:F2},{playerGo.transform.position.z:F2}) pending={agent.pathPending} status={agent.pathStatus}");
        }
        yield return new WaitForSeconds(0.5f);

        var hip = FindBone(anim, "CC_Base_Hip");
        var chest = FindBone(anim, "CC_Base_Spine01");
        var head = FindBone(anim, "CC_Base_Head");
        object state = null; object clips = null; object clipInfo = null; object trans = null; object getInfo = null; object speedProp = null;
        if (anim != null)
        {
            state = anim.GetCurrentAnimatorStateInfo(0);
            trans = anim.GetAnimatorTransitionInfo(0);
            clips = anim.GetCurrentAnimatorClipInfo(0);
        }
        Debug.Log($"RUNPROBE2 anim setup: clipsType={clips?.GetType().Name} clipCount={(clips as System.Array)?.Length}");
        float t0 = Time.time;
        for (int i = 0; i < 46; i++)
        {
            if (agent != null && agent.enabled && !agent.pathPending && agent.remainingDistance < 0.6f && i > 6)
            {
                Debug.Log($"RUNPROBE2 seg2 at i={i}");
                agent.SetDestination(Vector3.Lerp(start, target, 0.35f) + Vector3.right * 0.01f);
            }
            var st = anim != null ? anim.GetCurrentAnimatorStateInfo(0) : default(AnimatorStateInfo);
            var ci = anim != null ? anim.GetCurrentAnimatorClipInfo(0) : new AnimatorClipInfo[0];
            string cs = "";
            for (int c = 0; c < ci.Length; c++) if (ci[c].weight > 0.001f) cs += $"{ci[c].clip.name}:{ci[c].weight:F2} ";
            string torso = "-"; float hipY = 0, chestY = 0, headY = 0;
            if (anim != null && hip != null && chest != null && head != null)
            {
                Vector3 h = anim.transform.InverseTransformPoint(hip.position);
                Vector3 ch = anim.transform.InverseTransformPoint(chest.position);
                Vector3 hd = anim.transform.InverseTransformPoint(head.position);
                Vector3 up = ch - h;
                hipY = h.y; chestY = ch.y; headY = hd.y;
                torso = $"hip=({h.x:F2},{h.y:F2},{h.z:F2}) chestUp=({up.normalized.x:F2},{up.normalized.y:F2},{up.normalized.z:F2}) headZ={hd.z:F2}";
            }
            float v = agent != null ? agent.velocity.magnitude : 0f;
            Debug.Log($"RUNPROBE2 i={i} pos=({playerGo.transform.position.x:F1},{playerGo.transform.position.z:F1}) yaw={playerGo.transform.eulerAngles.y:F0} vel={v:F1} spd={anim?.GetFloat("Speed") ?? -1f:F2} loco={(anim != null && st.IsName("Locomotion"))} norm={st.normalizedTime:F2} inT={anim != null && anim.IsInTransition(0)} clips=[{cs.Trim()}] {torso}");
            yield return new WaitForSeconds(0.07f);
        }
        Debug.Log("RUNPROBE2 done");
    }

    static Transform FindBone(Animator anim, string name)
    {
        if (anim == null) return null;
        foreach (var t in anim.GetComponentsInChildren<Transform>(true)) if (t.name == name) return t;
        return null;
    }
}
