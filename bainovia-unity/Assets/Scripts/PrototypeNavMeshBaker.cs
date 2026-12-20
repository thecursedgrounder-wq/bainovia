using UnityEngine;
using UnityEngine.AI;
using System.Collections;
using System.Collections.Generic;

/// <summary>
/// Installs the NavMesh baked by BainoviaSceneBuilder (Assets/Resources/BainoviaNavMesh.asset)
/// before the first scene loads, so scene NavMeshAgents initialize cleanly.
/// Falls back to a runtime bake if the baked asset is missing.
/// </summary>
[DefaultExecutionOrder(-1000)]
public class PrototypeNavMeshBaker : MonoBehaviour
{
    const string BakedNavMeshResource = "BainoviaNavMesh";
    static bool installed;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void InstallBakedNavMesh()
    {
        installed = false;
        var data = Resources.Load<NavMeshData>(BakedNavMeshResource);
        if (data == null)
        {
            Debug.LogWarning($"PrototypeNavMeshBaker: Resources/{BakedNavMeshResource}.asset missing - falling back to runtime bake.");
            return;
        }

        var instance = NavMesh.AddNavMeshData(data);
        installed = instance.valid;
        Debug.Log($"PrototypeNavMeshBaker: installed baked NavMesh '{data.name}' valid={installed}.");
    }

    void Awake()
    {
        if (!installed)
            BakeAtRuntime();
        else
            Debug.Log("PrototypeNavMeshBaker: baked NavMesh ready; binding agents.");

        StartCoroutine(BindAgentsAfterBake());
    }

    void BakeAtRuntime()
    {
        var settings = NavMesh.GetSettingsByID(0);
        var bounds = new Bounds(Vector3.zero, new Vector3(200f, 40f, 200f));
        var sources = new List<NavMeshBuildSource>();
        var markups = new List<NavMeshBuildMarkup>();
        int envMask = ~LayerMask.GetMask("Player", "Enemy");
        NavMeshBuilder.CollectSources(bounds, envMask, NavMeshCollectGeometry.PhysicsColliders, 0, markups, sources);

        var data = NavMeshBuilder.BuildNavMeshData(settings, sources, bounds, Vector3.zero, Quaternion.identity);
        if (data == null)
        {
            Debug.LogError($"PrototypeNavMeshBaker: fallback bake failed with {sources.Count} sources.");
            return;
        }

        NavMesh.AddNavMeshData(data);
        Debug.Log($"PrototypeNavMeshBaker: runtime-baked {sources.Count} sources.");
    }

    IEnumerator BindAgentsAfterBake()
    {
        yield return null;
        int bound = 0;
        foreach (var agent in FindObjectsByType<NavMeshAgent>(FindObjectsInactive.Exclude))
        {
            if (agent == null) continue;
            if (agent.isOnNavMesh)
            {
                bound++;
                continue;
            }

            if (NavMesh.SamplePosition(agent.transform.position, out var hit, 5f, agent.areaMask))
            {
                agent.Warp(hit.position);
                if (agent.isOnNavMesh) bound++;
                else Debug.LogError($"PrototypeNavMeshBaker: {agent.name} could not bind after Warp.");
            }
            else Debug.LogError($"PrototypeNavMeshBaker: no NavMesh within 5m of {agent.name} at {agent.transform.position}.");
        }

        Debug.Log($"PrototypeNavMeshBaker: bound {bound} agents.");
    }
}
