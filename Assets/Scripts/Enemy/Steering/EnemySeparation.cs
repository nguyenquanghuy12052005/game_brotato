using UnityEngine;

namespace BalancingTestEnemies
{
    // Đẩy quái ra khỏi nhau để tránh chồng chéo sprite khi cùng đuổi Player.
    // Gắn lên prefab quái; dùng đẩy mềm vì collider quái là Trigger nên vật lý không tự tách.
    public class EnemySeparation : MonoBehaviour
    {
        [Header("Cấu hình tách quái")]
        [Tooltip("Bán kính tối thiểu giữa hai con. Nhỏ hơn mức này thì bị đẩy ra.")]
        [SerializeField, Min(0.1f)] private float radius = 0.7f;

        [Tooltip("Lực đẩy mỗi frame. Càng lớn càng tách nhanh nhưng dễ rung.")]
        [SerializeField, Min(0f)] private float pushStrength = 1.5f;

        [Tooltip("Bán kính thân dùng để không đẩy xuyên núi đá.")]
        [SerializeField, Min(0.1f)] private float wallRadius = 0.5f;

        private Rigidbody2D body;

        // NOTE: Buffer tĩnh dùng chung giữa mọi instance để tránh cấp phát rác (GC) mỗi FixedUpdate.
        private static readonly Collider2D[] hits = new Collider2D[16];

        // Lấy tham chiếu Rigidbody2D trên cùng GameObject.
        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
        }

        // Tính tổng vector đẩy từ các quái lân cận và dịch chuyển có né vật cản.
        private void FixedUpdate()
        {
            if (body == null) return;

            // NOTE: Bỏ qua khi quái đã hết máu để xác chết không đẩy quái còn sống.
            EnemyHealth health = GetComponent<EnemyHealth>();
            if (health != null && health.CurrentHealth <= 0) return;

            Vector2 position = body.position;
            int count = Physics2D.OverlapCircle(position, radius, new ContactFilter2D().NoFilter(), hits);
            Vector2 push = Vector2.zero;

            for (int i = 0; i < count; i++)
            {
                Collider2D other = hits[i];
                if (other == null || other.attachedRigidbody == body) continue;
                if (other.GetComponentInParent<EnemyHealth>() == null) continue;

                Vector2 away = position - other.attachedRigidbody.position;
                float distance = away.magnitude;

                // Trùng khít hoàn toàn thì đẩy theo hướng ngẫu nhiên để tách ra.
                if (distance < 0.01f)
                {
                    away = Random.insideUnitCircle.normalized;
                    distance = 0.01f;
                }

                float overlap = (radius - distance) / radius;
                if (overlap > 0f) push += away.normalized * overlap;
            }

            if (push.sqrMagnitude > 0.0001f)
            {
                // Đẩy nhau nhưng vẫn né núi đá, không đẩy xuyên tường.
                EnemySteering.MoveAvoiding(body, push * pushStrength * Time.fixedDeltaTime,
                    wallRadius, GetInstanceID());
            }
        }
    }
}
