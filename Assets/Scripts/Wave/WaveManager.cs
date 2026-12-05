using System;
using UnityEngine;

[Serializable]
public class WaveSettings
{
    [Tooltip("Lưới an toàn: hết số giây này thì tự kết thúc đợt dù còn quái. " +
             "Để 0 = tắt, đợt chỉ kết thúc khi giết hết quái.")]
    [Min(0f)] public float duration = 0f;

    [Min(1)] public int maxEnemiesAlive = 10;
    [Min(1)] public int enemyHealth = 10;
    [Min(0.05f)] public float spawnInterval = 1.5f;
    [Min(0.1f)] public float enemySpeed = 2f;

    [Tooltip("Quái ra trong đợt NÀY. Thứ tự tuỳ ý; loại nào có spawnDelay lớn " +
             "thì ra muộn hơn (vd tinh nhuệ ra sau 15 giây).")]
    public EnemySpawnEntry[] enemies;

    public WaveSettings(float seconds, int count, int health, float interval, float speed)
    {
        duration = seconds;
        maxEnemiesAlive = count;
        enemyHealth = health;
        spawnInterval = interval;
        enemySpeed = speed;
    }
}

public class WaveManager : MonoBehaviour
{
    [SerializeField] private GameManager gameManager;
    [SerializeField] private EnemySpawner enemySpawner;
    [SerializeField] private MapManager mapManager;
    [SerializeField, Min(0.1f)] private float intermissionDuration = 2f;

    // Trùm của map hiện tại đã được gọi chưa.
    private bool bossSpawned;

    // Mỗi wave = một loại quái MỚI xuất hiện thêm. Wave sau giữ loại của wave trước.
    // Hiện mới có lính thường nên mỗi map chỉ 1 wave. Có cung thủ thì thêm wave thứ 2,
    // có tinh nhuệ thì thêm wave thứ 3, có trùm thì thêm wave cuối.
    [SerializeField] private WaveSettings[] waves =
    {
        new WaveSettings(30f, 10, 10, 1.5f, 2f)
    };

    public float RemainingTime { get; private set; }
    public float IntermissionRemaining { get; private set; }
    public int CurrentWave { get; private set; } = 1;
    public int TotalWaves => waves.Length;
    public bool IsLastWave => CurrentWave >= TotalWaves;
    public bool IsLastMap => mapManager == null || mapManager.IsLastMap;
    public int CurrentMapNumber => mapManager != null ? mapManager.CurrentMap + 1 : 1;
    public int TotalMaps => mapManager != null ? mapManager.TotalMaps : 1;
    public WaveSettings CurrentSettings => waves[CurrentWave - 1];

    private void Awake()
    {
        RemainingTime = CurrentSettings.duration > 0f
            ? Mathf.Max(1f, CurrentSettings.duration)
            : 0f;
    }

    private void Start()
    {
        if (gameManager == null || enemySpawner == null)
        {
            Debug.LogError("WaveManager: hãy gắn Game Manager và Enemy Spawner trong Inspector.", this);
            enabled = false;
            return;
        }

        if (mapManager != null) mapManager.ApplyCurrentMap();
        ApplyMapEnemies();
        enemySpawner.ConfigureForWave(CurrentSettings);
    }

    // Bảng quái do MAP quyết định (đúng màu biome). Mỗi map có 1 đợt duy nhất,
    // nên chép danh sách quái của map vào đợt hiện tại trước khi spawner đọc.
    private void ApplyMapEnemies()
    {
        if (mapManager == null || mapManager.CurrentSettings == null) return;
        if (CurrentSettings == null) return;

        EnemySpawnEntry[] mapEnemies = mapManager.CurrentSettings.enemies;
        if (mapEnemies != null && mapEnemies.Length > 0)
        {
            CurrentSettings.enemies = mapEnemies;
        }
    }

    private void Update()
    {
        if (gameManager == null) return;

        // Phím tắt để thử nhanh, không ảnh hưởng lúc chơi bình thường.
        // N = giết sạch quái đợt này (để đợt kết thúc ngay), M = sang map kế.
        if (gameManager.IsPlaying)
        {
            var keyboard = UnityEngine.InputSystem.Keyboard.current;
            if (keyboard != null)
            {
                if (keyboard.nKey.wasPressedThisFrame)
                {
                    // Dọn sạch quái + đánh dấu đã sinh đủ để đợt kết thúc.
                    enemySpawner.SkipRemainingSpawns();
                    enemySpawner.ClearEnemies();
                }
                // B = dọn sạch quái rồi gọi trùm ngay (công cụ thử nhanh).
                // Vẫn gọi qua đúng đường CompleteWave -> trùm ra cuối như bình thường.
                if (keyboard.bKey.wasPressedThisFrame && mapManager != null
                    && mapManager.CurrentSettings != null
                    && mapManager.CurrentSettings.bossPrefab != null)
                {
                    if (!bossSpawned)
                    {
                        // Xoá hết quái thường để đúng điều kiện "sạch sân mới gọi trùm".
                        enemySpawner.SkipRemainingSpawns();
                        enemySpawner.ClearEnemies();
                    }
                }
                if (keyboard.mKey.wasPressedThisFrame && mapManager != null && !mapManager.IsLastMap)
                {
                    mapManager.AdvanceToNextMap();
                    CurrentWave = 1;
                    // Phải chép bảng quái của map mới, nếu không map 2 sẽ ra quái map 1.
                    ApplyMapEnemies();
                    // Trùm của map mới chưa được gọi.
                    bossSpawned = false;
                    enemySpawner.ConfigureForWave(CurrentSettings);
                    Debug.Log($"[Map] Nhảy sang map {CurrentMapNumber}/{TotalMaps}.");
                }
            }
        }

        if (gameManager.State == GameManager.GameState.WaveComplete)
        {
            // Gameplay đã dừng; thời gian nghỉ vẫn chạy bằng unscaledDeltaTime.
            IntermissionRemaining = Mathf.Max(0f, IntermissionRemaining - Time.unscaledDeltaTime);
            if (IntermissionRemaining <= 0f) AdvanceWave();
            return;
        }

        if (!gameManager.IsPlaying) return;

        // ĐỢT KẾT THÚC KHI GIẾT HẾT QUÁI: đã sinh đủ tổng số và trên sân không còn con nào.
        if (enemySpawner.AllSpawned && enemySpawner.AliveCount == 0)
        {
            // Map này có trùm và chưa gọi thì gọi trùm thay vì kết thúc map.
            if (!bossSpawned && mapManager != null && mapManager.CurrentSettings != null
                && mapManager.CurrentSettings.bossPrefab != null)
            {
                bossSpawned = true;
                enemySpawner.SpawnBoss(
                    mapManager.CurrentSettings.bossPrefab,
                    mapManager.CurrentSettings.bossLives,
                    mapManager.CurrentSettings.bossHealth);
                return;
            }

            gameManager.CompleteWave();
            return;
        }

        // Lưới an toàn: chỉ chạy khi duration > 0 (mặc định tắt).
        if (CurrentSettings.duration > 0f)
        {
            RemainingTime = Mathf.Max(0f, RemainingTime - Time.deltaTime);
            if (RemainingTime <= 0f) gameManager.CompleteWave();
        }
    }

    // Số quái còn phải giết trong đợt = chưa sinh + đang sống.
    public int RemainingToKill => enemySpawner == null
        ? 0
        : enemySpawner.RemainingSpawns + enemySpawner.AliveCount;

    // Thông tin trùm để HUD hiện số mạng còn lại. Null nếu trùm chưa ra.
    public EnemyHealth ActiveBoss => enemySpawner != null ? enemySpawner.ActiveBoss : null;

    public void BeginIntermission()
    {
        IntermissionRemaining = Mathf.Max(0.1f, intermissionDuration);
    }

    private void AdvanceWave()
    {
        if (gameManager.State != GameManager.GameState.WaveComplete) return;

        // Sang đợt/map mới thì trùm của đợt sau chưa được gọi.
        bossSpawned = false;

        if (IsLastWave)
        {
            // Hết wave cuối của map. Còn map thì sang map kế và quay lại wave 1.
            if (mapManager == null || mapManager.IsLastMap)
            {
                gameManager.CompleteLastMap();
                return;
            }

            mapManager.AdvanceToNextMap();
            CurrentWave = 1;
        }
        else
        {
            CurrentWave++;
        }

        // Chỉ dùng đồng hồ khi duration > 0; mặc định đợt kết thúc theo số quái.
        RemainingTime = CurrentSettings.duration > 0f
            ? Mathf.Max(1f, CurrentSettings.duration)
            : 0f;
        ApplyMapEnemies();
        enemySpawner.ConfigureForWave(CurrentSettings);
        gameManager.BeginNextWave();
        Debug.Log($"Map {CurrentMapNumber}/{TotalMaps} — Đợt {CurrentWave}/{TotalWaves}: " +
                  $"cần giết {RemainingToKill} quái.");
    }
}
