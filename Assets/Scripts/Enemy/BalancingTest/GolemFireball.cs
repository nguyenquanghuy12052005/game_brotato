using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace BalancingTestEnemies
{
    /// <summary>
    /// Cầu lửa Golem ném ra. Bay tới đích rồi vỡ thành các cầu nhỏ bắn toả ra,
    /// đồng thời để lại hố dung nham gây sát thương trong vài giây.
    /// </summary>
    public class GolemFireball : MonoBehaviour
    {
        [SerializeField, Min(0.1f)] private float speed = 7f;
        [SerializeField, Min(1)] private int impactDamage = 25;
        [SerializeField, Min(1)] private int smallDamage = 12;
        [SerializeField, Min(0.1f)] private float poolDuration = 4f;
        [SerializeField, Min(1)] private int poolDamage = 8;
        [SerializeField, Min(0.1f)] private float poolTickInterval = 0.6f;

        [Tooltip("Sprite cầu lửa nhỏ.")]
        [SerializeField] private Sprite smallBallSprite;
        [Tooltip("Sprite hố dung nham.")]
        [SerializeField] private Sprite poolSprite;

        private Vector2 destination;
        private bool launched;

        public void Launch(Vector2 target, Sprite smallBall, Sprite pool)
        {
            destination = target;
            smallBallSprite = smallBall;
            poolSprite = pool;
            launched = true;
        }

        private void Update()
        {
            if (!launched) return;

            Vector2 position = transform.position;
            Vector2 toTarget = destination - position;

            // Trúng Player giữa đường thì nổ ngay tại đó — cầu lớn gây sát thương
            // lần đầu, cầu nhỏ toả ra gây sát thương tiếp nếu trúng.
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

        // Nổ: gây sát thương tại điểm nổ, bắn 6 cầu nhỏ, để lại hố gần Player.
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

            // Ẩn quả to, các mảnh con tự lo phần còn lại.
            var renderer = GetComponent<SpriteRenderer>();
            if (renderer != null) renderer.enabled = false;

            yield return new WaitForSeconds(0.4f);
            Destroy(gameObject);
        }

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

        // Hố đặt ngay dưới chân Player để chắc chắn gây sát thương, thay vì đặt
        // tại điểm cầu rơi (Player đã chạy đi mất).
        private void SpawnPool(PlayerHealth player)
        {
            Vector3 position = transform.position;
            if (player != null) position = player.transform.position;

            var go = new GameObject("LavaPool");

            go.transform.SetParent(transform.parent, true);
            go.transform.position = position;

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = poolSprite;
            sr.sortingOrder = 5;   // dưới quái, trên nền

            var pool = go.AddComponent<LavaPool>();
            pool.Setup(poolDuration, poolDamage, poolTickInterval);
        }

        private static PlayerHealth FindPlayer()
        {
            PlayerHealth found = FindFirstObjectByType<PlayerHealth>();
            GameObject playerObject = found != null ? found.gameObject : null;
            return playerObject != null ? playerObject.GetComponent<PlayerHealth>() : null;
        }
    }
}
