using System;
using UnityEngine;

// Một loại quái có thể sinh ra, kèm trọng số để chọn ngẫu nhiên.
[Serializable]
public class EnemySpawnEntry
{
    public GameObject prefab;

    [Tooltip("Tổng số con loại này phải sinh ra trong đợt.")]
    [Min(1)] public int count = 12;

    [Tooltip("Số con loại này được sống cùng lúc. 0 = không giới hạn riêng.")]
    [Min(0)] public int maxAlive = 0;

    [Tooltip("Trễ bao nhiêu giây kể từ đầu đợt thì loại này mới bắt đầu ra. " +
             "Dùng để tinh nhuệ ra muộn hơn lính thường trong CÙNG một đợt.")]
    [Min(0f)] public float spawnDelay = 0f;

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

    // Biên map hiện tại. Quái ra ở viền map rồi chạy vào, không ra ngoài map.
    private float mapCenterX;
    private float mapHalfWidth = 17f;
    private float mapHalfHeight = 10f;

    private MapTerrainEffects terrainEffects;
    private WaveSettings settings;
    private float nextSpawnTime;
    private float waveStartTime;
    private int[] spawnedPerType;
    private int[] quotaPerType;

    // Đợt này còn phải sinh thêm bao nhiêu con (tổng mọi loại).
    public int RemainingSpawns
    {
        get
        {
            if (quotaPerType == null || spawnedPerType == null) return 0;
            int total = 0;
            for (int i = 0; i < quotaPerType.Length; i++)
                total += Mathf.Max(0, quotaPerType[i] - spawnedPerType[i]);
            return total;
        }
    }

    // Đã sinh đủ tổng số của mọi loại chưa.
    public bool AllSpawned => RemainingSpawns == 0;

    // Số quái CÒN TRÊN SÂN, kể cả con đang chạy animation chết.
    //
    // Không lọc theo CurrentHealth > 0: khi hết máu, xác vẫn nằm thêm deathDelay
    // (1,2s) mới bị xoá. Nếu đếm theo máu thì map chuyển ngay lúc thanh máu về 0,
    // trong khi Player vẫn thấy con quái (hoặc trùm) đang đổ xuống.
    public int AliveCount
    {
        get
        {
            if (enemiesParent == null) return 0;
            return enemiesParent.GetComponentsInChildren<EnemyHealth>().Length;
        }
    }

    public void ConfigureForWave(WaveSettings wave)
    {
        settings = wave;
        nextSpawnTime = Time.time;
        waveStartTime = Time.time;

        // Nạp số lượng phải sinh của từng loại trong đợt này.
        int n = wave != null && wave.enemies != null ? wave.enemies.Length : 0;
        quotaPerType = new int[n];
        spawnedPerType = new int[n];
        int total = 0;
        for (int i = 0; i < n; i++)
        {
            EnemySpawnEntry e = wave.enemies[i];
            quotaPerType[i] = e != null && e.prefab != null ? Mathf.Max(1, e.count) : 0;
            total += quotaPerType[i];
        }

        Debug.Log($"[Spawner] Đợt bắt đầu: {n} loại, tổng {total} con.");

        // Đồng bộ cả quái đặt sẵn trong scene ở Wave 1.
        // Không đụng tới trùm: nó có máu/tốc độ riêng, ghi đè sẽ làm trùm yếu đi
        // và chạy chậm lại giữa trận.
        if (enemiesParent != null)
            foreach (EnemyHealth enemy in enemiesParent.GetComponentsInChildren<EnemyHealth>())
            {
                if (enemy.MaxLives > 1) continue;
                ConfigureEnemy(enemy.gameObject);
            }
    }

    private static int CountValid(EnemySpawnEntry[] list)
    {
        int n = 0;
        if (list != null)
            foreach (EnemySpawnEntry e in list)
                if (e != null && e.prefab != null) n++;
        return n;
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

    // Trùm đang sống (loại có nhiều mạng). Null nếu chưa ra.
    // Phải tìm trong enemiesParent, không phải trong chính spawner: quái được
    // Instantiate làm con của enemiesParent nên không nằm dưới spawner.
    public EnemyHealth ActiveBoss
    {
        get
        {
            if (enemiesParent == null) return null;
            foreach (EnemyHealth h in enemiesParent.GetComponentsInChildren<EnemyHealth>(true))
            {
                if (h.MaxLives > 1 && h.CurrentHealth > 0) return h;
            }
            return null;
        }
    }

    // Sinh trùm ở giữa map. Gọi khi đã giết sạch quái thường.
    public void SpawnBoss(GameObject bossPrefab, int lives, int healthPerLife)
    {
        if (bossPrefab == null || enemiesParent == null || player == null) return;

        Vector2 position = new Vector2(
            player.position.x + Mathf.Sign(player.position.x - mapCenterX + 0.01f) * -3f,
            player.position.y);

        GameObject boss = Instantiate(bossPrefab, position, Quaternion.identity, enemiesParent);

        EnemyHealth bossHealth = boss.GetComponent<EnemyHealth>();
        if (bossHealth != null)
        {
            bossHealth.InitializeLives(lives);
            bossHealth.InitializeHealth(healthPerLife);
        }

        EnemyController controller = boss.GetComponent<EnemyController>();
        if (controller != null && player != null)
        {
            controller.SetTarget(player);
        }

        Debug.Log($"[Spawner] Trùm ra trận: {bossPrefab.name}, {lives} mạng × {healthPerLife} máu, " +
                  $"tốc độ {(controller != null ? controller.MoveSpeed : 0f)}.");
    }

    private void Update()
    {
        if (settings == null || player == null ||
            enemiesParent == null || gameplayCamera == null || Time.time < nextSpawnTime)
            return;

        // Sinh đủ tổng số của mọi loại thì dừng.
        if (AllSpawned)
        {
            return;
        }

        nextSpawnTime = Time.time + Mathf.Max(0.05f, settings.spawnInterval);
        if (AliveCount < Mathf.Max(1, settings.maxEnemiesAlive)) SpawnEnemy();
    }

    // Chọn loại quái còn chỉ tiêu, đã hết spawnDelay, và chưa vượt cap sống riêng.
    private int PickType()
    {
        if (settings == null || settings.enemies == null || quotaPerType == null)
        {
            return -1;
        }

        float elapsed = Time.time - waveStartTime;
        int chosen = -1;
        int candidates = 0;
        for (int i = 0; i < quotaPerType.Length; i++)
        {
            if (spawnedPerType[i] >= quotaPerType[i]) continue;

            EnemySpawnEntry e = settings.enemies[i];
            if (e == null || e.prefab == null) continue;
            if (e.spawnDelay > 0f && elapsed < e.spawnDelay) continue;
            if (!UnderCap(e)) continue;

            candidates++;
            if (UnityEngine.Random.Range(0, candidates) == 0) chosen = i;
        }
        return chosen;
    }

    // Loại này còn dưới cap sống riêng không.
    private bool UnderCap(EnemySpawnEntry entry)
    {
        if (entry.maxAlive <= 0) return true;

        int alive = 0;
        if (enemiesParent != null)
            foreach (EnemyHealth enemy in enemiesParent.GetComponentsInChildren<EnemyHealth>())
                if (enemy.CurrentHealth > 0 && enemy.name.StartsWith(entry.prefab.name))
                    alive++;
        return alive < entry.maxAlive;
    }

    private void SpawnEnemy()
    {
        int type = PickType();
        if (type < 0)
        {
            return;
        }

        GameObject prefab = settings.enemies[type].prefab;
        if (prefab == null)
        {
            return;
        }

        // Không sinh ngay trên Player, kể cả khi camera chưa cập nhật frame đầu.
        Vector3 chosen = Vector3.zero;
        bool found = false;

        for (int attempt = 0; attempt < 16; attempt++)
        {
            Vector3 position = GetSpawnPosition();
            if (Vector2.Distance(position, player.position) < minimumPlayerDistance) continue;
            chosen = position;
            found = true;
            break;
        }

        // Player đứng sát viền map: mọi điểm trên viền đều quá gần. Vẫn phải
        // sinh, nếu không sẽ kẹt không bao giờ hết đợt. Chọn cạnh xa Player nhất.
        if (!found) chosen = GetFarthestEdgePoint();

        GameObject enemy = Instantiate(prefab, chosen, Quaternion.identity, enemiesParent);
        ConfigureEnemy(enemy);
        spawnedPerType[type]++;
        int done = 0;
        foreach (int s in spawnedPerType) done += s;
        Debug.Log($"[Spawner] Sinh {prefab.name} ({done}/{done + RemainingSpawns})");
    }

    // Điểm trên viền map xa Player nhất — dùng khi không tìm được chỗ đủ xa.
    private Vector3 GetFarthestEdgePoint()
    {
        float margin = Mathf.Max(0.1f, spawnMargin);
        float left = mapCenterX - mapHalfWidth + margin;
        float right = mapCenterX + mapHalfWidth - margin;
        float bottom = -mapHalfHeight + margin;
        float top = mapHalfHeight - margin;
        float z = player != null ? player.position.z : 0f;
        float px = player != null ? player.position.x : mapCenterX;
        float py = player != null ? player.position.y : 0f;

        // Bốn điểm giữa mỗi cạnh.
        Vector3[] candidates =
        {
            new Vector3(left, Mathf.Clamp(py, bottom, top), z),
            new Vector3(right, Mathf.Clamp(py, bottom, top), z),
            new Vector3(Mathf.Clamp(px, left, right), bottom, z),
            new Vector3(Mathf.Clamp(px, left, right), top, z),
        };

        Vector3 best = candidates[0];
        float bestDistance = -1f;
        foreach (Vector3 c in candidates)
        {
            float d = Vector2.Distance(c, player != null ? player.position : c);
            if (d > bestDistance) { bestDistance = d; best = c; }
        }
        return best;
    }

    private void ConfigureEnemy(GameObject enemy)
    {
        EnemyController controller = enemy.GetComponent<EnemyController>();
        if (controller != null)
        {
            controller.SetTarget(player);
            controller.SetMoveSpeed(settings.enemySpeed);
        }

        // Cung thủ giữ khoảng cách thay vì lao vào.
        EnemyRangedMovement ranged = enemy.GetComponent<EnemyRangedMovement>();
        if (ranged != null)
        {
            ranged.SetTarget(player);
            ranged.SetMoveSpeed(settings.enemySpeed);
        }

        // Máu lấy thẳng từ prefab (mỗi prefab đã ghi maxHealth riêng:
        // lính thường 10, cung thủ 8, tinh nhuệ 300).
        EnemyHealth health = enemy.GetComponent<EnemyHealth>();
        if (health != null)
        {
            health.InitializeHealth(health.MaxHealth);
            Debug.Log($"[Spawner] {enemy.name} HP={health.MaxHealth}");
        }
    }

    // Phím tắt N: coi như đã sinh đủ, để đợt kết thúc ngay sau khi dọn sân.
    public void SkipRemainingSpawns()
    {
        if (spawnedPerType == null || quotaPerType == null) return;
        for (int i = 0; i < spawnedPerType.Length; i++)
            spawnedPerType[i] = quotaPerType[i];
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

    /// <summary>
    /// Quái ra ở VIỀN map rồi chạy vào đánh Player.
    ///
    /// Trước đây quái ra ở rìa camera, nên khi Player đứng sát biên thì quái
    /// sinh ra ngoài map (X ~27 trong khi map chỉ tới 18) — trông như quái
    /// từ ngoài bay vào. Giờ vị trí sinh bị kẹp vào trong viền map.
    /// </summary>
    private Vector3 GetSpawnPosition()
    {
        // Moon: thử hố đỏ ở một nửa lượt sinh, còn lại vẫn từ biên.
        if (terrainEffects == null) terrainEffects = FindFirstObjectByType<MapTerrainEffects>();
        Vector3 crater;
        if (terrainEffects != null && player != null && UnityEngine.Random.value < 0.5f &&
            terrainEffects.TryGetMoonSpawn(player.position, minimumPlayerDistance, out crater) &&
            Mathf.Abs(crater.x - mapCenterX) <= mapHalfWidth - 0.5f &&
            Mathf.Abs(crater.y) <= mapHalfHeight - 0.5f)
            return crater;

        float margin = Mathf.Max(0.1f, spawnMargin);

        // Viền trong của map (chừa margin để thân quái không lòi ra ngoài).
        float left = mapCenterX - mapHalfWidth + margin;
        float right = mapCenterX + mapHalfWidth - margin;
        float bottom = -mapHalfHeight + margin;
        float top = mapHalfHeight - margin;

        // Nếu map quá hẹp thì lùi về tâm cho an toàn.
        if (right <= left) { left = mapCenterX - 0.5f; right = mapCenterX + 0.5f; }
        if (top <= bottom) { bottom = -0.5f; top = 0.5f; }

        float z = player != null ? player.position.z : 0f;

        // Chọn 1 trong 4 cạnh của map.
        switch (UnityEngine.Random.Range(0, 4))
        {
            case 0: return new Vector3(left, UnityEngine.Random.Range(bottom, top), z);
            case 1: return new Vector3(right, UnityEngine.Random.Range(bottom, top), z);
            case 2: return new Vector3(UnityEngine.Random.Range(left, right), bottom, z);
            default: return new Vector3(UnityEngine.Random.Range(left, right), top, z);
        }
    }

    // MapManager gọi khi đổi map để spawner biết viền map hiện tại.
    public void SetMapBounds(float centerX, float halfWidth, float halfHeight)
    {
        mapCenterX = centerX;
        mapHalfWidth = Mathf.Max(1f, halfWidth);
        mapHalfHeight = Mathf.Max(1f, halfHeight);
    }
}
