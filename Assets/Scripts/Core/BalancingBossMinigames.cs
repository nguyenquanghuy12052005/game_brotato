using System.Collections;
using System.Collections.Generic;
using MiniGames.KnifeHit;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

// Điều phối 3 minigame đấu boss (FruitSlice, WindGates, KnifeHit) trong scene BalancingTest.
// Được khởi tạo ở runtime trên object quản lý lượt chơi cùng MapManager, WaveManager và GameManager.
internal sealed class BalancingBossMinigames : MonoBehaviour
{
    // ======================== Hằng số & Trạng thái Runtime ========================
    private static readonly string[] SceneNames = { "FruitSlice", "WindGates", "KnifeHit" };
    private static readonly string[] GameNames = { "Chém trái cây", "Vượt Cổng Gió", "Ném dao" };
    private const int MaxAttempts = 3;

    private readonly HashSet<int> wonMaps = new HashSet<int>();
    private readonly int[] order = { 0, 1, 2 };
    private readonly List<Behaviour> hidden = new List<Behaviour>();
    private readonly List<AudioSource> paused = new List<AudioSource>();
    private readonly List<Renderer> hiddenRenderers = new List<Renderer>();
    private EnemySpawner spawner;
    private MapManager map;
    private WaveManager waves;
    private GameManager game;
    private BalancingRunPickups pickups;
    private Scene minigameScene;
    private EnemyHealth attemptBoss;
    private int attempts;
    private bool waitingForResult;
    private float previousScale;
    private float noticeUntil;
    private string notice;

    private bool WonCurrentMap => wonMaps.Contains(map.CurrentMap);
    private int Cost => (attempts + 1) * 10;
    private int GameIndex => order[map.CurrentMap - (map.TotalMaps - order.Length)];
    private bool IsAssignedMap => map.TotalMaps >= order.Length &&
        map.CurrentMap >= map.TotalMaps - order.Length && map.CurrentMap < map.TotalMaps &&
        map.CurrentSettings?.bossPhase?.bossPrefab != null;

    // ======================== Khởi tạo & Lưu trữ thứ tự ========================
    // Nhận các tham chiếu hệ thống, xáo ngẫu nhiên thứ tự minigame cho 3 map boss và đăng ký sự kiện chuyển map.
    internal void Initialize(EnemySpawner enemySpawner, MapManager mapManager, WaveManager waveManager,
        GameManager gameManager, BalancingRunPickups runPickups)
    {
        spawner = enemySpawner;
        map = mapManager;
        waves = waveManager;
        game = gameManager;
        pickups = runPickups;
        // NOTE: Xáo Fisher-Yates để mỗi lượt chơi phân bổ 3 minigame khác nhau vào 3 map boss cuối mà không trùng lặp.
        for (int i = order.Length - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            (order[i], order[j]) = (order[j], order[i]);
        }
        map.PlayerRelocated += ResetMap;
    }

    // Sao chép thứ tự minigame hiện tại để lưu checkpoint.
    internal int[] CaptureOrder() => (int[])order.Clone();

    // Khôi phục thứ tự minigame từ dữ liệu lưu sau khi kiểm tra tính hợp lệ của hoán vị.
    internal void RestoreOrder(int[] saved)
    {
        if (saved == null || saved.Length != order.Length) return;
        // NOTE: Dùng bitmask kiểm tra mảng đã lưu là hoán vị đủ {0, 1, 2}, tránh lỗi dữ liệu save hỏng hoặc bị thiếu phần tử.
        int seen = 0;
        foreach (int index in saved)
        {
            if (index < 0 || index >= order.Length || (seen & (1 << index)) != 0) return;
            seen |= 1 << index;
        }
        System.Array.Copy(saved, order, order.Length);
    }

    // ======================== Unity Lifecycle & Giao diện (GUI) ========================
    private void ResetMap(Vector3 _)
    {
        attempts = 0;
        noticeUntil = 0f;
    }

    // Cho phép nhấn Esc để thoát minigame giữa chừng (tính là thua).
    private void Update()
    {
        if (waitingForResult && Keyboard.current?.escapeKey.wasPressedThisFrame == true)
            Complete(false);
    }

    // Vẽ bảng trạng thái, nút mở minigame khi đủ điều kiện hoặc nút Esc thoát nhanh khi đang chơi minigame.
    private void OnGUI()
    {
        if (game == null)
            return;
        if (game.MinigameOpen)
        {
            if (waitingForResult)
            {
                int depth = GUI.depth;
                GUI.depth = -100;
                GUI.Box(new Rect(Screen.width - 185, Screen.height - 37, 173, 26), "Esc · Về trận (tính thua)");
                GUI.depth = depth;
            }
            return;
        }
        if (!game.IsPlaying || Time.timeScale <= 0f)
            return;

        if (Time.time < noticeUntil)
            GUI.Box(new Rect(Screen.width - 268, 155, 256, 34), notice);
        EnemyHealth boss = waves.ActiveBoss;
        if (!IsAssignedMap || (waves.IsBossPhase && (boss == null || boss.CurrentHealth <= 0)))
            return;

        if (WonCurrentMap || !pickups.MinigameUnlocked || !waves.IsBossPhase || attempts >= MaxAttempts)
        {
            string hint = WonCurrentMap ? "Đã thắng minigame của map này"
                : attempts >= MaxAttempts ? "Đã dùng hết lượt minigame"
                : !pickups.MinigameUnlocked ? $"Hạ tinh anh để tìm thêm {pickups.KeysNeededForMinigame} chìa"
                : "Đủ chìa · Minigame mở khi boss xuất hiện";
            GUI.Box(new Rect(Screen.width - 268, 98, 256, 43), $"{GameNames[GameIndex]}\n{hint}");
            return;
        }

        var panel = new Rect(Screen.width - 268, 98, 256, 54);
        GUI.Box(panel, "");
        var button = new Rect(panel.x + 4, panel.y + 4, panel.width - 8, 26);
        bool enabled = GUI.enabled;
        GUI.enabled = enabled && pickups.Gold >= Cost;
        string action = attempts == 0 ? GameNames[GameIndex] : "Chơi lại";
        bool selected = GUI.Button(button, $"{action} · 1 chìa + {Cost} xu");
        GUI.enabled = enabled;
        GUI.Label(new Rect(button.x + 4, button.yMax, button.width, 21), pickups.Gold >= Cost
            ? $"Lượt {attempts + 1}/{MaxAttempts} · Thắng trừ 25% HP boss"
            : $"Lượt {attempts + 1}/{MaxAttempts} · Thiếu {Cost - pickups.Gold} xu");
        if (selected)
            Open(boss);
    }

    // ======================== Mở & Tải scene Minigame ========================
    // Tạm dừng trận đấu chính, ẩn hiển thị/âm thanh của scene hiện tại và bắt đầu tải scene minigame theo chế độ Additive.
    private void Open(EnemyHealth boss)
    {
        if (!IsAssignedMap || WonCurrentMap || attempts >= MaxAttempts ||
            !waves.IsBossPhase || boss == null || boss != waves.ActiveBoss || boss.CurrentHealth <= 0)
            return;

        string path = "Assets/Scenes/Minigames/" + SceneNames[GameIndex] + ".unity";
        if (!Application.CanStreamedLevelBeLoaded(path))
        {
            ShowNotice("Chưa tải được minigame");
            Debug.LogError($"BalancingTest: thiếu scene minigame trong Build Settings: {path}", this);
            return;
        }

        previousScale = Time.timeScale;
        if (!game.PauseForMinigame())
            return;

        // NOTE: Tạm tắt toàn bộ Camera, Canvas, Renderer và AudioSource của scene chính thay vì unload để giữ nguyên vị trí quái và boss.
        foreach (GameObject root in gameObject.scene.GetRootGameObjects())
        {
            Hide<Camera>(root);
            Hide<Canvas>(root);
            Hide<EventSystem>(root);
            Hide<Light2D>(root);
            foreach (Renderer renderer in root.GetComponentsInChildren<Renderer>())
            {
                if (renderer.forceRenderingOff) continue;
                renderer.forceRenderingOff = true;
                hiddenRenderers.Add(renderer);
            }
        }
        foreach (AudioListener listener in FindObjectsByType<AudioListener>(FindObjectsSortMode.None))
            Hide(listener);
        foreach (AudioSource source in FindObjectsByType<AudioSource>(FindObjectsSortMode.None))
        {
            if (!source.isPlaying) continue;
            source.Pause();
            paused.Add(source);
        }

        StartCoroutine(LoadAttempt(path, boss, Cost));
    }

    private void Hide<T>(GameObject root) where T : Behaviour
    {
        foreach (T behaviour in root.GetComponentsInChildren<T>())
            Hide(behaviour);
    }

    private void Hide(Behaviour behaviour)
    {
        if (!behaviour.enabled)
            return;
        behaviour.enabled = false;
        hidden.Add(behaviour);
    }

    // Tải bất đồng bộ scene minigame, kiểm tra controller sẵn sàng rồi mới trừ tài nguyên và gắn callback kết quả.
    private IEnumerator LoadAttempt(string path, EnemyHealth boss, int cost)
    {
        yield return SceneManager.LoadSceneAsync(path, LoadSceneMode.Additive);
        minigameScene = SceneManager.GetSceneByPath(path);
        if (!minigameScene.IsValid() || !minigameScene.isLoaded)
        {
            RestoreGameplay();
            ShowNotice("Chưa tải được minigame");
            yield break;
        }

        SceneManager.SetActiveScene(minigameScene);
        var fruit = FindInScene<FruitSlice>();
        var wind = FindInScene<WindGates>();
        var knife = FindInScene<KnifeHitController>();
        bool ready = fruit != null || wind != null || (knife != null && knife.IsCoreGameplayReady);
        // NOTE: Chỉ trừ chìa khóa + vàng và tăng lượt thử sau khi scene tải xong và controller sẵn sàng để tránh mất oan tài nguyên nếu tải lỗi.
        if (!ready || boss == null || boss != waves.ActiveBoss || boss.CurrentHealth <= 0 ||
            !pickups.TryPayMinigame(cost))
        {
            yield return CloseScene();
            ShowNotice("Chưa thể bắt đầu minigame");
            if (!ready) Debug.LogError($"BalancingTest: thiếu controller hoặc cấu hình trong {path}.", this);
            yield break;
        }

        attempts++;
        attemptBoss = boss;
        waitingForResult = true;
        if (fruit != null)
            fruit.BeginBossAttempt(Complete);
        else if (wind != null)
            wind.BossResult = Complete;
        else
        {
            knife.BossAttempt = true;
            knife.RunCompleted += result => Complete(result.Outcome == KnifeHitRunOutcome.Victory);
        }
    }

    private T FindInScene<T>() where T : Component
    {
        foreach (GameObject root in minigameScene.GetRootGameObjects())
        {
            T component = root.GetComponentInChildren<T>();
            if (component != null) return component;
        }
        return null;
    }

    // ======================== Hoàn tất & Khôi phục Gameplay ========================
    // Nhận kết quả thắng/thua từ minigame (hoặc từ phím Esc) và chuyển về trận đấu boss.
    private void Complete(bool success)
    {
        if (!waitingForResult)
            return;
        waitingForResult = false;
        if (success) wonMaps.Add(map.CurrentMap);
        StartCoroutine(ReturnToFight(success));
    }

    // Chờ một nhịp để người chơi thấy kết quả minigame, đóng scene rồi áp dụng thưởng (trừ 25% HP boss) hoặc phạt (làm chậm).
    private IEnumerator ReturnToFight(bool success)
    {
        // NOTE: Dùng WaitForSecondsRealtime vì Time.timeScale đang bằng 0 khi tạm dừng trận chính.
        yield return new WaitForSecondsRealtime(.85f);
        yield return CloseScene();

        if (success)
        {
            if (attemptBoss != null && attemptBoss == waves.ActiveBoss)
                attemptBoss.ApplyMinigameDamage();
            ShowNotice("Thắng minigame · Boss mất 25% HP");
        }
        else
        {
            if (spawner.ActivePlayerHealth != null)
                spawner.ActivePlayerHealth.ApplyMinigamePenalty();
            ShowNotice("Thua minigame · Chậm 90% trong 3 giây");
        }
        attemptBoss = null;
    }

    private IEnumerator CloseScene()
    {
        SceneManager.SetActiveScene(gameObject.scene);
        if (minigameScene.IsValid() && minigameScene.isLoaded)
            yield return SceneManager.UnloadSceneAsync(minigameScene);
        minigameScene = default;
        RestoreGameplay();
    }

    // Bật lại các thành phần đồ họa, âm thanh của scene chính và trả lại timeScale trước khi mở minigame.
    private void RestoreGameplay()
    {
        foreach (Behaviour behaviour in hidden)
            if (behaviour != null) behaviour.enabled = true;
        hidden.Clear();
        foreach (Renderer renderer in hiddenRenderers)
            if (renderer != null) renderer.forceRenderingOff = false;
        hiddenRenderers.Clear();
        foreach (AudioSource source in paused)
            if (source != null) source.UnPause();
        paused.Clear();
        if (game != null) game.ResumeAfterMinigame(previousScale);
    }

    private void ShowNotice(string message)
    {
        notice = message;
        noticeUntil = Time.time + 4f;
    }

    private void OnDestroy()
    {
        if (map != null) map.PlayerRelocated -= ResetMap;
        RestoreGameplay();
    }
}
