using UnityEngine;

namespace BalancingTestEnemies
{
    /// <summary>
    /// Hố dung nham còn lại sau khi cầu lửa vỡ. Gây sát thương theo nhịp cho Player
    /// đứng trong vùng, rồi tự biến mất.
    /// </summary>
    public class LavaPool : MonoBehaviour
    {
        private float radius = 1.1f;
        private int damage;
        private float tickInterval;
        private float nextTick;

        public void Setup(float duration, int dmg, float interval)
        {
            damage = dmg;
            tickInterval = Mathf.Max(0.1f, interval);
            nextTick = Time.time;
            Destroy(gameObject, duration);
        }

        private void Update()
        {
            if (Time.time < nextTick) return;

            PlayerHealth found = FindFirstObjectByType<PlayerHealth>();
            GameObject playerObject = found != null ? found.gameObject : null;
            if (playerObject == null) return;

            if (Vector2.Distance(transform.position, playerObject.transform.position) > radius) return;

            PlayerHealth health = playerObject.GetComponent<PlayerHealth>();
            if (health != null) health.TakeCombatDamage(damage, transform.position);

            nextTick = Time.time + tickInterval;
        }
    }
}
