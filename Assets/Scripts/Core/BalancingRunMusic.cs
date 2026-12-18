using UnityEngine;

// Điều khiển nhạc nền theo bản đồ, nhạc đấu boss và nhạc hoàn thành lượt chơi từ thư mục Resources trong BalancingTest.
// Gắn trên object có sẵn AudioSource dùng để phát nhạc nền (2D).
[RequireComponent(typeof(AudioSource))]
internal sealed class BalancingRunMusic : MonoBehaviour
{
    private const string Preferences = "Brotato.MainMenu.";
    private const string Root = "BalancingTestMusic/";
    private static readonly string[] MapTracks = { "Forest", "Moon", "Inferno", "Tundra" };
    private static readonly string[] BossTracks = { "", "140-1", "140-2", "140-3" };

    private AudioSource source;
    private GameManager game;
    private const string ClearTrack = "141-1";

    // Khởi tạo AudioSource theo cấu hình âm lượng/tắt tiếng lưu từ MainMenu và phát nhạc của map đầu tiên.
    internal void Initialize(GameManager manager, int mapIndex)
    {
        game = manager;
        source = GetComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = 0f;
        source.volume = Mathf.Clamp01(PlayerPrefs.GetFloat(Preferences + "Volume", .58f));
        source.mute = PlayerPrefs.GetInt(Preferences + "Music", 1) == 0;
        PlayMap(mapIndex);
    }

    // Phát nhạc nền tương ứng với chỉ số map hiện tại (lặp vô hạn).
    internal void PlayMap(int index) => Play(MapTracks[Mathf.Clamp(index, 0, MapTracks.Length - 1)], true);

    // Phát nhạc đấu boss cho các map có boss (bỏ qua index 0 vì map Forest không có boss).
    internal void PlayBoss(int index)
    {
        if (index > 0 && index < BossTracks.Length) Play(BossTracks[index], true);
    }

    // Phát nhạc chiến thắng một lần khi qua màn; tránh phát lại nếu bản nhạc này đang chạy.
    internal void PlayClear()
    {
        if (source.isPlaying && source.clip != null && source.clip.name == ClearTrack) return;
        Play(ClearTrack, false);
    }

    private void Play(string track, bool loop)
    {
        AudioClip clip = Resources.Load<AudioClip>(Root + track);
        if (clip == null) Debug.LogWarning($"Missing music track: {Root}{track}.", this);
        source.Stop();
        source.clip = clip;
        source.loop = loop;
        if (clip != null) source.Play();
    }

    // Dừng nhạc ngay lập tức khi lượt chơi chuyển sang trạng thái GameOver.
    private void Update()
    {
        if (game == null || game.State != GameManager.GameState.GameOver) return;
        if (source.isPlaying) source.Stop();
    }
}
