using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Đặt lại cấu hình đợt cho GameScene.
///
/// Mỗi map là MỘT đợt duy nhất, kết thúc khi giết hết sạch quái — KHÔNG dùng
/// đồng hồ. Vì vậy duration phải là 0; đặt số giây sẽ khiến map tự chuyển
/// khi vẫn còn quái.
///
/// Danh sách quái của từng map nằm ở MapManager, không nằm ở WaveManager.
/// Menu Tools > Brotato > Đặt lại Wave theo loại quái.
/// </summary>
public static class WaveSetupTool
{
    private const string ScenePath = "Assets/Scenes/GameScene.unity";

    [MenuItem("Tools/Brotato/Đặt lại Wave theo loại quái")]
    public static void Apply()
    {
        if (EditorApplication.isPlaying)
        {
            Debug.LogError("Hãy thoát Play Mode trước.");
            return;
        }

        Scene scene = SceneManager.GetActiveScene();
        if (scene.path != ScenePath)
        {
            scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        }

        WaveManager wave = Object.FindFirstObjectByType<WaveManager>();
        if (wave == null)
        {
            Debug.LogError("Không tìm thấy WaveManager trong GameScene.");
            return;
        }

        SerializedObject serialized = new SerializedObject(wave);
        SerializedProperty waves = serialized.FindProperty("waves");

        // Một đợt cho mỗi map. duration = 0 để đợt chỉ kết thúc khi giết hết quái.
        waves.arraySize = 1;
        SetWave(waves.GetArrayElementAtIndex(0), 0f, 40, 10, 1.5f, 2f);

        // Danh sách quái để trống ở đây; WaveManager chép từ MapManager lúc chạy.
        SerializedProperty enemies =
            waves.GetArrayElementAtIndex(0).FindPropertyRelative("enemies");
        enemies.arraySize = 0;

        serialized.ApplyModifiedProperties();
        EditorUtility.SetDirty(wave);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();

        Debug.Log("[Setup] Đã đặt 1 đợt/map với duration = 0 (đợt kết thúc khi giết hết quái). " +
                  "Số quái của từng map vẫn lấy từ MapManager.");
    }

    private static void SetWave(SerializedProperty element, float duration, int alive,
        int health, float interval, float speed)
    {
        element.FindPropertyRelative("duration").floatValue = duration;
        element.FindPropertyRelative("maxEnemiesAlive").intValue = alive;
        element.FindPropertyRelative("enemyHealth").intValue = health;
        element.FindPropertyRelative("spawnInterval").floatValue = interval;
        element.FindPropertyRelative("enemySpeed").floatValue = speed;
    }
}
