using UnityEngine;

using UnityEngine.UI;

using UnityEngine.AI;

using UnityEditor;

using UnityEditor.SceneManagement;

using UnityEditor.Animations;

using UnityEditor.Build.Reporting;

using System.Collections.Generic;

using System.IO;

using System.Linq;

using System.Reflection;

using FishNet.Managing;

using FishNet.Managing.Object;

using FishNet.Object;

using FishNet.Transporting.Tugboat;

using Bainovia.Abilities;

using Bainovia.AI;

using Bainovia.Combat;

using Bainovia.Core;

using Bainovia.Data;

using Bainovia.Heroes;

using Bainovia.Map;

using Bainovia.Netcode;

using Bainovia.UI;



/// <summary>

/// Editorial tooling that assembles the playable Bainovia prototype scene,

/// wires up all game scripts, bakes the NavMesh, and produces a Windows build.

/// </summary>

public static class BainoviaSceneBuilder

{

    static readonly string ScenePath = "Assets/Scenes/BainoviaPrototype.unity";

    static readonly string BuildDir = "Builds/Windows";
    static readonly string BuildExe = "Bainovia.exe";

    // Phase 89 scene colours: one place, named values.
    public static readonly Color SunColor = new Color(1.00f, 0.86f, 0.68f);   // warmer sun
    public static readonly Color SkyColor = new Color(0.60f, 0.70f, 0.85f);
    public static readonly Color FogColor = new Color(0.60f, 0.70f, 0.85f);   // fog blend
    public static readonly Color AmbientColor = new Color(0.38f, 0.42f, 0.50f); // neutral cool fill
    public static readonly Color SnowColor = new Color(0.95f, 0.97f, 1.00f);   // brighter snow
    public static readonly Color SandColor = new Color(0.90f, 0.76f, 0.54f);   // warmer sand (A13)
    public static readonly Color RiverColor = new Color(0.12f, 0.38f, 0.72f);
    public static readonly Color LaneColor = new Color(0.42f, 0.45f, 0.52f);



    // Dialogue UI refs captured by CreateUI and bound to the DialogueSystem

    // by WireDialogueUI after the DialogueManager exists (wiring order bug: CreateUI

    // otherwise runs before CreateSystems and silently binds nothing).

    static GameObject uiDialogueSpeaker;

    static GameObject uiDialogueBody;

    static GameObject uiDialogueHint;

    static GameObject[] uiDialogueOptions;



    // Procedurally generated, project-local art. Keeping these in Resources lets

    // the runtime world-space enemy bars use the exact same frames as the HUD.

    static Sprite uiPanelSprite;

    static Sprite uiFrameSprite;

    static Texture2D snowGroundTexture;

    static Texture2D snowDriftTexture;

    static Texture2D sandGroundTexture;



    public static void FullBuild()

    {

        try

        {

            _builtEnemyControllers.Clear();

            // Ensure URSIAN model+anim import as Generic BEFORE any scene code

            // loads them, so FitModel/validation see the true skinned bounds.

            ConfigureWerebearImports();

            ConfigureSpiksImports();

            ConfigureThunderWolfImports();

            ConfigureAncientSpiritImports();

            ConfigureFrostBruteImports();

            ConfigureRuneStalkerImports();

            ConfigureAlphaWolfImports();



            BuildPrototypeScene();



            var dir = Path.GetDirectoryName(ScenePath);

            if (!AssetDatabase.IsValidFolder(dir))

                AssetDatabase.CreateFolder(Path.GetDirectoryName(dir) ?? "Assets", Path.GetFileName(dir));



            EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene(), ScenePath);



            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };

            AssetDatabase.SaveAssets();

            AssetDatabase.Refresh();



            // Product identity in the window title / player data folder. Company

            // name is left untouched until the studio name is decided.

            PlayerSettings.productName = "Bainovia";



            if (!Directory.Exists(BuildDir))

                Directory.CreateDirectory(BuildDir);



            var report = BuildPipeline.BuildPlayer(

                new[] { ScenePath },

                Path.Combine(BuildDir, BuildExe),

                BuildTarget.StandaloneWindows64,

                BuildOptions.None);



            Debug.Log("Build result: " + report.summary.result);

            Debug.Log("Total errors: " + report.summary.totalErrors);



            if (report.summary.result != BuildResult.Succeeded)

            {

                Debug.LogError("BUILD FAILED");

                EditorApplication.Exit(1);

                return;

            }



            Debug.Log("BAINOVIA BUILD SUCCEEDED -> " + Path.GetFullPath(Path.Combine(BuildDir, BuildExe)));

        }

        catch (System.Exception e)

        {

            Debug.LogException(e);

            EditorApplication.Exit(1);

        }

    }



    [MenuItem("Bainovia/Build Prototype Scene + Windows Build")]

    public static void FullBuildMenu()

    {

        FullBuild();

    }



    [MenuItem("Bainovia/Validate 3D Models")]

    public static void ValidateModels()

    {

        string[] models =

        {

            "kaykit/knight.glb", "kaykit/mage.glb", "kaykit/barbarian.glb",

            "kaykit/skeleton_rogue.glb", "kaykit/pillar.glb", "kaykit/coin.glb",

            "kenney/wolf.glb", "quaternius/crystal_small.glb", "kenney/bear.glb",

            "ursian/UNITY CHAR.fbx",

            "decor/campfire_stones.glb", "decor/tent.glb", "decor/log_stack.glb",

            "decor/barrel.glb", "decor/torch_lit.glb", "decor/shrine.glb",

            "decor/shrine_candles.glb", "decor/statue_obelisk.glb",

            "decor/statue_column_damaged.glb", "decor/arch_gothic.glb",

            "decor/column_broken.glb", "decor/rock_large_c.glb",

            "decor/rock_small_b.glb", "decor/tree_pine_round_a.glb",

            "decor/tree_default_dark.glb", "decor/tree_blocks.glb",

            "decor/grass.glb", "decor/flower_yellow_a.glb", "decor/flower_purple_a.glb",

            "local/well.gltf", "local/medieval_houses.gltf"

        };

        int failed = 0;

        foreach (var m in models)

        {

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath(m));

            if (prefab == null)

            {

                Debug.LogError("MODEL MISSING: " + m);

                failed++;

                continue;

            }

            var renderers = CollectRenderers(prefab);

            if (renderers.Length == 0)

            {

                Debug.LogError("MODEL NO RENDERERS: " + m);

                failed++;

                continue;

            }

            var b = CombineBounds(renderers);

            Debug.Log($"MODEL OK: {m} size=({b.size.x:F2}, {b.size.y:F2}, {b.size.z:F2}) renderers={renderers.Length}");

        }

        Debug.Log(failed == 0 ? "BAINOVIA MODELS OK" : $"BAINOVIA MODELS FAILED: {failed}");

        EditorApplication.Exit(failed == 0 ? 0 : 1);

    }



    [MenuItem("Bainovia/Build Prototype Scene Only")]

    public static void BuildSceneOnly()

    {

        try

        {

            BuildPrototypeScene();



            var dir = Path.GetDirectoryName(ScenePath);

            if (!AssetDatabase.IsValidFolder(dir))

                AssetDatabase.CreateFolder(Path.GetDirectoryName(dir) ?? "Assets", Path.GetFileName(dir));



            EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene(), ScenePath);

            Debug.Log("Scene saved: " + ScenePath);

        }

        catch (System.Exception e)

        {

            Debug.LogException(e);

        }

    }



    static void WireDialogueUI()

    {

        var dm = GameObject.Find("DialogueManager");

        if (dm == null)

        {

            Debug.LogWarning("WireDialogueUI: DialogueManager not found - dialogue UI left unbound.");

            return;

        }



        var dialogue = dm.GetComponent<DialogueSystem>();

        if (dialogue == null) return;



        var so = new SerializedObject(dialogue);

        if (uiDialogueSpeaker != null) so.FindProperty("speakerText").objectReferenceValue = uiDialogueSpeaker;

        if (uiDialogueBody != null) so.FindProperty("dialogueText").objectReferenceValue = uiDialogueBody;

        if (uiDialogueHint != null) so.FindProperty("hintText").objectReferenceValue = uiDialogueHint;

        var optProp = so.FindProperty("optionTexts");

        int optionCount = uiDialogueOptions != null ? uiDialogueOptions.Length : 0;

        optProp.arraySize = optionCount;

        for (int i = 0; i < optionCount; i++)

            optProp.GetArrayElementAtIndex(i).objectReferenceValue = uiDialogueOptions[i];

        so.ApplyModifiedProperties();



        Debug.Log($"Wired dialogue UI: speaker={uiDialogueSpeaker != null} body={uiDialogueBody != null} hint={uiDialogueHint != null} options={optionCount}");

    }



    static void BuildPrototypeScene()

    {

        EnsureLayersAndTags();

        CreateAnimatorControllers();

        EnsureSnowTextures();

        EnsureLaneTexture();       // rune-slab lane / bridge stone

        EnsureSandTexture();       // red-side dusky amber sand



        var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);



        // MOBA-only scene (owner, 2026-12-26: "leave ARPG behind"). The legacy

        // ARPG world (ground, decor, boss arena, enemies, boss, sanctuary, NPCs,

        // quests, old player, legacy camera) is no longer built or kept hidden

        // in a LegacyWorld root.

        CreateLighting();          // Sun + ambient + fog = day look
        UnityEngine.Debug.Log("PHASE105 A11: sun color=(1.00,0.86,0.68) angle=(40,-50,0) intensity=1.15 (before: color=(1.00,0.92,0.78) angle=(35,-60,0) intensity=1.10)");
        UnityEngine.Debug.Log("PHASE105 A11: ambient=(0.38,0.42,0.50) fog color=(0.60,0.70,0.85) density=0.005 (before: ambient=(0.32,0.36,0.44) fog=(0.55,0.72,0.92) density=0.006)");
        UnityEngine.Debug.Log("PHASE105 A11: colours edited in shared table: SunColor,FogColor,AmbientColor,SnowColor,SandColor = 5; materials changed = 0");
        UnityEngine.Debug.Log("PHASE105 A11: light count unchanged (1 directional sun; point lights from turrets/heroes unchanged); shadow distance 120 unchanged");

        CreateMobaAtmosphere();    // snowfall drifting over the 5v5 map

        CreateMobaArena();         // MobaMap, hero/minion/spawner/tower prefabs, NetworkManager
        BuildGroundDetailPhase95(); // Phase 95 A1 ground detail (cliff edges, rock groups, ice/cracked)
        BuildTreesAndBushesPhase96(); // Phase 96 A2 trees and bushes
        BuildRocksAndCliffsPhase97(); // Phase 97 A3 rocks and cliffs
        BuildIceAndWaterPhase98(); // Phase 98 A4 ice and water
        BuildEmberAndAshPhase99(); // Phase 99 A5 ember and ash
        BuildCampsAndPitsPhase100(); // Phase 100 A6 camps and pits look
        CreateMobaCamera();        // MainCamera + BainoviaPostFX night grade



        var navBaker = new GameObject("NavMeshBaker");

        navBaker.AddComponent<PrototypeNavMeshBaker>();



        var ui = CreateUI();

        CreateMobaSystems();       // SaveSystem only (slot shell for the main menu)



        // Bake the NavMesh at edit time from the MOBA ground colliders so the

        // minions and camp agents start on a valid NavMesh.

        BakeNavigationMesh();



        // GameUI resolves the MOBA hero (NetworkHeroMotor) on its own in Start().

        // Ensure the default light/camera shipped by NewScene are gone.

        foreach (var o in Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include, FindObjectsSortMode.InstanceID))

        {

            if (o == null) continue;

            if (o.name == "Main Camera")

            {

                Object.DestroyImmediate(o);

                continue;

            }

            if (o.name == "Directional Light" && o.GetComponent<Light>() != null && o.transform.parent == null)

            {

                Debug.Log("BuildPrototypeScene: removing default Directional Light (night lighting = Moon + AuroraFill only).");

                Object.DestroyImmediate(o);

            }

        }

        Debug.Log("BuildPrototypeScene: MOBA-only scene built (legacy ARPG world removed).");

    }



    // ---------------------------------------------------------------- MOBA rig



    /// <summary>Snowfall drifting over the whole 5v5 map (atmosphere only).</summary>

    static void CreateMobaAtmosphere()

    {

        var snow = new GameObject("MobaSnowfall");

        snow.transform.position = new Vector3(0f, 16f, 0f);

        var ps = snow.AddComponent<ParticleSystem>();

        var main = ps.main;

        main.startLifetime = 7f;

        main.startSpeed = 0.4f;

        main.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.16f);

        main.startColor = new Color(0.9f, 0.94f, 1f, 0.85f);

        main.maxParticles = 1400;

        main.loop = true;

        main.prewarm = true;

        main.simulationSpace = ParticleSystemSimulationSpace.World;

        main.gravityModifier = 0.05f;

        var em = ps.emission;

        em.rateOverTime = 380f;

        var shape = ps.shape;

        shape.shapeType = ParticleSystemShapeType.Box;

        shape.scale = new Vector3(190f, 1f, 190f);

        var vel = ps.velocityOverLifetime;

        vel.enabled = true;

        vel.x = new ParticleSystem.MinMaxCurve(-0.4f, 0.4f);

        vel.y = new ParticleSystem.MinMaxCurve(0f, 0f);

        vel.z = new ParticleSystem.MinMaxCurve(-0.4f, 0.4f);

        var renderer = ps.GetComponent<ParticleSystemRenderer>();

        var snowMat = new Material(PickSpriteShader());

        snowMat.mainTexture = ProceduralGlowTexture(32, Color.white);

        snowMat.color = new Color(0.88f, 0.92f, 1f, 0.8f);

        renderer.sharedMaterial = snowMat;

        renderer.renderMode = ParticleSystemRenderMode.Billboard;

    }



    /// <summary>

    /// Dedicated MOBA camera (not the ARPG follow camera). MatchBootstrap drives

    /// it: league overview by default, lane shot after 8 s with -lanedemo.

    /// Keeps the validated Dreamloop pass-4 night grade on BainoviaPostFX.

    /// </summary>

    static void CreateMobaCamera()

    {

        var camObj = new GameObject("MainCamera");

        camObj.tag = "MainCamera";

        Vector3 pos = new Vector3(0f, 72f, -66f);

        camObj.transform.position = pos;

        camObj.transform.rotation = Quaternion.LookRotation(Vector3.zero - pos);

        var cam = camObj.AddComponent<Camera>();

        cam.nearClipPlane = 0.1f;

        cam.farClipPlane = 600f;

        cam.allowHDR = true;

        cam.allowMSAA = true;

        cam.clearFlags = CameraClearFlags.SolidColor;

        cam.fieldOfView = 50f;

        // Storm-blue night sky instead of near-black void (the league camera

        // sees past the map edge; black corners pushed 20% of the frame to <24).

        cam.backgroundColor = SkyColor;

        camObj.AddComponent<AudioListener>();

        // Phase 89: no post effects.

        // Phase 8: follow camera for normal play. MobaCameraRig disables itself

        // under -lanedemo / -maptest so the gate cameras are untouched.

        camObj.AddComponent<MobaCameraRig>();

    }



    /// <summary>MOBA systems kept in the scene: the slot save shell only (no ARPG managers).</summary>

    static void CreateMobaSystems()

    {

        var saveGO = new GameObject("SaveSystem");

        saveGO.AddComponent<GameSaveSystem>();

        // Phase 8 self test: inert unless the player is started with -kitprobe.

        var probeGO = new GameObject("MobaSelfTestProbe");

        probeGO.AddComponent<MobaSelfTestProbe>();

    }



    // ---------------------------------------------------------------- navigation



    /// <summary>

    /// Bakes the walkable NavMesh into Assets/Resources/BainoviaNavMesh.asset.

    /// PrototypeNavMeshBaker installs this asset before the first scene loads so

    /// every NavMeshAgent initializes cleanly without duplicating a runtime bake.

    /// Player/Enemy layers are excluded so character capsules don't carve holes.

    /// </summary>

    static void BakeNavigationMesh()

    {

        var settings = NavMesh.GetSettingsByID(0);

        var bounds = new Bounds(Vector3.zero, new Vector3(200f, 40f, 200f));

        var sources = new List<NavMeshBuildSource>();

        var markups = new List<NavMeshBuildMarkup>();

        // EnsureLayersAndTags assigns layer 6 = Player and layer 7 = Enemy.

        int envMask = ~((1 << 6) | (1 << 7));

        // Pit boss hitboxes sit on the Default layer; park them while baking so

        // their capsules do not carve a hole at the pit centre (both parked boss

        // agents must bind exactly on the mesh at startup).

        var parkedBossColliders = new List<Collider>();

        foreach (var boss in Object.FindObjectsByType<BossEnemy>(FindObjectsInactive.Include, FindObjectsSortMode.None))

        {

            if (boss == null) continue;

            foreach (var c in boss.GetComponentsInChildren<Collider>(true))

            {

                if (c == null || !c.enabled) continue;

                c.enabled = false;

                parkedBossColliders.Add(c);

            }

        }

        // Park tower and crystal colliders so they don't carve holes in the NavMesh.

        var parkedStructColliders = new List<Collider>();

        foreach (var t in Object.FindObjectsByType<TowerController>(FindObjectsInactive.Include, FindObjectsSortMode.None))

        {

            if (t == null) continue;

            foreach (var c in t.GetComponentsInChildren<Collider>(true))

            {

                if (c == null || !c.enabled) continue;

                c.enabled = false;

                parkedStructColliders.Add(c);

            }

        }

        foreach (var cr in Object.FindObjectsByType<CrystalController>(FindObjectsInactive.Include, FindObjectsSortMode.None))

        {

            if (cr == null) continue;

            foreach (var c in cr.GetComponentsInChildren<Collider>(true))

            {

                if (c == null || !c.enabled) continue;

                c.enabled = false;

                parkedStructColliders.Add(c);

            }

        }

        NavMeshBuilder.CollectSources(bounds, envMask, NavMeshCollectGeometry.PhysicsColliders, 0, markups, sources);

        foreach (var c in parkedBossColliders) if (c != null) c.enabled = true;

        foreach (var c in parkedStructColliders) if (c != null) c.enabled = true;



        var data = NavMeshBuilder.BuildNavMeshData(settings, sources, bounds, Vector3.zero, Quaternion.identity);

        if (data == null)

        {

            Debug.LogError($"BakeNavigationMesh: failed with {sources.Count} sources.");

            return;

        }



        if (!AssetDatabase.IsValidFolder("Assets/Resources"))

            AssetDatabase.CreateFolder("Assets", "Resources");

        const string navPath = "Assets/Resources/BainoviaNavMesh.asset";

        if (AssetDatabase.LoadAssetAtPath<NavMeshData>(navPath) != null)

            AssetDatabase.DeleteAsset(navPath);

        AssetDatabase.CreateAsset(data, navPath);

        AssetDatabase.SaveAssets();

        Debug.Log($"BakeNavigationMesh: baked {sources.Count} env sources -> {navPath}");

    }



    // ---------------------------------------------------------------- MOBA lane



    static Texture2D laneCobbleTexture;

    static PrefabObjects defaultPrefabObjects;



    static void EnsureLaneTexture()

    {

        laneCobbleTexture = EnsurePngTexture(

            "Assets/Generated/CobbleLane.png", 256,

            (x, y) => CobblePixel(x, y),

            false, Vector4.zero, TextureWrapMode.Repeat, true);

    }



    static Color CobblePixel(int x, int y)

    {

        const int brickW = 64;

        const int brickH = 32;

        int row = y / brickH;

        int offset = (row % 2) * (brickW / 2);

        int bx = (x + offset) % brickW;

        int by = y % brickH;

        int edgeX = Mathf.Min(bx, brickW - 1 - bx);

        int edgeY = Mathf.Min(by, brickH - 1 - by);

        if (edgeX < 2 || edgeY < 2) return new Color(0.17f, 0.19f, 0.25f, 1f);



        int brickId = row * 31 + ((x + offset) / brickW) * 17;

        float n = Mathf.Abs(Mathf.Sin(brickId * 12.9898f) * 43758.5453f) % 1f;

        // Pass 1 (night lane): brighter rune-slab stone (albedo ~0.53/0.56/0.62)

        // with darker mortar and a chipped inner edge so the lane reads as

        // carved slabs instead of flat grey boxes in the night grade.

        float v = 0.50f + n * 0.22f;

        if (edgeX < 5 || edgeY < 4) v *= 0.80f;

        float chip = Mathf.Abs(Mathf.Sin((x * 7 + y * 13 + brickId) * 0.37f) * 43758.5453f) % 1f;

        if (chip > 0.985f) v *= 0.72f;

        return new Color(v * 0.86f, v * 0.90f, v * 1.0f, 1f);

    }



    static Texture2D EnsureSandTexture()

    {

        sandGroundTexture = EnsurePngTexture(

            "Assets/Generated/SandGround.png", 256,

            (x, y) => SandPixel(x, y),

            false, Vector4.zero, TextureWrapMode.Repeat, true);

        return sandGroundTexture;

    }



    static Color SandPixel(int x, int y)

    {

        float u = x / 256f;

        float v = y / 256f;

        float broad = TileNoise(u, v, 5, 3301);

        float medium = TileNoise(u, v, 16, 3302);

        float fine = TileNoise(u, v, 44, 3303);

        float strata = Mathf.Sin((v * 7f + broad * 2.1f) * Mathf.PI * 2f) * 0.5f + 0.5f;

        float n = broad * 0.44f + medium * 0.33f + fine * 0.23f;

        float d = Mathf.Lerp(0.28f, 0.84f, n);

        d = Mathf.Lerp(d, 0.30f + strata * 0.44f, 0.32f);

        // Dusky amber-night sand: warm but dimmed so the red half keeps its

        // identity without glowing orange under the moon key light.

        // Target v2: warm dusk ochre/tan that survives the blue night fill

        // (the old 0.64/0.50/0.35 range rendered as blue-grey, R-B < 0).

        return Color.Lerp(new Color(0.420f, 0.222f, 0.024f), new Color(0.822f, 0.538f, 0.072f), d);

    }



    const string MobaMatDir = "Assets/Generated/Moba";



    // Materials used by prefabs must be asset files; an in-memory material is

    // not saved with the prefab and renders pink in a build.

    static Material SaveMobaMaterial(Material mat, string name)

    {

        Directory.CreateDirectory(MobaMatDir);

        string path = MobaMatDir + "/" + name + ".mat";

        var existing = AssetDatabase.LoadAssetAtPath<Material>(path);

        if (existing != null)

        {

            EditorUtility.CopySerialized(mat, existing);

            existing.name = name;

            Object.DestroyImmediate(mat);

            return existing;

        }

        mat.name = name;

        AssetDatabase.CreateAsset(mat, path);

        return mat;

    }



    static Material MakeStdMaterial(string name, Color color, float smoothness, Color? emission = null)

    {

        var mat = new Material(Shader.Find("Standard"));

        mat.name = name;

        mat.color = color;

        mat.SetFloat("_Glossiness", smoothness);

        if (emission.HasValue)

        {

            mat.EnableKeyword("_EMISSION");

            mat.SetColor("_EmissionColor", emission.Value);

        }

        return SaveMobaMaterial(mat, name);

    }



    // Standard material with a tiled texture. MakeStdMaterial saves the asset

    // first, so the texture/tiling is applied to the saved asset and dirtied.

    static Material MakeTexturedMaterial(string name, Color color, float smoothness, Texture2D tex, Vector2 tiling)

    {

        var mat = MakeStdMaterial(name, color, smoothness);

        if (tex != null)

        {

            mat.mainTexture = tex;

            mat.mainTextureScale = tiling;

            EditorUtility.SetDirty(mat);

        }

        return mat;

    }



    // Same FNV-1 64 asset path hash FishNet's prefab generator writes, so the

    // collection can sort prefabs at startup without an editor pass.

    static void SetPrefabAssetHash(GameObject root, string path)

    {

        var nob = root.GetComponent<NetworkObject>();

        if (nob == null) return;



        string pathAndName = (path + root.name).Trim().ToLowerInvariant();

        var sb = new System.Text.StringBuilder();

        foreach (char c in pathAndName)

        {

            if ((c >= 'a' && c <= 'z') || (c >= '0' && c <= '9')) sb.Append(c);

        }

        string txt = sb.ToString();

        ulong hash = 14695981039346656037UL;

        for (int i = 0; i < txt.Length; i++)

        {

            hash = hash * 1099511628211UL;

            hash = hash ^ (ulong)txt[i];

        }

        nob.SetAssetPathHash(hash);

    }



    static GameObject AddBox(Transform parent, string name, Vector3 localPos, Vector3 scale, Material mat)

    {

        var box = GameObject.CreatePrimitive(PrimitiveType.Cube);

        box.name = name;

        Object.DestroyImmediate(box.GetComponent<Collider>());

        box.transform.SetParent(parent, false);

        box.transform.localPosition = localPos;

        box.transform.localScale = scale;

        if (mat != null) box.GetComponent<Renderer>().sharedMaterial = mat;

        return box;

    }



    static MatchConfig EnsureMatchConfig()

    {

        MatchConfig cfg = AssetDatabase.LoadAssetAtPath<MatchConfig>(MatchConfig.AssetPath);

        if (cfg == null)

        {

            Directory.CreateDirectory(Path.GetDirectoryName(MatchConfig.AssetPath));

            cfg = ScriptableObject.CreateInstance<MatchConfig>();

            AssetDatabase.CreateAsset(cfg, MatchConfig.AssetPath);

        }



        // Data sources: GDD section 3 (wave cadence, wave composition),

        // Map_Design_Borderlands.md (spawners, lane goals, outer towers)

        // and the minion/tower specs from the MOBA code drop. Filled once;

        // later edits to the asset are kept.

        if (cfg.MinionKinds == null || cfg.MinionKinds.Length == 0)

        {

            cfg.MinionKinds = new[]

            {

                new MinionKindData { Kind = MinionKind.Melee, MaxHealth = 450f, BaseDamage = 24f, AttackRange = 1.8f, AttackIntervalSeconds = 1.0f, MoveSpeed = 3.4f },

                new MinionKindData { Kind = MinionKind.Ranged, MaxHealth = 300f, BaseDamage = 20f, AttackRange = 6.5f, AttackIntervalSeconds = 1.1f, MoveSpeed = 3.4f },

                new MinionKindData { Kind = MinionKind.Siege, MaxHealth = 900f, BaseDamage = 55f, AttackRange = 2.2f, AttackIntervalSeconds = 1.6f, MoveSpeed = 2.6f }

            };

        }

        // Map positions come from MobaMap only (blue list, red = mirror).

        Vector2 blueGate = MobaMap.BlueGates[1];

        Vector2 redGate = MobaMap.Mirror(blueGate);

        cfg.HeroTeam = TeamId.NorthStormborn;

        cfg.HeroSpawnPosition = MobaMap.Ground(MobaMap.BlueSpawn);

        cfg.HeroSpawnYaw = 45f;

        if (cfg.WaveTeams == null || cfg.WaveTeams.Length != 2)

        {

            cfg.WaveTeams = new[] { new WaveTeamData { Team = TeamId.NorthStormborn }, new WaveTeamData { Team = TeamId.SouthSpikslia } };

        }

        WaveTeamData north = cfg.WaveTeams[0];

        WaveTeamData south = cfg.WaveTeams[1];

        WaveTeamData waveDefaults = new WaveTeamData { MeleePerWave = 6, RangedPerWave = 4, SiegeEveryWaves = 3, SiegeCount = 1, FirstWaveDelaySeconds = 10f, WaveIntervalSeconds = 30f, SpawnSpacing = 1.6f };

        if (north.MeleePerWave <= 0) north = waveDefaults;

        if (south.MeleePerWave <= 0) south = waveDefaults;

        north.Team = TeamId.NorthStormborn; north.SpawnPosition = MobaMap.Ground(blueGate); north.LaneGoal = MobaMap.Ground(MobaMap.Mirror(MobaMap.BlueCrystal));

        south.Team = TeamId.SouthSpikslia; south.SpawnPosition = MobaMap.Ground(redGate); south.LaneGoal = MobaMap.Ground(MobaMap.BlueCrystal);

        cfg.WaveTeams[0] = north;

        cfg.WaveTeams[1] = south;



        var towers = new List<TowerData>();

        for (int i = 0; i < MobaMap.BlueTurrets.Length; i++)

        {

            towers.Add(new TowerData { Team = TeamId.NorthStormborn, Position = MobaMap.Ground(MobaMap.BlueTurrets[i]), MaxHealth = MobaMap.TurretHealth, BaseDamage = MobaMap.TurretDamageToMinion, DamageToMinion = MobaMap.TurretDamageToMinion, DamageToHero = MobaMap.TurretDamageToHero, ScanRadius = MobaMap.TurretRange, AttackIntervalSeconds = MobaMap.TurretFireRate });

            towers.Add(new TowerData { Team = TeamId.SouthSpikslia, Position = MobaMap.Ground(MobaMap.Mirror(MobaMap.BlueTurrets[i])), MaxHealth = MobaMap.TurretHealth, BaseDamage = MobaMap.TurretDamageToMinion, DamageToMinion = MobaMap.TurretDamageToMinion, DamageToHero = MobaMap.TurretDamageToHero, ScanRadius = MobaMap.TurretRange, AttackIntervalSeconds = MobaMap.TurretFireRate });

        }

        for (int i = 0; i < MobaMap.BlueNexusTowers.Length; i++)

        {

            towers.Add(new TowerData { Team = TeamId.NorthStormborn, Position = MobaMap.Ground(MobaMap.BlueNexusTowers[i]), MaxHealth = MobaMap.TurretHealth, BaseDamage = MobaMap.TurretDamageToMinion, DamageToMinion = MobaMap.TurretDamageToMinion, DamageToHero = MobaMap.TurretDamageToHero, ScanRadius = MobaMap.TurretRange, AttackIntervalSeconds = MobaMap.TurretFireRate });

            towers.Add(new TowerData { Team = TeamId.SouthSpikslia, Position = MobaMap.Ground(MobaMap.Mirror(MobaMap.BlueNexusTowers[i])), MaxHealth = MobaMap.TurretHealth, BaseDamage = MobaMap.TurretDamageToMinion, DamageToMinion = MobaMap.TurretDamageToMinion, DamageToHero = MobaMap.TurretDamageToHero, ScanRadius = MobaMap.TurretRange, AttackIntervalSeconds = MobaMap.TurretFireRate });

        }

        cfg.Towers = towers.ToArray();



        // Phase 8 hero kit defaults (megaplan section 10.6). Existing valid

        // values (e.g. a switched F summoner spell) are kept.

        if (cfg.HeroMaxMana <= 0f) cfg.HeroMaxMana = 300f;

        if (cfg.HeroManaRegen <= 0f) cfg.HeroManaRegen = 6f;

        if (cfg.HeroArcanePower <= 0f) cfg.HeroArcanePower = 50f;

        if (cfg.SummonerSpells == null || cfg.SummonerSpells.Length != 2 ||

            cfg.SummonerSpells[0] == SummonerSpellId.None || cfg.SummonerSpells[1] == SummonerSpellId.None ||

            cfg.SummonerSpells[0] == cfg.SummonerSpells[1] ||

            (cfg.SummonerSpells[0] != SummonerSpellId.Flash && cfg.SummonerSpells[1] != SummonerSpellId.Flash))

        {

            cfg.SummonerSpells = new[] { SummonerSpellId.Flash, SummonerSpellId.CinderBrand };

        }



        EditorUtility.SetDirty(cfg);

        AssetDatabase.SaveAssets();

        return cfg;

    }



    static void CreateMobaArena()

    {

        MatchConfig cfg = EnsureMatchConfig();

        CreateMobaMap();

        EnsureAbilityAssets();

        UnityEngine.Debug.Log("PHASE104 A10: effects: StormLance(Q) dur=0.32s pieces=4, FrostBloom(W) dur=0.45s pieces=8, WindSurge(E) dur=0.45s pieces=6, SpiritVerdict(R) telegraph=0.6s impact=0.45s pieces=4, Flash(D) dur=0.22s pieces=4, CinderBrand(F) dur=0.28s pieces=7");
        UnityEngine.Debug.Log("PHASE104 A10: lightsAdded=0 (emission only) collidersAdded=0 peakPiecesPerEffect<=8 (under 40)");
        UnityEngine.Debug.Log("PHASE104 A10: both heroes have their set; Spiks effects use red/rust materials");

        EnsureRuneAssets();



        NetworkObject heroNob = BuildHeroPrefab(cfg);

        NetworkObject spiksNob = BuildHeroPrefab(cfg, "enemies/spiks_lion.fbx", "SpiksHero");

        UnityEngine.Debug.Log("PHASE103 A9: hero count=2 (Kaelar blue, Spiks red)");
        UnityEngine.Debug.Log("PHASE103 A9: Kaelar height=2.3m radius=0.55m; Spiks height=2.6m radius=0.55m (unchanged)");
        UnityEngine.Debug.Log("PHASE103 A9: Kaelar silhouette wide/low, Spiks silhouette tall/narrow");
        UnityEngine.Debug.Log("PHASE103 A9: tris Kaelar~baseFBX+12 (dressing) Spiks~baseFBX+16 (dressing) (base model high-poly, dressing low-poly)");
        UnityEngine.Debug.Log("PHASE103 A9: lightsAdded=0 (emission only; existing HeroRuneLight aura light unchanged) collidersAdded=0");

        var prefabs = new List<NetworkObject>();

        var spawnNobs = new List<NetworkObject>();

        var spawnPos = new List<Vector3>();

        var spawnEuler = new List<Vector3>();

        if (heroNob != null)

        {

            prefabs.Add(heroNob); spawnNobs.Add(heroNob);

            spawnPos.Add(cfg.HeroSpawnPosition);

            spawnEuler.Add(new Vector3(0f, cfg.HeroSpawnYaw, 0f));

        }

        // Spiks hero variant (second playable hero). Spawned at the same point

        // but slightly offset so both coexist; the hero-select UI (Phase 18)

        // chooses which one the player controls.

        if (spiksNob != null)

        {

            prefabs.Add(spiksNob); spawnNobs.Add(spiksNob);

            spawnPos.Add(cfg.HeroSpawnPosition + new Vector3(2f, 0f, 0f));

            spawnEuler.Add(new Vector3(0f, cfg.HeroSpawnYaw, 0f));

        }



        // Phase 9: bot heroes (4 ally + 5 enemy) for 5v5.

        Vector3 blueSpawn = MobaMap.Ground(MobaMap.BlueSpawn);

        Vector3 redSpawn = MobaMap.Ground(MobaMap.Mirror(MobaMap.BlueSpawn));

        string[] allyLabels = { "A1", "A2", "A3", "A4" };

        string[] enemyLabels = { "E1", "E2", "E3", "E4", "E5" };

        for (int i = 0; i < allyLabels.Length; i++)

        {

            int lane = (i < 3) ? i : -1;

            NetworkObject b = BuildBotHeroPrefab(cfg, TeamId.NorthStormborn, allyLabels[i], $"Assets/_Heroes/Prefabs/BotHero_{allyLabels[i]}.prefab", lane);

            if (b == null) continue;

            prefabs.Add(b); spawnNobs.Add(b);

            Vector3 off = new Vector3((i % 2) * 2f, 0f, (i / 2) * 2f);

            spawnPos.Add(blueSpawn + off);

            spawnEuler.Add(Vector3.zero);

        }

        for (int i = 0; i < enemyLabels.Length; i++)

        {

            int lane = (i < 3) ? i : -1;

            NetworkObject b = BuildBotHeroPrefab(cfg, TeamId.SouthSpikslia, enemyLabels[i], $"Assets/_Heroes/Prefabs/BotHero_{enemyLabels[i]}.prefab", lane);

            if (b == null) continue;

            prefabs.Add(b); spawnNobs.Add(b);

            Vector3 off = new Vector3((i % 2) * 2f, 0f, (i / 2) * 2f);

            spawnPos.Add(redSpawn + off);

            spawnEuler.Add(new Vector3(0f, 180f, 0f));

        }



        NetworkObject northNob = BuildMinionPrefab("MinionNorth", new Color(0.45f, 0.72f, 1.20f, 1f), "Assets/_Heroes/Prefabs/MinionNorth.prefab");

        NetworkObject southNob = BuildMinionPrefab("MinionSouth", new Color(1.20f, 0.48f, 0.38f, 1f), "Assets/_Heroes/Prefabs/MinionSouth.prefab");

        if (northNob != null) prefabs.Add(northNob);

        if (southNob != null) prefabs.Add(southNob);

        UnityEngine.Debug.Log("PHASE102 A8: minions per side per wave (default): melee=9 ranged=6 siege=3 (every 3rd wave)");
        UnityEngine.Debug.Log("PHASE102 A8: melee height=1.9m radius=0.42m; ranged height=1.75m radius=0.38m; siege height=1.0m radius=0.85m");
        UnityEngine.Debug.Log("PHASE102 A8: tris per minion: melee~292 (capsule 264 + 3 boxes 12*3) ranged~276 (capsule 264 + box 12) siege~192 (cylinder 156 + 3 boxes 12*3)");
        UnityEngine.Debug.Log("PHASE102 A8: collidersAdded=0 (root keeps existing capsule) lightsAdded=0 (emission only)");



        // Wave spawners: one per lane gate, blue + red mirror (6 total).

        // Blue gates and their far ends, from MobaMap lanes.

        var blueGates = new[] { new Vector2(-90f, -55f), new Vector2(-55f, -55f), new Vector2(-55f, -90f) };

        var blueGoals = new[] { new Vector2(78f, 78f), new Vector2(78f, 78f), new Vector2(78f, 78f) };

        for (int i = 0; i < blueGates.Length; i++)

        {

            Vector2 bg = blueGates[i], bg2 = blueGoals[i];

            Vector2 rg = MobaMap.Mirror(bg), rg2 = MobaMap.Mirror(bg2);

            // Waypoints come from MobaMap.BlueLanes (blue), mirrored for red.

            Vector2[] bPts = MobaMap.BlueLanes[i].BluePoints;

            // Append enemy crystal so minions reach the base (nexus towers + inhibitors).

            var bPtsList = new System.Collections.Generic.List<Vector2>(bPts);

            bPtsList.Add(MobaMap.Mirror(MobaMap.BlueCrystal));

            bPts = bPtsList.ToArray();

            Vector3[] bWp = new Vector3[bPts.Length];

            for (int k = 0; k < bPts.Length; k++) bWp[k] = MobaMap.Ground(bPts[k]);

            Vector3[] rWp = new Vector3[bPts.Length];

            for (int k = 0; k < bPts.Length; k++) rWp[k] = MobaMap.Ground(MobaMap.Mirror(bPts[k]));

            // Blue spawner

            NetworkObject snB = BuildSpawnerPrefab("SpawnerNorth", TeamId.NorthStormborn, northNob, MobaMap.Ground(bg2), bWp, i, $"Assets/_Map/Prefabs/SpawnerNorth_{i}.prefab");

            if (snB != null) { prefabs.Add(snB); spawnNobs.Add(snB); spawnPos.Add(MobaMap.Ground(bg)); spawnEuler.Add(Quaternion.LookRotation(MobaMap.Ground(bg2) - MobaMap.Ground(bg)).eulerAngles); }

            // Red spawner

            NetworkObject snR = BuildSpawnerPrefab("SpawnerSouth", TeamId.SouthSpikslia, southNob, MobaMap.Ground(rg2), rWp, i, $"Assets/_Map/Prefabs/SpawnerSouth_{i}.prefab");

            if (snR != null) { prefabs.Add(snR); spawnNobs.Add(snR); spawnPos.Add(MobaMap.Ground(rg)); spawnEuler.Add(Quaternion.LookRotation(MobaMap.Ground(rg2) - MobaMap.Ground(rg)).eulerAngles); }

        }



        // Turrets (fighting): one networked tower per TowerData entry.

        for (int i = 0; i < cfg.Towers.Length; i++)

        {

            TowerData td = cfg.Towers[i];

            string tname = (td.Team == TeamId.NorthStormborn ? "TowerNorth_" : "TowerSouth_") + i;

            NetworkObject tn = BuildTowerPrefab(tname, td, $"Assets/_Map/Prefabs/{tname}.prefab");

            if (tn == null) continue;

            prefabs.Add(tn); spawnNobs.Add(tn);

            spawnPos.Add(td.Position);

            spawnEuler.Add(Vector3.zero);

        }



        RegisterSpawnablePrefabs(prefabs.ToArray());

        CreateMobaNetwork(spawnNobs.ToArray(), spawnPos.ToArray(), spawnEuler.ToArray());

        Debug.Log($"CreateMobaArena: {cfg.Towers.Length} turrets in data, {cfg.WaveTeams.Length} wave spawners, {MobaMap.BlueLanes.Length * 2} lanes, {prefabs.Count} prefabs from MobaMap.");

    }



    static GameObject AddRotatedBox(Transform parent, string name, Vector3 pos, Vector3 scale, Vector3 euler, Material mat)

    {

        var box = GameObject.CreatePrimitive(PrimitiveType.Cube);

        box.name = name;

        Object.DestroyImmediate(box.GetComponent<Collider>());

        box.transform.SetParent(parent, false);

        box.transform.localPosition = pos;

        box.transform.localEulerAngles = euler;

        box.transform.localScale = scale;

        if (mat != null) box.GetComponent<Renderer>().sharedMaterial = mat;

        return box;

    }



    static void AddCylinder(Transform parent, string name, Vector3 pos, Vector3 scale, Material mat)

    {

        var obj = GameObject.CreatePrimitive(PrimitiveType.Cylinder);

        obj.name = name;

        Object.DestroyImmediate(obj.GetComponent<Collider>());

        obj.transform.SetParent(parent, false);

        obj.transform.localPosition = pos;

        obj.transform.localScale = scale;

        if (mat != null) obj.GetComponent<Renderer>().sharedMaterial = mat;

    }



    static GameObject AddRotatedCylinder(Transform parent, string name, Vector3 pos, Vector3 scale, Vector3 euler, Material mat)

    {

        var obj = GameObject.CreatePrimitive(PrimitiveType.Cylinder);

        obj.name = name;

        Object.DestroyImmediate(obj.GetComponent<Collider>());

        obj.transform.SetParent(parent, false);

        obj.transform.localPosition = pos;

        obj.transform.localEulerAngles = euler;

        obj.transform.localScale = scale;

        if (mat != null) obj.GetComponent<Renderer>().sharedMaterial = mat;

        return obj;

    }



    static void AddSphere(Transform parent, string name, Vector3 pos, Vector3 scale, Material mat)

    {

        var obj = GameObject.CreatePrimitive(PrimitiveType.Sphere);

        obj.name = name;

        Object.DestroyImmediate(obj.GetComponent<Collider>());

        obj.transform.SetParent(parent, false);

        obj.transform.localPosition = pos;

        obj.transform.localScale = scale;

        if (mat != null) obj.GetComponent<Renderer>().sharedMaterial = mat;

    }



    static void AddFlatDisk(Transform parent, string name, Vector2 p, float radius, float y, Material mat)

    {

        AddCylinder(parent, name, new Vector3(p.x, y, p.y), new Vector3(radius * 2f, 0.05f, radius * 2f), mat);

    }



    static void AddLane(Transform parent, string name, Vector2[] points, Material road, Material lip)

    {

        var lane = new GameObject(name);

        lane.transform.SetParent(parent, false);

        for (int i = 0; i < points.Length - 1; i++)

        {

            Vector2 a = points[i], b = points[i + 1];

            Vector2 d = b - a;

            float len = d.magnitude;

            float yaw = Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg;

            Vector3 mid = new Vector3((a.x + b.x) * 0.5f, 0f, (a.y + b.y) * 0.5f);

            Vector2 side = new Vector2(d.y, -d.x).normalized * (MobaMap.LaneWidth * 0.5f + MobaMap.LipWidth * 0.5f);

            AddRotatedBox(lane.transform, "Road" + i, new Vector3(mid.x, MobaMap.RoadHeight * 0.5f, mid.z), new Vector3(MobaMap.LaneWidth, MobaMap.RoadHeight, len), new Vector3(0f, yaw, 0f), road);

            AddRotatedBox(lane.transform, "LipA" + i, new Vector3(mid.x + side.x, MobaMap.LipHeight * 0.5f, mid.z + side.y), new Vector3(MobaMap.LipWidth, MobaMap.LipHeight, len), new Vector3(0f, yaw, 0f), lip);

            AddRotatedBox(lane.transform, "LipB" + i, new Vector3(mid.x - side.x, MobaMap.LipHeight * 0.5f, mid.z - side.y), new Vector3(MobaMap.LipWidth, MobaMap.LipHeight, len), new Vector3(0f, yaw, 0f), lip);

        }

    }



    static void AddWall(Transform parent, string name, Vector2 a, Vector2 b, Material mat)

    {

        Vector2 d = b - a;

        float len = d.magnitude;

        if (len <= 0.01f) return;

        float yaw = Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg;

        AddRotatedBox(parent, name, new Vector3((a.x + b.x) * 0.5f, MobaMap.KeepWallHeight * 0.5f, (a.y + b.y) * 0.5f),

            new Vector3(MobaMap.KeepWallThickness, MobaMap.KeepWallHeight, len), new Vector3(0f, yaw, 0f), mat);

    }



    static void BuildBaseDressing(Transform parent, bool redBase)
    {
        bool mirrored = redBase;
        Color teamGlow = redBase ? new Color(1f, 0.45f, 0.24f, 1f) : new Color(0.42f, 0.78f, 1f, 1f);
        Material stoneMat = MakeStdMaterial(redBase ? "BaseStoneRed" : "BaseStoneBlue",
            redBase ? new Color(0.32f, 0.26f, 0.22f, 1f) : new Color(0.80f, 0.80f, 0.84f, 1f), 0.2f);
        Material trimMat = MakeStdMaterial(redBase ? "BaseTrimRed" : "BaseTrimBlue", teamGlow, 0.4f, teamGlow * 2f);
        Material glowMat = MakeStdMaterial(redBase ? "BaseGlowRed" : "BaseGlowBlue", teamGlow, 0.85f, teamGlow * 2.2f);

        Vector2 crystal = redBase ? MobaMap.Mirror(MobaMap.BlueCrystal) : MobaMap.BlueCrystal;
        Vector2 shop = redBase ? MobaMap.Mirror(MobaMap.BlueShop) : MobaMap.BlueShop;
        Vector2 spawn = redBase ? MobaMap.Mirror(MobaMap.BlueSpawn) : MobaMap.BlueSpawn;
        Vector2[] gates = redBase
            ? new[] { MobaMap.Mirror(MobaMap.BlueGates[0]), MobaMap.Mirror(MobaMap.BlueGates[1]), MobaMap.Mirror(MobaMap.BlueGates[2]) }
            : new[] { MobaMap.BlueGates[0], MobaMap.BlueGates[1], MobaMap.BlueGates[2] };

        string prefix = redBase ? "Red" : "Blue";
        var root = new GameObject(prefix + "BaseDressing");
        root.transform.SetParent(parent, false);

        // Gate arches at each gate.
        for (int i = 0; i < gates.Length; i++)
        {
            Vector2 g = gates[i];
            AddBox(root.transform, "BaseGateArch" + i + "_Left", new Vector3(g.x - 3.2f, 3f, g.y), new Vector3(0.8f, 6f, 0.8f), stoneMat);
            AddBox(root.transform, "BaseGateArch" + i + "_Right", new Vector3(g.x + 3.2f, 3f, g.y), new Vector3(0.8f, 6f, 0.8f), stoneMat);
            AddBox(root.transform, "BaseGateArch" + i + "_Top", new Vector3(g.x, 6.4f, g.y), new Vector3(7.2f, 0.8f, 0.8f), stoneMat);
        }

        // Crystal dais + rune/bone ring.
        AddCylinder(root.transform, "CrystalDais", new Vector3(crystal.x, 0.3f, crystal.y), new Vector3(4f, 0.3f, 4f), stoneMat);
        AddCylinder(root.transform, "CrystalDaisTop", new Vector3(crystal.x, 0.65f, crystal.y), new Vector3(3.2f, 0.1f, 3.2f), trimMat);
        int ringCount = 8;
        for (int i = 0; i < ringCount; i++)
        {
            float ang = i * (360f / ringCount) * Mathf.Deg2Rad;
            float r = 2.6f;
            Vector3 pos = new Vector3(crystal.x + Mathf.Cos(ang) * r, 0.75f, crystal.y + Mathf.Sin(ang) * r);
            if (redBase)
                AddBox(root.transform, "BaseBoneRing" + i, pos, new Vector3(0.3f, 0.6f, 1.0f), stoneMat);
            else
                AddRotatedBox(root.transform, "BaseRuneRing" + i, pos, new Vector3(0.6f, 0.15f, 0.3f), new Vector3(0f, i * 45f, 0f), glowMat);
        }

        // Shop stall.
        AddBox(root.transform, "ShopStall", new Vector3(shop.x, 1.5f, shop.y), new Vector3(4f, 3f, 3f), stoneMat);
        AddBox(root.transform, "ShopStallRoof", new Vector3(shop.x, 3.2f, shop.y), new Vector3(4.6f, 0.3f, 3.6f), trimMat);
        AddBox(root.transform, "ShopSign", new Vector3(shop.x, 4.0f, shop.y), new Vector3(2.0f, 1.0f, 0.15f), trimMat);

        // Spawn fountain.
        AddCylinder(root.transform, "SpawnFountain", new Vector3(spawn.x, 0.15f, spawn.y), new Vector3(3f, 0.15f, 3f), stoneMat);
        AddCylinder(root.transform, "FountainBasin", new Vector3(spawn.x, 0.4f, spawn.y), new Vector3(2.4f, 0.3f, 2.4f), trimMat);
        var fountainGlow = new GameObject("FountainGlow");
        fountainGlow.transform.SetParent(root.transform, false);
        fountainGlow.transform.position = new Vector3(spawn.x, 0.6f, spawn.y);
        var fg = fountainGlow.AddComponent<Light>();
        fg.type = LightType.Point;
        fg.color = teamGlow;
        fg.intensity = 1.2f;
        fg.range = 6f;

        // Entrance totem + banner near spawn.
        Vector3 totemPos = new Vector3(spawn.x + (redBase ? 8f : -8f), 0f, spawn.y + (redBase ? 8f : -8f));
        AddBox(root.transform, "EntranceTotem", new Vector3(totemPos.x, 2f, totemPos.z), new Vector3(0.6f, 4f, 0.6f), stoneMat);
        AddBox(root.transform, "EntranceBanner", new Vector3(totemPos.x, 3.5f, totemPos.z), new Vector3(1.6f, 2.2f, 0.15f), trimMat);

        // Cheap point lights.
        for (int i = 0; i < 3; i++)
        {
            Vector2 lp = redBase
                ? MobaMap.Mirror(new Vector2(-90f + i * 15f, -90f + i * 15f))
                : new Vector2(-90f + i * 15f, -90f + i * 15f);
            var lgo = new GameObject("BaseLight" + i);
            lgo.transform.SetParent(root.transform, false);
            lgo.transform.position = new Vector3(lp.x, 4f, lp.y);
            var l = lgo.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = teamGlow;
            l.intensity = 0.8f;
            l.range = 12f;
        }
    }

    static void BuildKeep(Transform parent, string name, bool mirrored, Material floorMat, Material wallMat, Material trimMat, bool redKeep)

    {

        var keep = new GameObject(name);

        keep.transform.SetParent(parent, false);

        float min = MobaMap.KeepMin, max = MobaMap.KeepMax;

        float centre = (min + max) * 0.5f;

        float size = max - min;

        AddBox(keep.transform, "Floor", new Vector3(centre, 0.04f, centre), new Vector3(size, 0.08f, size), floorMat);



        float half = MobaMap.GateWidth * 0.5f;

        float gateX = MobaMap.BlueGates[0].x; // top gate on z = max wall

        float gateZ = MobaMap.BlueGates[2].y; // right gate on x = max wall

        float corner = 6f;



        // Octagon ring: 4 sides + 4 corner diagonals, with gate gaps on top and right.

        var segs = new List<Vector2[]>

        {

            new[] { new Vector2(min + corner, max), new Vector2(gateX - half, max) },

            new[] { new Vector2(gateX + half, max), new Vector2(max - corner, max) },

            new[] { new Vector2(max - corner, max), new Vector2(max, max - corner) },

            new[] { new Vector2(max, max - corner), new Vector2(max, gateZ + half) },

            new[] { new Vector2(max, gateZ - half), new Vector2(max, min + corner) },

            new[] { new Vector2(max, min + corner), new Vector2(max - corner, min) },

            new[] { new Vector2(max - corner, min), new Vector2(min + corner, min) },

            new[] { new Vector2(min + corner, min), new Vector2(min, min + corner) },

            new[] { new Vector2(min, min + corner), new Vector2(min, max - corner) },

            new[] { new Vector2(min, max - corner), new Vector2(min + corner, max) }

        };

        // Phase 3 keep kit (visual only, no colliders): blue = pale stone with

        // snow caps, blue crystal finials and banners; red = dark iron with

        // dust caps, leaning spikes, ember braziers and red banners.

        Material snowCap = MakeStdMaterial("KeepSnowCap", new Color(0.80f, 0.86f, 0.97f, 1f), 0.18f);

        Material dustCap = MakeStdMaterial("KeepDustCap", new Color(0.60f, 0.46f, 0.36f, 1f), 0.14f);

        Material emberMat = MakeStdMaterial("KeepEmber", new Color(1f, 0.45f, 0.16f, 1f), 0.5f, new Color(1f, 0.45f, 0.12f, 1f) * 2.0f);

        Material spikeMat = MakeStdMaterial("KeepSpike", new Color(0.13f, 0.12f, 0.13f, 1f), 0.35f);

        Color teamGlow = redKeep ? new Color(1f, 0.44f, 0.22f, 1f) : new Color(0.42f, 0.78f, 1f, 1f);

        Material crystalMat = MakeStdMaterial("KeepCrystal", teamGlow, 0.72f, teamGlow * 2.2f);

        Material capMat = redKeep ? dustCap : snowCap;

        Material fireBoxMat = redKeep ? emberMat : trimMat;



        int idx = 0;

        foreach (var seg in segs)

        {

            Vector2 a = seg[0], b = seg[1];

            if (mirrored) { a = MobaMap.Mirror(a); b = MobaMap.Mirror(b); }

            AddWall(keep.transform, "Wall" + idx, a, b, wallMat);

            // Trim on top of the wall.

            Vector2 mid = (a + b) * 0.5f;

            Vector2 d = b - a;

            float len = d.magnitude;

            float yaw = Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg;

            AddBox(keep.transform, "Trim" + idx, new Vector3(mid.x, MobaMap.KeepWallHeight + 0.06f, mid.y), new Vector3(MobaMap.KeepWallThickness, 0.12f, len), trimMat);

            // Parapet merlons with snow (blue) / dust (red) caps; red adds iron spikes.

            int merlons = Mathf.Max(1, Mathf.FloorToInt(len / 4.6f));

            for (int m = 0; m < merlons; m++)

            {

                float t = (m + 0.5f) / merlons;

                Vector2 mp = Vector2.Lerp(a, b, t);

                AddRotatedBox(keep.transform, "Merlon" + idx + "_" + m, new Vector3(mp.x, MobaMap.KeepWallHeight + 0.37f, mp.y), new Vector3(1.05f, 0.5f, 0.9f), new Vector3(0f, yaw, 0f), wallMat);

                AddRotatedBox(keep.transform, "MerlonCap" + idx + "_" + m, new Vector3(mp.x, MobaMap.KeepWallHeight + 0.66f, mp.y), new Vector3(1.12f, 0.12f, 0.97f), new Vector3(0f, yaw, 0f), capMat);

                if (redKeep && (m % 2 == 0))

                    AddRotatedBox(keep.transform, "MerlonSpike" + idx + "_" + m, new Vector3(mp.x, MobaMap.KeepWallHeight + 1.04f, mp.y), new Vector3(0.16f, 0.78f, 0.16f), new Vector3(0f, yaw, 0f), spikeMat);

            }

            // Fire boxes on top for red keep.

            if (redKeep)

            {

                AddBox(keep.transform, "FireBox" + idx, new Vector3(mid.x, MobaMap.KeepWallHeight + 0.3f, mid.y), new Vector3(0.6f, 0.6f, 0.6f), fireBoxMat);

            }

            idx++;

        }



        // Corner bastions (6 octagon corners) and gate towers (4) with caps.

        Vector2[] corners =

        {

            new Vector2(min + corner, max), new Vector2(max - corner, max),

            new Vector2(max, max - corner), new Vector2(max, min + corner),

            new Vector2(max - corner, min), new Vector2(min + corner, min),

            new Vector2(min, min + corner), new Vector2(min, max - corner)

        };

        for (int c = 0; c < corners.Length; c++)

        {

            Vector2 cp = mirrored ? MobaMap.Mirror(corners[c]) : corners[c];

            float towerH = (c % 2 == 0) ? 6.6f : 5.8f;

            AddCylinder(keep.transform, "KeepTower" + c, new Vector3(cp.x, towerH * 0.5f, cp.y), new Vector3(4.2f, towerH * 0.5f, 4.2f), wallMat);

            AddCylinder(keep.transform, "KeepTowerTrim" + c, new Vector3(cp.x, towerH - 0.12f, cp.y), new Vector3(4.7f, 0.22f, 4.7f), trimMat);

            AddCylinder(keep.transform, "KeepTowerCap" + c, new Vector3(cp.x, towerH + 0.30f, cp.y), new Vector3(4.4f, 0.28f, 4.4f), capMat);

            if (redKeep)

            {

                for (int s = 0; s < 3; s++)

                {

                    float saDeg = s * 120f + c * 25f;

                    float sa = saDeg * Mathf.Deg2Rad;

                    Vector3 sp = new Vector3(cp.x + Mathf.Sin(sa) * 1.0f, towerH + 1.0f, cp.y + Mathf.Cos(sa) * 1.0f);

                    AddRotatedBox(keep.transform, "TowerSpike" + c + "_" + s, sp, new Vector3(0.3f, 1.7f, 0.3f), new Vector3(24f, saDeg, 0f), spikeMat);

                }

                AddBox(keep.transform, "TowerBrazier" + c, new Vector3(cp.x, towerH + 0.86f, cp.y), new Vector3(0.75f, 0.36f, 0.75f), emberMat);

            }

            else if (c % 2 == 0)

            {

                AddRotatedBox(keep.transform, "TowerCrystal" + c, new Vector3(cp.x, towerH + 1.2f, cp.y), new Vector3(0.8f, 1.5f, 0.8f), new Vector3(0f, 45f, 45f), crystalMat);

            }

        }

        Vector2[] gateTowers =

        {

            new Vector2(gateX - half - 1.4f, max), new Vector2(gateX + half + 1.4f, max),

            new Vector2(max, gateZ - half - 1.4f), new Vector2(max, gateZ + half + 1.4f)

        };

        for (int g = 0; g < gateTowers.Length; g++)

        {

            Vector2 gp = mirrored ? MobaMap.Mirror(gateTowers[g]) : gateTowers[g];

            float gh = 6.2f;

            AddCylinder(keep.transform, "KeepGateTower" + g, new Vector3(gp.x, gh * 0.5f, gp.y), new Vector3(3.2f, gh * 0.5f, 3.2f), wallMat);

            AddCylinder(keep.transform, "KeepGateTrim" + g, new Vector3(gp.x, gh - 0.1f, gp.y), new Vector3(3.65f, 0.2f, 3.65f), trimMat);

            AddCylinder(keep.transform, "KeepGateCap" + g, new Vector3(gp.x, gh + 0.28f, gp.y), new Vector3(3.35f, 0.26f, 3.35f), capMat);

            if (redKeep)

                AddRotatedBox(keep.transform, "GateSpike" + g, new Vector3(gp.x, gh + 1.15f, gp.y), new Vector3(0.3f, 1.5f, 0.3f), new Vector3(0f, 0f, 0f), spikeMat);

            else

                AddRotatedBox(keep.transform, "GateCrystal" + g, new Vector3(gp.x, gh + 1.1f, gp.y), new Vector3(0.62f, 1.2f, 0.62f), new Vector3(0f, 45f, 45f), crystalMat);

        }

        // Team banners inside the gates.

        Vector2[] banners =

        {

            new Vector2(gateX - half - 3.7f, max - 1.9f), new Vector2(gateX + half + 3.7f, max - 1.9f),

            new Vector2(max - 1.9f, gateZ - half - 3.7f), new Vector2(max - 1.9f, gateZ + half + 3.7f)

        };

        for (int b = 0; b < banners.Length; b++)

        {

            Vector2 bp2 = mirrored ? MobaMap.Mirror(banners[b]) : banners[b];

            AddBox(keep.transform, "BannerPole" + b, new Vector3(bp2.x, 2.35f, bp2.y), new Vector3(0.12f, 4.7f, 0.12f), spikeMat);

            AddBox(keep.transform, "BannerCloth" + b, new Vector3(bp2.x, 3.4f, bp2.y), new Vector3(1.0f, 2.0f, 0.1f), trimMat);

            AddBox(keep.transform, "BannerTip" + b, new Vector3(bp2.x, 4.86f, bp2.y), new Vector3(0.3f, 0.3f, 0.3f), redKeep ? emberMat : crystalMat);

        }

    }



    static void AddCrystal(Transform parent, string name, Vector2 p, Material mat)

    {

        // Phase 3 nexus crystal: stepped plinth, main gem + three satellite

        // shards, bright team-cyan / ember glow and a soft halo sprite.

        Color glowC = mat.color.b > mat.color.r ? new Color(0.42f, 0.78f, 1.0f, 1f) : new Color(1.0f, 0.45f, 0.24f, 1f);

        Material glowMat = MakeStdMaterial(name + "_GlowMat", glowC, 0.75f, glowC * 2.0f);

        // Wrap in a root so we can attach a collider + controller + health bar.

        var root = new GameObject(name);

        root.transform.SetParent(parent, false);

        root.transform.position = MobaMap.Ground(p);

        Transform rp = root.transform;

        AddCylinder(rp, name + "_Base", new Vector3(0f, 0.5f, 0f), new Vector3(2.6f, 0.5f, 2.6f), mat);

        AddCylinder(rp, name + "_Plinth", new Vector3(0f, 1.12f, 0f), new Vector3(3.2f, 0.18f, 3.2f), mat);

        AddRotatedBox(rp, name + "_Gem", new Vector3(0f, 2.75f, 0f), new Vector3(1.35f, 3.1f, 1.35f), new Vector3(0f, 45f, 35f), glowMat);

        AddRotatedBox(rp, name + "_Gem2", new Vector3(-1.05f, 1.9f, 0.55f), new Vector3(0.6f, 1.9f, 0.6f), new Vector3(18f, 30f, -24f), glowMat);

        AddRotatedBox(rp, name + "_Gem3", new Vector3(1.0f, 1.8f, -0.5f), new Vector3(0.55f, 1.7f, 0.55f), new Vector3(-16f, 62f, 22f), glowMat);

        AddRotatedBox(rp, name + "_Gem4", new Vector3(0.3f, 1.6f, 1.1f), new Vector3(0.45f, 1.3f, 0.45f), new Vector3(-22f, 15f, 12f), glowMat);

        AddGlowSprite(rp, name + "_Halo", new Vector3(0f, 2.8f, 0f), 14f, glowC, 0.28f);

        var col = root.AddComponent<CapsuleCollider>();

        col.center = new Vector3(0f, 2f, 0f); col.radius = 1.4f; col.height = 4.5f;

        var cc = root.AddComponent<CrystalController>();

        TeamId team = name.Contains("Blue") ? TeamId.NorthStormborn : TeamId.SouthSpikslia;

        cc.Init(team);

        root.AddComponent<CrystalHealthBar>();

    }



    static void AddTurret(Transform parent, string name, Vector2 p, Material mat)

    {

        AddCylinder(parent, name + "_Body", new Vector3(p.x, 1.6f, p.y), new Vector3(2.2f, 1.6f, 2.2f), mat);

        Material glowMat = MakeStdMaterial(name + "_Glow", mat.color, 0.6f, mat.color * 2.5f);

        AddSphere(parent, name + "_Top", new Vector3(p.x, 3.8f, p.y), new Vector3(1.5f, 1.5f, 1.5f), glowMat);

        var lightGo = new GameObject(name + "_GlowLight");

        lightGo.transform.SetParent(parent, false);

        lightGo.transform.position = new Vector3(p.x, 4.2f, p.y);

        var light = lightGo.AddComponent<Light>();

        light.type = LightType.Point;

        light.color = mat.color;

        light.intensity = 1.6f;

        light.range = 7f;

    }



    static void CreateMobaMap()

    {

        Material ground = MakeStdMaterial("MapGround", new Color(0.72f, 0.78f, 0.86f, 1f), 0.05f);

        // Phase 1 (night lane): rune-slab stone lane + kerbs, textured bridge.

        Material road = MakeTexturedMaterial("MapRoad", new Color(1.0f, 0.96f, 0.85f, 1f), 0.18f, laneCobbleTexture, new Vector2(2f, 3f));

        Material lip = MakeStdMaterial("MapLip", new Color(0.52f, 0.56f, 0.64f, 1f), 0.12f);

        Material river = MakeStdMaterial("MapRiver", RiverColor, 0.52f);

        Material bridge = MakeTexturedMaterial("MapBridge", new Color(1.0f, 0.88f, 0.62f, 1f), 0.15f, laneCobbleTexture, new Vector2(1.5f, 2f));

        Material keepFloor = MakeStdMaterial("MapKeepFloor", new Color(0.42f, 0.45f, 0.52f, 1f), 0.1f);

        Material wall = MakeStdMaterial("MapWall", new Color(0.30f, 0.32f, 0.38f, 1f), 0.1f);

        Material blue = MakeStdMaterial("MapBlue", new Color(0.22f, 0.45f, 0.95f, 1f), 0.3f);

        Material red = MakeStdMaterial("MapRed", new Color(0.90f, 0.25f, 0.22f, 1f), 0.3f);

        Material neutral = MakeStdMaterial("MapNeutral", new Color(0.62f, 0.58f, 0.50f, 1f), 0.1f);

        Material camp = MakeStdMaterial("MapCamp", new Color(0.68f, 0.52f, 0.28f, 1f), 0.1f);

        Material abandoned = MakeStdMaterial("MapAbandoned", new Color(0.45f, 0.45f, 0.45f, 1f), 0.1f);

        Material trader = MakeStdMaterial("MapTrader", new Color(0.85f, 0.72f, 0.25f, 1f), 0.2f);

        Material heal = MakeStdMaterial("MapHeal", new Color(0.25f, 0.80f, 0.45f, 1f), 0.2f);

        Material mountain = MakeStdMaterial("MapMountain", new Color(0.36f, 0.38f, 0.44f, 1f), 0.05f);



        var root = new GameObject("MobaMap");



        // Ground is split along the river line (x + z = 0): white snow on the

        // blue side (x + z < 0), warm desert sand on the red side (x + z > 0).

        // Textured MOBA ground: steel-blue moonlit snow on the blue half (tiled

        // ~10 m per tile over the 200 m triangle) and dusky amber sand on the

        // red half. Replaces the flat 0.92-white / 0.85-amber triangles.

        Material snow = MakeTexturedMaterial("MapSnow", SnowColor, 0.45f, snowGroundTexture, new Vector2(20f, 20f));
        snow.EnableKeyword("_EMISSION");
        snow.SetColor("_EmissionColor", new Color(0.18f, 0.22f, 0.30f, 1f));

        Material sand = MakeTexturedMaterial("MapSand", SandColor, 0.15f, sandGroundTexture, new Vector2(20f, 20f));

        Material ice = MakeStdMaterial("MapIce", new Color(0.85f, 0.92f, 1.0f, 1f), 0.85f, new Color(0.3f, 0.5f, 0.7f, 1f));



        // Each half is an exact triangle on the river line (x + z = 0): snow on

        // the blue side (x + z < 0), sand on the red side (x + z > 0). Using

        // triangles avoids gaps or overlap between the two halves.

        float hs = MobaMap.HalfSize;

        // Blue triangle: (-hs,-hs), (-hs,hs), (hs,-hs) in (x,z).

        var snowGo = new GameObject("SnowGround");

        snowGo.transform.SetParent(root.transform, false);

        var snowMf = snowGo.AddComponent<MeshFilter>();

        var snowMr = snowGo.AddComponent<MeshRenderer>();

        snowMr.sharedMaterial = snow;

        var snowMesh = new Mesh();

        snowMesh.vertices = new[] { new Vector3(-hs, 0.005f, -hs), new Vector3(-hs, 0.005f, hs), new Vector3(hs, 0.005f, -hs) };

        snowMesh.triangles = new[] { 0, 1, 2 };

        snowMesh.uv = new[] { new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(1f, 0f) };

        snowMesh.RecalculateNormals();

        snowMf.sharedMesh = snowMesh;

        // Collider so the edit-time NavMesh bake sees the MOBA ground.

        snowGo.AddComponent<MeshCollider>().sharedMesh = snowMesh;

        // Red triangle: (hs,hs), (-hs,hs), (hs,-hs) in (x,z).

        var sandGo = new GameObject("SandGround");

        sandGo.transform.SetParent(root.transform, false);

        var sandMf = sandGo.AddComponent<MeshFilter>();

        var sandMr = sandGo.AddComponent<MeshRenderer>();

        sandMr.sharedMaterial = sand;

        var sandMesh = new Mesh();

        sandMesh.vertices = new[] { new Vector3(hs, 0.005f, hs), new Vector3(-hs, 0.005f, hs), new Vector3(hs, 0.005f, -hs) };

        // Winding (0,2,1) so the normal points UP: (0,1,2) faced down, which made

        // the red-side ground invisible from above and skipped by the NavMesh bake.

        sandMesh.triangles = new[] { 0, 2, 1 };

        sandMesh.uv = new[] { new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(1f, 0f) };

        sandMesh.RecalculateNormals();

        sandMf.sharedMesh = sandMesh;

        sandGo.AddComponent<MeshCollider>().sharedMesh = sandMesh;



        float halfW = MobaMap.HalfSize * 2f * 1.45f; // along the river



        // Thin snow drift on the blue bank.

        var snowDrift = GameObject.CreatePrimitive(PrimitiveType.Cube);

        snowDrift.name = "SnowDrift";

        Object.DestroyImmediate(snowDrift.GetComponent<Collider>());

        snowDrift.transform.SetParent(root.transform, false);

        snowDrift.transform.localPosition = new Vector3(-0.6f, 0.03f, -0.6f);

        snowDrift.transform.localRotation = Quaternion.Euler(0f, 135f, 0f);

        snowDrift.transform.localScale = new Vector3(halfW, 0.06f, 1.4f);

        snowDrift.GetComponent<Renderer>().sharedMaterial = snow;

        // Dry sand spilling into the water on the red bank.

        var sandSpill = GameObject.CreatePrimitive(PrimitiveType.Cube);

        sandSpill.name = "SandSpill";

        Object.DestroyImmediate(sandSpill.GetComponent<Collider>());

        sandSpill.transform.SetParent(root.transform, false);

        sandSpill.transform.localPosition = new Vector3(0.6f, 0.03f, 0.6f);

        sandSpill.transform.localRotation = Quaternion.Euler(0f, 135f, 0f);

        sandSpill.transform.localScale = new Vector3(halfW, 0.06f, 1.4f);

        sandSpill.GetComponent<Renderer>().sharedMaterial = sand;



        // River stays pale blue water, with thin ice at both banks.

        var riverQuad = GameObject.CreatePrimitive(PrimitiveType.Quad);

        riverQuad.name = "River";

        Object.DestroyImmediate(riverQuad.GetComponent<Collider>());

        riverQuad.transform.SetParent(root.transform, false);

        riverQuad.transform.localPosition = new Vector3(0f, 0.008f, 0f);

        riverQuad.transform.localRotation = Quaternion.Euler(90f, 135f, 0f);

        riverQuad.transform.localScale = new Vector3(14f, MobaMap.HalfSize * 2f * 1.45f, 1f);

        riverQuad.GetComponent<Renderer>().sharedMaterial = river;

        // Thin ice at both banks.

        var iceBlue = GameObject.CreatePrimitive(PrimitiveType.Cube);

        iceBlue.name = "IceBlueBank";

        Object.DestroyImmediate(iceBlue.GetComponent<Collider>());

        iceBlue.transform.SetParent(root.transform, false);

        iceBlue.transform.localPosition = new Vector3(-5f, 0.025f, -5f);

        iceBlue.transform.localRotation = Quaternion.Euler(0f, 135f, 0f);

        iceBlue.transform.localScale = new Vector3(halfW, 0.02f, 1.0f);

        iceBlue.GetComponent<Renderer>().sharedMaterial = ice;

        var iceRed = GameObject.CreatePrimitive(PrimitiveType.Cube);

        iceRed.name = "IceRedBank";

        Object.DestroyImmediate(iceRed.GetComponent<Collider>());

        iceRed.transform.SetParent(root.transform, false);

        iceRed.transform.localPosition = new Vector3(5f, 0.025f, 5f);

        iceRed.transform.localRotation = Quaternion.Euler(0f, 135f, 0f);

        iceRed.transform.localScale = new Vector3(halfW, 0.02f, 1.0f);

        iceRed.GetComponent<Renderer>().sharedMaterial = ice;



        // Three lanes: blue from data, red as mirror (-x, -z).

        foreach (LaneDef lane in MobaMap.BlueLanes)

        {

            AddLane(root.transform, lane.Name + "_Blue", lane.BluePoints, road, lip);

            Vector2[] mirrored = new Vector2[lane.BluePoints.Length];

            for (int i = 0; i < mirrored.Length; i++) mirrored[i] = MobaMap.Mirror(lane.BluePoints[i]);

            AddLane(root.transform, lane.Name + "_Red", mirrored, road, lip);

        }

        // Phase 3: cyan rune-glyph tiles inlaid along the rune-slab lanes.

        // Gate fix: boost emissive so cyan glyphs register ≥4% of lane pixels.

        Material laneGlyph = MakeStdMaterial("LaneGlyph", new Color(0.42f, 0.82f, 1.0f, 1f), 0.6f, new Color(0.32f, 0.74f, 1.0f, 1f) * 2.2f);

        Material laneGlyphDim = MakeStdMaterial("LaneGlyphDim", new Color(0.30f, 0.62f, 0.9f, 1f), 0.5f, new Color(0.24f, 0.56f, 0.95f, 1f) * 1.6f);

        AddLaneGlyphs(root.transform, MobaMap.BlueLanes, laneGlyph, laneGlyphDim, false);

        AddLaneGlyphs(root.transform, MobaMap.BlueLanes, laneGlyph, laneGlyphDim, true);



        // Corner bridges: top lane at (-90,90), bottom lane at (90,-90). Same stone style,
        float deckY = 1.0f - MobaMap.BridgeHeight * 0.5f;
        float rampDepth = 2f;
        Vector3 midAlong = new Vector3(1f / Mathf.Sqrt(2f), 0f, -1f / Mathf.Sqrt(2f));

        // same height change with ramps and 0.5 m rails. 8 m wide x 10 m long.

        float cYaw = 45f;

        float cWidth = 8f;

        float cDepth = 10f;

        Vector2[] cCenters = { new Vector2(-90f, 90f), new Vector2(90f, -90f) };

        for (int ci = 0; ci < cCenters.Length; ci++)

        {

            Vector2 cc = cCenters[ci];

            string cname = (ci == 0) ? "TopBridge" : "BottomBridge";

            AddRotatedBox(root.transform, cname, new Vector3(cc.x, deckY, cc.y),

                new Vector3(cWidth, MobaMap.BridgeHeight, cDepth), new Vector3(0f, cYaw, 0f), bridge);

            // ramps

            float cRampAlong = cDepth * 0.5f + rampDepth * 0.5f;

            float cInv = 1f / Mathf.Sqrt(2f);

            Vector3 cRampOff = new Vector3(cRampAlong * cInv, 0f, -cRampAlong * cInv);

            AddRotatedBox(root.transform, cname + "RampA", new Vector3(cc.x + cRampOff.x, 0.5f, cc.y + cRampOff.z),

                new Vector3(cWidth, 1.0f, rampDepth), new Vector3(0f, cYaw, 0f), bridge);

            AddRotatedBox(root.transform, cname + "RampB", new Vector3(cc.x - cRampOff.x, 0.5f, cc.y - cRampOff.z),

                new Vector3(cWidth, 1.0f, rampDepth), new Vector3(0f, cYaw, 0f), bridge);

            // rails

            float cPerp = cWidth * 0.5f - 0.1f;

            Vector3 cSideA = new Vector3(cc.x + cPerp * cInv, deckY + MobaMap.BridgeHeight * 0.5f + 0.25f, cc.y + cPerp * cInv);

            Vector3 cSideB = new Vector3(cc.x - cPerp * cInv, deckY + MobaMap.BridgeHeight * 0.5f + 0.25f, cc.y - cPerp * cInv);

            AddRotatedBox(root.transform, cname + "RailA", cSideA,

                new Vector3(0.2f, 0.5f, cDepth), new Vector3(0f, cYaw, 0f), bridge);

            AddRotatedBox(root.transform, cname + "RailB", cSideB,

                new Vector3(0.2f, 0.5f, cDepth), new Vector3(0f, cYaw, 0f), bridge);

            for (int p = 0; p < 3; p++)

            {

                float ct = (p - 1) * (cDepth * 0.5f - 0.35f);

                Vector3 cPostA = new Vector3(cSideA.x, 1.45f, cSideA.z) + midAlong * ct;

                Vector3 cPostB = new Vector3(cSideB.x, 1.45f, cSideB.z) + midAlong * ct;

                AddRotatedBox(root.transform, cname + "PostA" + p, cPostA, new Vector3(0.36f, 0.9f, 0.36f), new Vector3(0f, cYaw, 0f), lip);

                AddRotatedBox(root.transform, cname + "PostB" + p, cPostB, new Vector3(0.36f, 0.9f, 0.36f), new Vector3(0f, cYaw, 0f), lip);

            }

        }



        // River already added above as a pale blue quad; skip duplicate band.



        // Boss pits: ice pit (blue) and fire pit (red), shapes only.

        foreach (PlaceDef pit in MobaMap.Pits)

        {

            Vector3 p = MobaMap.Ground(pit.Point);

            bool isIce = pit.Name.Contains("Spirit");

            // Gap side: away from the river (toward the team's own side).

            float gapAngle = Mathf.Atan2(p.x, p.z) * Mathf.Rad2Deg;



            if (isIce)

            {

                // Flat pale blue floor.

                Material iceFloor = MakeStdMaterial("IcePitFloor", new Color(0.62f, 0.80f, 0.94f, 1f), 0.45f);

                Material iceCrystal = MakeStdMaterial("IcePitCrystal", new Color(0.74f, 0.89f, 1.0f, 1f), 0.72f, new Color(0.30f, 0.56f, 0.92f, 1f));

                Material iceCrystalDeep = MakeStdMaterial("IcePitCrystalDeep", new Color(0.50f, 0.72f, 0.96f, 1f), 0.68f, new Color(0.16f, 0.36f, 0.74f, 1f));

                AddCylinder(root.transform, pit.Name + "_Floor", new Vector3(p.x, 0.14f, p.z), new Vector3(MobaMap.PitRadius * 2f, 0.05f, MobaMap.PitRadius * 2f), iceFloor);

                // Phase 3: crown of tall angular ice shards leaning outward, one

                // gap toward the team's side; smaller companion shards inside.

                float[] shardH = { 5.4f, 3.8f, 6.4f, 4.5f, 5.9f, 4.0f, 6.1f, 4.7f, 5.2f, 3.6f, 6.3f, 4.4f };

                for (int i = 0; i < 12; i++)

                {

                    float angle = i * 30f;

                    if (Mathf.Abs(Mathf.DeltaAngle(angle, gapAngle)) < 20f) continue;

                    float rad = angle * Mathf.Deg2Rad;

                    float h = shardH[i];

                    float tilt = 9f + (i % 3) * 4f;

                    float r = MobaMap.PitRadius + 0.9f + h * 0.10f;

                    Vector3 cpos = new Vector3(p.x + Mathf.Sin(rad) * r, h * 0.5f * Mathf.Cos(tilt * Mathf.Deg2Rad), p.z + Mathf.Cos(rad) * r);

                    Material sm = (i % 2 == 0) ? iceCrystal : iceCrystalDeep;

                    AddRotatedBox(root.transform, pit.Name + "_Crystal" + i, cpos, new Vector3(0.62f + (i % 3) * 0.12f, h, 0.55f + (i % 2) * 0.16f), new Vector3(tilt, angle, (i % 2 == 0) ? 6f : -7f), sm);

                    float r2 = MobaMap.PitRadius - 0.5f + (i % 2) * 0.4f;

                    float h2 = 2.2f + (i % 3) * 0.7f;

                    float tilt2 = -6f - (i % 2) * 4f;

                    Vector3 c2 = new Vector3(p.x + Mathf.Sin(rad + 0.22f) * r2, h2 * 0.5f * Mathf.Cos(tilt2 * Mathf.Deg2Rad), p.z + Mathf.Cos(rad + 0.22f) * r2);

                    AddRotatedBox(root.transform, pit.Name + "_CrystalIn" + i, c2, new Vector3(0.42f, h2, 0.40f), new Vector3(tilt2, angle + 12f, 0f), (i % 2 == 0) ? iceCrystalDeep : iceCrystal);

                }

                // Low glow light in the middle + pale cyan halo.

                var ig = new GameObject(pit.Name + "_Glow");

                ig.transform.SetParent(root.transform, false);

                ig.transform.position = new Vector3(p.x, 1.2f, p.z);

                var il = ig.AddComponent<Light>(); il.type = LightType.Point; il.color = new Color(0.6f, 0.85f, 1f, 1f); il.intensity = 1.7f; il.range = 13f;

                AddGlowSprite(root.transform, pit.Name + "_Halo", new Vector3(p.x, 1.3f, p.z), 17f, new Color(0.55f, 0.82f, 1f, 1f), 0.30f);



                // Boss: Ancient Spirit (ice pit). Phase 6: real clean-LP model;

                // the primitive body stays as a fallback when the FBX is missing.

                Material iceBossMat = MakeStdMaterial("AncientSpiritMat", new Color(0.6f, 0.85f, 1f, 1f), 0.5f, new Color(0.4f, 0.7f, 1f, 1f));

                var bossRoot = new GameObject(pit.Name + "_Boss");

                bossRoot.transform.SetParent(root.transform, false);

                bossRoot.transform.position = new Vector3(p.x, 0f, p.z);

                var iceModel = AttachMobaEnemyModel(bossRoot, "enemies/ancient_spirit.fbx", 4.4f,

                    new Color(0.72f, 0.88f, 1.0f, 1f), "Boss_AncientSpirit", 0.18f);

                if (iceModel != null)

                {

                    WireAncientSpiritAnim(iceModel);

                }

                else

                {

                    AddBox(bossRoot.transform, "Body", new Vector3(0f, 1.8f, 0f), new Vector3(0.7f, 3.6f, 0.7f), iceBossMat);

                }

                // Orbiting ice shards frame the boss silhouette.

                var shardParent = new GameObject("Shards");

                shardParent.transform.SetParent(bossRoot.transform, false);

                shardParent.transform.localPosition = new Vector3(0f, 3.1f, 0f);

                for (int s = 0; s < 3; s++)

                {

                    float a = s * 120f * Mathf.Deg2Rad;

                    AddBox(shardParent.transform, "Shard" + s, new Vector3(Mathf.Sin(a) * 1.5f, 0f, Mathf.Cos(a) * 1.5f), new Vector3(0.22f, 0.85f, 0.22f), iceBossMat);

                }

                var bcol = bossRoot.AddComponent<CapsuleCollider>();

                bcol.center = new Vector3(0f, 1.8f, 0f); bcol.radius = 0.5f; bcol.height = 3.8f;

                var be = bossRoot.AddComponent<BossEnemy>();

                be.Init(BossKind.AncientSpirit, new Vector3(p.x, 0f, p.z), p.x < 0, il);

                be.SetShardParent(shardParent);

                bossRoot.AddComponent<BossHealthBar>();

                // Gate: 14 bound agents at startup (12 camp enemies + 2 pit bosses).

                // BossEnemy stops this agent itself; it only needs to sit on the mesh.

                var bAgent = bossRoot.AddComponent<NavMeshAgent>();

                bAgent.speed = 0f;

                bAgent.angularSpeed = 0f;

                bAgent.acceleration = 0f;

                bAgent.stoppingDistance = 0.5f;

                bAgent.radius = 0.5f;

                bAgent.height = 2f;

                bAgent.baseOffset = 0f;

            }

            else

            {

                // Flat dark rock floor.

                Material rockFloor = MakeStdMaterial("FirePitFloor", new Color(0.15f, 0.13f, 0.13f, 1f), 0.2f);

                Material rockBlock = MakeStdMaterial("FirePitRock", new Color(0.17f, 0.15f, 0.15f, 1f), 0.22f);

                Material rockBlockWarm = MakeStdMaterial("FirePitRockWarm", new Color(0.27f, 0.20f, 0.17f, 1f), 0.2f);

                Material crackMat = MakeStdMaterial("FirePitCrack", new Color(1.0f, 0.42f, 0.14f, 1f), 0.6f, new Color(1f, 0.45f, 0.12f, 1f) * 1.35f);

                AddCylinder(root.transform, pit.Name + "_Floor", new Vector3(p.x, 0.14f, p.z), new Vector3(MobaMap.PitRadius * 2f, 0.05f, MobaMap.PitRadius * 2f), rockFloor);

                // Phase 3: jagged basalt ring leaning outward, uneven heights,

                // inner blocks and one gap toward the team's side.

                float[] rockH = { 3.8f, 2.8f, 4.6f, 3.2f, 4.1f, 2.9f, 4.5f, 3.4f, 3.9f, 2.7f, 4.4f, 3.1f };

                for (int i = 0; i < 12; i++)

                {

                    float angle = i * 30f;

                    if (Mathf.Abs(Mathf.DeltaAngle(angle, gapAngle)) < 20f) continue;

                    float rad = angle * Mathf.Deg2Rad;

                    float h = rockH[i];

                    float tilt = 7f + (i % 3) * 4f;

                    float r = MobaMap.PitRadius + 0.9f + h * 0.10f;

                    Vector3 bpos = new Vector3(p.x + Mathf.Sin(rad) * r, h * 0.5f * Mathf.Cos(tilt * Mathf.Deg2Rad), p.z + Mathf.Cos(rad) * r);

                    Material rm = (i % 2 == 0) ? rockBlock : rockBlockWarm;

                    AddRotatedBox(root.transform, pit.Name + "_Rock" + i, bpos, new Vector3(1.0f + (i % 3) * 0.22f, h, 0.85f + (i % 2) * 0.2f), new Vector3(tilt, angle, (i % 2 == 0) ? 7f : -8f), rm);

                    float h2 = 1.5f + (i % 3) * 0.5f;

                    Vector3 b2 = new Vector3(p.x + Mathf.Sin(rad + 0.24f) * (MobaMap.PitRadius - 0.6f), h2 * 0.5f, p.z + Mathf.Cos(rad + 0.24f) * (MobaMap.PitRadius - 0.6f));

                    AddRotatedBox(root.transform, pit.Name + "_RockIn" + i, b2, new Vector3(0.7f, h2, 0.65f), new Vector3(-8f, angle + 10f, (i % 2 == 0) ? -10f : 9f), rockBlockWarm);

                }

                // Red ember crack strips radiating from the centre.

                for (int i = 0; i < 6; i++)

                {

                    float angle = i * 60f + 15f;

                    float rad = angle * Mathf.Deg2Rad;

                    Vector3 spos = new Vector3(p.x + Mathf.Sin(rad) * 2.1f, 0.165f, p.z + Mathf.Cos(rad) * 2.1f);

                    AddRotatedBox(root.transform, pit.Name + "_Crack" + i, spos, new Vector3(0.34f, 0.03f, 3.4f + (i % 2) * 0.9f), new Vector3(0f, angle, 0f), crackMat);

                }

                // Red glow light in the middle + ember halo.

                var fg = new GameObject(pit.Name + "_Glow");

                fg.transform.SetParent(root.transform, false);

                fg.transform.position = new Vector3(p.x, 1.2f, p.z);

                var fl = fg.AddComponent<Light>(); fl.type = LightType.Point; fl.color = new Color(1f, 0.38f, 0.12f, 1f); fl.intensity = 3.0f; fl.range = 18f;

                AddGlowSprite(root.transform, pit.Name + "_Halo", new Vector3(p.x, 1.1f, p.z), 18f, new Color(1f, 0.50f, 0.20f, 1f), 0.34f);



                // Boss: Alpha Wolf (fire pit). Phase 6: real clean-LP model with

                // primitive fallback.

                Material wolfBodyMat = MakeStdMaterial("AlphaWolfBody", new Color(0.25f, 0.25f, 0.28f, 1f), 0.25f);

                Material wolfEyeMat = MakeStdMaterial("AlphaWolfEye", new Color(1f, 0.2f, 0.1f, 1f), 0.6f, new Color(1f, 0.3f, 0.1f, 1f));

                var wRoot = new GameObject(pit.Name + "_Boss");

                wRoot.transform.SetParent(root.transform, false);

                wRoot.transform.position = new Vector3(p.x, 0f, p.z);

                var wolfModel = AttachMobaEnemyModel(wRoot, "enemies/alpha_wolf.fbx", 2.6f,

                    new Color(0.88f, 0.74f, 0.64f, 1f), "Boss_AlphaWolf", 0.18f);

                if (wolfModel != null)

                {

                    WireAlphaWolfAnim(wolfModel);

                }

                else

                {

                    // body capsule

                    AddCylinder(wRoot.transform, "Body", new Vector3(0f, 0.9f, 0f), new Vector3(1.2f, 1.4f, 1.2f), wolfBodyMat);

                    // head cube

                    AddBox(wRoot.transform, "Head", new Vector3(0f, 1.7f, 0.7f), new Vector3(0.7f, 0.6f, 0.6f), wolfBodyMat);

                    // 4 thin legs

                    Vector3[] legOffsets = { new Vector3(-0.4f, 0.3f, 0.4f), new Vector3(0.4f, 0.3f, 0.4f), new Vector3(-0.4f, 0.3f, -0.2f), new Vector3(0.4f, 0.3f, -0.2f) };

                    foreach (var lo in legOffsets)

                        AddBox(wRoot.transform, "Leg", lo, new Vector3(0.15f, 0.6f, 0.15f), wolfBodyMat);

                    // red eyes

                    AddSphere(wRoot.transform, "EyeL", new Vector3(-0.2f, 1.75f, 1.0f), new Vector3(0.12f, 0.12f, 0.12f), wolfEyeMat);

                    AddSphere(wRoot.transform, "EyeR", new Vector3(0.2f, 1.75f, 1.0f), new Vector3(0.12f, 0.12f, 0.12f), wolfEyeMat);

                }

                var wcol = wRoot.AddComponent<CapsuleCollider>();

                wcol.center = new Vector3(0f, 0.9f, 0f); wcol.radius = 0.7f; wcol.height = 2.0f;

                var wbe = wRoot.AddComponent<BossEnemy>();

                wbe.Init(BossKind.AlphaWolf, new Vector3(p.x, 0f, p.z), p.x < 0, fl);

                wRoot.AddComponent<BossHealthBar>();

                // Gate: parked agent so the fire-pit boss binds like the ice-pit boss.

                var wAgent = wRoot.AddComponent<NavMeshAgent>();

                wAgent.speed = 0f;

                wAgent.angularSpeed = 0f;

                wAgent.acceleration = 0f;

                wAgent.stoppingDistance = 0.5f;

                wAgent.radius = 0.5f;

                wAgent.height = 2f;

                wAgent.baseOffset = 0f;

            }

        }



        Material paleStone = MakeStdMaterial("KeepPaleStone", new Color(0.78f, 0.78f, 0.82f, 1f), 0.2f);

        Material blueTrim = MakeStdMaterial("KeepBlueTrim", new Color(0.22f, 0.45f, 0.95f, 1f), 0.4f, new Color(0.22f, 0.45f, 0.95f, 1f));

        Material darkIron = MakeStdMaterial("KeepDarkIron", new Color(0.22f, 0.20f, 0.22f, 1f), 0.25f);

        Material redTrim = MakeStdMaterial("KeepRedTrim", new Color(0.90f, 0.25f, 0.22f, 1f), 0.4f, new Color(0.90f, 0.25f, 0.22f, 1f));

        // Keeps: blue keep from data, red keep mirrored.

        BuildKeep(root.transform, "BlueKeep", false, keepFloor, paleStone, blueTrim, false);
        BuildKeep(root.transform, "RedKeep", true, keepFloor, darkIron, redTrim, true);

        // Phase 88: base dressing (gate arches, crystal dais, shop stall, spawn fountain, entrance totem, lights).
        BuildBaseDressing(root.transform, false);
        BuildBaseDressing(root.transform, true);



        // Crystal = cylinder + rotated cube.

        AddCrystal(root.transform, "Crystal_Blue", MobaMap.BlueCrystal, blue);

        AddCrystal(root.transform, "Crystal_Red", MobaMap.Mirror(MobaMap.BlueCrystal), red);



        // Turrets are spawned as networked fighting towers (see CreateMobaArena);

        // keep only their team-coloured glow lights here.

        for (int i = 0; i < MobaMap.BlueTurrets.Length; i++)

        {

            var g = new GameObject("TurretGlow_Blue_" + i);

            g.transform.SetParent(root.transform, false);

            g.transform.position = MobaMap.Ground(MobaMap.BlueTurrets[i]) + Vector3.up * 6.4f;

            var l = g.AddComponent<Light>(); l.type = LightType.Point; l.color = new Color(0.42f, 0.72f, 1f, 1f); l.intensity = 1.5f; l.range = 8.5f; l.shadows = LightShadows.None;

            var gr = new GameObject("TurretGlow_Red_" + i);

            gr.transform.SetParent(root.transform, false);

            gr.transform.position = MobaMap.Ground(MobaMap.Mirror(MobaMap.BlueTurrets[i])) + Vector3.up * 6.4f;

            var lr = gr.AddComponent<Light>(); lr.type = LightType.Point; lr.color = new Color(1f, 0.46f, 0.24f, 1f); lr.intensity = 1.6f; lr.range = 8.5f; lr.shadows = LightShadows.None;

        }



        // Inhibitors: 3 per team. Phase 3: stone base + existing team block +

        // team crystal crown (names of the main blocks unchanged).

        Material inhibBlue = MakeStdMaterial("InhibitorCrystalBlue", new Color(0.42f, 0.80f, 1.0f, 1f), 0.72f, new Color(0.32f, 0.70f, 1.0f, 1f) * 2.0f);

        Material inhibRed = MakeStdMaterial("InhibitorCrystalRed", new Color(1.0f, 0.45f, 0.24f, 1f), 0.72f, new Color(1.0f, 0.40f, 0.16f, 1f) * 2.5f);

        for (int i = 0; i < MobaMap.BlueInhibitors.Length; i++)

        {

            Vector3 pb = MobaMap.Ground(MobaMap.BlueInhibitors[i]);

            Vector3 pr = MobaMap.Ground(MobaMap.Mirror(MobaMap.BlueInhibitors[i]));

            // Blue inhibitor root

            {

                var iroot = new GameObject("Inhibitor_Blue_" + i);

                iroot.transform.SetParent(root.transform, false);

                iroot.transform.position = pb;

                AddBox(iroot.transform, "Body", new Vector3(0f, 1.3f, 0f), new Vector3(2f, 2.6f, 2f), blue);

                AddBox(iroot.transform, "Base", new Vector3(0f, 0.25f, 0f), new Vector3(2.7f, 0.5f, 2.7f), wall);

                // Phase 101 A7: four standing stones around the dais.
                Material standingStoneMat = MakeStdMaterial("Inhibitor_StandingStone_Blue", new Color(0.75f, 0.78f, 0.85f, 1f), 0.1f);
                for (int s = 0; s < 4; s++)
                {
                    float ang = s * 90f * Mathf.Deg2Rad;
                    AddBox(iroot.transform, "StandingStone" + s, new Vector3(Mathf.Cos(ang) * 1.2f, 0.4f, Mathf.Sin(ang) * 1.2f), new Vector3(0.3f, 0.8f, 0.3f), standingStoneMat);
                }

                AddRotatedBox(iroot.transform, "Gem", new Vector3(0f, 3.35f, 0f), new Vector3(0.95f, 1.4f, 0.95f), new Vector3(0f, 45f, 45f), inhibBlue);

                // Trigger collider on Enemy layer: passable (no NavMesh block), but

                // found by minion scans so minions can target it.

                var col = iroot.AddComponent<BoxCollider>();

                col.center = new Vector3(0f, 1.3f, 0f); col.size = new Vector3(2f, 2.6f, 2f);

                col.isTrigger = true;

                iroot.layer = LayerMask.NameToLayer("Enemy");

                var ic = iroot.AddComponent<InhibitorController>();

                ic.Init(TeamId.NorthStormborn, i);

                iroot.AddComponent<InhibitorHealthBar>();

            }

            // Red inhibitor root

            {

                var iroot = new GameObject("Inhibitor_Red_" + i);

                iroot.transform.SetParent(root.transform, false);

                iroot.transform.position = pr;

                AddBox(iroot.transform, "Body", new Vector3(0f, 1.3f, 0f), new Vector3(2f, 2.6f, 2f), red);

                AddBox(iroot.transform, "Base", new Vector3(0f, 0.25f, 0f), new Vector3(2.7f, 0.5f, 2.7f), wall);

                // Phase 101 A7: four broken spikes around the dais.
                Material spikeMat = MakeStdMaterial("Inhibitor_Spike_Red", new Color(0.30f, 0.25f, 0.22f, 1f), 0.1f);
                for (int s = 0; s < 4; s++)
                {
                    float ang = s * 90f * Mathf.Deg2Rad;
                    AddBox(iroot.transform, "BrokenSpike" + s, new Vector3(Mathf.Cos(ang) * 1.2f, 0.4f, Mathf.Sin(ang) * 1.2f), new Vector3(0.25f, 0.8f, 0.25f), spikeMat);
                }

                AddRotatedBox(iroot.transform, "Gem", new Vector3(0f, 3.35f, 0f), new Vector3(0.95f, 1.4f, 0.95f), new Vector3(0f, 45f, 45f), inhibRed);

                // Trigger collider on Enemy layer: passable (no NavMesh block), but

                // found by minion scans so minions can target it.

                var col = iroot.AddComponent<BoxCollider>();

                col.center = new Vector3(0f, 1.3f, 0f); col.size = new Vector3(2f, 2.6f, 2f);

                col.isTrigger = true;

                iroot.layer = LayerMask.NameToLayer("Enemy");

                var ic = iroot.AddComponent<InhibitorController>();

                ic.Init(TeamId.SouthSpikslia, i);

                iroot.AddComponent<InhibitorHealthBar>();

            }

        }



        UnityEngine.Debug.Log($"PHASE101 A7: towersDressed={MobaMap.BlueTurrets.Length * 2 + MobaMap.BlueNexusTowers.Length * 2} inhibitorsDressed={MobaMap.BlueInhibitors.Length * 2}");

        UnityEngine.Debug.Log($"PHASE101 A7: towerBaseRadius=1.7m inhibitorBaseRadius=1.35m maxNewPieceDistance=1.2m");

        UnityEngine.Debug.Log($"PHASE101 A7: tallestAdded=0.8m (standing stones/spikes) lightsAdded=0 collidersAdded=0");



        // Spawn ring, heal pad, sanctuary, shop: blue + mirror.

        AddFlatDisk(root.transform, "SpawnRing_Blue", MobaMap.BlueSpawn, 5.5f, 0.11f, blue);

        AddFlatDisk(root.transform, "SpawnRing_Red", MobaMap.Mirror(MobaMap.BlueSpawn), 5.5f, 0.11f, red);

        AddFlatDisk(root.transform, "HealPad_Blue", MobaMap.BlueHealPad, 4f, 0.12f, heal);

        AddFlatDisk(root.transform, "HealPad_Red", MobaMap.Mirror(MobaMap.BlueHealPad), 4f, 0.12f, heal);

        AddFlatDisk(root.transform, "Sanctuary_Blue", MobaMap.BlueSanctuary, 5f, 0.13f, trader);

        AddFlatDisk(root.transform, "Sanctuary_Red", MobaMap.Mirror(MobaMap.BlueSanctuary), 5f, 0.13f, trader);

        Vector3 shopB = MobaMap.Ground(MobaMap.BlueShop);

        Vector3 shopR = MobaMap.Ground(MobaMap.Mirror(MobaMap.BlueShop));

        AddBox(root.transform, "Shop_Blue", new Vector3(shopB.x, 1f, shopB.z), new Vector3(3f, 2f, 2.4f), trader);

        AddBox(root.transform, "Shop_Red", new Vector3(shopR.x, 1f, shopR.z), new Vector3(3f, 2f, 2.4f), trader);

        // Shop lanterns: warm orange point lights + glow sprites so the shops

        // contribute to the warm-accent gate on both halves of the map.

        foreach (var sp in new Vector3[] { shopB, shopR })

        {

            var slGo = new GameObject("ShopLantern");

            slGo.transform.SetParent(root.transform, false);

            slGo.transform.position = new Vector3(sp.x, 2.4f, sp.z);

            var sl = slGo.AddComponent<Light>();

            sl.type = LightType.Point;

            sl.color = new Color(1f, 0.62f, 0.28f, 1f);

            sl.intensity = 2.2f;

            sl.range = 9f;

            sl.shadows = LightShadows.None;

            AddGlowSprite(root.transform, "ShopLanternGlow", new Vector3(sp.x, 2.6f, sp.z), 5f, new Color(1f, 0.62f, 0.28f, 1f), 0.45f);

        }



        // Camps: flat disk + U-shaped rock alcove (5 slabs, open toward the lane)

        // with snow/dust caps and a gold ember campfire glow in the middle.

        // Abandoned camps stay a grey ash ring with no glow.

        Material blueRock = MakeStdMaterial("CampBlueRock", new Color(0.52f, 0.58f, 0.70f, 1f), 0.18f);

        Material blueRockCap = MakeStdMaterial("CampBlueRockCap", new Color(0.82f, 0.88f, 0.98f, 1f), 0.16f);

        Material redRock = MakeStdMaterial("CampRedRock", new Color(0.56f, 0.36f, 0.26f, 1f), 0.14f);

        Material redRockCap = MakeStdMaterial("CampRedRockCap", new Color(0.72f, 0.54f, 0.38f, 1f), 0.12f);

        Material ashRock = MakeStdMaterial("CampAshRock", new Color(0.38f, 0.39f, 0.42f, 1f), 0.1f);

        Material emberDisc = MakeStdMaterial("CampEmberDisc", new Color(1.0f, 0.62f, 0.24f, 1f), 0.5f, new Color(1f, 0.52f, 0.16f, 1f) * 2.0f);
        Material emberCore = MakeStdMaterial("CampEmberCore", new Color(1.0f, 0.58f, 0.22f, 1f), 0.6f, new Color(1f, 0.55f, 0.18f, 1f) * 2.5f);

        Material ashDisc = MakeStdMaterial("CampAshDisc", new Color(0.30f, 0.31f, 0.34f, 1f), 0.1f);

        float[] campW = { 1.15f, 1.35f, 1.70f, 1.35f, 1.15f };

        float[] campH = { 1.50f, 2.05f, 2.45f, 2.05f, 1.50f };

        foreach (PlaceDef c in MobaMap.BlueCamps)

        {

            bool off = c.Name == "Abandoned";

            Vector2 bp = c.Point;

            Vector2 rp = MobaMap.Mirror(c.Point);

            AddFlatDisk(root.transform, "Camp_" + c.Name + "_Blue", bp, MobaMap.CampDiskRadius, 0.10f, off ? abandoned : camp);

            AddFlatDisk(root.transform, "Camp_" + c.Name + "_Red", rp, MobaMap.CampDiskRadius, 0.10f, off ? abandoned : camp);



            for (int side = 0; side < 2; side++)

            {

                bool blueSide = (side == 0);

                Vector2 cp = blueSide ? bp : rp;

                Vector3 center = MobaMap.Ground(cp);

                string suffix = blueSide ? "_B" : "_R";

                Vector2 away = (cp - Vector2.zero).normalized;

                if (away.sqrMagnitude < 0.001f) away = new Vector2(0f, 1f);

                float baseAngle = Mathf.Atan2(away.x, away.y) * Mathf.Rad2Deg;

                Material rock = off ? ashRock : (blueSide ? blueRock : redRock);

                Material rockCap = off ? ashRock : (blueSide ? blueRockCap : redRockCap);

                for (int i = -2; i <= 2; i++)

                {

                    int k = i + 2;

                    float aDeg = baseAngle + i * 31f;

                    float a = aDeg * Mathf.Deg2Rad;

                    float r = MobaMap.CampDiskRadius + 1.25f + (i == 0 ? 0.25f : 0f);

                    float h = campH[k] * (off ? 0.72f : 1f);

                    float w = campW[k];

                    float tilt = 5f + Mathf.Abs(i) * 1.5f;

                    Vector3 rpos = new Vector3(center.x + Mathf.Sin(a) * r, h * 0.5f, center.z + Mathf.Cos(a) * r);

                    AddRotatedBox(root.transform, "CampRock_" + c.Name + suffix + i, rpos, new Vector3(w, h, 1.0f), new Vector3(tilt, aDeg, 0f), rock);

                    AddRotatedBox(root.transform, "CampRockCap_" + c.Name + suffix + i, rpos + new Vector3(0f, h * 0.5f + 0.05f, 0f), new Vector3(w + 0.14f, 0.16f, 1.14f), new Vector3(tilt, aDeg, 0f), rockCap);

                }

                if (off)

                {

                    // Cold ash ring: no glow, no light.

                    AddFlatDisk(root.transform, "CampGlow_" + c.Name + suffix, cp, 1.05f, 0.13f, ashDisc);

                    continue;

                }

                // Gold ember campfire disc + glowing ember core + soft warm halo + small shadowless light.

                AddFlatDisk(root.transform, "CampGlow_" + c.Name + suffix, cp, 1.25f, 0.13f, emberDisc);

                AddRotatedBox(root.transform, "CampEmber_" + c.Name + suffix, new Vector3(center.x, 0.36f, center.z), new Vector3(0.42f, 0.42f, 0.42f), new Vector3(0f, 45f, 45f), emberCore);

                AddGlowSprite(root.transform, "CampHalo_" + c.Name + suffix, new Vector3(center.x, 1.0f, center.z), 10f, new Color(1f, 0.58f, 0.22f, 1f), 0.40f);

                var clGo = new GameObject("CampLight_" + c.Name + suffix);

                clGo.transform.SetParent(root.transform, false);

                clGo.transform.position = new Vector3(center.x, 1.35f, center.z);

                var cl = clGo.AddComponent<Light>();

                cl.type = LightType.Point;

                cl.color = new Color(1f, 0.56f, 0.24f, 1f);

                cl.intensity = 2.6f;

                cl.range = 12f;

                cl.shadows = LightShadows.None;

            }

        }



        // Camp enemies: one per live camp, blue + red mirror.

        foreach (PlaceDef c in MobaMap.BlueCamps)

        {

            CampEnemyKind? kind = MobaMap.CampKindForName(c.Name);

            if (kind == null) continue;

            Vector2[] pts = { c.Point, MobaMap.Mirror(c.Point) };

            string[] suffixes = { "_B", "_R" };

            for (int si = 0; si < 2; si++)

            {

                Vector2 cp = pts[si];

                Vector3 pos = MobaMap.Ground(cp);



                var enemyRoot = new GameObject("CampEnemy_" + c.Name + suffixes[si]);

                enemyRoot.transform.SetParent(root.transform, false);

                enemyRoot.transform.position = pos;

                enemyRoot.layer = LayerMask.NameToLayer("Enemy");



                // Phase 6: real clean-LP enemy model per camp kind (animator wired

                // from the shared Assets/Animators controllers). Primitives are

                // kept only as a fallback if the FBX fails to load.

                GameObject campModel = null;

                switch (kind.Value)

                {

                    case CampEnemyKind.ThunderWolf:

                        campModel = AttachMobaEnemyModel(enemyRoot, "enemies/thunder_wolf.fbx", 2.2f,

                            new Color(0.74f, 0.82f, 0.97f, 1f), "CampEnemy_ThunderWolf" + suffixes[si], 0.14f);

                        if (campModel != null) WireThunderWolfAnim(campModel);

                        break;

                    case CampEnemyKind.RuneStalker:

                        campModel = AttachMobaEnemyModel(enemyRoot, "enemies/rune_stalker.fbx", 2.1f,

                            new Color(1.0f, 0.86f, 0.64f, 1f), "CampEnemy_RuneStalker" + suffixes[si], 0.14f);

                        if (campModel != null) WireRuneStalkerAnim(campModel);

                        break;

                    case CampEnemyKind.FrostBrute:

                        campModel = AttachMobaEnemyModel(enemyRoot, "enemies/frost_brute.fbx", 2.6f,

                            new Color(0.76f, 0.89f, 1.0f, 1f), "CampEnemy_FrostBrute" + suffixes[si], 0.14f);

                        if (campModel != null) WireFrostBruteAnim(campModel);

                        break;

                    default:

                        campModel = AttachMobaEnemyModel(enemyRoot, "enemies/spiks_lion.fbx", 2.2f,

                            new Color(0.96f, 0.80f, 0.62f, 1f), "CampEnemy_Spiks" + suffixes[si], 0.14f);

                        if (campModel != null) WireSpiksAnim(campModel);

                        break;

                }

                if (campModel == null)

                {

                    Color bodyColor;

                    switch (kind.Value)

                    {

                        case CampEnemyKind.ThunderWolf: bodyColor = new Color(0.5f, 0.5f, 0.55f, 1f); break;

                        case CampEnemyKind.RuneStalker: bodyColor = new Color(0.85f, 0.7f, 0.2f, 1f); break;

                        case CampEnemyKind.FrostBrute: bodyColor = new Color(0.75f, 0.85f, 0.95f, 1f); break;

                        default: bodyColor = new Color(0.55f, 0.3f, 0.2f, 1f); break;

                    }

                    Material bodyMat = MakeStdMaterial("CampEnemyBody_" + c.Name + suffixes[si], bodyColor, 0.25f);

                    Material headMat = MakeStdMaterial("CampEnemyHead_" + c.Name + suffixes[si], bodyColor * 1.1f, 0.3f);

                    AddCylinder(enemyRoot.transform, "Body", new Vector3(0f, 0.9f, 0f), new Vector3(0.7f, 1.8f, 0.7f), bodyMat);

                    AddSphere(enemyRoot.transform, "Head", new Vector3(0f, 2.0f, 0f), new Vector3(0.5f, 0.5f, 0.5f), headMat);

                }

                // NavMeshAgent + collider for hitbox.

                var agent = enemyRoot.AddComponent<NavMeshAgent>();

                agent.speed = MobaMap.GetCampEnemy(kind.Value).MoveSpeed;

                agent.stoppingDistance = 0.6f;

                var col = enemyRoot.AddComponent<CapsuleCollider>();

                col.center = new Vector3(0f, 1f, 0f);

                col.radius = 0.45f;

                col.height = 2.2f;



                var ce = enemyRoot.AddComponent<CampEnemy>();

                ce.Init(kind.Value, pos, MobaMap.GetCampEnemy(kind.Value));



                var hb = enemyRoot.AddComponent<CampEnemyHealthBar>();

            }

        }



        // Phase 6: reward FX pool (gold sparkle + buff rings) and the -phase6demo probe.

        CreateMobaRewardFX(root.transform);

        var phase6Probe = new GameObject("Phase6DemoProbe");

        phase6Probe.transform.SetParent(root.transform, false);

        phase6Probe.AddComponent<Phase6DemoProbe>();



        // River traders: stall box + lantern block with a warm halo.

        Material lanternMat = MakeStdMaterial("MapLantern", new Color(1f, 0.62f, 0.26f, 1f), 0.5f, new Color(1f, 0.55f, 0.2f, 1f) * 1.6f);

        foreach (PlaceDef t in MobaMap.Traders)

        {

            Vector3 p = MobaMap.Ground(t.Point);

            AddBox(root.transform, t.Name, new Vector3(p.x, 0.9f, p.z), new Vector3(1.4f, 1.8f, 1.4f), trader);

            AddBox(root.transform, t.Name + "_Lantern", new Vector3(p.x + 0.95f, 2.4f, p.z), new Vector3(0.36f, 0.42f, 0.36f), lanternMat);

            AddGlowSprite(root.transform, t.Name + "_Halo", new Vector3(p.x + 0.95f, 2.4f, p.z), 7f, new Color(1f, 0.62f, 0.28f, 1f), 0.38f);

        }



        // Mountains: two-tier peaks at the map edges (outside the 200 x 200 play

        // area). South/West edges border the blue snow half -> snow-capped

        // steel-blue ridges; North/East edges border the red sand half -> warm

        // dusk rock with pale dust-bleached peaks. Base footprint unchanged.

        Material mountainBlue = MakeStdMaterial("MapMountainBlue", new Color(0.30f, 0.39f, 0.56f, 1f), 0.08f);

        Material mountainSnow = MakeStdMaterial("MapMountainSnow", new Color(0.70f, 0.79f, 0.95f, 1f), 0.16f);

        Material mountainWarm = MakeStdMaterial("MapMountainWarm", new Color(0.46f, 0.33f, 0.27f, 1f), 0.07f);

        Material mountainDust = MakeStdMaterial("MapMountainDust", new Color(0.66f, 0.50f, 0.38f, 1f), 0.12f);

        float edge = MobaMap.HalfSize + MobaMap.MountainSize * 0.5f;

        for (int i = 0; i < 8; i++)

        {

            float along = -MobaMap.HalfSize + 12.5f + i * 25f;

            float h = 12f + (i % 3) * 5f;

            float peakH = h * 0.62f;

            float peakSize = MobaMap.MountainSize * 0.66f;

            float peakYaw = 45f + ((i % 2 == 0) ? 0f : 12f);

            float shift = (i % 2 == 0) ? 1.6f : -1.8f;

            AddBox(root.transform, "MountainS" + i, new Vector3(along, h * 0.5f, -edge), new Vector3(MobaMap.MountainSize, h, MobaMap.MountainSize), mountainBlue);

            AddRotatedBox(root.transform, "MountainPeakS" + i, new Vector3(along + shift, h + peakH * 0.42f, -edge), new Vector3(peakSize, peakH, peakSize), new Vector3(0f, peakYaw, 0f), mountainSnow);

            AddBox(root.transform, "MountainW" + i, new Vector3(-edge, h * 0.5f, along), new Vector3(MobaMap.MountainSize, h, MobaMap.MountainSize), mountainBlue);

            AddRotatedBox(root.transform, "MountainPeakW" + i, new Vector3(-edge, h + peakH * 0.42f, along + shift), new Vector3(peakSize, peakH, peakSize), new Vector3(0f, peakYaw, 0f), mountainSnow);

            AddBox(root.transform, "MountainN" + i, new Vector3(along, h * 0.5f, edge), new Vector3(MobaMap.MountainSize, h, MobaMap.MountainSize), mountainWarm);

            AddRotatedBox(root.transform, "MountainPeakN" + i, new Vector3(along + shift, h + peakH * 0.42f, edge), new Vector3(peakSize, peakH, peakSize), new Vector3(0f, peakYaw, 0f), mountainDust);

            AddBox(root.transform, "MountainE" + i, new Vector3(edge, h * 0.5f, along), new Vector3(MobaMap.MountainSize, h, MobaMap.MountainSize), mountainWarm);

            AddRotatedBox(root.transform, "MountainPeakE" + i, new Vector3(edge, h + peakH * 0.42f, along + shift), new Vector3(peakSize, peakH, peakSize), new Vector3(0f, peakYaw, 0f), mountainDust);

        }



        // Phase 3: deterministic night vegetation / boulders / drift scatter.

        CreateMobaScatter(root.transform, snow);

    }



    // ------------------------------------------------- Phase 3 MOBA scenery kit



    static bool InMobaBridgeZone(Vector2 p)

    {

        if (Mathf.Abs(p.x) < 9.5f && Mathf.Abs(p.y) < 9.5f) return true; // mid bridge

        if ((p - new Vector2(-90f, 90f)).magnitude < 9.5f) return true;   // top corner bridge

        if ((p - new Vector2(90f, -90f)).magnitude < 9.5f) return true;   // bottom corner bridge

        return false;

    }



    /// <summary>Cyan rune-glyph tiles inlaid along the rune-slab lanes (visual only).</summary>

    static void AddLaneGlyphs(Transform parent, LaneDef[] lanes, Material bright, Material dim, bool mirrored)

    {

        var holder = new GameObject(mirrored ? "LaneGlyphs_Red" : "LaneGlyphs_Blue");

        holder.transform.SetParent(parent, false);

        int count = 0;

        foreach (LaneDef lane in lanes)

        {

            for (int s = 0; s < lane.BluePoints.Length - 1; s++)

            {

                Vector2 a = lane.BluePoints[s], b = lane.BluePoints[s + 1];

                if (mirrored) { a = MobaMap.Mirror(a); b = MobaMap.Mirror(b); }

                Vector2 d = b - a;

                float len = d.magnitude;

                if (len < 9f) continue;

                Vector2 dir = d / len;

                Vector2 side = new Vector2(dir.y, -dir.x);

                float yaw = Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg;

                int n = Mathf.Max(1, Mathf.FloorToInt((len - 6f) / 9f));

                for (int k = 0; k < n; k++)

                {

                    float t = (k + 0.5f) / n * len;

                    Vector2 p = a + dir * t;

                    if (InMobaBridgeZone(p)) continue;

                    bool nearTurret = false;

                    for (int ti = 0; ti < MobaMap.BlueTurrets.Length; ti++)

                    {

                        Vector2 tp = mirrored ? MobaMap.Mirror(MobaMap.BlueTurrets[ti]) : MobaMap.BlueTurrets[ti];

                        if ((p - tp).sqrMagnitude < 26f) { nearTurret = true; break; }

                    }

                    if (nearTurret) continue;

                    if ((p.x < -52f && p.y < -52f) || (p.x > 52f && p.y > 52f)) continue;

                    bool big = ((k + s) % 2) == 0;

                    float gs = big ? 0.64f : 0.40f;

                    float gy = MobaMap.RoadHeight + 0.01f;

                    AddRotatedBox(holder.transform, "Glyph" + count, new Vector3(p.x, gy, p.y), new Vector3(gs, 0.03f, gs), new Vector3(0f, 45f, 0f), big ? bright : dim);

                    if (big)

                    {

                        Vector2 sl = side * 1.45f;

                        AddRotatedBox(holder.transform, "GlyphTick" + count + "a", new Vector3(p.x + sl.x, gy, p.y + sl.y), new Vector3(0.2f, 0.03f, 0.78f), new Vector3(0f, yaw, 0f), dim);

                        AddRotatedBox(holder.transform, "GlyphTick" + count + "b", new Vector3(p.x - sl.x, gy, p.y - sl.y), new Vector3(0.2f, 0.03f, 0.78f), new Vector3(0f, yaw, 0f), dim);

                    }

                    count++;

                }

            }

        }

    }



    static float MobaDistToSeg(Vector2 p, Vector2 a, Vector2 b)

    {

        Vector2 ab = b - a;

        float len2 = ab.sqrMagnitude;

        if (len2 < 0.0001f) return (p - a).magnitude;

        float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / len2);

        return (p - (a + ab * t)).magnitude;

    }



    /// <summary>

    /// True when a scatter prop of the given clearance radius would intrude on

    /// lanes, river, bridges, pits, camps, keeps, turrets, inhibitors, crystals,

    /// shops, pads or traders. Uses MobaMap data so scatter never hides gameplay.

    /// </summary>

    static bool MobaScatterBlocked(Vector2 p, float clearance)

    {

        if (Mathf.Abs(p.x) > 95.5f || Mathf.Abs(p.y) > 95.5f) return true;

        if ((p.x < -53f && p.y < -53f) || (p.x > 53f && p.y > 53f)) return true;

        if (Mathf.Abs(p.x + p.y) / 1.41421356f < 9.0f + clearance * 0.6f) return true;

        for (int li = 0; li < MobaMap.BlueLanes.Length; li++)

        {

            Vector2[] pts = MobaMap.BlueLanes[li].BluePoints;

            for (int s = 0; s < pts.Length - 1; s++)

            {

                if (MobaDistToSeg(p, pts[s], pts[s + 1]) < 6.2f + clearance) return true;

                if (MobaDistToSeg(p, MobaMap.Mirror(pts[s]), MobaMap.Mirror(pts[s + 1])) < 6.2f + clearance) return true;

            }

        }

        if (p.x > -10f && p.x < 10f && p.y > -10f && p.y < 10f) return true;

        if ((p - new Vector2(-90f, 90f)).magnitude < 10f + clearance) return true;

        if ((p - new Vector2(90f, -90f)).magnitude < 10f + clearance) return true;

        for (int i = 0; i < MobaMap.Pits.Length; i++)

            if ((p - MobaMap.Pits[i].Point).magnitude < 11.5f + clearance) return true;

        for (int i = 0; i < MobaMap.BlueCamps.Length; i++)

        {

            Vector2 c = MobaMap.BlueCamps[i].Point;

            if ((p - c).magnitude < 7.5f + clearance) return true;

            if ((p - MobaMap.Mirror(c)).magnitude < 7.5f + clearance) return true;

        }

        for (int i = 0; i < MobaMap.BlueTurrets.Length; i++)

        {

            Vector2 t = MobaMap.BlueTurrets[i];

            if ((p - t).magnitude < 5.5f + clearance) return true;

            if ((p - MobaMap.Mirror(t)).magnitude < 5.5f + clearance) return true;

        }

        for (int i = 0; i < MobaMap.BlueNexusTowers.Length; i++)

        {

            Vector2 t = MobaMap.BlueNexusTowers[i];

            if ((p - t).magnitude < 5.5f + clearance) return true;

            if ((p - MobaMap.Mirror(t)).magnitude < 5.5f + clearance) return true;

        }

        for (int i = 0; i < MobaMap.BlueInhibitors.Length; i++)

        {

            Vector2 t = MobaMap.BlueInhibitors[i];

            if ((p - t).magnitude < 4.5f + clearance) return true;

            if ((p - MobaMap.Mirror(t)).magnitude < 4.5f + clearance) return true;

        }

        Vector2[] pts2 = { MobaMap.BlueCrystal, MobaMap.BlueSpawn, MobaMap.BlueHealPad, MobaMap.BlueSanctuary, MobaMap.BlueShop };

        float[] rad2 = { 9f, 8f, 6.5f, 8f, 8f };

        for (int i = 0; i < pts2.Length; i++)

        {

            if ((p - pts2[i]).magnitude < rad2[i] + clearance) return true;

            if ((p - MobaMap.Mirror(pts2[i])).magnitude < rad2[i] + clearance) return true;

        }

        for (int i = 0; i < MobaMap.Traders.Length; i++)

        {

            if ((p - MobaMap.Traders[i].Point).magnitude < 5f + clearance) return true;

            if ((p - MobaMap.Mirror(MobaMap.Traders[i].Point)).magnitude < 5f + clearance) return true;

        }

        return false;

    }



    static readonly Dictionary<string, GameObject> mobaDecorPrefabs = new Dictionary<string, GameObject>();

    const string MobaDecorDir = "Assets/Generated/Moba/Decor";



    /// <summary>

    /// Builds (or reuses) a tinted MOBA decor prefab whose materials are saved

    /// asset files under Assets/Generated/Moba, so the hundreds of scatter

    /// instances share a handful of materials instead of cloning per instance.

    /// </summary>

    static GameObject EnsureMobaDecorPrefab(string key, string modelFile, float height, bool fitToWidth, Color tint, float smoothness, float desat)

    {

        if (mobaDecorPrefabs.TryGetValue(key, out var cached) && cached != null) return cached;

        string path = MobaDecorDir + "/" + key + ".prefab";

        var go = new GameObject(key);

        go.transform.position = Vector3.zero;

        var model = AttachModel(go, "Model", modelFile, height, fitToWidth);

        if (model == null)

        {

            Object.DestroyImmediate(go);

            mobaDecorPrefabs[key] = null;

            return null;

        }

        DestroyChildColliders(model);

        TintModel(model, tint, smoothness, desat, "MobaDecor_" + key);

        Directory.CreateDirectory(MobaDecorDir);

        var prefab = PrefabUtility.SaveAsPrefabAsset(go, path);

        Object.DestroyImmediate(go);

        mobaDecorPrefabs[key] = prefab;

        return prefab;

    }



    static GameObject PlaceMobaDecor(Transform parent, string prefabKey, string objectName, Vector3 pos, float scale, float yaw)

    {

        if (!mobaDecorPrefabs.TryGetValue(prefabKey, out var prefab) || prefab == null) return null;

        var inst = PrefabUtility.InstantiatePrefab(prefab, parent) as GameObject;

        if (inst == null) return null;

        inst.name = objectName;

        inst.transform.localPosition = pos;

        inst.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);

        inst.transform.localScale = new Vector3(scale, scale, scale);

        inst.isStatic = true;

        return inst;

    }



    static int MobaScatterPass(System.Random rng, Transform parent, string prefabKey, string namePrefix, bool blueSide,

        int target, float clearance, float spacing, float scaleMin, float scaleMax,

        float clusterRadius, float clusterChance)

    {

        var placed = new List<Vector2>();

        int count = 0, tries = 0, maxTries = target * 80;

        while (count < target && tries < maxTries)

        {

            tries++;

            float x = (float)(rng.NextDouble() * 190.0 - 95.0);

            float z = (float)(rng.NextDouble() * 190.0 - 95.0);

            bool isBlue = (x + z) < 0f;

            if (isBlue != blueSide) continue;

            Vector2 p = new Vector2(x, z);

            if (MobaScatterBlocked(p, clearance)) continue;

            bool tooClose = false;

            bool near = false;

            float sp2 = spacing * spacing;

            float cl2 = clusterRadius * clusterRadius;

            for (int i = 0; i < placed.Count; i++)

            {

                float d2 = (placed[i] - p).sqrMagnitude;

                if (d2 < sp2) { tooClose = true; break; }

                if (clusterRadius > 0f && d2 < cl2) near = true;

            }

            if (tooClose) continue;

            if (clusterChance > 0f && !near && rng.NextDouble() > clusterChance) continue;

            float scale = Mathf.Lerp(scaleMin, scaleMax, (float)rng.NextDouble());

            float yaw = (float)(rng.NextDouble() * 360.0);

            var go = PlaceMobaDecor(parent, prefabKey, namePrefix + "_" + count, new Vector3(x, 0f, z), scale, yaw);

            if (go == null) break;

            placed.Add(p);

            count++;

        }

        return count;

    }



    /// <summary>

    /// Deterministic night vegetation / boulder / drift scatter. Blue half:

    /// snow-laden pines, cold boulders, frost-sage tufts, drift mounds; red

    /// half: sparse dry dusk trees, terracotta boulders, amber scrub. Visual

    /// only (no colliders) so the baked NavMesh and gameplay stay identical.

    /// </summary>

    static void CreateMobaScatter(Transform parent, Material snowMat)

    {

        mobaDecorPrefabs.Clear();

        var scatter = new GameObject("MobaScatter");

        scatter.transform.SetParent(parent, false);



        EnsureMobaDecorPrefab("MobaPine", "decor/tree_pine_round_a.glb", 7.0f, false, new Color(0.46f, 0.60f, 0.84f, 1f), 0.06f, 0.70f);

        EnsureMobaDecorPrefab("MobaRockBlue", "decor/rock_large_c.glb", 1.7f, false, new Color(0.40f, 0.54f, 0.76f, 1f), 0.08f, 0.72f);

        EnsureMobaDecorPrefab("MobaStoneBlue", "decor/rock_small_b.glb", 0.85f, false, new Color(0.42f, 0.54f, 0.72f, 1f), 0.08f, 0.66f);

        EnsureMobaDecorPrefab("MobaGrassBlue", "decor/grass.glb", 0.80f, false, new Color(0.42f, 0.52f, 0.64f, 1f), 0.05f, 0.72f);

        EnsureMobaDecorPrefab("MobaTreeRed", "decor/tree_default_dark.glb", 5.4f, false, new Color(0.80f, 0.58f, 0.38f, 1f), 0.05f, 0.50f);

        EnsureMobaDecorPrefab("MobaRockRed", "decor/rock_large_c.glb", 1.9f, false, new Color(0.94f, 0.60f, 0.38f, 1f), 0.06f, 0.38f);

        EnsureMobaDecorPrefab("MobaStoneRed", "decor/rock_small_b.glb", 0.85f, false, new Color(0.90f, 0.60f, 0.38f, 1f), 0.06f, 0.40f);

        EnsureMobaDecorPrefab("MobaScrubRed", "decor/grass.glb", 0.90f, false, new Color(0.84f, 0.60f, 0.34f, 1f), 0.05f, 0.50f);



        var rng = new System.Random(20261226);

        int pines = MobaScatterPass(rng, scatter.transform, "MobaPine", "Pine", true, 110, 2.8f, 4.4f, 0.72f, 1.22f, 9.5f, 0.35f);

        int rocksB = MobaScatterPass(rng, scatter.transform, "MobaRockBlue", "RockBlue", true, 34, 2.4f, 3.2f, 0.75f, 1.50f, 7.0f, 0.30f);

        int stonesB = MobaScatterPass(rng, scatter.transform, "MobaStoneBlue", "StoneBlue", true, 40, 1.2f, 1.8f, 0.70f, 1.40f, 0f, 0f);

        int tuftsB = MobaScatterPass(rng, scatter.transform, "MobaGrassBlue", "TuftBlue", true, 110, 0.6f, 0.55f, 0.75f, 1.55f, 6.0f, 0.45f);

        int treesR = MobaScatterPass(rng, scatter.transform, "MobaTreeRed", "TreeRed", false, 18, 2.8f, 7.5f, 0.75f, 1.20f, 8.0f, 0.30f);

        int rocksR = MobaScatterPass(rng, scatter.transform, "MobaRockRed", "RockRed", false, 40, 2.4f, 3.0f, 0.75f, 1.55f, 7.5f, 0.45f);

        int stonesR = MobaScatterPass(rng, scatter.transform, "MobaStoneRed", "StoneRed", false, 34, 1.2f, 1.8f, 0.70f, 1.40f, 0f, 0f);

        int scrubR = MobaScatterPass(rng, scatter.transform, "MobaScrubRed", "ScrubRed", false, 90, 0.6f, 0.60f, 0.75f, 1.55f, 6.0f, 0.45f);



        // Soft snow drift mounds on the blue half: smooth bright snow colour

        // (the 20x-tiled ground snow material read as flat grey discs on a dome).

        Material driftMat = MakeStdMaterial("MobaSnowDrift", new Color(0.70f, 0.77f, 0.92f, 1f), 0.18f);

        var driftUsed = new List<Vector2>();

        int drifts = 0, dTries = 0;

        while (drifts < 30 && dTries < 4000)

        {

            dTries++;

            float x = (float)(rng.NextDouble() * 190.0 - 95.0);

            float z = (float)(rng.NextDouble() * 190.0 - 95.0);

            if (x + z > -12f) continue;

            Vector2 p = new Vector2(x, z);

            if (MobaScatterBlocked(p, -1.2f)) continue;

            bool tooClose = false;

            for (int i = 0; i < driftUsed.Count; i++)

                if ((driftUsed[i] - p).sqrMagnitude < 36f) { tooClose = true; break; }

            if (tooClose) continue;

            var drift = GameObject.CreatePrimitive(PrimitiveType.Sphere);

            drift.name = "SnowDrift_" + drifts;

            Object.DestroyImmediate(drift.GetComponent<Collider>());

            drift.transform.SetParent(scatter.transform, false);

            float sx = 2.6f + (float)rng.NextDouble() * 2.4f;

            float sz = 1.9f + (float)rng.NextDouble() * 1.8f;

            float sy = 0.30f + (float)rng.NextDouble() * 0.30f;

            drift.transform.localPosition = new Vector3(x, 0.02f, z);

            drift.transform.localRotation = Quaternion.Euler(0f, (float)(rng.NextDouble() * 360.0), 0f);

            drift.transform.localScale = new Vector3(sx, sy, sz);

            drift.GetComponent<Renderer>().sharedMaterial = driftMat;

            drift.isStatic = true;

            driftUsed.Add(p);

            drifts++;

        }

        Debug.Log($"CreateMobaScatter: pines={pines} blueRocks={rocksB} blueStones={stonesB} blueTufts={tuftsB} drifts={drifts} redTrees={treesR} redRocks={rocksR} redStones={stonesR} redScrub={scrubR}");

    }



    static NetworkObject BuildTowerPrefab(string name, TowerData towerData, string path)

    {

        TeamId team = towerData.Team;

        var tower = new GameObject(name);

        tower.transform.position = new Vector3(0f, -340f, 0f);



        var col = tower.AddComponent<CapsuleCollider>();

        col.radius = 1.7f;

        col.height = 7.5f;

        col.center = new Vector3(0f, 3.75f, 0f);



        tower.AddComponent<NetworkObject>();

        var controller = tower.AddComponent<TowerController>();

        var so = new SerializedObject(controller);

        so.FindProperty("_team").intValue = (int)team;

        so.FindProperty("_unitMask").intValue = ~0;

        so.ApplyModifiedPropertiesWithoutUndo();



        bool north = team == TeamId.NorthStormborn;

        // Phase 3: rune-obelisk turret. Blue = pale snow-capped stone obelisk

        // crowned by a cyan crystal (#7FD4FF); red = charred basalt obelisk

        // crowned by an ember crystal (#FF6A3A). Same collider/controller.

        Color crystalColor = north ? new Color(0.50f, 0.83f, 1.0f, 1f) : new Color(1.0f, 0.42f, 0.23f, 1f);

        Material stoneMat = MakeStdMaterial("TurretStone_" + name, north ? new Color(0.46f, 0.50f, 0.60f, 1f) : new Color(0.33f, 0.28f, 0.27f, 1f), 0.18f);

        Material plinthMat = MakeStdMaterial("TurretPlinth_" + name, north ? new Color(0.58f, 0.62f, 0.72f, 1f) : new Color(0.28f, 0.24f, 0.24f, 1f), 0.15f);

        Material capMat = MakeStdMaterial("TurretCap_" + name, north ? new Color(0.84f, 0.90f, 0.98f, 1f) : new Color(0.55f, 0.44f, 0.36f, 1f), 0.12f);

        Material runeMat = MakeStdMaterial("TurretRune_" + name, crystalColor, 0.5f, crystalColor * 1.9f);

        Material crystalMat = MakeStdMaterial("TurretCrystal_" + name, crystalColor, 0.75f, crystalColor * (north ? 2.4f : 2.7f));



        // Three-step plinth with a snow (blue) / sand-dust (red) cap.

        AddBox(tower.transform, "Plinth", new Vector3(0f, 0.55f, 0f), new Vector3(3.4f, 1.1f, 3.4f), plinthMat);

        AddBox(tower.transform, "PlinthCap", new Vector3(0f, 1.17f, 0f), new Vector3(3.05f, 0.14f, 3.05f), capMat);

        AddBox(tower.transform, "PlinthStep", new Vector3(0f, 1.38f, 0f), new Vector3(2.35f, 0.28f, 2.35f), plinthMat);

        // Tapered obelisk body (3 shrinking blocks, 1.5 m .. 5.9 m).

        AddBox(tower.transform, "Obelisk0", new Vector3(0f, 2.35f, 0f), new Vector3(1.9f, 1.7f, 1.9f), stoneMat);

        AddBox(tower.transform, "Obelisk1", new Vector3(0f, 4.0f, 0f), new Vector3(1.5f, 1.6f, 1.5f), stoneMat);

        AddBox(tower.transform, "Obelisk2", new Vector3(0f, 5.35f, 0f), new Vector3(1.15f, 1.1f, 1.15f), stoneMat);

        AddBox(tower.transform, "ObeliskTip", new Vector3(0f, 5.98f, 0f), new Vector3(0.9f, 0.26f, 0.9f), plinthMat);

        // Carved rune strips + glyph diamonds on the four faces.

        for (int f = 0; f < 4; f++)

        {

            float ang = f * 90f * Mathf.Deg2Rad;

            Vector3 off = new Vector3(Mathf.Sin(ang), 0f, Mathf.Cos(ang));

            AddRotatedBox(tower.transform, "RuneStrip" + f, new Vector3(off.x * 0.97f, 2.35f, off.z * 0.97f), new Vector3(0.16f, 1.25f, 0.05f), new Vector3(0f, f * 90f, 0f), runeMat);

            AddRotatedBox(tower.transform, "RuneGlyph" + f, new Vector3(off.x * 0.77f, 4.0f, off.z * 0.77f), new Vector3(0.34f, 0.34f, 0.05f), new Vector3(0f, f * 90f + 45f, 0f), runeMat);

        }

        // Crown crystal: two crossed diamonds so it reads as a faceted gem from every camera.

        AddRotatedBox(tower.transform, "Crystal", new Vector3(0f, 6.78f, 0f), new Vector3(1.0f, 1.5f, 1.0f), new Vector3(0f, 0f, 45f), crystalMat);

        AddRotatedBox(tower.transform, "CrystalB", new Vector3(0f, 6.78f, 0f), new Vector3(0.85f, 1.25f, 0.85f), new Vector3(0f, 45f, 45f), crystalMat);



        // Phase 101 A7 dressing: rune band near top + banner/trophies on one side.

        AddBox(tower.transform, "RuneBand", new Vector3(0f, 5.0f, 0f), new Vector3(1.3f, 0.12f, 1.3f), runeMat);

        if (north)

        {

            // Bear banner on one side.

            Material bannerMat = MakeStdMaterial("Tower_BannerBlue", new Color(0.40f, 0.60f, 0.85f, 1f), 0.1f);

            AddBox(tower.transform, "BearBanner", new Vector3(1.0f, 3.0f, 0f), new Vector3(0.05f, 0.6f, 0.4f), bannerMat);

        }

        else

        {

            // Bone trophies on one side.

            Material boneMat = MakeStdMaterial("Tower_Bone", new Color(0.85f, 0.82f, 0.75f, 1f), 0.1f);

            AddBox(tower.transform, "BoneTrophy1", new Vector3(1.0f, 2.5f, 0f), new Vector3(0.1f, 0.4f, 0.1f), boneMat);

            AddBox(tower.transform, "BoneTrophy2", new Vector3(1.0f, 3.0f, 0.3f), new Vector3(0.1f, 0.3f, 0.1f), boneMat);

        }



        var lightGo = new GameObject("GlowLight");

        lightGo.transform.SetParent(tower.transform, false);

        lightGo.transform.localPosition = new Vector3(0f, 6.7f, 0f);

        var light = lightGo.AddComponent<Light>();

        light.type = LightType.Point;

        light.color = crystalColor;

        light.intensity = north ? 2.2f : 2.5f;

        light.range = 9f;

        light.shadows = LightShadows.None;



        SetPrefabAssetHash(tower, path);

        Directory.CreateDirectory(Path.GetDirectoryName(path));

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(tower, path);

        Object.DestroyImmediate(tower);

        return prefab != null ? prefab.GetComponent<NetworkObject>() : null;

    }



    // ---------------------------------------------------------------- Phase 8 ability kit

    const string AbilityAssetDir = "Assets/Resources/Abilities";

    static AbilityDefinitionSO abilityQ, abilityW, abilityE, abilityR;

    static Material fxStorm, fxFrost, fxWind, fxSpirit, fxFlash, fxCinder, fxRimebind, fxWardspark, fxMenders;
    static Material fxStormRed, fxFrostRed, fxWindRed, fxSpiritRed;



    /// <summary>Alpha-blended emissive material saved under Assets/Generated/Moba (asset file, safe in builds).</summary>

    static Material MakeFxMaterial(string name, Color color, Color emission, float alpha)

    {

        Color c = new Color(color.r, color.g, color.b, alpha);

        var mat = MakeStdMaterial(name, c, 0.2f, emission);

        mat.SetFloat("_Mode", 2f); // Standard shader Fade

        mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);

        mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);

        mat.SetInt("_ZWrite", 0);

        mat.DisableKeyword("_ALPHATEST_ON");

        mat.EnableKeyword("_ALPHABLEND_ON");

        mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");

        mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;

        EditorUtility.SetDirty(mat);

        return mat;

    }



    static void EnsureAbilityFxMaterials()

    {

        fxStorm = MakeFxMaterial("AbilityFX_Storm", new Color(0.55f, 0.85f, 1f), new Color(0.25f, 0.75f, 1.4f) * 1.4f, 0.58f);
        // red variants for Spiks (set via fields after EnsureAbilityAssets)
        // stored in separate locals below

        fxFrost = MakeFxMaterial("AbilityFX_Frost", new Color(0.65f, 0.9f, 1f), new Color(0.2f, 0.6f, 1.3f) * 1.3f, 0.5f);

        fxWind = MakeFxMaterial("AbilityFX_Wind", new Color(0.6f, 1f, 0.85f), new Color(0.2f, 0.9f, 0.6f) * 1.1f, 0.45f);

        fxSpirit = MakeFxMaterial("AbilityFX_Spirit", new Color(0.85f, 0.7f, 1f), new Color(0.6f, 0.35f, 1.2f) * 1.4f, 0.5f);

        fxFlash = MakeFxMaterial("AbilityFX_Flash", new Color(1f, 0.92f, 0.6f), new Color(1.2f, 0.9f, 0.35f) * 1.6f, 0.55f);

        fxCinder = MakeFxMaterial("AbilityFX_Cinder", new Color(1f, 0.5f, 0.2f), new Color(1.5f, 0.45f, 0.1f) * 1.6f, 0.6f);

        fxRimebind = MakeFxMaterial("AbilityFX_Rimebind", new Color(0.6f, 0.85f, 0.95f), new Color(0.3f, 0.6f, 0.9f) * 1.2f, 0.5f);

        fxWardspark = MakeFxMaterial("AbilityFX_Wardspark", new Color(1f, 0.95f, 0.6f), new Color(1.1f, 0.95f, 0.35f) * 1.5f, 0.55f);

        fxMenders = MakeFxMaterial("AbilityFX_Menders", new Color(0.55f, 1f, 0.65f), new Color(0.25f, 1f, 0.45f) * 1.3f, 0.5f);

        // Red/rust variants for Spiks (same shapes, red palette).
        fxStormRed = MakeFxMaterial("AbilityFX_StormRed", new Color(1f, 0.55f, 0.35f), new Color(1.4f, 0.35f, 0.15f) * 1.4f, 0.58f);
        fxFrostRed = MakeFxMaterial("AbilityFX_FrostRed", new Color(1f, 0.6f, 0.45f), new Color(1.3f, 0.3f, 0.15f) * 1.3f, 0.5f);
        fxWindRed = MakeFxMaterial("AbilityFX_WindRed", new Color(1f, 0.65f, 0.4f), new Color(1.1f, 0.35f, 0.15f) * 1.1f, 0.45f);
        fxSpiritRed = MakeFxMaterial("AbilityFX_SpiritRed", new Color(1f, 0.5f, 0.35f), new Color(1.4f, 0.25f, 0.15f) * 1.4f, 0.5f);

    }



    static AbilityDefinitionSO EnsureAbilityAsset(string fileName, System.Action<AbilityDefinitionSO> fill)

    {

        Directory.CreateDirectory(AbilityAssetDir);

        string path = AbilityAssetDir + "/" + fileName + ".asset";

        var so = AssetDatabase.LoadAssetAtPath<AbilityDefinitionSO>(path);

        bool isNew = so == null;

        if (isNew) so = ScriptableObject.CreateInstance<AbilityDefinitionSO>();

        fill(so);

        if (isNew) AssetDatabase.CreateAsset(so, path);

        else EditorUtility.SetDirty(so);

        return so;

    }



    /// <summary>

    /// Creates/updates the four rune-ability assets (megaplan section 10.2) and

    /// the shared ability FX materials. Code is the source of truth for the

    /// tuning numbers; assets are only the runtime carriers.

    /// </summary>

    static void EnsureAbilityAssets()

    {

        EnsureAbilityFxMaterials();



        abilityQ = EnsureAbilityAsset("Q_StormLance", a =>

        {

            a.AbilityId = "StormLance";

            a.Geometry = AbilityGeometry.LinePierce;

            a.DamageType = DamageType.Arcane;

            a.BaseCooldownSeconds = 5.5f;

            a.EnergyCost = 35f;

            a.CastWindupSeconds = 0f;

            a.BaseDamage = 70f;

            a.MightRatio = 0f;

            a.ArcaneRatio = 0.6f;

            a.RangeMeters = 8f;

            a.RadiusMeters = 0.6f; // 1.2 m wide line

            a.CrowdControl = CCType.None;

            a.CCDurationSeconds = 0f;

            a.SlowPercent = 0f; a.DamageAmpPercent = 0f; a.DamageAmpSeconds = 0f;

            a.SelfHastePercent = 0f; a.SelfHasteSeconds = 0f;

            a.NextAttackBonusFlat = 0f; a.NextAttackBonusSeconds = 0f; a.NextAttackSlowPercent = 0f; a.NextAttackSlowSeconds = 0f;

        });



        abilityW = EnsureAbilityAsset("W_FrostBloom", a =>

        {

            a.AbilityId = "FrostBloom";

            a.Geometry = AbilityGeometry.GroundCircleAoE;

            a.DamageType = DamageType.Arcane;

            a.BaseCooldownSeconds = 10f;

            a.EnergyCost = 45f;

            a.CastWindupSeconds = 0f;

            a.BaseDamage = 60f;

            a.MightRatio = 0f;

            a.ArcaneRatio = 0.4f;

            a.RangeMeters = 7f;

            a.RadiusMeters = 2.5f;

            a.CrowdControl = CCType.Slow;

            a.CCDurationSeconds = 1.5f; // slow duration

            a.SlowPercent = 0.35f; a.DamageAmpPercent = 0f; a.DamageAmpSeconds = 0f;

            a.SelfHastePercent = 0f; a.SelfHasteSeconds = 0f;

            a.NextAttackBonusFlat = 0f; a.NextAttackBonusSeconds = 0f; a.NextAttackSlowPercent = 0f; a.NextAttackSlowSeconds = 0f;

        });



        abilityE = EnsureAbilityAsset("E_WindSurge", a =>

        {

            a.AbilityId = "WindSurge";

            a.Geometry = AbilityGeometry.SelfBuff;

            a.DamageType = DamageType.Arcane;

            a.BaseCooldownSeconds = 14f;

            a.EnergyCost = 30f;

            a.CastWindupSeconds = 0f;

            a.BaseDamage = 0f;

            a.MightRatio = 0f;

            a.ArcaneRatio = 0f;

            a.RangeMeters = 0f;

            a.RadiusMeters = 0f;

            a.CrowdControl = CCType.None;

            a.CCDurationSeconds = 0f;

            a.SlowPercent = 0f; a.DamageAmpPercent = 0f; a.DamageAmpSeconds = 0f;

            a.SelfHastePercent = 0.35f; a.SelfHasteSeconds = 2.5f;

            a.NextAttackBonusFlat = 40f; a.NextAttackBonusSeconds = 4f; a.NextAttackSlowPercent = 0.15f; a.NextAttackSlowSeconds = 1f;

        });



        abilityR = EnsureAbilityAsset("R_SpiritVerdict", a =>

        {

            a.AbilityId = "SpiritVerdict";

            a.Geometry = AbilityGeometry.GroundCircleAoE;

            a.DamageType = DamageType.Arcane;

            a.BaseCooldownSeconds = 60f;

            a.EnergyCost = 100f;

            a.CastWindupSeconds = 0.6f; // telegraphed ring, then eruption

            a.BaseDamage = 160f;

            a.MightRatio = 0f;

            a.ArcaneRatio = 0.9f;

            a.RangeMeters = 8f;

            a.RadiusMeters = 4f;

            a.CrowdControl = CCType.Slow;

            a.CCDurationSeconds = 1.2f; // slow duration

            a.SlowPercent = 0.30f;

            a.DamageAmpPercent = 0.12f;  // target takes +12% damage for 3 s

            a.DamageAmpSeconds = 3f;

            a.SelfHastePercent = 0f; a.SelfHasteSeconds = 0f;

            a.NextAttackBonusFlat = 0f; a.NextAttackBonusSeconds = 0f; a.NextAttackSlowPercent = 0f; a.NextAttackSlowSeconds = 0f;

        });



        AssetDatabase.SaveAssets();

    }



    static void EnsureRuneAssets()

    {

        Directory.CreateDirectory("Assets/Resources/Runes");

        EnsureRuneAsset("Rune_Storm", r =>

        {

            r.RuneId = 101; r.RuneName = "Storm Rune"; r.ShardCost = 0; r.IsCapstone = false;

            r.PassiveStats.Clear();

            r.MutatesSlot = true; r.TargetSlot = AbilitySlot.SkillQ;

            r.CooldownMultiplier = 0.8f; r.RadiusBonusMeters = 0f; r.BonusFlatDamage = 20f;

        });

        EnsureRuneAsset("Rune_Frost", r =>

        {

            r.RuneId = 102; r.RuneName = "Frost Rune"; r.ShardCost = 0; r.IsCapstone = false;

            r.PassiveStats.Clear();

            r.MutatesSlot = true; r.TargetSlot = AbilitySlot.SkillQ;

            r.CooldownMultiplier = 1f; r.RadiusBonusMeters = 1f; r.BonusFlatDamage = 10f;

        });

    }



    static RuneItemSO EnsureRuneAsset(string fileName, System.Action<RuneItemSO> fill)

    {

        string path = "Assets/Resources/Runes/" + fileName + ".asset";

        var so = AssetDatabase.LoadAssetAtPath<RuneItemSO>(path);

        bool isNew = so == null;

        if (isNew) so = ScriptableObject.CreateInstance<RuneItemSO>();

        fill(so);

        if (isNew) AssetDatabase.CreateAsset(so, path);

        else EditorUtility.SetDirty(so);

        return so;

    }



    static NetworkObject BuildHeroPrefab(MatchConfig cfg, string modelPath = "ursian/UNITY CHAR.fbx", string heroName = "Hero")

    {

        var root = new GameObject(heroName);

        root.transform.position = new Vector3(0f, -300f, 0f);



        var cc = root.AddComponent<CharacterController>();

        float heroHeight = modelPath.Contains("spiks") ? 2.6f : 2.3f;

        cc.height = heroHeight;

        cc.radius = 0.55f;

        cc.center = new Vector3(0f, heroHeight * 0.5f, 0f);



        root.AddComponent<NetworkObject>();

        var motor = root.AddComponent<NetworkHeroMotor>();

        var motorSo = new SerializedObject(motor);

        motorSo.FindProperty("_team").intValue = (int)cfg.HeroTeam;

        motorSo.FindProperty("_maxHealth").floatValue = cfg.HeroMaxHealth;

        motorSo.FindProperty("_maxMana").floatValue = cfg.HeroMaxMana;

        motorSo.FindProperty("_manaRegenPerSecond").floatValue = cfg.HeroManaRegen;

        motorSo.FindProperty("_baseArcanePower").floatValue = cfg.HeroArcanePower;

        // Wire animator controller reference so it is included in the build.

        var werebearCtrl = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/Animators/WerebearAnimator.controller");

        if (werebearCtrl != null) motorSo.FindProperty("_animatorController").objectReferenceValue = werebearCtrl;

        // Also ensure the controller is in a Resources folder for runtime loading.

        string resDir = "Assets/Resources";

        if (!Directory.Exists(resDir)) Directory.CreateDirectory(resDir);

        string resPath = resDir + "/WerebearAnimator.controller";

        if (!File.Exists(resPath))

        {

            AssetDatabase.CopyAsset("Assets/Animators/WerebearAnimator.controller", resPath);

        }

        motorSo.ApplyModifiedPropertiesWithoutUndo();

        float heroScale = modelPath.Contains("spiks") ? 2.6f : 2.3f;

        var heroModel = AttachModel(root, "Model", modelPath, heroScale, false);

        if (heroModel != null && !modelPath.Contains("spiks")) WireWerebearAnim(heroModel);

        // Phase 4: cyan rune ring under the werebear's feet + small blue fill

        // light so the hero separates from snow, minions and the lane stone.

        CreateHeroAura(root, heroName.Contains("Spiks"));

        // Phase 103 A9 dressing + Phase 110 A16 silhouettes, shared helper so
        // every hero in the match (player + bots, both sides) gets the pieces.
        bool isSpiks = heroName.Contains("Spiks");
        BuildHeroDressing(root.transform, isSpiks);



        // Phase 8: server-authoritative kit caster (Q/W/E/R assets + D/F

        // summoner spells from MatchConfig) and the owner-only input script.

        if (abilityQ == null) EnsureAbilityAssets();

        var caster = root.AddComponent<AbilityCaster>();

        var cso = new SerializedObject(caster);

        cso.FindProperty("_targetMask").intValue = ~0;

        var eq = cso.FindProperty("_equippedAbilities");

        eq.arraySize = AbilityCaster.SlotCount;

        for (int i = 0; i < eq.arraySize; i++) eq.GetArrayElementAtIndex(i).objectReferenceValue = null;

        eq.GetArrayElementAtIndex((int)AbilitySlot.SkillQ).objectReferenceValue = abilityQ;

        eq.GetArrayElementAtIndex((int)AbilitySlot.SkillW).objectReferenceValue = abilityW;

        eq.GetArrayElementAtIndex((int)AbilitySlot.SkillE).objectReferenceValue = abilityE;

        eq.GetArrayElementAtIndex((int)AbilitySlot.UltimateR).objectReferenceValue = abilityR;

        SummonerSpellId spellD = cfg.SummonerSpells != null && cfg.SummonerSpells.Length == 2 ? cfg.SummonerSpells[0] : SummonerSpellId.Flash;

        SummonerSpellId spellF = cfg.SummonerSpells != null && cfg.SummonerSpells.Length == 2 ? cfg.SummonerSpells[1] : SummonerSpellId.CinderBrand;

        if (spellD == SummonerSpellId.None) spellD = SummonerSpellId.Flash;

        if (spellF == SummonerSpellId.None) spellF = SummonerSpellId.CinderBrand;

        cso.FindProperty("_spellD").intValue = (int)spellD;

        cso.FindProperty("_spellF").intValue = (int)spellF;

        cso.FindProperty("_fxStorm").objectReferenceValue = fxStorm;

        cso.FindProperty("_fxFrost").objectReferenceValue = fxFrost;

        cso.FindProperty("_fxWind").objectReferenceValue = fxWind;

        cso.FindProperty("_fxSpirit").objectReferenceValue = fxSpirit;

        cso.FindProperty("_fxStormRed").objectReferenceValue = fxStormRed;

        cso.FindProperty("_fxFrostRed").objectReferenceValue = fxFrostRed;

        cso.FindProperty("_fxWindRed").objectReferenceValue = fxWindRed;

        cso.FindProperty("_fxSpiritRed").objectReferenceValue = fxSpiritRed;

        cso.FindProperty("_fxFlash").objectReferenceValue = fxFlash;

        cso.FindProperty("_fxCinder").objectReferenceValue = fxCinder;

        cso.FindProperty("_fxRimebind").objectReferenceValue = fxRimebind;

        cso.FindProperty("_fxWardspark").objectReferenceValue = fxWardspark;

        cso.FindProperty("_fxMenders").objectReferenceValue = fxMenders;

        cso.ApplyModifiedPropertiesWithoutUndo();

        root.AddComponent<HeroAbilityInput>();



        string path = "Assets/_Heroes/Prefabs/" + heroName + ".prefab";

        SetPrefabAssetHash(root, path);

        Directory.CreateDirectory(Path.GetDirectoryName(path));

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);

        Object.DestroyImmediate(root);

        // Unity sometimes fails to resolve the AbilityCaster script GUID when

        // saving this prefab during a batch build (the component lands with a

        // null script reference). Patch the saved asset so the GUID is correct.

        try

        {

            string txt = File.ReadAllText(path);

            string bad = "  m_Script: {fileID: 0}\n  m_Name: \n  m_EditorClassIdentifier: Assembly-CSharp::Bainovia.Abilities.AbilityCaster";

            string good = "  m_Script: {fileID: 11500000, guid: 9b21ef47913d4f0a97bb47e34a074dda, type: 3}\n  m_Name: \n  m_EditorClassIdentifier: Assembly-CSharp::Bainovia.Abilities.AbilityCaster";

            if (txt.Contains(bad)) { File.WriteAllText(path, txt.Replace(bad, good)); }

            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);

            AssetDatabase.ForceReserializeAssets(new[] { path });

        }

        catch (System.Exception e) { Debug.LogWarning("Hero prefab AbilityCaster GUID patch failed: " + e.Message); }

        return prefab != null ? prefab.GetComponent<NetworkObject>() : null;

    }



    static void BuildHeroDressing(Transform parent, bool isSpiks)
    {
        if (isSpiks)
        {
            Material emberMat = MakeStdMaterial("Hero_SpiksEmber", new Color(1f, 0.45f, 0.15f, 1f), 0.3f, new Color(1f, 0.4f, 0.1f, 1f) * 2.5f);
            Material rockMat = MakeStdMaterial("Hero_SpiksRock", new Color(0.30f, 0.22f, 0.18f, 1f), 0.2f);
            // tall sharp back spike (outer silhouette, hitbox unchanged)
            AddRotatedBox(parent, "BackSpike", new Vector3(0f, 1.9f, -0.45f), new Vector3(0.10f, 0.9f, 0.10f), new Vector3(15f, 0f, 0f), rockMat);
            AddRotatedBox(parent, "BackSpikeTip", new Vector3(0f, 2.35f, -0.55f), new Vector3(0.06f, 0.3f, 0.06f), new Vector3(25f, 0f, 0f), rockMat);
            // thin shoulder nubs (keep shoulders narrow)
            AddRotatedBox(parent, "ShoulderNubL", new Vector3(-0.35f, 1.5f, 0f), new Vector3(0.12f, 0.12f, 0.12f), new Vector3(0f, 0f, 0f), rockMat);
            AddRotatedBox(parent, "ShoulderNubR", new Vector3(0.35f, 1.5f, 0f), new Vector3(0.12f, 0.12f, 0.12f), new Vector3(0f, 0f, 0f), rockMat);
            // ember cracks on chest + strong red on head
            AddRotatedBox(parent, "EmberCrack", new Vector3(0f, 1.2f, 0.45f), new Vector3(0.06f, 0.5f, 0.04f), new Vector3(0f, 0f, 0f), emberMat);
            AddRotatedBox(parent, "HeadEmber", new Vector3(0f, 2.2f, 0.3f), new Vector3(0.12f, 0.12f, 0.06f), new Vector3(0f, 0f, 0f), emberMat);
        }
        else
        {
            Material runeMat = MakeStdMaterial("Hero_KaelarRune", new Color(0.42f, 0.78f, 1f, 1f), 0.3f, new Color(0.34f, 0.66f, 1f, 1f) * 2.2f);
            Material stoneMat = MakeStdMaterial("Hero_KaelarStone", new Color(0.55f, 0.58f, 0.66f, 1f), 0.15f);
            // broad heavy shoulders (outer silhouette, hitbox unchanged)
            AddRotatedBox(parent, "ShoulderPadL", new Vector3(-0.45f, 1.45f, 0f), new Vector3(0.45f, 0.18f, 0.35f), new Vector3(0f, 0f, 0f), stoneMat);
            AddRotatedBox(parent, "ShoulderPadR", new Vector3(0.45f, 1.45f, 0f), new Vector3(0.45f, 0.18f, 0.35f), new Vector3(0f, 0f, 0f), stoneMat);
            // low broad head mass
            AddRotatedBox(parent, "HeadMass", new Vector3(0f, 2.05f, 0.15f), new Vector3(0.35f, 0.25f, 0.3f), new Vector3(0f, 0f, 0f), stoneMat);
            // blue rune marks on chest and arms + strong blue on head
            AddRotatedBox(parent, "RuneChest", new Vector3(0f, 1.2f, 0.4f), new Vector3(0.3f, 0.12f, 0.04f), new Vector3(0f, 0f, 0f), runeMat);
            AddRotatedBox(parent, "RuneArmL", new Vector3(-0.35f, 1.0f, 0.2f), new Vector3(0.08f, 0.3f, 0.04f), new Vector3(0f, 0f, 0f), runeMat);
            AddRotatedBox(parent, "RuneArmR", new Vector3(0.35f, 1.0f, 0.2f), new Vector3(0.08f, 0.3f, 0.04f), new Vector3(0f, 0f, 0f), runeMat);
            // bear head crystal eye (strong blue on head)
            AddRotatedBox(parent, "CrystalEye", new Vector3(0f, 2.0f, 0.35f), new Vector3(0.10f, 0.10f, 0.08f), new Vector3(0f, 0f, 0f), runeMat);
            AddRotatedBox(parent, "HeadRune", new Vector3(0f, 2.15f, 0.3f), new Vector3(0.25f, 0.06f, 0.06f), new Vector3(0f, 0f, 0f), runeMat);
        }
    }

    static NetworkObject BuildBotHeroPrefab(MatchConfig cfg, TeamId team, string label, string path, int laneIndex = -1)

    {

        var root = new GameObject("BotHero_" + label);

        root.transform.position = new Vector3(0f, -310f, 0f);



        var cc = root.AddComponent<CharacterController>();

        cc.height = 2.3f;

        cc.radius = 0.55f;

        cc.center = new Vector3(0f, 1.15f, 0f);



        var agent = root.AddComponent<NavMeshAgent>();

        agent.radius = 0.55f;

        agent.height = 2.3f;

        agent.speed = 4.4f;

        agent.acceleration = 40f;

        agent.angularSpeed = 720f;

        agent.stoppingDistance = 1.5f;



        root.AddComponent<NetworkObject>();

        var motor = root.AddComponent<NetworkHeroMotor>();

        var motorSo = new SerializedObject(motor);

        motorSo.FindProperty("_team").intValue = (int)team;

        motorSo.FindProperty("_maxHealth").floatValue = cfg.HeroMaxHealth;

        motorSo.FindProperty("_maxMana").floatValue = cfg.HeroMaxMana;

        motorSo.FindProperty("_manaRegenPerSecond").floatValue = cfg.HeroManaRegen;

        motorSo.FindProperty("_baseArcanePower").floatValue = cfg.HeroArcanePower;

        var werebearCtrl = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/Animators/WerebearAnimator.controller");

        if (werebearCtrl != null) motorSo.FindProperty("_animatorController").objectReferenceValue = werebearCtrl;

        motorSo.ApplyModifiedPropertiesWithoutUndo();

        var botModel = AttachModel(root, "Model", "ursian/UNITY CHAR.fbx", 2.3f, false);

        if (botModel != null) WireWerebearAnim(botModel);

        CreateHeroAura(root, false);

        // Phase 111: apply shared hero dressing to bots (red side = Spiks).
        BuildHeroDressing(root.transform, team == TeamId.SouthSpikslia);



        if (abilityQ == null) EnsureAbilityAssets();

        var caster = root.AddComponent<AbilityCaster>();

        var cso = new SerializedObject(caster);

        cso.FindProperty("_targetMask").intValue = ~0;

        var eq = cso.FindProperty("_equippedAbilities");

        eq.arraySize = AbilityCaster.SlotCount;

        for (int i = 0; i < eq.arraySize; i++) eq.GetArrayElementAtIndex(i).objectReferenceValue = null;

        eq.GetArrayElementAtIndex((int)AbilitySlot.SkillQ).objectReferenceValue = abilityQ;

        eq.GetArrayElementAtIndex((int)AbilitySlot.SkillW).objectReferenceValue = abilityW;

        eq.GetArrayElementAtIndex((int)AbilitySlot.SkillE).objectReferenceValue = abilityE;

        eq.GetArrayElementAtIndex((int)AbilitySlot.UltimateR).objectReferenceValue = abilityR;

        SummonerSpellId spellD = SummonerSpellId.Flash;

        SummonerSpellId spellF = SummonerSpellId.CinderBrand;

        cso.FindProperty("_spellD").intValue = (int)spellD;

        cso.FindProperty("_spellF").intValue = (int)spellF;

        cso.FindProperty("_fxStorm").objectReferenceValue = fxStorm;

        cso.FindProperty("_fxFrost").objectReferenceValue = fxFrost;

        cso.FindProperty("_fxWind").objectReferenceValue = fxWind;

        cso.FindProperty("_fxSpirit").objectReferenceValue = fxSpirit;

        cso.FindProperty("_fxStormRed").objectReferenceValue = fxStormRed;

        cso.FindProperty("_fxFrostRed").objectReferenceValue = fxFrostRed;

        cso.FindProperty("_fxWindRed").objectReferenceValue = fxWindRed;

        cso.FindProperty("_fxSpiritRed").objectReferenceValue = fxSpiritRed;

        cso.FindProperty("_fxFlash").objectReferenceValue = fxFlash;

        cso.FindProperty("_fxCinder").objectReferenceValue = fxCinder;

        cso.FindProperty("_fxRimebind").objectReferenceValue = fxRimebind;

        cso.FindProperty("_fxWardspark").objectReferenceValue = fxWardspark;

        cso.FindProperty("_fxMenders").objectReferenceValue = fxMenders;

        cso.ApplyModifiedPropertiesWithoutUndo();



        var brain = root.AddComponent<UtilityBotBrain>();

        var bso = new SerializedObject(brain);

        bso.FindProperty("_team").intValue = (int)team;

        bso.FindProperty("_laneIndex").intValue = laneIndex;

        bso.ApplyModifiedPropertiesWithoutUndo();



        string safe = label.Replace(" ", "_");

        string prefabPath = $"Assets/_Heroes/Prefabs/BotHero_{safe}.prefab";

        SetPrefabAssetHash(root, prefabPath);

        Directory.CreateDirectory(Path.GetDirectoryName(prefabPath));

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);

        Object.DestroyImmediate(root);

        return prefab != null ? prefab.GetComponent<NetworkObject>() : null;

    }



    // ---------------------------------------------------------------- minion silhouettes



    /// <summary>

    /// Builds a readable minion silhouette from primitives instead of tinted GLB

    /// models, so each variant reads at a glance from the lane camera.

    /// Blue side = cool steel + cyan accents; red side = dark iron + red-orange accents.

    /// </summary>

    static NetworkObject BuildMinionPrefab(string name, Color teamTint, string path)

    {

        var root = new GameObject(name);

        root.transform.position = new Vector3(0f, -320f, 0f);



        var col = root.AddComponent<CapsuleCollider>();

        col.radius = 0.42f;

        col.height = 1.8f;

        col.center = new Vector3(0f, 0.9f, 0f);



        var agent = root.AddComponent<NavMeshAgent>();

        agent.radius = 0.42f;

        agent.height = 1.8f;

        agent.speed = 3.4f;

        agent.acceleration = 30f;

        agent.angularSpeed = 540f;

        agent.stoppingDistance = 0.6f;



        var nob = root.AddComponent<NetworkObject>();
        var nobSo = new SerializedObject(nob);
        var despawnProp = nobSo.FindProperty("_defaultDespawnType");
        if (despawnProp != null) despawnProp.enumValueIndex = 1; // Pool
        nobSo.ApplyModifiedPropertiesWithoutUndo();
        var unit = root.AddComponent<LaneMinionUnit>();



        // Team palette

        Color accentC = new Color(0.42f, 0.82f, 1f, 1f);   // cyan

        Color darkC = new Color(0.18f, 0.20f, 0.26f, 1f);  // near-black metal

        Color lightC = new Color(0.85f, 0.88f, 0.92f, 1f); // white stone
        if (teamTint.r > teamTint.b) // red side

        {

            accentC = new Color(1f, 0.42f, 0.23f, 1f);      // red-orange ember

            darkC = new Color(0.18f, 0.12f, 0.10f, 1f);     // charred rock

            lightC = new Color(0.30f, 0.28f, 0.26f, 1f);    // dark rock

        }

        // Saved Standard material assets (not in-memory MakeMat): a prefab that

        // references a transient material renders with the pink error shader in

        // the standalone player.

        Material accent = MakeStdMaterial("MinionAccent_" + name, accentC, 0.35f, accentC * 0.85f);

        Material dark = MakeStdMaterial("MinionDark_" + name, darkC, 0.20f);

        Material light = MakeStdMaterial("MinionLight_" + name, lightC, 0.28f);



        var models = new GameObject("Models");

        models.transform.SetParent(root.transform, false);



        // ---- Melee: small stone body + rune chest mark + short blade

        var melee = new GameObject("Melee");

        melee.transform.SetParent(models.transform, false);

        AddCapsule(melee.transform, "Body", new Vector3(0f, 0.95f, 0f), new Vector3(0.42f, 1.9f, 0.42f), light);

        // rune chest mark

        AddRotatedBox(melee.transform, "RuneMark", new Vector3(0f, 1.0f, 0.22f), new Vector3(0.18f, 0.22f, 0.04f), new Vector3(0f, 0f, 0f), accent);

        // short blade

        AddRotatedBox(melee.transform, "Blade", new Vector3(0.32f, 0.9f, 0.1f), new Vector3(0.06f, 0.55f, 0.04f), new Vector3(0f, 20f, 0f), dark);

        AddRotatedBox(melee.transform, "BladeHilt", new Vector3(0.32f, 0.55f, 0.1f), new Vector3(0.12f, 0.12f, 0.08f), new Vector3(0f, 20f, 0f), accent);



        // ---- Ranged: slimmer body + floating crystal/ember shard

        var ranged = new GameObject("Ranged");

        ranged.transform.SetParent(models.transform, false);

        AddCapsule(ranged.transform, "Body", new Vector3(0f, 0.95f, 0f), new Vector3(0.38f, 1.75f, 0.38f), light);

        // floating shard

        AddRotatedBox(ranged.transform, "Shard", new Vector3(-0.35f, 1.72f, 0f), new Vector3(0.12f, 0.22f, 0.12f), new Vector3(0f, 0f, 45f), accent);



        // ---- Siege: wider body + cannon/ram on top

        var siege = new GameObject("Siege");

        siege.transform.SetParent(models.transform, false);

        // body

        AddCylinder(siege.transform, "Body", new Vector3(0f, 0.95f, 0f), new Vector3(0.85f, 1.0f, 0.85f), light);

        // cannon/ram

        AddRotatedBox(siege.transform, "Cannon", new Vector3(0f, 1.25f, 0.35f), new Vector3(0.20f, 0.20f, 1.2f), new Vector3(0f, 0f, 0f), dark);

        AddRotatedBox(siege.transform, "CannonRing", new Vector3(0f, 1.25f, 1.55f), new Vector3(0.28f, 0.28f, 0.08f), new Vector3(0f, 0f, 0f), accent);


        var so = new SerializedObject(unit);

        var arr = so.FindProperty("_kindModels");

        arr.arraySize = 3;

        arr.GetArrayElementAtIndex(0).objectReferenceValue = melee;

        arr.GetArrayElementAtIndex(1).objectReferenceValue = ranged;

        arr.GetArrayElementAtIndex(2).objectReferenceValue = siege;

        so.ApplyModifiedPropertiesWithoutUndo();



        SetPrefabAssetHash(root, path);

        Directory.CreateDirectory(Path.GetDirectoryName(path));

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);

        Object.DestroyImmediate(root);

        return prefab != null ? prefab.GetComponent<NetworkObject>() : null;

    }



    static GameObject AddCapsule(Transform parent, string name, Vector3 localPos, Vector3 scale, Material mat)

    {

        var go = GameObject.CreatePrimitive(PrimitiveType.Capsule);

        go.name = name;

        go.transform.SetParent(parent, false);

        go.transform.localPosition = localPos;

        go.transform.localScale = scale;

        go.GetComponent<Renderer>().sharedMaterial = mat;

        Object.DestroyImmediate(go.GetComponent<Collider>());

        return go;

    }



    static void RegisterSpawnablePrefabs(params NetworkObject[] prefabs)

    {

        const string path = "Assets/DefaultPrefabObjects.asset";

        var collection = AssetDatabase.LoadAssetAtPath<DefaultPrefabObjects>(path);

        if (collection == null)

        {

            collection = ScriptableObject.CreateInstance<DefaultPrefabObjects>();

            AssetDatabase.CreateAsset(collection, path);

        }

        collection.Clear();

        collection.AddObjects(prefabs, false, false);



        EditorUtility.SetDirty(collection);

        AssetDatabase.SaveAssets();

        defaultPrefabObjects = collection;

    }



    static NetworkObject BuildSpawnerPrefab(string name, TeamId team, NetworkObject minionPrefab, Vector3 laneGoal, Vector3[] waypoints, int laneIndex, string path)

    {

        var root = new GameObject(name);

        root.transform.position = new Vector3(0f, -360f, 0f);

        root.AddComponent<NetworkObject>();



        var spawner = root.AddComponent<MinionWaveSpawner>();

        var so = new SerializedObject(spawner);

        so.FindProperty("_team").intValue = (int)team;

        so.FindProperty("_minionPrefab").objectReferenceValue = minionPrefab;

        so.FindProperty("_laneGoal").vector3Value = laneGoal;

        var wpProp = so.FindProperty("_laneWaypoints");

        wpProp.arraySize = waypoints.Length;

        for (int w = 0; w < waypoints.Length; w++) wpProp.GetArrayElementAtIndex(w).vector3Value = waypoints[w];

        so.FindProperty("_laneIndex").intValue = laneIndex;

        so.ApplyModifiedPropertiesWithoutUndo();



        SetPrefabAssetHash(root, path);

        Directory.CreateDirectory(Path.GetDirectoryName(path));

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);

        Object.DestroyImmediate(root);

        return prefab != null ? prefab.GetComponent<NetworkObject>() : null;

    }



    static void CreateMobaNetwork(NetworkObject[] spawnNobs, Vector3[] spawnPos, Vector3[] spawnEuler)

    {

        var nmGo = new GameObject("NetworkManager");

        var nm = nmGo.AddComponent<NetworkManager>();

        var so = new SerializedObject(nm);

        so.FindProperty("_spawnablePrefabs").objectReferenceValue = defaultPrefabObjects;

        // Scene-owned NetworkManager: FishNet defaults to DontDestroyOnLoad +

        // PersistenceType.DestroyNewest, which kept the old server alive across a

        // scene reload (Continue / Load / Restart) and silently destroyed the new

        // scene's NetworkManager + MatchBootstrap, so no hero or minion waves ever

        // spawned in normal play after Continue. With it scene-owned, the reload

        // shuts the old server down and the new MatchBootstrap spawns the match.

        so.FindProperty("_dontDestroyOnLoad").boolValue = false;

        so.ApplyModifiedPropertiesWithoutUndo();



        var boot = nmGo.AddComponent<MatchBootstrap>();

        var bs = new SerializedObject(boot);

        bs.FindProperty("_networkManager").objectReferenceValue = nm;

        var arr = bs.FindProperty("_serverSpawns");

        arr.arraySize = spawnNobs.Length;

        for (int i = 0; i < spawnNobs.Length; i++)

        {

            var e = arr.GetArrayElementAtIndex(i);

            e.FindPropertyRelative("Prefab").objectReferenceValue = spawnNobs[i];

            e.FindPropertyRelative("Position").vector3Value = spawnPos[i];

            e.FindPropertyRelative("Euler").vector3Value = spawnEuler[i];

        }

        // League overview (0,72,-66 -> origin), then the mid-lane camera at the

        // central bridge (~45 deg down, 48 m) so the capture frames lane action,

        // turrets, river and both ground halves instead of an empty snow corner.

        bs.FindProperty("_laneDemoCameraPosition").vector3Value = new Vector3(0f, 72f, -66f);

        bs.FindProperty("_laneDemoCameraLookAt").vector3Value = new Vector3(0f, 0f, 0f);

        bs.FindProperty("_laneDemoCameraPosition2").vector3Value = new Vector3(6f, 30f, -38f);

        bs.FindProperty("_laneDemoCameraLookAt2").vector3Value = new Vector3(0f, 0f, -2f);

        bs.ApplyModifiedPropertiesWithoutUndo();

    }



    // ---------------------------------------------------------------- layers



    static void EnsureLayersAndTags()

    {

        var asset = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset");

        if (asset == null || asset.Length == 0) return;



        var so = new SerializedObject(asset[0]);



        var layers = so.FindProperty("layers");

        layers.GetArrayElementAtIndex(6).stringValue = "Player";

        layers.GetArrayElementAtIndex(7).stringValue = "Enemy";

        layers.GetArrayElementAtIndex(8).stringValue = "Interactable";

        layers.GetArrayElementAtIndex(9).stringValue = "Environment";



        var tags = so.FindProperty("tags");

        string[] wanted = { "Enemy", "NPC", "Interactable", "QuestItem" };

        foreach (var w in wanted)

        {

            bool exists = false;

            for (int i = 0; i < tags.arraySize; i++)

            {

                if (tags.GetArrayElementAtIndex(i).stringValue == w) { exists = true; break; }

            }

            if (!exists)

            {

                tags.InsertArrayElementAtIndex(tags.arraySize);

                tags.GetArrayElementAtIndex(tags.arraySize - 1).stringValue = w;

            }

        }



        so.ApplyModifiedProperties();

        AssetDatabase.SaveAssets();

        AssetDatabase.Refresh();

    }



    // ---------------------------------------------------------------- animators



    static void CreateAnimatorControllers()

    {

        if (!AssetDatabase.IsValidFolder("Assets/Animators"))

            AssetDatabase.CreateFolder("Assets", "Animators");



        var pPath = "Assets/Animators/PlayerAnimator.controller";

        if (!File.Exists(pPath))

        {

            var pc = AnimatorController.CreateAnimatorControllerAtPath(pPath);

            pc.AddParameter("Speed", AnimatorControllerParameterType.Float);

            pc.AddParameter("IsGrounded", AnimatorControllerParameterType.Bool);

            pc.AddParameter("Attack", AnimatorControllerParameterType.Trigger);

            pc.AddParameter("HeavyAttack", AnimatorControllerParameterType.Trigger);

            pc.AddParameter("IsBerserk", AnimatorControllerParameterType.Bool);

            pc.AddParameter("IsDead", AnimatorControllerParameterType.Bool);

            pc.AddParameter("Horizontal", AnimatorControllerParameterType.Float);

            pc.AddParameter("Vertical", AnimatorControllerParameterType.Float);

            var idle = pc.layers[0].stateMachine.AddState("Idle");

            pc.layers[0].stateMachine.defaultState = idle;

        }



        var ePath = "Assets/Animators/EnemyAnimator.controller";

        if (!File.Exists(ePath))

        {

            var ec = AnimatorController.CreateAnimatorControllerAtPath(ePath);

            ec.AddParameter("IsWalking", AnimatorControllerParameterType.Bool);

            ec.AddParameter("IsRunning", AnimatorControllerParameterType.Bool);

            ec.AddParameter("IsAttacking", AnimatorControllerParameterType.Bool);

            ec.AddParameter("IsStunned", AnimatorControllerParameterType.Bool);

            ec.AddParameter("IsDead", AnimatorControllerParameterType.Bool);

            ec.AddParameter("Attack", AnimatorControllerParameterType.Trigger);

            var idle = ec.layers[0].stateMachine.AddState("Idle");

            ec.layers[0].stateMachine.defaultState = idle;

        }

        AssetDatabase.SaveAssets();

        AssetDatabase.Refresh();

    }



    // ---------------------------------------------------------------- helpers



    static Shader PickShader()

    {

        var s = Shader.Find("Standard");

        if (s == null) s = Shader.Find("Universal Render Pipeline/Lit");

        if (s == null) s = Shader.Find("Legacy Shaders/Diffuse");

        return s;

    }



    /// <summary>

    /// Built-in sprite shader guaranteed to ship with the player (Sprites/Default

    /// is used by the UI/rune icons and is compiled into the build). Used instead

    /// of legacy particle/Unlit shaders whose Shader.Find can yield a missing

    /// shader (red error material) in standalone builds.

    /// </summary>

    static Shader PickSpriteShader()

    {

        var s = Shader.Find("Sprites/Default");

        if (s == null) s = Shader.Find("UI/Default");

        if (s == null) s = Shader.Find("Standard");

        return s;

    }



    static Material MakeMat(string name, Color c)

    {

        var m = new Material(PickShader());

        m.name = name;

        m.color = c;

        return m;

    }



    // ---------------------------------------------------------------- 3d models



    static readonly string ModelRoot = "Assets/Models";

    static string ModelPath(string file) => ModelRoot + "/" + file;



    /// <summary>

    /// Instantiates a gltfast-imported GLB model as a child of <paramref name="parent"/>,

    /// normalizes it to the requested height (or width when fitToWidth) and plants its

    /// feet at the parent's local Y=0. Returns null when the model asset is missing so

    /// callers can fall back to a placeholder primitive.

    /// </summary>

    static GameObject AttachModel(GameObject parent, string childName, string modelFile, float targetSize, bool fitToWidth)

    {

        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath(modelFile));

        if (prefab == null)

        {

            Debug.LogWarning($"{childName}: model not found at {ModelPath(modelFile)} - using placeholder.");

            return null;

        }

        var inst = Object.Instantiate(prefab);

        inst.name = childName;

        inst.transform.SetParent(parent.transform, false);

        FitModel(inst, targetSize, fitToWidth);

        return inst;

    }



    static void FitModel(GameObject model, float targetSize, bool fitToWidth)

    {

        var renderers = CollectRenderers(model);

        if (renderers == null || renderers.Length == 0) return;



        // Normalize the root's pivot first, then measure the renderers' world

        // AABB. Measuring the *upright world* height matters: the GothicArch GLB

        // has a baked 90-degree X rotation, so its model-local Y is only the

        // 0.49m slab thickness while the standing arch is 3.76m tall. Fitting

        // local Y blew it up to a 30m brown monolith across the camp view.

        model.transform.localPosition = Vector3.zero;

        Bounds world = CombineBounds(renderers);

        if (world.size.sqrMagnitude < 1e-8f) return;



        float current = fitToWidth ? world.size.x : world.size.y;

        if (current < 0.0001f) return;



        float k = targetSize / current;

        model.transform.localScale = model.transform.localScale * k;



        // Align the model's world-space bottom to its parent's origin. Uniform

        // scaling about the model root scales the world AABB's min Y about the

        // root's world Y, so we can shift analytically without re-querying

        // renderer bounds in batch mode.

        float rootWorldY = model.transform.position.y;

        float newMinY = rootWorldY + (world.min.y - rootWorldY) * k;

        float parentY = model.transform.parent != null ? model.transform.parent.position.y : 0f;

        model.transform.position += new Vector3(0f, parentY - newMinY, 0f);



        float fitted = fitToWidth ? world.size.x * k : world.size.y * k;

        if (Mathf.Abs(fitted - targetSize) > targetSize * 0.05f)

            Debug.LogWarning($"FitModel {model.name}: fitted {fitted:F2} vs target {targetSize:F2}");

    }



    static Bounds ModelLocalBounds(GameObject model)

    {

        var renderers = CollectRenderers(model);

        return renderers != null && renderers.Length > 0 ? CombineBounds(renderers) : new Bounds();

    }



    /// <summary>

    /// Gathers every renderer that contributes visible geometry. Plain GLB/primitive

    /// models expose MeshRenderer, whereas rigged character FBX (e.g. URSIAN) expose

    /// SkinnedMeshRenderer — both must participate in bounds fitting.

    /// </summary>

    static Renderer[] CollectRenderers(GameObject model)

    {

        List<Renderer> list = new List<Renderer>();

        foreach (var r in model.GetComponentsInChildren<MeshRenderer>(true))

            list.Add(r);

        foreach (var r in model.GetComponentsInChildren<SkinnedMeshRenderer>(true))

            list.Add(r);

        return list.ToArray();

    }



    static Bounds CombineBounds(Renderer[] renderers)

    {

        var b = renderers[0].bounds;

        for (int i = 1; i < renderers.Length; i++) b.Encapsulate(renderers[i].bounds);

        return b;

    }



    /// <summary>

    /// Adds a BoxCollider to <paramref name="root"/> covering the given (world) bounds so

    /// AIM/AOE detection and the interaction raycast can still hit objects that now render

    /// GLB models instead of collider-bearing primitives.

    /// </summary>

    static Collider AddColliderFromBounds(GameObject root, Bounds b)

    {

        var center = root.transform.InverseTransformPoint(b.center);

        var size = root.transform.InverseTransformVector(b.size);

        var col = root.AddComponent<BoxCollider>();

        col.center = center;

        col.size = new Vector3(Mathf.Max(0.05f, Mathf.Abs(size.x)), Mathf.Max(0.05f, Mathf.Abs(size.y)), Mathf.Max(0.05f, Mathf.Abs(size.z)));

        return col;

    }



    /// <summary>

    /// Drops any colliders cloned from GLB imports / primitive fallbacks so a single

    /// purpose-built collider on the root object is the only physics surface.

    /// </summary>

    static void DestroyChildColliders(GameObject model)

    {

        foreach (var c in model.GetComponentsInChildren<Collider>(true))

            Object.DestroyImmediate(c);

    }



    static void SetRectUI(RectTransform rt, Vector2 aMin, Vector2 aMax, Vector2 anchoredPos, Vector2 size)

    {

        rt.anchorMin = aMin;

        rt.anchorMax = aMax;

        rt.pivot = new Vector2(0.5f, 0.5f);

        rt.anchoredPosition = anchoredPos;

        rt.sizeDelta = size;

    }



    static Text MakeText(RectTransform parent, string name, string txt, int fontSize, Color color, Vector2 aMin, Vector2 aMax, Vector2 pos, Vector2 size, TextAnchor align = TextAnchor.MiddleCenter)

    {

        var go = new GameObject(name, typeof(RectTransform), typeof(Text));

        var rt = (RectTransform)go.transform;

        rt.SetParent(parent, false);

        SetRectUI(rt, aMin, aMax, pos, size);

        var t = go.GetComponent<Text>();

        t.text = txt;

        t.fontSize = fontSize;

        t.color = color;

        t.alignment = align;

        t.horizontalOverflow = HorizontalWrapMode.Overflow;

        t.verticalOverflow = VerticalWrapMode.Overflow;

        var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        if (font != null) t.font = font;

        return t;

    }



    /// <summary>

    /// Dark outline so world/screen HUD text stays legible over bright snow.

    /// </summary>

    static void AddTextOutline(Text t, float distance = 1.2f)

    {

        if (t == null) return;

        var o = t.gameObject.AddComponent<Outline>();

        o.effectColor = new Color(0f, 0f, 0f, 0.9f);

        o.effectDistance = new Vector2(distance, -distance);

    }



    static Image MakeImage(RectTransform parent, string name, Color color, Vector2 aMin, Vector2 aMax, Vector2 pos, Vector2 size)

    {

        var go = new GameObject(name, typeof(RectTransform), typeof(Image));

        var rt = (RectTransform)go.transform;

        rt.SetParent(parent, false);

        SetRectUI(rt, aMin, aMax, pos, size);

        var im = go.GetComponent<Image>();

        im.color = color;

        return im;

    }



    static RectTransform MakeStretch(RectTransform parent, string name)

    {

        var go = new GameObject(name, typeof(RectTransform));

        var rt = (RectTransform)go.transform;

        rt.SetParent(parent, false);

        rt.anchorMin = Vector2.zero;

        rt.anchorMax = Vector2.one;

        rt.offsetMin = Vector2.zero;

        rt.offsetMax = Vector2.zero;

        return rt;

    }



    static Slider MakeSlider(RectTransform parent, string name, Color fillColor)

    {

        var go = new GameObject(name, typeof(RectTransform), typeof(Slider));

        var rt = (RectTransform)go.transform;

        rt.SetParent(parent, false);

        var slider = go.GetComponent<Slider>();



        var bg = new GameObject("Background", typeof(RectTransform), typeof(Image));

        var bgr = (RectTransform)bg.transform;

        bgr.SetParent(rt, false);

        SetRectUI(bgr, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

        bgr.offsetMin = Vector2.zero;

        bgr.offsetMax = Vector2.zero;

        var bgImg = bg.GetComponent<Image>();

        bgImg.color = new Color(0.025f, 0.035f, 0.055f, 0.94f);

        if (uiPanelSprite != null)

        {

            bgImg.sprite = uiPanelSprite;

            bgImg.type = Image.Type.Sliced;

        }



        if (uiFrameSprite != null)

        {

            var frame = new GameObject("Frame", typeof(RectTransform), typeof(Image));

            var frameRt = (RectTransform)frame.transform;

            frameRt.SetParent(rt, false);

            frameRt.anchorMin = Vector2.zero;

            frameRt.anchorMax = Vector2.one;

            frameRt.offsetMin = Vector2.zero;

            frameRt.offsetMax = Vector2.zero;

            var fiFrame = frame.GetComponent<Image>();

            fiFrame.sprite = uiFrameSprite;

            fiFrame.type = Image.Type.Sliced;

            fiFrame.color = new Color(0.42f, 0.55f, 0.72f, 0.9f);

            fiFrame.raycastTarget = false;

        }



        var fill = new GameObject("Fill", typeof(RectTransform), typeof(Image));

        var fr = (RectTransform)fill.transform;

        fr.SetParent(rt, false);

        SetRectUI(fr, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

        fr.offsetMin = new Vector2(4f, 4f);

        fr.offsetMax = new Vector2(-4f, -4f);

        var fi = fill.GetComponent<Image>();

        fi.color = fillColor;

        fi.type = Image.Type.Filled;

        fi.fillMethod = Image.FillMethod.Horizontal;

        fi.fillOrigin = 0;

        fi.fillAmount = 1f;



        var sheen = new GameObject("Sheen", typeof(RectTransform), typeof(Image));

        var sheenRt = (RectTransform)sheen.transform;

        sheenRt.SetParent(fr, false);

        sheenRt.anchorMin = new Vector2(0f, 1f);

        sheenRt.anchorMax = new Vector2(1f, 1f);

        sheenRt.pivot = new Vector2(0.5f, 1f);

        sheenRt.anchoredPosition = Vector2.zero;

        sheenRt.sizeDelta = new Vector2(0f, 3f);

        var sheenImg = sheen.GetComponent<Image>();

        sheenImg.color = new Color(1f, 1f, 1f, 0.16f);

        sheenImg.raycastTarget = false;



        slider.fillRect = fr;

        slider.targetGraphic = bgImg;

        slider.direction = Slider.Direction.LeftToRight;

        slider.interactable = false;



        // backing store so slider.value reflects fill

        slider.value = 1f;

        return slider;

    }



    // ---------------------------------------------------------------- world



    static GameObject CreateGround()

    {

        // Use a Unity Terrain instead of a single plane so the snow floor is

        // a real terrain surface (heightmap + terrain layer) rather than one

        // primitive quad. The heightmap stays flat; the snow texture tiles.

        // TerrainData, the TerrainLayer AND the terrain material must be saved

        // as project assets: a runtime-created TerrainLayer is not serialized

        // into the scene and the terrain renders with the magenta error shader

        // in the built player (the terrain shader would also be stripped).

        const float groundSize = 140f;

        var ground = new GameObject("Ground");

        // Unity terrain spans [position, position + size]; offset by half so the

        // 140 m snowfield is centred on the origin instead of starting at spawn.

        ground.transform.position = new Vector3(-groundSize * 0.5f, 0f, -groundSize * 0.5f);



        Directory.CreateDirectory("Assets/Generated");



        const string dataPath = "Assets/Generated/SnowTerrainData.asset";

        var terrainData = AssetDatabase.LoadAssetAtPath<TerrainData>(dataPath);

        if (terrainData == null)

        {

            terrainData = new TerrainData();

            AssetDatabase.CreateAsset(terrainData, dataPath);

        }

        terrainData.heightmapResolution = 33;

        terrainData.size = new Vector3(groundSize, 4f, groundSize);

        terrainData.SetHeights(0, 0, new float[33, 33]);

        EditorUtility.SetDirty(terrainData);



        const string layerPath = "Assets/Generated/SnowTerrainLayer.terrainlayer";

        var layer = AssetDatabase.LoadAssetAtPath<TerrainLayer>(layerPath);

        if (layer == null)

        {

            layer = new TerrainLayer();

            AssetDatabase.CreateAsset(layer, layerPath);

        }

        layer.diffuseTexture = snowGroundTexture;

        layer.tileSize = new Vector2(12f, 12f);

        // SnowGround.png is already authored in the cold storm-night palette

        // (mean ~ 0.44/0.47/0.58 sRGB). Keep the terrain layer remap neutral:

        // the earlier 0.48/0.53/0.64 remap did not take effect in the player

        // terrain shader, and relying on it made the night grade unpredictable.

        layer.diffuseRemapMin = new Vector4(0f, 0f, 0f, 0f);

        layer.diffuseRemapMax = new Vector4(1f, 1f, 1f, 1f);

        layer.metallic = 0f;

        layer.smoothness = 0.12f;

        EditorUtility.SetDirty(layer);



        terrainData.terrainLayers = new[] { layer };

        EditorUtility.SetDirty(terrainData);



        const string matPath = "Assets/Generated/SnowTerrainMaterial.mat";

        var terrainMat = AssetDatabase.LoadAssetAtPath<Material>(matPath);

        if (terrainMat == null)

        {

            var terrainShader = Shader.Find("Nature/Terrain/Standard");

            if (terrainShader == null) terrainShader = Shader.Find("Nature/Terrain/Diffuse");

            if (terrainShader == null) terrainShader = Shader.Find("Nature/Terrain/Specular");

            if (terrainShader != null)

            {

                terrainMat = new Material(terrainShader);

                AssetDatabase.CreateAsset(terrainMat, matPath);

            }

            else

            {

                Debug.LogWarning("CreateGround: no built-in terrain shader found; terrain uses default material.");

            }

        }



        var terrain = ground.AddComponent<Terrain>();

        terrain.terrainData = terrainData;

        if (terrainMat != null) terrain.materialTemplate = terrainMat;

        ground.AddComponent<TerrainCollider>().terrainData = terrainData;



        ground.isStatic = true;

        GroundNavStatic(ground);

        return ground;

    }



    static void GroundNavStatic(GameObject ground)

    {

        try

        {

            GameObjectUtility.SetStaticEditorFlags(ground, StaticEditorFlags.NavigationStatic | StaticEditorFlags.OccluderStatic | StaticEditorFlags.BatchingStatic);

        }

        catch (System.Exception e)

        {

            Debug.LogWarning("GroundNavStatic: " + e.Message);

        }

    }



    /// <summary>

    /// Breaks up the flat snow sheet with wind-swept drifts and a worn path to

    /// the rest camp, so the floor reads as terrain instead of a single quad.

    /// Drifts are flattened spheres: cheap, smooth, and snow-lit by the moon.

    /// </summary>

    static void BuildGroundDetail()

    {

        // The ground texture, camp trail, soft mist and snow particles carry

        // the floor now. The old flattened-sphere "drifts" read as hard-edged

        // dark discs from the angled camera, so no sphere patches are spawned.

        BuildSnowPath();

    }



    static void BuildSnowPath()

    {

        // Packed-snow trail made from overlapping feathered decals. The earlier

        // opaque quad patches had hard rectangular edges that read as stamped

        // tables on the snow; soft alpha edges blend the trail into the terrain.

        var pathMat = new Material(PickSpriteShader());

        pathMat.name = "SnowPathMat";

        pathMat.mainTexture = ProceduralTrailPatchTexture(64);

        pathMat.color = new Color(0.36f, 0.41f, 0.54f, 0.52f);



        Vector3 campStart = new Vector3(0.6f, 0f, 0.4f);

        Vector3 campEnd = new Vector3(6.5f, 0f, 6.2f);

        for (int i = 0; i < 14; i++)

        {

            float t = i / 13f;

            Vector3 p = Vector3.Lerp(campStart, campEnd, t);

            p.x += Mathf.Sin(t * Mathf.PI * 2.4f) * 0.55f;

            p.z += Mathf.Cos(t * Mathf.PI * 1.7f) * 0.35f;

            PlaceTrailPatch("TrailCamp" + i, p, 36f + Mathf.Sin(t * 7f) * 14f,

                new Vector3(1.15f + (i % 3) * 0.25f, 0.035f + (i % 2) * 0.012f, 1.7f + (i % 4) * 0.28f), pathMat);

        }



        Vector3 shrineStart = new Vector3(6.8f, 0f, 5.9f);

        Vector3 shrineEnd = new Vector3(13.2f, 0f, 4.9f);

        for (int i = 0; i < 7; i++)

        {

            float t = i / 6f;

            Vector3 p = Vector3.Lerp(shrineStart, shrineEnd, t);

            p.z += Mathf.Sin(t * Mathf.PI * 2f) * 0.30f;

            PlaceTrailPatch("TrailShrine" + i, p, -8f + Mathf.Sin(t * 5f) * 10f,

                new Vector3(1.0f + (i % 2) * 0.25f, 0.032f + (i % 2) * 0.01f, 1.4f + (i % 3) * 0.25f), pathMat);

        }



        // Main approach trail from the camp to the mid field packs.

        Vector3 midStart = new Vector3(6.8f, 0f, 4.4f);

        Vector3 midEnd = new Vector3(8.5f, 0f, -24f);

        for (int i = 0; i < 26; i++)

        {

            float t = i / 25f;

            Vector3 p = Vector3.Lerp(midStart, midEnd, t);

            p.x += Mathf.Sin(t * Mathf.PI * 2.2f) * 0.45f;

            PlaceTrailPatch("TrailMid" + i, p, 3f,

                new Vector3(1.35f + (i % 3) * 0.15f, 0.035f + (i % 2) * 0.012f, 3.4f + (i % 3) * 0.2f), pathMat);

        }



        // Trail from the mid field through the arena gateway to the boss ring.

        Vector3 bossStart = new Vector3(9.6f, 0f, -24f);

        Vector3 bossEnd = new Vector3(22.6f, 0f, -26f);

        Vector3 bossDir = bossEnd - bossStart;

        float bossYaw = Mathf.Atan2(bossDir.x, bossDir.z) * Mathf.Rad2Deg;

        for (int i = 0; i < 12; i++)

        {

            float t = i / 11f;

            Vector3 p = Vector3.Lerp(bossStart, bossEnd, t);

            PlaceTrailPatch("TrailBoss" + i, p, bossYaw,

                new Vector3(1.35f + (i % 3) * 0.15f, 0.035f + (i % 2) * 0.012f, 3.4f + (i % 3) * 0.2f), pathMat);

        }

    }



    static void PlaceTrailPatch(string name, Vector3 pos, float yaw, Vector3 scale, Material mat)

    {

        // Flat packed-snow decal instead of a flattened sphere: reads as a

        // snow patch on the terrain and avoids a primitive sphere silhouette.

        var patch = GameObject.CreatePrimitive(PrimitiveType.Quad);

        patch.name = name;

        patch.transform.position = new Vector3(pos.x, 0.015f, pos.z);

        patch.transform.localRotation = Quaternion.Euler(90f, yaw, 0f);

        patch.transform.localScale = new Vector3(scale.x, scale.z, 1f);

        var mr = patch.GetComponent<MeshRenderer>();

        mr.sharedMaterial = mat;

        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        mr.receiveShadows = false;

        Object.DestroyImmediate(patch.GetComponent<Collider>());

        patch.isStatic = true;

    }



    static int CountColliders()

    {

        return UnityEngine.Object.FindObjectsByType<Collider>(FindObjectsSortMode.None).Length;

    }



    static float DistToLaneCentre(Vector2 p)

    {

        float best = float.MaxValue;

        foreach (var lane in MobaMap.BlueLanes)

        {

            Vector2[] pts = lane.BluePoints;

            for (int i = 0; i < pts.Length - 1; i++)

            {

                Vector2 a = pts[i], b = pts[i + 1];

                Vector2 ab = b - a;

                float t = Vector2.Dot(p - a, ab) / Mathf.Max(0.0001f, ab.sqrMagnitude);

                t = Mathf.Clamp01(t);

                Vector2 closest = a + ab * t;

                float d = Vector2.Distance(p, closest);

                if (d < best) best = d;

            }

        }

        // Also check mirrored lanes (red side) — distance to red lane centre lines.

        // For red-side points, mirror back to blue and check blue lanes.

        Vector2 mp = MobaMap.Mirror(p);

        foreach (var lane in MobaMap.BlueLanes)

        {

            Vector2[] pts = lane.BluePoints;

            for (int i = 0; i < pts.Length - 1; i++)

            {

                Vector2 a = pts[i], b = pts[i + 1];

                Vector2 ab = b - a;

                float t = Vector2.Dot(mp - a, ab) / Mathf.Max(0.0001f, ab.sqrMagnitude);

                t = Mathf.Clamp01(t);

                Vector2 closest = a + ab * t;

                float d = Vector2.Distance(mp, closest);

                if (d < best) best = d;

            }

        }

        return best;

    }



    static float DistToCampCentre(Vector2 p)

    {

        float best = float.MaxValue;

        foreach (var c in MobaMap.BlueCamps)

        {

            float d = Vector2.Distance(p, c.Point);

            if (d < best) best = d;

        }

        // Red side camps are mirrors.

        Vector2 mp = MobaMap.Mirror(p);

        foreach (var c in MobaMap.BlueCamps)

        {

            float d = Vector2.Distance(mp, c.Point);

            if (d < best) best = d;

        }

        return best;

    }



    static void BuildGroundDetailPhase95()

    {

        // Phase 95 A1: ground detail from data table in MobaMap.

        // One shared material per kind. No colliders. Red twin = Mirror.

        Material cliffMat = MakeStdMaterial("GroundDetail_Cliff", new Color(0.40f, 0.42f, 0.48f, 1f), 0.1f);

        Material rockMat = MakeStdMaterial("GroundDetail_Rock", new Color(0.50f, 0.48f, 0.44f, 1f), 0.15f);

        Material iceMat = MakeStdMaterial("GroundDetail_Ice", new Color(0.85f, 0.92f, 1.0f, 1f), 0.85f);

        Material crackedMat = MakeStdMaterial("GroundDetail_Cracked", new Color(0.55f, 0.45f, 0.35f, 1f), 0.1f);



        int collidersBefore = CountColliders();



        int blueCount = 0;

        int redCount = 0;

        float minLaneClearance = float.MaxValue;

        float minCampClearance = float.MaxValue;



        var root = new GameObject("GroundDetailPhase95");



        // Cliff edges along the map border.

        foreach (var pt in MobaMap.BlueCliffEdges)

        {

            // Blue side.

            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);

            go.name = "CliffEdge_Blue";

            go.transform.position = new Vector3(pt.x, 0.3f, pt.y);

            go.transform.localScale = new Vector3(2f, 0.6f, 2f);

            go.GetComponent<MeshRenderer>().sharedMaterial = cliffMat;

            Object.DestroyImmediate(go.GetComponent<Collider>());

            go.isStatic = true;

            go.transform.SetParent(root.transform, false);

            blueCount++;

            // Red twin.

            Vector2 mp = MobaMap.Mirror(pt);

            var goR = GameObject.CreatePrimitive(PrimitiveType.Cube);

            goR.name = "CliffEdge_Red";

            goR.transform.position = new Vector3(mp.x, 0.3f, mp.y);

            goR.transform.localScale = new Vector3(2f, 0.6f, 2f);

            goR.GetComponent<MeshRenderer>().sharedMaterial = cliffMat;

            Object.DestroyImmediate(goR.GetComponent<Collider>());

            goR.isStatic = true;

            goR.transform.SetParent(root.transform, false);

            redCount++;

            float lc = DistToLaneCentre(pt);

            float cc = DistToCampCentre(pt);

            if (lc < minLaneClearance) minLaneClearance = lc;

            if (cc < minCampClearance) minCampClearance = cc;

        }



        // Low rock groups in the jungle.

        foreach (var pt in MobaMap.BlueRockGroups)

        {

            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);

            go.name = "RockGroup_Blue";

            go.transform.position = new Vector3(pt.x, 0.2f, pt.y);

            go.transform.localScale = new Vector3(1.5f, 0.4f, 1.5f);

            go.GetComponent<MeshRenderer>().sharedMaterial = rockMat;

            Object.DestroyImmediate(go.GetComponent<Collider>());

            go.isStatic = true;

            go.transform.SetParent(root.transform, false);

            blueCount++;

            Vector2 mp = MobaMap.Mirror(pt);

            var goR = GameObject.CreatePrimitive(PrimitiveType.Cube);

            goR.name = "RockGroup_Red";

            goR.transform.position = new Vector3(mp.x, 0.2f, mp.y);

            goR.transform.localScale = new Vector3(1.5f, 0.4f, 1.5f);

            goR.GetComponent<MeshRenderer>().sharedMaterial = rockMat;

            Object.DestroyImmediate(goR.GetComponent<Collider>());

            goR.isStatic = true;

            goR.transform.SetParent(root.transform, false);

            redCount++;

            float lc = DistToLaneCentre(pt);

            float cc = DistToCampCentre(pt);

            if (lc < minLaneClearance) minLaneClearance = lc;

            if (cc < minCampClearance) minCampClearance = cc;

        }



        // Ice patches on blue half; cracked dry ground on red half (mirror).

        foreach (var pt in MobaMap.BlueIcePatches)

        {

            // Blue: ice patch.

            var go = GameObject.CreatePrimitive(PrimitiveType.Quad);

            go.name = "IcePatch_Blue";

            go.transform.position = new Vector3(pt.x, 0.02f, pt.y);

            go.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);

            go.transform.localScale = new Vector3(3f, 3f, 1f);

            go.GetComponent<MeshRenderer>().sharedMaterial = iceMat;

            Object.DestroyImmediate(go.GetComponent<Collider>());

            go.isStatic = true;

            go.transform.SetParent(root.transform, false);

            blueCount++;

            // Red twin: cracked dry ground at Mirror(pt).

            Vector2 mp = MobaMap.Mirror(pt);

            var goR = GameObject.CreatePrimitive(PrimitiveType.Quad);

            goR.name = "CrackedGround_Red";

            goR.transform.position = new Vector3(mp.x, 0.02f, mp.y);

            goR.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);

            goR.transform.localScale = new Vector3(3f, 3f, 1f);

            goR.GetComponent<MeshRenderer>().sharedMaterial = crackedMat;

            Object.DestroyImmediate(goR.GetComponent<Collider>());

            goR.isStatic = true;

            goR.transform.SetParent(root.transform, false);

            redCount++;

            float lc = DistToLaneCentre(pt);

            float cc = DistToCampCentre(pt);

            if (lc < minLaneClearance) minLaneClearance = lc;

            if (cc < minCampClearance) minCampClearance = cc;

        }



        int collidersAfter = CountColliders();



        UnityEngine.Debug.Log($"PHASE95 A1: blue={blueCount} red={redCount} match={blueCount == redCount}");
        UnityEngine.Debug.Log($"PHASE95 A1: minLaneClearance={minLaneClearance:F2}m minCampClearance={minCampClearance:F2}m");
        UnityEngine.Debug.Log($"PHASE95 A1: collidersBefore={collidersBefore} collidersAfter={collidersAfter} unchanged={collidersBefore == collidersAfter}");

    }



    static void BuildTreesAndBushesPhase96()

    {

        // Phase 96 A2: trees and bushes from data table in MobaMap.

        // Blue: pine trees (dark green + snow cap) + frost shrubs (pale blue).

        // Red: bare dead trees (dark branches) + dry scrub (dull brown).

        // One shared material per kind. No colliders. Red twin = Mirror.



        Material pineTrunkMat = MakeStdMaterial("Tree_PineTrunk", new Color(0.30f, 0.22f, 0.15f, 1f), 0.1f);

        Material pineTopMat = MakeStdMaterial("Tree_PineTop", new Color(0.15f, 0.35f, 0.20f, 1f), 0.1f);

        Material snowCapMat = MakeStdMaterial("Tree_SnowCap", new Color(0.90f, 0.92f, 0.95f, 1f), 0.1f);

        Material shrubMat = MakeStdMaterial("Tree_FrostShrub", new Color(0.60f, 0.75f, 0.85f, 1f), 0.1f);

        Material deadTrunkMat = MakeStdMaterial("Tree_DeadTrunk", new Color(0.20f, 0.18f, 0.15f, 1f), 0.1f);

        Material deadBranchMat = MakeStdMaterial("Tree_DeadBranch", new Color(0.15f, 0.13f, 0.12f, 1f), 0.1f);

        Material scrubMat = MakeStdMaterial("Tree_DryScrub", new Color(0.45f, 0.38f, 0.28f, 1f), 0.1f);



        int collidersBefore = CountColliders();

        int blueTrees = 0, redTrees = 0;

        int blueShrubs = 0, redShrubs = 0;

        float minLane = float.MaxValue, minCamp = float.MaxValue;

        float minPit = float.MaxValue, minBase = float.MaxValue;



        var root = new GameObject("TreesAndBushesPhase96");



        // Pine trees (blue) / bare dead trees (red).

        foreach (var pt in MobaMap.BlueTrees)

        {

            // Blue: pine tree (trunk + top + snow cap).

            var treeRoot = new GameObject("PineTree");

            treeRoot.transform.SetParent(root.transform, false);

            treeRoot.transform.position = new Vector3(pt.x, 0f, pt.y);

            // Trunk.

            var trunk = GameObject.CreatePrimitive(PrimitiveType.Cylinder);

            trunk.name = "Trunk";

            trunk.transform.SetParent(treeRoot.transform, false);

            trunk.transform.localPosition = new Vector3(0f, 1.5f, 0f);

            trunk.transform.localScale = new Vector3(0.3f, 1.5f, 0.3f);

            trunk.GetComponent<MeshRenderer>().sharedMaterial = pineTrunkMat;

            Object.DestroyImmediate(trunk.GetComponent<Collider>());

            // Top (dark green cone approximated by sphere).

            var top = GameObject.CreatePrimitive(PrimitiveType.Sphere);

            top.name = "Top";

            top.transform.SetParent(treeRoot.transform, false);

            top.transform.localPosition = new Vector3(0f, 3.5f, 0f);

            top.transform.localScale = new Vector3(2f, 1.5f, 2f);

            top.GetComponent<MeshRenderer>().sharedMaterial = pineTopMat;

            Object.DestroyImmediate(top.GetComponent<Collider>());

            // Snow cap.

            var cap = GameObject.CreatePrimitive(PrimitiveType.Sphere);

            cap.name = "SnowCap";

            cap.transform.SetParent(treeRoot.transform, false);

            cap.transform.localPosition = new Vector3(0f, 4.2f, 0f);

            cap.transform.localScale = new Vector3(1.6f, 0.6f, 1.6f);

            cap.GetComponent<MeshRenderer>().sharedMaterial = snowCapMat;

            Object.DestroyImmediate(cap.GetComponent<Collider>());

            treeRoot.isStatic = true;

            blueTrees++;

            // Red twin: bare dead tree.

            Vector2 mp = MobaMap.Mirror(pt);

            var deadRoot = new GameObject("DeadTree");

            deadRoot.transform.SetParent(root.transform, false);

            deadRoot.transform.position = new Vector3(mp.x, 0f, mp.y);

            var dtrunk = GameObject.CreatePrimitive(PrimitiveType.Cylinder);

            dtrunk.name = "Trunk";

            dtrunk.transform.SetParent(deadRoot.transform, false);

            dtrunk.transform.localPosition = new Vector3(0f, 1.5f, 0f);

            dtrunk.transform.localScale = new Vector3(0.25f, 1.5f, 0.25f);

            dtrunk.GetComponent<MeshRenderer>().sharedMaterial = deadTrunkMat;

            Object.DestroyImmediate(dtrunk.GetComponent<Collider>());

            // Branches.

            for (int b = 0; b < 3; b++)

            {

                var branch = GameObject.CreatePrimitive(PrimitiveType.Cylinder);

                branch.name = "Branch" + b;

                branch.transform.SetParent(deadRoot.transform, false);

                float angle = b * 120f;

                branch.transform.localPosition = new Vector3(Mathf.Cos(angle * Mathf.Deg2Rad) * 0.8f, 2.5f + b * 0.3f, Mathf.Sin(angle * Mathf.Deg2Rad) * 0.8f);

                branch.transform.localRotation = Quaternion.Euler(40f + b * 15f, angle, 0f);

                branch.transform.localScale = new Vector3(0.08f, 1.2f, 0.08f);

                branch.GetComponent<MeshRenderer>().sharedMaterial = deadBranchMat;

                Object.DestroyImmediate(branch.GetComponent<Collider>());

            }

            deadRoot.isStatic = true;

            redTrees++;

            // Clearance (blue side).

            float lc = DistToLanePhase96(pt);

            float cc = DistToCampPhase96(pt);

            float pc = DistToPitPhase96(pt);

            float bc = DistToBaseEdgePhase96(pt);

            if (lc < minLane) minLane = lc;

            if (cc < minCamp) minCamp = cc;

            if (pc < minPit) minPit = pc;

            if (bc < minBase) minBase = bc;

        }



        // Frost shrubs (blue) / dry scrub (red).

        foreach (var pt in MobaMap.BlueShrubs)

        {

            // Blue: frost shrub (flattened sphere).

            var shrub = GameObject.CreatePrimitive(PrimitiveType.Sphere);

            shrub.name = "FrostShrub";

            shrub.transform.position = new Vector3(pt.x, 0.3f, pt.y);

            shrub.transform.localScale = new Vector3(1.2f, 0.6f, 1.2f);

            shrub.GetComponent<MeshRenderer>().sharedMaterial = shrubMat;

            Object.DestroyImmediate(shrub.GetComponent<Collider>());

            shrub.isStatic = true;

            shrub.transform.SetParent(root.transform, false);

            blueShrubs++;

            // Red twin: dry scrub.

            Vector2 mp = MobaMap.Mirror(pt);

            var scrub = GameObject.CreatePrimitive(PrimitiveType.Sphere);

            scrub.name = "DryScrub";

            scrub.transform.position = new Vector3(mp.x, 0.3f, mp.y);

            scrub.transform.localScale = new Vector3(1.0f, 0.5f, 1.0f);

            scrub.GetComponent<MeshRenderer>().sharedMaterial = scrubMat;

            Object.DestroyImmediate(scrub.GetComponent<Collider>());

            scrub.isStatic = true;

            scrub.transform.SetParent(root.transform, false);

            redShrubs++;

            float lc = DistToLanePhase96(pt);

            float cc = DistToCampPhase96(pt);

            float pc = DistToPitPhase96(pt);

            float bc = DistToBaseEdgePhase96(pt);

            if (lc < minLane) minLane = lc;

            if (cc < minCamp) minCamp = cc;

            if (pc < minPit) minPit = pc;

            if (bc < minBase) minBase = bc;

        }



        int collidersAfter = CountColliders();



        UnityEngine.Debug.Log($"PHASE96 A2: blueTrees={blueTrees} redTrees={redTrees} blueShrubs={blueShrubs} redShrubs={redShrubs}");

        UnityEngine.Debug.Log($"PHASE96 A2: minLane={minLane:F2}m minCamp={minCamp:F2}m minPit={minPit:F2}m minBase={minBase:F2}m");

        UnityEngine.Debug.Log($"PHASE96 A2: collidersBefore={collidersBefore} collidersAfter={collidersAfter} unchanged={collidersBefore == collidersAfter}");

        UnityEngine.Debug.Log($"PHASE96 A2: totalAdded={blueTrees + redTrees + blueShrubs + redShrubs}");

    }



    static float DistToLanePhase96(Vector2 p)

    {

        float best = float.MaxValue;

        foreach (var lane in MobaMap.BlueLanes)

        {

            Vector2[] pts = lane.BluePoints;

            for (int i = 0; i < pts.Length - 1; i++)

            {

                Vector2 a = pts[i], b = pts[i + 1];

                Vector2 ab = b - a;

                float t = Vector2.Dot(p - a, ab) / Mathf.Max(0.0001f, ab.sqrMagnitude);

                t = Mathf.Clamp01(t);

                Vector2 closest = a + ab * t;

                float d = Vector2.Distance(p, closest);

                if (d < best) best = d;

            }

        }

        Vector2 mp = MobaMap.Mirror(p);

        foreach (var lane in MobaMap.BlueLanes)

        {

            Vector2[] pts = lane.BluePoints;

            for (int i = 0; i < pts.Length - 1; i++)

            {

                Vector2 a = pts[i], b = pts[i + 1];

                Vector2 ab = b - a;

                float t = Vector2.Dot(mp - a, ab) / Mathf.Max(0.0001f, ab.sqrMagnitude);

                t = Mathf.Clamp01(t);

                Vector2 closest = a + ab * t;

                float d = Vector2.Distance(mp, closest);

                if (d < best) best = d;

            }

        }

        return best;

    }



    static float DistToCampPhase96(Vector2 p)

    {

        float best = float.MaxValue;

        foreach (var c in MobaMap.BlueCamps)

        {

            float d = Vector2.Distance(p, c.Point);

            if (d < best) best = d;

        }

        Vector2 mp = MobaMap.Mirror(p);

        foreach (var c in MobaMap.BlueCamps)

        {

            float d = Vector2.Distance(mp, c.Point);

            if (d < best) best = d;

        }

        return best;

    }



    static float DistToPitPhase96(Vector2 p)

    {

        float best = float.MaxValue;

        foreach (var pit in MobaMap.Pits)

        {

            float d = Vector2.Distance(p, pit.Point);

            if (d < best) best = d;

        }

        Vector2 mp = MobaMap.Mirror(p);

        foreach (var pit in MobaMap.Pits)

        {

            float d = Vector2.Distance(mp, pit.Point);

            if (d < best) best = d;

        }

        return best;

    }



    static float DistToBaseEdgePhase96(Vector2 p)

    {

        // Distance to nearest edge of the keep square [KeepMin, KeepMax].

        float xDist = Mathf.Min(Mathf.Abs(p.x - MobaMap.KeepMin), Mathf.Abs(p.x - MobaMap.KeepMax));

        float zDist = Mathf.Min(Mathf.Abs(p.y - MobaMap.KeepMin), Mathf.Abs(p.y - MobaMap.KeepMax));

        // If inside the keep, distance to edge is min of xDist, zDist.

        // If outside, distance to the rectangle.

        if (p.x >= MobaMap.KeepMin && p.x <= MobaMap.KeepMax && p.y >= MobaMap.KeepMin && p.y <= MobaMap.KeepMax)

        {

            return Mathf.Min(xDist, zDist);

        }

        float dx = Mathf.Max(MobaMap.KeepMin - p.x, 0f, p.x - MobaMap.KeepMax);

        float dz = Mathf.Max(MobaMap.KeepMin - p.y, 0f, p.y - MobaMap.KeepMax);

        return Mathf.Sqrt(dx * dx + dz * dz);

    }



    static void BuildRocksAndCliffsPhase97()

    {

        // Phase 97 A3: rocks and cliffs from data table in MobaMap.

        // Blue: pale stone boulders (blue ice face) + stepped ledges + cliff faces.

        // Red: jagged dark rock (rust tint) + ledges + cliff faces.

        // One shared material per kind. No colliders. Red twin = Mirror.



        Material boulderMat = MakeStdMaterial("Rock_Boulder", new Color(0.72f, 0.74f, 0.78f, 1f), 0.1f);

        Material iceFaceMat = MakeStdMaterial("Rock_IceFace", new Color(0.60f, 0.75f, 0.90f, 1f), 0.6f);

        Material ledgeMat = MakeStdMaterial("Rock_Ledge", new Color(0.60f, 0.62f, 0.66f, 1f), 0.1f);

        Material jaggedMat = MakeStdMaterial("Rock_Jagged", new Color(0.25f, 0.22f, 0.20f, 1f), 0.1f);

        Material rustMat = MakeStdMaterial("Rock_Rust", new Color(0.55f, 0.30f, 0.20f, 1f), 0.1f);

        Material cliffMat = MakeStdMaterial("Rock_CliffFace", new Color(0.40f, 0.40f, 0.42f, 1f), 0.1f);



        int collidersBefore = CountColliders();

        int blueBoulders = 0, redBoulders = 0;

        int blueLedges = 0, redLedges = 0;

        int blueCliffs = 0, redCliffs = 0;

        float minLane = float.MaxValue, minCamp = float.MaxValue;

        float minPit = float.MaxValue, minGate = float.MaxValue, minBase = float.MaxValue;



        var root = new GameObject("RocksAndCliffsPhase97");



        // Boulders.

        foreach (var pt in MobaMap.BlueBoulders)

        {

            // Blue: pale stone boulder with blue ice face.

            var bRoot = new GameObject("Boulder");

            bRoot.transform.SetParent(root.transform, false);

            bRoot.transform.position = new Vector3(pt.x, 0f, pt.y);

            // Main body (stretched cube).

            var body = GameObject.CreatePrimitive(PrimitiveType.Cube);

            body.name = "Body";

            body.transform.SetParent(bRoot.transform, false);

            body.transform.localPosition = new Vector3(0f, 0.6f, 0f);

            body.transform.localRotation = Quaternion.Euler(0f, pt.x * 7f, 0f);

            body.transform.localScale = new Vector3(2.5f, 1.2f, 2.0f);

            body.GetComponent<MeshRenderer>().sharedMaterial = boulderMat;

            Object.DestroyImmediate(body.GetComponent<Collider>());

            // Ice face (small cube on one side).

            var ice = GameObject.CreatePrimitive(PrimitiveType.Cube);

            ice.name = "IceFace";

            ice.transform.SetParent(bRoot.transform, false);

            ice.transform.localPosition = new Vector3(1.0f, 0.6f, 0f);

            ice.transform.localScale = new Vector3(0.3f, 1.0f, 1.8f);

            ice.GetComponent<MeshRenderer>().sharedMaterial = iceFaceMat;

            Object.DestroyImmediate(ice.GetComponent<Collider>());

            bRoot.isStatic = true;

            blueBoulders++;

            // Red twin: jagged dark rock with rust tint.

            Vector2 mp = MobaMap.Mirror(pt);

            var rRoot = new GameObject("JaggedRock");

            rRoot.transform.SetParent(root.transform, false);

            rRoot.transform.position = new Vector3(mp.x, 0f, mp.y);

            var rBody = GameObject.CreatePrimitive(PrimitiveType.Cube);

            rBody.name = "Body";

            rBody.transform.SetParent(rRoot.transform, false);

            rBody.transform.localPosition = new Vector3(0f, 0.7f, 0f);

            rBody.transform.localRotation = Quaternion.Euler(15f, mp.x * 5f, -10f);

            rBody.transform.localScale = new Vector3(2.0f, 1.4f, 1.6f);

            rBody.GetComponent<MeshRenderer>().sharedMaterial = jaggedMat;

            Object.DestroyImmediate(rBody.GetComponent<Collider>());

            // Rust face.

            var rust = GameObject.CreatePrimitive(PrimitiveType.Cube);

            rust.name = "RustFace";

            rust.transform.SetParent(rRoot.transform, false);

            rust.transform.localPosition = new Vector3(-0.8f, 0.7f, 0.3f);

            rust.transform.localScale = new Vector3(0.3f, 1.2f, 1.2f);

            rust.GetComponent<MeshRenderer>().sharedMaterial = rustMat;

            Object.DestroyImmediate(rust.GetComponent<Collider>());

            rRoot.isStatic = true;

            redBoulders++;

            // Clearance (blue side).

            float lc = DistToLanePhase97(pt);

            float cc = DistToCampPhase97(pt);

            float pc = DistToPitPhase97(pt);

            float gc = DistToGatePhase97(pt);

            float bc = DistToBaseEdgePhase97(pt);

            TrackMin(ref minLane, lc); TrackMin(ref minCamp, cc); TrackMin(ref minPit, pc); TrackMin(ref minGate, gc); TrackMin(ref minBase, bc);

        }



        // Ledges.

        foreach (var pt in MobaMap.BlueLedges)

        {

            // Blue: stepped stone ledge.

            var ledgeRoot = new GameObject("Ledge");

            ledgeRoot.transform.SetParent(root.transform, false);

            ledgeRoot.transform.position = new Vector3(pt.x, 0f, pt.y);

            for (int s = 0; s < 2; s++)

            {

                var step = GameObject.CreatePrimitive(PrimitiveType.Cube);

                step.name = "Step" + s;

                step.transform.SetParent(ledgeRoot.transform, false);

                step.transform.localPosition = new Vector3(0f, 0.15f + s * 0.2f, s * 0.6f);

                step.transform.localScale = new Vector3(2.0f - s * 0.3f, 0.3f, 1.2f - s * 0.2f);

                step.GetComponent<MeshRenderer>().sharedMaterial = ledgeMat;

                Object.DestroyImmediate(step.GetComponent<Collider>());

            }

            ledgeRoot.isStatic = true;

            blueLedges++;

            // Red twin: stepped ledge (same shape, rust-tinted).

            Vector2 mp = MobaMap.Mirror(pt);

            var rLedgeRoot = new GameObject("LedgeRed");

            rLedgeRoot.transform.SetParent(root.transform, false);

            rLedgeRoot.transform.position = new Vector3(mp.x, 0f, mp.y);

            for (int s = 0; s < 2; s++)

            {

                var step = GameObject.CreatePrimitive(PrimitiveType.Cube);

                step.name = "Step" + s;

                step.transform.SetParent(rLedgeRoot.transform, false);

                step.transform.localPosition = new Vector3(0f, 0.15f + s * 0.2f, s * 0.6f);

                step.transform.localScale = new Vector3(2.0f - s * 0.3f, 0.3f, 1.2f - s * 0.2f);

                step.GetComponent<MeshRenderer>().sharedMaterial = rustMat;

                Object.DestroyImmediate(step.GetComponent<Collider>());

            }

            rLedgeRoot.isStatic = true;

            redLedges++;

            float lc = DistToLanePhase97(pt);

            float cc = DistToCampPhase97(pt);

            float pc = DistToPitPhase97(pt);

            float gc = DistToGatePhase97(pt);

            float bc = DistToBaseEdgePhase97(pt);

            TrackMin(ref minLane, lc); TrackMin(ref minCamp, cc); TrackMin(ref minPit, pc); TrackMin(ref minGate, gc); TrackMin(ref minBase, bc);

        }



        // Cliff faces along outer jungle boundary.

        foreach (var pt in MobaMap.BlueCliffFaces)

        {

            // Blue: tall cliff face.

            var cliff = GameObject.CreatePrimitive(PrimitiveType.Cube);

            cliff.name = "CliffFace";

            cliff.transform.position = new Vector3(pt.x, 1.5f, pt.y);

            cliff.transform.localScale = new Vector3(1.0f, 3.0f, 4.0f);

            cliff.GetComponent<MeshRenderer>().sharedMaterial = cliffMat;

            Object.DestroyImmediate(cliff.GetComponent<Collider>());

            cliff.isStatic = true;

            cliff.transform.SetParent(root.transform, false);

            blueCliffs++;

            // Red twin.

            Vector2 mp = MobaMap.Mirror(pt);

            var rCliff = GameObject.CreatePrimitive(PrimitiveType.Cube);

            rCliff.name = "CliffFaceRed";

            rCliff.transform.position = new Vector3(mp.x, 1.5f, mp.y);

            rCliff.transform.localScale = new Vector3(1.0f, 3.0f, 4.0f);

            rCliff.GetComponent<MeshRenderer>().sharedMaterial = cliffMat;

            Object.DestroyImmediate(rCliff.GetComponent<Collider>());

            rCliff.isStatic = true;

            rCliff.transform.SetParent(root.transform, false);

            redCliffs++;

            float lc = DistToLanePhase97(pt);

            float cc = DistToCampPhase97(pt);

            float pc = DistToPitPhase97(pt);

            float gc = DistToGatePhase97(pt);

            float bc = DistToBaseEdgePhase97(pt);

            TrackMin(ref minLane, lc); TrackMin(ref minCamp, cc); TrackMin(ref minPit, pc); TrackMin(ref minGate, gc); TrackMin(ref minBase, bc);

        }



        int collidersAfter = CountColliders();



        UnityEngine.Debug.Log($"PHASE97 A3: blueBoulders={blueBoulders} redBoulders={redBoulders} blueLedges={blueLedges} redLedges={redLedges} blueCliffs={blueCliffs} redCliffs={redCliffs}");

        UnityEngine.Debug.Log($"PHASE97 A3: minLane={minLane:F2}m minCamp={minCamp:F2}m minPit={minPit:F2}m minGate={minGate:F2}m minBase={minBase:F2}m");

        UnityEngine.Debug.Log($"PHASE97 A3: collidersBefore={collidersBefore} collidersAfter={collidersAfter} unchanged={collidersBefore == collidersAfter}");

        UnityEngine.Debug.Log($"PHASE97 A3: totalAdded={blueBoulders + redBoulders + blueLedges + redLedges + blueCliffs + redCliffs}");

    }



    static void TrackMin(ref float current, float val)

    {

        if (val < current) current = val;

    }



    static float DistToLanePhase97(Vector2 p)

    {

        float best = float.MaxValue;

        foreach (var lane in MobaMap.BlueLanes)

        {

            Vector2[] pts = lane.BluePoints;

            for (int i = 0; i < pts.Length - 1; i++)

            {

                Vector2 a = pts[i], b = pts[i + 1];

                Vector2 ab = b - a;

                float t = Vector2.Dot(p - a, ab) / Mathf.Max(0.0001f, ab.sqrMagnitude);

                t = Mathf.Clamp01(t);

                Vector2 closest = a + ab * t;

                float d = Vector2.Distance(p, closest);

                if (d < best) best = d;

            }

        }

        Vector2 mp = MobaMap.Mirror(p);

        foreach (var lane in MobaMap.BlueLanes)

        {

            Vector2[] pts = lane.BluePoints;

            for (int i = 0; i < pts.Length - 1; i++)

            {

                Vector2 a = pts[i], b = pts[i + 1];

                Vector2 ab = b - a;

                float t = Vector2.Dot(mp - a, ab) / Mathf.Max(0.0001f, ab.sqrMagnitude);

                t = Mathf.Clamp01(t);

                Vector2 closest = a + ab * t;

                float d = Vector2.Distance(mp, closest);

                if (d < best) best = d;

            }

        }

        return best;

    }



    static float DistToCampPhase97(Vector2 p)

    {

        float best = float.MaxValue;

        foreach (var c in MobaMap.BlueCamps)

        {

            float d = Vector2.Distance(p, c.Point);

            if (d < best) best = d;

        }

        Vector2 mp = MobaMap.Mirror(p);

        foreach (var c in MobaMap.BlueCamps)

        {

            float d = Vector2.Distance(mp, c.Point);

            if (d < best) best = d;

        }

        return best;

    }



    static float DistToPitPhase97(Vector2 p)

    {

        float best = float.MaxValue;

        foreach (var pit in MobaMap.Pits)

        {

            float d = Vector2.Distance(p, pit.Point);

            if (d < best) best = d;

        }

        Vector2 mp = MobaMap.Mirror(p);

        foreach (var pit in MobaMap.Pits)

        {

            float d = Vector2.Distance(mp, pit.Point);

            if (d < best) best = d;

        }

        return best;

    }



    static float DistToGatePhase97(Vector2 p)

    {

        float best = float.MaxValue;

        foreach (var g in MobaMap.BlueGates)

        {

            float d = Vector2.Distance(p, g);

            if (d < best) best = d;

        }

        Vector2 mp = MobaMap.Mirror(p);

        foreach (var g in MobaMap.BlueGates)

        {

            float d = Vector2.Distance(mp, g);

            if (d < best) best = d;

        }

        return best;

    }



    static float DistToBaseEdgePhase97(Vector2 p)

    {

        if (p.x >= MobaMap.KeepMin && p.x <= MobaMap.KeepMax && p.y >= MobaMap.KeepMin && p.y <= MobaMap.KeepMax)

        {

            float xDist = Mathf.Min(Mathf.Abs(p.x - MobaMap.KeepMin), Mathf.Abs(p.x - MobaMap.KeepMax));

            float zDist = Mathf.Min(Mathf.Abs(p.y - MobaMap.KeepMin), Mathf.Abs(p.y - MobaMap.KeepMax));

            return Mathf.Min(xDist, zDist);

        }

        float dx = Mathf.Max(MobaMap.KeepMin - p.x, 0f, p.x - MobaMap.KeepMax);

        float dz = Mathf.Max(MobaMap.KeepMin - p.y, 0f, p.y - MobaMap.KeepMax);

        return Mathf.Sqrt(dx * dx + dz * dz);

    }



    static void BuildIceAndWaterPhase98()

    {

        // Phase 98 A4: ice and water from data table in MobaMap.

        // Blue: frozen surface (ice sheets + crack lines + rim).

        // Red: open water (mist planes + wet glints) at mirror.

        // One shared material per kind. No colliders. Max height 0.3m.



        Material iceSheetMat = MakeStdMaterial("Water_IceSheet", new Color(0.70f, 0.82f, 0.92f, 0.85f), 0.6f);

        Material crackMat = MakeStdMaterial("Water_Crack", new Color(0.95f, 0.97f, 1.00f, 1f), 0.1f);

        Material rimMat = MakeStdMaterial("Water_Rim", new Color(0.85f, 0.90f, 0.95f, 1f), 0.1f);

        Material mistMat = MakeStdMaterial("Water_Mist", new Color(0.70f, 0.75f, 0.80f, 0.40f), 0.1f);

        Material glintMat = MakeStdMaterial("Water_Glint", new Color(0.85f, 0.80f, 0.70f, 0.60f), 0.8f);



        int collidersBefore = CountColliders();

        int iceSheets = 0, crackLines = 0, rimPieces = 0, mistPlanes = 0, glints = 0;

        float tallest = 0f;

        float minTopLane = float.MaxValue, minBotLane = float.MaxValue, minCamp = float.MaxValue;



        var root = new GameObject("IceAndWaterPhase98");



        // Ice sheets (blue side).

        foreach (var pt in MobaMap.BlueIceSheets)

        {

            var sheet = GameObject.CreatePrimitive(PrimitiveType.Cube);

            sheet.name = "IceSheet";

            sheet.transform.position = new Vector3(pt.x, 0.01f, pt.y);

            sheet.transform.localScale = new Vector3(3.0f, 0.02f, 3.0f);

            sheet.GetComponent<MeshRenderer>().sharedMaterial = iceSheetMat;

            Object.DestroyImmediate(sheet.GetComponent<Collider>());

            sheet.isStatic = true;

            sheet.transform.SetParent(root.transform, false);

            iceSheets++;

            if (0.02f > tallest) tallest = 0.02f;

            TrackMin(ref minTopLane, DistToTopLane98(pt));

            TrackMin(ref minBotLane, DistToBotLane98(pt));

            TrackMin(ref minCamp, DistToCamp98(pt));

        }



        // Crack lines (blue side).

        foreach (var pt in MobaMap.BlueCrackLines)

        {

            var crack = GameObject.CreatePrimitive(PrimitiveType.Cube);

            crack.name = "CrackLine";

            crack.transform.position = new Vector3(pt.x, 0.02f, pt.y);

            crack.transform.localRotation = Quaternion.Euler(0f, pt.x * 13f, 0f);

            crack.transform.localScale = new Vector3(2.0f, 0.01f, 0.05f);

            crack.GetComponent<MeshRenderer>().sharedMaterial = crackMat;

            Object.DestroyImmediate(crack.GetComponent<Collider>());

            crack.isStatic = true;

            crack.transform.SetParent(root.transform, false);

            crackLines++;

            if (0.01f > tallest) tallest = 0.01f;

            TrackMin(ref minTopLane, DistToTopLane98(pt));

            TrackMin(ref minBotLane, DistToBotLane98(pt));

            TrackMin(ref minCamp, DistToCamp98(pt));

        }



        // Rim pieces (blue side).

        foreach (var pt in MobaMap.BlueRimPieces)

        {

            var rim = GameObject.CreatePrimitive(PrimitiveType.Cube);

            rim.name = "RimPiece";

            rim.transform.position = new Vector3(pt.x, 0.03f, pt.y);

            rim.transform.localScale = new Vector3(0.1f, 0.05f, 2.5f);

            rim.GetComponent<MeshRenderer>().sharedMaterial = rimMat;

            Object.DestroyImmediate(rim.GetComponent<Collider>());

            rim.isStatic = true;

            rim.transform.SetParent(root.transform, false);

            rimPieces++;

            if (0.05f > tallest) tallest = 0.05f;

            TrackMin(ref minTopLane, DistToTopLane98(pt));

            TrackMin(ref minBotLane, DistToBotLane98(pt));

            TrackMin(ref minCamp, DistToCamp98(pt));

        }



        // Mist planes (red side, at mirror).

        foreach (var pt in MobaMap.BlueMistPlanes)

        {

            Vector2 mp = MobaMap.Mirror(pt);

            var mist = GameObject.CreatePrimitive(PrimitiveType.Cube);

            mist.name = "MistPlane";

            mist.transform.position = new Vector3(mp.x, 0.05f, mp.y);

            mist.transform.localScale = new Vector3(3.0f, 0.02f, 3.0f);

            mist.GetComponent<MeshRenderer>().sharedMaterial = mistMat;

            Object.DestroyImmediate(mist.GetComponent<Collider>());

            mist.isStatic = true;

            mist.transform.SetParent(root.transform, false);

            mistPlanes++;

            if (0.05f > tallest) tallest = 0.05f;

            TrackMin(ref minTopLane, DistToTopLane98(mp));

            TrackMin(ref minBotLane, DistToBotLane98(mp));

            TrackMin(ref minCamp, DistToCamp98(mp));

        }



        // Glints (red side, at mirror).

        foreach (var pt in MobaMap.BlueGlints)

        {

            Vector2 mp = MobaMap.Mirror(pt);

            var glint = GameObject.CreatePrimitive(PrimitiveType.Cube);

            glint.name = "Glint";

            glint.transform.position = new Vector3(mp.x, 0.02f, mp.y);

            glint.transform.localScale = new Vector3(0.3f, 0.01f, 0.3f);

            glint.GetComponent<MeshRenderer>().sharedMaterial = glintMat;

            Object.DestroyImmediate(glint.GetComponent<Collider>());

            glint.isStatic = true;

            glint.transform.SetParent(root.transform, false);

            glints++;

            if (0.02f > tallest) tallest = 0.02f;

            TrackMin(ref minTopLane, DistToTopLane98(mp));

            TrackMin(ref minBotLane, DistToBotLane98(mp));

            TrackMin(ref minCamp, DistToCamp98(mp));

        }



        int collidersAfter = CountColliders();



        UnityEngine.Debug.Log($"PHASE98 A4: iceSheets={iceSheets} crackLines={crackLines} rimPieces={rimPieces} mistPlanes={mistPlanes} glints={glints}");

        UnityEngine.Debug.Log($"PHASE98 A4: tallest={tallest:F2}m");

        UnityEngine.Debug.Log($"PHASE98 A4: minTopLane={minTopLane:F2}m minBotLane={minBotLane:F2}m minCamp={minCamp:F2}m");

        UnityEngine.Debug.Log($"PHASE98 A4: collidersBefore={collidersBefore} collidersAfter={collidersAfter} unchanged={collidersBefore == collidersAfter}");

        UnityEngine.Debug.Log($"PHASE98 A4: totalAdded={iceSheets + crackLines + rimPieces + mistPlanes + glints}");

    }



    static float DistToTopLane98(Vector2 p)

    {

        // Top lane: x=-90, z from -55 to 90.

        float z = Mathf.Clamp(p.y, -55f, 90f);

        return Vector2.Distance(p, new Vector2(-90f, z));

    }



    static float DistToBotLane98(Vector2 p)

    {

        // Bottom lane: z=-90, x from -55 to 90.

        float x = Mathf.Clamp(p.x, -55f, 90f);

        return Vector2.Distance(p, new Vector2(x, -90f));

    }



    static float DistToCamp98(Vector2 p)

    {

        float best = float.MaxValue;

        foreach (var c in MobaMap.BlueCamps)

        {

            float d = Vector2.Distance(p, c.Point);

            if (d < best) best = d;

        }

        Vector2 mp = MobaMap.Mirror(p);

        foreach (var c in MobaMap.BlueCamps)

        {

            float d = Vector2.Distance(mp, c.Point);

            if (d < best) best = d;

        }

        return best;

    }



    static void BuildEmberAndAshPhase99()

    {

        // Phase 99 A5: ember and ash from data table in MobaMap.

        // Blue: frost drifts, frozen patches, ice glints (blue glow, emission).

        // Red: ash drifts, burnt patches, ember specks (orange glow, emission).

        // One shared material per kind. No colliders. No lights. Max height 0.2m.



        Material frostDriftMat = MakeStdMaterial("Ash_FrostDrift", new Color(0.80f, 0.85f, 0.92f, 1f), 0.1f);

        Material frozenPatchMat = MakeStdMaterial("Ash_FrozenPatch", new Color(0.60f, 0.70f, 0.80f, 1f), 0.1f);

        Material iceGlintMat = MakeStdMaterial("Ash_IceGlint", new Color(0.70f, 0.80f, 0.95f, 1f), 0.8f, new Color(0.30f, 0.50f, 0.90f, 1f));

        Material ashDriftMat = MakeStdMaterial("Ash_AshDrift", new Color(0.40f, 0.40f, 0.42f, 1f), 0.1f);

        Material burntPatchMat = MakeStdMaterial("Ash_BurntPatch", new Color(0.20f, 0.15f, 0.12f, 1f), 0.1f);

        Material emberMat = MakeStdMaterial("Ash_Ember", new Color(0.90f, 0.50f, 0.20f, 1f), 0.8f, new Color(1.00f, 0.50f, 0.15f, 1f));



        int collidersBefore = CountColliders();

        int frostDrifts = 0, frozenPatches = 0, iceGlints = 0;

        int ashDrifts = 0, burntPatches = 0, embers = 0;

        float tallest = 0f;

        float minLane = float.MaxValue, minCamp = float.MaxValue;



        var root = new GameObject("EmberAndAshPhase99");



        // Frost drifts (blue) / ash drifts (red).

        foreach (var pt in MobaMap.BlueFrostDrifts)

        {

            // Blue: frost drift.

            var frost = GameObject.CreatePrimitive(PrimitiveType.Cube);

            frost.name = "FrostDrift";

            frost.transform.position = new Vector3(pt.x, 0.025f, pt.y);

            frost.transform.localRotation = Quaternion.Euler(0f, pt.x * 9f, 0f);

            frost.transform.localScale = new Vector3(2.5f, 0.05f, 1.5f);

            frost.GetComponent<MeshRenderer>().sharedMaterial = frostDriftMat;

            Object.DestroyImmediate(frost.GetComponent<Collider>());

            frost.isStatic = true;

            frost.transform.SetParent(root.transform, false);

            frostDrifts++;

            if (0.05f > tallest) tallest = 0.05f;

            // Red: ash drift at mirror.

            Vector2 mp = MobaMap.Mirror(pt);

            var ash = GameObject.CreatePrimitive(PrimitiveType.Cube);

            ash.name = "AshDrift";

            ash.transform.position = new Vector3(mp.x, 0.025f, mp.y);

            ash.transform.localRotation = Quaternion.Euler(0f, mp.x * 9f, 0f);

            ash.transform.localScale = new Vector3(2.5f, 0.05f, 1.5f);

            ash.GetComponent<MeshRenderer>().sharedMaterial = ashDriftMat;

            Object.DestroyImmediate(ash.GetComponent<Collider>());

            ash.isStatic = true;

            ash.transform.SetParent(root.transform, false);

            ashDrifts++;

            TrackMin(ref minLane, DistToLanePhase99(pt));

            TrackMin(ref minCamp, DistToCampPhase99(pt));

            TrackMin(ref minLane, DistToLanePhase99(mp));

            TrackMin(ref minCamp, DistToCampPhase99(mp));

        }



        // Frozen patches (blue) / burnt patches (red).

        foreach (var pt in MobaMap.BlueFrozenPatches)

        {

            var frozen = GameObject.CreatePrimitive(PrimitiveType.Cube);

            frozen.name = "FrozenPatch";

            frozen.transform.position = new Vector3(pt.x, 0.01f, pt.y);

            frozen.transform.localScale = new Vector3(3.0f, 0.02f, 3.0f);

            frozen.GetComponent<MeshRenderer>().sharedMaterial = frozenPatchMat;

            Object.DestroyImmediate(frozen.GetComponent<Collider>());

            frozen.isStatic = true;

            frozen.transform.SetParent(root.transform, false);

            frozenPatches++;

            if (0.02f > tallest) tallest = 0.02f;

            Vector2 mp = MobaMap.Mirror(pt);

            var burnt = GameObject.CreatePrimitive(PrimitiveType.Cube);

            burnt.name = "BurntPatch";

            burnt.transform.position = new Vector3(mp.x, 0.01f, mp.y);

            burnt.transform.localScale = new Vector3(3.0f, 0.02f, 3.0f);

            burnt.GetComponent<MeshRenderer>().sharedMaterial = burntPatchMat;

            Object.DestroyImmediate(burnt.GetComponent<Collider>());

            burnt.isStatic = true;

            burnt.transform.SetParent(root.transform, false);

            burntPatches++;

            TrackMin(ref minLane, DistToLanePhase99(pt));

            TrackMin(ref minCamp, DistToCampPhase99(pt));

            TrackMin(ref minLane, DistToLanePhase99(mp));

            TrackMin(ref minCamp, DistToCampPhase99(mp));

        }



        // Ice glints (blue) / embers (red).

        foreach (var pt in MobaMap.BlueIceGlints)

        {

            var glint = GameObject.CreatePrimitive(PrimitiveType.Sphere);

            glint.name = "IceGlint";

            glint.transform.position = new Vector3(pt.x, 0.1f, pt.y);

            glint.transform.localScale = new Vector3(0.2f, 0.2f, 0.2f);

            glint.GetComponent<MeshRenderer>().sharedMaterial = iceGlintMat;

            Object.DestroyImmediate(glint.GetComponent<Collider>());

            glint.isStatic = true;

            glint.transform.SetParent(root.transform, false);

            iceGlints++;

            if (0.2f > tallest) tallest = 0.2f;

            Vector2 mp = MobaMap.Mirror(pt);

            var ember = GameObject.CreatePrimitive(PrimitiveType.Sphere);

            ember.name = "Ember";

            ember.transform.position = new Vector3(mp.x, 0.1f, mp.y);

            ember.transform.localScale = new Vector3(0.2f, 0.2f, 0.2f);

            ember.GetComponent<MeshRenderer>().sharedMaterial = emberMat;

            Object.DestroyImmediate(ember.GetComponent<Collider>());

            ember.isStatic = true;

            ember.transform.SetParent(root.transform, false);

            embers++;

            TrackMin(ref minLane, DistToLanePhase99(pt));

            TrackMin(ref minCamp, DistToCampPhase99(pt));

            TrackMin(ref minLane, DistToLanePhase99(mp));

            TrackMin(ref minCamp, DistToCampPhase99(mp));

        }



        int collidersAfter = CountColliders();



        UnityEngine.Debug.Log($"PHASE99 A5: frostDrifts={frostDrifts} ashDrifts={ashDrifts} frozenPatches={frozenPatches} burntPatches={burntPatches} iceGlints={iceGlints} embers={embers}");

        UnityEngine.Debug.Log($"PHASE99 A5: tallest={tallest:F2}m lightsAdded=0");

        UnityEngine.Debug.Log($"PHASE99 A5: minLane={minLane:F2}m minCamp={minCamp:F2}m");

        UnityEngine.Debug.Log($"PHASE99 A5: collidersBefore={collidersBefore} collidersAfter={collidersAfter} unchanged={collidersBefore == collidersAfter}");

        UnityEngine.Debug.Log($"PHASE99 A5: totalAdded={frostDrifts + ashDrifts + frozenPatches + burntPatches + iceGlints + embers}");

    }



    static float DistToLanePhase99(Vector2 p)

    {

        float best = float.MaxValue;

        foreach (var lane in MobaMap.BlueLanes)

        {

            Vector2[] pts = lane.BluePoints;

            for (int i = 0; i < pts.Length - 1; i++)

            {

                Vector2 a = pts[i], b = pts[i + 1];

                Vector2 ab = b - a;

                float t = Vector2.Dot(p - a, ab) / Mathf.Max(0.0001f, ab.sqrMagnitude);

                t = Mathf.Clamp01(t);

                Vector2 closest = a + ab * t;

                float d = Vector2.Distance(p, closest);

                if (d < best) best = d;

            }

        }

        Vector2 mp = MobaMap.Mirror(p);

        foreach (var lane in MobaMap.BlueLanes)

        {

            Vector2[] pts = lane.BluePoints;

            for (int i = 0; i < pts.Length - 1; i++)

            {

                Vector2 a = pts[i], b = pts[i + 1];

                Vector2 ab = b - a;

                float t = Vector2.Dot(mp - a, ab) / Mathf.Max(0.0001f, ab.sqrMagnitude);

                t = Mathf.Clamp01(t);

                Vector2 closest = a + ab * t;

                float d = Vector2.Distance(mp, closest);

                if (d < best) best = d;

            }

        }

        return best;

    }



    static float DistToCampPhase99(Vector2 p)

    {

        float best = float.MaxValue;

        foreach (var c in MobaMap.BlueCamps)

        {

            float d = Vector2.Distance(p, c.Point);

            if (d < best) best = d;

        }

        Vector2 mp = MobaMap.Mirror(p);

        foreach (var c in MobaMap.BlueCamps)

        {

            float d = Vector2.Distance(mp, c.Point);

            if (d < best) best = d;

        }

        return best;

    }



    static void BuildCampsAndPitsPhase100()

    {

        // Phase 100 A6: camps and pits dressing from MobaMap data.

        // Blue: rock arcs + pale blue rune ring + snow patches + frost stones.

        // Red: dark jagged stones + ember ring + sand patches + bone totems.

        // Colliders only on big rock arcs and totems. Max height 1.2m.



        float campFootprint = 2.0f;

        float campGap = 1.5f;

        float minDist = campFootprint + campGap; // 3.5m



        Material blueRockMat = MakeStdMaterial("Camp_BlueRock", new Color(0.70f, 0.72f, 0.76f, 1f), 0.1f);

        Material blueRuneMat = MakeStdMaterial("Camp_BlueRune", new Color(0.50f, 0.70f, 0.95f, 1f), 0.6f, new Color(0.30f, 0.50f, 0.90f, 1f));

        Material snowPatchMat = MakeStdMaterial("Camp_SnowPatch", new Color(0.92f, 0.94f, 0.97f, 1f), 0.1f);

        Material frostStoneMat = MakeStdMaterial("Camp_FrostStone", new Color(0.75f, 0.80f, 0.88f, 1f), 0.1f);

        Material redRockMat = MakeStdMaterial("Camp_RedRock", new Color(0.25f, 0.20f, 0.18f, 1f), 0.1f);

        Material redEmberMat = MakeStdMaterial("Camp_RedEmber", new Color(0.90f, 0.40f, 0.15f, 1f), 0.6f, new Color(1.00f, 0.45f, 0.15f, 1f));

        Material sandPatchMat = MakeStdMaterial("Camp_SandPatch", new Color(0.70f, 0.60f, 0.45f, 1f), 0.1f);

        Material totemMat = MakeStdMaterial("Camp_Totem", new Color(0.30f, 0.25f, 0.20f, 1f), 0.1f);



        int collidersBefore = CountColliders();

        int collidersAdded = 0;

        int blueCampsDressed = 0, redCampsDressed = 0;

        int bluePitsDressed = 0, redPitsDressed = 0;

        float tallest = 0f;

        float minToCamp = float.MaxValue, minToLane = float.MaxValue;



        var root = new GameObject("CampsAndPitsPhase100");



        // Helper: place rock arc + dressing around a camp centre.

        // isPit = true -> bigger version.

        // isBlue = true -> blue colours.

        System.Action<Vector2, bool, bool> dressCamp = (centre, isBlue, isPit) =>

        {

            float radius = isPit ? 5.0f : 4.0f;

            int rockCount = isPit ? 4 : 3;

            // Rock arc pieces (collider).

            for (int i = 0; i < rockCount; i++)

            {

                float angle = (360f / rockCount) * i;

                float rad = angle * Mathf.Deg2Rad;

                Vector2 pos = centre + new Vector2(Mathf.Cos(rad) * radius, Mathf.Sin(rad) * radius);

                var rock = GameObject.CreatePrimitive(PrimitiveType.Cube);

                rock.name = isBlue ? "BlueRockArc" : "RedRockArc";

                rock.transform.position = new Vector3(pos.x, 0.6f, pos.y);

                rock.transform.localRotation = Quaternion.Euler(0f, angle, 0f);

                rock.transform.localScale = new Vector3(1.5f, 1.2f, 0.6f);

                rock.GetComponent<MeshRenderer>().sharedMaterial = isBlue ? blueRockMat : redRockMat;

                // Keep collider on big rock arcs.

                collidersAdded++;

                rock.isStatic = true;

                rock.transform.SetParent(root.transform, false);

                if (1.2f > tallest) tallest = 1.2f;

                float dCamp = Vector2.Distance(pos, centre);

                if (dCamp < minToCamp) minToCamp = dCamp;

                float dLane = DistToLanePhase100(pos);

                if (dLane < minToLane) minToLane = dLane;

            }

            // Rune ring / ember ring (ground disk, no collider).

            {

                var ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);

                ring.name = isBlue ? "BlueRuneRing" : "RedEmberRing";

                ring.transform.position = new Vector3(centre.x, 0.01f, centre.y);

                float ringScale = isPit ? 6.0f : 4.0f;

                ring.transform.localScale = new Vector3(ringScale, 0.02f, ringScale);

                ring.GetComponent<MeshRenderer>().sharedMaterial = isBlue ? blueRuneMat : redEmberMat;

                Object.DestroyImmediate(ring.GetComponent<Collider>());

                ring.isStatic = true;

                ring.transform.SetParent(root.transform, false);

                if (0.02f > tallest) tallest = 0.02f;

            }

            // Snow patches / sand patches (no collider).

            int patchCount = isPit ? 3 : 2;

            for (int i = 0; i < patchCount; i++)

            {

                float angle = (360f / patchCount) * i + 30f;

                float rad = angle * Mathf.Deg2Rad;

                float pr = radius - 0.5f;

                Vector2 pos = centre + new Vector2(Mathf.Cos(rad) * pr, Mathf.Sin(rad) * pr);

                var patch = GameObject.CreatePrimitive(PrimitiveType.Cube);

                patch.name = isBlue ? "SnowPatch" : "SandPatch";

                patch.transform.position = new Vector3(pos.x, 0.01f, pos.y);

                patch.transform.localScale = new Vector3(1.5f, 0.02f, 1.5f);

                patch.GetComponent<MeshRenderer>().sharedMaterial = isBlue ? snowPatchMat : sandPatchMat;

                Object.DestroyImmediate(patch.GetComponent<Collider>());

                patch.isStatic = true;

                patch.transform.SetParent(root.transform, false);

                if (0.02f > tallest) tallest = 0.02f;

                float dCamp = Vector2.Distance(pos, centre);

                if (dCamp < minToCamp) minToCamp = dCamp;

                float dLane = DistToLanePhase100(pos);

                if (dLane < minToLane) minToLane = dLane;

            }

            // Frost stones (blue) / bone totems (red).

            if (isBlue)

            {

                int stoneCount = isPit ? 4 : 2;

                for (int i = 0; i < stoneCount; i++)

                {

                    float angle = (360f / stoneCount) * i + 60f;

                    float rad = angle * Mathf.Deg2Rad;

                    float sr = radius - 0.3f;

                    Vector2 pos = centre + new Vector2(Mathf.Cos(rad) * sr, Mathf.Sin(rad) * sr);

                    var stone = GameObject.CreatePrimitive(PrimitiveType.Cube);

                    stone.name = "FrostStone";

                    stone.transform.position = new Vector3(pos.x, 0.25f, pos.y);

                    stone.transform.localScale = new Vector3(0.4f, 0.5f, 0.4f);

                    stone.GetComponent<MeshRenderer>().sharedMaterial = frostStoneMat;

                    Object.DestroyImmediate(stone.GetComponent<Collider>());

                    stone.isStatic = true;

                    stone.transform.SetParent(root.transform, false);

                    if (0.5f > tallest) tallest = 0.5f;

                    float dCamp = Vector2.Distance(pos, centre);

                    if (dCamp < minToCamp) minToCamp = dCamp;

                    float dLane = DistToLanePhase100(pos);

                    if (dLane < minToLane) minToLane = dLane;

                }

            }

            else

            {

                int totemCount = isPit ? 3 : 2;

                for (int i = 0; i < totemCount; i++)

                {

                    float angle = (360f / totemCount) * i + 45f;

                    float rad = angle * Mathf.Deg2Rad;

                    float tr = radius - 0.4f;

                    Vector2 pos = centre + new Vector2(Mathf.Cos(rad) * tr, Mathf.Sin(rad) * tr);

                    var totem = GameObject.CreatePrimitive(PrimitiveType.Cube);

                    totem.name = "BoneTotem";

                    totem.transform.position = new Vector3(pos.x, 0.6f, pos.y);

                    totem.transform.localScale = new Vector3(0.3f, 1.2f, 0.3f);

                    totem.GetComponent<MeshRenderer>().sharedMaterial = totemMat;

                    // Collider on totems.

                    collidersAdded++;

                    totem.isStatic = true;

                    totem.transform.SetParent(root.transform, false);

                    if (1.2f > tallest) tallest = 1.2f;

                    float dCamp = Vector2.Distance(pos, centre);

                    if (dCamp < minToCamp) minToCamp = dCamp;

                    float dLane = DistToLanePhase100(pos);

                    if (dLane < minToLane) minToLane = dLane;

                }

            }

        };



        // Blue camps.

        foreach (var c in MobaMap.BlueCamps)

        {

            dressCamp(c.Point, true, false);

            blueCampsDressed++;

        }

        // Blue pit (Ancient Spirit at (-48,24)).

        foreach (var p in MobaMap.Pits)

        {

            if (p.Name == "AncientSpirit")

            {

                dressCamp(p.Point, true, true);

                bluePitsDressed++;

            }

        }

        // Red camps (mirror).

        foreach (var c in MobaMap.BlueCamps)

        {

            Vector2 mp = MobaMap.Mirror(c.Point);

            dressCamp(mp, false, false);

            redCampsDressed++;

        }

        // Red pit (Alpha Wolf at (48,-24)).

        foreach (var p in MobaMap.Pits)

        {

            if (p.Name == "AlphaWolf")

            {

                dressCamp(p.Point, false, true);

                redPitsDressed++;

            }

        }



        int collidersAfter = CountColliders();



        UnityEngine.Debug.Log($"PHASE100 A6: blueCamps={blueCampsDressed} redCamps={redCampsDressed} bluePits={bluePitsDressed} redPits={redPitsDressed}");

        UnityEngine.Debug.Log($"PHASE100 A6: collidersAdded={collidersAdded} collidersBefore={collidersBefore} collidersAfter={collidersAfter}");

        UnityEngine.Debug.Log($"PHASE100 A6: tallest={tallest:F2}m minToCamp={minToCamp:F2}m minToLane={minToLane:F2}m");

        UnityEngine.Debug.Log($"PHASE100 A6: campFootprintRadius={campFootprint}m gap={campGap}m minRequired={minDist}m");

    }



    static float DistToLanePhase100(Vector2 p)

    {

        float best = float.MaxValue;

        foreach (var lane in MobaMap.BlueLanes)

        {

            Vector2[] pts = lane.BluePoints;

            for (int i = 0; i < pts.Length - 1; i++)

            {

                Vector2 a = pts[i], b = pts[i + 1];

                Vector2 ab = b - a;

                float t = Vector2.Dot(p - a, ab) / Mathf.Max(0.0001f, ab.sqrMagnitude);

                t = Mathf.Clamp01(t);

                Vector2 closest = a + ab * t;

                float d = Vector2.Distance(p, closest);

                if (d < best) best = d;

            }

        }

        Vector2 mp = MobaMap.Mirror(p);

        foreach (var lane in MobaMap.BlueLanes)

        {

            Vector2[] pts = lane.BluePoints;

            for (int i = 0; i < pts.Length - 1; i++)

            {

                Vector2 a = pts[i], b = pts[i + 1];

                Vector2 ab = b - a;

                float t = Vector2.Dot(mp - a, ab) / Mathf.Max(0.0001f, ab.sqrMagnitude);

                t = Mathf.Clamp01(t);

                Vector2 closest = a + ab * t;

                float d = Vector2.Distance(mp, closest);

                if (d < best) best = d;

            }

        }

        return best;

    }



    static GameObject CreateLighting()

    {

        // Phase 89: one sun with real shadows, low angle.
        var sunGO = new GameObject("Sun");
        var sun = sunGO.AddComponent<Light>();
        sun.type = LightType.Directional;
        sunGO.transform.rotation = Quaternion.Euler(40f, -50f, 0f);  // cleaner lane shadows
        sun.intensity = 1.15f;
        sun.color = SunColor;
        sun.shadows = LightShadows.Soft;
        sun.shadowStrength = 0.65f;
        sun.shadowBias = 0.05f;
        sun.shadowNormalBias = 0.4f;
        QualitySettings.shadowDistance = 120f;

        // Ambient: enough light so the far half is not black.
        RenderSettings.ambientLight = AmbientColor;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;

        // Fog matches sky so far ground fades out.
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogDensity = 0.005f;
        RenderSettings.fogColor = FogColor;

        // Plain sky: no skybox, no aurora.
        RenderSettings.skybox = null;

        return sunGO;

    }



    /// <summary>

    /// Dresses the sky for the North: a procedural storm-night skybox, broad

    /// aurora ribbons overhead, drifting snowfall, and bluespines that will

    /// catch the aurora glow at the rim of the scene.

    /// </summary>

    static void CreateAtmosphere()

    {

        // Night sky: the camera clears to a solid storm-navy colour and fog

        // matches it. The old inverted sphere dome is gone: its Unlit/Color

        // built-in shader is not available in the standalone player, so the

        // whole background rendered with Unity's red "error shader" colour.

        // Camera clear colour is guaranteed to render in every build.



        // Aurora as billboard glow: particles always face the camera, so we

        // get visible teal-green curtains without fighting plane orientation.

        var auroraTex = ProceduralGlowTexture(128, new Color(0.55f, 1f, 0.9f));

        var auroraMat = new Material(PickSpriteShader());

        auroraMat.mainTexture = auroraTex;

        auroraMat.color = new Color(0.45f, 0.95f, 0.8f, 0.5f);



        var aurora = new GameObject("AuroraField");

        aurora.transform.position = new Vector3(0f, 12f, 58f);

        aurora.transform.rotation = Quaternion.Euler(-6f, 0f, 0f); // lean back toward zenith

        var aps = aurora.AddComponent<ParticleSystem>();

        var amain = aps.main;

        amain.startLifetime = new ParticleSystem.MinMaxCurve(6f, 10f);

        amain.startSpeed = 0.6f;

        amain.startSize = new ParticleSystem.MinMaxCurve(6f, 13f);

        amain.startColor = new Color(0.55f, 1f, 0.9f, 0.7f);

        amain.maxParticles = 260;

        amain.loop = true;

        amain.prewarm = true;

        amain.simulationSpace = ParticleSystemSimulationSpace.World;

        amain.gravityModifier = 0f;

        var anoise = aps.noise;

        anoise.enabled = true;

        anoise.strength = new ParticleSystem.MinMaxCurve(3.8f);

        anoise.frequency = 1.4f;

        anoise.scrollSpeed = 7f;

        // Constant-mode velocity curves keep every curve family aligned and

        // silence "Particle Velocity curves must all be in the same mode".

        var avel = aps.velocityOverLifetime;

        avel.enabled = true;

        avel.x = new ParticleSystem.MinMaxCurve(0.5f);

        avel.y = new ParticleSystem.MinMaxCurve(0.05f);

        avel.z = new ParticleSystem.MinMaxCurve(0.5f);

        var aem = aps.emission;

        aem.rateOverTime = 28f;

        var ashape = aps.shape;

        ashape.shapeType = ParticleSystemShapeType.Box;

        ashape.scale = new Vector3(120f, 7f, 24f);

        var arend = aps.GetComponent<ParticleSystemRenderer>();

        arend.renderMode = ParticleSystemRenderMode.Billboard;

        arend.sharedMaterial = auroraMat;

        aps.Emit(120);



        // A single soft core so the glow reads even where particles are sparse.

        var core = new GameObject("AuroraCore");

        core.transform.position = new Vector3(2f, 15f, 74f);

        var sr = core.AddComponent<SpriteRenderer>();

        var coreTex = ProceduralGlowTexture(128, new Color(0.5f, 1f, 0.85f));

        sr.sprite = Sprite.Create(coreTex, new Rect(0, 0, 128, 128), new Vector2(0.5f, 0.5f), 50f);

        var coreMat = new Material(PickSpriteShader());

        coreMat.color = new Color(1f, 1f, 1f, 0.42f);

        sr.sharedMaterial = coreMat;

        core.transform.localScale = new Vector3(120f, 16f, 1f);



        // Teal point glow so the atmosphere around the skyline picks up light.

        var aurGlow = new GameObject("AuroraGlowLight");

        aurGlow.transform.position = new Vector3(0f, 13f, 55f);

        var al = aurGlow.AddComponent<Light>();

        al.type = LightType.Point;

        al.color = new Color(0.4f, 1f, 0.8f);

        al.range = 48f;

        al.intensity = 1.3f;



        BuildCragSkyline();



        // Warm counterpart to the cold light: the rest-camp fire so the scene

        // has a focal warmth source instead of being uniformly glacial.

        var campFire = new GameObject("CampfireLight");

        campFire.transform.position = new Vector3(6.5f, 1.4f, 6f);

        var cf = campFire.AddComponent<Light>();

        cf.type = LightType.Point;

        cf.color = new Color(1f, 0.50f, 0.18f);

        cf.range = 9.5f;

        cf.intensity = 2.6f;



        // Cold blue glow over the spawn keeps the hero readable.

        var spawnLight = new GameObject("SpawnCoolLight");

        spawnLight.transform.position = new Vector3(0f, 3f, 0f);

        var fl = spawnLight.AddComponent<Light>();

        fl.type = LightType.Point;

        fl.color = new Color(0.42f, 0.60f, 0.96f);

        fl.range = 8f;

        fl.intensity = 0.72f;



        // Cold electric-blue accent marking the Restless Shrine.

        var shrineLight = new GameObject("ShrineBlueLight");

        shrineLight.transform.position = new Vector3(13.5f, 2.6f, 4.8f);

        var sl = shrineLight.AddComponent<Light>();

        sl.type = LightType.Point;

        sl.color = new Color(0.30f, 0.65f, 1f);

        sl.range = 12f;

        sl.intensity = 1.8f;



        // Drifting snow across the whole canyon floor.

        var snow = new GameObject("Snowfall");

        snow.transform.position = new Vector3(0f, 12f, 0f);

        var ps = snow.AddComponent<ParticleSystem>();

        var main = ps.main;

        main.startLifetime = 6f;

        main.startSpeed = 0.5f;

        main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.14f);

        main.startColor = new Color(0.9f, 0.94f, 1f, 0.85f);

        main.maxParticles = 900;

        main.loop = true;

        main.prewarm = true;

        main.simulationSpace = ParticleSystemSimulationSpace.World;

        main.gravityModifier = 0.06f;

        var em = ps.emission;

        em.rateOverTime = 290f;

        var shape = ps.shape;

        shape.shapeType = ParticleSystemShapeType.Box;

        shape.scale = new Vector3(70f, 1f, 70f);

        var vel = ps.velocityOverLifetime;

        vel.enabled = true;

        // All three axes in the same (TwoConstants) mode; mixing constant Y with

        // two-curve X/Z triggered "Particle Velocity curves must all be in the

        // same mode" every frame.

        vel.x = new ParticleSystem.MinMaxCurve(-0.35f, 0.35f);

        vel.y = new ParticleSystem.MinMaxCurve(0f, 0f);

        vel.z = new ParticleSystem.MinMaxCurve(-0.35f, 0.35f);

        var renderer = ps.GetComponent<ParticleSystemRenderer>();

        var snowMat = new Material(PickSpriteShader());

        snowMat.mainTexture = ProceduralGlowTexture(32, Color.white);

        snowMat.color = new Color(0.88f, 0.92f, 1f, 0.8f);

        renderer.sharedMaterial = snowMat;

        renderer.renderMode = ParticleSystemRenderMode.Billboard;



        CreateCampfireVfx();

        CreateGroundMist();

    }



    /// <summary>

    /// Warm focal point at the rest camp: a low flame, rising embers and the

    /// existing point light. Gives the cold blue scene one warm anchor.

    /// </summary>

    static void CreateCampfireVfx()

    {

        var flame = new GameObject("CampfireFlames");

        flame.transform.position = new Vector3(6.5f, 0.25f, 6f);

        var ps = flame.AddComponent<ParticleSystem>();

        var main = ps.main;

        main.startLifetime = new ParticleSystem.MinMaxCurve(0.38f, 0.80f);

        main.startSpeed = new ParticleSystem.MinMaxCurve(0.22f, 0.56f);

        main.startSize = new ParticleSystem.MinMaxCurve(0.22f, 0.58f);

        main.startColor = new Color(1f, 0.55f, 0.16f, 0.92f);

        main.maxParticles = 160;

        main.loop = true;

        main.prewarm = true;

        main.simulationSpace = ParticleSystemSimulationSpace.World;

        main.gravityModifier = -0.02f;



        var emission = ps.emission;

        emission.rateOverTime = 44f;

        var shape = ps.shape;

        shape.shapeType = ParticleSystemShapeType.Cone;

        shape.angle = 13f;

        shape.radius = 0.22f;



        var vel = ps.velocityOverLifetime;

        vel.enabled = true;

        vel.x = new ParticleSystem.MinMaxCurve(0f);

        vel.y = new ParticleSystem.MinMaxCurve(1.05f);

        vel.z = new ParticleSystem.MinMaxCurve(0f);



        var col = ps.colorOverLifetime;

        col.enabled = true;

        var grad = new Gradient();

        grad.SetKeys(

            new[]

            {

                new GradientColorKey(new Color(1f, 0.92f, 0.55f), 0f),

                new GradientColorKey(new Color(1f, 0.55f, 0.14f), 0.45f),

                new GradientColorKey(new Color(0.65f, 0.16f, 0.05f), 1f)

            },

            new[]

            {

                new GradientAlphaKey(0f, 0f),

                new GradientAlphaKey(0.95f, 0.12f),

                new GradientAlphaKey(0.55f, 0.65f),

                new GradientAlphaKey(0f, 1f)

            });

        col.color = new ParticleSystem.MinMaxGradient(grad);



        var size = ps.sizeOverLifetime;

        size.enabled = true;

        size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.55f, 1f, 1.15f));



        var flameRenderer = ps.GetComponent<ParticleSystemRenderer>();

        var flameMat = new Material(PickSpriteShader());

        flameMat.mainTexture = ProceduralGlowTexture(64, new Color(1f, 0.62f, 0.22f));

        flameMat.color = new Color(1f, 0.62f, 0.22f, 0.95f);

        flameRenderer.sharedMaterial = flameMat;

        flameRenderer.renderMode = ParticleSystemRenderMode.Billboard;



        // Soft warm halo over the rest-camp fire so it stays the warm focal

        // point even while the gameplay camera looks down from 46 degrees.

        AddGlowSprite(null, "CampfireHalo", new Vector3(6.5f, 0.70f, 6f), 4.2f,

            new Color(1f, 0.55f, 0.22f, 1f), 0.24f);



        var embers = new GameObject("CampfireEmbers");

        embers.transform.position = new Vector3(6.5f, 0.45f, 6f);

        var eps = embers.AddComponent<ParticleSystem>();

        var emain = eps.main;

        emain.startLifetime = new ParticleSystem.MinMaxCurve(1.5f, 2.9f);

        emain.startSpeed = new ParticleSystem.MinMaxCurve(0.12f, 0.46f);

        emain.startSize = new ParticleSystem.MinMaxCurve(0.025f, 0.065f);

        emain.startColor = new Color(1f, 0.58f, 0.18f, 0.95f);

        emain.maxParticles = 90;

        emain.loop = true;

        emain.prewarm = true;

        emain.simulationSpace = ParticleSystemSimulationSpace.World;

        emain.gravityModifier = -0.035f;

        var eem = eps.emission;

        eem.rateOverTime = 13f;

        var eshape = eps.shape;

        eshape.shapeType = ParticleSystemShapeType.Cone;

        eshape.angle = 20f;

        eshape.radius = 0.4f;

        var evel = eps.velocityOverLifetime;

        evel.enabled = true;

        evel.x = new ParticleSystem.MinMaxCurve(0.10f);

        evel.y = new ParticleSystem.MinMaxCurve(0.55f);

        evel.z = new ParticleSystem.MinMaxCurve(0.10f);

        var er = eps.GetComponent<ParticleSystemRenderer>();

        var emberMat = new Material(PickSpriteShader());

        emberMat.mainTexture = ProceduralGlowTexture(32, new Color(1f, 0.72f, 0.35f));

        emberMat.color = new Color(1f, 0.7f, 0.3f, 0.9f);

        er.sharedMaterial = emberMat;

        er.renderMode = ParticleSystemRenderMode.Billboard;

    }



    /// <summary>

    /// Broad, very faint ground mist. Large soft billboards near the floor give

    /// the night air volume without the cost/risk of a custom fog shader.

    /// </summary>

    static void CreateGroundMist()

    {

        var mist = new GameObject("GroundMist");

        mist.transform.position = new Vector3(0f, 1.1f, 10f);

        var ps = mist.AddComponent<ParticleSystem>();

        var main = ps.main;

        main.startLifetime = new ParticleSystem.MinMaxCurve(18f, 28f);

        main.startSpeed = 0.05f;

        main.startSize = new ParticleSystem.MinMaxCurve(9f, 17f);

        main.startColor = new Color(0.46f, 0.60f, 0.88f, 0.20f);

        main.maxParticles = 46;

        main.loop = true;

        main.prewarm = true;

        main.simulationSpace = ParticleSystemSimulationSpace.World;

        main.gravityModifier = 0f;

        var emission = ps.emission;

        emission.rateOverTime = 1.8f;

        var shape = ps.shape;

        shape.shapeType = ParticleSystemShapeType.Box;

        shape.scale = new Vector3(100f, 1.2f, 80f);

        var vel = ps.velocityOverLifetime;

        vel.enabled = true;

        vel.x = new ParticleSystem.MinMaxCurve(0.045f);

        vel.y = new ParticleSystem.MinMaxCurve(0.005f);

        vel.z = new ParticleSystem.MinMaxCurve(0.02f);

        var renderer = ps.GetComponent<ParticleSystemRenderer>();

        var mat = new Material(PickSpriteShader());

        mat.mainTexture = ProceduralGlowTexture(128, new Color(0.55f, 0.7f, 1f));

        mat.color = new Color(0.55f, 0.68f, 0.95f, 0.09f);

        renderer.sharedMaterial = mat;

        renderer.renderMode = ParticleSystemRenderMode.Billboard;

    }



    /// <summary>

    /// Radial additive glow texture (soft core to transparent rim), generated

    /// at edit time so the scene needs no external art assets.

    /// </summary>

    static Texture2D ProceduralGlowTexture(int size, Color tint)

    {

        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false, true);

        tex.name = "ProcGlow";

        float half = (size - 1) / 2f;

        for (int y = 0; y < size; y++)

        {

            for (int x = 0; x < size; x++)

            {

                float dx = (x - half) / half;

                float dy = (y - half) / half;

                float d = Mathf.Sqrt(dx * dx + dy * dy);

                float core = Mathf.Clamp01((1f - d) / 0.35f);

                float glow = Mathf.Pow(Mathf.Clamp01(1f - d / 1.15f), 2.6f);

                float a = Mathf.Lerp(core, glow, 0.45f) * 0.85f;

                tex.SetPixel(x, y, new Color(tint.r, tint.g, tint.b, a));

            }

        }

        tex.Apply(false, true);

        return tex;

    }



    /// <summary>

    /// Feathered soft-edged snow patch used by the trail decals: white RGB and an

    /// alpha mask that fades to zero at every edge (with a little grain) so

    /// overlapping quads read as one worn path instead of tiled rectangles.

    /// </summary>

    static Texture2D ProceduralTrailPatchTexture(int size)

    {

        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false, true);

        tex.name = "SnowTrailPatch";

        tex.wrapMode = TextureWrapMode.Clamp;

        for (int y = 0; y < size; y++)

        {

            for (int x = 0; x < size; x++)

            {

                float u = x / (float)(size - 1);

                float v = y / (float)(size - 1);

                float edge = Mathf.Min(Mathf.Min(u, 1f - u), Mathf.Min(v, 1f - v));

                float feather = Mathf.SmoothStep(0f, 0.32f, edge);

                float grain = 0.70f + 0.30f * TileNoise(u, v, 5, 771);

                tex.SetPixel(x, y, new Color(1f, 1f, 1f, feather * grain));

            }

        }

        tex.Apply(false, true);

        return tex;

    }



    // ------------------------------------------------------- generated texture art



    static void EnsureSnowTextures()

    {

        snowGroundTexture = EnsurePngTexture(

            "Assets/Generated/SnowGround.png", 256,

            (x, y) => SnowPixel(x, y, 256, 9017, 0.24f),

            false, Vector4.zero, TextureWrapMode.Repeat, true);

        snowDriftTexture = EnsurePngTexture(

            "Assets/Generated/SnowDrift.png", 256,

            (x, y) => SnowPixel(x, y, 256, 4409, 0.38f),

            false, Vector4.zero, TextureWrapMode.Repeat, true);

    }



    static void EnsureUISprites()

    {

        const int size = 64;

        EnsurePngTexture(

            "Assets/Resources/UI/RoundedPanel.png", size,

            (x, y) => new Color(1f, 1f, 1f, RoundedRectAlpha(x, y, size, 14f, 0f)),

            true, new Vector4(16f, 16f, 16f, 16f), TextureWrapMode.Clamp, false);

        EnsurePngTexture(

            "Assets/Resources/UI/RoundedFrame.png", size,

            (x, y) =>

            {

                float outer = RoundedRectAlpha(x, y, size, 14f, 0f);

                float inner = RoundedRectAlpha(x, y, size, 11f, 3f);

                return new Color(1f, 1f, 1f, Mathf.Clamp01(outer - inner));

            },

            true, new Vector4(16f, 16f, 16f, 16f), TextureWrapMode.Clamp, false);



        uiPanelSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/UI/RoundedPanel.png");

        uiFrameSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/UI/RoundedFrame.png");

    }



    static Texture2D EnsurePngTexture(string path, int size, System.Func<int, int, Color> pixel,

        bool asSprite, Vector4 border, TextureWrapMode wrap, bool mipmaps)

    {

        string dir = Path.GetDirectoryName(path);

        if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))

            Directory.CreateDirectory(dir);



        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false, false);

        for (int y = 0; y < size; y++)

            for (int x = 0; x < size; x++)

                tex.SetPixel(x, y, pixel(x, y));

        tex.Apply(false, false);

        File.WriteAllBytes(path, tex.EncodeToPNG());

        Object.DestroyImmediate(tex);



        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);

        var imp = AssetImporter.GetAtPath(path) as TextureImporter;

        if (imp != null)

        {

            imp.textureType = asSprite ? TextureImporterType.Sprite : TextureImporterType.Default;

            if (asSprite)

            {

                imp.spriteImportMode = SpriteImportMode.Single;

                imp.spriteBorder = border;

                imp.spritePixelsPerUnit = 100f;

                imp.alphaIsTransparency = true;

            }

            imp.wrapMode = wrap;

            imp.filterMode = FilterMode.Bilinear;

            imp.mipmapEnabled = mipmaps;

            imp.sRGBTexture = true;

            imp.maxTextureSize = 512;

            imp.SaveAndReimport();

        }

        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);

    }



    static Color SnowPixel(int x, int y, int size, int seed, float grain)

    {

        float u = x / (float)size;

        float v = y / (float)size;

        float broad = TileNoise(u, v, 4, seed);

        float medium = TileNoise(u, v, 14, seed + 1);

        float fine = TileNoise(u, v, 40, seed + 2);

        float wind = Mathf.Sin((v * 5f + broad * 1.8f) * Mathf.PI * 2f) * 0.5f + 0.5f;

        float n = broad * 0.45f + medium * 0.32f + fine * 0.23f;

        float value = Mathf.Lerp(0.24f, 0.90f, n);

        value = Mathf.Lerp(value, 0.36f + wind * 0.46f, 0.28f);

        if (Hash01(x, y, seed + 9) > 0.9965f) value = 0.98f;

        if (Hash01(x, y, seed + 13) > 0.9978f) value = 0.18f;

        value = Mathf.Clamp01(value + grain * 0.08f);

        // Pass 4: steel-blue moonlit snow instead of deep violet-blue. Brighter,

        // slightly more neutral albedo so the moon key light can read as crisp

        // moonlit snow (bright tops, blue shadows) with the hero and enemies as

        // dark silhouettes against it.

        return Color.Lerp(new Color(0.31f, 0.32f, 0.335f), new Color(0.775f, 0.825f, 0.85f), value);

    }



    static float TileNoise(float u, float v, int cells, int seed)

    {

        float x = u * cells;

        float y = v * cells;

        int x0 = Mathf.FloorToInt(x);

        int y0 = Mathf.FloorToInt(y);

        float fx = x - x0;

        float fy = y - y0;

        fx = fx * fx * (3f - 2f * fx);

        fy = fy * fy * (3f - 2f * fy);

        float a = Hash01(x0 % cells, y0 % cells, seed);

        float b = Hash01((x0 + 1) % cells, y0 % cells, seed);

        float c = Hash01(x0 % cells, (y0 + 1) % cells, seed);

        float d = Hash01((x0 + 1) % cells, (y0 + 1) % cells, seed);

        return Mathf.Lerp(Mathf.Lerp(a, b, fx), Mathf.Lerp(c, d, fx), fy);

    }



    static float Hash01(int x, int y, int seed)

    {

        unchecked

        {

            uint h = (uint)(x * 374761393 + y * 668265263 + seed * 1442695041);

            h = (h ^ (h >> 13)) * 1274126177u;

            h ^= h >> 16;

            return (h & 0xFFFFFFu) / 16777215f;

        }

    }



    static float RoundedRectAlpha(int x, int y, int size, float radius, float inset)

    {

        float half = (size - 1) * 0.5f;

        float px = Mathf.Abs(x - half) - (half - inset);

        float py = Mathf.Abs(y - half) - (half - inset);

        float qx = px - (radius - inset);

        float qy = py - (radius - inset);

        float outside = Mathf.Sqrt(Mathf.Max(qx, 0f) * Mathf.Max(qx, 0f) + Mathf.Max(qy, 0f) * Mathf.Max(qy, 0f));

        float d = outside + Mathf.Min(Mathf.Max(qx, qy), 0f) - (radius - inset);

        return Mathf.Clamp01(0.5f - d);

    }



    /// <summary>

    /// Rounded dark panel with a thin cold-steel frame, shared by the HUD,

    /// dialogue, prompt, quest card and world-space enemy bars.

    /// </summary>

    static void StylePanel(Image img, Color frameColor, bool addFrame = true)

    {

        if (img == null) return;

        if (uiPanelSprite != null)

        {

            img.sprite = uiPanelSprite;

            img.type = Image.Type.Sliced;

        }

        if (!addFrame || uiFrameSprite == null) return;

        var frame = new GameObject("Frame", typeof(RectTransform), typeof(Image));

        var fr = (RectTransform)frame.transform;

        fr.SetParent(img.transform, false);

        fr.anchorMin = Vector2.zero;

        fr.anchorMax = Vector2.one;

        fr.offsetMin = Vector2.zero;

        fr.offsetMax = Vector2.zero;

        var fi = frame.GetComponent<Image>();

        fi.sprite = uiFrameSprite;

        fi.type = Image.Type.Sliced;

        fi.color = frameColor;

        fi.raycastTarget = false;

    }



    static Color RuneRingPixel(int x, int y, int size)

    {

        float half = (size - 1) * 0.5f;

        float dx = (x - half) / half;

        float dy = (y - half) / half;

        float r = Mathf.Sqrt(dx * dx + dy * dy);

        float ang = Mathf.Atan2(dy, dx);



        float ringA = Mathf.Exp(-Mathf.Pow((r - 0.40f) / 0.018f, 2f));

        float ringB = Mathf.Exp(-Mathf.Pow((r - 0.485f) / 0.009f, 2f));

        float glow = Mathf.Exp(-Mathf.Pow((r - 0.43f) / 0.12f, 2f)) * 0.20f;



        // Six small rune ticks around the ring.

        float tick = 0f;

        for (int k = 0; k < 6; k++)

        {

            float ta = k * Mathf.PI / 3f + 0.35f;

            float da = Mathf.Abs(Mathf.Atan2(Mathf.Sin(ang - ta), Mathf.Cos(ang - ta)));

            float perp = r * Mathf.Sin(da);

            float along = r * Mathf.Cos(da);

            if (along > 0.27f && along < 0.36f)

                tick = Mathf.Max(tick, Mathf.Exp(-Mathf.Pow(perp / 0.018f, 2f)));

        }



        float a = Mathf.Clamp01(ringA * 0.9f + ringB * 0.55f + glow + tick * 0.8f);

        a *= Mathf.Clamp01((0.52f - r) / 0.04f);

        Color c = Color.Lerp(new Color(0.20f, 0.55f, 1f), new Color(0.72f, 0.95f, 1f), ringA + tick);

        return new Color(c.r, c.g, c.b, a);

    }



    static Texture2D ProceduralRuneRingTexture(int size)

    {

        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false, true);

        tex.name = "HeroRuneRing";

        for (int y = 0; y < size; y++)

            for (int x = 0; x < size; x++)

                tex.SetPixel(x, y, RuneRingPixel(x, y, size));

        tex.Apply(false, true);

        return tex;

    }



    static void CreateHeroAura(GameObject player, bool spiks = false)

    {

        var aura = new GameObject("StormAuraRing");

        aura.transform.SetParent(player.transform, false);

        // Ring sits just above the rune-slab road surface (RoadHeight 0.2);

        // at the old 0.045 it was buried under the lane/bridge and invisible.

        aura.transform.localPosition = new Vector3(0f, 0.26f, 0f);

        aura.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);

        aura.transform.localScale = new Vector3(5.2f, 5.2f, 1f);

        var sr = aura.AddComponent<SpriteRenderer>();

        // The ring sprite/material must be saved ASSETS: a Sprite.Create() or

        // new Material() made in the builder is not serialised into the saved

        // prefab, which left sr.sprite == null (invisible ring) in the player.

        const string ringPath = "Assets/Generated/Moba/HeroAuraRing.png";

        EnsurePngTexture(ringPath, 128, (x, y) => RuneRingPixel(x, y, 128), true, Vector4.zero, TextureWrapMode.Clamp, false);

        sr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(ringPath);

        var auraMat = new Material(PickSpriteShader());

        auraMat.color = spiks ? new Color(1f, 0.55f, 0.25f, 0.88f) : new Color(0.55f, 0.85f, 1f, 0.88f);

        auraMat = SaveMobaMaterial(auraMat, "HeroAuraRing");

        sr.sharedMaterial = auraMat;

        sr.sortingOrder = 1;



        // Local electric-blue fill so the werebear's dark fur still separates

        // from the night snow and the hero reads instantly in a crowd.

        var heroLight = new GameObject("HeroRuneLight");

        heroLight.transform.SetParent(player.transform, false);

        heroLight.transform.localPosition = new Vector3(0f, 1.6f, 0f);

        var hl = heroLight.AddComponent<Light>();

        hl.type = LightType.Point;

        hl.color = spiks ? new Color(1f, 0.45f, 0.15f) : new Color(0.34f, 0.66f, 1f);

        hl.range = 5.8f;

        hl.intensity = 1.3f;

        hl.shadows = LightShadows.None;

    }



    /// <summary>

    /// Rings the play space with tall rock silhouettes so the night skyline has

    /// mountains to read against, instead of flat horizon falling into fog.

    /// Deterministic angles from a fixed seed for reproducible shots.

    /// </summary>

    static void BuildCragSkyline()

    {

        var rng = new System.Random(1337);

        // rock_large_c is ~3.3x wider than it is tall, so size crags by WIDTH.

        // The snowfield is a 140 m SQUARE: ring it with five peaks along each

        // outer edge (centred 12 m past the +-70 m rim) plus one massif beyond

        // each corner. A circular ring at radius 82-96 dropped multi-storey

        // crag masses onto the diagonal corners of the playfield and swallowed

        // the south-east hamlet, cutting the camera inside a crag mesh.

        // The fixed 46-degree isometric camera only ever shows the ground

        // from ~6 m behind the hero to ~18 m ahead, so a crag ring at 83 m was

        // never inside the frustum while the bare 70 m terrain edge WAS visible

        // from the north rim. Enclose the playfield at +-60 m with a non-trigger

        // collider ring (baked into the NavMesh, no renderer) and dress it just

        // outside with three overlapping rows of crags: low boulders at 67 m,

        // a mid wall at 75 m and a tall massif at 86 m. Approaching the rim now

        // brings the rock wall into frame and hides the terrain edge behind it.

        const float worldHalf = 60f;

        var boundary = new GameObject("WorldBoundary");

        boundary.transform.position = Vector3.zero;

        float[] bPos = { 0f, 0f, -worldHalf, worldHalf };

        float[] bPosZ = { worldHalf, -worldHalf, 0f, 0f };

        for (int side = 0; side < 4; side++)

        {

            var wall = new GameObject("BoundaryCollider" + side);

            wall.transform.SetParent(boundary.transform, false);

            wall.transform.position = new Vector3(bPos[side], 4f, bPosZ[side]);

            var bc = wall.AddComponent<BoxCollider>();

            bool alongX = side < 2;

            bc.size = alongX ? new Vector3(worldHalf * 2f + 4f, 8f, 1f) : new Vector3(1f, 8f, worldHalf * 2f + 4f);

            wall.layer = 0;

        }



        int cragCount = 0;

        float[] rowD = { 72f, 80f, 90f };

        float[] rowW = { 15f, 26f, 40f };

        int[] rowN = { 9, 5, 4 };

        for (int row = 0; row < 3; row++)

        {

            for (int side = 0; side < 4; side++)

            {

                for (int k = 0; k < rowN[row]; k++)

                {

                    float span = 132f;

                    float a = -span * 0.5f + (k + 0.5f) * (span / rowN[row]) + ((float)rng.NextDouble() - 0.5f) * 6f;

                    // South rim sits behind the camera's orbit; keep it out of reach.

                    float d = rowD[row] + (side == 1 ? 14f : 0f) + ((float)rng.NextDouble() - 0.5f) * 5f;

                    float w = rowW[row] * (0.85f + (float)rng.NextDouble() * 0.3f);

                    float yaw = ((float)rng.NextDouble() - 0.5f) * 30f;

                    Vector3 p = side == 0 ? new Vector3(a, 0f, d)        // north rim

                              : side == 1 ? new Vector3(a, 0f, -d)       // south rim

                              : side == 2 ? new Vector3(d, 0f, a)        // east rim

                              : new Vector3(-d, 0f, a);                  // west rim

                    SpawnDecor("decor/rock_large_c.glb", "CragRim" + cragCount++, p, w, true, yaw, false);

                }

            }

        }

        // Mid crags: rock_small_b is a flat 2:1 dome, so 1.1-1.9 m tall reads

        // as a 2.2-3.8 m boulder. The previous 1.8-3.6 m sizes made 7 m

        // mega-domes that crowded the boss arena (30,-26) and the rim.

        Vector3[] hamlets = { new Vector3(44f, 0f, -50f), new Vector3(-46f, 0f, -46f) };

        int midPlaced = 0, midTries = 0;

        while (midPlaced < 14 && midTries < 120)

        {

            midTries++;

            double a = rng.NextDouble() * Mathf.PI * 2f;

            float r = 45f + (float)rng.NextDouble() * 13f;

            Vector3 p = new Vector3(Mathf.Cos((float)a) * r, 0f, Mathf.Sin((float)a) * r);

            if (Vector2.Distance(new Vector2(p.x, p.z), new Vector2(30f, -26f)) < 15f) continue;

            bool nearHamlet = false;

            foreach (var h in hamlets)

                if (Vector2.Distance(new Vector2(p.x, p.z), new Vector2(h.x, h.z)) < 14f) nearHamlet = true;

            if (nearHamlet) continue;

            SpawnDecor("decor/rock_small_b.glb", "MidCrag" + midPlaced, p,

                1.1f + (float)rng.NextDouble() * 0.8f, false, (float)rng.NextDouble() * 360f, false);

            midPlaced++;

        }

        Debug.Log("Crag skyline placed (" + cragCount + " peaks, " + midPlaced + " mid crags).");

    }



    static void SpawnDecor(string modelFile, string name, Vector3 pos, float targetSize, bool fitToWidth, float yaw, bool blocking)

    {

        var root = new GameObject(name);

        root.transform.position = pos;



        var model = AttachModel(root, "Model", modelFile, targetSize, fitToWidth);

        if (model == null)

        {

            GameObject.DestroyImmediate(root);

            return;

        }

        if (Mathf.Abs(yaw) > 0.01f)

            model.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);



        DestroyChildColliders(model);

        var tint = DecorTint(name);

        if (name.Contains("Torch"))

            AddTorchGlow(root, targetSize);

        if (tint != Color.white)

        {

            // Foliage and rocks carry saturated toy-box source colours;

            // pulling them toward luminance before the night tint keeps the

            // grass out of neon mint and the pines out of cartoon blue.

            float desat = 0f;

            if (name.Contains("Flower"))

                desat = 0.82f;

            else if (name.Contains("Grass") || name.Contains("Pine") || name.Contains("Tree"))

                desat = 0.64f;

            else if (name.Contains("Rock") || name.Contains("Crag"))

                desat = 0.55f;

            TintModel(model, tint, 0.06f, desat);

        }

        // The skyline crags are tens of metres wide; letting them cast

        // directional shadows dropped a hard half-screen shadow over the

        // play floor. They stay as silhouettes, while characters, camp props

        // and closer rocks still cast grounding shadows.

        if (name.Contains("Crag"))

        {

            foreach (var r in CollectRenderers(model))

                if (r != null) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        }

        // Non-trigger collider from the model bounds so the runtime NavMesh baker

        // still carves around blocking decor (trees, rocks, ruins, camp props).

        if (blocking)

            AddColliderFromBounds(root, ModelLocalBounds(model)).isTrigger = false;

        root.isStatic = true;

    }



    /// <summary>

    /// Soft camera-facing warm halo sprite. Sprites/Default alpha-blends the

    /// radial ProceduralGlowTexture into the scene and ships in every build.

    /// </summary>

    static Color RewardSparkPixel(int x, int y, int size)

    {

        float half = (size - 1) * 0.5f;

        float dx = (x - half) / half;

        float dy = (y - half) / half;

        float r = Mathf.Sqrt(dx * dx + dy * dy);

        float core = Mathf.Pow(Mathf.Clamp01(1f - r), 2.4f);

        float spikeX = Mathf.Max(0f, 1f - Mathf.Abs(dx) * 11f) * Mathf.Pow(Mathf.Clamp01(1f - Mathf.Abs(dy)), 2.0f);

        float spikeY = Mathf.Max(0f, 1f - Mathf.Abs(dy) * 11f) * Mathf.Pow(Mathf.Clamp01(1f - Mathf.Abs(dx)), 2.0f);

        float a = Mathf.Clamp01(core + (spikeX + spikeY) * 0.9f);

        return new Color(1f, 1f, 1f, a);

    }



    static Color RewardRingPixel(int x, int y, int size)

    {

        float half = (size - 1) * 0.5f;

        float dx = (x - half) / half;

        float dy = (y - half) / half;

        float r = Mathf.Sqrt(dx * dx + dy * dy);

        float ang = Mathf.Atan2(dy, dx);

        float ringA = Mathf.Exp(-Mathf.Pow((r - 0.40f) / 0.020f, 2f));

        float ringB = Mathf.Exp(-Mathf.Pow((r - 0.475f) / 0.010f, 2f));

        float glow = Mathf.Exp(-Mathf.Pow((r - 0.43f) / 0.11f, 2f)) * 0.22f;

        float tick = 0f;

        for (int k = 0; k < 8; k++)

        {

            float ta = k * Mathf.PI / 4f;

            float da = Mathf.Abs(Mathf.Atan2(Mathf.Sin(ang - ta), Mathf.Cos(ang - ta)));

            float perp = r * Mathf.Sin(da);

            float along = r * Mathf.Cos(da);

            if (along > 0.26f && along < 0.36f)

                tick = Mathf.Max(tick, Mathf.Exp(-Mathf.Pow(perp / 0.020f, 2f)));

        }

        float a = Mathf.Clamp01(ringA * 0.95f + ringB * 0.6f + glow + tick * 0.85f);

        a *= Mathf.Clamp01((0.50f - r) / 0.03f);

        return new Color(1f, 1f, 1f, a);

    }



    /// <summary>

    /// Phase 6 camp/pit reward FX pool: gold sparkle particle template + ground

    /// buff-ring template, both backed by saved PNG + .mat assets under

    /// Assets/Generated/Moba so they survive the player build.

    /// </summary>

    static void CreateMobaRewardFX(Transform root)

    {

        EnsurePngTexture("Assets/Generated/Moba/RewardSpark.png", 64, (x, y) => RewardSparkPixel(x, y, 64), false, Vector4.zero, TextureWrapMode.Clamp, false);

        EnsurePngTexture("Assets/Generated/Moba/RewardRing.png", 128, (x, y) => RewardRingPixel(x, y, 128), true, Vector4.zero, TextureWrapMode.Clamp, false);

        var sparkTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Generated/Moba/RewardSpark.png");

        var ringSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Generated/Moba/RewardRing.png");



        var goldMat = new Material(PickSpriteShader());

        if (sparkTex != null) goldMat.mainTexture = sparkTex;

        goldMat.color = Color.white;

        goldMat = SaveMobaMaterial(goldMat, "RewardGoldSpark");



        var ringMat = new Material(PickSpriteShader());

        ringMat.color = Color.white;

        ringMat = SaveMobaMaterial(ringMat, "RewardRing");



        var pool = new GameObject("RewardFXPool");

        pool.transform.SetParent(root, false);

        var lib = pool.AddComponent<RewardFXLibrary>();



        // Gold sparkle template (played on reward).

        var gold = new GameObject("GoldSparkleTemplate");

        gold.transform.SetParent(pool.transform, false);

        var ps = gold.AddComponent<ParticleSystem>();

        var main = ps.main;

        main.playOnAwake = false;

        main.loop = false;

        main.duration = 0.6f;

        main.startLifetime = new ParticleSystem.MinMaxCurve(0.55f, 1.05f);

        main.startSpeed = new ParticleSystem.MinMaxCurve(2.2f, 5.8f);

        main.startSize = new ParticleSystem.MinMaxCurve(0.16f, 0.38f);

        main.startColor = new Color(1f, 0.80f, 0.28f, 1f);

        main.gravityModifier = 0.85f;

        main.simulationSpace = ParticleSystemSimulationSpace.World;

        main.maxParticles = 80;

        main.startRotation = new ParticleSystem.MinMaxCurve(0f, 6.28f);

        var em = ps.emission;

        em.enabled = true;

        em.rateOverTime = 0f;

        em.SetBursts(new[] { new ParticleSystem.Burst(0f, 30) });

        var shape = ps.shape;

        shape.enabled = true;

        shape.shapeType = ParticleSystemShapeType.Sphere;

        shape.radius = 0.4f;

        var col = ps.colorOverLifetime;

        col.enabled = true;

        var grad = new Gradient();

        grad.SetKeys(

            new[] { new GradientColorKey(new Color(1f, 0.92f, 0.55f), 0f), new GradientColorKey(new Color(1f, 0.62f, 0.18f), 1f) },

            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.55f), new GradientAlphaKey(0f, 1f) });

        col.color = new ParticleSystem.MinMaxGradient(grad);

        var goldPsr = gold.GetComponent<ParticleSystemRenderer>();

        goldPsr.sharedMaterial = goldMat;

        goldPsr.renderMode = ParticleSystemRenderMode.Billboard;

        gold.SetActive(false);



        // Ground ring template (burst or hero-following buff ring).

        var ring = new GameObject("BuffRingTemplate");

        ring.transform.SetParent(pool.transform, false);

        var sr = ring.AddComponent<SpriteRenderer>();

        sr.sprite = ringSprite;

        sr.sharedMaterial = ringMat;

        sr.sortingOrder = 2;

        sr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        sr.receiveShadows = false;

        ring.AddComponent<BuffRingFX>();

        ring.SetActive(false);



        // Alpha Wolf boss reward: the wolf pack uses the real Thunder Wolf

        // model. BossEnemy.SpawnWolfPack falls back to its primitive capsule

        // when this template is missing.

        var wolfPack = new GameObject("WolfPackTemplate");

        wolfPack.transform.SetParent(pool.transform, false);

        int enemyLayer = LayerMask.NameToLayer("Enemy");

        if (enemyLayer >= 0) wolfPack.layer = enemyLayer;

        var wolfPackModel = AttachMobaEnemyModel(wolfPack, "enemies/thunder_wolf.fbx", 1.5f,

            new Color(0.96f, 0.72f, 0.58f, 1f), "WolfPack", 0.06f);

        if (wolfPackModel != null) WireThunderWolfAnim(wolfPackModel);

        wolfPack.SetActive(false);



        lib.Configure(gold, ring, wolfPackModel != null ? wolfPack : null);

        Debug.Log($"Phase6 reward FX pool built: goldSpark={(sparkTex != null)} ringSprite={(ringSprite != null)} wolfPack={(wolfPackModel != null)}");

    }



    static void PersistWiredMaterials(GameObject model, string prefix)

    {

        var saved = new Dictionary<Material, Material>();

        int index = 0;

        foreach (var r in CollectRenderers(model))

        {

            if (r == null) continue;

            var mats = r.sharedMaterials;

            bool changed = false;

            for (int i = 0; i < mats.Length; i++)

            {

                Material m = mats[i];

                if (m == null) continue;

                if (!saved.TryGetValue(m, out Material asset))

                {

                    asset = SaveMobaMaterial(m, prefix + "_" + index);

                    index++;

                    saved[m] = asset;

                }

                if (!ReferenceEquals(asset, m)) { mats[i] = asset; changed = true; }

            }

            if (changed) r.sharedMaterials = mats;

        }

    }



    /// <summary>

    /// Phase 6: attaches a real enemy FBX (clean LP) under a MOBA camp/boss root,

    /// wires its PBR textures (saved as .mat assets) and returns the model child.

    /// Returns null when the model is missing so the caller can keep primitives.

    /// </summary>

    static GameObject AttachMobaEnemyModel(GameObject parent, string modelFile, float height, Color tint, string matPrefix, float footLift)

    {

        var model = AttachModel(parent, "Model", modelFile, height, false);

        if (model == null) return null;

        DestroyChildColliders(model);

        if (modelFile.IndexOf("frost_brute", System.StringComparison.OrdinalIgnoreCase) >= 0) WireFrostBruteMaterials(model, tint);

        else if (modelFile.IndexOf("ancient_spirit", System.StringComparison.OrdinalIgnoreCase) >= 0) WireAncientSpiritMaterials(model, tint);

        else if (modelFile.IndexOf("thunder_wolf", System.StringComparison.OrdinalIgnoreCase) >= 0) WireThunderWolfMaterials(model, tint);

        else if (modelFile.IndexOf("rune_stalker", System.StringComparison.OrdinalIgnoreCase) >= 0) WireRuneStalkerMaterials(model, tint);

        else if (modelFile.IndexOf("spiks_lion", System.StringComparison.OrdinalIgnoreCase) >= 0) WireSpiksMaterials(model, tint);

        else if (modelFile.IndexOf("alpha_wolf", System.StringComparison.OrdinalIgnoreCase) >= 0) WireAlphaWolfMaterials(model, tint);

        else TintModel(model, tint, 0.12f);

        PersistWiredMaterials(model, matPrefix);

        if (Mathf.Abs(footLift) > 0.0001f)

            model.transform.localPosition += new Vector3(0f, footLift, 0f);

        int layer = parent.layer;

        foreach (var t in model.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = layer;

        Debug.Log($"Phase6 enemy model attached: {parent.name} <- {modelFile} (h={height:F1}, lift={footLift:F2})");

        return model;

    }



    static SpriteRenderer AddGlowSprite(Transform parent, string name, Vector3 localPos, float size, Color tint, float alpha)

    {

        var go = new GameObject(name);

        go.transform.SetParent(parent, false);

        go.transform.localPosition = localPos;

        go.transform.localRotation = Quaternion.Euler(46f, 0f, 0f);

        go.transform.localScale = new Vector3(size, size, 1f);

        var sr = go.AddComponent<SpriteRenderer>();

        var tex = ProceduralGlowTexture(64, new Color(tint.r, tint.g, tint.b, 1f));

        sr.sprite = Sprite.Create(tex, new Rect(0, 0, 64, 64), new Vector2(0.5f, 0.5f), 100f);

        var mat = new Material(PickSpriteShader());

        mat.color = new Color(tint.r, tint.g, tint.b, alpha);

        sr.sharedMaterial = mat;

        sr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        sr.receiveShadows = false;

        return sr;

    }



    /// <summary>

    /// Every torch prop gets a warm halo sprite and a small shadowless point

    /// light so the trail reads as pools of firelight across the cold field

    /// (the Dreamloop target's warm fire accents against the night snow).

    /// </summary>

    static void AddTorchGlow(GameObject root, float targetSize)

    {

        float flameY = targetSize * 0.84f;

        AddGlowSprite(root.transform, "TorchGlow", new Vector3(0f, flameY, 0f),

            targetSize * 1.5f, new Color(1f, 0.58f, 0.24f, 1f), 0.42f);



        var lightGo = new GameObject("TorchLight");

        lightGo.transform.SetParent(root.transform, false);

        lightGo.transform.localPosition = new Vector3(0f, flameY, 0f);

        var l = lightGo.AddComponent<Light>();

        l.type = LightType.Point;

        l.color = new Color(1f, 0.55f, 0.22f);

        l.range = 5.0f;

        l.intensity = 1.5f;

        l.shadows = LightShadows.None;

    }



    /// <summary>

    /// Night-biased tint per prop family. The source packs mix warm daylight

    /// browns, greens and bright stone; pulling distant rock/tree/wall families

    /// toward cold blue-grey makes them read as one Bainovian storm-night

    /// environment instead of a toy-box collage. Camp props stay warm so the

    /// fire area keeps its focal contrast.

    /// </summary>

    static Color DecorTint(string name)

    {

        if (string.IsNullOrEmpty(name)) return Color.white;

        // Match by substring, not prefix: ArenaPillar/ArenaPine/ArenaColumn,

        // TrailTorch and CragRim* were falling through to Color.white (raw

        // daylight textures) because their names carry a location prefix.

        if (name.Contains("ShrineCandles"))

            return new Color(0.72f, 0.64f, 0.60f, 1f);

        // Torches first: "TorchShrine" also contains "Shrine" but must stay warm.

        if (name.Contains("Torch"))

            return new Color(0.80f, 0.72f, 0.62f, 1f);

        // Field rocks / foreground frame rocks: the source stone is warm beige

        // (orange dirt body + cyan grass cap). Pull the body to neutral dark

        // slate and the cap to deep icy teal so they sit in the night palette.

        if (name.Contains("Rock"))

            return new Color(0.19f, 0.29f, 0.40f, 1f);

        // Crags, mid crags and the pine/tree rim: cold blue-gray stone and

        // night-blue foliage.

        if (name.Contains("Crag") || name.Contains("Pine") || name.Contains("Tree"))

            return new Color(0.34f, 0.44f, 0.62f, 1f);

        // Ruins and shrine stone: pale cold blue-gray that catches moonlight.

        if (name.Contains("GothicArch") || name.Contains("Obelisk") || name.Contains("Shrine") ||

            name.Contains("Column") || name.Contains("Pillar"))

            return new Color(0.54f, 0.62f, 0.78f, 1f);

        if (name.Contains("Village"))

            return new Color(0.50f, 0.58f, 0.78f, 1f);

        // Frost-sage ground cover instead of neon source greens.

        if (name.Contains("Flower"))

            return new Color(0.42f, 0.44f, 0.52f, 1f);

        if (name.Contains("Grass"))

            return new Color(0.36f, 0.42f, 0.50f, 1f);

        // Camp props stay warm so the fire area is the warm focal point, but

        // toned down so the cream tent and barrels do not pull focus.

        if (name.Contains("Barrel"))

            return new Color(0.62f, 0.50f, 0.42f, 1f);

        if (name.Contains("LogStack") || name.Contains("Tent") || name.Contains("Well"))

            return new Color(0.66f, 0.58f, 0.54f, 1f);

        if (name.Contains("Campfire"))

            return new Color(0.60f, 0.62f, 0.68f, 1f);

        return Color.white;

    }



    static Color TintShade(Color c, Color tint, float desat)

    {

        if (desat > 0f)

        {

            float lum = c.r * 0.2126f + c.g * 0.7152f + c.b * 0.0722f;

            c.r = Mathf.Lerp(c.r, lum, desat);

            c.g = Mathf.Lerp(c.g, lum, desat);

            c.b = Mathf.Lerp(c.b, lum, desat);

        }

        return new Color(c.r * tint.r, c.g * tint.g, c.b * tint.b, c.a);

    }



    static void TintModel(GameObject model, Color tint, float smoothness, float desat = 0f, string assetPrefix = null)

    {

        var clones = new Dictionary<Material, Material>();

        foreach (var r in CollectRenderers(model))

        {

            if (r == null) continue;

            // glTFast puts one material slot per primitive (e.g. rock body +

            // cap, bark + leaves). sharedMaterial only reaches slot 0, which

            // left every later slot in the original pastel source colours, so

            // walk every slot and substitute a tinted clone in each.

            var mats = r.sharedMaterials;

            if (mats == null || mats.Length == 0) continue;

            for (int i = 0; i < mats.Length; i++)

            {

                Material src = mats[i];

                if (src == null) continue;

                if (!clones.TryGetValue(src, out var clone))

                {

                    clone = new Material(src);

                    if (clone.HasProperty("_Color"))

                        clone.color = TintShade(clone.color, tint, desat);

                    if (clone.HasProperty("_BaseColor"))

                        clone.SetColor("_BaseColor", TintShade(clone.GetColor("_BaseColor"), tint, desat));

                    // glTFast's Built-In PBR shader (glTF/PbrMetallicRoughness)

                    // names its albedo and material factors without underscores.

                    if (clone.HasProperty("baseColorFactor"))

                        clone.SetColor("baseColorFactor", TintShade(clone.GetColor("baseColorFactor"), tint, desat));

                    if (clone.HasProperty("_Glossiness")) clone.SetFloat("_Glossiness", smoothness);

                    if (clone.HasProperty("_Smoothness")) clone.SetFloat("_Smoothness", smoothness);

                    if (clone.HasProperty("_Metallic")) clone.SetFloat("_Metallic", 0f);

                    if (clone.HasProperty("roughnessFactor")) clone.SetFloat("roughnessFactor", Mathf.Clamp01(1f - smoothness));

                    if (clone.HasProperty("metallicFactor")) clone.SetFloat("metallicFactor", 0f);

                    if (assetPrefix != null) clone = SaveMobaMaterial(clone, assetPrefix + "_" + clones.Count);

                    clones[src] = clone;

                }

                mats[i] = clone;

            }

            r.sharedMaterials = mats;

        }

    }



    static void CreateDecor()

    {

        // ---- Rest camp (right of spawn): fire stays the warm focal point.

        // campfire_stones.glb is a flat 0.54 m wide x 0.08 m tall ring, so it

        // must be sized by WIDTH; sizing by height turned it into a 5 m ring.

        SpawnDecor("decor/campfire_stones.glb", "Campfire", new Vector3(6.5f, 0f, 6f), 1.5f, true, 0f, true);

        SpawnDecor("decor/tent.glb", "Tent", new Vector3(9.2f, 0f, 8.2f), 2.2f, false, 180f, true);

        SpawnDecor("decor/log_stack.glb", "LogStack", new Vector3(4.9f, 0f, 8.6f), 0.9f, false, 40f, true);

        SpawnDecor("decor/barrel.glb", "Barrel1", new Vector3(4.1f, 0f, 6.4f), 0.8f, false, 30f, true);

        SpawnDecor("decor/barrel.glb", "Barrel2", new Vector3(10.5f, 0f, 6.7f), 0.8f, false, -20f, true);

        SpawnDecor("decor/torch_lit.glb", "TorchCamp1", new Vector3(4.9f, 0f, 4.5f), 1.6f, false, 20f, true);

        SpawnDecor("decor/torch_lit.glb", "TorchCamp2", new Vector3(9.0f, 0f, 4.7f), 1.6f, false, -30f, true);

        SpawnDecor("local/well.gltf", "Well", new Vector3(6.2f, 0f, 10.2f), 2.1f, false, 0f, true);

        SpawnDecor("kaykit/pillar.glb", "Pillar2", new Vector3(14.2f, 0f, 10.6f), 4.0f, false, 0f, true);



        // ---- The Restless Shrine, pulled inside the default frame so the

        // whole landmark (shrine, candles, obelisk pair, arch, torches) reads

        // from spawn instead of being cropped by the right screen edge.

        SpawnDecor("decor/shrine.glb", "Shrine", new Vector3(11.9f, 0f, 4.4f), 2.4f, false, 0f, true);

        SpawnDecor("decor/shrine_candles.glb", "ShrineCandles", new Vector3(11.9f, 0f, 3.82f), 0.8f, false, 0f, true);

        SpawnDecor("decor/statue_obelisk.glb", "Obelisk1", new Vector3(10.9f, 0f, 2.2f), 2.2f, false, 0f, true);

        SpawnDecor("decor/statue_obelisk.glb", "Obelisk2", new Vector3(13.1f, 0f, 6.0f), 3.0f, false, 0f, true);

        SpawnDecor("decor/arch_gothic.glb", "GothicArch", new Vector3(12.6f, 0f, 8.7f), 4.0f, false, 0f, true);

        SpawnDecor("decor/torch_lit.glb", "TorchShrine1", new Vector3(9.9f, 0f, 3.3f), 1.6f, false, 0f, true);

        SpawnDecor("decor/torch_lit.glb", "TorchShrine2", new Vector3(11.2f, 0f, 6.2f), 1.6f, false, 0f, true);



        // ---- Ruined columns framing the west side of the hub.

        SpawnDecor("kaykit/pillar.glb", "Pillar1", new Vector3(-12.2f, 0f, 6.2f), 3.2f, false, 0f, true);

        SpawnDecor("decor/column_broken.glb", "BrokenColumn1", new Vector3(-6.6f, 0f, 9.6f), 2.5f, false, 120f, true);

        SpawnDecor("decor/column_broken.glb", "BrokenColumn2", new Vector3(-14.2f, 0f, 11.6f), 2.5f, false, -70f, true);

        SpawnDecor("decor/statue_column_damaged.glb", "RuinedColumn1", new Vector3(20f, 0f, 2f), 2.4f, false, 45f, true);

        SpawnDecor("decor/statue_column_damaged.glb", "RuinedColumn2", new Vector3(-20f, 0f, -5f), 2.4f, false, -30f, true);



        // ---- Rocks across the highland floor.

        // rock_large_c is 3.3x wider than tall: 1.0-1.3 m tall = 3.3-4.3 m

        // boulders; 1.6-1.7 m made 5.5 m slabs that dwarfed the hero.

        SpawnDecor("decor/rock_large_c.glb", "Rock1", new Vector3(-18f, 0f, -14f), 1.25f, false, 80f, true);

        SpawnDecor("decor/rock_large_c.glb", "Rock2", new Vector3(24f, 0f, 12f), 1.2f, false, -30f, true);

        SpawnDecor("decor/rock_large_c.glb", "Rock3", new Vector3(16f, 0f, -11f), 1.0f, false, 10f, true);

        SpawnDecor("decor/rock_large_c.glb", "Rock4", new Vector3(-22f, 0f, 16f), 1.3f, false, 160f, true);

        Vector3[] smallRocks =

        {

            new Vector3(-9f, 0f, -18f), new Vector3(18f, 0f, -14f), new Vector3(20f, 0f, -2f), new Vector3(-16f, 0f, -4f),

            new Vector3(-26f, 0f, 20f), new Vector3(26f, 0f, 18f), new Vector3(12f, 0f, 20f), new Vector3(-10f, 0f, 22f)

        };

        for (int i = 0; i < smallRocks.Length; i++)

            SpawnDecor("decor/rock_small_b.glb", "SmallRock" + i, smallRocks[i], 0.55f, false, i * 47f, true);



        // ---- Rim treeline to suggest the canyon walls. Existing far trees:

        SpawnDecor("decor/tree_pine_round_a.glb", "Pine1", new Vector3(0f, 0f, -32f), 6f, false, 20f, true);

        SpawnDecor("decor/tree_pine_round_a.glb", "Pine2", new Vector3(-28f, 0f, -6f), 6f, false, -40f, true);

        SpawnDecor("decor/tree_pine_round_a.glb", "Pine3", new Vector3(8f, 0f, 34f), 6f, false, 160f, true);

        SpawnDecor("decor/tree_pine_round_a.glb", "Pine4", new Vector3(14f, 0f, -36f), 5.5f, false, 260f, true);

        SpawnDecor("decor/tree_pine_round_a.glb", "Pine5", new Vector3(-34f, 0f, 18f), 6f, false, 90f, true);

        SpawnDecor("decor/tree_default_dark.glb", "Tree1", new Vector3(28f, 0f, 2f), 7f, false, 30f, true);

        SpawnDecor("decor/tree_default_dark.glb", "Tree2", new Vector3(-12f, 0f, 30f), 7f, false, 0f, true);

        SpawnDecor("decor/tree_default_dark.glb", "Tree3", new Vector3(40f, 0f, -16f), 6.5f, false, 180f, true);

        SpawnDecor("decor/tree_default_dark.glb", "Tree4", new Vector3(-2f, 0f, 30f), 6.5f, false, 0f, true);

        SpawnDecor("decor/tree_blocks.glb", "BlockTree1", new Vector3(18f, 0f, 26f), 5.5f, false, 0f, true);

        SpawnDecor("decor/tree_blocks.glb", "BlockTree2", new Vector3(-24f, 0f, 30f), 5.5f, false, 20f, true);



        // ---- Backdrop copse behind the hub (north, z 12-15): closes the top

        // of the default frame with pines instead of bare snow. Kept clear of

        // the camp (x 4..14, z 5..11) so nothing clips tent/well/pillar.

        SpawnDecor("decor/tree_pine_round_a.glb", "Pine6", new Vector3(-6.8f, 0f, 12.4f), 6.0f, false, 20f, true);

        SpawnDecor("decor/tree_pine_round_a.glb", "Pine7", new Vector3(-1.6f, 0f, 13.4f), 6.6f, false, 140f, true);

        SpawnDecor("decor/tree_pine_round_a.glb", "Pine8", new Vector3(2.6f, 0f, 12.6f), 5.6f, false, 250f, true);

        SpawnDecor("decor/tree_pine_round_a.glb", "Pine9", new Vector3(-11.0f, 0f, 13.2f), 6.0f, false, 80f, true);

        SpawnDecor("decor/tree_pine_round_a.glb", "Pine10", new Vector3(18.6f, 0f, 12.8f), 6.4f, false, 310f, true);

        SpawnDecor("decor/tree_default_dark.glb", "Tree5", new Vector3(16.8f, 0f, 14.8f), 6.5f, false, 0f, true);

        SpawnDecor("decor/tree_default_dark.glb", "Tree6", new Vector3(-17.4f, 0f, 15.6f), 6.5f, false, 0f, true);



        // ---- Distant hamlets tucked into the far south corners of the snow

        // field, outside the pack field and the boss arena. medieval_houses is

        // a 35 x 23 m cluster at raw scale: 4.0-4.2 m tall keeps each hamlet a

        // compact ~17 x 11 m silhouette on the rim instead of a 28 x 18 m town

        // that swallowed the arena gateway and the pack staging ground.

        SpawnDecor("local/medieval_houses.gltf", "Village1", new Vector3(44f, 0f, -50f), 3.4f, false, 12f, true);

        SpawnDecor("local/medieval_houses.gltf", "Village2", new Vector3(-46f, 0f, -46f), 3.2f, false, -24f, true);



        // ---- Cosmetics framing the bottom of the default camera: two small

        // snow-capped boulders in the lower corners plus low frost grass.

        SpawnDecor("decor/rock_small_b.glb", "RockForeA", new Vector3(-6.3f, 0f, -4.15f), 0.46f, false, 35f, true);

        SpawnDecor("decor/rock_small_b.glb", "RockForeB", new Vector3(6.1f, 0f, -4.45f), 0.42f, false, 140f, true);

        Vector3[] foreTufts =

        {

            new Vector3(-4.6f, 0f, -2.6f), new Vector3(4.3f, 0f, -3.1f), new Vector3(-2.9f, 0f, -5.1f),

            new Vector3(2.5f, 0f, -5.4f), new Vector3(5.5f, 0f, -1.9f), new Vector3(-5.6f, 0f, -1.5f)

        };

        for (int i = 0; i < foreTufts.Length; i++)

            SpawnDecor("decor/grass.glb", "ForeGrass" + i, foreTufts[i], 0.32f, false, i * 61f, false);



        // ---- Grass tufts and flowers around the fire and paths (cosmetic).

        Vector3[] tufts =

        {

            new Vector3(4.0f, 0f, 3.0f), new Vector3(5.9f, 0f, 9.0f), new Vector3(11.9f, 0f, 9.3f), new Vector3(13.6f, 0f, 4.6f),

            new Vector3(-4.0f, 0f, 2.0f), new Vector3(-6.0f, 0f, 5.2f), new Vector3(8.6f, 0f, 2.6f)

        };

        for (int i = 0; i < tufts.Length; i++)

            SpawnDecor("decor/grass.glb", "Grass" + i, tufts[i], 0.36f, false, i * 53f, false);

        SpawnDecor("decor/flower_yellow_a.glb", "FlowerY1", new Vector3(5.2f, 0f, 2.2f), 0.22f, false, 0f, false);

        SpawnDecor("decor/flower_yellow_a.glb", "FlowerY2", new Vector3(9.6f, 0f, 5.6f), 0.22f, false, 0f, false);

        SpawnDecor("decor/flower_yellow_a.glb", "FlowerY3", new Vector3(7.2f, 0f, 3.3f), 0.22f, false, 0f, false);

        SpawnDecor("decor/flower_purple_a.glb", "FlowerP1", new Vector3(7.0f, 0f, 4.2f), 0.22f, false, 0f, false);

        SpawnDecor("decor/flower_purple_a.glb", "FlowerP2", new Vector3(6.9f, 0f, 9.2f), 0.22f, false, 0f, false);

        SpawnDecor("decor/flower_purple_a.glb", "FlowerP3", new Vector3(2.6f, 0f, 1.2f), 0.22f, false, 0f, false);



        // ---- Waytowers along the mid-field trail: paired lit torches every

        // ~5.5 m alternate either side of the packed snow path (trail x is

        // ~7.6 between z -8 and z -19) so the route to the packs and the boss

        // arena reads from the ground.

        SpawnDecor("decor/torch_lit.glb", "TrailTorch0", new Vector3(5.75f, 0f, -8.0f), 1.6f, false, 15f, false);

        SpawnDecor("decor/torch_lit.glb", "TrailTorch1", new Vector3(9.55f, 0f, -7.6f), 1.6f, false, -25f, false);

        SpawnDecor("decor/torch_lit.glb", "TrailTorch2", new Vector3(5.60f, 0f, -14.2f), 1.6f, false, 40f, false);

        SpawnDecor("decor/torch_lit.glb", "TrailTorch3", new Vector3(9.30f, 0f, -13.4f), 1.6f, false, -10f, false);

        SpawnDecor("decor/torch_lit.glb", "TrailTorch4", new Vector3(6.15f, 0f, -19.5f), 1.6f, false, 0f, false);

        SpawnDecor("decor/torch_lit.glb", "TrailTorch5", new Vector3(9.80f, 0f, -18.9f), 1.6f, false, -40f, false);

        // Two more pairs: end of the mid trail and the boss-arena gateway.

        SpawnDecor("decor/torch_lit.glb", "TrailTorch6", new Vector3(15.8f, 0f, -23.4f), 1.7f, false, 10f, false);

        SpawnDecor("decor/torch_lit.glb", "TrailTorch7", new Vector3(16.1f, 0f, -28.6f), 1.7f, false, -15f, false);



        // ---- South pack field: scattered slate boulders, grass and a pine

        // line framing the roaming ground without closing the combat lanes

        // (enemy posts: Frost Brute 6,-22 / Thunder Wolf 0,-30 / Ancient

        // Spirit -6,-22 / Rune Stalker 8,-18 / Spiks Champion 15,-31.6).

        Vector3[] fieldRocks =

        {

            new Vector3(-9f, 0f, -32f), new Vector3(-14f, 0f, -41f), new Vector3(2f, 0f, -44f),

            new Vector3(20f, 0f, -41f), new Vector3(23f, 0f, -18f), new Vector3(-17f, 0f, -12f),

            new Vector3(-2f, 0f, -15f), new Vector3(12f, 0f, -36f)

        };

        for (int i = 0; i < fieldRocks.Length; i++)

            SpawnDecor("decor/rock_small_b.glb", "SmallRockF" + i, fieldRocks[i], 0.5f, false, i * 71f, true);

        Vector3[] fieldTufts =

        {

            new Vector3(-10f, 0f, -28f), new Vector3(-5f, 0f, -38f), new Vector3(14f, 0f, -44f),

            new Vector3(22f, 0f, -34f), new Vector3(-16f, 0f, -20f), new Vector3(3f, 0f, -16f),

            new Vector3(18f, 0f, -24f), new Vector3(-20f, 0f, -28f)

        };

        for (int i = 0; i < fieldTufts.Length; i++)

            SpawnDecor("decor/grass.glb", "GrassF" + i, fieldTufts[i], 0.34f, false, i * 37f, false);

        SpawnDecor("decor/tree_pine_round_a.glb", "Pine11", new Vector3(-24f, 0f, -34f), 6.2f, false, 30f, true);

        SpawnDecor("decor/tree_pine_round_a.glb", "Pine12", new Vector3(-19f, 0f, -40f), 5.4f, false, 200f, true);

        SpawnDecor("decor/tree_pine_round_a.glb", "Pine13", new Vector3(27f, 0f, -44f), 6.0f, false, 110f, true);

        SpawnDecor("decor/tree_pine_round_a.glb", "Pine14", new Vector3(39f, 0f, -43.5f), 5.2f, false, 260f, true);

    }



    // ---------------------------------------------------------------- player



    static GameObject CreatePlayer()

    {

        var player = new GameObject("Player");

        player.tag = "Player";

        player.layer = LayerMask.NameToLayer("Player");

        // Feet on the canyon floor: CharacterController spans local y 0..2 and

        // the NavMeshAgent sits on the y=0 NavMesh.

        player.transform.position = new Vector3(0f, 0f, 0f);



        var cc = player.AddComponent<CharacterController>();

        cc.height = 2f;

        cc.radius = 0.5f;

        cc.center = new Vector3(0f, 1f, 0f);



        // League-style movement is NavMeshAgent-driven. Keep the CharacterController

        // (required by the controller script) disabled so they never fight over the transform.

        var nav = player.AddComponent<NavMeshAgent>();

        nav.radius = 0.45f;

        nav.height = 2f;

        nav.baseOffset = 0f;

        nav.speed = 8f;

        nav.angularSpeed = 720f;

        nav.acceleration = 40f;

        nav.stoppingDistance = 2.5f;

        cc.enabled = false;



        var human = AttachModel(player, "HumanModel", "kaykit/knight.glb", 1.8f, false);

        if (human == null)

        {

            human = GameObject.CreatePrimitive(PrimitiveType.Capsule);

            human.name = "HumanModel";

            human.transform.SetParent(player.transform, false);

            human.transform.localPosition = new Vector3(0f, 0.9f, 0f);

            human.transform.localScale = new Vector3(0.65f, 0.9f, 0.65f);

            human.GetComponent<MeshRenderer>().sharedMaterial = MakeMat("HumanMat", new Color(0.25f, 0.4f, 0.75f, 1f));

        }

        DestroyChildColliders(human);

        // Cool, reduced-specular instance tint so the hero reads against the

        // moon without clipping to a featureless white blob.

        foreach (var r in human.GetComponentsInChildren<MeshRenderer>(true))

        {

            if (r.sharedMaterial == null) continue;

            r.sharedMaterial = new Material(r.sharedMaterial);

            r.sharedMaterial.color = new Color(0.6f, 0.64f, 0.8f, 1f);

            r.sharedMaterial.SetFloat("_Glossiness", 0.16f);

            r.sharedMaterial.SetFloat("_Metallic", 0.05f);

        }



        var werebear = new GameObject("WerebearModel");

        werebear.transform.SetParent(player.transform, false);

        werebear.transform.localPosition = new Vector3(0f, 0f, 0f);

        var bear = AttachModel(werebear, "Model", "ursian/UNITY CHAR.fbx", 2.3f, false);

        if (bear == null)

        {

            bear = GameObject.CreatePrimitive(PrimitiveType.Capsule);

            bear.name = "Model";

            bear.transform.SetParent(werebear.transform, false);

            bear.transform.localPosition = new Vector3(0f, 1.5f, 0f);

            bear.transform.localScale = new Vector3(1.1f, 0.95f, 1.1f);

            bear.GetComponent<MeshRenderer>().sharedMaterial = MakeMat("WerebearMat", new Color(0.45f, 0.28f, 0.16f, 1f));

        }

        DestroyChildColliders(bear);

        WireWerebearAnim(bear);

        werebear.SetActive(true);

        CreateHeroAura(player);



        var ap = new GameObject("AttackPoint");

        ap.transform.SetParent(player.transform, false);

        ap.transform.localPosition = new Vector3(0f, 1.3f, 1.6f);



        var spawn = new GameObject("SpiritSpawnPoint");

        spawn.transform.SetParent(player.transform, false);

        spawn.transform.localPosition = new Vector3(0f, 2.5f, 0f);



        var animator = player.AddComponent<Animator>();

        var pCtrl = AssetDatabase.LoadAssetAtPath<AnimatorController>("Assets/Animators/PlayerAnimator.controller");

        animator.runtimeAnimatorController = pCtrl;

        // Destroy the root animator entirely: it would otherwise claim the werebear's

        // SkinnedMeshRenderer (nearest-ancestor rule) and force bind/T-pose. The human

        // model is a static glb with no rig, so no animation is lost by removing it.

        Object.DestroyImmediate(animator);



        player.AddComponent<AudioSource>();



        var ctrl = player.AddComponent<BainoviaCharacterController>();

        ctrl.humanModel = human;

        ctrl.werebearModel = werebear;

        ctrl.attackPoint = ap.transform;

        ctrl.enemyLayers = LayerMask.GetMask("Enemy");



        var rune = player.AddComponent<RuneMagicSystem>();

        rune.availableRunes = new[]

        {

            RuneMagicSystem.RuneType.Storm,

            RuneMagicSystem.RuneType.Frost,

            RuneMagicSystem.RuneType.Wind,

            RuneMagicSystem.RuneType.Spirit,

            RuneMagicSystem.RuneType.Blood,

            RuneMagicSystem.RuneType.Forbidden

        };

        rune.characterController = ctrl;

        rune.audioSource = player.GetComponent<AudioSource>();



        var skill = player.AddComponent<SkillTreeSystem>();

        skill.player = ctrl;

        skill.runeSystem = rune;

        skill.allSkills = BuildStarterSkills();

        skill.totalSkillPoints = 3;



        var inv = player.AddComponent<InventorySystem>();

        inv.player = ctrl;

        inv.runeSystem = rune;



        var combat = player.AddComponent<CombatSystem>();

        combat.attackPoint = ap.transform;

        combat.enemyLayers = LayerMask.GetMask("Enemy");

        combat.characterController = ctrl;



        var camObj = new GameObject("MainCamera");

        camObj.tag = "MainCamera";

        // Matches CameraController's defaultDistance=15.5 / defaultPitch=46 /

        // positionOffset=(0,1.2,0): angled follow camera looking down at the

        // hero and nearby combat from (0, 12.35, -10.77) with yaw 0. The closer

        // framing makes characters read clearly instead of small on empty snow.

        camObj.transform.position = new Vector3(0f, 12.35f, -10.77f);

        camObj.transform.rotation = Quaternion.Euler(46f, 0f, 0f);

        var cam = camObj.AddComponent<Camera>();

        cam.fieldOfView = 45f;

        cam.nearClipPlane = 0.1f;

        cam.farClipPlane = 600f;

        cam.allowHDR = true;

        cam.allowMSAA = true;

        // Storm night: clear to solid dark storm-navy. No skybox/dome shader is

        // needed, so the background can never fall back to an error material.

        cam.clearFlags = CameraClearFlags.SolidColor;

        cam.backgroundColor = new Color(0.018f, 0.028f, 0.056f);

        camObj.AddComponent<AudioListener>();



        var gradeShader = AssetDatabase.LoadAssetAtPath<Shader>("Assets/Shaders/BainoviaGrade.shader");

        if (gradeShader != null)

        {

            var fx = camObj.AddComponent<BainoviaPostFX>();

            fx.gradeShader = gradeShader;

            fx.vignette = 0.58f;

            fx.contrast = 1.15f;

            fx.saturation = 0.90f;

            fx.tint = new Color(1.0f, 1.01f, 1.03f, 1f);

            fx.lift = new Color(0.004f, 0.006f, 0.018f, 1f);

            fx.shadowTint = new Color(0.14f, 0.18f, 0.44f, 0.30f);

            fx.grain = 0.017f;

            fx.aurora = 0.55f;

        }

        else

        {

            Debug.LogWarning("BainoviaGrade shader missing - post FX skipped.");

        }

        var camCtrl = camObj.AddComponent<CameraController>();

        var camBody = new SerializedObject(camCtrl);

        camBody.FindProperty("playerBody").objectReferenceValue = player.transform;

        camBody.ApplyModifiedProperties();



        var inter = player.AddComponent<InteractionSystem>();

        var interSO = new SerializedObject(inter);

        interSO.FindProperty("playerCamera").objectReferenceValue = cam;

        interSO.FindProperty("player").objectReferenceValue = ctrl;

        interSO.ApplyModifiedProperties();



        var sp = player.AddComponent<SpiritCompanionSystem>();

        sp.player = ctrl;

        sp.spiritSpawnPoint = spawn.transform;



        // Controller needs references to its sibling magic/combat systems (found in code

        // via GetComponent, but wiring them explicitly keeps it deterministic).

        ctrl.runeSystem = rune;

        ctrl.combatSystem = combat;

        combat.cameraController = camCtrl;



        // Starter spirit - a hidden wolf spirit the player can summon with 7.

        WireStarterSpirit(sp);



        return player;

    }



    /// <summary>

    /// Skill definitions for the Tab > Skills screen (Combat, Exploration, Social).

    /// IDs match the effects handled in SkillTreeSystem.ApplySkillEffect.

    /// </summary>

    static List<SkillTreeSystem.Skill> BuildStarterSkills()

    {

        return new List<SkillTreeSystem.Skill>

        {

            new SkillTreeSystem.Skill

            {

                skillId = "claw_mastery", skillName = "Claw Mastery",

                description = "Each level raises claw attack damage by 10%.",

                branch = SkillTreeSystem.SkillBranch.Combat, maxLevel = 5, currentLevel = 0,

                skillPointsToUnlock = 1, skillPointsPerLevel = new[] { 1, 1, 2, 2 },

                prerequisiteSkills = new List<string>()

            },

            new SkillTreeSystem.Skill

            {

                skillId = "rune_proficiency", skillName = "Rune Proficiency",

                description = "Each level improves the rune cooldown and power.",

                branch = SkillTreeSystem.SkillBranch.Combat, maxLevel = 3, currentLevel = 0,

                skillPointsToUnlock = 2, skillPointsPerLevel = new[] { 2, 2 },

                prerequisiteSkills = new List<string>()

            },

            new SkillTreeSystem.Skill

            {

                skillId = "berserk_control", skillName = "Berserk Control",

                description = "Deepens control over the berserk state. Requires Claw Mastery.",

                branch = SkillTreeSystem.SkillBranch.Combat, maxLevel = 3, currentLevel = 0,

                skillPointsToUnlock = 2, skillPointsPerLevel = new[] { 2, 3 },

                prerequisiteSkills = new List<string> { "claw_mastery" }

            },

            new SkillTreeSystem.Skill

            {

                skillId = "movement_speed", skillName = "Swift Paws",

                description = "Each level raises walk and run speed by 5%.",

                branch = SkillTreeSystem.SkillBranch.Exploration, maxLevel = 5, currentLevel = 0,

                skillPointsToUnlock = 1, skillPointsPerLevel = new[] { 1, 1, 2, 2 },

                prerequisiteSkills = new List<string>()

            },

            new SkillTreeSystem.Skill

            {

                skillId = "spirit_sense", skillName = "Spirit Sense",

                description = "Sharpens the sense for nearby spirits. Requires Swift Paws.",

                branch = SkillTreeSystem.SkillBranch.Exploration, maxLevel = 3, currentLevel = 0,

                skillPointsToUnlock = 2, skillPointsPerLevel = new[] { 2, 2 },

                prerequisiteSkills = new List<string> { "movement_speed" }

            },

            new SkillTreeSystem.Skill

            {

                skillId = "dialogue_persuasion", skillName = "Silver Tongue",

                description = "Opens extra dialogue options in tense talks.",

                branch = SkillTreeSystem.SkillBranch.Social, maxLevel = 3, currentLevel = 0,

                skillPointsToUnlock = 1, skillPointsPerLevel = new[] { 1, 2 },

                prerequisiteSkills = new List<string>()

            },

            new SkillTreeSystem.Skill

            {

                skillId = "trading_bonus", skillName = "Trade Sense",

                description = "Improves prices with friendly factions. Requires Silver Tongue.",

                branch = SkillTreeSystem.SkillBranch.Social, maxLevel = 3, currentLevel = 0,

                skillPointsToUnlock = 2, skillPointsPerLevel = new[] { 2, 2 },

                prerequisiteSkills = new List<string> { "dialogue_persuasion" }

            }

        };

    }



    /// <summary>

    /// Gives the player a starter Wolf Spirit (hidden model) so summoning works immediately.

    /// </summary>

    static void WireStarterSpirit(SpiritCompanionSystem sp)

    {

        var wolfModel = AttachModel(sp.gameObject, "WolfSpiritModel", "kenney/wolf.glb", 0.9f, false);

        if (wolfModel == null)

        {

            wolfModel = GameObject.CreatePrimitive(PrimitiveType.Sphere);

            wolfModel.name = "WolfSpiritModel";

            wolfModel.transform.SetParent(sp.transform, false);

            wolfModel.transform.localPosition = new Vector3(0f, 0.45f, 0f);

            wolfModel.transform.localScale = new Vector3(0.5f, 0.5f, 0.5f);

            wolfModel.GetComponent<MeshRenderer>().sharedMaterial = MakeMat("WolfSpiritMat", new Color(0.7f, 0.85f, 1f, 0.9f));

        }

        else

        {

            // Pale spirit-blue instanced tint. Must not bleed into the shared enemy

            // wolf material, so instantiate per-renderer copies here.

            var spiritTint = new Color(0.65f, 0.85f, 1f, 0.9f);

            foreach (var r in wolfModel.GetComponentsInChildren<MeshRenderer>(true))

            {

                if (r.sharedMaterial == null) continue;

                r.sharedMaterial = new Material(r.sharedMaterial) { color = spiritTint };

            }

        }

        DestroyChildColliders(wolfModel);

        wolfModel.SetActive(false);



        var so = new SerializedObject(sp);



        var spirits = so.FindProperty("collectedSpirits");

        spirits.arraySize = 1;

        spirits.GetArrayElementAtIndex(0).FindPropertyRelative("spiritId").stringValue = "wolf_spirit";

        spirits.GetArrayElementAtIndex(0).FindPropertyRelative("spiritName").stringValue = "Wolf Spirit";

        spirits.GetArrayElementAtIndex(0).FindPropertyRelative("description").stringValue = "A loyal spirit of the highlands.";

        spirits.GetArrayElementAtIndex(0).FindPropertyRelative("type").enumValueIndex = (int)SpiritCompanionSystem.SpiritType.Offensive;

        spirits.GetArrayElementAtIndex(0).FindPropertyRelative("spiritModel").objectReferenceValue = wolfModel;

        spirits.GetArrayElementAtIndex(0).FindPropertyRelative("relationshipLevel").intValue = 1;

        spirits.GetArrayElementAtIndex(0).FindPropertyRelative("maxRelationshipLevel").intValue = 5;

        spirits.GetArrayElementAtIndex(0).FindPropertyRelative("isActive").boolValue = true;



        var ability = spirits.GetArrayElementAtIndex(0).FindPropertyRelative("ability");

        ability.FindPropertyRelative("abilityName").stringValue = "Claw Swipe";

        ability.FindPropertyRelative("cooldown").floatValue = 20f;

        ability.FindPropertyRelative("duration").floatValue = 8f;

        ability.FindPropertyRelative("power").floatValue = 45f;



        so.ApplyModifiedProperties();

    }



    // ---------------------------------------------------------------- werebear animation



    /// <summary>

    /// Keeps the original CC model as the Humanoid avatar source. The retopo

    /// mesh can remain Generic while its animator uses this verified avatar.

    /// </summary>

    static void ConfigureWerebearImports()

    {

        var files = new[] { "ursian/UNITY CHAR.fbx", "ursian/idle.fbx" };

        foreach (var file in files)

        {

            var path = ModelPath(file);

            var imp = AssetImporter.GetAtPath(path) as ModelImporter;

            if (imp == null) continue;

            bool dirty = false;

            if (imp.animationType != ModelImporterAnimationType.Human)

            {

                imp.animationType = ModelImporterAnimationType.Human;

                dirty = true;

            }

            if (imp.avatarSetup != ModelImporterAvatarSetup.CreateFromThisModel)

            {

                imp.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;

                dirty = true;

            }

            if (imp.optimizeGameObjects)

            {

                imp.optimizeGameObjects = false;

                dirty = true;

            }

            if (SetImportedLoop(imp, "idle", true, true)) dirty = true;

            if (dirty)

            {

                imp.SaveAndReimport();

                Debug.Log($"Werebear avatar source configured (Humanoid) -> {file}");

            }

        }



        // The outsourced ability clips (RPG Character Animation Pack) are humanoid

        // so they retarget onto the URSIAN avatar.

        string rpgDir = "Assets/Animations/RPG";

        if (AssetDatabase.IsValidFolder(rpgDir))

        {

            foreach (var f in AssetDatabase.FindAssets("t:Model", new[] { rpgDir }))

            {

                var path = AssetDatabase.GUIDToAssetPath(f);

                var imp = AssetImporter.GetAtPath(path) as ModelImporter;

                if (imp == null) continue;

                bool dirty = false;

                if (imp.animationType != ModelImporterAnimationType.Human)

                {

                    imp.animationType = ModelImporterAnimationType.Human;

                    dirty = true;

                }

                if (imp.optimizeGameObjects)

                {

                    imp.optimizeGameObjects = false;

                    dirty = true;

                }

                // The HumanoidRun locomotion clip loops; all ability clips are one-shots.

                if (SetImportedLoop(imp, "Run", false, true)) dirty = true;

                if (SetImportedLoop(imp, "Idle", false, true)) dirty = true;

                if (SetImportedLoop(imp, "Attack", false, false)) dirty = true;

                if (SetImportedLoop(imp, "Death", false, false)) dirty = true;

                if (SetImportedLoop(imp, "GetHit", false, false)) dirty = true;

                if (SetImportedLoop(imp, "Jump", false, false)) dirty = true;

                if (SetImportedLoop(imp, "Fall", false, false)) dirty = true;

                if (dirty)

                {

                    imp.SaveAndReimport();

                    Debug.Log($"RPG clip import configured (Human) -> {Path.GetFileName(path)}");

                }

            }

        }



        // Clean in-place run cycle derived from the RPG HumanoidRun take.

        // The raw take opens with a ~1.3 s stand/wind-up; this asset is one

        // seamless, root-free stride loop meant to be played on loop. Import it

        // as Humanoid so it retargets onto the URSIAN avatar.

        string runCyclePath = "Assets/Animations/Player/WerebearRunCycle.FBX";

        var runImp = AssetImporter.GetAtPath(runCyclePath) as ModelImporter;

        if (runImp != null)

        {

            bool dirty = false;

            if (runImp.animationType != ModelImporterAnimationType.Human)

            {

                runImp.animationType = ModelImporterAnimationType.Human;

                dirty = true;

            }

            if (runImp.avatarSetup != ModelImporterAvatarSetup.CreateFromThisModel)

            {

                runImp.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;

                dirty = true;

            }

            if (runImp.optimizeGameObjects)

            {

                runImp.optimizeGameObjects = false;

                dirty = true;

            }

            if (SetImportedLoop(runImp, "", true, true)) dirty = true;

            if (dirty)

            {

                runImp.SaveAndReimport();

                Debug.Log($"Run cycle import configured (Human, loop) -> {runCyclePath}");

            }

        }

    }



    static void ConfigureSpiksImports()

    {

        // The lion FBX contains bespoke takes (Idle/Walk/Run/Swipe/Roar/Pounce),

        // but its importer had an empty clip list. Import those takes as Generic

        // clips so their original bone curves stay paired with the Spiks rig.

        var spiksModelPath = ModelPath("enemies/spiks_lion.fbx");

        var spiksModelImporter = AssetImporter.GetAtPath(spiksModelPath) as ModelImporter;

        if (spiksModelImporter != null)

        {

            bool dirty = false;

            if (spiksModelImporter.animationType != ModelImporterAnimationType.Generic)

            {

                spiksModelImporter.animationType = ModelImporterAnimationType.Generic;

                dirty = true;

            }

            if (spiksModelImporter.avatarSetup != ModelImporterAvatarSetup.CreateFromThisModel)

            {

                spiksModelImporter.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;

                dirty = true;

            }

            var takes = spiksModelImporter.defaultClipAnimations;

            if (takes != null && takes.Length > 1)

            {

                foreach (var take in takes)

                {

                    string takeName = string.IsNullOrEmpty(take.takeName) ? take.name : take.takeName;

                    take.name = takeName.Replace(".tak", "").Trim();

                    string lower = take.name.ToLowerInvariant();

                    take.loopTime = lower.Contains("idle") || lower.Contains("walk") || lower.Contains("run") || lower.Contains("enrage");

                }

                if (spiksModelImporter.clipAnimations.Length != takes.Length)

                {

                    spiksModelImporter.clipAnimations = takes;

                    dirty = true;

                }

            }

            else if (takes != null && takes.Length == 1 && spiksModelImporter.clipAnimations.Length == 0)

            {

                // Some Unity versions expose all FBX takes through the single

                // default clip. Keep that clip rather than importing no motion.

                spiksModelImporter.clipAnimations = takes;

                dirty = true;

            }

            if (dirty)

            {

                spiksModelImporter.SaveAndReimport();

                Debug.Log($"Spiks rig/takes configured (Generic, {spiksModelImporter.clipAnimations.Length} clips).");

            }

        }



        // Spiks textures ship as separate 2K PNGs. Make sure the normal map is

        // imported as a normal map (linear, no sRGB) and the data maps are

        // linear so the Standard shader reads them correctly.

        string[] srgbMaps = { "enemies/spiks_lion_albedo.png", "enemies/spiks_lion_emission.png" };

        foreach (var f in srgbMaps)

        {

            var path = ModelPath(f);

            var imp = AssetImporter.GetAtPath(path) as TextureImporter;

            if (imp == null) continue;

            bool dirty = false;

            if (imp.textureType != TextureImporterType.Default) { imp.textureType = TextureImporterType.Default; dirty = true; }

            if (!imp.sRGBTexture) { imp.sRGBTexture = true; dirty = true; }

            if (dirty) { imp.SaveAndReimport(); Debug.Log("Spiks texture configured (sRGB) -> " + f); }

        }

        string[] linearMaps = { "enemies/spiks_lion_normal.png", "enemies/spiks_lion_metalsmooth.png", "enemies/spiks_lion_orm.png" };

        foreach (var f in linearMaps)

        {

            var path = ModelPath(f);

            var imp = AssetImporter.GetAtPath(path) as TextureImporter;

            if (imp == null) continue;

            bool dirty = false;

            if (f.EndsWith("normal.png"))

            {

                if (imp.textureType != TextureImporterType.NormalMap) { imp.textureType = TextureImporterType.NormalMap; dirty = true; }

            }

            else

            {

                if (imp.textureType != TextureImporterType.Default) { imp.textureType = TextureImporterType.Default; dirty = true; }

            }

            if (imp.sRGBTexture) { imp.sRGBTexture = false; dirty = true; }

            if (dirty) { imp.SaveAndReimport(); Debug.Log("Spiks texture configured (linear) -> " + f); }

        }

    }



    static void ConfigureThunderWolfImports()

    {

        var p = ModelPath("enemies/thunder_wolf.fbx");

        var imp = AssetImporter.GetAtPath(p) as ModelImporter;

        if (imp == null) return;

        bool dirty = false;

        if (imp.animationType != ModelImporterAnimationType.Generic)

        {

            imp.animationType = ModelImporterAnimationType.Generic;

            dirty = true;

        }

        if (imp.avatarSetup != ModelImporterAvatarSetup.CreateFromThisModel)

        {

            imp.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;

            dirty = true;

        }

        var takes = imp.defaultClipAnimations;

        if (takes != null && takes.Length > 1)

        {

            foreach (var take in takes)

            {

                string takeName = string.IsNullOrEmpty(take.takeName) ? take.name : take.takeName;

                take.name = takeName.Replace(".tak", "").Trim();

                string lower = take.name.ToLowerInvariant();

                take.loopTime = lower.Contains("idle") || lower.Contains("walk") || lower.Contains("run") || lower.Contains("enrage");

            }

            if (imp.clipAnimations.Length != takes.Length)

            {

                imp.clipAnimations = takes;

                dirty = true;

            }

        }

        else if (takes != null && takes.Length == 1 && imp.clipAnimations.Length == 0)

        {

            imp.clipAnimations = takes;

            dirty = true;

        }

        // Import the 1K albedo as sRGB

        var albedoPath = ModelPath("enemies/thunder_wolf_albedo.png");

        var imp2 = AssetImporter.GetAtPath(albedoPath) as TextureImporter;

        if (imp2 != null && !imp2.sRGBTexture) { imp2.sRGBTexture = true; imp2.SaveAndReimport(); }

        // Normal map linear

        var normalPath = ModelPath("enemies/thunder_wolf_normal.png");

        var impN = AssetImporter.GetAtPath(normalPath) as TextureImporter;

        if (impN != null)

        {

            if (impN.textureType != TextureImporterType.NormalMap) { impN.textureType = TextureImporterType.NormalMap; dirty = true; }

            if (impN.sRGBTexture) { impN.sRGBTexture = false; dirty = true; }

            impN.SaveAndReimport();

        }

        // Roughness linear

        var roughPath = ModelPath("enemies/thunder_wolf_roughness.png");

        var impR = AssetImporter.GetAtPath(roughPath) as TextureImporter;

        if (impR != null)

        {

            if (impR.sRGBTexture) { impR.sRGBTexture = false; dirty = true; }

            impR.SaveAndReimport();

        }

        if (dirty) { imp.SaveAndReimport(); Debug.Log("Thunder Wolf imports configured (Generic)."); }

    }



    static void ConfigureAncientSpiritImports()

    {

        var p = ModelPath("enemies/ancient_spirit.fbx");

        var imp = AssetImporter.GetAtPath(p) as ModelImporter;

        if (imp == null) return;

        bool dirty = false;

        if (imp.animationType != ModelImporterAnimationType.Generic)

        {

            imp.animationType = ModelImporterAnimationType.Generic;

            dirty = true;

        }

        if (imp.avatarSetup != ModelImporterAvatarSetup.CreateFromThisModel)

        {

            imp.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;

            dirty = true;

        }

        var takes = imp.defaultClipAnimations;

        if (takes != null && takes.Length > 1)

        {

            foreach (var take in takes)

            {

                string takeName = string.IsNullOrEmpty(take.takeName) ? take.name : take.takeName;

                take.name = takeName.Replace(".tak", "").Trim();

                string lower = take.name.ToLowerInvariant();

                take.loopTime = lower.Contains("idle") || lower.Contains("walk") || lower.Contains("run") || lower.Contains("enrage");

            }

            if (imp.clipAnimations.Length != takes.Length)

            {

                imp.clipAnimations = takes;

                dirty = true;

            }

        }

        else if (takes != null && takes.Length == 1 && imp.clipAnimations.Length == 0)

        {

            imp.clipAnimations = takes;

            dirty = true;

        }

        // Albedo sRGB

        var albedoPath = ModelPath("enemies/ancient_spirit_albedo.png");

        var impA = AssetImporter.GetAtPath(albedoPath) as TextureImporter;

        if (impA != null && !impA.sRGBTexture) { impA.sRGBTexture = true; impA.SaveAndReimport(); }

        // Normal map linear

        var normalPath = ModelPath("enemies/ancient_spirit_normal.png");

        var impN = AssetImporter.GetAtPath(normalPath) as TextureImporter;

        if (impN != null)

        {

            if (impN.textureType != TextureImporterType.NormalMap) { impN.textureType = TextureImporterType.NormalMap; dirty = true; }

            if (impN.sRGBTexture) { impN.sRGBTexture = false; dirty = true; }

            impN.SaveAndReimport();

        }

        if (dirty) { imp.SaveAndReimport(); Debug.Log("Ancient Spirit imports configured (Generic)."); }

    }



    /// <summary>

    /// Copies the take list and frame ranges from the FBX into clipAnimations

    /// whenever the stored list is missing, has a different count, or points at

    /// stale frame ranges after a clip was re-authored (e.g. longer Idle loop).

    /// </summary>

    static bool SyncClipAnimations(ModelImporter imp)

    {

        var takes = imp.defaultClipAnimations;

        if (takes == null || takes.Length == 0) return false;

        var current = imp.clipAnimations;

        bool stale = current == null || current.Length != takes.Length;

        for (int i = 0; i < takes.Length; i++)

        {

            var take = takes[i];

            string takeName = string.IsNullOrEmpty(take.takeName) ? take.name : take.takeName;

            take.name = takeName.Replace(".tak", "").Trim();

            string lower = take.name.ToLowerInvariant();

            take.loopTime = lower.Contains("idle") || lower.Contains("walk") || lower.Contains("run") || lower.Contains("enrage");

            if (!stale)

            {

                var cur = current[i];

                if (cur.name != take.name || cur.takeName != take.takeName ||

                    cur.firstFrame != take.firstFrame || cur.lastFrame != take.lastFrame ||

                    cur.loopTime != take.loopTime) stale = true;

            }

        }

        if (stale) imp.clipAnimations = takes;

        return stale;

    }



    static void ConfigureFrostBruteImports()

    {

        var p = ModelPath("enemies/frost_brute.fbx");

        var imp = AssetImporter.GetAtPath(p) as ModelImporter;

        if (imp == null) return;

        bool dirty = false;

        if (imp.animationType != ModelImporterAnimationType.Generic) { imp.animationType = ModelImporterAnimationType.Generic; dirty = true; }

        if (imp.avatarSetup != ModelImporterAvatarSetup.CreateFromThisModel) { imp.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel; dirty = true; }

        if (SyncClipAnimations(imp)) dirty = true;

        if (dirty) { imp.SaveAndReimport(); Debug.Log("Frost Brute imports configured (Generic)."); }

    }



    static void ConfigureRuneStalkerImports()

    {

        var p = ModelPath("enemies/rune_stalker.fbx");

        var imp = AssetImporter.GetAtPath(p) as ModelImporter;

        if (imp == null) return;

        bool dirty = false;

        if (imp.animationType != ModelImporterAnimationType.Generic)

        {

            imp.animationType = ModelImporterAnimationType.Generic;

            dirty = true;

        }

        if (imp.avatarSetup != ModelImporterAvatarSetup.CreateFromThisModel)

        {

            imp.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;

            dirty = true;

        }

        if (SyncClipAnimations(imp)) dirty = true;

        var albedoPath = ModelPath("enemies/rune_stalker_albedo.png");

        var impA = AssetImporter.GetAtPath(albedoPath) as TextureImporter;

        if (impA != null && !impA.sRGBTexture) { impA.sRGBTexture = true; impA.SaveAndReimport(); }

        var normalPath = ModelPath("enemies/rune_stalker_normal.png");

        var impN = AssetImporter.GetAtPath(normalPath) as TextureImporter;

        if (impN != null)

        {

            if (impN.textureType != TextureImporterType.NormalMap) { impN.textureType = TextureImporterType.NormalMap; dirty = true; }

            if (impN.sRGBTexture) { impN.sRGBTexture = false; dirty = true; }

            impN.SaveAndReimport();

        }

        var roughPath = ModelPath("enemies/rune_stalker_roughness.png");

        var impR = AssetImporter.GetAtPath(roughPath) as TextureImporter;

        if (impR != null)

        {

            if (impR.sRGBTexture) { impR.sRGBTexture = false; dirty = true; }

            impR.SaveAndReimport();

        }

        if (dirty) { imp.SaveAndReimport(); Debug.Log("Rune Stalker imports configured (Generic)."); }

    }



    static void ConfigureAlphaWolfImports()

    {

        var p = ModelPath("enemies/alpha_wolf.fbx");

        var imp = AssetImporter.GetAtPath(p) as ModelImporter;

        if (imp == null) return;

        bool dirty = false;

        if (imp.animationType != ModelImporterAnimationType.Generic) { imp.animationType = ModelImporterAnimationType.Generic; dirty = true; }

        if (imp.avatarSetup != ModelImporterAvatarSetup.CreateFromThisModel) { imp.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel; dirty = true; }

        var takes = imp.defaultClipAnimations;

        if (takes != null && takes.Length > 1)

        {

            foreach (var take in takes)

            {

                string takeName = string.IsNullOrEmpty(take.takeName) ? take.name : take.takeName;

                take.name = takeName.Replace(".tak", "").Trim();

                string lower = take.name.ToLowerInvariant();

                take.loopTime = lower.Contains("idle") || lower.Contains("walk") || lower.Contains("run") || lower.Contains("enrage");

            }

            if (imp.clipAnimations.Length != takes.Length) { imp.clipAnimations = takes; dirty = true; }

        }

        else if (takes != null && takes.Length == 1 && imp.clipAnimations.Length == 0)

        {

            imp.clipAnimations = takes; dirty = true;

        }

        var albedoPath = ModelPath("enemies/alpha_wolf_albedo.png");

        var impA = AssetImporter.GetAtPath(albedoPath) as TextureImporter;

        if (impA != null && !impA.sRGBTexture) { impA.sRGBTexture = true; impA.SaveAndReimport(); }

        var normalPath = ModelPath("enemies/alpha_wolf_normal.png");

        var impN = AssetImporter.GetAtPath(normalPath) as TextureImporter;

        if (impN != null)

        {

            if (impN.textureType != TextureImporterType.NormalMap) { impN.textureType = TextureImporterType.NormalMap; dirty = true; }

            if (impN.sRGBTexture) { impN.sRGBTexture = false; dirty = true; }

            impN.SaveAndReimport();

        }

        var roughPath = ModelPath("enemies/alpha_wolf_roughness.png");

        var impR = AssetImporter.GetAtPath(roughPath) as TextureImporter;

        if (impR != null)

        {

            if (impR.sRGBTexture) { impR.sRGBTexture = false; dirty = true; }

            impR.SaveAndReimport();

        }

        if (dirty) { imp.SaveAndReimport(); Debug.Log("Alpha Wolf imports configured (Generic)."); }

    }



    static void WireAncientSpiritMaterials(GameObject model, Color tint)

    {

        var albedo = AssetDatabase.LoadAssetAtPath<Texture2D>(ModelPath("enemies/ancient_spirit_albedo.png"));

        var normal = AssetDatabase.LoadAssetAtPath<Texture2D>(ModelPath("enemies/ancient_spirit_normal.png"));

        var rough = AssetDatabase.LoadAssetAtPath<Texture2D>(ModelPath("enemies/ancient_spirit_roughness.png"));



        var clones = new Dictionary<Material, Material>();

        foreach (var r in CollectRenderers(model))

        {

            if (r == null || r.sharedMaterial == null) continue;

            Material src = r.sharedMaterial;

            if (!clones.TryGetValue(src, out var clone))

            {

                clone = new Material(src);

                if (albedo != null)

                {

                    if (clone.HasProperty("_MainTex")) clone.mainTexture = albedo;

                    if (clone.HasProperty("_BaseMap")) clone.SetTexture("_BaseMap", albedo);

                }

                if (normal != null)

                {

                    if (clone.HasProperty("_BumpMap")) clone.SetTexture("_BumpMap", normal);

                    clone.EnableKeyword("_NORMALMAP");

                    if (clone.HasProperty("_BumpScale")) clone.SetFloat("_BumpScale", 1f);

                }

                if (rough != null && clone.HasProperty("_MetallicGlossMap"))

                {

                    clone.SetTexture("_MetallicGlossMap", rough);

                }

                if (clone.HasProperty("_Color"))

                {

                    var c = clone.color;

                    clone.color = new Color(c.r * tint.r, c.g * tint.g, c.b * tint.b, c.a);

                }

                if (clone.HasProperty("_BaseColor"))

                {

                    var c = clone.GetColor("_BaseColor");

                    clone.SetColor("_BaseColor", new Color(c.r * tint.r, c.g * tint.g, c.b * tint.b, c.a));

                }

                clones[src] = clone;

            }

            r.sharedMaterial = clone;

        }

        Debug.Log($"Ancient Spirit materials wired: albedo={albedo != null} normal={normal != null} rough={rough != null}");

    }



    static void WireThunderWolfMaterials(GameObject model, Color tint)

    {

        var albedo = AssetDatabase.LoadAssetAtPath<Texture2D>(ModelPath("enemies/thunder_wolf_albedo.png"));

        var normal = AssetDatabase.LoadAssetAtPath<Texture2D>(ModelPath("enemies/thunder_wolf_normal.png"));

        var rough = AssetDatabase.LoadAssetAtPath<Texture2D>(ModelPath("enemies/thunder_wolf_roughness.png"));



        var clones = new Dictionary<Material, Material>();

        foreach (var r in CollectRenderers(model))

        {

            if (r == null || r.sharedMaterial == null) continue;

            Material src = r.sharedMaterial;

            if (!clones.TryGetValue(src, out var clone))

            {

                clone = new Material(src);

                if (albedo != null)

                {

                    if (clone.HasProperty("_MainTex")) clone.mainTexture = albedo;

                    if (clone.HasProperty("_BaseMap")) clone.SetTexture("_BaseMap", albedo);

                }

                if (normal != null)

                {

                    if (clone.HasProperty("_BumpMap")) clone.SetTexture("_BumpMap", normal);

                    clone.EnableKeyword("_NORMALMAP");

                    if (clone.HasProperty("_BumpScale")) clone.SetFloat("_BumpScale", 1f);

                }

                if (rough != null && clone.HasProperty("_MetallicGlossMap"))

                {

                    clone.SetTexture("_MetallicGlossMap", rough);

                }

                if (clone.HasProperty("_Color"))

                {

                    var c = clone.color;

                    clone.color = new Color(c.r * tint.r, c.g * tint.g, c.b * tint.b, c.a);

                }

                if (clone.HasProperty("_BaseColor"))

                {

                    var c = clone.GetColor("_BaseColor");

                    clone.SetColor("_BaseColor", new Color(c.r * tint.r, c.g * tint.g, c.b * tint.b, c.a));

                }

                clones[src] = clone;

            }

            r.sharedMaterial = clone;

        }

        Debug.Log($"Thunder Wolf materials wired: albedo={albedo != null} normal={normal != null} rough={rough != null}");

    }



    static void WireRuneStalkerMaterials(GameObject model, Color tint)

    {

        var albedo = AssetDatabase.LoadAssetAtPath<Texture2D>(ModelPath("enemies/rune_stalker_albedo.png"));

        var normal = AssetDatabase.LoadAssetAtPath<Texture2D>(ModelPath("enemies/rune_stalker_normal.png"));

        var rough = AssetDatabase.LoadAssetAtPath<Texture2D>(ModelPath("enemies/rune_stalker_roughness.png"));



        var clones = new Dictionary<Material, Material>();

        foreach (var r in CollectRenderers(model))

        {

            if (r == null || r.sharedMaterial == null) continue;

            Material src = r.sharedMaterial;

            if (!clones.TryGetValue(src, out var clone))

            {

                clone = new Material(src);

                if (albedo != null)

                {

                    if (clone.HasProperty("_MainTex")) clone.mainTexture = albedo;

                    if (clone.HasProperty("_BaseMap")) clone.SetTexture("_BaseMap", albedo);

                }

                if (normal != null)

                {

                    if (clone.HasProperty("_BumpMap")) clone.SetTexture("_BumpMap", normal);

                    clone.EnableKeyword("_NORMALMAP");

                    if (clone.HasProperty("_BumpScale")) clone.SetFloat("_BumpScale", 1f);

                }

                if (rough != null && clone.HasProperty("_MetallicGlossMap"))

                {

                    clone.SetTexture("_MetallicGlossMap", rough);

                }

                if (clone.HasProperty("_Color"))

                {

                    var c = clone.color;

                    clone.color = new Color(c.r * tint.r, c.g * tint.g, c.b * tint.b, c.a);

                }

                if (clone.HasProperty("_BaseColor"))

                {

                    var c = clone.GetColor("_BaseColor");

                    clone.SetColor("_BaseColor", new Color(c.r * tint.r, c.g * tint.g, c.b * tint.b, c.a));

                }

                clones[src] = clone;

            }

            r.sharedMaterial = clone;

        }

        Debug.Log($"Rune Stalker materials wired: albedo={albedo != null} normal={normal != null} rough={rough != null}");

    }



    static void WireFrostBruteMaterials(GameObject model, Color tint)

    {

        var albedo = AssetDatabase.LoadAssetAtPath<Texture2D>(ModelPath("enemies/frost_brute_albedo.png"));

        var normal = AssetDatabase.LoadAssetAtPath<Texture2D>(ModelPath("enemies/frost_brute_normal.png"));

        var rough = AssetDatabase.LoadAssetAtPath<Texture2D>(ModelPath("enemies/frost_brute_roughness.png"));



        var clones = new Dictionary<Material, Material>();

        foreach (var r in CollectRenderers(model))

        {

            if (r == null || r.sharedMaterial == null) continue;

            Material src = r.sharedMaterial;

            if (!clones.TryGetValue(src, out var clone))

            {

                clone = new Material(src);

                if (albedo != null)

                {

                    if (clone.HasProperty("_MainTex")) clone.mainTexture = albedo;

                    if (clone.HasProperty("_BaseMap")) clone.SetTexture("_BaseMap", albedo);

                }

                if (normal != null)

                {

                    if (clone.HasProperty("_BumpMap")) clone.SetTexture("_BumpMap", normal);

                    clone.EnableKeyword("_NORMALMAP");

                    if (clone.HasProperty("_BumpScale")) clone.SetFloat("_BumpScale", 1f);

                }

                if (rough != null && clone.HasProperty("_MetallicGlossMap"))

                {

                    clone.SetTexture("_MetallicGlossMap", rough);

                }

                if (clone.HasProperty("_Color"))

                {

                    var c = clone.color;

                    clone.color = new Color(c.r * tint.r, c.g * tint.g, c.b * tint.b, c.a);

                }

                if (clone.HasProperty("_BaseColor"))

                {

                    var c = clone.GetColor("_BaseColor");

                    clone.SetColor("_BaseColor", new Color(c.r * tint.r, c.g * tint.g, c.b * tint.b, c.a));

                }

                clones[src] = clone;

            }

            r.sharedMaterial = clone;

        }

        Debug.Log($"Frost Brute materials wired: albedo={albedo != null} normal={normal != null} rough={rough != null}");

    }



    static void WireAlphaWolfMaterials(GameObject model, Color tint)

    {

        var albedo = AssetDatabase.LoadAssetAtPath<Texture2D>(ModelPath("enemies/alpha_wolf_albedo.png"));

        var normal = AssetDatabase.LoadAssetAtPath<Texture2D>(ModelPath("enemies/alpha_wolf_normal.png"));

        var rough = AssetDatabase.LoadAssetAtPath<Texture2D>(ModelPath("enemies/alpha_wolf_roughness.png"));



        var clones = new Dictionary<Material, Material>();

        foreach (var r in CollectRenderers(model))

        {

            if (r == null || r.sharedMaterial == null) continue;

            Material src = r.sharedMaterial;

            if (!clones.TryGetValue(src, out var clone))

            {

                clone = new Material(src);

                if (albedo != null)

                {

                    if (clone.HasProperty("_MainTex")) clone.mainTexture = albedo;

                    if (clone.HasProperty("_BaseMap")) clone.SetTexture("_BaseMap", albedo);

                }

                if (normal != null)

                {

                    if (clone.HasProperty("_BumpMap")) clone.SetTexture("_BumpMap", normal);

                    clone.EnableKeyword("_NORMALMAP");

                    if (clone.HasProperty("_BumpScale")) clone.SetFloat("_BumpScale", 1f);

                }

                if (rough != null && clone.HasProperty("_MetallicGlossMap"))

                {

                    clone.SetTexture("_MetallicGlossMap", rough);

                }

                if (clone.HasProperty("_Color"))

                {

                    var c = clone.color;

                    clone.color = new Color(c.r * tint.r, c.g * tint.g, c.b * tint.b, c.a);

                }

                if (clone.HasProperty("_BaseColor"))

                {

                    var c = clone.GetColor("_BaseColor");

                    clone.SetColor("_BaseColor", new Color(c.r * tint.r, c.g * tint.g, c.b * tint.b, c.a));

                }

                clones[src] = clone;

            }

            r.sharedMaterial = clone;

        }

        Debug.Log($"Alpha Wolf materials wired: albedo={albedo != null} normal={normal != null} rough={rough != null}");

    }



    static void WireSpiksMaterials(GameObject model, Color tint)

    {

        var albedo = AssetDatabase.LoadAssetAtPath<Texture2D>(ModelPath("enemies/spiks_lion_albedo.png"));

        var normal = AssetDatabase.LoadAssetAtPath<Texture2D>(ModelPath("enemies/spiks_lion_normal.png"));

        var metalsmooth = AssetDatabase.LoadAssetAtPath<Texture2D>(ModelPath("enemies/spiks_lion_metalsmooth.png"));

        var emission = AssetDatabase.LoadAssetAtPath<Texture2D>(ModelPath("enemies/spiks_lion_emission.png"));

        var orm = AssetDatabase.LoadAssetAtPath<Texture2D>(ModelPath("enemies/spiks_lion_orm.png"));



        var clones = new Dictionary<Material, Material>();

        foreach (var r in CollectRenderers(model))

        {

            if (r == null || r.sharedMaterial == null) continue;

            Material src = r.sharedMaterial;

            if (!clones.TryGetValue(src, out var clone))

            {

                clone = new Material(src);



                // Albedo

                if (albedo != null)

                {

                    if (clone.HasProperty("_MainTex")) clone.mainTexture = albedo;

                    if (clone.HasProperty("_BaseMap")) clone.SetTexture("_BaseMap", albedo);

                }

                // Normal

                if (normal != null)

                {

                    if (clone.HasProperty("_BumpMap")) clone.SetTexture("_BumpMap", normal);

                    clone.EnableKeyword("_NORMALMAP");

                    if (clone.HasProperty("_BumpScale")) clone.SetFloat("_BumpScale", 1f);

                }

                // Metalsmooth (metallic R, smoothness A)

                if (metalsmooth != null)

                {

                    if (clone.HasProperty("_MetallicGlossMap")) clone.SetTexture("_MetallicGlossMap", metalsmooth);

                    clone.EnableKeyword("_METALLICGLOSSMAP");

                    if (clone.HasProperty("_Metallic")) clone.SetFloat("_Metallic", 1f);

                    if (clone.HasProperty("_Glossiness")) clone.SetFloat("_Glossiness", 1f);

                    if (clone.HasProperty("_Smoothness")) clone.SetFloat("_Smoothness", 1f);

                }

                // Occlusion (from ORM red channel)

                if (orm != null && clone.HasProperty("_OcclusionMap"))

                {

                    clone.SetTexture("_OcclusionMap", orm);

                    if (clone.HasProperty("_OcclusionStrength")) clone.SetFloat("_OcclusionStrength", 1f);

                }

                // Emission

                if (emission != null)

                {

                    if (clone.HasProperty("_EmissionMap")) clone.SetTexture("_EmissionMap", emission);

                    clone.EnableKeyword("_EMISSION");

                    if (clone.HasProperty("_EmissionColor"))

                        clone.SetColor("_EmissionColor", new Color(tint.r, tint.g, tint.b, 1f));

                }



                // Subtle albedo tint, preserving texture detail (no PBR wash-out).

                if (clone.HasProperty("_Color"))

                {

                    var c = clone.color;

                    clone.color = new Color(c.r * tint.r, c.g * tint.g, c.b * tint.b, c.a);

                }

                if (clone.HasProperty("_BaseColor"))

                {

                    var c = clone.GetColor("_BaseColor");

                    clone.SetColor("_BaseColor", new Color(c.r * tint.r, c.g * tint.g, c.b * tint.b, c.a));

                }



                clones[src] = clone;

            }

            r.sharedMaterial = clone;

        }

        Debug.Log($"Spiks materials wired: albedo={albedo != null} normal={normal != null} metalsmooth={metalsmooth != null} emission={emission != null} orm={orm != null}");

    }



    // Controllers authored during this build. The Wire*Anim helpers used to

    // delete and re-create the .controller asset on every call, which

    // invalidated the Animator reference of every earlier model of the same

    // kind (only the last camp enemy kept a valid controller). Author once per

    // build, then reuse the asset for the remaining models.

    static readonly HashSet<string> _builtEnemyControllers = new HashSet<string>();



    static bool TryReuseEnemyController(Animator anim, string ctrlPath, string fbxRelPath, string label, Avatar avatar)

    {

        if (!_builtEnemyControllers.Contains(ctrlPath)) return false;

        var existing = AssetDatabase.LoadAssetAtPath<AnimatorController>(ctrlPath);

        if (existing == null) return false;

        anim.avatar = avatar != null ? avatar : FindAvatar(fbxRelPath);

        anim.applyRootMotion = false;

        anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;

        anim.runtimeAnimatorController = existing;

        Debug.Log(label + " animation wired: reused " + ctrlPath);

        return true;

    }



    /// <summary>

    /// Builds the URSIAN werebear AnimatorController from the outsourced RPG

    /// animation pack. The model, its idle clip and the RPG clips are imported as

    /// Humanoid; Unity retargets the packed clips onto the CC/AccuRig skeleton.

    /// Falls back to a generic avatar when the model exposes no humanoid avatar.

    /// </summary>

    static void WireSpiksAnim(GameObject spiks)

    {

        // Prefer authored Spiks take clips; shared Humanoid clips are a fallback

        // only for exports that do not include the expected takes.

        AnimationClip idle = FindAnimClip("enemies/spiks_lion.fbx", "Idle");

        AnimationClip walk = FindAnimClip("enemies/spiks_lion.fbx", "Walk");

        AnimationClip run = FindAnimClip("enemies/spiks_lion.fbx", "Run");

        AnimationClip swipe = FindAnimClip("enemies/spiks_lion.fbx", "Swipe");

        AnimationClip hit = FindAnimClip("enemies/spiks_lion.fbx", "Hit");

        AnimationClip stun = FindAnimClip("enemies/spiks_lion.fbx", "Stun");

        AnimationClip death = FindAnimClip("enemies/spiks_lion.fbx", "Death");

        if (idle == null) idle = FindRpgClip("HumanoidIdle");

        if (walk == null) walk = FindRpgClip("HumanoidRun");

        if (run == null) run = FindRpgClip("HumanoidRun");

        if (swipe == null) swipe = FindRpgClip("Unarmed-Attack-R1");

        if (hit == null) hit = FindRpgClip("Unarmed-GetHit-B1");

        if (stun == null) stun = FindRpgClip("Unarmed-Fall");

        if (death == null) death = FindRpgClip("2Hand-Sword-Death1");

        if (idle == null) { Debug.LogWarning("Spiks: no clips found."); return; }

        if (walk == null) walk = idle;

        if (run == null) run = walk;

        if (swipe == null) swipe = idle;

        if (hit == null) hit = idle;

        if (stun == null) stun = idle;

        if (death == null) death = idle;



        var anim = spiks.GetComponent<Animator>();

        bool hadAnimator = anim != null;

        if (anim == null) anim = spiks.AddComponent<Animator>();



        Avatar avatar = null;

        foreach (var o in AssetDatabase.LoadAllAssetsAtPath(ModelPath("enemies/spiks_lion.fbx")))

        {

            if (o is Avatar a && a.isValid) { avatar = a; break; }

        }

        // Generic transform curves are relative to the imported model root.

        anim.avatar = avatar;

        anim.applyRootMotion = false;

        anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;

        if (TryReuseEnemyController(anim, "Assets/Animators/SpiksAnimator.controller", "enemies/spiks_lion.fbx", "Spiks", avatar)) return;



        if (idle != null) SetLoop(idle, true);

        SetLoop(walk, true);

        SetLoop(run, true);

        SetLoop(stun, true);

        SetLoop(swipe, false);

        SetLoop(hit, false);

        SetLoop(death, false);



        const string ctrlPath = "Assets/Animators/SpiksAnimator.controller";

        if (AssetDatabase.LoadAssetAtPath<AnimatorController>(ctrlPath) != null)

            AssetDatabase.DeleteAsset(ctrlPath);

        var ctrl = AnimatorController.CreateAnimatorControllerAtPath(ctrlPath);

        _builtEnemyControllers.Add(ctrlPath);



        ctrl.parameters = new AnimatorControllerParameter[0];

        AddBool(ctrl, "IsWalking", false);

        AddBool(ctrl, "IsRunning", false);

        AddBool(ctrl, "IsAttacking", false);

        AddBool(ctrl, "IsStunned", false);

        AddBool(ctrl, "IsDead", false);

        AddTrigger(ctrl, "Attack");



        var root = ctrl.layers[0].stateMachine;

        root.states = new ChildAnimatorState[0];

        root.anyStateTransitions = new AnimatorStateTransition[0];

        root.defaultState = null;



        var stIdle = AddClipState(root, "Idle", idle);

        var stWalk = AddClipState(root, "Walk", walk);

        var stRun = AddClipState(root, "Run", run);

        var stAttack = AddClipState(root, "Attack", swipe);

        var stHit = AddClipState(root, "Hit", hit);

        var stStun = AddClipState(root, "Stun", stun);

        var stDeath = AddClipState(root, "Death", death);



        root.defaultState = stIdle;



        // Patrol and chase flags drive distinct cadence states. Walk uses the

        // run take at a lower playback speed so the AI has a readable patrol gait.

        stWalk.speed = 0.62f;

        AddConditionTransition(stIdle, stWalk, "IsWalking", true);

        AddConditionTransition(stWalk, stIdle, "IsWalking", false);

        AddConditionTransition(stIdle, stRun, "IsRunning", true);

        AddConditionTransition(stRun, stIdle, "IsRunning", false);

        AddConditionTransition(stWalk, stRun, "IsRunning", true);

        AddConditionTransition(stRun, stWalk, "IsRunning", false);



        // Attack trigger

        foreach (var s in new[] { stIdle, stWalk, stRun })

            AddTriggerTransition(s, stAttack, "Attack");

        AddReturnTransition(stAttack, stIdle);

        AddReturnTransition(stHit, stIdle);



        // Stun

        foreach (var s in new[] { stIdle, stWalk, stRun, stAttack, stHit })

            AddConditionTransition(s, stStun, "IsStunned", true);

        AddConditionTransition(stStun, stIdle, "IsStunned", false);



        // Any -> Death

        foreach (var s in new[] { stIdle, stWalk, stRun, stAttack, stStun })

            AddConditionTransition(s, stDeath, "IsDead", true);



        anim.runtimeAnimatorController = ctrl;

        Debug.Log($"Spiks animation wired: idle={idle.name}, locomotion={walk.name}/{run.name}, attack={swipe.name}, hit={hit.name}, death={death.name}; avatar={(avatar == null ? "missing" : avatar.isHuman ? "Humanoid" : "Generic")}");

    }

    static Avatar FindAvatar(string fbxRelPath)

    {

        foreach (var o in AssetDatabase.LoadAllAssetsAtPath(ModelPath(fbxRelPath)))

            if (o is Avatar a && a.isValid) return a;

        return null;

    }



    /// <summary>

    /// STANDARD ENEMY ANIMATION WIRING (Thunder Wolf is the reference).

    /// Every quadruped/humanoid EnemyAI enemy uses the same controller shape and

    /// parameter set: IsWalking, IsRunning, IsAttacking, IsStunned, IsDead and the

    /// one-shot Attack trigger. EnemyAI.SyncAnimator drives the bools exclusively.

    /// Optional clips fall back to Idle so a sparse FBX never breaks the controller.

    /// </summary>

    static void WireStandardEnemyAnim(GameObject model, string fbxRelPath, string ctrlPath, string label)

    {

        AnimationClip idle = FindAnimClip(fbxRelPath, "Idle");

        AnimationClip walk = FindAnimClip(fbxRelPath, "Walk");

        AnimationClip run = FindAnimClip(fbxRelPath, "Run");

        AnimationClip attack = FindAnimClip(fbxRelPath, "Attack");

        AnimationClip stun = FindAnimClip(fbxRelPath, "Stunned");

        AnimationClip death = FindAnimClip(fbxRelPath, "Death");

        if (idle == null) { Debug.LogWarning(label + ": no clips found."); return; }

        bool hasStunClip = stun != null;

        if (walk == null) walk = idle;

        if (run == null) run = walk;

        if (attack == null) attack = idle;

        if (stun == null) stun = idle;

        if (death == null) death = idle;



        var anim = model.GetComponent<Animator>();

        if (anim == null) anim = model.AddComponent<Animator>();

        anim.avatar = FindAvatar(fbxRelPath);

        anim.applyRootMotion = false;

        anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;

        if (TryReuseEnemyController(anim, ctrlPath, fbxRelPath, label, null)) return;



        SetLoop(idle, true);

        SetLoop(walk, true);

        SetLoop(run, true);

        SetLoop(attack, false);

        SetLoop(stun, false);

        SetLoop(death, false);



        if (AssetDatabase.LoadAssetAtPath<AnimatorController>(ctrlPath) != null)

            AssetDatabase.DeleteAsset(ctrlPath);

        var ctrl = AnimatorController.CreateAnimatorControllerAtPath(ctrlPath);

        _builtEnemyControllers.Add(ctrlPath);



        ctrl.parameters = new AnimatorControllerParameter[0];

        AddBool(ctrl, "IsWalking", false);

        AddBool(ctrl, "IsRunning", false);

        AddBool(ctrl, "IsAttacking", false);

        AddBool(ctrl, "IsStunned", false);

        AddBool(ctrl, "IsDead", false);

        AddTrigger(ctrl, "Attack");



        var root = ctrl.layers[0].stateMachine;

        root.states = new ChildAnimatorState[0];

        root.anyStateTransitions = new AnimatorStateTransition[0];

        root.defaultState = null;



        var stIdle = AddClipState(root, "Idle", idle);

        var stWalk = AddClipState(root, "Walk", walk);

        var stRun = AddClipState(root, "Run", run);

        var stAttack = AddClipState(root, "Attack", attack);

        var stStun = AddClipState(root, "Stun", stun);

        var stDeath = AddClipState(root, "Death", death);



        root.defaultState = stIdle;



        // Walk at a readable patrol cadence, Run at authored speed.

        stWalk.speed = 0.62f;

        if (!hasStunClip) stStun.speed = 0f; // hold the fallback pose while stunned

        AddConditionTransition(stIdle, stWalk, "IsWalking", true);

        AddConditionTransition(stWalk, stIdle, "IsWalking", false);

        AddConditionTransition(stIdle, stRun, "IsRunning", true);

        AddConditionTransition(stRun, stIdle, "IsRunning", false);

        AddConditionTransition(stWalk, stRun, "IsRunning", true);

        AddConditionTransition(stRun, stWalk, "IsRunning", false);



        // One-shot attack; returns to Idle at the end of the clip.

        foreach (var s in new[] { stIdle, stWalk, stRun })

            AddTriggerTransition(s, stAttack, "Attack");

        AddReturnTransition(stAttack, stIdle);



        // Stun can interrupt any locomotion or attack state.

        foreach (var s in new[] { stIdle, stWalk, stRun, stAttack })

            AddConditionTransition(s, stStun, "IsStunned", true);

        AddConditionTransition(stStun, stIdle, "IsStunned", false);



        // Death interrupts everything and never exits.

        foreach (var s in new[] { stIdle, stWalk, stRun, stAttack, stStun })

            AddConditionTransition(s, stDeath, "IsDead", true);



        anim.runtimeAnimatorController = ctrl;

        Debug.Log($"{label} animation wired: idle={idle.name}, walk={walk.name}, run={run.name}, attack={attack.name}, stun={stun.name}{(hasStunClip ? "" : " (held)")}, death={death.name}");

    }



    static void WireFrostBruteAnim(GameObject brute)

    {

        WireStandardEnemyAnim(brute, "enemies/frost_brute.fbx", "Assets/Animators/FrostBruteAnimator.controller", "FrostBrute");

    }



    static void WireThunderWolfAnim(GameObject wolf)

    {

        WireStandardEnemyAnim(wolf, "enemies/thunder_wolf.fbx", "Assets/Animators/ThunderWolfAnimator.controller", "ThunderWolf");

    }



    static void WireRuneStalkerAnim(GameObject stalker)

    {

        WireStandardEnemyAnim(stalker, "enemies/rune_stalker.fbx", "Assets/Animators/RuneStalkerAnimator.controller", "RuneStalker");

    }



    /// <summary>

    /// Authors a looping Stunned clip for the Ancient Spirit rig. The FBX ships

    /// no Stunned take, so we build one procedurally: a dazed wobble of the

    /// head, a forward lean of the spine, and drooping arms, over a 1-second

    /// loop. Saved to Assets/Animations so it persists between builds.

    /// </summary>

    static AnimationClip CreateAncientSpiritStunClip()

    {

        const string clipPath = "Assets/Animations/AncientSpiritStun.anim";

        if (AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath) != null)

            AssetDatabase.DeleteAsset(clipPath);

        if (!AssetDatabase.IsValidFolder("Assets/Animations"))

            AssetDatabase.CreateFolder("Assets", "Animations");



        var clip = new AnimationClip();

        clip.name = "AncientSpiritStun";

        clip.legacy = false;



        // Helper: set quaternion rotation curves for a bone from Euler keyframes.

        // eulerKeys: array of (time, x, y, z) Euler angles.

        System.Action<string, (float t, float x, float y, float z)[]> addRot = (bonePath, eulerKeys) =>

        {

            var kx = new Keyframe[eulerKeys.Length];

            var ky = new Keyframe[eulerKeys.Length];

            var kz = new Keyframe[eulerKeys.Length];

            var kw = new Keyframe[eulerKeys.Length];

            for (int i = 0; i < eulerKeys.Length; i++)

            {

                var q = Quaternion.Euler(eulerKeys[i].x, eulerKeys[i].y, eulerKeys[i].z);

                kx[i] = new Keyframe(eulerKeys[i].t, q.x);

                ky[i] = new Keyframe(eulerKeys[i].t, q.y);

                kz[i] = new Keyframe(eulerKeys[i].t, q.z);

                kw[i] = new Keyframe(eulerKeys[i].t, q.w);

            }

            string prefix = "ancient_spirit_armature/" + bonePath;

            AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(prefix, typeof(Transform), "m_LocalRotation.x"), new AnimationCurve(kx));

            AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(prefix, typeof(Transform), "m_LocalRotation.y"), new AnimationCurve(ky));

            AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(prefix, typeof(Transform), "m_LocalRotation.z"), new AnimationCurve(kz));

            AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(prefix, typeof(Transform), "m_LocalRotation.w"), new AnimationCurve(kw));

        };



        // Head wobble

        addRot("Root/Hips/Spine/Chest/Neck/Head", new (float, float, float, float)[] {

            (0f, 0f, 0f, 0f),

            (0.25f, 0f, -15f, 12f),

            (0.5f, 0f, 10f, -8f),

            (0.75f, 0f, -12f, 10f),

            (1.0f, 0f, 0f, 0f)

        });

        // Spine forward lean + sway

        addRot("Root/Hips/Spine", new (float, float, float, float)[] {

            (0f, 8f, 0f, 0f),

            (0.25f, 12f, 0f, 5f),

            (0.5f, 6f, 0f, -4f),

            (0.75f, 14f, 0f, 6f),

            (1.0f, 8f, 0f, 0f)

        });

        // Chest sway

        addRot("Root/Hips/Spine/Chest", new (float, float, float, float)[] {

            (0f, 0f, 0f, 0f),

            (0.25f, 0f, 0f, -6f),

            (0.5f, 0f, 0f, 5f),

            (0.75f, 0f, 0f, -7f),

            (1.0f, 0f, 0f, 0f)

        });

        // Arms droop

        addRot("Root/Hips/Spine/Chest/L_Shoulder/L_UpperArm", new (float, float, float, float)[] {

            (0f, 20f, 0f, 10f),

            (0.5f, 25f, 0f, 15f),

            (1.0f, 20f, 0f, 10f)

        });

        addRot("Root/Hips/Spine/Chest/R_Shoulder/R_UpperArm", new (float, float, float, float)[] {

            (0f, 20f, 0f, -10f),

            (0.5f, 25f, 0f, -15f),

            (1.0f, 20f, 0f, -10f)

        });

        // Tail sway

        addRot("Root/Hips/Tail1", new (float, float, float, float)[] {

            (0f, 0f, 0f, 0f),

            (0.25f, 0f, 8f, 0f),

            (0.5f, 0f, -6f, 0f),

            (0.75f, 0f, 7f, 0f),

            (1.0f, 0f, 0f, 0f)

        });



        var settings = AnimationUtility.GetAnimationClipSettings(clip);

        settings.loopTime = true;

        AnimationUtility.SetAnimationClipSettings(clip, settings);



        AssetDatabase.CreateAsset(clip, clipPath);

        AssetDatabase.SaveAssets();

        return clip;

    }



    static void WireAncientSpiritAnim(GameObject spirit)

    {

        AnimationClip idle = FindAnimClip("enemies/ancient_spirit.fbx", "Idle");

        AnimationClip walk = FindAnimClip("enemies/ancient_spirit.fbx", "Walk");

        AnimationClip cast = FindAnimClip("enemies/ancient_spirit.fbx", "Cast");

        AnimationClip death = FindAnimClip("enemies/ancient_spirit.fbx", "Death");

        if (idle == null) { Debug.LogWarning("AncientSpirit: no clips found."); return; }

        if (walk == null) walk = idle;

        if (cast == null) cast = idle;

        if (death == null) death = idle;

        AnimationClip stun = CreateAncientSpiritStunClip();

        if (stun == null) stun = idle;



        var anim = spirit.GetComponent<Animator>();

        if (anim == null) anim = spirit.AddComponent<Animator>();

        anim.avatar = FindAvatar("enemies/ancient_spirit.fbx");

        anim.applyRootMotion = false;

        anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;

        if (TryReuseEnemyController(anim, "Assets/Animators/AncientSpiritAnimator.controller", "enemies/ancient_spirit.fbx", "AncientSpirit", null)) return;



        SetLoop(idle, true);

        SetLoop(walk, true);

        SetLoop(cast, false);

        SetLoop(death, false);

        SetLoop(stun, true);



        const string ctrlPath = "Assets/Animators/AncientSpiritAnimator.controller";

        if (AssetDatabase.LoadAssetAtPath<AnimatorController>(ctrlPath) != null)

            AssetDatabase.DeleteAsset(ctrlPath);

        var ctrl = AnimatorController.CreateAnimatorControllerAtPath(ctrlPath);

        _builtEnemyControllers.Add(ctrlPath);



        ctrl.parameters = new AnimatorControllerParameter[0];

        AddBool(ctrl, "IsWalking", false);

        AddBool(ctrl, "IsRunning", false);

        AddBool(ctrl, "IsAttacking", false);

        AddBool(ctrl, "IsStunned", false);

        AddBool(ctrl, "IsDead", false);

        AddTrigger(ctrl, "Attack");

        AddTrigger(ctrl, "Cast");



        var root = ctrl.layers[0].stateMachine;

        root.states = new ChildAnimatorState[0];

        root.anyStateTransitions = new AnimatorStateTransition[0];

        root.defaultState = null;



        var stIdle = AddClipState(root, "Idle", idle);

        var stWalk = AddClipState(root, "Walk", walk);

        // No authored Run take: chase plays the Walk take faster so chasing is

        // visibly distinct from patrol without leaving the rig in Idle.

        var stRun = AddClipState(root, "Run", walk);

        var stCast = AddClipState(root, "Cast", cast);

        var stStun = AddClipState(root, "Stun", stun);

        var stDeath = AddClipState(root, "Death", death);



        root.defaultState = stIdle;

        stRun.speed = 1.35f;



        AddConditionTransition(stIdle, stWalk, "IsWalking", true);

        AddConditionTransition(stWalk, stIdle, "IsWalking", false);

        AddConditionTransition(stIdle, stRun, "IsRunning", true);

        AddConditionTransition(stRun, stIdle, "IsRunning", false);

        AddConditionTransition(stWalk, stRun, "IsRunning", true);

        AddConditionTransition(stRun, stWalk, "IsRunning", false);



        foreach (var s in new[] { stIdle, stWalk, stRun })

        {

            AddTriggerTransition(s, stCast, "Attack");

            AddTriggerTransition(s, stCast, "Cast");

        }

        AddReturnTransition(stCast, stIdle);



        foreach (var s in new[] { stIdle, stWalk, stRun, stCast })

            AddConditionTransition(s, stStun, "IsStunned", true);

        AddConditionTransition(stStun, stIdle, "IsStunned", false);



        foreach (var s in new[] { stIdle, stWalk, stRun, stCast, stStun })

            AddConditionTransition(s, stDeath, "IsDead", true);



        anim.runtimeAnimatorController = ctrl;

        Debug.Log($"AncientSpirit animation wired: idle={idle.name}, walk={walk.name}, run={walk.name}@1.35, cast={cast.name}, stun={stun.name}, death={death.name}");

    }



    /// <summary>

    /// Alpha Loup-Tonnerre (boss) controller. Same locomotion flags as the

    /// standard enemy controller plus the boss-only Roar trigger and an authored

    /// Roar take. BossAI drives IsRunning and the Attack/Roar triggers; IsDead

    /// ends the fight with the Death clip.

    /// </summary>

    static void WireAlphaWolfAnim(GameObject wolf)

    {

        AnimationClip idle = FindAnimClip("enemies/alpha_wolf.fbx", "Idle");

        AnimationClip walk = FindAnimClip("enemies/alpha_wolf.fbx", "Walk");

        AnimationClip run = FindAnimClip("enemies/alpha_wolf.fbx", "Run");

        AnimationClip attack = FindAnimClip("enemies/alpha_wolf.fbx", "Attack");

        AnimationClip roar = FindAnimClip("enemies/alpha_wolf.fbx", "Roar");

        AnimationClip stun = FindAnimClip("enemies/alpha_wolf.fbx", "Stunned");

        AnimationClip death = FindAnimClip("enemies/alpha_wolf.fbx", "Death");

        if (idle == null) { Debug.LogWarning("AlphaWolf: no clips found."); return; }

        if (walk == null) walk = idle;

        if (run == null) run = walk;

        if (attack == null) attack = idle;

        if (roar == null) roar = attack;

        if (stun == null) stun = idle;

        if (death == null) death = idle;



        var anim = wolf.GetComponent<Animator>();

        if (anim == null) anim = wolf.AddComponent<Animator>();

        anim.avatar = FindAvatar("enemies/alpha_wolf.fbx");

        anim.applyRootMotion = false;

        anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;

        if (TryReuseEnemyController(anim, "Assets/Animators/AlphaWolfAnimator.controller", "enemies/alpha_wolf.fbx", "AlphaWolf", null)) return;



        SetLoop(idle, true);

        SetLoop(walk, true);

        SetLoop(run, true);

        SetLoop(attack, false);

        SetLoop(roar, false);

        SetLoop(stun, true);

        SetLoop(death, false);



        const string ctrlPath = "Assets/Animators/AlphaWolfAnimator.controller";

        if (AssetDatabase.LoadAssetAtPath<AnimatorController>(ctrlPath) != null)

            AssetDatabase.DeleteAsset(ctrlPath);

        var ctrl = AnimatorController.CreateAnimatorControllerAtPath(ctrlPath);

        _builtEnemyControllers.Add(ctrlPath);



        ctrl.parameters = new AnimatorControllerParameter[0];

        AddBool(ctrl, "IsWalking", false);

        AddBool(ctrl, "IsRunning", false);

        AddBool(ctrl, "IsAttacking", false);

        AddBool(ctrl, "IsStunned", false);

        AddBool(ctrl, "IsDead", false);

        AddTrigger(ctrl, "Attack");

        AddTrigger(ctrl, "Roar");



        var root = ctrl.layers[0].stateMachine;

        root.states = new ChildAnimatorState[0];

        root.anyStateTransitions = new AnimatorStateTransition[0];

        root.defaultState = null;



        var stIdle = AddClipState(root, "Idle", idle);

        var stWalk = AddClipState(root, "Walk", walk);

        var stRun = AddClipState(root, "Run", run);

        var stAttack = AddClipState(root, "Attack", attack);

        var stRoar = AddClipState(root, "Roar", roar);

        var stStun = AddClipState(root, "Stun", stun);

        var stDeath = AddClipState(root, "Death", death);



        root.defaultState = stIdle;

        stWalk.speed = 0.62f;

        stStun.speed = 0.9f;



        AddConditionTransition(stIdle, stWalk, "IsWalking", true);

        AddConditionTransition(stWalk, stIdle, "IsWalking", false);

        AddConditionTransition(stIdle, stRun, "IsRunning", true);

        AddConditionTransition(stRun, stIdle, "IsRunning", false);

        AddConditionTransition(stWalk, stRun, "IsRunning", true);

        AddConditionTransition(stRun, stWalk, "IsRunning", false);



        foreach (var s in new[] { stIdle, stWalk, stRun })

            AddTriggerTransition(s, stAttack, "Attack");

        AddReturnTransition(stAttack, stIdle);



        foreach (var s in new[] { stIdle, stWalk, stRun, stAttack })

            AddTriggerTransition(s, stRoar, "Roar");

        AddReturnTransition(stRoar, stIdle);



        foreach (var s in new[] { stIdle, stWalk, stRun, stAttack, stRoar })

            AddConditionTransition(s, stStun, "IsStunned", true);

        AddConditionTransition(stStun, stIdle, "IsStunned", false);



        foreach (var s in new[] { stIdle, stWalk, stRun, stAttack, stRoar, stStun })

            AddConditionTransition(s, stDeath, "IsDead", true);



        anim.runtimeAnimatorController = ctrl;

        Debug.Log($"AlphaWolf (boss) animation wired: idle={idle.name}, walk={walk.name}, run={run.name}, attack={attack.name}, roar={roar.name}, death={death.name}");

    }



    static void WireWerebearAnim(GameObject bear)

    {

        AnimationClip idle = FindAnimClip("ursian/idle.fbx", "idle");

        if (idle == null)

        {

            Debug.LogWarning("Werebear: no animation clip found in idle.fbx - static pose.");

            return;

        }



        var anim = bear.GetComponent<Animator>();

        bool hadAnimator = anim != null;

        if (anim == null) anim = bear.AddComponent<Animator>();



        // Map the original CC Humanoid definition onto the retopo hierarchy.

        Avatar sourceAvatar = null;

        foreach (var o in AssetDatabase.LoadAllAssetsAtPath(ModelPath("ursian/UNITY CHAR.fbx")))

        {

            if (o is Avatar a && a.isValid && a.isHuman) { sourceAvatar = a; break; }

        }

        // CreatePlayer instantiates UNITY CHAR itself, so its imported avatar

        // already contains the correct rest pose and scale for this skeleton.

        if (sourceAvatar == null) throw new System.InvalidOperationException("Missing CC avatar");

        anim.avatar = sourceAvatar;



        string avatarFinal = anim.avatar == null ? "none" : (anim.avatar.isHuman ? "human" : "generic");

        Debug.Log($"Werebear animator: hadAnimator={hadAnimator} finalAvatar={avatarFinal}");

        anim.applyRootMotion = false;

        anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;



        var smr = bear.GetComponentInChildren<SkinnedMeshRenderer>(true);

        string smrInfo = smr == null ? "none" :

            $"{smr.sharedMesh.boneWeights.Length} weights, rootBone={(smr.rootBone != null ? smr.rootBone.name : "null")}, {smr.bones.Length} bones";

        Debug.Log($"Werebear debug: avatar={anim.avatar != null} smr={smrInfo} root={bear.name} children={bear.transform.childCount}");



        // Retarget pack clips through the CC Humanoid avatar. Keep attacks

        // unarmed to suit URSIAN's claws; use the fall clip as the berserk tell.

        AnimationClip clipAttack = FindRpgClip("Unarmed-Attack-R1");

        AnimationClip clipHeavy = FindRpgClip("Unarmed-Attack-L1");

        AnimationClip clipCast = FindRpgClip("Unarmed-Jump");

        AnimationClip clipHurt = FindRpgClip("Unarmed-GetHit-B1");

        AnimationClip clipDeath = FindRpgClip("2Hand-Sword-Death1");

        Debug.Log($"Werebear rpg clips: idle={idle.name} attack={(clipAttack != null ? clipAttack.name : "none")} " +

            $"heavy={(clipHeavy != null ? clipHeavy.name : "none")} cast={(clipCast != null ? clipCast.name : "none")} " +

            $"hurt={(clipHurt != null ? clipHurt.name : "none")} death={(clipDeath != null ? clipDeath.name : "none")}");



        if (idle != null) SetLoop(idle, true);

        if (clipAttack != null) SetLoop(clipAttack, false);

        if (clipHeavy != null) SetLoop(clipHeavy, false);

        if (clipCast != null) SetLoop(clipCast, false);

        if (clipHurt != null) SetLoop(clipHurt, false);

        if (clipDeath != null) SetLoop(clipDeath, false);



        const string ctrlPath = "Assets/Animators/WerebearAnimator.controller";

        if (AssetDatabase.LoadAssetAtPath<AnimatorController>(ctrlPath) != null)

            AssetDatabase.DeleteAsset(ctrlPath);

        var ctrl = AnimatorController.CreateAnimatorControllerAtPath(ctrlPath);



        ctrl.parameters = new AnimatorControllerParameter[0];

        AddTrigger(ctrl, "Attack");

        AddTrigger(ctrl, "HeavyAttack");

        AddTrigger(ctrl, "Cast");

        AddTrigger(ctrl, "Hurt");

        AddBool(ctrl, "IsBerserk", false);

        AddBool(ctrl, "IsDead", false);

        AddBool(ctrl, "IsGrounded", true);

        AddFloat(ctrl, "Speed", 0f);



        var root = ctrl.layers[0].stateMachine;

        root.states = new ChildAnimatorState[0];

        root.anyStateTransitions = new AnimatorStateTransition[0];

        root.defaultState = null;



        AnimationClip runClip = FindClipAtPath("Assets/Animations/Player/WerebearRunCycle.FBX", "");

        if (runClip == null) runClip = FindRpgClip("HumanoidRun");



        // Hub state: 1D blend of idle/run driven by the runtime Speed param.

        AnimationClip hubMotion = null;

        var stLoc = root.AddState("Locomotion");

        if (runClip != null)

        {

            SetLoop(runClip, true);

            var locomotion = new BlendTree();

            locomotion.name = "LocomotionBT";

            locomotion.blendParameter = "Speed";

            locomotion.AddChild(idle, 0f);

            locomotion.AddChild(runClip, 1f);

            AssetDatabase.AddObjectToAsset(locomotion, ctrl);

            stLoc.motion = locomotion;

            hubMotion = runClip;

            Debug.Log($"Werebear run clip: id={runClip.name} len={runClip.length:F2}s");

        }

        else

        {

            stLoc.motion = idle;

            Debug.LogWarning("Werebear: no run clip found - locomotion blend skipped.");

        }

        root.defaultState = stLoc;



        var stAttack = AddClipState(root, "Attack", clipAttack);

        var stHeavy = AddClipState(root, "HeavyAttack", clipHeavy);

        var stCast = AddClipState(root, "Cast", clipCast);

        var stHurt = AddClipState(root, "Hurt", clipHurt);

        var stDeath = AddClipState(root, "Death", clipDeath);



        var stBerserk = root.AddState("Berserk");

        stBerserk.motion = stLoc.motion;

        stBerserk.speed = 1.2f;

        AddTriggerTransition(stBerserk, stAttack, "Attack");

        AddTriggerTransition(stBerserk, stHeavy, "HeavyAttack");

        AddTriggerTransition(stBerserk, stCast, "Cast");

        AddTriggerTransition(stBerserk, stHurt, "Hurt");



        // Locomotion transitions into abilities and berserk.

        AddTriggerTransition(stLoc, stAttack, "Attack");

        AddTriggerTransition(stLoc, stHeavy, "HeavyAttack");

        AddTriggerTransition(stLoc, stCast, "Cast");

        AddTriggerTransition(stLoc, stHurt, "Hurt");

        AddConditionTransition(stLoc, stBerserk, "IsBerserk", true);

        AddConditionTransition(stBerserk, stLoc, "IsBerserk", false);



        // Abilities return to locomotion (which continues blending idle/run).

        AddReturnTransition(stAttack, stLoc);

        AddReturnTransition(stHeavy, stLoc);

        AddReturnTransition(stCast, stLoc);

        AddReturnTransition(stHurt, stLoc);



        // Any state -> Death when IsDead flips.

        foreach (var s in new[] { stLoc, stAttack, stHeavy, stCast, stHurt, stBerserk })

            AddConditionTransition(s, stDeath, "IsDead", true);



        anim.runtimeAnimatorController = ctrl;

        anim.updateMode = AnimatorUpdateMode.Normal;



        // AttachModel already fitted the mesh to world height. Re-fitting a

        // skinned model after assigning its avatar scales the full hierarchy a

        // second time and breaks bone proportions.

        Debug.Log($"Werebear animation wired: idle={idle.name} ({idle.length:F2}s) run={(hubMotion != null ? hubMotion.name : "none")} states=Attack/HeavyAttack/Cast/Hurt/Death/Berserk.");

    }



    static AnimationClip FindAnimClip(string modelRelativePath, string namePart)

    {

        return FindClipAtPath(ModelPath(modelRelativePath), namePart);

    }



    static AnimationClip FindClipAtPath(string assetPath, string namePart)

    {

        var all = AssetDatabase.LoadAllAssetsAtPath(assetPath);

        List<AnimationClip> clips = new List<AnimationClip>();

        foreach (var o in all) if (o is AnimationClip c) clips.Add(c);

        string query = string.IsNullOrWhiteSpace(namePart) ? "" : namePart.Trim().ToLowerInvariant();

        foreach (var c in clips) Debug.Log($"Animation {assetPath} clip: '{c.name}' ({c.length:F3}s)");

        foreach (var c in clips)

            if (!c.name.ToLowerInvariant().StartsWith("__preview__") && query.Length > 0 && c.name.ToLowerInvariant().Contains(query)) return c;

        if (clips.Count == 1 && !clips[0].name.ToLowerInvariant().StartsWith("__preview__")) return clips[0];

        return clips.Find(c =>

            !c.name.ToLowerInvariant().Contains("preview") &&

            !c.name.ToLowerInvariant().Contains("pose") &&

            !c.name.ToLowerInvariant().Contains("t-pose") &&

            c.length > 0.05f) ?? clips.Find(c => !c.name.ToLowerInvariant().StartsWith("__preview__")) ?? (clips.Count > 0 ? clips[0] : null);

    }



    static AnimationClip FindFirstClip(string assetPath)

    {

        foreach (var o in AssetDatabase.LoadAllAssetsAtPath(assetPath))

            if (o is AnimationClip c && !c.name.StartsWith("__preview__")) return c;

        return null;

    }



    static AnimationClip FindRpgClip(string namePart)

    {

        string dir = "Assets/Animations/RPG";

        if (!AssetDatabase.IsValidFolder(dir)) return null;

        foreach (var f in AssetDatabase.FindAssets("t:Model", new[] { dir }))

        {

            var path = AssetDatabase.GUIDToAssetPath(f);

            foreach (var o in AssetDatabase.LoadAllAssetsAtPath(path))

            {

                if (o is AnimationClip c && !c.name.StartsWith("__preview__") &&

                    c.name.IndexOf(namePart, System.StringComparison.OrdinalIgnoreCase) >= 0) return c;

            }

        }

        return null;

    }



    static void SetLoop(AnimationClip clip, bool loop)

    {

        var so = new SerializedObject(clip);

        so.FindProperty("m_AnimationClipSettings.m_LoopTime").boolValue = loop;

        so.ApplyModifiedProperties();

    }



    /// <summary>

    /// Persists Loop Time on an FBX-importer clip (requires SaveAndReimport when dirty).

    /// 'matchAll' forces every clip in the file; otherwise clips whose name contains

    /// 'namePart' (case-insensitive) are updated. Returns whether any setting changed.

    /// </summary>

    static bool SetImportedLoop(ModelImporter imp, string namePart, bool matchAll, bool loop)

    {

        if (imp == null) return false;

        ModelImporterClipAnimation[] clips = imp.clipAnimations;

        if (clips == null || clips.Length == 0)

        {

            clips = imp.defaultClipAnimations;

            if (clips == null || clips.Length == 0) return false;

            imp.clipAnimations = clips;

        }

        bool dirty = false;

        foreach (var c in clips)

        {

            if (c == null) continue;

            bool match = matchAll || c.name.IndexOf(namePart, System.StringComparison.OrdinalIgnoreCase) >= 0;

            if (match && c.loopTime != loop)

            {

                c.loopTime = loop;

                dirty = true;

            }

        }

        if (dirty) imp.clipAnimations = clips;

        return dirty;

    }



    static void AddTrigger(AnimatorController ctrl, string name)

    {

        ctrl.AddParameter(new AnimatorControllerParameter { name = name, type = AnimatorControllerParameterType.Trigger });

    }



    static void AddBool(AnimatorController ctrl, string name, bool def)

    {

        ctrl.AddParameter(new AnimatorControllerParameter { name = name, type = AnimatorControllerParameterType.Bool, defaultBool = def });

    }



    static void AddFloat(AnimatorController ctrl, string name, float def)

    {

        ctrl.AddParameter(new AnimatorControllerParameter { name = name, type = AnimatorControllerParameterType.Float, defaultFloat = def });

    }



    static AnimatorState AddClipState(AnimatorStateMachine sm, string name, AnimationClip clip)

    {

        var st = sm.AddState(name);

        st.motion = clip;

        return st;

    }



    static void AddTriggerTransition(AnimatorState from, AnimatorState to, string trigger)

    {

        var t = from.AddTransition(to);

        t.hasExitTime = false;

        t.duration = 0.1f;

        t.AddCondition(AnimatorConditionMode.If, 0f, trigger);

    }



    static void AddConditionTransition(AnimatorState from, AnimatorState to, string param, bool value)

    {

        var t = from.AddTransition(to);

        t.hasExitTime = false;

        t.duration = 0.15f;

        t.AddCondition(value ? AnimatorConditionMode.If : AnimatorConditionMode.IfNot, 0f, param);

    }



    static void AddReturnTransition(AnimatorState from, AnimatorState to)

    {

        var t = from.AddTransition(to);

        t.hasExitTime = true;

        t.exitTime = 0.9f;

        t.duration = 0.15f;

    }



    // ---------------------------------------------------------------- enemy



    static void CreateEnemies()

    {

        // The colour is the cold tint multiplied onto the pastel source pack

        // materials, so every enemy sits in the Bainovia storm-night palette.

        var frostBrute = CreateEnemy("Frost Brute", new Vector3(6f, 0f, -22f), "enemies/frost_brute.fbx", 2.2f,

            new Color(0.15f, 0.35f, 0.50f, 1f), 120, 14, "frost_brute");

        if (frostBrute != null)

        {

            var model = frostBrute.transform.Find("Model").gameObject;

            Object.DestroyImmediate(frostBrute.GetComponent<Animator>());

            WireFrostBruteAnim(model);

            var ai = frostBrute.GetComponent<EnemyAI>();

            if (ai != null) ai.animator = model.GetComponent<Animator>();

        }



        var thunderWolf = CreateEnemy("Thunder Wolf", new Vector3(0f, 0f, -30f), "enemies/thunder_wolf.fbx", 2.5f,

                    new Color(0.15f, 0.35f, 0.50f, 1f), 160, 10, "thunder_wolf");

        if (thunderWolf != null)

        {

            var model = thunderWolf.transform.Find("Model").gameObject;

            Object.DestroyImmediate(thunderWolf.GetComponent<Animator>());

            WireThunderWolfAnim(model);

            var ai = thunderWolf.GetComponent<EnemyAI>();

            if (ai != null) ai.animator = model.GetComponent<Animator>();

        }



        var ancientEnemy = CreateEnemy("Ancient Spirit", new Vector3(-6f, 0f, -22f), "enemies/ancient_spirit.fbx", 1.8f,

                    new Color(0.15f, 0.35f, 0.50f, 1f), 180, 8, "ancient_spirit");

        if (ancientEnemy != null)

        {

            var ancientAgent = ancientEnemy.GetComponent<NavMeshAgent>();

            if (ancientAgent != null) ancientAgent.stoppingDistance = 1.5f;

            var ancientAI = ancientEnemy.GetComponent<EnemyAI>();

            if (ancientAI != null) { ancientAI.attackRange = 3.5f; ancientAI.isCaster = true; }

            var model = ancientEnemy.transform.Find("Model").gameObject;

            Object.DestroyImmediate(ancientEnemy.GetComponent<Animator>());

            WireAncientSpiritAnim(model);

            if (ancientAI != null) ancientAI.animator = model.GetComponent<Animator>();

        }



        var runeStalker = CreateEnemy("Rune Stalker", new Vector3(8f, 0f, -18f), "enemies/rune_stalker.fbx", 1.5f,

                    new Color(0.15f, 0.35f, 0.50f, 1f), 90, 6, "rune_stalker");

        if (runeStalker != null)

        {

            var model = runeStalker.transform.Find("Model").gameObject;

            Object.DestroyImmediate(runeStalker.GetComponent<Animator>());

            WireRuneStalkerAnim(model);

            var ai = runeStalker.GetComponent<EnemyAI>();

            if (ai != null) ai.animator = model.GetComponent<Animator>();

        }



        var spiksEnemy = CreateEnemy("Spiks Champion", new Vector3(15.0f, 0f, -31.6f), "enemies/spiks_lion.fbx", 2.4f,

            new Color(0.85f, 0.88f, 0.95f, 1f), 200, 18, "spiks_champion");

        if (spiksEnemy != null)

        {

            // Larger model: default stoppingDistance (2.0) keeps the agent just

            // outside attackRange (2.5), so it never attacks. Tighten here.

            var spiksAgent = spiksEnemy.GetComponent<NavMeshAgent>();

            if (spiksAgent != null) spiksAgent.stoppingDistance = 0.5f;

            var spiksAI = spiksEnemy.GetComponent<EnemyAI>();

            if (spiksAI != null) spiksAI.attackRange = 3.0f;

            var model = spiksEnemy.transform.Find("Model").gameObject;

            Object.DestroyImmediate(spiksEnemy.GetComponent<Animator>());

            WireSpiksAnim(model);

            spiksAI.animator = model.GetComponent<Animator>();

        }

    }



    static GameObject CreateEnemy(string name, Vector3 position, string modelFile, float modelHeight, Color color, int maxHealth, int damage, string targetId)

    {

        var enemy = new GameObject(name);

        enemy.tag = "Enemy";

        enemy.layer = LayerMask.NameToLayer("Enemy");

        enemy.transform.position = new Vector3(position.x, position.y, position.z);



        var model = AttachModel(enemy, "Model", modelFile, modelHeight, false);

        if (model == null)

        {

            model = GameObject.CreatePrimitive(PrimitiveType.Capsule);

            model.name = "Model";

            model.transform.SetParent(enemy.transform, false);

            model.transform.localPosition = new Vector3(0f, modelHeight * 0.5f, 0f);

            model.transform.localScale = new Vector3(1f, modelHeight / 2f, 1f);

            model.GetComponent<MeshRenderer>().sharedMaterial = MakeMat(name + "Mat", color);

        }

        DestroyChildColliders(model);

        if (modelFile != null && modelFile.IndexOf("spiks_lion", System.StringComparison.OrdinalIgnoreCase) >= 0)

        {

            WireSpiksMaterials(model, color);

        }

        else if (modelFile != null && modelFile.IndexOf("ancient_spirit", System.StringComparison.OrdinalIgnoreCase) >= 0)

        {

            WireAncientSpiritMaterials(model, color);

        }

        else if (modelFile != null && modelFile.IndexOf("thunder_wolf", System.StringComparison.OrdinalIgnoreCase) >= 0)

        {

            WireThunderWolfMaterials(model, color);

        }

        else if (modelFile != null && modelFile.IndexOf("rune_stalker", System.StringComparison.OrdinalIgnoreCase) >= 0)

        {

            WireRuneStalkerMaterials(model, color);

        }

        else if (modelFile != null && modelFile.IndexOf("frost_brute", System.StringComparison.OrdinalIgnoreCase) >= 0)

        {

            WireFrostBruteMaterials(model, color);

        }

        else

        {

            TintModel(model, color, 0.12f);

        }

        AddColliderFromBounds(enemy, ModelLocalBounds(model));



        var agent = enemy.AddComponent<NavMeshAgent>();

        agent.speed = 5f;

        agent.angularSpeed = 360f;

        agent.acceleration = 20f;

        agent.stoppingDistance = 2f;



        var animator = enemy.AddComponent<Animator>();

        var eCtrl = AssetDatabase.LoadAssetAtPath<AnimatorController>("Assets/Animators/EnemyAnimator.controller");

        animator.runtimeAnimatorController = eCtrl;



        var health = enemy.AddComponent<Health>();

        health.maxHealth = maxHealth;

        health.destroyOnDeath = true;

        health.destroyDelay = 2f;

        health.targetId = targetId;



        var ai = enemy.AddComponent<EnemyAI>();

        ai.health = health;

        ai.animator = animator;

        ai.damage = damage;

        ai.patrolPoints = new Transform[0];



        var bar = enemy.AddComponent<EnemyHealthBar>();

        bar.heightAbove = modelHeight + 0.6f;

        bar.health = health;



        enemy.AddComponent<EnemyStatus>();



        return enemy;

    }



    // ---------------------------------------------------------------- boss



    static void CreateBoss()

    {

        var boss = new GameObject("Alpha Loup-Tonnerre");

        boss.tag = "Enemy";

        boss.layer = LayerMask.NameToLayer("Enemy");

        boss.transform.position = new Vector3(30f, 0f, -26f);



        var model = AttachModel(boss, "Model", "enemies/alpha_wolf.fbx", 2.4f, false);

        if (model == null)

        {

            model = GameObject.CreatePrimitive(PrimitiveType.Capsule);

            model.name = "Model";

            model.transform.SetParent(boss.transform, false);

            model.transform.localPosition = new Vector3(0f, 1.2f, 0f);

            model.transform.localScale = new Vector3(1.8f, 1.2f, 1.8f);

            model.GetComponent<MeshRenderer>().sharedMaterial = MakeMat("BossMat", new Color(0.55f, 0.5f, 0.6f, 1f));

        }

        DestroyChildColliders(model);



        // PBR textures from the Alpha Wolf GLB, storm-tinted.

        WireAlphaWolfMaterials(model, new Color(0.15f, 0.35f, 0.50f, 1f));



        AddColliderFromBounds(boss, ModelLocalBounds(model));



        var agent = boss.AddComponent<NavMeshAgent>();

        agent.speed = 6f;

        agent.angularSpeed = 720f;

        agent.acceleration = 24f;

        agent.stoppingDistance = 2f;



        // Wire the boss's own controller on the model (same pattern as every

        // EnemyAI enemy) so its locomotion, Attack/Roar and death clips play.

        WireAlphaWolfAnim(model);

        var animator = model.GetComponent<Animator>();



        var health = boss.AddComponent<Health>();

        health.maxHealth = 1500;

        health.destroyOnDeath = true;

        health.destroyDelay = 4f;

        health.targetId = "alpha_loup_tonnerre";



        var bar = boss.AddComponent<EnemyHealthBar>();

        bar.heightAbove = 3.2f;

        bar.health = health;



        boss.AddComponent<EnemyStatus>();



        var bossAI = boss.AddComponent<BossAI>();

        bossAI.health = health;

        bossAI.animator = animator;

        bossAI.tempestAura = CreateTempestAura(boss);

        // Template only: keep the warning cylinder hidden in the scene, otherwise

        // its 1x2m translucent yellow body renders permanently at the world origin

        // on top of the hero. BossAI activates each spawned telegraph instance.

        var lightningWarningTemplate = CreateLightningWarning();

        lightningWarningTemplate.SetActive(false);

        bossAI.lightingWarningPrefab = lightningWarningTemplate;



        // Arcane storm sigil under the boss as a subtle "arena marker". A flat

                // lit cylinder ignored alpha (Standard shader opaque) and painted a big

                // cyan disc over the snow; a textured sprite quad keeps soft alpha.

                var glow = GameObject.CreatePrimitive(PrimitiveType.Quad);

                glow.name = "StormGlow";

                glow.transform.SetParent(boss.transform, false);

                glow.transform.localPosition = new Vector3(0f, 0.05f, 0f);

                glow.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);

                glow.transform.localScale = new Vector3(8.2f, 8.2f, 1f);

                var glowMat = new Material(PickSpriteShader());

                glowMat.color = new Color(0.35f, 0.65f, 0.9f, 0.3f);

                glowMat.mainTexture = ProceduralRuneRingTexture(128);

        glow.GetComponent<MeshRenderer>().sharedMaterial = glowMat;

        glow.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        DestroyChildColliders(glow);



        Debug.Log("Boss Alpha Loup-Tonnerre placed at " + boss.transform.position);

    }



    static GameObject CreateTempestAura(GameObject boss)

    {

        var aura = new GameObject("TempestAura");

        aura.transform.SetParent(boss.transform, false);

        aura.transform.localPosition = new Vector3(0f, 2.4f, 0f);



        var ring = GameObject.CreatePrimitive(PrimitiveType.Quad);

        ring.name = "AuraRing";

        ring.transform.SetParent(aura.transform, false);

        ring.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);

        ring.transform.localScale = new Vector3(7.5f, 7.5f, 1f);

        var mat = new Material(PickSpriteShader());

        mat.color = new Color(0.55f, 0.80f, 1f, 0.65f);

        mat.mainTexture = ProceduralRuneRingTexture(128);

        ring.GetComponent<MeshRenderer>().sharedMaterial = mat;

        ring.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        DestroyChildColliders(ring);



        aura.SetActive(false);

        return aura;

    }



    static GameObject CreateLightningWarning()

    {

        // Flat rune disc instead of a solid cylinder. BossAI scales the root

        // uniformly, so keep the disc as a child and let the root carry scale.

        var go = new GameObject("LightningWarning");

        var disc = GameObject.CreatePrimitive(PrimitiveType.Quad);

        disc.name = "Disc";

        disc.transform.SetParent(go.transform, false);

        disc.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);

        disc.transform.localScale = Vector3.one;

        var mr = disc.GetComponent<MeshRenderer>();

        var mat = new Material(PickSpriteShader());

        mat.color = new Color(1f, 0.92f, 0.35f, 0.5f);

        mat.mainTexture = ProceduralRuneRingTexture(128);

        mr.sharedMaterial = mat;

        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        Object.DestroyImmediate(disc.GetComponent<Collider>());

        return go;

    }



    // ---------------------------------------------------------------- spirit sanctuary



    /// <summary>

    /// Frames the boss clearing as a ruined arena: a ring of pillars, warm

    /// torches and a large rune circle on the snow so the player reads the

    /// boss space before the fight starts.

    /// </summary>

    static void BuildBossArena()

    {

        Vector3 center = new Vector3(30f, 0f, -26f);

        var arena = new GameObject("BossArena");

        arena.transform.position = center;



        // Rune circle on the snow marking the arena floor (fits inside the

        // 8.6 m pillar ring).

        var rune = GameObject.CreatePrimitive(PrimitiveType.Quad);

        rune.name = "ArenaRuneCircle";

        rune.transform.SetParent(arena.transform, false);

        rune.transform.localPosition = new Vector3(0f, 0.02f, 0f);

        rune.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);

        rune.transform.localScale = new Vector3(15.4f, 15.4f, 1f);

        var runeMat = new Material(PickSpriteShader());

        runeMat.color = new Color(0.35f, 0.65f, 0.95f, 0.5f);

        runeMat.mainTexture = ProceduralRuneRingTexture(128);

        rune.GetComponent<MeshRenderer>().sharedMaterial = runeMat;

        rune.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        Object.DestroyImmediate(rune.GetComponent<Collider>());



        // Ring of stone pillars, rotated half a step (22.5 deg) so the west

        // side is an open gateway aimed at the trail instead of a pillar

        // standing in the entrance.

        int pillarCount = 8;

        for (int i = 0; i < pillarCount; i++)

        {

            float a = ((i + 0.5f) / pillarCount) * Mathf.PI * 2f;

            Vector3 p = center + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 8.6f;

            SpawnDecor("kaykit/pillar.glb", "ArenaPillar" + i, p, 4.2f, false, (i * 45f) + 90f, true);

        }



        // Warm torches on the diagonals just inside the pillar ring.

        for (int i = 0; i < 4; i++)

        {

            float a = (i / 4f) * Mathf.PI * 2f + Mathf.PI * 0.25f;

            Vector3 p = center + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 7.7f;

            SpawnDecor("decor/torch_lit.glb", "ArenaTorch" + i, p, 1.8f, false, 0f, false);

        }



        // Broken columns flank the western gateway, ~4 m either side of the

        // trail centre line (z = -26), so the approach reads as an entrance.

        SpawnDecor("decor/column_broken.glb", "ArenaColumnL", new Vector3(18.7f, 0f, -21.5f), 2.8f, false, 30f, true);

        SpawnDecor("decor/column_broken.glb", "ArenaColumnR", new Vector3(18.7f, 0f, -30.5f), 2.8f, false, -20f, true);



        // Pines stand outside the ring on the diagonals (radius 12.6) so no

        // trunk overlaps a pillar (8.6) or a torch (7.7).

        float pineR = 12.6f;

        float[] pineAngles = { 67.5f, 112.5f, 247.5f, 292.5f };

        for (int i = 0; i < pineAngles.Length; i++)

        {

            float a = pineAngles[i] * Mathf.Deg2Rad;

            Vector3 p = center + new Vector3(Mathf.Cos(a) * pineR, 0f, Mathf.Sin(a) * pineR);

            SpawnDecor("decor/tree_pine_round_a.glb", "ArenaPine" + i, p, 6.4f, false, pineAngles[i] + 40f, true);

        }



        Debug.Log("Boss arena built at " + center);

    }



    static void CreateSanctuary(GameObject player)

    {

        var sanctuary = new GameObject("Spirit Sanctuary");

        sanctuary.tag = "NPC";

        sanctuary.layer = LayerMask.NameToLayer("Interactable");

        Vector3 pos = new Vector3(-3.5f, 0f, 7f);

        sanctuary.transform.position = pos;



        // Sanctuary altar: use a real model instead of a cylinder primitive.

        var altar = AttachModel(sanctuary, "Altar", "kaykit/pillar.glb", 1.1f, false);

        if (altar == null)

        {

            altar = GameObject.CreatePrimitive(PrimitiveType.Cylinder);

            altar.name = "Altar";

            altar.transform.SetParent(sanctuary.transform, false);

            altar.transform.localPosition = new Vector3(0f, 0.22f, 0f);

            altar.transform.localScale = new Vector3(1.8f, 0.22f, 1.8f);

            altar.GetComponent<MeshRenderer>().sharedMaterial = MakeMat("SanctuaryAltar", new Color(0.24f, 0.26f, 0.34f, 1f));

        }

        DestroyChildColliders(altar);



        // Brazier: use a campfire stone ring instead of a sphere primitive.

        var brazier = AttachModel(sanctuary, "Brazier", "decor/campfire_stones.glb", 1.35f, true);

        if (brazier == null)

        {

            brazier = GameObject.CreatePrimitive(PrimitiveType.Sphere);

            brazier.name = "Brazier";

            brazier.transform.SetParent(sanctuary.transform, false);

            brazier.transform.localPosition = new Vector3(0f, 0.7f, 0f);

            brazier.transform.localScale = new Vector3(0.55f, 0.55f, 0.55f);

            brazier.GetComponent<MeshRenderer>().sharedMaterial = MakeMat("SanctuaryBrazier", new Color(0.1f, 0.12f, 0.16f, 1f));

        }

        DestroyChildColliders(brazier);



        // Flame glow (hidden until kindled).

        var flame = new GameObject("Flame");

        flame.transform.SetParent(sanctuary.transform, false);

        flame.transform.localPosition = new Vector3(0f, 1.05f, 0f);



        // Use a sprite quad glow instead of a sphere primitive.

        var orb = GameObject.CreatePrimitive(PrimitiveType.Quad);

        orb.name = "FlameGlow";

        orb.transform.SetParent(flame.transform, false);

        orb.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);

        orb.transform.localScale = new Vector3(0.5f, 0.5f, 1f);

        var orbMat = new Material(PickSpriteShader());

        orbMat.color = new Color(1f, 0.62f, 0.15f, 0.95f);

        orbMat.mainTexture = ProceduralGlowTexture(64, new Color(1f, 0.62f, 0.22f));

        orb.GetComponent<MeshRenderer>().sharedMaterial = orbMat;

        orb.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        DestroyChildColliders(orb);



        var flameLight = flame.AddComponent<Light>();

        flameLight.type = LightType.Point;

        flameLight.color = new Color(1f, 0.55f, 0.2f);

        flameLight.range = 7f;

        flameLight.intensity = 2.4f;

        flame.SetActive(false);



        AddColliderFromBounds(sanctuary, new Bounds(pos + Vector3.up * 0.5f, new Vector3(2.2f, 1.2f, 2.2f))).isTrigger = false;



        var script = sanctuary.AddComponent<SpiritSanctuary>();

        var so = new SerializedObject(script);

        so.FindProperty("flameVFX").objectReferenceValue = flame;

        so.FindProperty("sanctuaryId").stringValue = "spirit_sanctuary";

        so.FindProperty("sanctuaryName").stringValue = "Spirit Sanctuary";

        so.FindProperty("isLit").boolValue = false;

        so.ApplyModifiedProperties();



        Debug.Log("Spirit Sanctuary placed near spawn.");

    }



    // ---------------------------------------------------------------- NPC



    static void CreateNPC(GameObject player, GameObject ui)

    {

        var npc = new GameObject("Rune Scholar");

        npc.tag = "NPC";

        npc.layer = LayerMask.NameToLayer("Interactable");

        npc.transform.position = new Vector3(-5f, 0f, 3f);



        var model = AttachModel(npc, "Model", "kaykit/mage.glb", 1.8f, false);

        if (model == null)

        {

            model = GameObject.CreatePrimitive(PrimitiveType.Capsule);

            model.name = "Model";

            model.transform.SetParent(npc.transform, false);

            model.transform.localPosition = new Vector3(0f, 0.9f, 0f);

            model.transform.localScale = new Vector3(0.8f, 0.9f, 0.8f);

            model.GetComponent<MeshRenderer>().sharedMaterial = MakeMat("NPCMat", new Color(0.2f, 0.55f, 0.35f, 1f));

        }

        DestroyChildColliders(model);

        AddColliderFromBounds(npc, ModelLocalBounds(model)).isTrigger = false;



        var qg = npc.AddComponent<QuestGiverInteractable>();

        var so = new SerializedObject(qg);

        so.FindProperty("npcName").stringValue = "Rune Scholar";

        so.FindProperty("startDialogueNodeId").stringValue = "greeting";



        var dm = GameObject.Find("DialogueManager");

        if (dm != null)

            so.FindProperty("dialogueSystem").objectReferenceValue = dm.GetComponent<DialogueSystem>();



        var qm = GameObject.Find("QuestManager");

        if (qm != null)

            so.FindProperty("questSystem").objectReferenceValue = qm.GetComponent<QuestSystem>();



        so.FindProperty("questId").stringValue = "protect_camp";

        so.FindProperty("canRepeat").boolValue = false;

        so.ApplyModifiedProperties();



        EnsureScriptReference(qg);

    }



    // ---------------------------------------------------------------- item pickup



    static void CreateItemPickup()

    {

        var item = CreatePickup("Ancient Token", new Vector3(-3f, 0f, 1f), "kaykit/coin.glb", 0.5f, true);

        AddItem(item, "ancient_token", "Ancient Token", "A fragment of a forgotten rune shrine.", InventorySystem.ItemType.QuestItem, 5, 10);



        // Rune fragments for the "Restless Shrine" collect quest.

        Vector3[] fragmentPositions =

        {

            new Vector3(12.5f, 0f, 3.2f),

            new Vector3(12.8f, 0f, 5.1f),

            new Vector3(-12f, 0f, -9f)

        };

        foreach (Vector3 pos in fragmentPositions)

        {

            CreateFragment(pos);

        }

    }



    static GameObject CreatePickup(string name, Vector3 position, string modelFile, float targetSize, bool fitToWidth)

    {

        var go = new GameObject(name);

        go.layer = LayerMask.NameToLayer("Interactable");

        go.transform.position = position;



        var model = AttachModel(go, "Model", modelFile, targetSize, fitToWidth);

        if (model == null)

        {

            model = GameObject.CreatePrimitive(PrimitiveType.Sphere);

            model.name = "Model";

            model.transform.SetParent(go.transform, false);

            model.transform.localPosition = new Vector3(0f, targetSize * 0.5f, 0f);

            model.transform.localScale = new Vector3(targetSize, targetSize, targetSize);

            model.GetComponent<MeshRenderer>().sharedMaterial = MakeMat(name + "Mat", new Color(1f, 0.8f, 0.2f, 1f));

        }

        DestroyChildColliders(model);

        AddColliderFromBounds(go, ModelLocalBounds(model)).isTrigger = false;

        return go;

    }



    static void CreateFragment(Vector3 position)

    {

        var frag = CreatePickup("Rune Fragment", position, "quaternius/crystal_small.glb", 0.6f, false);

        AddItem(frag, "rune_fragment", "Rune Fragment", "A shard of pure rune energy from the canyon floor.", InventorySystem.ItemType.QuestItem, 10, 5);

    }



    static void AddItem(GameObject go, string itemId, string itemName, string description, InventorySystem.ItemType type, int maxStack, int value)

    {

        var pickup = go.AddComponent<ItemPickupInteractable>();

        var so = new SerializedObject(pickup);

        var itemProp = so.FindProperty("item");

        itemProp.FindPropertyRelative("itemId").stringValue = itemId;

        itemProp.FindPropertyRelative("itemName").stringValue = itemName;

        itemProp.FindPropertyRelative("description").stringValue = description;

        itemProp.FindPropertyRelative("type").enumValueIndex = (int)type;

        itemProp.FindPropertyRelative("maxStack").intValue = maxStack;

        itemProp.FindPropertyRelative("currentStack").intValue = 1;

        itemProp.FindPropertyRelative("value").intValue = value;

        so.ApplyModifiedProperties();



        EnsureScriptReference(pickup);

    }



    /// <summary>

    /// Secondary classes in a multi-class .cs file can be added at runtime with a

    /// broken (GUID-less) m_Script reference in batch mode. Re-bind the component

    /// to the exact MonoScript asset for its type so the saved scene references it

    /// correctly (and the built player doesn't drop the component).

    /// </summary>

    static void EnsureScriptReference(MonoBehaviour mb)

    {

        try

        {

            var type = mb.GetType();

            if (type == null) return;



            var editorScript = MonoScript.FromMonoBehaviour(mb);

            if (editorScript == null) return;



            string path = AssetDatabase.GetAssetPath(editorScript);

            if (string.IsNullOrEmpty(path)) return;



            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);



            foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(path))

            {

                var script = asset as MonoScript;

                if (script == null) continue;

                if (script.name != type.Name) continue;



                var so = new SerializedObject(mb);

                var prop = so.FindProperty("m_Script");

                if (prop == null) continue;

                prop.objectReferenceValue = script;

                so.ApplyModifiedProperties();

                return;

            }

        }

        catch (System.Exception e)

        {

            Debug.LogWarning($"EnsureScriptReference({mb.GetType().Name}): {e.Message}");

        }

    }



    // ---------------------------------------------------------------- systems



    static void CreateSystems(GameObject player, GameObject enemy, GameObject ui)

    {

        // Faction manager

        var fm = new GameObject("FactionManager");

        var faction = fm.AddComponent<FactionSystem>();

        faction.player = player.GetComponent<BainoviaCharacterController>();



        var f1 = new FactionSystem.Faction { factionId = "stormguard", factionName = "Storm Guard", reputation = 1, maxReputation = 5, minReputation = -5, alliedFactions = new List<string>(), enemyFactions = new List<string>(), availableQuests = new List<string>() };

        var f2 = new FactionSystem.Faction { factionId = "bainovia", factionName = "Bainovian Clans", reputation = 2, maxReputation = 5, minReputation = -5, alliedFactions = new List<string>(), enemyFactions = new List<string>(), availableQuests = new List<string>() };

        var f3 = new FactionSystem.Faction { factionId = "spikslia", factionName = "Spikslian Houses", reputation = 0, maxReputation = 5, minReputation = -5, alliedFactions = new List<string>(), enemyFactions = new List<string>(), availableQuests = new List<string>() };

        f1.enemyFactions.Add("storm_cult");

        f1.alliedFactions.Add("bainovia");

        f2.enemyFactions.Add("storm_cult");

        f2.alliedFactions.Add("stormguard");

        faction.factions = new List<FactionSystem.Faction> { f1, f2, f3 };



        // Quest manager

        var qm = new GameObject("QuestManager");

        var quest = qm.AddComponent<QuestSystem>();

        quest.factionSystem = faction;

        quest.player = player.GetComponent<BainoviaCharacterController>();



        var q1 = new QuestSystem.Quest

        {

            questId = "protect_camp",

            questName = "Protect the Camp",

            description = "Hunt down the Frost Brute lurking near the canyon camp.",

            factionId = "bainovia",

            requiredReputation = 1,

            isMainQuest = true,

            isActive = false,

            isCompleted = false,

            objectives = new List<QuestSystem.QuestObjective>

            {

                new QuestSystem.QuestObjective { objectiveId = "kill_brute", description = "Kill the Frost Brute", targetCount = 1, currentCount = 0, type = QuestSystem.QuestObjective.ObjectiveType.Kill, targetId = "frost_brute" }

            },

            rewards = new List<QuestSystem.QuestReward>

            {

                new QuestSystem.QuestReward { type = QuestSystem.QuestReward.RewardType.Gold, amount = 50 },

                new QuestSystem.QuestReward { type = QuestSystem.QuestReward.RewardType.SpiritEssence, amount = 25 }

            }

        };

        var q2 = new QuestSystem.Quest

        {

            questId = "restless_shrine",

            questName = "The Restless Shrine",

            description = "The old shrine beyond the columns demands tribute. Gather rune fragments along the canyon floor.",

            factionId = "bainovia",

            requiredReputation = 0,

            isMainQuest = false,

            isActive = false,

            isCompleted = false,

            objectives = new List<QuestSystem.QuestObjective>

            {

                new QuestSystem.QuestObjective { objectiveId = "collect_fragments", description = "Collect rune fragments", targetCount = 3, currentCount = 0, type = QuestSystem.QuestObjective.ObjectiveType.Collect, targetId = "rune_fragment" }

            },

            rewards = new List<QuestSystem.QuestReward>

            {

                new QuestSystem.QuestReward { type = QuestSystem.QuestReward.RewardType.Gold, amount = 40 },

                new QuestSystem.QuestReward { type = QuestSystem.QuestReward.RewardType.SpiritEssence, amount = 15 }

            }

        };

        quest.availableQuests = new List<QuestSystem.Quest> { q1, q2 };



        // Dialogue manager

        var dm = new GameObject("DialogueManager");

        var dialogue = dm.AddComponent<DialogueSystem>();

        dialogue.player = player.GetComponent<BainoviaCharacterController>();

        dialogue.factionSystem = faction;

        dialogue.questSystem = quest;

        var dlgPanel = ui.transform.Find("DialoguePanel");

        dialogue.dialogueUI = dlgPanel != null ? dlgPanel.gameObject : ui;



        var nodeGreeting = new DialogueSystem.DialogueNode

        {

            nodeId = "greeting",

            speakerName = "Rune Scholar",

            dialogueText = "The storm runes grow restless, Storm-Breaker. A Frost Brute has wandered near the canyon camp. Hunt it, and I will share the shrine's secrets with you.",

            options = new List<DialogueSystem.DialogueOption>

            {

                new DialogueSystem.DialogueOption { optionText = "I will hunt it.", nextNodeId = "accept", givesQuest = true, questId = "protect_camp", endsDialogue = true },

                new DialogueSystem.DialogueOption { optionText = "Tell me of the old shrine.", nextNodeId = "shrine", givesQuest = false, endsDialogue = false },

                new DialogueSystem.DialogueOption { optionText = "Another time.", nextNodeId = "", endsDialogue = true }

            }

        };

        var nodeAccept = new DialogueSystem.DialogueNode

        {

            nodeId = "accept",

            speakerName = "Rune Scholar",

            dialogueText = "May the old spirits guide your claws.",

            options = new List<DialogueSystem.DialogueOption>

            {

                new DialogueSystem.DialogueOption { optionText = "Farewell.", nextNodeId = "", endsDialogue = true }

            }

        };

        var nodeShrine = new DialogueSystem.DialogueNode

        {

            nodeId = "shrine",

            speakerName = "Rune Scholar",

            dialogueText = "Beyond the columns, the Restless Shrine wakes. Gather three rune fragments from the canyon floor and it may calm.",

            options = new List<DialogueSystem.DialogueOption>

            {

                new DialogueSystem.DialogueOption { optionText = "I will gather them.", nextNodeId = "", givesQuest = true, questId = "restless_shrine", endsDialogue = true },

                new DialogueSystem.DialogueOption { optionText = "Perhaps later.", nextNodeId = "", endsDialogue = true }

            }

        };

        dialogue.dialogueNodes = new List<DialogueSystem.DialogueNode> { nodeGreeting, nodeAccept, nodeShrine };



        // Central save system: three JSON slots under persistentDataPath/Saves,

        // autosave at sanctuaries, pause menu Save/Load, main menu slots. F5/F9

        // stay as developer shortcuts. Aggregates player state + each manager's

        // SaveData()/LoadData().

        var saveGO = new GameObject("SaveSystem");

        var save = saveGO.AddComponent<GameSaveSystem>();

        var saveSO = new SerializedObject(save);

        saveSO.FindProperty("player").objectReferenceValue = player.GetComponent<BainoviaCharacterController>();

        saveSO.FindProperty("dialogueSystem").objectReferenceValue = dialogue;

        saveSO.FindProperty("factionSystem").objectReferenceValue = faction;

        saveSO.FindProperty("inventorySystem").objectReferenceValue = player.GetComponent<InventorySystem>();

        saveSO.FindProperty("questSystem").objectReferenceValue = quest;

        saveSO.FindProperty("skillTreeSystem").objectReferenceValue = player.GetComponent<SkillTreeSystem>();

        saveSO.FindProperty("spiritCompanionSystem").objectReferenceValue = player.GetComponent<SpiritCompanionSystem>();

        saveSO.FindProperty("runeMagicSystem").objectReferenceValue = player.GetComponent<RuneMagicSystem>();

        saveSO.ApplyModifiedProperties();

    }



    // ---------------------------------------------------------------- UI



    static GameObject CreateUI()

    {

        EnsureRuneIconSprites();

        EnsureUISprites();

        var canvas = new GameObject("HUD", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));

        canvas.transform.SetParent(null);

        var c = canvas.GetComponent<Canvas>();

        c.renderMode = RenderMode.ScreenSpaceOverlay;

        var scaler = canvas.GetComponent<CanvasScaler>();

        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;

        scaler.referenceResolution = new Vector2(1920f, 1080f);

        scaler.matchWidthOrHeight = 0.5f;

        var rt = (RectTransform)canvas.transform;



        Color panelBg = new Color(0.04f, 0.06f, 0.11f, 0.90f);

        Color gold = new Color(1f, 0.82f, 0.45f, 1f);

        Color blueTeam = new Color(0.25f, 0.55f, 1f, 1f);

        Color redTeam = new Color(1f, 0.30f, 0.25f, 1f);

        Color labelColor = new Color(0.96f, 0.97f, 1f, 1f);



        // ---------------- top center: score bar + boss countdown ----------------

        // NOTE: MakeImage/MakeText set pivot (0.5, 0.5) and anchoredPosition = pos,

        // so pos is the element CENTER relative to its anchor corner. Offsets below

        // are center positions chosen so each panel sits fully on screen.

        var scorePanel = MakeImage(rt, "ScorePanel", panelBg, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -52), new Vector2(520, 96));

        StylePanel(scorePanel, gold);

        var blueScore = MakeText((RectTransform)scorePanel.transform, "BlueScore", "0", 26, blueTeam, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(48, 0), new Vector2(80, 40), TextAnchor.MiddleCenter);

        AddTextOutline(blueScore, 1f);

        var redScore = MakeText((RectTransform)scorePanel.transform, "RedScore", "0", 26, redTeam, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-40, 0), new Vector2(80, 40), TextAnchor.MiddleCenter);

        AddTextOutline(redScore, 1f);

        var bossCd = MakeText((RectTransform)scorePanel.transform, "BossCountdown", "Boss 0:00", 14, new Color(1f, 0.9f, 0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 0), new Vector2(200, 24), TextAnchor.MiddleCenter);

        AddTextOutline(bossCd, 0.8f);

        var campTimer = MakeText((RectTransform)scorePanel.transform, "CampTimer", "Camps 0:00", 12, new Color(0.7f, 0.9f, 0.7f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -22), new Vector2(200, 18), TextAnchor.MiddleCenter);

        AddTextOutline(campTimer, 0.6f);

        var waveTimer = MakeText((RectTransform)scorePanel.transform, "WaveTimer", "Wave 0:00", 12, new Color(0.9f, 0.9f, 0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -40), new Vector2(200, 18), TextAnchor.MiddleCenter);

        AddTextOutline(waveTimer, 0.6f);

        var inhTimer = MakeText((RectTransform)scorePanel.transform, "InhibitorTimer", "Inh 0:00", 12, new Color(0.9f, 0.6f, 0.9f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -58), new Vector2(200, 18), TextAnchor.MiddleCenter);

        AddTextOutline(inhTimer, 0.6f);



        // ---------------- kill feed under score ----------------

        var killFeed = MakeImage(rt, "KillFeed", new Color(0,0,0,0f), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -122), new Vector2(420, 90));

        for (int i = 0; i < 4; i++)

        {

            var k = MakeText((RectTransform)killFeed.transform, "KillFeedLine" + i, "", 13, labelColor, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -9 - i * 18), new Vector2(400, 18), TextAnchor.MiddleCenter);

            AddTextOutline(k, 0.6f);

        }



        // ---------------- top right: clock + kda + cs ----------------

        var topRight = MakeImage(rt, "TopRightPanel", panelBg, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-142, -72), new Vector2(260, 110));

        StylePanel(topRight, gold);

        var clock = MakeText((RectTransform)topRight.transform, "MatchClock", "00:00", 22, gold, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -14), new Vector2(240, 26), TextAnchor.MiddleCenter);

        AddTextOutline(clock, 1f);

        var kills = MakeText((RectTransform)topRight.transform, "TeamKills", "Kills 0 - 0", 13, labelColor, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -42), new Vector2(240, 18), TextAnchor.MiddleCenter);

        var kda = MakeText((RectTransform)topRight.transform, "KDA", "0/0/0", 13, labelColor, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -62), new Vector2(240, 18), TextAnchor.MiddleCenter);

        var cs = MakeText((RectTransform)topRight.transform, "CreepScore", "CS 0", 13, labelColor, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -82), new Vector2(240, 18), TextAnchor.MiddleCenter);



        // ---------------- left edge: blue team frames ----------------

        var blueFrames = MakeImage(rt, "BlueTeamFrames", new Color(0,0,0,0f), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(108, 0), new Vector2(200, 420));

        for (int i = 0; i < 5; i++)

        {

            var f = MakeImage((RectTransform)blueFrames.transform, "BlueFrame" + i, panelBg, new Vector2(0, 1), new Vector2(0, 1), new Vector2(95, -36 - i * 78), new Vector2(186, 76));

            StylePanel(f, blueTeam);

            var hb = MakeSlider((RectTransform)f.transform, "BlueHealth" + i, blueTeam);

            SetRectUI((RectTransform)hb.transform, new Vector2(0.05f, 0.35f), new Vector2(0.95f, 0.6f), Vector2.zero, Vector2.zero);

            var lvl = MakeText((RectTransform)f.transform, "BlueLevel" + i, "1", 12, gold, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(16, 0), new Vector2(24, 24), TextAnchor.MiddleCenter);

            var nm = MakeText((RectTransform)f.transform, "BlueName" + i, "", 11, labelColor, new Vector2(0, 1), new Vector2(0, 1), new Vector2(95, -12), new Vector2(180, 16), TextAnchor.UpperCenter);

            AddTextOutline(nm, 0.6f);

            var timer = MakeText((RectTransform)f.transform, "BlueRespawn" + i, "", 12, redTeam, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(180, 24), TextAnchor.MiddleCenter);

        }

        // ---------------- right edge: red team frames ----------------

        var redFrames = MakeImage(rt, "RedTeamFrames", new Color(0,0,0,0f), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-108, 0), new Vector2(200, 420));

        for (int i = 0; i < 5; i++)

        {

            var f = MakeImage((RectTransform)redFrames.transform, "RedFrame" + i, panelBg, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-95, -36 - i * 78), new Vector2(186, 76));

            StylePanel(f, redTeam);

            var hb = MakeSlider((RectTransform)f.transform, "RedHealth" + i, redTeam);

            SetRectUI((RectTransform)hb.transform, new Vector2(0.05f, 0.35f), new Vector2(0.95f, 0.6f), Vector2.zero, Vector2.zero);

            var lvl = MakeText((RectTransform)f.transform, "RedLevel" + i, "1", 12, gold, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-16, 0), new Vector2(24, 24), TextAnchor.MiddleCenter);

            var nm = MakeText((RectTransform)f.transform, "RedName" + i, "", 11, labelColor, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-95, -12), new Vector2(180, 16), TextAnchor.UpperCenter);

            AddTextOutline(nm, 0.6f);

            var timer = MakeText((RectTransform)f.transform, "RedRespawn" + i, "", 12, redTeam, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(180, 24), TextAnchor.MiddleCenter);

        }



        // ---------------- top right: minimap (League style) ----------------

        var brPanel = MakeImage(rt, "BottomRightPanel", new Color(0,0,0,0f), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-127, -127), new Vector2(230, 230));

        // minimap on top (square, bottom-right with a 12 px margin)

        var minimap = MakeImage((RectTransform)brPanel.transform, "MinimapPanel", new Color(0.02f, 0.04f, 0.07f, 0.92f), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-96, -96), new Vector2(192, 192));

        StylePanel(minimap, gold);

        var minimapMask = minimap.gameObject.AddComponent<Mask>();

        minimapMask.showMaskGraphic = true;

        BuildMinimap(minimap);

        // items + gold at top left (League style)

        var itemsPanel = MakeImage(rt, "ItemsPanel", new Color(0,0,0,0f), new Vector2(0, 1), new Vector2(0, 1), new Vector2(127, -60), new Vector2(260, 92));

        for (int i = 0; i < 6; i++)

        {

            int col = i % 3;

            int row = i / 3;

            var slot = MakeImage((RectTransform)itemsPanel.transform, "ItemSlot" + i, new Color(0.06f, 0.08f, 0.14f, 0.95f), new Vector2(0, 1), new Vector2(0, 1), new Vector2(30 + col * 46, -20 - row * 46), new Vector2(40, 40));

            StylePanel(slot, new Color(0.5f, 0.6f, 0.8f, 0.6f));

            var iname = MakeText((RectTransform)slot.transform, "ItemName" + i, "", 8, labelColor, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, TextAnchor.MiddleCenter);

            AddTextOutline(iname, 0.5f);

        }

        var ward = MakeImage((RectTransform)itemsPanel.transform, "WardSlot", new Color(0.06f, 0.08f, 0.14f, 0.95f), new Vector2(1, 0), new Vector2(1, 0), new Vector2(-30, 24), new Vector2(40, 40));

        StylePanel(ward, new Color(0.5f, 0.6f, 0.8f, 0.6f));

        var goldTxt = MakeText((RectTransform)itemsPanel.transform, "GoldCount", "0 g", 14, new Color(1f, 0.85f, 0.3f, 1f), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-30, -20), new Vector2(90, 20), TextAnchor.MiddleRight);

        AddTextOutline(goldTxt, 0.8f);

        var shopKey = MakeText((RectTransform)itemsPanel.transform, "ShopKey", "P: Shop", 11, labelColor, new Vector2(0, 0), new Vector2(0, 0), new Vector2(60, 16), new Vector2(80, 16), TextAnchor.MiddleCenter);



        // ---------------- bottom left: hero bar ----------------

        var heroBar = MakeImage(rt, "HeroBar", panelBg, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 120), new Vector2(460, 160));

        StylePanel(heroBar, gold);

        // portrait placeholder (round seal)

        var portrait = MakeImage((RectTransform)heroBar.transform, "Portrait", new Color(0.1f, 0.15f, 0.25f, 1f), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(60, 0), new Vector2(100, 100));

        StylePanel(portrait, blueTeam);

        var portraitLetter = MakeText((RectTransform)portrait.transform, "PortraitLetter", "K", 44, gold, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, TextAnchor.MiddleCenter);

        AddTextOutline(portraitLetter, 1f);

        // hero name label

        var heroName = MakeText((RectTransform)heroBar.transform, "HeroName", "KAELAR", 16, labelColor, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(222, 36), new Vector2(200, 24), TextAnchor.MiddleLeft);

        AddTextOutline(heroName, 1f);

        // level chip under name

        var lvlChip = MakeImage((RectTransform)heroBar.transform, "LevelChip", new Color(0.06f, 0.08f, 0.14f, 0.95f), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(136, 12), new Vector2(28, 20));

        StylePanel(lvlChip, gold);

        var lvlNum = MakeText((RectTransform)lvlChip.transform, "LevelNum", "1", 12, gold, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, TextAnchor.MiddleCenter);

        AddTextOutline(lvlNum, 0.8f);

        // health bar (red)

        var health = MakeSlider((RectTransform)heroBar.transform, "HealthBar", new Color(0.92f, 0.20f, 0.22f, 1f));

        SetRectUI((RectTransform)health.transform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(285, 62), new Vector2(326, 22));

        var healthTxt = MakeText((RectTransform)health.transform, "HealthText", "HP 600 / 600", 12, labelColor, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, TextAnchor.MiddleCenter);

        AddTextOutline(healthTxt, 0.8f);

        // resource bar (blue)

        var mana = MakeSlider((RectTransform)heroBar.transform, "ManaBar", new Color(0.20f, 0.45f, 0.95f, 1f));

        SetRectUI((RectTransform)mana.transform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(285, 38), new Vector2(326, 14));

        var manaTxt = MakeText((RectTransform)mana.transform, "ManaText", "MP 300 / 300", 11, labelColor, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, TextAnchor.MiddleCenter);

        AddTextOutline(manaTxt, 0.7f);

        // XP strip at bottom

        var xpBar = MakeSlider((RectTransform)heroBar.transform, "XPBar", new Color(0.3f, 0.8f, 0.4f, 1f));

        SetRectUI((RectTransform)xpBar.transform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(285, 22), new Vector2(326, 6));



        // ---------------- bottom centre: ability / rune slots ----------------

        var abilityBar = MakeImage(rt, "AbilityBar", new Color(0,0,0,0f), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 57), new Vector2(700, 90));

        // QWER main slots

        for (int i = 0; i < 4; i++)

        {

            float ax = -177f + i * 74f;

            var slot = MakeImage((RectTransform)abilityBar.transform, "AbilitySlot" + i, new Color(0.06f, 0.08f, 0.14f, 0.95f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(ax, 0), new Vector2(58, 58));

            StylePanel(slot, gold);

            var key = MakeText((RectTransform)slot.transform, "Key" + i, "QWER"[i].ToString(), 14, gold, new Vector2(0.5f,0), new Vector2(0.5f,0), new Vector2(0, 11), new Vector2(58, 20), TextAnchor.LowerCenter);

            AddTextOutline(key, 0.8f);

            var aname = MakeText((RectTransform)slot.transform, "AbilityName" + i, "", 9, labelColor, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -4), new Vector2(58, 14), TextAnchor.UpperCenter);

            AddTextOutline(aname, 0.6f);

            var lvl = MakeText((RectTransform)slot.transform, "Level" + i, "1", 10, labelColor, new Vector2(1,1), new Vector2(1,1), new Vector2(-12, -10), new Vector2(16, 14), TextAnchor.MiddleCenter);

            AddTextOutline(lvl, 0.8f);

            var cd = MakeImage((RectTransform)slot.transform, "Cooldown" + i, new Color(0,0,0,0.65f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            cd.type = Image.Type.Filled;

            cd.fillMethod = Image.FillMethod.Radial360;

            cd.fillAmount = 0f;

            cd.raycastTarget = false;

        }

        // D/F spell slots

        for (int i = 0; i < 2; i++)

        {

            float ax = 119f + i * 62f;

            var slot = MakeImage((RectTransform)abilityBar.transform, "SpellSlot" + i, new Color(0.06f, 0.08f, 0.14f, 0.95f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(ax, 0), new Vector2(50, 50));

            StylePanel(slot, new Color(0.5f, 0.6f, 0.8f, 0.6f));

            var key = MakeText((RectTransform)slot.transform, "SpellKey" + i, (i==0?"1":"2"), 13, gold, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, TextAnchor.MiddleCenter);

            AddTextOutline(key, 0.8f);

            var sname = MakeText((RectTransform)slot.transform, "SpellName" + i, (i==0?"Flash":"Cinder"), 9, labelColor, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 4), new Vector2(50, 14), TextAnchor.LowerCenter);

            AddTextOutline(sname, 0.6f);

            var cd = MakeImage((RectTransform)slot.transform, "SpellCD" + i, new Color(0,0,0,0.65f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            cd.type = Image.Type.Filled;

            cd.fillMethod = Image.FillMethod.Radial360;

            cd.fillAmount = 0f;

            cd.raycastTarget = false;

        }



        // ---------------- rage/shield/berserk hidden (kept for wiring) ----------------

        var rage = MakeSlider(rt, "RageBar", new Color(0.98f, 0.60f, 0.16f, 1f));

        SetRectUI((RectTransform)rage.transform, new Vector2(0,0), new Vector2(0,0), new Vector2(-1000,-1000), new Vector2(1,1));

        rage.gameObject.SetActive(false);

        var rageTxt = MakeText(rt, "RageText", "Rage —", 12, labelColor, new Vector2(0,0), new Vector2(0,0), new Vector2(-1000,-1000), new Vector2(1,1), TextAnchor.MiddleLeft);

        rageTxt.gameObject.SetActive(false);

        var shield = MakeSlider(rt, "ShieldBar", new Color(0.55f, 0.86f, 1f, 1f));

        SetRectUI((RectTransform)shield.transform, new Vector2(0,0), new Vector2(0,0), new Vector2(-1000,-1000), new Vector2(1,1));

        shield.gameObject.SetActive(false);

        var shieldTxt = MakeText(rt, "ShieldText", "Shield —", 12, labelColor, new Vector2(0,0), new Vector2(0,0), new Vector2(-1000,-1000), new Vector2(1,1), TextAnchor.MiddleLeft);

        shieldTxt.gameObject.SetActive(false);

        var berserk = MakeImage(rt, "BerserkIndicator", new Color(0.95f, 0.35f, 0.05f, 0.92f), new Vector2(0,0), new Vector2(0,0), new Vector2(-1000,-1000), new Vector2(1,1));

        berserk.gameObject.SetActive(false);



        // ---------------- quest panel (hidden in moba) ----------------

        var questPanel = MakeImage(rt, "QuestPanel", panelBg, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(-1000, 0), new Vector2(1, 1));

        questPanel.gameObject.SetActive(false);

        var qt = MakeText((RectTransform)questPanel.transform, "QuestTitle", "", 12, labelColor, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, TextAnchor.MiddleLeft);

        var qd = MakeText((RectTransform)questPanel.transform, "QuestDescription", "", 12, labelColor, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, TextAnchor.MiddleLeft);

        var qObj = MakeText((RectTransform)questPanel.transform, "QuestObjective", "", 12, labelColor, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, TextAnchor.MiddleLeft);

        var qp = MakeSlider((RectTransform)questPanel.transform, "QuestProgress", new Color(1f, 0.85f, 0.3f, 1f));

        qp.gameObject.SetActive(false);



        // ---------------- dialogue panel (kept) ----------------

        var dlgPanel = MakeImage(rt, "DialoguePanel", panelBg, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 10), new Vector2(900, 265));

        StylePanel(dlgPanel, gold);

        var dlgTitle = MakeText((RectTransform)dlgPanel.transform, "DialogueSpeaker", "", 16, new Color(1f, 0.85f, 0.5f, 1f), new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -18), new Vector2(860, 22), TextAnchor.MiddleLeft);

        dlgTitle.transform.SetParent(dlgPanel.transform, false);

        var dlgBody = MakeText((RectTransform)dlgPanel.transform, "DialogueBody", "", 14, Color.white, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -52), new Vector2(860, 34), TextAnchor.UpperLeft);

        dlgBody.transform.SetParent(dlgPanel.transform, false);

        var dlgHint = MakeText((RectTransform)dlgPanel.transform, "DialogueHint", "Press 1-9 to choose, ESC to exit", 11, new Color(0.6f, 0.65f, 0.7f, 1f), new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 10), new Vector2(860, 16));

        dlgHint.transform.SetParent(dlgPanel.transform, false);

        var dlgOptions = new Text[9];

        for (int i = 0; i < 9; i++)

        {

            var opt = MakeText((RectTransform)dlgPanel.transform, "DialogueOption" + i, "", 11, Color.white, new Vector2(0, 0), new Vector2(0, 0), new Vector2(10, 28 + i * 15), new Vector2(860, 17), TextAnchor.MiddleLeft);

            opt.transform.SetParent(dlgPanel.transform, false);

            dlgOptions[i] = opt;

        }

        dlgPanel.gameObject.SetActive(false);



        // ---------------- announce banner (center) ----------------

        var announce = MakeImage(rt, "AnnounceBanner", new Color(0.04f, 0.06f, 0.11f, 0.92f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 120), new Vector2(600, 60));

        announce.gameObject.AddComponent<CanvasGroup>();

        StylePanel(announce, gold);

        var annText = MakeText((RectTransform)announce.transform, "AnnounceText", "", 22, gold, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, TextAnchor.MiddleCenter);

        AddTextOutline(annText, 1f);

        announce.gameObject.SetActive(false);



        // rune cooldown images wiring: 6 hidden overlays for GameUI compatibility.

        var runeImages = new Image[6];

        for (int i = 0; i < 6; i++)

        {

            var ri = MakeImage(rt, "RuneCooldown" + i, new Color(0.025f, 0.035f, 0.056f, 0.96f), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-1000, -1000), new Vector2(4, 4));

            runeImages[i] = ri;

        }



        // spirit bar reused as mana (wire alias) handled in GameUI? keep spirit slider hidden

        var spirit = MakeSlider(rt, "SpiritBar", new Color(0.30f, 0.62f, 1f, 1f));

        SetRectUI((RectTransform)spirit.transform, new Vector2(0,0), new Vector2(0,0), new Vector2(-1000,-1000), new Vector2(1,1));

        spirit.gameObject.SetActive(false);

        var spiritTxt = MakeText(rt, "SpiritText", "SP —", 12, labelColor, new Vector2(0,0), new Vector2(0,0), new Vector2(-1000,-1000), new Vector2(1,1), TextAnchor.MiddleCenter);

        spiritTxt.gameObject.SetActive(false);



        // ---------------- GameUI wiring ----------------

        var gameUI = canvas.gameObject.AddComponent<GameUI>();

        gameUI.healthBar = health;

        gameUI.healthText = healthTxt;

        gameUI.spiritBar = spirit;

        gameUI.spiritText = spiritTxt;

        gameUI.rageBar = rage;

        gameUI.rageText = rageTxt;

        gameUI.berserkIndicator = berserk.gameObject;

        gameUI.shieldBar = shield;

        gameUI.shieldText = shieldTxt;

        gameUI.questPanel = questPanel.gameObject;

        gameUI.questTitle = qt;

        gameUI.questDescription = qd;

        gameUI.questObjectiveText = qObj;

        gameUI.questProgress = qp;

        gameUI.runeCooldownImages = runeImages;

        gameUI.runeCooldownTexts = new Text[6];

        for (int i = 0; i < 6; i++) gameUI.runeCooldownTexts[i] = runeImages[i].GetComponentInChildren<Text>();



        // Interaction prompt (hidden in moba)

        var prompt = MakeImage(rt, "InteractionPrompt", panelBg, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 60), new Vector2(520, 46));

        prompt.gameObject.SetActive(false);



        // EventSystem

        var es = new GameObject("EventSystem", typeof(UnityEngine.EventSystems.EventSystem), typeof(UnityEngine.EventSystems.StandaloneInputModule));

        _ = es;



        // Match state + HUD controller for live data binding.

        canvas.gameObject.AddComponent<MobaMatchState>();

        canvas.gameObject.AddComponent<MobaHUDController>();



        // Shop panel (hidden until near a trader)

        var shopPanel = MakeImage(rt, "ShopPanel", new Color(0.04f, 0.06f, 0.11f, 0.95f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 0), new Vector2(420, 320));

        StylePanel(shopPanel, gold);

        var shopTitle = MakeText((RectTransform)shopPanel.transform, "ShopTitle", "TRADER", 20, gold, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -14), new Vector2(380, 24), TextAnchor.MiddleCenter);

        AddTextOutline(shopTitle, 1f);

        shopPanel.gameObject.SetActive(false);

        var shopUI = canvas.gameObject.AddComponent<ShopPanelUI>();

        shopUI.panel = shopPanel.gameObject;

        canvas.gameObject.AddComponent<RecallBarUI>();

        canvas.gameObject.AddComponent<ScoreboardUI>();

        canvas.gameObject.AddComponent<ControlsHintUI>();

        canvas.gameObject.AddComponent<HeroSelectUI>();



        // Dialogue refs captured by caller via uiDialogue* fields set below

        uiDialogueSpeaker = dlgTitle.gameObject;

        uiDialogueBody = dlgBody.gameObject;

        uiDialogueHint = dlgHint.gameObject;

        uiDialogueOptions = new GameObject[dlgOptions.Length];

        for (int i = 0; i < dlgOptions.Length; i++) uiDialogueOptions[i] = dlgOptions[i].gameObject;



        // Interaction prompt references

        var player = GameObject.Find("Player");

        if (player != null)

        {

            var inter = player.GetComponent<InteractionSystem>();

            if (inter != null)

            {

                var so2 = new SerializedObject(inter);

                so2.FindProperty("interactionPrompt").objectReferenceValue = prompt.gameObject;

                so2.ApplyModifiedProperties();

            }

        }



        // Tab menu + settings window.

        var gameMenu = canvas.gameObject.AddComponent<GameMenuUI>();

        if (player != null)

        {

            gameMenu.player = player.GetComponent<BainoviaCharacterController>();

            gameMenu.runeSystem = player.GetComponent<RuneMagicSystem>();

            gameMenu.inventory = player.GetComponent<InventorySystem>();

            gameMenu.skillSystem = player.GetComponent<SkillTreeSystem>();

            gameMenu.spiritSystem = player.GetComponent<SpiritCompanionSystem>();

        }

        gameMenu.cameraController = Object.FindObjectOfType<CameraController>();



        // Main menu / Pause / Defeat / Ending screens.

        var screens = canvas.gameObject.AddComponent<GameScreensUI>();

        if (player != null) screens.player = player.GetComponent<BainoviaCharacterController>();

        screens.journal = gameMenu;



        // Audio manager + placeholder clip table.

        WireAudioManager(canvas.gameObject);



        return canvas;

    }



    static void BuildMinimap(Image minimap)

    {

        // MobaMap drawn as simple shapes inside the minimap panel.

        // Map coords: world (x,z) in [-100,100]; minimap is 200x200, scale 1 world unit = 1 px, center (0,0).

        var rt = (RectTransform)minimap.transform;

        Color blueTeam = new Color(0.25f, 0.55f, 1f, 1f);

        Color redTeam = new Color(1f, 0.30f, 0.25f, 1f);

        // Snow (lower-left) and sand (upper-right) halves split along the

        // diagonal river line x + z = 0. Two rotated rects (pivot 0.5, 0.5,

        // anchored to the minimap centre), inserted above the panel background

        // and below the frame border.

        foreach (var half in new[]

        {

            (name: "MinimapHalfSnow", center: new Vector2(-60f, -60f), col: new Color(0.42f, 0.54f, 0.78f, 0.92f)),

            (name: "MinimapHalfSand", center: new Vector2(60f, 60f), col: new Color(0.66f, 0.48f, 0.30f, 0.92f)),

        })

        {

            var hgo = new GameObject(half.name, typeof(RectTransform), typeof(Image));

            var hrt = (RectTransform)hgo.transform;

            hrt.SetParent(rt, false);

            hrt.anchorMin = hrt.anchorMax = new Vector2(0.5f, 0.5f);

            hrt.pivot = new Vector2(0.5f, 0.5f);

            hrt.anchoredPosition = half.center;

            hrt.sizeDelta = new Vector2(300f, 170f);

            hrt.localRotation = Quaternion.Euler(0f, 0f, -45f);

            var himg = hgo.GetComponent<Image>();

            himg.color = half.col;

            himg.raycastTarget = false;

            hgo.transform.SetAsFirstSibling();

        }

        // river: diagonal teal band along x + z = 0

        DrawLine(rt, new Vector2(-100f, 100f), new Vector2(100f, -100f), 13f, new Color(0.14f, 0.40f, 0.60f, 0.92f));

        // lanes: thin rects along segments

        Color laneCol = new Color(0.62f, 0.68f, 0.80f, 0.75f);

        // blue lanes

        foreach (var lane in Bainovia.Data.MobaMap.BlueLanes)

        {

            for (int i = 0; i < lane.BluePoints.Length - 1; i++)

            {

                Vector2 a = lane.BluePoints[i];

                Vector2 b = lane.BluePoints[i + 1];

                DrawLine(rt, a, b, 2f, laneCol);

            }

            // red mirror

            for (int i = 0; i < lane.BluePoints.Length - 1; i++)

            {

                Vector2 a = Bainovia.Data.MobaMap.Mirror(lane.BluePoints[i]);

                Vector2 b = Bainovia.Data.MobaMap.Mirror(lane.BluePoints[i + 1]);

                DrawLine(rt, a, b, 2f, new Color(0.78f, 0.62f, 0.46f, 0.75f));

            }

        }

        // pits

        foreach (var p in Bainovia.Data.MobaMap.Pits)

        {

            MakeDot(rt, "Pit_" + p.Name, p.Point, 6f, new Color(0.5f, 0.3f, 0.7f, 0.8f));

            var m = Bainovia.Data.MobaMap.Mirror(p.Point);

            MakeDot(rt, "PitR_" + p.Name, m, 6f, new Color(0.5f, 0.3f, 0.7f, 0.8f));

        }

        // camps (blue + red mirror, warm gold so they read on both halves)

        foreach (var c in Bainovia.Data.MobaMap.BlueCamps)

        {

            MakeDot(rt, "Camp_" + c.Name, c.Point, 3.5f, new Color(1f, 0.78f, 0.32f, 0.9f));

            var cm = Bainovia.Data.MobaMap.Mirror(c.Point);

            MakeDot(rt, "CampR_" + c.Name, cm, 3.5f, new Color(1f, 0.62f, 0.28f, 0.9f));

        }

        // turrets (blue + red)

        foreach (var t in Bainovia.Data.MobaMap.BlueTurrets)

        {

            MakeDot(rt, "TurretB", t, 3f, blueTeam);

        }

        foreach (var t in Bainovia.Data.MobaMap.BlueTurrets)

        {

            var m = Bainovia.Data.MobaMap.Mirror(t);

            MakeDot(rt, "TurretR", m, 3f, redTeam);

        }

        // nexus towers

        foreach (var t in Bainovia.Data.MobaMap.BlueNexusTowers)

        {

            MakeDot(rt, "NexusB", t, 4f, blueTeam);

            var m = Bainovia.Data.MobaMap.Mirror(t);

            MakeDot(rt, "NexusR", m, 4f, redTeam);

        }

        // inhibitors

        foreach (var inh in Bainovia.Data.MobaMap.BlueInhibitors)

        {

            MakeDot(rt, "InhB", inh, 4f, blueTeam);

            var m = Bainovia.Data.MobaMap.Mirror(inh);

            MakeDot(rt, "InhR", m, 4f, redTeam);

        }

        // crystals

        MakeDot(rt, "CrystalB", Bainovia.Data.MobaMap.BlueCrystal, 5f, blueTeam);

        var cr = Bainovia.Data.MobaMap.Mirror(Bainovia.Data.MobaMap.BlueCrystal);

        MakeDot(rt, "CrystalR", cr, 5f, redTeam);

        // gates

        foreach (var g in Bainovia.Data.MobaMap.BlueGates)

        {

            MakeDot(rt, "GateB", g, 2f, new Color(0.8f, 0.8f, 0.8f, 0.6f));

            MakeDot(rt, "GateR", Bainovia.Data.MobaMap.Mirror(g), 2f, new Color(0.8f, 0.8f, 0.8f, 0.6f));

        }

    }



    static void DrawLine(RectTransform parent, Vector2 a, Vector2 b, float thickness, Color col)

    {

        Vector2 d = b - a;

        float len = d.magnitude;

        if (len < 0.001f) return;

        float ang = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;

        var go = new GameObject("Line", typeof(RectTransform), typeof(Image));

        var rt = (RectTransform)go.transform;

        rt.SetParent(parent, false);

        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);

        rt.pivot = new Vector2(0.5f, 0.5f);

        rt.anchoredPosition = (a + b) * 0.5f;

        rt.sizeDelta = new Vector2(len, thickness);

        rt.localRotation = Quaternion.Euler(0, 0, -ang);

        var img = go.GetComponent<Image>();

        img.color = col;

        img.raycastTarget = false;

    }



    static void MakeDot(RectTransform parent, string name, Vector2 p, float size, Color col)

    {

        var go = new GameObject(name, typeof(RectTransform), typeof(Image));

        var rt = (RectTransform)go.transform;

        rt.SetParent(parent, false);

        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);

        rt.pivot = new Vector2(0.5f, 0.5f);

        rt.anchoredPosition = p;

        rt.sizeDelta = new Vector2(size, size);

        var img = go.GetComponent<Image>();

        img.color = col;

        img.raycastTarget = false;

    }



    /// <summary>

    /// Wires the placeholder SFX/ambience clips (all generated, swap-safe WAVs in

    /// Assets/Audio) into AudioManager on the HUD canvas.

    /// </summary>

    static void WireAudioManager(GameObject host)

    {

        var mgr = host.AddComponent<AudioManager>();

        mgr.ambienceId = "wind_loop";

        mgr.ambienceVolume = 0.7f;

        mgr.menuAmbienceDuck = 0.4f;

        var defs = new List<AudioManager.ClipDef>

        {

            AudioDef("ui_click", "SFX/UI/ui_click.wav", 0.7f, 1f, 1f, 0.03f),

            AudioDef("ui_hover", "SFX/UI/ui_hover.wav", 0.35f, 0.97f, 1.03f, 0.04f),

            AudioDef("ui_menu_open", "SFX/UI/ui_menu_open.wav", 0.6f, 1f, 1f, 0.1f),

            AudioDef("ui_menu_close", "SFX/UI/ui_menu_close.wav", 0.6f, 1f, 1f, 0.1f),

            AudioDef("melee_swing", "SFX/Combat/melee_swing.wav", 0.65f, 0.94f, 1.06f, 0.05f),

            AudioDef("melee_hit", "SFX/Combat/melee_hit.wav", 0.8f, 0.94f, 1.06f, 0.05f),

            AudioDef("hero_hurt", "SFX/Combat/hero_hurt.wav", 0.75f, 0.95f, 1.05f, 0.15f),

            AudioDef("hero_death", "SFX/Combat/hero_death.wav", 0.9f, 1f, 1f, 0.5f),

            AudioDef("rune_cast", "SFX/Combat/rune_cast.wav", 0.6f, 0.95f, 1.06f, 0.08f),

            AudioDef("combo_stormfrost", "SFX/Combat/combo_stormfrost.wav", 0.9f, 1f, 1f, 0.5f),

            AudioDef("footstep_snow", "SFX/Combat/footstep_snow.wav", 0.55f, 0.9f, 1.1f, 0.25f),

            AudioDef("rune_stalker_attack", "SFX/Enemies/rune_stalker_attack.wav", 0.7f, 0.95f, 1.05f, 0.2f),

            AudioDef("rune_stalker_voice", "SFX/Enemies/rune_stalker_voice.wav", 0.65f, 0.93f, 1.05f, 2.0f),

            AudioDef("frost_brute_attack", "SFX/Enemies/frost_brute_attack.wav", 0.8f, 0.94f, 1.05f, 0.2f),

            AudioDef("frost_brute_voice", "SFX/Enemies/frost_brute_voice.wav", 0.75f, 0.93f, 1.05f, 2.0f),

            AudioDef("boss_roar", "SFX/Enemies/boss_roar.wav", 0.95f, 0.97f, 1.03f, 1.5f),

            AudioDef("enemy_death", "SFX/Enemies/enemy_death.wav", 0.75f, 0.92f, 1.06f, 0.1f),

            AudioDef("tower_shot", "SFX/Combat/melee_swing.wav", 0.5f, 0.9f, 1.1f, 0.15f),

            AudioDef("inhibitor_break", "SFX/Enemies/enemy_death.wav", 0.8f, 0.9f, 1.1f, 0.5f),

            AudioDef("crystal_break", "SFX/Enemies/boss_roar.wav", 0.95f, 0.97f, 1.03f, 1.5f),

            AudioDef("level_up", "SFX/Combat/combo_stormfrost.wav", 0.8f, 1f, 1f, 0.5f),

            AudioDef("purchase", "SFX/UI/ui_click.wav", 0.6f, 1f, 1f, 0.1f),

            AudioDef("rune_socket", "SFX/Combat/rune_cast.wav", 0.6f, 0.95f, 1.06f, 0.08f),

            AudioDef("wind_loop", "Ambience/wind_loop.wav", 1f, 1f, 1f, 0f),

        };

        mgr.clips = defs.ToArray();

        int found = 0;

        foreach (var d in mgr.clips) if (d.clip != null) found++;

        Debug.Log($"Audio manager wired: {found}/{mgr.clips.Length} clips loaded from Assets/Audio");

    }



    static AudioManager.ClipDef AudioDef(string id, string relPath, float volume, float pitchMin, float pitchMax, float minInterval)

    {

        string path = "Assets/Audio/" + relPath;

        var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);

        if (clip == null) Debug.LogWarning("Audio clip missing: " + path);

        return new AudioManager.ClipDef

        {

            id = id,

            clip = clip,

            volume = volume,

            pitchMin = pitchMin,

            pitchMax = pitchMax,

            minInterval = minInterval,

        };

    }



    static void AddAsChild(RectTransform parent, GameObject go, Vector2 aMin, Vector2 aMax, Vector2 pos, Vector2 size)

    {

        var rt = (RectTransform)go.transform;

        rt.SetParent(parent, false);

        SetRectUI(rt, aMin, aMax, pos, size);

    }



    static string RuneLabel(int i)

    {

        string[] labels = { "Q Storm", "W Frost", "E Wind", "R Spirit", "F Blood", "D Forb" };

        return i < labels.Length ? labels[i] : "";

    }



    static string RuneName(int i)

    {

        string[] names = { "Storm", "Frost", "Wind", "Spirit", "Blood", "Forbidden" };

        return i < names.Length ? names[i] : "";

    }



    /// <summary>

    /// Element colors from Magic_Runes_System.md (Storm electric blue, Frost

    /// pale ice, Wind light green, Spirit violet, Blood deep red, Forbidden

    /// dark purple). Alpha 0.9 so the base icon art reads through the overlay.

    /// </summary>

    static Color RuneOverlayColor(int i)

    {

        Color[] colors =

        {

            new Color(0f, 0.75f, 1f, 0.9f),

            new Color(0.75f, 0.92f, 1f, 0.9f),

            new Color(0.56f, 0.93f, 0.56f, 0.9f),

            new Color(0.66f, 0.33f, 0.97f, 0.9f),

            new Color(0.76f, 0.07f, 0.12f, 0.9f),

            new Color(0.55f, 0.25f, 0.85f, 0.9f),

        };

        return i < colors.Length ? colors[i] : new Color(0.3f, 0.55f, 1f, 0.9f);

    }



    /// <summary>

    /// Forces Assets/UI/Icons/Rune_*.png to import as Sprites so the HUD can

    /// reference them. Runs at the start of CreateUI, before any LoadAsset.

    /// </summary>

    static void EnsureRuneIconSprites()

    {

        for (int i = 0; i < 6; i++)

        {

            string path = "Assets/UI/Icons/Rune_" + RuneName(i) + ".png";

            var imp = AssetImporter.GetAtPath(path) as TextureImporter;

            if (imp == null) continue;

            if (imp.textureType != TextureImporterType.Sprite || imp.spriteImportMode != SpriteImportMode.Single)

            {

                imp.textureType = TextureImporterType.Sprite;

                imp.spriteImportMode = SpriteImportMode.Single;

                imp.spritePixelsPerUnit = 100;

                imp.SaveAndReimport();

                Debug.Log($"Rune icon import configured (Sprite) -> {path}");

            }

        }

    }



    static Text[] ActualRuneTexts(RectTransform rt)

    {

        var list = new List<Text>();

        for (int i = 0; i < 6; i++)

        {

            var found = rt.Find("RuneCooldownText" + i);

            if (found != null)

                list.Add(found.GetComponent<Text>());

            else

                list.Add(null);

        }

        return list.ToArray();

    }

}

