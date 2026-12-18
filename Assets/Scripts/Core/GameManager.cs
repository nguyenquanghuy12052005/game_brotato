using UnityEngine;
using UnityEngine.SceneManagement;

// Điều phối vòng đời một lượt chơi (Playing, WaveComplete, MapClear, Victory, GameOver),
// tạm dừng game khi mở minigame/màn kết quả và chuyển/tải lại scene. Gắn lên GameManager trong scene gameplay.
public class GameManager : MonoBehaviour
{
    // Các trạng thái chính của lượt chơi hiện tại.
    public enum GameState
    {
        Playing,
        WaveComplete,
        GameOver,
        Victory,
        MapClear
    }

    // ======================== Cấu hình Inspector ========================
    [Header("Tham chiếu hệ thống")]
    [Tooltip("Thành phần máu của Player để lắng nghe sự kiện chết (GameOver) và tắt nhận sát thương khi kết thúc lượt.")]
    [SerializeField] private PlayerHealth playerHealth;
    [Tooltip("Bộ sinh quái trong scene để bật/tắt và dọn sạch quái khi qua wave hoặc kết thúc trận.")]
    [SerializeField] private EnemySpawner enemySpawner;
    [Tooltip("Bộ quản lý tiến trình wave/map và chuyển giao giữa các giai đoạn.")]
    [SerializeField] private WaveManager waveManager;

    // ======================== Trạng thái Runtime & Minigame ========================
    public GameState State { get; private set; } = GameState.Playing;
    // Chỉ tính là đang chơi khi trạng thái là Playing và không có minigame chen ngang.
    public bool IsPlaying => State == GameState.Playing && !MinigameOpen;
    internal bool MinigameOpen { get; private set; }

    // Tạm dừng thời gian gameplay khi mở minigame trong lúc đang chơi; trả về false nếu game đã dừng sẵn.
    internal bool PauseForMinigame()
    {
        if (!IsPlaying || Time.timeScale <= 0f)
            return false;
        MinigameOpen = true;
        Time.timeScale = 0f;
        return true;
    }

    // Đóng trạng thái minigame và khôi phục lại Time.timeScale trước đó.
    internal void ResumeAfterMinigame(float previousScale)
    {
        if (!MinigameOpen)
            return;
        MinigameOpen = false;
        Time.timeScale = previousScale;
    }
    // Bật cờ này khi đã có HUD tiến trình riêng thay thế hộp OnGUI mặc định.
    internal bool UseProgressionHud { get; set; }
    // Chuỗi tóm tắt map, giai đoạn và thời gian còn lại để hiển thị nhanh lên HUD.
    internal string RunStatusText => waveManager != null
        ? $"Map {waveManager.CurrentMapNumber}/{waveManager.TotalMaps} · {waveManager.StageLabel} · {Mathf.CeilToInt(waveManager.RemainingTime)}s"
        : "";
    // Lưu trạng thái enabled trước khi khóa điều khiển lúc hết wave/kết thúc trận để khôi phục đúng khi vào wave mới.
    private PlayerController movement;
    private bool movementWasEnabled;
    private WeaponAim[] weapons;
    private bool[] weaponsWereEnabled;
    private ConceptBRunResult runResult;

    // Gắn lại PlayerHealth khi sinh nhân vật mới lúc bắt đầu trận, đồng thời gỡ listener khỏi nhân vật cũ nếu có.
    public void BindPlayerHealth(PlayerHealth selectedPlayerHealth)
    {
        if (selectedPlayerHealth == null || playerHealth == selectedPlayerHealth) return;
        if (playerHealth != null) playerHealth.Died -= GameOver;
        playerHealth = selectedPlayerHealth;
        if (isActiveAndEnabled) playerHealth.Died += GameOver;
    }

    // ======================== Unity Lifecycle ========================
    private void Awake()
    {
        // NOTE: Đảm bảo Time.timeScale luôn về 1 khi vào scene mới phòng trường hợp scene trước bị pause lúc chuyển.
        Time.timeScale = 1f;
    }

    private void OnEnable()
    {
        if (playerHealth != null)
        {
            playerHealth.Died += GameOver;
        }
    }

    private void Start()
    {
        if (playerHealth == null || enemySpawner == null || waveManager == null)
        {
            Debug.LogError("GameManager: hãy gắn Player Health, Enemy Spawner và Wave Manager trong Inspector.", this);
        }
    }

    private void OnDisable()
    {
        if (playerHealth != null)
        {
            playerHealth.Died -= GameOver;
        }
    }

    private void OnDestroy()
    {
        // NOTE: Đóng popup kết quả (nếu đang mở) và trả lại timeScale = 1 để tránh treo thời gian khi rời scene.
        if (runResult != null) runResult.Close();
        Time.timeScale = 1f;
    }

    // ======================== Điều phối Wave & Map ========================
    // Xử lý khi hết thời gian một wave: thắng trận nếu là wave cuối của map cuối, ngược lại chuyển sang nghỉ giữa wave.
    public void CompleteWave()
    {
        if (!IsPlaying || waveManager == null) return;
        // Nếu Player đã chết thì không chuyển kết quả sang Wave Complete.
        if (playerHealth != null && playerHealth.CurrentHealth <= 0)
        {
            GameOver();
            return;
        }

        if (waveManager.IsLastWave && waveManager.IsLastMap)
        {
            EndRound(GameState.Victory);
            return;
        }

        EndRound(GameState.WaveComplete);
        waveManager.BeginIntermission();
    }

    // Gọi khi hết wave cuối của map cuối nhưng chưa kết thúc trận.
    public void CompleteLastMap()
    {
        if (!IsPlaying && State != GameState.WaveComplete) return;
        State = GameState.Playing;
        EndRound(GameState.Victory);
    }

    // Tạm dừng trận, lưu checkpoint sang map kế tiếp và mở màn hình tổng kết hoàn thành map.
    internal bool ShowMapClear()
    {
        if (!IsPlaying || Time.timeScale <= 0f) return false;
        State = GameState.MapClear;
        waveManager?.SaveNextMapCheckpoint();
        Time.timeScale = 0f;
        if (waveManager != null)
            runResult = ConceptBRunResult.Show(gameObject.scene, State, waveManager, waveManager.ContinueAfterMapClear, ReturnToLobby);
        return true;
    }

    // Đóng màn hình hoàn thành map và tiếp tục gameplay ở trạng thái Playing.
    internal bool ResumeFromMapClear()
    {
        if (State != GameState.MapClear) return false;
        if (runResult != null) runResult.Close();
        runResult = null;
        State = GameState.Playing;
        Time.timeScale = 1f;
        return true;
    }

    // Mở lại điều khiển Player, vũ khí, nhận sát thương, spawner và thời gian để bắt đầu wave tiếp theo.
    public void BeginNextWave()
    {
        if (State != GameState.WaveComplete) return;
        State = GameState.Playing;
        if (movement != null) movement.enabled = movementWasEnabled;
        if (weapons != null)
            for (int i = 0; i < weapons.Length; i++)
                if (weapons[i] != null) weapons[i].enabled = weaponsWereEnabled[i];
        if (playerHealth != null) playerHealth.SetDamageEnabled(true);
        if (enemySpawner != null) enemySpawner.enabled = true;
        Time.timeScale = 1f;
    }

    // ======================== Kết thúc trận & Chuyển Scene ========================
    private void GameOver()
    {
        EndRound(GameState.GameOver);
    }

    // Dọn quái, hủy đạn trong cùng scene, khóa Player/vũ khí, dừng timeScale và hiển thị màn hình kết quả nếu cần.
    private void EndRound(GameState result)
    {
        if (!IsPlaying)
        {
            return;
        }

        State = result;
        if (result is GameState.GameOver or GameState.Victory)
        {
            waveManager?.FinishSavedRun(result == GameState.Victory);
            waveManager?.StopMapMusic();
        }

        if (enemySpawner != null)
        {
            enemySpawner.enabled = false;
            enemySpawner.ClearEnemies();
        }

        // NOTE: Lọc theo gameObject.scene để tránh xóa nhầm đạn thuộc scene khác nếu có load scene song song.
        foreach (Bullet bullet in FindObjectsByType<Bullet>(FindObjectsSortMode.None))
        {
            if (bullet.gameObject.scene != gameObject.scene) continue;
            bullet.gameObject.SetActive(false);
            Destroy(bullet.gameObject);
        }

        if (playerHealth != null)
        {
            playerHealth.SetDamageEnabled(false);
            movement = playerHealth.GetComponent<PlayerController>();
            if (movement != null)
            {
                movementWasEnabled = movement.enabled;
                movement.enabled = false;
            }

            weapons = playerHealth.GetComponentsInChildren<WeaponAim>();
            weaponsWereEnabled = new bool[weapons.Length];
            for (int i = 0; i < weapons.Length; i++)
            {
                weaponsWereEnabled[i] = weapons[i].enabled;
                weapons[i].enabled = false;
            }
        }

        // Dừng physics, đạn, quái và các bộ đếm dùng thời gian gameplay.
        Time.timeScale = 0f;
        if (waveManager?.UsesMapClearScreen == true)
        {
            if (result == GameState.GameOver)
                runResult = ConceptBRunResult.Show(gameObject.scene, result, waveManager, RestartRound, ReturnToLobby);
            else if (result == GameState.Victory)
                runResult = ConceptBRunResult.Show(gameObject.scene, result, waveManager, ReturnToLobby, null);
        }
        Debug.Log(result == GameState.GameOver ? "GAME OVER" : $"WAVE {waveManager.CurrentWave} COMPLETE");
    }

    // Tải lại scene hiện tại để chơi lại từ đầu (có fallback riêng trong Editor cho scene thử nghiệm ngoài Build Profile).
    private void RestartRound()
    {
        string scenePath = gameObject.scene.path;
        if (!Application.CanStreamedLevelBeLoaded(scenePath))
        {
#if UNITY_EDITOR
            // BalancingTest is deliberately not in the build profile. Keep the
            // restart button usable in its isolated Editor Play Mode trial.
            Time.timeScale = 1f;
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(
                scenePath, new LoadSceneParameters(LoadSceneMode.Single));
            return;
#else
            Debug.LogError("Hãy thêm GameScene vào Scene List của Build Profiles để dùng nút chơi lại.", this);
            return;
#endif
        }

        Time.timeScale = 1f;
        SceneManager.LoadScene(scenePath);
    }

    // Khôi phục timeScale và quay về màn hình sảnh chính (MainMenu).
    private static void ReturnToLobby()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene("Assets/Scenes/Main/MainMenu.unity");
    }

    // ======================== UI Debug (OnGUI Fallback) ========================
    // Vẽ HUD tối giản và hộp kết quả dự phòng khi không bật UseProgressionHud hoặc chưa có popup ConceptBRunResult.
    private void OnGUI()
    {
        if (MinigameOpen || runResult != null) return;
        if (playerHealth == null || waveManager == null)
        {
            return;
        }

        // UI tối giản cho prototype; sẽ thay bằng Canvas khi hoàn thiện UI.
        if (!UseProgressionHud)
        {
            GUI.Box(new Rect(15f, 15f, 210f, 100f),
                $"Map {waveManager.CurrentMapNumber}/{waveManager.TotalMaps}\n" +
                $"{waveManager.StageLabel}\n" +
                $"HP: {playerHealth.CurrentHealth}/{playerHealth.MaxHealth}\n" +
                $"Time: {Mathf.CeilToInt(waveManager.RemainingTime)}s");
        }

        if (IsPlaying)
        {
            return;
        }

        float x = (Screen.width - 300f) / 2f;
        float y = (Screen.height - 140f) / 2f;
        if (State == GameState.WaveComplete)
        {
            string next = waveManager.IsLastWave && !waveManager.IsLastMap
                ? $"Next map in {Mathf.CeilToInt(waveManager.IntermissionRemaining)}s"
                : $"Next wave in {Mathf.CeilToInt(waveManager.IntermissionRemaining)}s";
            GUI.Box(new Rect(x, y, 300f, 100f),
                $"WAVE {waveManager.CurrentWave} COMPLETE\n{next}");
            return;
        }

        string title = State == GameState.GameOver ? "GAME OVER" : "ALL MAPS CLEARED";
        string detail = State == GameState.GameOver
            ? $"Map {waveManager.CurrentMapNumber} · Wave {waveManager.CurrentWave}"
            : $"Cleared {waveManager.TotalMaps} maps";

        GUI.Box(new Rect(x, y, 300f, 140f), $"{title}\n{detail}");
        if (GUI.Button(new Rect(x + 60f, y + 80f, 180f, 35f), "PLAY AGAIN"))
        {
            RestartRound();
        }
    }
}
