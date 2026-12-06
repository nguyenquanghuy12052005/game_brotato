using UnityEngine;

namespace BalancingTestEnemies
{
    /// <summary>
    /// Vòng tuyết quanh Player. Đứng yên trong vòng suốt thời gian cảnh báo thì bị
    /// đông cứng; chạy ra ngoài kịp thì thoát.
    ///
    /// Đây là chiêu "né được": vòng hiện ra, Player có freezeWarning giây để chạy ra
    /// khỏi bán kính trước khi bị khoá di chuyển.
    /// </summary>
    public class YetiFreezeZone : MonoBehaviour
    {
        private float radius = 2.2f;
        private float warningTime = 1f;
        private float freezeDuration = 2f;
        private Sprite prisonSprite;

        private float startTime;
        private PlayerHealth player;
        private bool resolved;
        private SpriteRenderer view;

        public void Setup(Vector2 center, float zoneRadius, float warning, float freeze,
                          Sprite prison)
        {
            transform.position = center;
            radius = Mathf.Max(0.5f, zoneRadius);
            warningTime = Mathf.Max(0.1f, warning);
            freezeDuration = Mathf.Max(0.1f, freeze);
            prisonSprite = prison;
            startTime = Time.time;

            view = GetComponent<SpriteRenderer>();
            player = FindFirstObjectByType<PlayerHealth>();
        }

        private void Update()
        {
            if (resolved) return;

            // Nhấp nháy cảnh báo để Player biết phải chạy.
            if (view != null)
            {
                float pulse = 0.35f + 0.45f * Mathf.Abs(Mathf.Sin(Time.time * 9f));
                Color c = view.color;
                c.a = pulse;
                view.color = c;
            }

            if (Time.time - startTime < warningTime) return;

            resolved = true;

            // Hết thời gian cảnh báo: ai còn trong vòng thì bị đông cứng.
            if (player != null &&
                Vector2.Distance(player.transform.position, transform.position) <= radius)
            {
                player.FreezeCombatMovement(freezeDuration);
                ShowPrison(player.transform.position);
            }
            else
            {
                // Thoát kịp: hiện vòng vỡ rồi biến mất.
                if (view != null) view.color = new Color(1f, 1f, 1f, 0.2f);
                Destroy(gameObject, 0.2f);
                return;
            }

            Destroy(gameObject);
        }

        // Lồng băng hiện quanh Player trong suốt thời gian bị đông cứng.
        private void ShowPrison(Vector3 at)
        {
            if (prisonSprite == null) return;

            var go = new GameObject("IcePrison");

            go.transform.SetParent(transform.parent, true);
            go.transform.position = at;

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = prisonSprite;
            sr.sortingOrder = 150;   // trên Player
            sr.color = new Color(1f, 1f, 1f, 0.9f);

            // Phủ vừa thân Player.
            float w = Mathf.Max(0.01f, prisonSprite.bounds.size.x);
            float scale = 2.6f / w;
            go.transform.localScale = Vector3.one * scale;

            Destroy(go, freezeDuration);
        }
    }
}
