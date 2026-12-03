using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Dựng trùm Xương khô từ đầu tới cuối, bấm một lần là xong:
///   1. Sinh 8 clip + AnimatorController từ Skeleton_Animations.png
///   2. Gắn đủ component vào SkeletonBoss.prefab (Animator, EnemyHealth,
///      EnemyController, EnemyMeleeAttack, SkeletonBossAI)
///   3. Nối prefab vào map 2 của MapManager trong GameScene
///
/// CHẠY: Tools > Brotato > Dựng Trùm Xương Khô
/// </summary>
public static class SkeletonBossSetup
{
    private const string ScenePath = "Assets/Scenes/GameScene.unity";
    private const string Folder = "Assets/Prefabs/Enemy/Boss/Skeleton";
    private const string SheetPath = Folder + "/Animations/Skeleton_Animations.png";
    private const string PrefabPath = Folder + "/SkeletonBoss.prefab";
    private const string ControllerPath = Folder + "/SkeletonBoss.controller";
    private const string ClipsFolder = Folder + "/Animations/Clips";

    private const float FrameTime = 0.1f;
    private const int BossHealthPerLife = 300;
    private const int BossLives = 2;

    // Sprite trùm cao 1,27 unit, Player cao 1,87. Phóng 2,0 lần -> trùm ~2,55 unit
    // (cao hơn Player khoảng 36%), đủ to để thấy rõ là trùm.
    private const float BossScale = 2f;

    // Player chạy 5 unit/giây; trùm 3,75 = 75% tốc độ Player.
    private const float BossMoveSpeed = 3.75f;

    // Tên state -> hàng trong lưới sprite (4 cột x 8 hàng).
    private static readonly (string name, int row, bool loop)[] Clips =
    {
        ("Idle", 0, true), ("Walk", 1, true), ("Dash", 2, false),
        ("SpinSlash", 3, false), ("Jump", 4, false), ("Roar", 5, false),
        ("Attack", 6, false), ("Death", 7, false),
    };

    [MenuItem("Tools/Brotato/Dựng Trùm Xương Khô")]
    public static void Build()
    {
        if (EditorApplication.isPlaying)
        {
            Debug.LogError("Hãy thoát Play Mode trước.");
            return;
        }

        AnimatorController controller = BuildAnimations();
        if (controller == null) return;

        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        if (prefab == null)
        {
            Debug.LogError("Không thấy prefab: " + PrefabPath);
            return;
        }

        WirePrefab(prefab, controller);
        WireIntoMap2(prefab);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[Skeleton] Xong: animation + component + map 2.");
    }

    // ---------------- 1. Animation ----------------
    private static AnimatorController BuildAnimations()
    {
        Object[] assets = AssetDatabase.LoadAllAssetsAtPath(SheetPath);
        var sprites = new List<Sprite>();
        foreach (Object a in assets)
            if (a is Sprite s) sprites.Add(s);

        if (sprites.Count < 32)
        {
            Debug.LogError($"[Skeleton] Cần 32 sprite, thấy {sprites.Count}. " +
                           "Kiểm tra Sprite Mode = Multiple rồi bấm Apply.");
            return null;
        }

        sprites.Sort((a, b) => NameIndex(a.name).CompareTo(NameIndex(b.name)));
        EnsureFolder(ClipsFolder);

        var controller =
            AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
        if (controller == null)
            controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);

        foreach ((string name, int row, bool loop) in Clips)
            AddState(controller, name, BuildClip(name, sprites, row, loop));

        return controller;
    }

    private static AnimationClip BuildClip(string name, List<Sprite> sprites, int row, bool loop)
    {
        string path = $"{ClipsFolder}/Skeleton_{name}.anim";
        AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
        if (clip == null)
        {
            clip = new AnimationClip();
            AssetDatabase.CreateAsset(clip, path);
        }

        var binding = new EditorCurveBinding
        {
            type = typeof(SpriteRenderer),
            path = "",
            propertyName = "m_Sprite"
        };

        var keys = new ObjectReferenceKeyframe[4];
        for (int col = 0; col < 4; col++)
        {
            int index = row * 4 + col;
            keys[col] = new ObjectReferenceKeyframe
            {
                time = col * FrameTime,
                value = index < sprites.Count ? sprites[index] : null
            };
        }

        AnimationUtility.SetObjectReferenceCurve(clip, binding, keys);

        var settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = loop;
        AnimationUtility.SetAnimationClipSettings(clip, settings);

        EditorUtility.SetDirty(clip);
        return clip;
    }

    private static void AddState(AnimatorController controller, string name, Motion clip)
    {
        AnimatorStateMachine machine = controller.layers[0].stateMachine;
        foreach (ChildAnimatorState child in machine.states)
            if (child.state.name == name) return;

        machine.AddState(name).motion = clip;
    }

    // ---------------- 2. Component ----------------
    private static void WirePrefab(GameObject prefab, AnimatorController controller)
    {
        GameObject root = PrefabUtility.InstantiatePrefab(prefab) as GameObject;

        try
        {
            // Trùm phải to hơn Player một chút. Sprite cao 1,27 unit còn Player
            // cao 1,87, nên phóng 1,7 lần để trùm cao ~2,15 unit.
            root.transform.localScale = new Vector3(BossScale, BossScale, 1f);

            // Animator
            Animator animator = root.GetComponent<Animator>();
            if (animator == null) animator = root.AddComponent<Animator>();
            animator.runtimeAnimatorController = controller;

            // Va chạm: Trigger để đạn bắn trúng và Player đẩy được.
            // Kích thước tính theo sprite gốc (trước scale), nên đặt vừa thân.
            CapsuleCollider2D col = root.GetComponent<CapsuleCollider2D>();
            if (col == null) col = root.AddComponent<CapsuleCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(0.65f, 1.2f);
            col.offset = new Vector2(0f, 0.6f);

            // EnemyHealth phải có trước để SkeletonBossAI lấy được.
            EnemyHealth health = root.GetComponent<EnemyHealth>();
            if (health == null) health = root.AddComponent<EnemyHealth>();

            EnemyController move = root.GetComponent<EnemyController>();
            if (move == null) move = root.AddComponent<EnemyController>();

            // Player chạy 5 unit/giây. Trùm 4,5 — gần bằng nhưng vẫn chậm hơn
            // một chút nên Player còn né được.
            var moveSo = new SerializedObject(move);
            moveSo.FindProperty("moveSpeed").floatValue = BossMoveSpeed;
            moveSo.ApplyModifiedProperties();

            EnemyMeleeAttack melee = root.GetComponent<EnemyMeleeAttack>();
            if (melee == null) melee = root.AddComponent<EnemyMeleeAttack>();

            SkeletonBossAI ai = root.GetComponent<SkeletonBossAI>();
            if (ai == null) ai = root.AddComponent<SkeletonBossAI>();

            // Gắn 3 sprite hiệu ứng cho 3 chiêu.
            var aiSo = new SerializedObject(ai);
            SetSprite(aiSo, "spinVfx", "Skeleton_SpinSlash");
            SetSprite(aiSo, "roarVfx", "Skeleton_RoarShockwave");
            SetSprite(aiSo, "dashVfx", "Skeleton_DashTrail");
            aiSo.ApplyModifiedProperties();

            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        }
        finally
        {
            Object.DestroyImmediate(root);
        }

        Debug.Log("[Skeleton] Đã gắn Animator + EnemyHealth + EnemyController " +
                  "+ EnemyMeleeAttack + SkeletonBossAI.");
    }

    // ---------------- 3. Nối vào map 2 ----------------
    private static void WireIntoMap2(GameObject prefab)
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

        // Map 2 = index 1 (Moon).
        if (maps.arraySize < 2)
        {
            Debug.LogError("MapManager chưa có map 2.");
            return;
        }

        SerializedProperty map2 = maps.GetArrayElementAtIndex(1);
        map2.FindPropertyRelative("bossPrefab").objectReferenceValue = prefab;
        map2.FindPropertyRelative("bossLives").intValue = BossLives;
        map2.FindPropertyRelative("bossHealth").intValue = BossHealthPerLife;

        // Map 1, 3, 4 chưa có trùm.
        for (int i = 0; i < maps.arraySize; i++)
        {
            if (i == 1) continue;
            SerializedProperty m = maps.GetArrayElementAtIndex(i);
            m.FindPropertyRelative("bossPrefab").objectReferenceValue = null;
            m.FindPropertyRelative("bossLives").intValue = BossLives;
            m.FindPropertyRelative("bossHealth").intValue = BossHealthPerLife;
        }

        so.ApplyModifiedProperties();
        EditorUtility.SetDirty(manager);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);

        Debug.Log("[Skeleton] Map 2 (Moon) đã có trùm: 4 mạng × 300 máu.");
    }

    // Gán sprite hiệu ứng theo tên file (bỏ đuôi _0 nếu Unity đặt tên vậy).
    private static void SetSprite(SerializedObject so, string field, string spriteBaseName)
    {
        string path = $"{Folder}/SkillAssets/{spriteBaseName}.png";

        // spriteMode Single: sprite chính có fileID 21300000.
        Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (sprite == null)
        {
            Debug.LogWarning($"[Skeleton] Không thấy sprite: {path}");
            return;
        }

        SerializedProperty prop = so.FindProperty(field);
        if (prop != null) prop.objectReferenceValue = sprite;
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
