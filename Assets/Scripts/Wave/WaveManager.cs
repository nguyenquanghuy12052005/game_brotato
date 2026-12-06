using System;
using UnityEngine;

[Serializable]
public class WaveSettings
{
    [Min(1f)] public float duration = 30f;
    [Min(1)] public int maxEnemiesAlive = 10;
    [Min(1)] public int enemyHealth = 10;
    [Min(0.05f)] public float spawnInterval = 1.5f;
    [Min(0.1f)] public float enemySpeed = 2f;
    [Min(-1)] public int enemyDamage = -1;
    [Min(1)] public int spawnBatch = 1;
    [Min(-1)] public int experienceReward = -1;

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
    [SerializeField] private bool useMapPhases;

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
    public int CurrentPhase { get; private set; }
    public bool IsBossPhase { get; private set; }
    private bool bossBlocked;
    private bool bossTargetElapsedLogged;
    private float mapStartedAt;
    private int mapStartLevel = 1;

    public bool UsesMapPhases => useMapPhases;
    public string StageLabel
    {
        get
        {
            if (!useMapPhases) return $"Wave {CurrentWave}/{TotalWaves}";
            if (IsBossPhase) return "Boss";
            int count = mapManager != null && mapManager.CurrentSettings != null
                ? mapManager.CurrentSettings.phases?.Length ?? 0 : 0;
            return $"Phase {CurrentPhase + 1}/{Mathf.Max(1, count)}";
        }
    }

    private void Awake()
    {
        RemainingTime = Mathf.Max(1f, useMapPhases ? CurrentMapPhaseDuration() : CurrentSettings.duration);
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
        enemySpawner.BindGameManager(gameManager);
        mapStartedAt = Time.time;
        mapStartLevel = CurrentLevel();
        if (useMapPhases) ConfigureMapPhase();
        else enemySpawner.ConfigureForWave(CurrentSettings);
    }

    private void Update()
    {
        if (gameManager == null) return;

        // Phím tắt để thử nhanh, không ảnh hưởng lúc chơi bình thường.
        // N = bỏ qua wave hiện tại, M = sang map kế ngay.
        if (gameManager.IsPlaying)
        {
            var keyboard = UnityEngine.InputSystem.Keyboard.current;
            if (keyboard != null)
            {
                if (keyboard.nKey.wasPressedThisFrame)
                {
                    RemainingTime = 0f;
                }
                if (keyboard.mKey.wasPressedThisFrame && mapManager != null && !mapManager.IsLastMap)
                {
                    mapManager.AdvanceToNextMap();
                    CurrentWave = 1;
                    CurrentPhase = 0;
                    mapStartLevel = CurrentLevel();
                    if (useMapPhases) ConfigureMapPhase();
                    else
                    {
                        RemainingTime = Mathf.Max(1f, CurrentSettings.duration);
                        enemySpawner.ConfigureForWave(CurrentSettings);
                    }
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

        if (IsBossPhase && bossBlocked)
        {
            RemainingTime = Mathf.Max(0f, RemainingTime - Time.deltaTime);
            if (RemainingTime <= 0f && !bossTargetElapsedLogged)
            {
                bossTargetElapsedLogged = true;
                enemySpawner.StopSpawning();
                Debug.LogWarning($"[MapFlow] BLOCKED: {mapManager.CurrentSettings.biomeName} Boss target window elapsed; " +
                                 "support spawning stopped, map remains uncleared.", this);
            }
            return;
        }

        if (!gameManager.IsPlaying || bossBlocked) return;
        RemainingTime = Mathf.Max(0f, RemainingTime - Time.deltaTime);
        if (RemainingTime > 0f) return;
        if (useMapPhases) AdvanceMapPhase();
        else gameManager.CompleteWave();
    }

    private float CurrentMapPhaseDuration()
    {
        MapSettings map = mapManager != null ? mapManager.CurrentSettings : null;
        return map != null && map.phases != null && map.phases.Length > 0
            ? map.phases[Mathf.Clamp(CurrentPhase, 0, map.phases.Length - 1)].duration
            : CurrentSettings.duration;
    }

    private void ConfigureMapPhase()
    {
        MapSettings map = mapManager != null ? mapManager.CurrentSettings : null;
        if (map == null || map.phases == null || map.phases.Length == 0)
        {
            Debug.LogError("Map phase mode is enabled but this map has no farm phases.", this);
            bossBlocked = true;
            return;
        }

        IsBossPhase = false;
        bossBlocked = false;
        bossTargetElapsedLogged = false;
        MapSpawnPhase phase = map.phases[Mathf.Clamp(CurrentPhase, 0, map.phases.Length - 1)];
        var settings = new WaveSettings(phase.duration, phase.maxEnemiesAlive, phase.enemyHealth,
            phase.spawnInterval, phase.enemySpeed)
        {
            enemyDamage = phase.enemyDamage,
            spawnBatch = phase.spawnBatch,
            experienceReward = phase.experienceReward
        };
        enemySpawner.ConfigureForPhase(settings, phase.enemyPrefab);
        RemainingTime = Mathf.Max(1f, phase.duration);
        Debug.Log($"[MapFlow] {map.biomeName} · {phase.phaseName} bắt đầu; " +
                  $"duration={phase.duration:0}s cap={phase.maxEnemiesAlive} interval={phase.spawnInterval:0.##}s.", this);
    }

    private void AdvanceMapPhase()
    {
        MapSettings map = mapManager != null ? mapManager.CurrentSettings : null;
        if (!IsBossPhase && map != null && CurrentPhase + 1 < map.phases.Length)
        {
            LogPhaseTelemetry(map);
            CurrentPhase++;
            ConfigureMapPhase();
            return;
        }

        if (!IsBossPhase && map != null && map.bossPhase != null && map.bossPhase.bossPrefab != null)
        {
            BeginBossPhase(map);
            return;
        }

        if (mapManager == null || mapManager.IsLastMap)
        {
            gameManager.CompleteLastMap();
            return;
        }

        // Forest has no Boss: directly continue the same run on the next map.
        LogPhaseTelemetry(map);
        mapManager.AdvanceToNextMap();
        CurrentWave = 1;
        CurrentPhase = 0;
        mapStartedAt = Time.time;
        mapStartLevel = CurrentLevel();
        enemySpawner.ResetMapTelemetry();
        mapManager.ApplyCurrentMap();
        ConfigureMapPhase();
    }

    private void BeginBossPhase(MapSettings map)
    {
        LogPhaseTelemetry(map);
        MapBossPhase boss = map.bossPhase;
        IsBossPhase = true;
        RemainingTime = Mathf.Max(1f, boss.targetDuration);
        bossTargetElapsedLogged = false;
        var supportSettings = new WaveSettings(boss.targetDuration, boss.supportMaxAlive,
            boss.supportHealth, boss.supportSpawnInterval, boss.supportSpeed)
        {
            enemyDamage = boss.supportDamage,
            spawnBatch = 1,
            experienceReward = boss.supportExperienceReward
        };
        enemySpawner.ConfigureForPhase(supportSettings, boss.supportPrefab);

        // Boss art prefabs currently lack EnemyHealth/AI combat components. Never
        // treat this design target duration as a kill or a cleared map.
        if (boss.bossPrefab == null || boss.bossPrefab.GetComponent<EnemyHealth>() == null)
        {
            bossBlocked = true;
            Debug.LogWarning($"[MapFlow] BLOCKED: {map.biomeName} Boss needs a combat prefab with EnemyHealth. " +
                             "Target duration is telemetry only; map remains uncleared.", this);
            return;
        }

        bossBlocked = true;
        Debug.LogWarning($"[MapFlow] BLOCKED: boss combat lifecycle is not implemented for {map.biomeName}.", this);
    }

    private void LogPhaseTelemetry(MapSettings map)
    {
        BalancingRunExperience progression = UnityEngine.Object.FindFirstObjectByType<BalancingRunExperience>();
        PlayerHealth health = UnityEngine.Object.FindFirstObjectByType<PlayerHealth>();
        string progressionState = progression != null && progression.Experience != null
            ? $"level={progression.Experience.Level} xp={progression.TotalExperienceEarned}"
            : "level=unknown xp=unknown";
        string healthState = health != null ? $"playerHP={health.CurrentHealth}/{health.MaxHealth}" : "playerHP=unknown";
        Debug.Log($"[Telemetry] map={map.biomeName} phase={(IsBossPhase ? "Boss" : CurrentPhase + 1)} " +
                  $"spawnAttempts={enemySpawner.SpawnAttempts} spawned={enemySpawner.SpawnSuccesses} " +
                  $"kills={enemySpawner.DefeatedCount} alive={enemySpawner.AliveCount} " +
                  $"capBlocked={enemySpawner.CapBlocked} mapElapsed={Time.time - mapStartedAt:0.0}s " +
                  $"phaseRemaining={RemainingTime:0.0}s levelStart={mapStartLevel} " +
                  $"unlocksQ={CurrentLevel() >= 15} unlocksE={CurrentLevel() >= 28} " +
                  $"unlocksR={CurrentLevel() >= 40} {progressionState} {healthState}.", this);
    }

    private static int CurrentLevel()
    {
        BalancingRunExperience progression = UnityEngine.Object.FindFirstObjectByType<BalancingRunExperience>();
        return progression != null && progression.Experience != null ? progression.Experience.Level : 1;
    }

    public void BeginIntermission()
    {
        IntermissionRemaining = Mathf.Max(0.1f, intermissionDuration);
    }

    internal void StopMapMusic()
    {
        if (mapManager != null) mapManager.StopMusic();
    }

    private void AdvanceWave()
    {
        if (gameManager.State != GameManager.GameState.WaveComplete) return;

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

        RemainingTime = Mathf.Max(1f, CurrentSettings.duration);
        enemySpawner.ConfigureForWave(CurrentSettings);
        gameManager.BeginNextWave();
        Debug.Log($"Map {CurrentMapNumber}/{TotalMaps} — Wave {CurrentWave}/{TotalWaves} bắt đầu!");
    }
}
