using System;
using UnityEngine;

/// <summary>
/// Một map trong scene. Bốn biome đã dựng sẵn nằm cạnh nhau trên trục X,
/// cách nhau 42 đơn vị: Forest 0, Moon 42, Inferno 84, Tundra 126.
/// </summary>
[Serializable]
public class MapSettings
{
    public string biomeName = "Forest";
    public float centerX = 0f;
    [Tooltip("Quái được phép ra ở map này. Màu quái nên khớp màu biome.")]
    public EnemySpawnEntry[] enemies;

    [Tooltip("Trùm của map. Để trống nếu map không có trùm.")]
    public GameObject bossPrefab;
    [Tooltip("Số mạng của trùm. Mất 1 mạng thì hồi đầy máu.")]
    [Min(1)] public int bossLives = 4;
    [Tooltip("Máu mỗi mạng.")]
    [Min(1)] public int bossHealth = 300;
}

/// <summary>
/// Quản lý 4 map nằm chung một scene. Chuyển map = dời Player sang vùng kế,
/// xoá quái cũ, đổi bảng màu quái, hồi đầy máu.
/// </summary>
public class MapManager : MonoBehaviour
{
    [SerializeField] private Transform player;
    [SerializeField] private PlayerHealth playerHealth;
    [SerializeField] private PlayerController playerController;
    [SerializeField] private EnemySpawner enemySpawner;
    [SerializeField] private CameraFollow cameraFollow;
    [SerializeField] private MapSettings[] maps;

    [Header("Kích thước vùng chơi")]
    [Tooltip("Nửa bề rộng map, tính bằng unit. Map 30 ô thì 15.")]
    [SerializeField, Min(1f)] private float mapHalfWidth = 14f;
    [SerializeField, Min(1f)] private float mapHalfHeight = 8f;

    public Rect PlayBounds => new Rect(
        (CurrentSettings != null ? CurrentSettings.centerX : 0f) - mapHalfWidth,
        -mapHalfHeight, mapHalfWidth * 2f, mapHalfHeight * 2f);

    public int CurrentMap { get; private set; } = 0;
    public int TotalMaps => maps != null ? maps.Length : 0;
    public bool IsLastMap => CurrentMap >= TotalMaps - 1;
    public MapSettings CurrentSettings =>
        maps != null && maps.Length > 0 ? maps[Mathf.Clamp(CurrentMap, 0, maps.Length - 1)] : null;

    // Đưa bảng màu quái + biên map của map hiện tại vào.
    public void ApplyCurrentMap()
    {
        if (CurrentSettings == null)
        {
            return;
        }

        // Dùng các mảng trang trí đã có; không dựng lại map trong Editor.
        MapTerrainEffects terrain = GetComponent<MapTerrainEffects>();
        if (terrain == null) terrain = gameObject.AddComponent<MapTerrainEffects>();

        if (enemySpawner != null)
        {
            enemySpawner.SetEnemyTypes(CurrentSettings.enemies);
            // Quái ra ở viền map, nên spawner phải biết viền của map hiện tại.
            enemySpawner.SetMapBounds(CurrentSettings.centerX, mapHalfWidth, mapHalfHeight);
        }

        if (playerController != null)
        {
            playerController.SetMapBounds(CurrentSettings.centerX, mapHalfWidth, mapHalfHeight);
        }

        // Camera cũng bị kẹp vào biên map để không nhìn thấy ngoài map.
        if (cameraFollow == null && Camera.main != null)
        {
            cameraFollow = Camera.main.GetComponent<CameraFollow>();
        }
        if (cameraFollow != null)
        {
            cameraFollow.SetMapBounds(CurrentSettings.centerX, mapHalfWidth, mapHalfHeight);
        }
    }

    // Sang map kế: đổi bảng quái, dời Player về giữa vùng mới, hồi đầy máu.
    public void AdvanceToNextMap()
    {
        if (IsLastMap)
        {
            return;
        }

        CurrentMap++;
        ApplyCurrentMap();

        if (enemySpawner != null)
        {
            enemySpawner.ClearEnemies();
        }

        if (player != null)
        {
            player.position = new Vector3(CurrentSettings.centerX, 0f, player.position.z);
        }

        if (playerHealth != null)
        {
            playerHealth.RestoreFullHealth();
        }

        Debug.Log($"[Map] Sang map {CurrentMap + 1}/{TotalMaps}: {CurrentSettings.biomeName} " +
                  $"(tâm X = {CurrentSettings.centerX}).");
    }
}
