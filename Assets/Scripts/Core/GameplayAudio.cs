using System.Collections.Generic;
using UnityEngine;

// Cue numbers are the stable IDs in the AudioPreview catalog.
// Quản lý phát âm thanh hiệu ứng chiến đấu (SFX one-shot và loop) theo cue ID và phase,
// gắn lên object điều phối audio trong scene gameplay để đồng bộ pause theo Time.timeScale.
internal sealed class GameplayAudio : MonoBehaviour
{
    // Các pha âm thanh của một kỹ năng hoặc đòn đánh (tung chiêu, trúng đích, tụ lực, bay, kết thúc).
    internal enum Phase { Launch, Hit, Windup, Travel, End }

    // Instance đang hoạt động trong scene hiện tại.
    private static GameplayAudio active;
    // Kho clip nạp từ Resources theo tên file (dạng "{cue}_{Phase}" hoặc "{cue}_Loop").
    private readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
    // Lưu thời điểm phát gần nhất của từng (cue, phase) để chống phát chồng liên tục.
    private readonly Dictionary<(int, Phase), float> lastPlayed = new Dictionary<(int, Phase), float>();
    // AudioSource 2D dùng chung để phát các hiệu ứng one-shot.
    private AudioSource effects;
    // Danh sách AudioSource đang phát lặp để tự động Pause/UnPause khi game dừng.
    private readonly List<AudioSource> loops = new List<AudioSource>();
    private bool loopsPaused;

    // Gắn AudioSource lặp theo cue "{cue}_Loop" lên GameObject hiệu ứng và đưa vào danh sách theo dõi pause.
    internal static void StartLoop(Component emitter, GameObject effect, int cue)
    {
        if (!EnabledFor(emitter) || !active.clips.TryGetValue($"{cue}_Loop", out AudioClip clip)) return;
        var source = effect.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.clip = clip;
        source.loop = true;
        source.spatialBlend = 0f;
        source.volume = .18f;
        source.Play();
        // NOTE: Nếu hiệu ứng sinh ra đúng lúc game đang pause (Time.timeScale == 0) thì phải pause ngay lập tức.
        if (Time.timeScale == 0f) source.Pause();
        active.loops.Add(source);
    }

    // Dọn các AudioSource đã bị hủy và đồng bộ trạng thái Pause/UnPause cho âm thanh lặp theo Time.timeScale.
    private void LateUpdate()
    {
        bool pause = Time.timeScale == 0f;
        // NOTE: Duyệt ngược danh sách để RemoveAt(i) khi effect bị destroy không làm lệch chỉ số vòng lặp.
        for (int i = loops.Count - 1; i >= 0; i--)
        {
            AudioSource source = loops[i];
            if (source == null) loops.RemoveAt(i);
            else if (pause != loopsPaused)
            {
                if (pause) source.Pause();
                else source.UnPause();
            }
        }
        loopsPaused = pause;
    }

    // Kiểm tra emitter có nằm cùng scene với GameplayAudio đang hoạt động hay không.
    internal static bool EnabledFor(Component emitter) =>
        active != null && emitter.gameObject.scene == active.gameObject.scene;

    // Nạp kho AudioClip từ Resources, khởi tạo AudioSource chính và giữ duy nhất một AudioListener trong scene.
    private void Awake()
    {
        active = this;
        foreach (AudioClip clip in Resources.LoadAll<AudioClip>("GameplayAudio"))
            clips.Add(clip.name, clip);
        // NOTE: Nạp thư mục GameplayAudioRevision sau để ghi đè các clip đã chỉnh sửa mà không cần xóa bản gốc.
        foreach (AudioClip clip in Resources.LoadAll<AudioClip>("GameplayAudioRevision"))
            clips[clip.name] = clip;
        effects = gameObject.AddComponent<AudioSource>();
        effects.playOnAwake = false;
        effects.spatialBlend = 0f;
        effects.volume = .68f;
        // Keep one listener when the selected character's camera changes.
        // NOTE: Tắt toàn bộ AudioListener khác trong cùng scene để tránh cảnh báo trùng AudioListener khi đổi camera nhân vật.
        foreach (AudioListener listener in FindObjectsByType<AudioListener>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (listener.gameObject.scene == gameObject.scene) listener.enabled = false;
        if (!TryGetComponent<AudioListener>(out var ownListener))
            ownListener = gameObject.AddComponent<AudioListener>();
        ownListener.enabled = true;
    }

    // Phát hiệu ứng âm thanh one-shot theo cue ID và phase; tự chặn spam trong khoảng 0.06 giây.
    internal static void Play(Component emitter, int cue, Phase phase = Phase.Launch, float volume = 1f)
    {
        if (!EnabledFor(emitter)) return;
        var key = (cue, phase);
        // NOTE: Dùng unscaledTime để cơ chế chống spam 0.06s vẫn chính xác ngay cả khi Time.timeScale thay đổi.
        float now = Time.unscaledTime;
        if (active.lastPlayed.TryGetValue(key, out float previous) && now - previous < .06f) return;
        if (!active.clips.TryGetValue($"{cue}_{phase}", out AudioClip clip)) return;
        active.lastPlayed[key] = now;
        active.effects.PlayOneShot(clip, volume);
    }

    // Gỡ tham chiếu static khi object bị hủy để tránh giữ reference sang scene cũ.
    private void OnDestroy()
    {
        if (active == this) active = null;
    }
}
