using System;
using System.Collections.Generic;
using UnityEngine;

// Lớp tĩnh quản lý lưu trữ checkpoint (Chơi tiếp) và lịch sử lượt chơi của BalancingTest bằng PlayerPrefs (JSON).
internal static class BalancingRunSave
{
    private const string StorageKey = "Brotato.BalancingRun.v1";
    private const int HistoryLimit = 30;
    internal static bool ResumeRequested { get; set; }

    // Thông tin một thẻ nâng cấp đã chọn trong lượt chơi.
    [Serializable]
    internal sealed class Pick
    {
        public int choice;
        public string name;
    }

    // Dữ liệu trạng thái của một lượt chơi dùng cho checkpoint hoặc bản ghi lịch sử.
    [Serializable]
    internal sealed class Entry
    {
        public int map;
        public int level;
        public int xp;
        public int gold;
        public string character;
        public long timestamp;
        public string result;
        public int[] minigames;
        public List<Pick> picks;
    }

    [Serializable]
    private sealed class Data
    {
        public Entry checkpoint;
        public List<Entry> history = new List<Entry>();
    }

    // Đọc và giải mã dữ liệu lưu từ PlayerPrefs; trả về dữ liệu trống nếu chưa có hoặc JSON bị lỗi.
    private static Data Read()
    {
        string json = PlayerPrefs.GetString(StorageKey, "");
        if (string.IsNullOrEmpty(json)) return new Data();
        try
        {
            var data = JsonUtility.FromJson<Data>(json) ?? new Data();
            data.history ??= new List<Entry>();
            return data;
        }
        catch (ArgumentException)
        {
            return new Data();
        }
    }

    private static void Write(Data data)
    {
        PlayerPrefs.SetString(StorageKey, JsonUtility.ToJson(data));
        PlayerPrefs.Save();
    }

    // Trả về checkpoint hợp lệ để nút Chơi tiếp sử dụng, hoặc null nếu không có/dữ liệu ngoài giới hạn.
    internal static Entry Checkpoint()
    {
        Entry entry = Read().checkpoint;
        return entry != null && entry.map >= 0 && entry.map < 4 && entry.level >= 1 &&
            entry.level <= GameplayProgressionRules.MaxLevel && entry.picks != null ? entry : null;
    }

    internal static Entry[] History() => Read().history.ToArray();

    // Lưu trạng thái checkpoint hiện tại khi người chơi qua màn hoặc cần ghi nhớ tiến độ.
    internal static void Save(Entry entry)
    {
        var data = Read();
        data.checkpoint = entry;
        Write(data);
    }

    // Kết thúc lượt chơi (thắng/thua), ghi vào lịch sử và xóa checkpoint hiện tại.
    internal static void Finish(Entry entry, string result)
    {
        var data = Read();
        AddHistory(data, entry, result);
        data.checkpoint = null;
        Write(data);
    }

    // Đánh dấu checkpoint hiện tại là Bỏ dở khi người chơi bắt đầu lượt mới đè lên.
    internal static void Abandon()
    {
        var data = Read();
        if (data.checkpoint == null) return;
        AddHistory(data, data.checkpoint, "Bỏ dở");
        data.checkpoint = null;
        Write(data);
    }

    // Thêm bản ghi vào đầu danh sách lịch sử và cắt gọn theo HistoryLimit.
    private static void AddHistory(Data data, Entry entry, string result)
    {
        entry.result = result;
        entry.timestamp = DateTimeOffset.Now.ToUnixTimeSeconds();
        // NOTE: Xóa picks và minigames trước khi lưu vào lịch sử để giảm dung lượng chuỗi JSON trong PlayerPrefs.
        entry.picks = null;
        entry.minigames = null;
        data.history.Insert(0, entry);
        if (data.history.Count > HistoryLimit)
            data.history.RemoveRange(HistoryLimit, data.history.Count - HistoryLimit);
    }

    internal static string MapName(int index) => index switch
    {
        0 => "Forest", 1 => "Moon", 2 => "Inferno", 3 => "Tundra", _ => "?"
    };
}

