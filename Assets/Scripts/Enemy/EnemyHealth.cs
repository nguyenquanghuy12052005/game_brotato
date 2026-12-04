using System;
using UnityEngine;

public class EnemyHealth : MonoBehaviour
{
    [Header("Health Settings")]
    [SerializeField] private int maxHealth = 30;

    [Header("Mạng (trùm)")]
    [Tooltip("Số mạng. 1 = chết ngay khi hết máu. Trùm đặt 4: mất 1 mạng thì hồi đầy máu.")]
    [SerializeField, Min(1)] private int maxLives = 1;

    [Header("Chết")]
    [SerializeField, Min(0f)] private float deathDelay = 1.2f;

    private int currentHealth;
    private int currentLives;
    private bool dying;
    private Animator animator;
    private EnemyController movement;
    private EnemyMeleeAttack melee;
    private EnemyRangedMovement rangedMovement;
    private EnemyRangedAttack rangedAttack;
    private Collider2D hitbox;

    public int CurrentHealth => currentHealth;
    public int MaxHealth => maxHealth;
    public int CurrentLives => currentLives;
    public int MaxLives => maxLives;

    // Bắn ra khi mất 1 mạng nhưng vẫn còn sống (trùm đổi chiêu, HUD cập nhật).
    public event Action<int> LifeLost;

    private static readonly int DeathState = Animator.StringToHash("Death");

    private void Awake()
    {
        currentLives = Mathf.Max(1, maxLives);
        currentHealth = maxHealth;
        animator = GetComponent<Animator>();
        movement = GetComponent<EnemyController>();
        melee = GetComponent<EnemyMeleeAttack>();
        rangedMovement = GetComponent<EnemyRangedMovement>();
        rangedAttack = GetComponent<EnemyRangedAttack>();
        hitbox = GetComponent<Collider2D>();
    }

    public void TakeDamage(int damage)
    {
        if (dying || currentHealth <= 0 || damage <= 0)
        {
            return;
        }

        currentHealth = Mathf.Max(0, currentHealth - damage);

        if (currentHealth > 0)
        {
            return;
        }

        // Còn mạng thì hồi đầy máu cho mạng sau thay vì chết.
        if (currentLives > 1)
        {
            currentLives--;
            currentHealth = maxHealth;
            LifeLost?.Invoke(currentLives);
            return;
        }

        Die();
    }

    public void InitializeHealth(int health)
    {
        maxHealth = Mathf.Max(1, health);
        currentHealth = maxHealth;
    }

    // Đặt số mạng; EnemySpawner gọi khi sinh trùm.
    public void InitializeLives(int lives)
    {
        maxLives = Mathf.Max(1, lives);
        currentLives = maxLives;
    }

    // Hồi máu, không vượt quá tối đa. Dùng cho chiêu hồi máu của trùm.
    public void HealBy(int amount)
    {
        if (amount <= 0 || currentHealth <= 0) return;
        currentHealth = Mathf.Min(maxHealth, currentHealth + amount);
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

        if (movement != null) movement.enabled = false;
        if (melee != null) melee.enabled = false;
        if (rangedMovement != null) rangedMovement.enabled = false;
        if (rangedAttack != null) rangedAttack.enabled = false;
        if (hitbox != null) hitbox.enabled = false;
        if (animator != null) animator.Play(DeathState, 0, 0f);

        Destroy(gameObject, deathDelay);
    }
}
