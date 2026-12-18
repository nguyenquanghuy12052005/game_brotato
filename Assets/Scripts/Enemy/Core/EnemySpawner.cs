using System;
using UnityEngine;

// Một loại quái có thể sinh ra, kèm trọng số để chọn ngẫu nhiên.
[Serializable]
public class EnemySpawnEntry
{
    // Prefab quái được spawn cho mục này.
    public GameObject prefab;
    // Trọng số xuất hiện khi chọn ngẫu nhiên (càng cao càng dễ ra).
    [Min(0f)] public float weight = 1f;
    // Thời gian (giây) từ lúc bắt đầu map trước khi loại quái này được phép xuất hiện.
    [Min(0f)] public float availableAfter;
    // Đánh dấu đây là quái tinh anh (Elite).
    public bool isElite;
}

// Bộ sinh quái theo cấu hình WaveSettings: kiểm soát tần suất spawn, giới hạn số quái sống,
// chọn loại quái theo trọng số/tinh anh và đồng bộ chỉ số cho từng quái khi vào trận.
public class EnemySpawner : MonoBehaviour
{
    // ======================== Cấu hình Inspector ========================
    [Header("Danh sách quái")]
    [Tooltip("Prefab quái mặc định dùng khi danh sách enemies trống hoặc không có mục hợp lệ.")]
    [SerializeField] private GameObject enemyPrefab;
    [Tooltip("Danh sách các loại quái có thể sinh ra kèm trọng số và thời điểm mở khoá.")]
    [SerializeField] private EnemySpawnEntry[] enemies;

    [Header("Tham chiếu & Vùng sinh")]
    [Tooltip("Transform của Player dùng để tính khoảng cách an toàn và làm mục tiêu đuổi theo.")]
    [SerializeField] private Transform player;
    [Tooltip("Transform cha chứa toàn bộ quái sinh ra nhằm quản lý và đếm số lượng sống.")]
    [SerializeField] private Transform enemiesParent;
    [Tooltip("Camera chính dùng để tính viền ngoài màn hình khi sinh quái ở chế độ thường.")]
    [SerializeField] private Camera gameplayCamera;
    [Tooltip("Khoảng đệm (đơn vị) cách mép camera hoặc mép bản đồ khi chọn vị trí spawn.")]
    [SerializeField, Min(0.1f)] private float spawnMargin = 1f;
    [Tooltip("Khoảng cách tối thiểu từ Player để không sinh quái đè trực tiếp lên người chơi.")]
    [SerializeField, Min(0f)] private float minimumPlayerDistance = 3f;

    // ======================== Trạng thái Runtime & Thống kê ========================

    private WaveSettings settings;
    private float nextSpawnTime;
    private GameObject phasePrefab;
    private bool liveMapSpawn;
    private Rect liveMapArea;
    private float liveMapStartedAt;
    private BalancingTerrain terrain;
    private int farmSpawns, farmElites;
    private const int EliteSpacing = 3;
    private const float MoonSpawnChance = .24f;

    internal void BindBalancingTerrain(BalancingTerrain value) => terrain = value;
    private readonly Collider2D[] spawnObstacles = new Collider2D[16];
    private EnemyHealth phaseBoss;
    private GameManager gameManager;
    private int spawnAttempts, spawnSuccesses, capBlocked, defeatedCount;

    internal PlayerHealth ActivePlayerHealth => player != null ? player.GetComponentInParent<PlayerHealth>() : null;
    public int SpawnAttempts => spawnAttempts;
    public int SpawnSuccesses => spawnSuccesses;
    public int CapBlocked => capBlocked;
    public int DefeatedCount => defeatedCount;
    public bool OwnsEnemy(EnemyHealth enemy) => enemy != null && enemiesParent != null &&
        enemy.gameObject.scene == gameObject.scene && enemy.transform.IsChildOf(enemiesParent);
    public EnemyHealth[] GetOwnedEnemies() => enemiesParent != null
        ? enemiesParent.GetComponentsInChildren<EnemyHealth>()
        : System.Array.Empty<EnemyHealth>();

    // Trả về con quái đầu tiên còn sống thuộc spawner này.
    public EnemyHealth FirstLivingEnemy()
    {
        foreach (EnemyHealth enemy in GetOwnedEnemies())
            if (enemy != null && enemy.CurrentHealth > 0) return enemy;
        return null;
    }

    // Tổng số quái hiện còn sống dưới enemiesParent.
    public int AliveCount
    {
        get
        {
            int count = 0;
            foreach (EnemyHealth enemy in GetOwnedEnemies())
                if (enemy != null && enemy.CurrentHealth > 0) count++;
            return count;
        }
    }

    // ======================== Cấu hình Wave & Ràng buộc ========================
    // Cấu hình spawner theo WaveSettings và đồng bộ lại chỉ số cho quái đang có trong scene.
    public void ConfigureForWave(WaveSettings wave)
    {
        settings = wave;
        phasePrefab = null;
        nextSpawnTime = Time.time;

        // Đồng bộ cả quái đặt sẵn trong scene ở Wave 1.
        if (enemiesParent != null)
            foreach (EnemyHealth enemy in enemiesParent.GetComponentsInChildren<EnemyHealth>())
                ConfigureEnemy(enemy.gameObject);
    }

    // Cấu hình spawner cho một pha cụ thể với prefab cố định.
    public void ConfigureForPhase(WaveSettings phase, GameObject prefab)
    {
        settings = phase;
        phasePrefab = prefab;
        nextSpawnTime = Time.time;
        // Quái còn sống giữ nguyên HP/sát thương/tốc độ pha đã spawn; không hồi đầy HP.
    }

    // Kích hoạt chế độ bản đồ live (BalancingTest) với vùng giới hạn area và reset mốc đếm khi đổi map.
    internal void ConfigureLiveMap(Rect area)
    {
        if (!liveMapSpawn || liveMapArea != area)
        {
            liveMapStartedAt = Time.time;
            farmSpawns = farmElites = 0;
        }
        liveMapSpawn = true;
        liveMapArea = area;
    }

    public void BindGameManager(GameManager manager) => gameManager = manager;

    // Character selection in the isolated BalancingTest may switch actors during a run.
    // Rebind pursuit targets without reinitializing enemy health or wave statistics.
    public void BindPlayerActor(Transform target, Camera cameraOverride = null)
    {
        if (target == null) return;
        player = target;
        if (cameraOverride != null) gameplayCamera = cameraOverride;

        if (enemiesParent == null) return;
        PlayerHealth selectedHealth = target.GetComponentInParent<PlayerHealth>();
        foreach (EnemyController enemy in enemiesParent.GetComponentsInChildren<EnemyController>())
            if (enemy != null) enemy.SetTarget(player);
        foreach (EnemyRangedMovement enemy in enemiesParent.GetComponentsInChildren<EnemyRangedMovement>())
            if (enemy != null) enemy.SetTarget(player);
        foreach (EnemyMeleeAttack enemy in enemiesParent.GetComponentsInChildren<EnemyMeleeAttack>())
            if (enemy != null) enemy.SetPlayerActor(player, selectedHealth);
        foreach (EnemyRangedAttack enemy in enemiesParent.GetComponentsInChildren<EnemyRangedAttack>())
            if (enemy != null) enemy.SetPlayerActor(player);
    }

    // Sinh boss của pha hiện tại vào object encounter riêng dưới enemiesParent và gắn boundary/marker.
    internal EnemyHealth SpawnPhaseBoss(GameObject prefab, Vector2 position)
    {
        if (prefab == null || enemiesParent == null || player == null) return null;
        // NOTE: Dịch chuyển boss sang trái nếu vị trí truyền vào quá gần Player.
        if (Vector2.Distance(position, player.position) < minimumPlayerDistance)
            position.x -= 10f;
        var encounter = new GameObject($"{prefab.name} encounter");
        encounter.transform.SetParent(enemiesParent, false);
        GameObject boss = Instantiate(prefab, position, Quaternion.identity, encounter.transform);
        phaseBoss = boss.GetComponent<EnemyHealth>();
        if (liveMapSpawn) BalancingMapBoundary.Bind(boss, liveMapArea);
        boss.AddComponent<MageBossMarker>();
        if (boss.TryGetComponent<EnemyController>(out var controller))
        {
            controller.UseBotSteering = liveMapSpawn;
            controller.SetTarget(player);
        }
        spawnSuccesses++;
        return phaseBoss;
    }

    public void StopSpawning() => settings = null;

    // Đặt lại các bộ đếm thống kê spawn/tiêu diệt khi sang map mới.
    public void ResetMapTelemetry()
    {
        spawnAttempts = 0;
        spawnSuccesses = 0;
        capBlocked = 0;
        defeatedCount = 0;
    }

    // ======================== Unity Lifecycle ========================
    private void OnEnable() => EnemyHealth.Defeated += OnEnemyDefeated;
    private void OnDisable() => EnemyHealth.Defeated -= OnEnemyDefeated;

    private void OnEnemyDefeated(EnemyHealth enemy)
    {
        if (enemy != null && enemy.gameObject.scene == gameObject.scene &&
            enemiesParent != null && enemy.transform.IsChildOf(enemiesParent))
            defeatedCount++;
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

    // Kiểm tra nhịp spawn theo spawnInterval và sinh tối đa số quái còn trống so với maxEnemiesAlive.
    private void Update()
    {
        if ((gameManager != null && !gameManager.IsPlaying) || settings == null || player == null ||
            enemiesParent == null || gameplayCamera == null || Time.time < nextSpawnTime)
            return;

        nextSpawnTime = Time.time + Mathf.Max(0.05f, settings.spawnInterval);
        int batch = Mathf.Max(1, settings.spawnBatch);
        // NOTE: Trừ bossCount ra khỏi AliveCount để boss đang sống không chiếm chỗ giới hạn quái thường.
        int bossCount = phaseBoss != null && phaseBoss.CurrentHealth > 0 ? 1 : 0;
        int room = Mathf.Max(0, settings.maxEnemiesAlive - (AliveCount - bossCount));
        if (room <= 0)
        {
            capBlocked += batch;
            return;
        }

        int count = Mathf.Min(batch, room);
        for (int i = 0; i < count; i++)
        {
            spawnAttempts++;
            if (SpawnEnemy()) spawnSuccesses++;
        }
        if (batch > count) capBlocked += batch - count;
    }

    // ======================== Logic chọn & sinh quái ========================
    // Kiểm tra quái có hợp lệ và đã đủ thời gian mở khoá (availableAfter) trên bản đồ live chưa.
    private bool IsAvailable(EnemySpawnEntry entry) => entry != null && entry.prefab != null &&
        entry.weight > 0f && (!liveMapSpawn || Time.time - liveMapStartedAt >= entry.availableAfter);

    // Chọn loại quái theo trọng số. Danh sách rỗng thì dùng enemyPrefab cũ.
    private GameObject PickPrefab()
    {
        if (phasePrefab != null) return phasePrefab;
        // NOTE: Trên map có boss, ưu tiên ép ra tinh anh theo nhịp EliteSpacing trong cửa sổ rơi chìa.
        if (terrain != null && terrain.HasMapBoss && liveMapSpawn &&
            farmElites < BalancingRunPickups.KeyEliteWindow && farmSpawns >= (farmElites + 1) * EliteSpacing && enemies != null)
        {
            foreach (EnemySpawnEntry entry in enemies)
                if (IsAvailable(entry) && entry.isElite) return entry.prefab;
        }
        if (enemies == null || enemies.Length == 0)
        {
            return enemyPrefab;
        }

        float total = 0f;
        foreach (EnemySpawnEntry entry in enemies)
        {
            if (IsAvailable(entry)) total += entry.weight;
        }
        if (total <= 0f)
        {
            return enemyPrefab;
        }

        float roll = UnityEngine.Random.Range(0f, total);
        foreach (EnemySpawnEntry entry in enemies)
        {
            if (!IsAvailable(entry)) continue;
            roll -= entry.weight;
            if (roll <= 0f) return entry.prefab;
        }
        return enemyPrefab;
    }

    // Thử tìm vị trí hợp lệ (tối đa 16 lần, ưu tiên hố Moon nếu có) để sinh và cấu hình một quái mới.
    private bool SpawnEnemy()
    {
        GameObject prefab = PickPrefab();
        if (prefab == null)
        {
            return false;
        }

        bool elite = liveMapSpawn && enemies != null &&
            Array.Exists(enemies, entry => entry != null && entry.prefab == prefab && entry.isElite);
        bool tryMoon = terrain != null && terrain.HasMoonSpawns && UnityEngine.Random.value < MoonSpawnChance;

        // Không sinh ngay trên Player, kể cả khi camera chưa kịp cập nhật frame đầu.
        for (int attempt = 0; attempt < 16; attempt++)
        {
            Vector3 position = tryMoon && attempt < 3 && terrain.TryMoonSpawn(out Vector2 hole)
                && liveMapArea.Contains(hole) ? (Vector3)hole : GetSpawnPosition();
            if (Vector2.Distance(position, player.position) < minimumPlayerDistance ||
                (liveMapSpawn && IsBlockedSpawn(position))) continue;
            GameObject enemy = Instantiate(prefab, position, Quaternion.identity, enemiesParent);
            if (liveMapSpawn) BalancingMapBoundary.Bind(enemy, liveMapArea);
            if (liveMapSpawn && enemy.TryGetComponent<EnemyHealth>(out var health))
                health.IsElite = elite;
            ConfigureEnemy(enemy);
            if (terrain != null && phasePrefab == null)
            {
                farmSpawns++;
                if (elite) farmElites++;
            }
            if (liveMapSpawn && !enemy.TryGetComponent<BalancingTestEnemies.EnemySeparation>(out _))
                enemy.AddComponent<BalancingTestEnemies.EnemySeparation>();
            Debug.Log($"[Spawner] Sinh quái: {prefab.name}");
            return true;
        }
        return false;
    }

    // Gán mục tiêu, tốc độ, HP và sát thương theo WaveSettings; áp thêm hệ số cung thủ/tinh anh/BalancingTest.
    private void ConfigureEnemy(GameObject enemy)
    {
        EnemyController controller = enemy.GetComponent<EnemyController>();
        if (controller != null)
        {
            controller.SetTarget(player);
            controller.UseBotSteering = liveMapSpawn;
            controller.SetMoveSpeed(settings.enemySpeed);
        }

        // Cung thủ giữ khoảng cách thay vì lao vào; máu chỉ còn 80% lính thường.
        EnemyRangedMovement ranged = enemy.GetComponent<EnemyRangedMovement>();
        if (ranged != null)
        {
            ranged.SetTarget(player);
            ranged.UseBotSteering = liveMapSpawn;
            ranged.SetMoveSpeed(settings.enemySpeed);
        }

        EnemyHealth health = enemy.GetComponent<EnemyHealth>();
        if (health != null)
        {
            int healthValue = ranged != null && !liveMapSpawn
                ? Mathf.Max(1, Mathf.RoundToInt(settings.enemyHealth * 0.8f))
                : settings.enemyHealth;
            if (terrain != null && health.IsElite)
                healthValue = Mathf.RoundToInt(healthValue * 1.6f);
            if (liveMapSpawn) healthValue = ReducedCombatStat(healthValue);
            health.InitializeHealth(healthValue, settings.experienceReward);
        }

        EnemyMeleeAttack attack = enemy.GetComponent<EnemyMeleeAttack>();
        if (attack != null)
        {
            attack.SetPlayerActor(player, player != null ? player.GetComponentInParent<PlayerHealth>() : null);
            if (settings.enemyDamage > 0) attack.Damage = ScaledDamage(enemy);
        }

        EnemyRangedAttack rangedAttack = enemy.GetComponent<EnemyRangedAttack>();
        if (rangedAttack != null)
        {
            rangedAttack.SetPlayerActor(player);
            if (settings.enemyDamage > 0) rangedAttack.Damage = ScaledDamage(enemy);
        }
    }

    // Tính sát thương cuối cho quái (tinh anh +25%, bản đồ BalancingTest giảm nhẹ ~10%).
    private int ScaledDamage(GameObject enemy)
    {
        int damage = terrain != null && enemy.TryGetComponent(out EnemyHealth health) && health.IsElite
            ? Mathf.RoundToInt(settings.enemyDamage * 1.25f) : settings.enemyDamage;
        return liveMapSpawn ? ReducedCombatStat(damage) : damage;
    }

    // Làm tròn giảm nhẹ chỉ số (~90%) cho chế độ BalancingTest.
    private static int ReducedCombatStat(int value) => Mathf.Max(1, Mathf.FloorToInt(value * .9f + .5f));

    // Tắt và huỷ toàn bộ quái hiện có dưới enemiesParent (dùng khi dọn wave hoặc reset).
    public void ClearEnemies()
    {
        if (enemiesParent == null) return;
        foreach (EnemyHealth enemy in enemiesParent.GetComponentsInChildren<EnemyHealth>())
        {
            enemy.gameObject.SetActive(false);
            Destroy(enemy.gameObject);
        }
    }

    // Kiểm tra vị trí spawn có đè lên collider vật cản tĩnh (tường/chướng ngại vật) hay không.
    private bool IsBlockedSpawn(Vector2 position)
    {
        var filter = new ContactFilter2D { useTriggers = false };
        int count = Physics2D.OverlapCircle(position, .4f, filter, spawnObstacles);
        for (int i = 0; i < count; i++)
        {
            Collider2D obstacle = spawnObstacles[i];
            if (!(obstacle is BoxCollider2D)) continue;
            Rigidbody2D body = obstacle.attachedRigidbody;
            // NOTE: Bỏ qua collider động và quái khác, chỉ chặn khi gặp vật cản tĩnh thuộc môi trường.
            if ((body == null || body.bodyType == RigidbodyType2D.Static) &&
                obstacle.GetComponentInParent<EnemyHealth>() == null) return true;
        }
        return false;
    }

    // Chọn ngẫu nhiên một điểm trên 4 cạnh viền camera (hoặc viền liveMapArea nếu đang dùng bản đồ live).
    private Vector3 GetSpawnPosition()
    {
        float halfHeight = gameplayCamera.orthographicSize;
        float halfWidth = halfHeight * gameplayCamera.aspect;
        Vector3 center = gameplayCamera.transform.position;
        float margin = Mathf.Max(0.1f, spawnMargin);
        float left = liveMapSpawn ? liveMapArea.xMin + margin : center.x - halfWidth - margin;
        float right = liveMapSpawn ? liveMapArea.xMax - margin : center.x + halfWidth + margin;
        float bottom = liveMapSpawn ? liveMapArea.yMin + margin : center.y - halfHeight - margin;
        float top = liveMapSpawn ? liveMapArea.yMax - margin : center.y + halfHeight + margin;
        switch (UnityEngine.Random.Range(0, 4))
        {
            case 0: return new Vector3(left, UnityEngine.Random.Range(bottom, top), player.position.z);
            case 1: return new Vector3(right, UnityEngine.Random.Range(bottom, top), player.position.z);
            case 2: return new Vector3(UnityEngine.Random.Range(left, right), bottom, player.position.z);
            default: return new Vector3(UnityEngine.Random.Range(left, right), top, player.position.z);
        }
    }
}
