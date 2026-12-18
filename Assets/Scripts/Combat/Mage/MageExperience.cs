using System;
using UnityEngine;

// Quản lý cấp độ, điểm kinh nghiệm (EXP) hiện tại và ngưỡng lên cấp của nhân vật.
// Gắn lên Player hoặc bộ điều phối tiến trình (BalancingRunExperience / CharacterProgressionTest).
public sealed class MageExperience : MonoBehaviour
{
    [Header("Cấu hình EXP và cấp độ")]
    [Tooltip("Cấp độ hiện tại của nhân vật (từ 1 đến 60).")]
    [SerializeField, Range(1, 60)] private int level = 1;
    [Tooltip("Lượng EXP đã tích lũy trong cấp độ hiện tại.")]
    [SerializeField, Min(0)] private int currentExperience;
    [Tooltip("Hệ số nhân EXP nhận được (ví dụ Pháp sư được tăng EXP).")]
    [SerializeField, Min(1f)] private float experienceMultiplier = 1f;
    [Tooltip("Giới hạn cấp tối đa có thể đạt trong chế độ chơi hiện tại.")]
    [SerializeField, Range(1, 60)] private int levelLimit = 20;

    private int initialThreshold = 10;
    private int xpIncreasePerLevel = 2;

    public int Level => level;
    public int LevelLimit => levelLimit;
    public int CurrentExperience => currentExperience;
    public int ExperienceToNextLevel => RequiredExperienceForLevel(level);
    public float ExperienceMultiplier => experienceMultiplier;
    public event Action<int> LevelReached;

    // Tính lượng EXP cần để lên cấp tiếp theo: initialThreshold + xpIncreasePerLevel * (currentLevel - 1).
    public int RequiredExperienceForLevel(int currentLevel) =>
        currentLevel >= levelLimit ? 0 : initialThreshold + xpIncreasePerLevel * Mathf.Max(0, currentLevel - 1);

    // Thiết lập đường cong EXP tùy chỉnh (ngưỡng đầu, mức tăng mỗi cấp và giới hạn cấp tối đa).
    public void ConfigureCurve(int initial, int increase, int limit)
    {
        initialThreshold = Mathf.Max(1, initial);
        xpIncreasePerLevel = Mathf.Max(0, increase);
        SetLevelLimit(limit);
    }

    // Cập nhật giới hạn cấp tối đa; cắt EXP dư về 0 nếu nhân vật đã đạt trần mới.
    public void SetLevelLimit(int value)
    {
        levelLimit = Mathf.Clamp(value, 1, 60);
        level = Mathf.Min(level, levelLimit);
        if (level >= levelLimit) currentExperience = 0;
    }

    // Cộng EXP sau khi nhân hệ số và kích hoạt lên cấp liên tiếp cho tới khi hết EXP dư hoặc chạm trần.
    public void AddExperience(int baseAmount)
    {
        if (baseAmount <= 0 || level >= levelLimit) return;
        // NOTE: Ép tối thiểu 1 EXP khi baseAmount > 0 và dùng vòng while để xử lý trường hợp nhảy nhiều cấp một lúc.
        currentExperience += Mathf.Max(1, Mathf.RoundToInt(baseAmount * experienceMultiplier));
        while (level < levelLimit && currentExperience >= ExperienceToNextLevel)
        {
            currentExperience -= ExperienceToNextLevel;
            level++;
            LevelReached?.Invoke(level);
        }
        if (level >= levelLimit) currentExperience = 0;
    }

    // Khôi phục cấp độ và EXP từ dữ liệu lưu khi chọn Chơi tiếp.
    internal void RestoreProgress(int restoredLevel, int xp)
    {
        level = Mathf.Clamp(restoredLevel, 1, levelLimit);
        currentExperience = Mathf.Clamp(xp, 0, Mathf.Max(0, ExperienceToNextLevel - 1));
    }

    // Cập nhật hệ số nhân EXP, đảm bảo không thấp hơn 1 lần EXP gốc.
    public void SetExperienceMultiplier(float value)
    {
        experienceMultiplier = Mathf.Max(1f, value);
    }
}
