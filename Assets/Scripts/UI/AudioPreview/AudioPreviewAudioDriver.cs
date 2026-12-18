using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.Networking;

// Bộ phát âm thanh độc lập cho Audio Preview Studio, gắn trên GameObject điều khiển âm thanh trong AudioPreviewScene.
// Tách riêng 2 AudioSource bus (Music / SFX) để nạp động các file .wav / .mp3 ngoài thư mục Assets và đồng bộ đồng hồ phát.
public sealed class AudioPreviewAudioDriver : MonoBehaviour
{
    // ======================== Trạng thái Runtime & Properties ========================
    private AudioSource music, sfx, selected;
    private AudioClip loaded;
    private string loadedPath;
    private Coroutine loading;
    private int request;
    private float totalClock;
    private int lastSample;
    private bool wasPlaying;
    public bool Loading => loading != null;
    public bool Playing => selected != null && selected.isPlaying;
    public bool Finished { get; private set; }
    public float Position { get; private set; }
    public float TotalPosition => totalClock;
    public float Length => loaded != null ? loaded.length : 0;
    public string Problem { get; private set; }
    public string Group => selected == music ? "Preview / Music" : "Preview / SFX";

    // ======================== Unity Lifecycle ========================
    // Khởi tạo sẵn 2 bus phát âm thanh 2D (Preview Music và Preview SFX) dưới object hiện tại.
    private void Awake()
    {
        music = MakeBus("Preview Music");
        sfx = MakeBus("Preview SFX");
    }

    private AudioSource MakeBus(string label)
    {
        var child = new GameObject(label);
        child.transform.SetParent(transform, false);
        AudioSource source = child.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = 0;
        return source;
    }

    // ======================== Điều khiển phát & Mix ========================
    // Dừng cue hiện tại và bắt đầu nạp hoặc phát lại file âm thanh theo bus Music/SFX và chế độ loop.
    public void StartClip(string path, bool musicGroup, bool loop)
    {
        StopClip();
        Problem = null;
        selected = musicGroup ? music : sfx;
        if (path == null || !File.Exists(path))
        {
            Problem = "Thiếu tệp âm thanh. Kiểm tra đường dẫn trong catalog.";
            return;
        }
        // NOTE: Tái sử dụng AudioClip đã nạp nếu phát lại đúng đường dẫn cũ để tránh giải mã lại file.
        if (path == loadedPath && loaded != null)
        {
            Begin(loop);
            return;
        }
        if (loaded != null) Destroy(loaded);
        loaded = null;
        loadedPath = null;
        loading = StartCoroutine(LoadClip(path, loop, request));
    }

    // Nạp bất đồng bộ AudioClip từ ổ đĩa qua UnityWebRequestMultimedia rồi phát khi giải mã thành công.
    private IEnumerator LoadClip(string path, bool loop, int token)
    {
        var type = string.Equals(Path.GetExtension(path), ".mp3", StringComparison.OrdinalIgnoreCase)
            ? AudioType.MPEG : AudioType.WAV;
        using var get = UnityWebRequestMultimedia.GetAudioClip(new Uri(path).AbsoluteUri, type);
        yield return get.SendWebRequest();
        // NOTE: Đối chiếu token với request hiện tại để bỏ qua kết quả nếu người dùng đã chuyển hoặc dừng cue trước khi nạp xong.
        if (request != token) yield break;
        loading = null;
        if (get.result != UnityWebRequest.Result.Success)
        {
            Problem = "Unity không đọc được tệp âm thanh · " + get.error;
            yield break;
        }
        loaded = DownloadHandlerAudioClip.GetContent(get);
        if (loaded == null)
        {
            Problem = "Unity không giải mã được tệp âm thanh.";
            yield break;
        }
        loadedPath = path;
        Begin(loop);
    }

    private void Begin(bool loop)
    {
        selected.clip = loaded;
        selected.loop = loop;
        selected.Play();
        wasPlaying = true;
    }

    // Dừng phát ngay lập tức, hủy coroutine nạp đang chạy dở và reset toàn bộ đồng hồ đo tiến độ.
    public void StopClip()
    {
        // NOTE: Tăng request trước khi dừng coroutine để vô hiệu hóa mọi lần nạp cũ còn treo.
        request++;
        if (loading != null) StopCoroutine(loading);
        loading = null;
        if (selected != null)
        {
            selected.Stop();
            selected.clip = null;
        }
        Position = totalClock = 0;
        lastSample = 0;
        Finished = wasPlaying = false;
        Problem = null;
    }

    // Áp dụng âm lượng, trạng thái mute và tính pitch tổng hợp từ tốc độ phát kết hợp dịch cao độ theo nửa cung.
    public void SetMix(float master, float musicLevel, float sfxLevel, bool muteMusic, bool muteSfx, float speed, float pitch)
    {
        music.volume = master * musicLevel;
        sfx.volume = master * sfxLevel;
        music.mute = muteMusic;
        sfx.mute = muteSfx;
        // Công thức: pitch thực = speed * 2^(pitch / 12), kẹp trong khoảng [0.25, 2.0] của AudioSource.
        music.pitch = sfx.pitch = Mathf.Clamp(speed * Mathf.Pow(2, pitch / 12f), .25f, 2f);
    }

    // ======================== Đọc đồng hồ mẫu (Sample Clock) ========================
    // Cập nhật vị trí phát hiện tại dựa trên timeSamples để hình ảnh sân minh họa bám sát tiến độ âm thanh thực tế.
    public void ReadClock()
    {
        if (!wasPlaying || loaded == null || selected == null) return;
        if (!selected.isPlaying)
        {
            wasPlaying = false;
            Finished = true;
            Position = loaded.length;
            return;
        }
        int sample = selected.timeSamples;
        int difference = sample - lastSample;
        // NOTE: Khi loop quay vòng về đầu clip, cộng bù tổng số sample để đồng hồ tổng không bị hụt.
        if (selected.loop && difference < 0) difference += loaded.samples;
        if (difference > 0) totalClock += difference / (float)loaded.frequency;
        lastSample = sample;
        Position = sample / (float)loaded.frequency;
    }

    // Giải phóng AudioClip nạp động khi object bị hủy để tránh rò rỉ bộ nhớ.
    private void OnDestroy()
    {
        if (loaded != null) Destroy(loaded);
    }
}
