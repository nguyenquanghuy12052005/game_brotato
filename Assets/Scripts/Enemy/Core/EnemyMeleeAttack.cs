using System.Collections;
using UnityEngine;

// Quái đánh gần: đuổi Player, tới tầm thì dừng, giơ dao lấy đà rồi mới gây sát thương.
// Chỉ trừ máu đúng lúc chém trúng và Player còn trong tầm — né ra thì trượt.
[RequireComponent(typeof(EnemyController))]
[RequireComponent(typeof(Animator))]
public class EnemyMeleeAttack : MonoBehaviour
{
    // ======================== Cấu hình Inspector ========================
    [Header("Tầm đánh")]
    [Tooltip("Khoảng cách tối đa để quái bắt đầu chém và gây sát thương.")]
    [SerializeField, Min(0.1f)] private float attackRange = 1.2f;
    [Tooltip("Thời gian lấy đà (giây) trước khi đòn chém thực sự gây sát thương.")]
    [SerializeField, Min(0f)] private float windupTime = 0.35f;
    [Tooltip("Thời gian hồi chiêu giữa hai lần tấn công (giây).")]
    [SerializeField, Min(0.1f)] private float cooldown = 1.5f;
    [Tooltip("Sát thương cơ bản mỗi đòn đánh gần.")]
    [SerializeField, Min(1)] private int damage = 10;

    // ======================== Trạng thái Runtime ========================

    private EnemyController movement;
    private Animator animator;
    private SpriteRenderer view;
    private Transform player;
    private PlayerHealth playerHealth;
    private float nextAttackTime;
    private bool attacking;
    private int currentState;

    private static readonly int IdleState = Animator.StringToHash("Idle");
    private static readonly int WalkState = Animator.StringToHash("Walk");
    private static readonly int AttackState = Animator.StringToHash("Attack");

    // EnemyGrowth nâng sát thương theo thời gian sống.
    public int Damage
    {
        get => damage;
        set => damage = Mathf.Max(1, value);
    }

    // Gán lại mục tiêu Player và PlayerHealth (dùng khi spawner bind lại nhân vật).
    public void SetPlayerActor(Transform target, PlayerHealth health)
    {
        player = target;
        playerHealth = health;
    }

    // ======================== Unity Lifecycle ========================
    private void Awake()
    {
        movement = GetComponent<EnemyController>();
        animator = GetComponent<Animator>();
        view = GetComponentInChildren<SpriteRenderer>();

        // Dừng đúng ở tầm đánh, nếu không quái lao qua Player rồi quay lại.
        movement.SetStopDistance(attackRange);

        GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
        if (playerObject != null)
        {
            player = playerObject.transform;
            playerHealth = playerObject.GetComponent<PlayerHealth>();
        }
    }

    // Cập nhật hướng nhìn, chọn animation Idle/Walk và kích hoạt Attack khi đủ tầm và hết cooldown.
    private void Update()
    {
        if (attacking)
        {
            return;
        }

        if (player == null)
        {
            PlayState(IdleState);
            return;
        }

        FacePlayer();

        float distance = Vector2.Distance(transform.position, player.position);
        if (distance > attackRange)
        {
            PlayState(WalkState);
            return;
        }

        PlayState(IdleState);
        if (Time.time >= nextAttackTime)
        {
            StartCoroutine(Attack());
        }
    }

    // ======================== Logic tấn công & Animation ========================
    // Chỉ gọi Play khi đổi state, gọi mỗi frame sẽ reset animation về frame 0.
    private void PlayState(int state)
    {
        if (currentState == state)
        {
            return;
        }
        currentState = state;
        animator.Play(state, 0, 0f);
    }

    // Lật sprite theo hướng ngang của Player.
    private void FacePlayer()
    {
        if (view == null || player == null)
        {
            return;
        }
        view.flipX = player.position.x < transform.position.x;
    }

    // Chạy animation lấy đà rồi kiểm tra lại tầm đánh trước khi trừ máu Player.
    private IEnumerator Attack()
    {
        attacking = true;
        // NOTE: Cộng cả cooldown + windupTime vào nextAttackTime để tính thời gian nghỉ sau khi vung đòn.
        nextAttackTime = Time.time + cooldown + windupTime;
        PlayState(AttackState);
        GameplayAudio.Play(this, 109);

        yield return new WaitForSeconds(windupTime);

        // Chỉ trừ máu nếu Player vẫn còn trong tầm lúc dao chém xuống.
        if (player != null && playerHealth != null
            && Vector2.Distance(transform.position, player.position) <= attackRange)
        {
            var status = GetComponent<MageEnemyStatus>();
            float multiplier = status != null ? status.OutgoingDamageMultiplier : 1f;
            playerHealth.TakeCombatDamage(Mathf.CeilToInt(damage * multiplier), transform.position);
        }

        attacking = false;
        currentState = 0;
    }
}
