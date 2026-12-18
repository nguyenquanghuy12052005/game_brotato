using System;
using System.IO;
using UnityEngine;

// Dữ liệu một mục âm thanh (cue) trong JSON catalog của Audio Preview Studio.
[Serializable]
public sealed class AudioPreviewEntry
{
    public int id;
    public string category, branch, name, description, timing, priority, old, revision;
    public string[] sources, projectLayers;
    public AudioPreviewVariant[] variants;
}

// Dữ liệu một biến thể phối âm của cue, gồm đường dẫn file mix/miss/prior và các lớp âm thanh tách rời.
[Serializable]
public sealed class AudioPreviewVariant
{
    public string name, mix, miss, prior, biome;
    public float seconds;
    public bool loop, silent;
    public AudioPreviewLayer[] layers;
    public bool Approved => name?.StartsWith("Đã duyệt", StringComparison.Ordinal) == true;
}

// Thông tin một lớp âm thanh thành phần (Thi triển, Di chuyển, Va chạm...) và các mốc thời gian đồng bộ hình ảnh.
[Serializable]
public sealed class AudioPreviewLayer
{
    public string label, file;
    public float[] marks;
    public bool loop;
    public float seconds;
}

// Bộ nạp danh sách cue từ Resources/AudioPreview/Catalog và quy đổi đường dẫn file âm thanh thử nghiệm.
[Serializable]
public sealed class AudioPreviewCatalog
{
    public AudioPreviewEntry[] entries;

    // Nạp và parse dữ liệu catalog JSON từ Resources/AudioPreview/Catalog.
    public static AudioPreviewCatalog Load()
    {
        TextAsset data = Resources.Load<TextAsset>("AudioPreview/Catalog");
        return data == null ? null : JsonUtility.FromJson<AudioPreviewCatalog>(data.text);
    }

    // Quy đổi đường dẫn tương đối trong catalog thành đường dẫn tuyệt đối dưới thư mục demos/brotato-audio.
    public static string Resolve(string reference)
    {
        if (string.IsNullOrEmpty(reference)) return null;
        string root = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
        string demo = Path.Combine(root, "demos", "brotato-audio");
        return Path.GetFullPath(Path.Combine(demo, reference));
    }
}
