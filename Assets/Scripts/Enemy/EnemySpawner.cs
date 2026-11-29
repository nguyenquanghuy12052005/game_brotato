using System;
using UnityEngine;

// Một loại quái có thể sinh ra, kèm trọng số để chọn ngẫu nhiên.
[Serializable]
public class EnemySpawnEntry
{
    public GameObject prefab;
    [Min(0f)] public float weight = 1f;
}

public class EnemySpawner : MonoBehaviour
{
    [SerializeField] private GameObject enemyPrefab;
    [SerializeField] private EnemySpawnEntry[] enemies;

    [SerializeField] private Transform player;
    [SerializeField] private Transform enemiesParent;
    [SerializeField] private Camera gameplayCamera;
    [SerializeField, Min(0.1f)] private float spawnMargin = 1f;
    [SerializeField, Min(0f)] private float minimumPlayerDistance = 3f;

    private WaveSettings settings;
    private float nextSpawnTime;
    private int spawnedThisWave;
    private int spawnTarget = -1;

    // Đợt này còn phải sinh thêm bao nhiêu con.
    public int RemainingSpawns =>
        spawnTarget < 0 ? 0 : Mathf.Max(0, spawnTarget - spawnedThisWave);

    // Đã sinh đủ tổng số chưa.
    public bool AllSpawned => spawnTarget >= 0 && spawnedThisWave >= spawnTarget;

    public int AliveCount
    {
        get
        {
            if (enemiesParent == null) return 0;
            int count = 0;
            foreach (EnemyHealth enemy in enemiesParent.GetComponentsInChildren<EnemyHealth>())
                if (enemy.CurrentHealth > 0) count++;
            return count;
        }
    }

    public void ConfigureForWave(WaveSettings wave)
    {
        settings = wave;
        nextSpawnTime = Time.time;
        spawnedThisWave = 0;
        spawnTarget = wave != null ? Mathf.Max(1, wave.totalToSpawn) : -1;

        // Đồng bộ cả quái đặt sẵn trong scene ở Wave 1.
        if (enemiesParent != null)
            foreach (EnemyHealth enemy in enemiesParent.GetComponentsInChildren<EnemyHealth>())
                ConfigureEnemy(enemy.gameObject);
    }

    // MapManager gọi khi đổi map: thay bảng màu quái.
    public void SetEnemyTypes(EnemySpawnEntry[] types)
    {
        enemies = types;

        int count = 0;
        if (enemies != null)
            foreach (EnemySpawnEntry entry in enemies)
                if (entry != null && entry.prefab != null) count++;
        Debug.Log($"[Spawner] Bảng quái mới: {count} loại.");
    }

    private void Update()
    {
        if (settings == null || player == null ||
            enemiesParent == null || gameplayCamera == null || Time.time < nextSpawnTime)
            return;

        // Sinh đủ tổng số thì dừng, không sinh thêm.
        if (AllSpawned)
        {
            return;
        }

        nextSpawnTime = Time.time + Mathf.Max(0.05f, settings.spawnInterval);
        if (AliveCount < Mathf.Max(1, settings.maxEnemiesAlive)) SpawnEnemy();
    }

    // Chọn loại quái theo trọng số. Danh sách rỗng thì dùng enemyPrefab cũ.
    private GameObject PickPrefab()
    {
        if (enemies == null || enemies.Length == 0)
        {
            return enemyPrefab;
        }

        float total = 0f;
        foreach (EnemySpawnEntry entry in enemies)
        {
            if (entry != null && entry.prefab != null) total += Mathf.Max(0f, entry.weight);
        }
        if (total <= 0f)
        {
            return enemyPrefab;
        }

        float roll = UnityEngine.Random.Range(0f, total);
        foreach (EnemySpawnEntry entry in enemies)
        {
            if (entry == null || entry.prefab == null) continue;
            roll -= Mathf.Max(0f, entry.weight);
            if (roll <= 0f) return entry.prefab;
        }
        return enemyPrefab;
    }

    private void SpawnEnemy()
    {
        GameObject prefab = PickPrefab();
        if (prefab == null)
        {
            return;
        }

        // Không sinh ngay trên Player, kể cả khi camera chưa kịp cập nhật frame đầu.
        for (int attempt = 0; attempt < 16; attempt++)
        {
            Vector3 position = GetSpawnPosition();
            if (Vector2.Distance(position, player.position) < minimumPlayerDistance) continue;
            GameObject enemy = Instantiate(prefab, position, Quaternion.identity, enemiesParent);
            ConfigureEnemy(enemy);
            spawnedThisWave++;
            Debug.Log($"[Spawner] Sinh quái: {prefab.name} ({spawnedThisWave}/{spawnTarget})");
            return;
        }
    }

    private void ConfigureEnemy(GameObject enemy)
    {
        EnemyController controller = enemy.GetComponent<EnemyController>();
        if (controller != null)
        {
            controller.SetTarget(player);
            controller.SetMoveSpeed(settings.enemySpeed);
        }

        // Cung thủ giữ khoảng cách thay vì lao vào; máu chỉ còn 80% lính thường.
        EnemyRangedMovement ranged = enemy.GetComponent<EnemyRangedMovement>();
        if (ranged != null)
        {
            ranged.SetTarget(player);
            ranged.SetMoveSpeed(settings.enemySpeed);
        }

        EnemyHealth health = enemy.GetComponent<EnemyHealth>();
        if (health != null)
        {
            health.InitializeHealth(ranged != null
                ? Mathf.Max(1, Mathf.RoundToInt(settings.enemyHealth * 0.8f))
                : settings.enemyHealth);
        }
    }

    // Phím tắt N: coi như đã sinh đủ, để đợt kết thúc ngay sau khi dọn sân.
    public void SkipRemainingSpawns()
    {
        if (spawnTarget >= 0) spawnedThisWave = spawnTarget;
    }

    public void ClearEnemies()
    {
        if (enemiesParent == null) return;
        foreach (EnemyHealth enemy in enemiesParent.GetComponentsInChildren<EnemyHealth>())
        {
            enemy.gameObject.SetActive(false);
            Destroy(enemy.gameObject);
        }
    }

    private Vector3 GetSpawnPosition()
    {
        float halfHeight = gameplayCamera.orthographicSize;
        float halfWidth = halfHeight * gameplayCamera.aspect;
        Vector3 center = gameplayCamera.transform.position;
        float margin = Mathf.Max(0.1f, spawnMargin);
        float left = center.x - halfWidth - margin;
        float right = center.x + halfWidth + margin;
        float bottom = center.y - halfHeight - margin;
        float top = center.y + halfHeight + margin;
        switch (UnityEngine.Random.Range(0, 4))
        {
            case 0: return new Vector3(left, UnityEngine.Random.Range(bottom, top), player.position.z);
            case 1: return new Vector3(right, UnityEngine.Random.Range(bottom, top), player.position.z);
            case 2: return new Vector3(UnityEngine.Random.Range(left, right), bottom, player.position.z);
            default: return new Vector3(UnityEngine.Random.Range(left, right), top, player.position.z);
        }
    }
}
