using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace BalancingTestEnemies
{
    // Cầu lửa lớn do boss Lava Golem ném ra: bay tới đích (hoặc trúng Player giữa đường) rồi nổ,
    // tách thành 6 cầu lửa nhỏ toả tròn và để lại một hố dung nham gần Player. Gắn động lên GameObject GolemFireball.
    public class GolemFireball : MonoBehaviour
    {
        // ======================== Cấu hình Inspector ========================
        [Header("Cấu hình cầu lửa & hố dung nham")]
        [Tooltip("Tốc độ bay của cầu lửa lớn (unit/giây).")]
        [SerializeField, Min(0.1f)] private float speed = 7f;
        [Tooltip("Sát thương gây ra khi cầu lửa lớn nổ trúng Player.")]
        [SerializeField, Min(1)] private int impactDamage = 23;
        [Tooltip("Sát thương của mỗi cầu lửa nhỏ bắn toả ra khi nổ.")]
        [SerializeField, Min(1)] private int smallDamage = 11;
        [Tooltip("Thời gian tồn tại của hố dung nham trước khi nguội (giây).")]
        [SerializeField, Min(0.1f)] private float poolDuration = 4f;
        [Tooltip("Sát thương mỗi nhịp khi Player đứng trong hố dung nham.")]
        [SerializeField, Min(1)] private int poolDamage = 7;
        [Tooltip("Khoảng thời gian giữa hai lần gây sát thương của hố dung nham (giây).")]
        [SerializeField, Min(0.1f)] private float poolTickInterval = 0.6f;

        [Header("Hiệu ứng mảnh vỡ & hố dung nham")]
        [Tooltip("Sprite cầu lửa nhỏ.")]
        [SerializeField] private Sprite smallBallSprite;
        [Tooltip("Sprite hố dung nham.")]
        [SerializeField] private Sprite poolSprite;

        // ======================== Trạng thái Runtime ========================
        private Vector2 destination;
        private bool launched;

        // ======================== API khởi tạo & Unity Lifecycle ========================

        // Kích hoạt cầu lửa bay tới toạ độ đích với sprite mảnh vỡ và hố dung nham được truyền vào.
        public void Launch(Vector2 target, Sprite smallBall, Sprite pool)
        {
            destination = target;
            smallBallSprite = smallBall;
            poolSprite = pool;
            launched = true;
        }

        // Di chuyển cầu lửa mỗi frame và kiểm tra va chạm sớm với Player hoặc đã tới đích.
        private void Update()
        {
            if (!launched) return;

            Vector2 position = transform.position;
            Vector2 toTarget = destination - position;

            // NOTE: Trúng Player giữa đường thì nổ ngay tại chỗ (cầu lớn gây impactDamage,
            // sau đó các cầu nhỏ toả ra vẫn có thể gây sát thương tiếp).
            PlayerHealth player = FindPlayer();
            if (player != null &&
                Vector2.Distance(position, player.transform.position) <= 0.9f)
            {
                transform.position = player.transform.position;
                StartCoroutine(Shatter());
                return;
            }

            if (toTarget.magnitude <= speed * Time.deltaTime)
            {
                transform.position = destination;
                StartCoroutine(Shatter());
                return;
            }

            transform.position = position + toTarget.normalized * (speed * Time.deltaTime);
        }

        // ======================== Xử lý nổ & sinh cầu nhỏ / hố dung nham ========================

        // Xử lý nổ tại vị trí hiện tại: gây sát thương vùng gần, bắn 6 cầu nhỏ và đặt hố dung nham.
        private IEnumerator Shatter()
        {
            launched = false;

            PlayerHealth player = FindPlayer();
            if (player != null && Vector2.Distance(transform.position, player.transform.position) <= 1.4f)
            {
                player.TakeCombatDamage(impactDamage, transform.position);
            }

            // Sáu cầu nhỏ toả đều.
            for (int i = 0; i < 6; i++)
            {
                float angle = i * 60f * Mathf.Deg2Rad;
                Vector2 dir = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                SpawnSmallBall(dir);
            }

            SpawnPool(player);

            // NOTE: Chỉ ẩn sprite rồi đợi 0.4s mới Destroy để coroutine hoàn tất nhịp nổ gọn gàng.
            var renderer = GetComponent<SpriteRenderer>();
            if (renderer != null) renderer.enabled = false;

            yield return new WaitForSeconds(0.4f);
            Destroy(gameObject);
        }

        // Tạo một cầu lửa nhỏ bay theo hướng direction.
        private void SpawnSmallBall(Vector2 direction)
        {
            var go = new GameObject("Fireball_Small");
            go.transform.SetParent(transform.parent, true);
            go.transform.position = transform.position;

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = smallBallSprite;
            sr.sortingOrder = 20;

            var ball = go.AddComponent<GolemSmallFireball>();
            ball.Setup(direction, smallDamage);
        }

        // Thử tối đa 24 vị trí quanh Player (cách 2.5-4 unit) để đặt hố dung nham ở nơi trống hợp lệ.
        // NOTE: Không đặt thẳng dưới chân Player để hố đóng vai trò bẫy né được thay vì sát thương ép buộc.
        private void SpawnPool(PlayerHealth player)
        {
            if (player == null) return;
            MapManager map = FindFirstObjectByType<MapManager>();
            Vector3 position = Vector3.zero;
            bool placed = false;
            for (int attempt = 0; attempt < 24; attempt++)
            {
                float angle = Random.Range(0f, Mathf.PI * 2f);
                float distance = Random.Range(2.5f, 4f);
                position = player.transform.position +
                    new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * distance;
                if (map != null)
                {
                    Rect bounds = map.PlayableArea;
                    if (position.x - LavaPool.Radius < bounds.xMin ||
                        position.x + LavaPool.Radius > bounds.xMax ||
                        position.y - LavaPool.Radius < bounds.yMin ||
                        position.y + LavaPool.Radius > bounds.yMax) continue;
                }
                bool blocked = false;
                foreach (Collider2D collider in Physics2D.OverlapCircleAll(position, LavaPool.Radius))
                    if (collider.enabled && !collider.isTrigger) { blocked = true; break; }
                if (blocked) continue;
                placed = true;
                break;
            }
            // Không có chỗ hợp lệ thì bỏ hố, không ép xuống chân Player.
            if (!placed) return;

            var go = new GameObject("LavaPool");
            go.transform.SetParent(transform.parent, true);
            go.transform.position = position;

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = poolSprite;
            sr.sortingOrder = 5;   // dưới quái, trên nền

            var pool = go.AddComponent<LavaPool>();
            pool.Setup(poolDuration, poolDamage, poolTickInterval);
        }

        // ======================== Helpers ========================

        // Tìm Player qua component PlayerHealth thay vì tag (do Player đang Untagged).
        private static PlayerHealth FindPlayer()
        {
            PlayerHealth found = FindFirstObjectByType<PlayerHealth>();
            GameObject playerObject = found != null ? found.gameObject : null;
            return playerObject != null ? playerObject.GetComponent<PlayerHealth>() : null;
        }
    }
}
