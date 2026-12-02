using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Nối MapManager + 4 bảng màu quái vào GameScene rồi lưu.
/// Menu Tools > Brotato > Nối 4 map vào Scene.
/// </summary>
public static class MapSetupTool
{
    private const string ScenePath = "Assets/Scenes/GameScene.unity";
    private const string MapManagerName = "MapManager";

    // Mỗi map có 3 loại quái: lính thường, cung thủ, tinh nhuệ.
    // Tinh nhuệ ra muộn 15 giây so với đầu đợt.
    private const float EliteDelay = 15f;

    private static readonly (string biome, float centerX, string normal, string bow, string elite,
                              int normalCount, int bowCount, int eliteCount)[] Maps =
    {
        ("Forest",  0f,   "Normal/Brown/Enemy_Normal_Brown", "Bow/Brown/Enemy_Bow_Brown",
         "Elite/Green/Enemy_Elite_Green", 15, 10, 4),
        ("Moon",    42f,  "Normal/Green/Enemy_Normal_Green", "Bow/Green/Enemy_Bow_Green",
         "Elite/Green/Enemy_Elite_Green", 16, 11, 5),
        ("Inferno", 84f,  "Normal/Red/Enemy_Normal_Red", "Bow/Red/Enemy_Bow_Red",
         "Elite/Red/Enemy_Elite_Red", 17, 12, 6),
        ("Tundra",  126f, "Normal/Snow/Enemy_Normal_Snow", "Bow/Snow/Enemy_Bow_Snow",
         "Elite/Snow/Enemy_Elite_Snow", 18, 13, 7)
    };

    [MenuItem("Tools/Brotato/Nối 4 map vào Scene")]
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
        EnemySpawner spawner = Object.FindFirstObjectByType<EnemySpawner>();
        PlayerHealth health = Object.FindFirstObjectByType<PlayerHealth>();
        if (wave == null || spawner == null || health == null)
        {
            Debug.LogError("Thiếu WaveManager / EnemySpawner / PlayerHealth trong scene.");
            return;
        }

        // Tạo MapManager nếu chưa có.
        MapManager manager = Object.FindFirstObjectByType<MapManager>();
        if (manager == null)
        {
            GameObject holder = new GameObject(MapManagerName);
            manager = holder.AddComponent<MapManager>();
            Debug.Log("[Setup] Đã tạo object MapManager.");
        }

        SerializedObject map = new SerializedObject(manager);
        map.FindProperty("player").objectReferenceValue = health.transform;
        map.FindProperty("playerHealth").objectReferenceValue = health;
        map.FindProperty("enemySpawner").objectReferenceValue = spawner;
        map.FindProperty("playerController").objectReferenceValue =
            health.GetComponent<PlayerController>();

        SerializedProperty maps = map.FindProperty("maps");
        maps.arraySize = Maps.Length;
        for (int i = 0; i < Maps.Length; i++)
        {
            SerializedProperty element = maps.GetArrayElementAtIndex(i);
            element.FindPropertyRelative("biomeName").stringValue = Maps[i].biome;
            element.FindPropertyRelative("centerX").floatValue = Maps[i].centerX;

            SerializedProperty enemies = element.FindPropertyRelative("enemies");
            string[] paths = { Maps[i].normal, Maps[i].bow, Maps[i].elite };
            int[] counts = { Maps[i].normalCount, Maps[i].bowCount, Maps[i].eliteCount };
            int[] caps = { 10, 3, Maps[i].eliteCount };
            float[] delays = { 0f, 0f, EliteDelay };

            enemies.arraySize = paths.Length;
            for (int j = 0; j < paths.Length; j++)
            {
                string path = $"Assets/Prefabs/Enemy/{paths[j]}.prefab";
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (prefab == null)
                {
                    Debug.LogError("Thiếu prefab: " + path);
                    return;
                }
                SerializedProperty entry = enemies.GetArrayElementAtIndex(j);
                entry.FindPropertyRelative("prefab").objectReferenceValue = prefab;
                entry.FindPropertyRelative("count").intValue = counts[j];
                entry.FindPropertyRelative("maxAlive").intValue = caps[j];
                entry.FindPropertyRelative("spawnDelay").floatValue = delays[j];
            }
            Debug.Log($"[Setup] Map {i + 1} {Maps[i].biome}: tâm X {Maps[i].centerX}, " +
                      $"{counts[0]} lính + {counts[1]} cung thủ + {counts[2]} tinh nhuệ.");
        }
        map.ApplyModifiedProperties();

        // WaveManager cần biết MapManager.
        SerializedObject waveObject = new SerializedObject(wave);
        waveObject.FindProperty("mapManager").objectReferenceValue = manager;
        waveObject.ApplyModifiedProperties();

        EditorUtility.SetDirty(manager);
        EditorUtility.SetDirty(wave);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();

        Debug.Log("[Setup] Đã nối 4 map và lưu scene.");
    }
}
