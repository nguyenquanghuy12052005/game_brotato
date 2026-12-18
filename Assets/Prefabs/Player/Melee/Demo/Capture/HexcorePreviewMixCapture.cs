using System.Collections.Generic;
using UnityEngine;

// Component tạm thời gắn vào AudioListener bởi công cụ thu âm Preview trong Editor để ghi lại luồng audio mix.
// Added temporarily to the preview listener by the editor capture runner.
public sealed class HexcorePreviewMixCapture : MonoBehaviour
{
    private readonly List<float> mix = new();
    private bool recording;
    private int channels;

    // Bắt đầu phiên ghi âm và xóa buffer cũ
    public void Begin()
    {
        lock (mix)
        {
            mix.Clear();
            channels = 0;
            recording = true;
        }
    }

    // Kết thúc phiên ghi âm và trả về toàn bộ mẫu âm thanh đã thu cùng số kênh
    public float[] End(out int channelCount)
    {
        lock (mix)
        {
            recording = false;
            channelCount = channels;
            return mix.ToArray();
        }
    }

    // Callback của Unity trên audio thread để gom dữ liệu PCM khi đang ghi
    private void OnAudioFilterRead(float[] data, int channelCount)
    {
        // NOTE: Phải lock(mix) vì OnAudioFilterRead chạy trên audio thread, tách biệt với main thread gọi Begin/End.
        lock (mix)
        {
            if (!recording) return;
            if (channels != 0 && channels != channelCount) return;
            channels = channelCount;
            mix.AddRange(data);
        }
    }
}
