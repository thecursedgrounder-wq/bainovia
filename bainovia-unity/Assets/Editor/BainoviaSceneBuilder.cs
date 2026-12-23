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

/// <summary>
/// Editorial tooling that assembles the playable Bainovia prototype scene,
/// wires up all game scripts, bakes the NavMesh, and produces a Windows build.
/// </summary>
public static class BainoviaSceneBuilder
{
    static readonly string ScenePath = "Assets/Scenes/BainoviaPrototype.unity";
    static readonly string BuildDir = "Builds/Windows";
    static readonly string BuildExe = "Bainovia.exe";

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

    public static void FullBuild()
    {
        try
        {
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

        var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

        var ground = CreateGround();
        var light = CreateLighting();
        CreateAtmosphere();
        CreateDecor();
        BuildGroundDetail();
        BuildBossArena();

        var navBaker = new GameObject("NavMeshBaker");
        navBaker.AddComponent<PrototypeNavMeshBaker>();

        var player = CreatePlayer();
        CreateEnemies();
        CreateBoss();
        CreateSanctuary(player);
        var ui = CreateUI();
        CreateSystems(player, null, ui);
        CreateNPC(player, ui);
        CreateItemPickup();
        // Bake the NavMesh at edit time from the finished environment so the
        // player never starts with "no valid NavMesh" agent creation errors.
        BakeNavigationMesh();
        WireDialogueUI();

        // Bake references UI -> player systems
        var gameUI = ui.GetComponent<GameUI>();
        if (gameUI != null)
        {
            if (gameUI.player == null) gameUI.player = player.GetComponent<BainoviaCharacterController>();
            if (gameUI.runeSystem == null) gameUI.runeSystem = player.GetComponent<RuneMagicSystem>();
            var qm = GameObject.Find("QuestManager");
            if (qm != null) gameUI.questSystem = qm.GetComponent<QuestSystem>();
        }

        // Ensure default light/camera duplicates are gone
        var allCameras = Object.FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.InstanceID);
        foreach (var c in allCameras)
        {
            if (c.GetComponentInParent<BainoviaCharacterController>() == null && c != null && c.tag != "MainCamera")
            {
                Object.DestroyImmediate(c.gameObject);
            }
        }
        foreach (var o in Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include, FindObjectsSortMode.InstanceID))
        {
            if (o == null) continue;
            if (o.name == "Main Camera" && o.GetComponent<CameraController>() == null)
            {
                Object.DestroyImmediate(o);
                continue;
            }
            if (o.name == "Directional Light" && o.GetComponent<Light>() != null && o.transform.parent == null && o.name == "Directional Light")
            {
                // if our lighting was created differently, skip; otherwise keep default
            }
        }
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
        NavMeshBuilder.CollectSources(bounds, envMask, NavMeshCollectGeometry.PhysicsColliders, 0, markups, sources);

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

    static void SetRect(RectTransform rt, Vector2 aMin, Vector2 aMax, Vector2 anchoredPos, Vector2 size)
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
        SetRect(rt, aMin, aMax, pos, size);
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
        SetRect(rt, aMin, aMax, pos, size);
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
        SetRect(bgr, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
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
        SetRect(fr, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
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
        // Keep the snow in the cold storm-night palette instead of blown-out
        // white: remap max multiplies the diffuse texture (terrain layer tint).
        layer.diffuseRemapMin = new Vector4(0f, 0f, 0f, 0f);
        layer.diffuseRemapMax = new Vector4(0.62f, 0.66f, 0.76f, 1f);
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
        // Packed-snow trail made from overlapping low ellipsoids instead of the
        // old hard-edged cube slabs, which read as a grey table under the hero.
        var pathMat = MakeMat("SnowPathMat", new Color(0.55f, 0.58f, 0.68f, 1f));
        pathMat.mainTexture = ProceduralGlowTexture(64, new Color(0.6f, 0.62f, 0.7f));
        if (snowDriftTexture != null)
        {
            pathMat.mainTexture = snowDriftTexture;
            pathMat.mainTextureScale = new Vector2(1.6f, 1.6f);
        }
        pathMat.SetFloat("_Metallic", 0f);
        pathMat.SetFloat("_Glossiness", 0.24f);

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
        mr.receiveShadows = true;
        Object.DestroyImmediate(patch.GetComponent<Collider>());
        patch.isStatic = true;
    }

    static GameObject CreateLighting()
    {
        // Bainovia North: perpetual storm night. Distant cold moon so the snow
        // reads blue, with a faint aurora-coloured fill from the rear.
        var moonGO = new GameObject("Moon");
        var moon = moonGO.AddComponent<Light>();
        moon.type = LightType.Directional;
        // Behind-left of the hero camera so the snow plane is front-lit, not
        // side-lit into a flat fog wash. Soft shadows give the drifts/hero an
        // anchor on the otherwise flat snow sheet.
        // Low raking moonlight from behind-left: long soft shadows fall toward
        // the camera, the snow gets dark blue shadow sides and characters get a
        // modelling rim instead of a flat, pale front wash.
        moonGO.transform.rotation = Quaternion.Euler(34f, -142f, 0f);
        moon.intensity = 1.0f;
        moon.color = new Color(0.62f, 0.72f, 0.94f);
        moon.shadows = LightShadows.Soft;
        moon.shadowStrength = 0.86f;
        moon.shadowBias = 0.04f;
        moon.shadowNormalBias = 0.35f;

        var fillGO = new GameObject("AuroraFill");
        var fill = fillGO.AddComponent<Light>();
        fill.type = LightType.Directional;
        fill.shadows = LightShadows.None;
        fillGO.transform.rotation = Quaternion.Euler(24f, 32f, 0f);
        fill.intensity = 0.28f;
        fill.color = new Color(0.34f, 0.56f, 0.80f);

        RenderSettings.ambientLight = new Color(0.070f, 0.085f, 0.130f);
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;

        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        // Denser night haze: fades the far terrain edge and the outer crags
        // into the sky colour, so the snowfield does not end on a hard line.
        RenderSettings.fogDensity = 0.011f;
        RenderSettings.fogColor = new Color(0.022f, 0.034f, 0.064f);

        // Kill the default bright skybox so a stale clearFlags/Camera can never
        // flood the frame with pale blue in the built player.
        RenderSettings.skybox = null;

        return moonGO;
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
        cf.range = 11.5f;
        cf.intensity = 3.6f;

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
        main.startColor = new Color(0.42f, 0.56f, 0.80f, 0.030f);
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
        mat.color = new Color(0.5f, 0.65f, 0.95f, 0.035f);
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
        float value = Mathf.Lerp(0.30f, 0.88f, n);
        value = Mathf.Lerp(value, 0.42f + wind * 0.36f, 0.22f);
        if (Hash01(x, y, seed + 9) > 0.9965f) value = 0.97f;
        if (Hash01(x, y, seed + 13) > 0.9975f) value = 0.20f;
        value = Mathf.Clamp01(value + grain * 0.08f);
        return Color.Lerp(new Color(0.24f, 0.29f, 0.40f), new Color(0.50f, 0.56f, 0.70f), value);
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

    static Texture2D ProceduralRuneRingTexture(int size)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false, true);
        tex.name = "HeroRuneRing";
        float half = (size - 1) * 0.5f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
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
                tex.SetPixel(x, y, new Color(c.r, c.g, c.b, a));
            }
        }
        tex.Apply(false, true);
        return tex;
    }

    static void CreateHeroAura(GameObject player)
    {
        var aura = new GameObject("StormAuraRing");
        aura.transform.SetParent(player.transform, false);
        aura.transform.localPosition = new Vector3(0f, 0.045f, 0f);
        aura.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        aura.transform.localScale = new Vector3(5.2f, 5.2f, 1f);
        var sr = aura.AddComponent<SpriteRenderer>();
        sr.sprite = Sprite.Create(ProceduralRuneRingTexture(128), new Rect(0, 0, 128, 128), new Vector2(0.5f, 0.5f), 100f);
        var auraMat = new Material(PickSpriteShader());
        auraMat.color = new Color(0.55f, 0.85f, 1f, 0.88f);
        sr.sharedMaterial = auraMat;
        sr.sortingOrder = 1;

        // Local electric-blue fill so the werebear's dark fur still separates
        // from the night snow and the hero reads instantly in a crowd.
        var heroLight = new GameObject("HeroRuneLight");
        heroLight.transform.SetParent(player.transform, false);
        heroLight.transform.localPosition = new Vector3(0f, 1.6f, 0f);
        var hl = heroLight.AddComponent<Light>();
        hl.type = LightType.Point;
        hl.color = new Color(0.34f, 0.66f, 1f);
        hl.range = 6.5f;
        hl.intensity = 1.7f;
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

    static void TintModel(GameObject model, Color tint, float smoothness, float desat = 0f)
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
            fx.vignette = 0.52f;
            fx.contrast = 1.10f;
            fx.saturation = 0.95f;
            fx.tint = new Color(0.95f, 0.985f, 1.06f, 1f);
            fx.lift = new Color(0.002f, 0.005f, 0.012f, 1f);
            fx.shadowTint = new Color(0.10f, 0.22f, 0.48f, 0.35f);
            fx.grain = 0.014f;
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

        SetLoop(idle, true);
        SetLoop(walk, true);
        SetLoop(run, true);
        SetLoop(attack, false);
        SetLoop(stun, false);
        SetLoop(death, false);

        if (AssetDatabase.LoadAssetAtPath<AnimatorController>(ctrlPath) != null)
            AssetDatabase.DeleteAsset(ctrlPath);
        var ctrl = AnimatorController.CreateAnimatorControllerAtPath(ctrlPath);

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

        SetLoop(idle, true);
        SetLoop(walk, true);
        SetLoop(cast, false);
        SetLoop(death, false);
        SetLoop(stun, true);

        const string ctrlPath = "Assets/Animators/AncientSpiritAnimator.controller";
        if (AssetDatabase.LoadAssetAtPath<AnimatorController>(ctrlPath) != null)
            AssetDatabase.DeleteAsset(ctrlPath);
        var ctrl = AnimatorController.CreateAnimatorControllerAtPath(ctrlPath);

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

        // ---------------- top-left status card ----------------
        // A framed dark card groups the four resource bars and their readable
        // numeric labels so the HUD reads as one dark-fantasy panel instead of
        // four loose progress bars floating over bright snow.
        Vector2 barSize = new Vector2(300, 22);
        Vector2 labelPos = new Vector2(402, 0);
        Vector2 labelSize = new Vector2(176, 24);
        Color labelColor = new Color(0.96f, 0.97f, 1f, 1f);

        var statusPanel = MakeImage(rt, "StatusPanel", new Color(0.012f, 0.018f, 0.032f, 0.84f), new Vector2(0, 1), new Vector2(0, 1), new Vector2(270, -114), new Vector2(520, 204));
        StylePanel(statusPanel, new Color(0.50f, 0.66f, 0.90f, 0.95f));
        var statusTitle = MakeText((RectTransform)statusPanel.transform, "StatusTitle", "KAELAR  ·  STORM-BREAKER", 14, new Color(0.94f, 0.97f, 1f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -18f), new Vector2(472f, 18f), TextAnchor.MiddleCenter);
        AddTextOutline(statusTitle, 0.8f);
        MakeImage((RectTransform)statusPanel.transform, "StatusRule", new Color(0.72f, 0.84f, 1f, 0.55f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -32f), new Vector2(468f, 1f));

        var health = MakeSlider(rt, "HealthBar", new Color(0.92f, 0.20f, 0.22f, 1f));
        AddAsChild(rt, health.gameObject, new Vector2(0, 1), new Vector2(0, 1), new Vector2(160, -54), barSize);
        var healthTxt = MakeText(rt, "HealthText", "HP 100%", 13, labelColor, new Vector2(0, 1), new Vector2(0, 1), new Vector2(labelPos.x, -54), labelSize, TextAnchor.MiddleLeft);
        AddTextOutline(healthTxt, 1.0f);

        var spirit = MakeSlider(rt, "SpiritBar", new Color(0.30f, 0.62f, 1f, 1f));
        AddAsChild(rt, spirit.gameObject, new Vector2(0, 1), new Vector2(0, 1), new Vector2(160, -86), barSize);
        var spiritTxt = MakeText(rt, "SpiritText", "SP 100%", 13, labelColor, new Vector2(0, 1), new Vector2(0, 1), new Vector2(labelPos.x, -86), labelSize, TextAnchor.MiddleLeft);
        AddTextOutline(spiritTxt, 1.0f);

        var rage = MakeSlider(rt, "RageBar", new Color(0.98f, 0.60f, 0.16f, 1f));
        AddAsChild(rt, rage.gameObject, new Vector2(0, 1), new Vector2(0, 1), new Vector2(160, -118), barSize);
        var rageTxt = MakeText(rt, "RageText", "Rage 0%", 13, labelColor, new Vector2(0, 1), new Vector2(0, 1), new Vector2(labelPos.x, -118), labelSize, TextAnchor.MiddleLeft);
        AddTextOutline(rageTxt, 1.0f);

        var shield = MakeSlider(rt, "ShieldBar", new Color(0.55f, 0.86f, 1f, 1f));
        AddAsChild(rt, shield.gameObject, new Vector2(0, 1), new Vector2(0, 1), new Vector2(160, -150), barSize);
        var shieldTxt = MakeText(rt, "ShieldText", "Shield 0%", 13, labelColor, new Vector2(0, 1), new Vector2(0, 1), new Vector2(labelPos.x, -150), labelSize, TextAnchor.MiddleLeft);
        AddTextOutline(shieldTxt, 1.0f);

        // Berserk indicator
        var berserk = MakeImage(rt, "BerserkIndicator", new Color(0.95f, 0.35f, 0.05f, 0.92f), new Vector2(0, 1), new Vector2(0, 1), new Vector2(160, -184), new Vector2(130, 24));
        if (uiPanelSprite != null) { berserk.sprite = uiPanelSprite; berserk.type = Image.Type.Sliced; }
        var bText = MakeText((RectTransform)berserk.transform, "BerserkText", "BERSERK", 12, Color.white, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        bText.transform.SetParent(berserk.transform, false);
        AddTextOutline(bText, 0.8f);
        berserk.gameObject.SetActive(false);

        // ---------------- top-right rune attunement card ----------------
        // Framed dark card, 54px icon wells with rune-coloured borders, and
        // key labels tucked below the icons so they no longer clip the screen top.
        var runePanel = MakeImage(rt, "RunePanel", new Color(0.012f, 0.018f, 0.032f, 0.82f), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-293, -68), new Vector2(432, 116));
        StylePanel(runePanel, new Color(0.50f, 0.66f, 0.90f, 0.95f));
        var runeTitle = MakeText((RectTransform)runePanel.transform, "RuneTitle", "RUNE ATTUNEMENT", 11, new Color(0.92f, 0.96f, 1f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -10f), new Vector2(260f, 14f), TextAnchor.MiddleCenter);
        AddTextOutline(runeTitle, 0.7f);

        var runeImages = new Image[6];
        for (int i = 0; i < 6; i++)
        {
            float rx = -120f - i * 70f;
            var baseIcon = MakeImage(rt, "RuneCooldown" + i, new Color(0.025f, 0.035f, 0.056f, 0.96f), new Vector2(1, 1), new Vector2(1, 1), new Vector2(rx, -58), new Vector2(54, 54));
            if (uiPanelSprite != null) { baseIcon.sprite = uiPanelSprite; baseIcon.type = Image.Type.Sliced; }
            var iconSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/UI/Icons/Rune_" + RuneName(i) + ".png");
            if (iconSprite != null)
            {
                var icon = MakeImage((RectTransform)baseIcon.transform, "Icon" + i, new Color(0.92f, 0.96f, 1f, 0.95f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                icon.sprite = iconSprite;
                var iconRect = (RectTransform)icon.transform;
                iconRect.offsetMin = new Vector2(6f, 6f);
                iconRect.offsetMax = new Vector2(-6f, -6f);
                icon.raycastTarget = false;
            }
            else Debug.LogWarning($"Rune HUD icon missing (not a Sprite yet?): Assets/UI/Icons/Rune_{RuneName(i)}.png");

            var overlay = MakeImage((RectTransform)baseIcon.transform, "Overlay" + i, RuneOverlayColor(i), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            // Filled Images need a sprite or fillAmount is ignored and the whole
            // quad paints over the rune art (the old solid-color squares).
            if (uiPanelSprite != null) overlay.sprite = uiPanelSprite;
            overlay.type = Image.Type.Filled;
            overlay.fillMethod = Image.FillMethod.Radial360;
            overlay.fillOrigin = 0;
            overlay.fillClockwise = true;
            overlay.fillAmount = 0f;
            overlay.raycastTarget = false;
            var overlayRect = (RectTransform)overlay.transform;
            overlayRect.offsetMin = new Vector2(5f, 5f);
            overlayRect.offsetMax = new Vector2(-5f, -5f);

            if (uiFrameSprite != null)
            {
                var runeFrame = MakeImage((RectTransform)baseIcon.transform, "Frame" + i, new Color(RuneOverlayColor(i).r, RuneOverlayColor(i).g, RuneOverlayColor(i).b, 0.95f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                runeFrame.sprite = uiFrameSprite;
                runeFrame.type = Image.Type.Sliced;
                runeFrame.raycastTarget = false;
            }

            var rl = MakeText(rt, "RuneLabel" + i, RuneLabel(i), 10, new Color(0.92f, 0.96f, 1f, 1f), new Vector2(1, 1), new Vector2(1, 1), new Vector2(rx, -93), new Vector2(66, 16));
            AddTextOutline(rl, 0.8f);
            var ct = MakeText(rt, "RuneCooldownText" + i, "", 14, Color.white, new Vector2(1, 1), new Vector2(1, 1), new Vector2(rx, -58), new Vector2(50, 50));
            AddTextOutline(ct, 0.9f);
            runeImages[i] = overlay;
        }

        // Quest panel (left)
        var questPanel = MakeImage(rt, "QuestPanel", new Color(0.012f, 0.018f, 0.032f, 0.88f), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(196, -150), new Vector2(360, 150));
        StylePanel(questPanel, new Color(0.50f, 0.66f, 0.90f, 0.92f));
        var qt = MakeText((RectTransform)questPanel.transform, "QuestTitle", "", 15, new Color(1f, 0.9f, 0.5f, 1f), new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -18), new Vector2(330, 22), TextAnchor.MiddleLeft);
        qt.transform.SetParent(questPanel.transform, false);
        var qd = MakeText((RectTransform)questPanel.transform, "QuestDescription", "", 12, Color.white, new Vector2(0, 0.5f), new Vector2(1, 0.5f), new Vector2(0, -14), new Vector2(330, 44), TextAnchor.MiddleLeft);
        qd.transform.SetParent(questPanel.transform, false);
        var qObj = MakeText((RectTransform)questPanel.transform, "QuestObjective", "", 12, new Color(0.9f, 0.95f, 1f, 1f), new Vector2(0, 0.5f), new Vector2(1, 0.5f), new Vector2(0, 26), new Vector2(330, 16), TextAnchor.MiddleLeft);
        qObj.transform.SetParent(questPanel.transform, false);
        var qp = MakeSlider(questPanel.transform as RectTransform, "QuestProgress", new Color(1f, 0.85f, 0.3f, 1f));
        SetRect((RectTransform)qp.transform, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 10), new Vector2(330, 12));
        qp.transform.SetParent(questPanel.transform, false);

        // Interaction prompt (bottom center)
        var prompt = MakeImage(rt, "InteractionPrompt", new Color(0.012f, 0.018f, 0.032f, 0.88f), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 60), new Vector2(520, 46));
        StylePanel(prompt, new Color(0.50f, 0.66f, 0.90f, 0.92f));
        var pt = MakeText((RectTransform)prompt.transform, "PromptText", "", 15, new Color(0.92f, 0.96f, 1f, 1f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        pt.transform.SetParent(prompt.transform, false);
        AddTextOutline(pt, 0.8f);
        prompt.gameObject.SetActive(true);

        // Dialogue panel (anchored bottom-center; 265px tall so 9 numbered options never overlap the body)
        var dlgPanel = MakeImage(rt, "DialoguePanel", new Color(0.012f, 0.018f, 0.032f, 0.95f), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 10), new Vector2(900, 265));
        StylePanel(dlgPanel, new Color(0.50f, 0.66f, 0.90f, 0.95f));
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

        // EventSystem
        var es = new GameObject("EventSystem", typeof(UnityEngine.EventSystems.EventSystem), typeof(UnityEngine.EventSystems.StandaloneInputModule));
        _ = es;

        // GameUI wiring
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
        gameUI.runeCooldownTexts = ActualRuneTexts(rt);

        // Capture the dialogue text refs here; the DialogueSystem (created in
        // CreateSystems, which runs after CreateUI) is wired up in WireDialogueUI.
        uiDialogueSpeaker = dlgTitle.gameObject;
        uiDialogueBody = dlgBody.gameObject;
        uiDialogueHint = dlgHint.gameObject;
        uiDialogueOptions = new GameObject[dlgOptions.Length];
        for (int i = 0; i < dlgOptions.Length; i++)
            uiDialogueOptions[i] = dlgOptions[i].gameObject;

        // Interaction prompt references
        var player = GameObject.Find("Player");
        if (player != null)
        {
            var inter = player.GetComponent<InteractionSystem>();
            var so2 = new SerializedObject(inter);
            so2.FindProperty("interactionPrompt").objectReferenceValue = prompt.gameObject;
            so2.FindProperty("promptText").objectReferenceValue = pt;
            so2.ApplyModifiedProperties();
        }

        // Tab menu + settings window. Other systems are resolved in its Start().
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

        // Main menu / Pause / Defeat / Ending screens (runtime-built uGUI overlay).
        var screens = canvas.gameObject.AddComponent<GameScreensUI>();
        if (player != null) screens.player = player.GetComponent<BainoviaCharacterController>();
        screens.journal = gameMenu;

        // Audio manager + placeholder clip table (Assets/Audio).
        WireAudioManager(canvas.gameObject);

        return canvas.gameObject;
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
        SetRect(rt, aMin, aMax, pos, size);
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
