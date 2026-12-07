using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Dựng trùm từ art có sẵn: sinh animation, gắn component, nối vào đúng map.
///
/// Mỗi trùm cần: sheet animation dạng lưới 4 cột, prefab riêng, script AI riêng.
/// Tool này dùng chung cho cả 3 trùm, chỉ khác bảng cấu hình bên dưới.
/// </summary>
public static class BossSetup
{
    private const string ScenePath = "Assets/Scenes/GameScene.unity";
    private const float FrameTime = 0.1f;

    // Một hàng trong lưới sprite -> một state animation.
    private struct ClipDef
    {
        public string Name;
        public int Row;
        public bool Loop;
        public ClipDef(string name, int row, bool loop) { Name = name; Row = row; Loop = loop; }
    }

    private class BossDef
    {
        public string Label;
        public string Folder;
        public string SheetName;
        public string PrefabName;
        public string ControllerName;
        public int MapIndex;          // 0=Forest 1=Moon 2=Inferno 3=Tundra
        public int Lives;
        public int HealthPerLife;
        public float Scale;
        public float MoveSpeed;
        public int ColliderWidth;
        public ClipDef[] Clips;
        public string AiType;         // tên class AI để tìm component
    }

    private static readonly BossDef Skeleton = new BossDef
    {
        Label = "Xương Khô",
        Folder = "Assets/Prefabs/Enemy/Boss/Skeleton",
        SheetName = "Skeleton_Animations",
        PrefabName = "SkeletonBoss",
        ControllerName = "SkeletonBoss.controller",
        MapIndex = 1,
        Lives = 2,
        HealthPerLife = 300,
        Scale = 2f,
        MoveSpeed = 4f,
        ColliderWidth = 65,
        AiType = "SkeletonBossAI",
        Clips = new[]
        {
            new ClipDef("Idle", 0, true), new ClipDef("Walk", 1, true),
            new ClipDef("Dash", 2, false), new ClipDef("SpinSlash", 3, false),
            new ClipDef("Jump", 4, false), new ClipDef("Roar", 5, false),
            new ClipDef("Attack", 6, false), new ClipDef("Death", 7, false),
        }
    };

    private static readonly BossDef Golem = new BossDef
    {
        Label = "Golem Dung Nham",
        Folder = "Assets/Prefabs/Enemy/Boss/LavaGolem",
        SheetName = "LavaGolem_Animations",
        PrefabName = "LavaGolemBoss",
        ControllerName = "LavaGolemBoss.controller",
        MapIndex = 2,
        Lives = 3,
        HealthPerLife = 400,
        Scale = 2f,
        MoveSpeed = 3.25f,      // 65% tốc độ Player: to xác nên chậm hơn
        ColliderWidth = 70,
        AiType = "LavaGolemBossAI",
        Clips = new[]
        {
            new ClipDef("Idle", 0, true), new ClipDef("Walk", 1, true),
            new ClipDef("Skill1_ConeFire", 2, false),
            new ClipDef("Skill2_Heal", 3, false),
            new ClipDef("Skill3_Throw", 4, false),
            new ClipDef("Attack", 5, false), new ClipDef("Death", 6, false),
        }
    };

    private static readonly BossDef Yeti = new BossDef
    {
        Label = "Yeti",
        Folder = "Assets/Prefabs/Enemy/Boss/Yeti",
        SheetName = "Yeti_Animations",
        PrefabName = "YetiBoss",
        ControllerName = "YetiBoss.controller",
        MapIndex = 3,
        Lives = 4,
        HealthPerLife = 600,
        Scale = 1.85f,
        MoveSpeed = 3.5f,
        ColliderWidth = 65,
        AiType = "YetiBossAI",
        Clips = new[]
        {
            new ClipDef("Idle", 0, true), new ClipDef("Walk", 1, true),
            new ClipDef("Skill1_Throw", 2, false),
            new ClipDef("Skill2_FreezeCast", 3, false),
            new ClipDef("Skill3_BlizzardCast", 4, false),
            new ClipDef("Attack", 5, false), new ClipDef("Death", 6, false),
        }
    };

    [MenuItem("Tools/Brotato/Dựng Trùm Xương Khô")]
    public static void BuildSkeleton() => Build(Skeleton);

    [MenuItem("Tools/Brotato/Dựng Trùm Golem")]
    public static void BuildGolem() => Build(Golem);

    [MenuItem("Tools/Brotato/Dựng Trùm Yeti")]
    public static void BuildYeti() => Build(Yeti);

    private static void Build(BossDef def)
    {
        if (EditorApplication.isPlaying)
        {
            Debug.LogError("Hãy thoát Play Mode trước.");
            return;
        }

        string sheetPath = $"{def.Folder}/Animations/{def.SheetName}.png";
        string prefabPath = $"{def.Folder}/{def.PrefabName}.prefab";
        string controllerPath = $"{def.Folder}/{def.ControllerName}";
        string clipsFolder = $"{def.Folder}/Animations/Clips";

        AnimatorController controller = BuildAnimations(def, sheetPath, controllerPath, clipsFolder);
        if (controller == null) return;

        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
        if (prefab == null)
        {
            Debug.LogError("Không thấy prefab: " + prefabPath);
            return;
        }

        WirePrefab(def, prefab, controller);
        WireIntoMap(def, prefab);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log($"[{def.Label}] Xong: animation + component + map {def.MapIndex + 1}.");
    }

    // ---------------- Animation ----------------
    private static AnimatorController BuildAnimations(BossDef def, string sheetPath,
                                                      string controllerPath, string clipsFolder)
    {
        Object[] assets = AssetDatabase.LoadAllAssetsAtPath(sheetPath);
        var sprites = new List<Sprite>();
        foreach (Object a in assets)
            if (a is Sprite s) sprites.Add(s);

        int needed = def.Clips.Length * 4;
        if (sprites.Count < needed)
        {
            Debug.LogError($"[{def.Label}] Cần {needed} sprite, chỉ thấy {sprites.Count} trong {sheetPath}. " +
                           "Kiểm tra Sprite Mode = Multiple rồi bấm Apply.");
            return null;
        }

        sprites.Sort((a, b) => NameIndex(a.name).CompareTo(NameIndex(b.name)));
        EnsureFolder(clipsFolder);

        var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
        if (controller == null)
            controller = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);

        foreach (ClipDef clip in def.Clips)
            AddState(controller, clip.Name,
                     BuildClip(def, sprites, clip, clipsFolder));

        return controller;
    }

    private static AnimationClip BuildClip(BossDef def, List<Sprite> sprites,
                                           ClipDef clip, string clipsFolder)
    {
        string path = $"{clipsFolder}/{def.PrefabName}_{clip.Name}.anim";
        AnimationClip asset = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
        if (asset == null)
        {
            asset = new AnimationClip();
            AssetDatabase.CreateAsset(asset, path);
        }

        var binding = new EditorCurveBinding
        {
            type = typeof(SpriteRenderer),
            path = "",
            propertyName = "m_Sprite"
        };

        // Golem/Yeti Walk cần giữ khung cuối đủ 0,1s, không chỉ 1/60s.
        bool evenWalk = clip.Name == "Walk" &&
            (def.AiType == "YetiBossAI" || def.AiType == "LavaGolemBossAI");
        var keys = new ObjectReferenceKeyframe[evenWalk ? 5 : 4];
        for (int col = 0; col < 4; col++)
        {
            int index = clip.Row * 4 + col;
            keys[col] = new ObjectReferenceKeyframe
            {
                time = col * FrameTime,
                value = index < sprites.Count ? sprites[index] : null
            };
        }

        if (evenWalk)
            keys[4] = new ObjectReferenceKeyframe { time = 4f * FrameTime, value = keys[0].value };
        AnimationUtility.SetObjectReferenceCurve(asset, binding, keys);

        var settings = AnimationUtility.GetAnimationClipSettings(asset);
        if (evenWalk) settings.stopTime = 4f * FrameTime;
        settings.loopTime = clip.Loop;
        AnimationUtility.SetAnimationClipSettings(asset, settings);

        EditorUtility.SetDirty(asset);
        return asset;
    }

    private static void AddState(AnimatorController controller, string name, Motion clip)
    {
        AnimatorStateMachine machine = controller.layers[0].stateMachine;
        foreach (ChildAnimatorState child in machine.states)
            if (child.state.name == name) return;

        machine.AddState(name).motion = clip;
    }

    // ---------------- Component ----------------
    private static void WirePrefab(BossDef def, GameObject prefab, AnimatorController controller)
    {
        GameObject root = PrefabUtility.InstantiatePrefab(prefab) as GameObject;

        try
        {
            root.transform.localScale = new Vector3(def.Scale, def.Scale, 1f);

            Animator animator = root.GetComponent<Animator>();
            if (animator == null) animator = root.AddComponent<Animator>();
            animator.runtimeAnimatorController = controller;

            // SpriteRenderer phải dùng sprite đầu của SHEET ANIMATION, không phải
            // ảnh tĩnh yeti.png / skeleton.png (pivot và khung khác nhau nên
            // nhân vật bị lệch và trông như bị cắt xén).
            SpriteRenderer view = root.GetComponent<SpriteRenderer>();
            if (view == null) view = root.GetComponentInChildren<SpriteRenderer>();
            if (view != null)
            {
                Sprite first = FirstSheetSprite(def);
                if (first != null) view.sprite = first;
            }

            // Trigger để đạn bắn trúng và Player đẩy được.
            CapsuleCollider2D col = root.GetComponent<CapsuleCollider2D>();
            if (col == null) col = root.AddComponent<CapsuleCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(def.ColliderWidth / 100f, 1.2f);
            col.offset = new Vector2(0f, 0.6f);

            if (root.GetComponent<EnemyHealth>() == null) root.AddComponent<EnemyHealth>();

            EnemyController move = root.GetComponent<EnemyController>();
            if (move == null) move = root.AddComponent<EnemyController>();
            var moveSo = new SerializedObject(move);
            moveSo.FindProperty("moveSpeed").floatValue = def.MoveSpeed;
            moveSo.ApplyModifiedProperties();

            if (root.GetComponent<EnemyMeleeAttack>() == null) root.AddComponent<EnemyMeleeAttack>();

            // AI riêng của từng trùm, gắn qua Type để không cần tham chiếu kiểu.
            MonoBehaviour ai = FindAi(root);
            if (ai == null)
            {
                System.Type type = System.Type.GetType(def.AiType + ", Assembly-CSharp");
                if (type != null) ai = root.AddComponent(type) as MonoBehaviour;
                else Debug.LogWarning($"[{def.Label}] Chưa có class {def.AiType}, bỏ qua AI.");
            }

            if (ai != null) AssignVfx(def, ai);

            PrefabUtility.SaveAsPrefabAsset(root, PrefabPathOf(def));
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    private static string PrefabPathOf(BossDef def) => $"{def.Folder}/{def.PrefabName}.prefab";

    /// <summary>
    /// Gán sprite hiệu ứng vào các field trùng tên trong script AI.
    /// Mỗi trùm dùng bộ VFX khác nhau nên tra theo tên file có sẵn.
    /// </summary>
    /// <summary>Lấy sprite đầu tiên của sheet animation (frame Idle đầu).</summary>
    private static Sprite FirstSheetSprite(BossDef def)
    {
        string sheetPath = $"{def.Folder}/Animations/{def.SheetName}.png";
        Object[] assets = AssetDatabase.LoadAllAssetsAtPath(sheetPath);

        var sprites = new List<Sprite>();
        foreach (Object a in assets)
            if (a is Sprite s) sprites.Add(s);

        if (sprites.Count == 0) return null;
        sprites.Sort((a, b) => NameIndex(a.name).CompareTo(NameIndex(b.name)));
        return sprites[0];
    }

    private static void AssignVfx(BossDef def, MonoBehaviour ai)
    {
        var so = new SerializedObject(ai);
        string vfxFolder = $"{def.Folder}/SkillAssets";

        // Tên file không khớp tên field (ConeFire -> coneVfx, HealAura -> healVfx),
        // nên phải map tường minh. Đoán theo tên file sẽ gán hụt.
        // Tiền tố file = tên sheet bỏ "_Animations": LavaGolem_Animations -> LavaGolem.
        string prefix = def.SheetName.Replace("_Animations", "");

        // Golem
        SetSpriteIfExists(so, "coneVfx", $"{vfxFolder}/{prefix}_ConeFire.png");
        SetSpriteIfExists(so, "healVfx", $"{vfxFolder}/{prefix}_HealAura.png");
        SetSpriteIfExists(so, "fireballVfx", $"{vfxFolder}/{prefix}_Fireball.png");
        SetSpriteIfExists(so, "smallBallSprite", $"{vfxFolder}/{prefix}_Fireball.png");
        SetSpriteIfExists(so, "lavaPoolSprite", $"{vfxFolder}/{prefix}_LavaPool.png");

        // Yeti
        SetSpriteIfExists(so, "snowballVfx", $"{vfxFolder}/{prefix}_Snowball.png");
        SetSpriteIfExists(so, "freezeWarningVfx", $"{vfxFolder}/{prefix}_FreezeWarning.png");
        SetSpriteIfExists(so, "icePrisonVfx", $"{vfxFolder}/{prefix}_IcePrison.png");
        SetSpriteIfExists(so, "snowflakeVfx", $"{vfxFolder}/{prefix}_Snowflake.png");

        so.ApplyModifiedProperties();

        // Báo rõ field nào còn trống để không im lặng bỏ qua.
        SerializedProperty it = so.GetIterator();
        while (it.Next(true))
        {
            if (it.propertyType != SerializedPropertyType.ObjectReference) continue;
            if (!it.propertyPath.EndsWith("Vfx") && !it.propertyPath.EndsWith("Sprite")) continue;
            if (it.objectReferenceValue == null)
                Debug.LogWarning($"[{def.Label}] VFX chưa gán: {it.propertyPath}");
        }
    }

    private static void SetSpriteIfExists(SerializedObject so, string field, string path)
    {
        SerializedProperty prop = so.FindProperty(field);
        if (prop == null) return;

        Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (sprite != null) prop.objectReferenceValue = sprite;
    }

    private static MonoBehaviour FindAi(GameObject root)
    {
        foreach (MonoBehaviour mb in root.GetComponents<MonoBehaviour>())
        {
            if (mb == null) continue;
            string n = mb.GetType().Name;
            if (n.EndsWith("BossAI")) return mb;
        }
        return null;
    }

    // ---------------- Nối vào map ----------------
    private static void WireIntoMap(BossDef def, GameObject prefab)
    {
        Scene scene = SceneManager.GetActiveScene();
        if (scene.path != ScenePath)
            scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

        MapManager manager = Object.FindFirstObjectByType<MapManager>();
        if (manager == null)
        {
            Debug.LogError("Không thấy MapManager trong GameScene.");
            return;
        }

        var so = new SerializedObject(manager);
        SerializedProperty maps = so.FindProperty("maps");

        if (maps.arraySize <= def.MapIndex)
        {
            Debug.LogError($"MapManager chỉ có {maps.arraySize} map, cần map {def.MapIndex + 1}.");
            return;
        }

        SerializedProperty target = maps.GetArrayElementAtIndex(def.MapIndex);
        target.FindPropertyRelative("bossPrefab").objectReferenceValue = prefab;
        target.FindPropertyRelative("bossLives").intValue = def.Lives;
        target.FindPropertyRelative("bossHealth").intValue = def.HealthPerLife;

        so.ApplyModifiedProperties();
        EditorUtility.SetDirty(manager);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);

        Debug.Log($"[{def.Label}] Map {def.MapIndex + 1} đã có trùm: {def.Lives} mạng × {def.HealthPerLife} máu.");
    }

    private static int NameIndex(string spriteName)
    {
        int i = spriteName.LastIndexOf('_');
        return int.TryParse(spriteName.Substring(i + 1), out int n) ? n : 0;
    }

    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = System.IO.Path.GetDirectoryName(path).Replace('\\', '/');
        string leaf = System.IO.Path.GetFileName(path);
        if (!AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, leaf);
    }
}
