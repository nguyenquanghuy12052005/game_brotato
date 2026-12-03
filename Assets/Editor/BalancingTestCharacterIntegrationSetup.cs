#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class BalancingTestCharacterIntegrationSetup
{
    private const string TestPath = "Assets/Scenes/BalancingTest.unity";
    private const string ReferencePath = "Assets/Scenes/CharacterProgressionTest.unity";

    [MenuItem("Tools/Brotato/Advance Balancing Test Progression to Level 15 (Play Mode)")]
    private static void AdvanceProgressionToLevel15()
    {
        AdvanceProgression(15);
    }

    [MenuItem("Tools/Brotato/Advance Balancing Test Progression to Level 40 (Play Mode)")]
    private static void AdvanceProgressionToLevel40()
    {
        AdvanceProgression(40);
    }

    private static void AdvanceProgression(int targetLevel)
    {
        if (!EditorApplication.isPlaying || SceneManager.GetActiveScene().name != "BalancingTest")
        {
            Debug.LogError("Lệnh này chỉ dùng trong BalancingTest Play Mode.");
            return;
        }

        MageExperience experience = Object.FindFirstObjectByType<MageExperience>();
        if (experience == null)
        {
            Debug.LogError("Không tìm thấy MageExperience dùng chung trong BalancingTest.");
            return;
        }

        int awards = 0;
        while (experience.Level < targetLevel && awards < 10000)
        {
            experience.AddExperience(1);
            awards++;
        }
        Debug.Log($"[BalancingTest Editor Hook] Progression advanced to requested level {targetLevel}; " +
                  $"current level {experience.Level}, " +
                  $"{awards} synthetic +1 EXP awards; this is not kill-earned EXP.");
    }

    [MenuItem("Tools/Brotato/Disable Balancing Test Player Damage (Play Mode)")]
    private static void DisableTestPlayerDamage() => SetTestPlayerDamage(false);

    [MenuItem("Tools/Brotato/Enable Balancing Test Player Damage (Play Mode)")]
    private static void EnableTestPlayerDamage() => SetTestPlayerDamage(true);

    private static void SetTestPlayerDamage(bool enabled)
    {
        if (!EditorApplication.isPlaying || SceneManager.GetActiveScene().name != "BalancingTest")
        {
            Debug.LogError("Lệnh này chỉ dùng trong BalancingTest Play Mode.");
            return;
        }

        PlayerHealth health = Object.FindFirstObjectByType<PlayerHealth>();
        if (health == null)
        {
            Debug.LogError("Không tìm thấy PlayerHealth đang hoạt động trong BalancingTest.");
            return;
        }

        health.SetDamageEnabled(enabled);
        Debug.Log($"[BalancingTest Editor Hook] Player damage enabled={enabled}; runtime only.");
    }

    [MenuItem("Tools/Brotato/Setup Balancing Test Live Character Progression")]
    private static void Setup()
    {
        Scene test = SceneManager.GetSceneByPath(TestPath);
        if (!test.IsValid() || !test.isLoaded)
        {
            Debug.LogError("Mở Assets/Scenes/BalancingTest.unity trước khi thiết lập.");
            return;
        }
        if (FindRoot<CharacterProgressionTest>(test) != null)
        {
            Debug.LogError("BalancingTest đã có CharacterProgressionTest; dừng để tránh tạo trùng.");
            return;
        }

        EnemySpawner spawner = FindRoot<EnemySpawner>(test);
        GameManager game = FindRoot<GameManager>(test);
        PlayerHealth originalPlayer = FindRoot<PlayerHealth>(test);
        if (spawner == null || game == null || originalPlayer == null)
        {
            Debug.LogError("BalancingTest thiếu EnemySpawner, GameManager hoặc PlayerHealth gốc.");
            return;
        }

        Scene reference = EditorSceneManager.OpenScene(ReferencePath, OpenSceneMode.Additive);
        CharacterProgressionTest sourceManager = FindRoot<CharacterProgressionTest>(reference);
        if (sourceManager == null)
        {
            EditorSceneManager.CloseScene(reference, true);
            Debug.LogError("Không tìm thấy CharacterProgressionTest trong scene tham chiếu.");
            return;
        }

        SerializedObject sourceData = new SerializedObject(sourceManager);
        GameObject sourceGun = sourceData.FindProperty("gunRoot").objectReferenceValue as GameObject;
        GameObject sourceMelee = sourceData.FindProperty("meleeRoot").objectReferenceValue as GameObject;
        GameObject sourceMage = sourceData.FindProperty("mageRoot").objectReferenceValue as GameObject;
        if (sourceGun == null || sourceMelee == null || sourceMage == null)
        {
            EditorSceneManager.CloseScene(reference, true);
            Debug.LogError("Scene tham chiếu thiếu root Gun, Melee hoặc Mage.");
            return;
        }

        GameObject gunRoot = CopyRoot(sourceGun, test);
        GameObject meleeRoot = CopyRoot(sourceMelee, test);
        GameObject mageRoot = CopyRoot(sourceMage, test);
        GameObject managerRoot = CopyRoot(sourceManager.gameObject, test);
        CharacterProgressionTest manager = managerRoot.GetComponent<CharacterProgressionTest>();
        SerializedObject managerData = new SerializedObject(manager);
        managerData.FindProperty("gunRoot").objectReferenceValue = gunRoot;
        managerData.FindProperty("meleeRoot").objectReferenceValue = meleeRoot;
        managerData.FindProperty("mageRoot").objectReferenceValue = mageRoot;
        managerData.FindProperty("liveRunMode").boolValue = true;
        managerData.FindProperty("liveEnemySpawner").objectReferenceValue = spawner;
        managerData.FindProperty("liveGameManager").objectReferenceValue = game;
        managerData.ApplyModifiedPropertiesWithoutUndo();

        SetIntegrated(gunRoot.GetComponentInChildren<GunSkillTestArena>(true));
        SetIntegrated(meleeRoot.GetComponentInChildren<MeleeController>(true));
        SetIntegrated(mageRoot.GetComponentInChildren<MageCombat>(true));
        gunRoot.SetActive(false);
        meleeRoot.SetActive(false);
        mageRoot.SetActive(false);
        managerRoot.transform.SetSiblingIndex(0);

        foreach (GameObject root in test.GetRootGameObjects())
        {
            if (root == managerRoot || root == gunRoot || root == meleeRoot || root == mageRoot) continue;
            if (root.name == "Player" || root.name == "Main Camera") root.SetActive(false);
        }
        BalancingRunExperience oldProgression = originalPlayer.GetComponent<BalancingRunExperience>();
        if (oldProgression != null) Undo.DestroyObjectImmediate(oldProgression);

        EditorSceneManager.CloseScene(reference, true);
        EditorSceneManager.MarkSceneDirty(test);
        EditorSceneManager.SaveScene(test);
        Debug.Log("BalancingTest đã nhận các root chọn hệ hiện có; CharacterProgressionTest dùng quái của EnemySpawner làm nguồn EXP, scene chính không đổi.");
    }

    private static void SetIntegrated(Object component)
    {
        if (component == null) return;
        var serialized = new SerializedObject(component);
        SerializedProperty integrated = serialized.FindProperty("integrated");
        if (integrated == null) return; // MageCombat receives Integrated before its inactive root is activated.
        integrated.boolValue = true;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private static GameObject CopyRoot(GameObject source, Scene destination)
    {
        GameObject copy = Object.Instantiate(source);
        copy.name = source.name;
        SceneManager.MoveGameObjectToScene(copy, destination);
        return copy;
    }

    private static T FindRoot<T>(Scene scene) where T : Component
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            T component = root.GetComponent<T>();
            if (component != null) return component;
        }
        return null;
    }
}
#endif
