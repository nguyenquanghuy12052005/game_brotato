using System;
using UnityEngine;

// Quản lý HP, thời gian miễn sát thương sau khi trúng đòn, các trạng thái làm chậm/đóng băng và sự kiện chết.
// Gắn lên object Player gốc (cùng cấp với PlayerController).
public class PlayerHealth : MonoBehaviour
{
    [Header("Cấu hình máu & miễn sát thương")]
    [Tooltip("Lượng HP tối đa ban đầu của người chơi.")]
    [SerializeField] private int maxHealth = 100;
    [Tooltip("Thời gian miễn sát thương (giây) sau mỗi lần mất máu để tránh tụt HP liên tục từng frame.")]
    [SerializeField] private float damageCooldown = 0.75f;

    [Tooltip("Lượng HP hiện tại trong trận (được khởi tạo bằng maxHealth khi Awake).")]
    [SerializeField] private int currentHealth;

    private float nextDamageTime;
    private float combatSlowUntil, combatFreezeUntil, minigameSlowUntil;
    private float combatSlow = 1f;

    internal float TerrainMoveMultiplier { get; set; } = 1f;

    // Hệ số tốc độ tổng hợp từ địa hình và các hiệu ứng chiến đấu/minigame.
    // NOTE: Dùng Mathf.Min để giữ mức làm chậm mạnh nhất thay vì nhân chồng nhiều nguồn làm chậm với nhau.
    internal float CombatMoveMultiplier => Time.time < combatFreezeUntil ? 0f
        : Mathf.Min(TerrainMoveMultiplier, Mathf.Min(Time.time < combatSlowUntil ? combatSlow : 1f,
            Time.time < minigameSlowUntil ? .1f : 1f));

    // Phạt giảm 90% tốc chạy trong 3 giây khi thua hoặc thoát minigame boss.
    internal void ApplyMinigamePenalty() => minigameSlowUntil = Time.time + 3f;

    // Áp dụng làm chậm trong chiến đấu; giữ mức chậm thấp hơn nếu hiệu ứng cũ vẫn còn hạn.
    internal void ApplyCombatSlow(float multiplier, float duration)
    {
        combatSlow = Mathf.Min(Time.time < combatSlowUntil ? combatSlow : 1f, Mathf.Clamp01(multiplier));
        combatSlowUntil = Mathf.Max(combatSlowUntil, Time.time + duration);
    }

    // Khóa di chuyển hoàn toàn (tốc độ về 0) trong duration giây.
    internal void FreezeCombatMovement(float duration) =>
        combatFreezeUntil = Mathf.Max(combatFreezeUntil, Time.time + duration);
    private bool isDead;
    private bool canTakeDamage = true;
    public int CurrentHealth => currentHealth;
    public int MaxHealth => maxHealth;
    public event Action Died;
    internal Func<Vector2, int, int> ModifyCombatDamage { get; set; }

    private void Awake()
    {
        currentHealth = maxHealth;
    }

    // Nhận sát thương chung (không có vị trí nguồn, ví dụ sát thương địa hình).
    public void TakeDamage(int damage) => ApplyDamage(damage, null);

    // Nhận sát thương chiến đấu có kèm tọa độ nguồn để callback ModifyCombatDamage xử lý nếu có.
    internal void TakeCombatDamage(int damage, Vector2 source) => ApplyDamage(damage, source);

    // Kiểm tra miễn sát thương/cooldown, áp dụng sửa đổi sát thương (nếu có), trừ HP và kích hoạt Die khi HP về 0.
    private void ApplyDamage(int damage, Vector2? source)
    {
        if (!canTakeDamage || isDead || damage <= 0)
        {
            return;
        }

        if (Time.time < nextDamageTime)
        {
            return;
        }

        if (source.HasValue && ModifyCombatDamage != null)
            damage = ModifyCombatDamage(source.Value, damage);
        if (damage <= 0) return;

        currentHealth = Mathf.Max(0, currentHealth - damage);
        GameplayAudio.Play(this, 4);
        nextDamageTime = Time.time + Mathf.Max(0f, damageCooldown);

        Debug.Log($"Player HP: {currentHealth}/{maxHealth}");

        if (currentHealth == 0)
        {
            Die();
        }
    }

    // Đánh dấu nhân vật đã chết và phát sự kiện Died.
    private void Die()
    {
        isDead = true;

        Debug.Log("Player đã chết!");
        Died?.Invoke();
    }

    // Bật hoặc tắt trạng thái có thể nhận sát thương (dùng khi tạm bất tử hoặc chuyển cảnh).
    public void SetDamageEnabled(bool value)
    {
        canTakeDamage = value;
    }

    // Tăng HP tối đa thêm amount và hồi ngay lượng máu tương ứng (khi còn sống).
    public void IncreaseMaximumHealthAndHeal(int amount)
    {
        if (amount <= 0 || isDead) return;
        maxHealth += amount;
        currentHealth = Mathf.Min(maxHealth, currentHealth + amount);
    }

    // Sang map mới thì hồi đầy máu.
    // NOTE: Đặt lại toàn bộ timer làm chậm, đóng băng, cooldown sát thương và hệ số địa hình về mặc định.
    public void RestoreFullHealth()
    {
        currentHealth = maxHealth;
        isDead = false;
        canTakeDamage = true;
        nextDamageTime = 0f;
        combatSlowUntil = combatFreezeUntil = minigameSlowUntil = 0f;
        combatSlow = 1f;
        TerrainMoveMultiplier = 1f;
    }

    // Hồi HP tối đa đến maxHealth; trả về false nếu đã chết hoặc máu đã đầy.
    public bool Heal(int amount)
    {
        if (isDead || amount <= 0 || currentHealth >= maxHealth) return false;
        currentHealth = Mathf.Min(maxHealth, currentHealth + amount);
        return true;
    }
}
