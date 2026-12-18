using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Công cụ Editor dùng để chép 3 root nhân vật (Gun, Melee, Mage) từ scene test sang Gameplay.unity.
/// <summary>
/// Copies the three existing character-test roots into Gameplay while letting Unity remap
/// serialized references inside each copied hierarchy.
/// </summary>
public static class GameplayCharacterSelectionSetup
{
    private const string GameplayPath = "Assets/Scenes/Main/Gameplay.unity";
    private const string ReferencePath = "Assets/Scenes/DevTest/CharacterProgressionTest.unity";

    // Mở tạm scene tham chiếu ở chế độ Additive để sao chép 3 hệ nhân vật sang Gameplay và nối lại tham chiếu.
    [MenuItem("Tools/Brotato/Setup Gameplay Character Selection")]
    private static void SetupGameplayCharacterSelection()
    {
        Scene gameplay = SceneManager.GetSceneByPath(GameplayPath);
        if (!gameplay.IsValid() || !gameplay.isLoaded)
        {
            Debug.LogError("Hãy mở Assets/Scenes/Main/Gameplay.unity trước khi chạy công cụ này.");
            return;
        }

        if (FindRoot<CharacterProgressionTest>(gameplay) != null)
        {
            Debug.LogError("Gameplay đã có CharacterProgressionTest; dừng để tránh nhân đôi hệ thống.");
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

        // NOTE: Đọc reference qua SerializedObject và gán lại sau khi Instantiate sang scene đích
        // để tránh mất liên kết hoặc trỏ nhầm sang object thuộc scene tham chiếu sắp đóng.
        SerializedObject sourceSerialized = new SerializedObject(sourceManager);
        GameObject sourceGun = sourceSerialized.FindProperty("gunRoot").objectReferenceValue as GameObject;
        GameObject sourceMelee = sourceSerialized.FindProperty("meleeRoot").objectReferenceValue as GameObject;
        GameObject sourceMage = sourceSerialized.FindProperty("mageRoot").objectReferenceValue as GameObject;
        if (sourceGun == null || sourceMelee == null || sourceMage == null)
        {
            EditorSceneManager.CloseScene(reference, true);
            Debug.LogError("Scene tham chiếu thiếu một trong ba root Gun, Melee hoặc Mage.");
            return;
        }

        GameObject gunRoot = CopyRoot(sourceGun, gameplay);
        GameObject meleeRoot = CopyRoot(sourceMelee, gameplay);
        GameObject mageRoot = CopyRoot(sourceMage, gameplay);
        GameObject managerRoot = CopyRoot(sourceManager.gameObject, gameplay);
        CharacterProgressionTest manager = managerRoot.GetComponent<CharacterProgressionTest>();
        SerializedObject managerSerialized = new SerializedObject(manager);
        managerSerialized.FindProperty("gunRoot").objectReferenceValue = gunRoot;
        managerSerialized.FindProperty("meleeRoot").objectReferenceValue = meleeRoot;
        managerSerialized.FindProperty("mageRoot").objectReferenceValue = mageRoot;
        managerSerialized.ApplyModifiedPropertiesWithoutUndo();

        // NOTE: Giữ lại camera/player/enemy cũ ở trạng thái tắt thay vì xóa hẳn để dễ đối chiếu hoặc rollback khi cần.
        SetRootActive(gameplay, "Main Camera", false);
        SetRootActive(gameplay, "Player", false);
        SetRootActive(gameplay, "Enemy", false);

        EditorSceneManager.CloseScene(reference, true);
        EditorSceneManager.MarkSceneDirty(gameplay);
        EditorSceneManager.SaveScene(gameplay);
        Debug.Log("Gameplay đã có chọn hệ Gun/Melee/Mage. Các object cũ được giữ trong scene nhưng tắt để tránh trùng camera/điều khiển.");
    }

    // Nhân bản một root object và chuyển sang scene đích.
    private static GameObject CopyRoot(GameObject source, Scene destination)
    {
        GameObject copy = Object.Instantiate(source);
        copy.name = source.name;
        SceneManager.MoveGameObjectToScene(copy, destination);
        return copy;
    }

    // Tìm component T ở tầng root của scene.
    private static T FindRoot<T>(Scene scene) where T : Component
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            T component = root.GetComponent<T>();
            if (component != null) return component;
        }
        return null;
    }

    // Bật hoặc tắt toàn bộ root object trùng tên trong scene.
    private static void SetRootActive(Scene scene, string objectName, bool active)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
            if (root.name == objectName)
                root.SetActive(active);
    }
}
