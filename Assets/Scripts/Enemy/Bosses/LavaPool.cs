using UnityEngine;

namespace BalancingTestEnemies
{
    // Bẫy dung nham đứng yên trên mặt đất: gây sát thương theo chu kỳ khi Player đứng trong bán kính,
    // sau đó nguội dần và tự huỷ. Gắn động lên GameObject LavaPool do GolemFireball sinh ra.
    public class LavaPool : MonoBehaviour
    {
        public const float Radius = 1.1f;
        private int damage;
        private float tickInterval, nextTick, fadeAt, expiresAt;
        private SpriteRenderer view;
        private PlayerHealth player;

        // Thiết lập sát thương, nhịp tick, thời gian tồn tại và chuẩn hoá kích thước sprite khớp bán kính Radius.
        public void Setup(float duration, int dmg, float interval)
        {
            damage = dmg;
            tickInterval = Mathf.Max(0.1f, interval);
            nextTick = Time.time;
            fadeAt = Time.time + Mathf.Max(0.1f, duration);
            expiresAt = fadeAt + 1f;
            view = GetComponent<SpriteRenderer>();
            player = FindFirstObjectByType<PlayerHealth>();
            if (view != null && view.sprite != null)
            {
                // NOTE: Chuẩn hoá scale theo bề rộng sprite để hình ảnh khớp đúng đường kính gây sát thương (2 * Radius).
                float width = Mathf.Max(0.01f, view.sprite.bounds.size.x);
                transform.localScale = Vector3.one * (Radius * 2f / width);
            }
            Destroy(gameObject, expiresAt - Time.time);
        }

        // Cập nhật hiệu ứng mờ dần ở giây cuối và gây sát thương định kỳ nếu Player đứng trong hố.
        private void Update()
        {
            if (view != null)
            {
                float fade = Mathf.Clamp01(expiresAt - Time.time);
                view.color = new Color(1f, 1f, 1f, fade);
            }
            // NOTE: Từ thời điểm fadeAt trở đi hố chỉ đang nguội về mặt hình ảnh, không gây sát thương ẩn.
            if (Time.time >= fadeAt || Time.time < nextTick || player == null) return;
            if (Vector2.Distance(transform.position, player.transform.position) > Radius) return;
            player.TakeCombatDamage(damage, transform.position);
            nextTick = Time.time + tickInterval;
        }
    }
}
