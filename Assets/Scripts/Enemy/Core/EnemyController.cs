using UnityEngine;

// Điều khiển di chuyển cơ bản của quái cận chiến: đuổi theo target (Player) bằng Rigidbody2D.
// Gắn lên prefab quái; nếu bật trainingDummy hoặc bị EnemyRangedMovement tắt thì sẽ đứng yên.
[RequireComponent(typeof(Rigidbody2D))]
public class EnemyController : MonoBehaviour
{
    [Header("Di chuyển & Mục tiêu")]
    [Tooltip("Mục tiêu để quái đuổi theo (thường là Transform của Player).")]
    [SerializeField] private Transform target;
    [Tooltip("Tốc độ di chuyển cơ bản (đơn vị/giây).")]
    [SerializeField] private float moveSpeed = 2f;
    [Tooltip("Khoảng cách tối thiểu giữ lại với mục tiêu để quái dừng trước khi chạm đè.")]
    [SerializeField] private float stopDistance = 0f;
    private bool trainingDummy;

    private Rigidbody2D enemyRigidbody;

    // Tự tìm Player theo tag nếu chưa được gán mục tiêu từ Inspector hoặc spawner.
    private void Start()
    {
        if (target == null && !trainingDummy)
        {
            GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
            if (playerObj != null)
            {
                target = playerObj.transform;
            }
        }
    }

    private void Awake()
    {
        enemyRigidbody = GetComponent<Rigidbody2D>();
    }

    // Gán mục tiêu đuổi theo mới (thường do EnemySpawner gọi khi spawn hoặc đổi nhân vật).
    public void SetTarget(Transform playerTarget)
    {
        target = playerTarget;
    }

    // Đánh dấu quái là bia tập đứng yên và gỡ các script tấn công/di chuyển tầm xa nếu có.
    public void SetTrainingDummy(bool value)
    {
        trainingDummy = value;
        if (!value) return;
        if (TryGetComponent<EnemyMeleeAttack>(out var melee)) Destroy(melee);
        if (TryGetComponent<EnemyRangedAttack>(out var rangedAttack)) Destroy(rangedAttack);
        if (TryGetComponent<EnemyRangedMovement>(out var rangedMovement)) Destroy(rangedMovement);
    }

    public float MoveSpeed => moveSpeed;
    internal bool UseBotSteering { get; set; }
    public bool IsTrainingDummy => trainingDummy;

    // Cập nhật tốc độ di chuyển (ép về >= 0).
    public void SetMoveSpeed(float speed)
    {
        moveSpeed = Mathf.Max(0f, speed);
    }

    // Quái dừng lại khi còn cách mục tiêu chừng này, tránh lao qua rồi quay lại.
    public void SetStopDistance(float distance)
    {
        stopDistance = Mathf.Max(0f, distance);
    }

    // Tính bước di chuyển theo tốc độ hiện tại (có tính hệ số làm chậm và lực kéo từ MageEnemyStatus).
    private void FixedUpdate()
    {
        var status = GetComponent<MageEnemyStatus>();
        Vector2 step = Vector2.zero;
        if (!trainingDummy && target != null && moveSpeed > 0f)
        {
            Vector2 toTarget = (Vector2)target.position - enemyRigidbody.position;
            float distance = toTarget.magnitude;
            if (distance > stopDistance)
            {
                float speed = moveSpeed * (status != null ? status.MoveMultiplier : 1f);
                // NOTE: Dùng Mathf.Min để bước cuối không vượt quá stopDistance gây giật lùi.
                step = toTarget / distance * Mathf.Min(speed * Time.fixedDeltaTime, distance - stopDistance);
            }
        }
        if (status != null) step += status.GravityVelocity * Time.fixedDeltaTime;
        if (step.sqrMagnitude <= 0f) return;
        // NOTE: Trong BalancingTest bật UseBotSteering để né vật cản/quái khác thay vì đi xuyên thẳng.
        if (UseBotSteering) BalancingTestEnemies.EnemySteering.MoveAvoiding(enemyRigidbody, step, .35f, GetInstanceID());
        else enemyRigidbody.MovePosition(enemyRigidbody.position + step);
    }
}
