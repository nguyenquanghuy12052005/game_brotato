using System.Collections;
using UnityEngine;

namespace BalancingTestEnemies
{
    // Hiệu ứng VFX dùng một lần: hiện sprite, phóng to theo đường cong ease-out rồi mờ dần và tự huỷ.
    // Gắn động lên GameObject VFX khi kích hoạt chiêu (tia lửa Golem, vòng tuyết Yeti, hồi máu...).
    public class BurstVfx : MonoBehaviour
    {
        private SpriteRenderer view;
        private float duration;
        private float elapsed;
        private Vector3 startScale;
        private Vector3 endScale;
        private float startAlpha;

        // Khởi tạo sprite, thời gian tồn tại, tỉ lệ phóng to cuối (growTo) và độ mờ ban đầu (fadeFrom).
        public void Setup(Sprite sprite, float duration, float growTo = 1.25f,
                          float fadeFrom = 1f, int sortingOrder = 100)
        {
            view = GetComponent<SpriteRenderer>();
            if (view == null) view = gameObject.AddComponent<SpriteRenderer>();

            view.sprite = sprite;
            view.sortingOrder = sortingOrder;
            view.color = new Color(1f, 1f, 1f, fadeFrom);

            // NOTE: Kẹp duration tối thiểu 0.05s để tránh chia cho 0 khi tính t trong Update.
            this.duration = Mathf.Max(0.05f, duration);
            startAlpha = fadeFrom;
            startScale = transform.localScale;
            endScale = startScale * Mathf.Max(0.01f, growTo);
        }

        // Cập nhật kích thước phóng to và độ mờ alpha theo tiến trình thời gian sống.
        private void Update()
        {
            if (view == null) return;

            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);

            // Nở ra nhanh lúc đầu, chậm dần về cuối.
            float ease = 1f - (1f - t) * (1f - t);
            transform.localScale = Vector3.Lerp(startScale, endScale, ease);

            // Mờ dần theo thời gian.
            view.color = new Color(1f, 1f, 1f, Mathf.Lerp(startAlpha, 0f, t));

            if (t >= 1f) Destroy(gameObject);
        }
    }
}
