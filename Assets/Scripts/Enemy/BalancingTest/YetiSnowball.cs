using UnityEngine;

namespace BalancingTestEnemies
{
    /// <summary>
    /// Viên tuyết Yeti ném ra. Bay THẲNG theo hướng đã chọn, không bám Player —
    /// Player né được nếu di chuyển ra khỏi đường bay.
    ///
    /// Bay đủ xa để phủ hết map: tốc độ 16 x 6 giây = 96 unit (map chỉ 34).
    /// </summary>
    public class YetiSnowball : MonoBehaviour
    {
        [SerializeField, Min(0.1f)] private float speed = 16f;
        [SerializeField, Min(1)] private int damage = 20;
        [Tooltip("Tự xoá sau bao lâu. Phải đủ lâu để bay hết map.")]
        [SerializeField, Min(0.5f)] private float lifeTime = 6f;
        [Tooltip("Bán kính trúng.")]
        [SerializeField, Min(0.1f)] private float hitRadius = 0.8f;

        private Vector2 direction;
        private bool launched;

        /// <summary>Chọn hướng bay ngay lúc ném — không đổi giữa đường.</summary>
        public void Launch(Vector2 fromPosition, Vector2 targetPosition, int dmg)
        {
            damage = dmg;

            Vector2 toTarget = targetPosition - fromPosition;
            direction = toTarget.sqrMagnitude > 0.0001f ? toTarget.normalized : Vector2.right;

            launched = true;
            Destroy(gameObject, lifeTime);
        }

        private void Update()
        {
            if (!launched) return;

            // Bay thẳng theo hướng đã chốt.
            transform.position += (Vector3)(direction * (speed * Time.deltaTime));

            // Trúng Player thì gây sát thương.
            PlayerHealth target = FindFirstObjectByType<PlayerHealth>();
            if (target != null &&
                Vector2.Distance(transform.position, target.transform.position) <= hitRadius)
            {
                target.TakeCombatDamage(damage, transform.position);
                Destroy(gameObject);
            }
        }
    }
}
