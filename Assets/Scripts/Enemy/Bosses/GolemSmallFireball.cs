using UnityEngine;

namespace BalancingTestEnemies
{
    // Cầu lửa nhỏ bắn toả ra khi cầu lửa lớn của Golem phát nổ, gây sát thương một lần rồi biến mất.
    // Gắn động lên GameObject Fireball_Small do GolemFireball sinh ra.
    public class GolemSmallFireball : MonoBehaviour
    {
        private const float Speed = 6f;
        private const float LifeTime = 1.2f;
        private const float HitRadius = 0.5f;

        private Vector2 direction;
        private int damage;
        private bool hit;

        // Gán hướng bay chuẩn hoá, sát thương và hẹn giờ tự huỷ theo LifeTime.
        public void Setup(Vector2 dir, int dmg)
        {
            direction = dir.normalized;
            damage = dmg;
            Destroy(gameObject, LifeTime);
        }

        // Di chuyển thẳng theo direction và kiểm tra khoảng cách trúng Player theo HitRadius.
        private void Update()
        {
            if (hit) return;

            transform.position += (Vector3)(direction * (Speed * Time.deltaTime));

            // NOTE: Tìm Player qua PlayerHealth thay vì tag vì Player trong scene đang để Untagged.
            PlayerHealth found = FindFirstObjectByType<PlayerHealth>();
            GameObject playerObject = found != null ? found.gameObject : null;
            if (playerObject == null) return;

            if (Vector2.Distance(transform.position, playerObject.transform.position) > HitRadius) return;

            PlayerHealth health = playerObject.GetComponent<PlayerHealth>();
            if (health != null) health.TakeCombatDamage(damage, transform.position);

            hit = true;
            Destroy(gameObject);
        }
    }
}
