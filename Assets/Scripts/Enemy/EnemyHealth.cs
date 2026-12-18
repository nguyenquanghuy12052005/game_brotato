using System;
using UnityEngine;

// Quản lý máu, số mạng (nhiều thanh máu cho boss), nhận sát thương và xử lý chết của quái.
// Gắn lên mọi prefab quái/boss để nhận sát thương từ vũ khí và kỹ năng Player.
public class EnemyHealth : MonoBehaviour
{
    // ======================== Cấu hình Inspector ========================
    [Header("Health Settings")]
    [Tooltip("HP tối đa của một mạng quái.")]
    [SerializeField] private int maxHealth = 30;
    [Tooltip("-1: tính EXP theo HP. 0: không cho EXP. Số dương: EXP riêng của prefab.")]
    [SerializeField, Min(-1)] private int experienceReward = -1;

    [Header("Chết")]
    [Tooltip("Thời gian chờ (giây) để chạy animation Death trước khi Destroy GameObject.")]
    [SerializeField, Min(0f)] private float deathDelay = 1.2f;

    [Tooltip("Số thanh máu (mạng) của quái/boss; giá trị > 1 dùng cho boss nhiều pha.")]
    [SerializeField, Min(1)] private int maxLives = 1;

    // ======================== Trạng thái Runtime & Sự kiện ========================
    private int currentLives;
    private int currentHealth;
    internal event Action<int> LifeLost;

    // Hồi HP cho quái khi còn sống, không vượt quá maxHealth.
    internal void HealBy(int amount)
    {
        if (amount > 0 && currentHealth > 0)
            currentHealth += Mathf.Min(amount, maxHealth - currentHealth);
    }
    private bool dying;
    private Animator animator;
    private Collider2D hitbox;

    public int CurrentHealth => currentHealth;
    public int MaxHealth => maxHealth;
    internal bool IsElite { get; set; }
    internal int TotalEncounterHealth => maxHealth * Mathf.Max(1, maxLives);
    internal int RemainingEncounterHealth => currentHealth > 0 ? currentHealth + (currentLives - 1) * maxHealth : 0;
    public int ExperienceReward => experienceReward;
    public event Action<EnemyHealth> Died;
    internal static event Action<EnemyHealth, int, bool> DamageApplied;
    internal static event Action<EnemyHealth> Defeated;

    private static readonly int DeathState = Animator.StringToHash("Death");

    // ======================== Unity Lifecycle ========================
    private void Awake()
    {
        currentHealth = maxHealth;
        currentLives = Mathf.Max(1, maxLives);
        animator = GetComponent<Animator>();
        hitbox = GetComponent<Collider2D>();
    }

    // ======================== Xử lý sát thương & Chết ========================
    // Nhận sát thương mặc định (không chí mạng).
    public void TakeDamage(int damage) => TakeDamage(damage, false);

    // Trừ HP hiện tại, phát sự kiện sát thương và chuyển sang mạng tiếp theo hoặc Die() khi cạn HP.
    internal void TakeDamage(int damage, bool critical)
    {
        if (dying || currentHealth <= 0 || damage <= 0)
        {
            return;
        }

        int lostHealth = Mathf.Min(currentHealth, damage);
        currentHealth -= lostHealth;
        DamageApplied?.Invoke(this, lostHealth, critical);

        if (currentHealth <= 0)
        {
            // NOTE: Khi currentLives > 1 (boss nhiều thanh máu), hết 1 thanh sẽ trừ mạng và hồi đầy thanh mới.
            if (currentLives > 1)
            {
                currentLives--;
                currentHealth = maxHealth;
                LifeLost?.Invoke(currentLives);
            }
            else Die();
        }
    }

    // Trừ 25% tổng HP trận đấu (TotalEncounterHealth) khi người chơi thắng minigame boss.
    internal void ApplyMinigameDamage()
    {
        int remaining = Mathf.CeilToInt(TotalEncounterHealth * .25f);
        // NOTE: Trừ từng phần theo currentHealth để kích hoạt đúng logic chuyển mạng nếu vượt quá 1 thanh HP.
        while (remaining > 0 && !dying && currentHealth > 0)
        {
            int damage = Mathf.Min(remaining, currentHealth);
            TakeDamage(damage);
            remaining -= damage;
        }
    }

    // Khởi tạo lại HP tối đa theo wave khi spawner cấu hình quái.
    public void InitializeHealth(int health)
    {
        maxHealth = Mathf.Max(1, health);
        currentHealth = maxHealth;
    }

    // Khởi tạo lại HP tối đa và phần thưởng EXP khi spawner cấu hình quái.
    public void InitializeHealth(int health, int reward)
    {
        InitializeHealth(health);
        if (reward >= 0) experienceReward = reward;
    }

    // Dùng cho EnemyGrowth: nâng máu tối đa và cộng phần chênh vào máu hiện tại,
    // để quái đang bị thương không tự hồi đầy khi mạnh lên.
    public void GrowHealth(int newMaxHealth)
    {
        int target = Mathf.Max(1, newMaxHealth);
        int gain = target - maxHealth;
        maxHealth = target;
        currentHealth = Mathf.Clamp(currentHealth + Mathf.Max(0, gain), 0, maxHealth);
    }

    // Chạy animation chết rồi mới xoá, để người chơi thấy quái ngã xuống.
    private void Die()
    {
        dying = true;

        // NOTE: Tắt các MonoBehaviour khác và collider ngay lập tức để quái không tiếp tục đánh hay nhận đạn khi đang chạy animation chết.
        foreach (MonoBehaviour behaviour in GetComponents<MonoBehaviour>())
        {
            if (behaviour == null || behaviour == this || behaviour == animator) continue;
            behaviour.StopAllCoroutines();
            behaviour.enabled = false;
        }
        if (hitbox != null) hitbox.enabled = false;
        if (animator != null) animator.Play(DeathState, 0, 0f);

        Died?.Invoke(this);
        Defeated?.Invoke(this);
        GameplayAudio.Play(this, 110, GameplayAudio.Phase.End);
        Destroy(gameObject, deathDelay);
    }
}
