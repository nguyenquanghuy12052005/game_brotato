using UnityEngine;

// Điều khiển đạn bắn ra từ súng: bay thẳng theo hướng mũi súng, gây sát thương và tự hủy khi trúng quái hoặc hết thời gian.
[RequireComponent(typeof(Rigidbody2D))]
public class Bullet : MonoBehaviour
{
    [Header("Bullet Settings")]
    [Tooltip("Tốc độ bay của viên đạn (đơn vị/giây).")]
    [SerializeField] private float speed = 10f;
    [Tooltip("Thời gian tồn tại tối đa trước khi đạn tự hủy (giây).")]
    [SerializeField] private float lifeTime = 3f;
    [Tooltip("Sát thương cơ bản của viên đạn trước khi nhân hệ số.")]
    [SerializeField] private int damage = 10;

    private Rigidbody2D bulletRigidbody;
    private bool hasHit;
    private float damageMultiplier = 1f;

    // Cập nhật hệ số nhân sát thương theo nâng cấp (không cho phép âm).
    public void SetDamageMultiplier(float value) => damageMultiplier = Mathf.Max(0f, value);

    private void Awake()
    {
        bulletRigidbody = GetComponent<Rigidbody2D>();
    }

    private void Start()
    {
        Destroy(gameObject, lifeTime);
    }

    // Di chuyển đạn bằng MovePosition trong FixedUpdate để đồng bộ với hệ thống vật lý 2D.
    private void FixedUpdate()
    {
        Vector2 nextPosition =
            bulletRigidbody.position
            + (Vector2)transform.right
            * speed
            * Time.fixedDeltaTime;

        bulletRigidbody.MovePosition(nextPosition);
    }

    // Gây sát thương khi chạm quái còn sống rồi vô hiệu hóa đạn ngay lập tức.
    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (hasHit || !gameObject.activeInHierarchy)
        {
            return;
        }

        EnemyHealth enemyHealth = collision.GetComponentInParent<EnemyHealth>();
        if (enemyHealth != null && enemyHealth.CurrentHealth > 0)
        {
            // Destroy diễn ra cuối frame; chặn các callback từ collider khác ngay lập tức.
            hasHit = true;
            // NOTE: Làm tròn lên và giữ tối thiểu 1 sát thương để hệ số nhỏ không làm đạn mất tác dụng.
            enemyHealth.TakeDamage(Mathf.Max(1, Mathf.CeilToInt(damage * damageMultiplier)));
            gameObject.SetActive(false);
            Destroy(gameObject); 
        }
    }
}
