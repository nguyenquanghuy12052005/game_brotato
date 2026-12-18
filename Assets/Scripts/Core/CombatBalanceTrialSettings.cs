using UnityEngine.SceneManagement;

// Test tuning is isolated to the balancing scenes. Other scenes retain the
// existing gameplay values.
// Lớp static chứa bộ thông số thử nghiệm cân bằng chiến đấu (chỉ kích hoạt trong
// scene BalancingTest hoặc CombatBalanceTest; các scene khác dùng chỉ số gốc từ GameplayProgressionRules).
public static class CombatBalanceTrialSettings
{
    // Bật bộ thông số đề xuất mới khi chạy thử trong scene CombatBalanceTest.
    public static bool Proposed { get; set; }
    // Bật bộ thông số trung gian (ưu tiên cao hơn Proposed nếu không ở BalancingTest).
    public static bool Intermediate { get; set; }

    // Kiểm tra có đang ở scene BalancingTest (luôn áp dụng bộ Proposed).
    private static bool IsBalancingTest => SceneManager.GetActiveScene().name == "BalancingTest";
    // NOTE: Chỉ cho phép ghi đè thông số ở 2 scene thử nghiệm để không ảnh hưởng gameplay chính.
    private static bool IsProposed => IsBalancingTest || (Proposed &&
        SceneManager.GetActiveScene().name == "CombatBalanceTest");
    private static bool IsIntermediate => !IsBalancingTest && Intermediate &&
        SceneManager.GetActiveScene().name == "CombatBalanceTest";

    // Tỷ lệ tăng HP tối đa theo mỗi mốc chỉ số (ưu tiên Intermediate -> Proposed -> mặc định).
    public static float HealthPerStatLevel => IsIntermediate ? .075f : IsProposed ? .05f : GameplayProgressionRules.HealthPerStatLevel;
    // Tỷ lệ tăng tốc chạy theo mỗi mốc chỉ số.
    public static float MovementPerStatLevel => IsIntermediate ? .0175f : IsProposed ? .01f : GameplayProgressionRules.MovementPerStatLevel;
    // Tỷ lệ tăng sát thương theo mỗi mốc chỉ số.
    public static float DamagePerStatLevel => IsIntermediate ? .075f : IsProposed ? .05f : GameplayProgressionRules.DamagePerStatLevel;
    // Sát thương cơ bản của vũ khí cận chiến trong kịch bản thử nghiệm.
    public static float MeleeBasicDamage => IsProposed ? 9f : 7f;
    // Sát thương đạn lửa cơ bản của Pháp sư trong kịch bản thử nghiệm.
    public static float MageFireDamage => IsProposed ? 16f : 20f;
}
