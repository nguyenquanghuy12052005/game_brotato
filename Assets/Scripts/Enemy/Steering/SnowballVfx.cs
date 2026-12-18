using UnityEngine;

namespace BalancingTestEnemies
{
    /// <summary>Một quả cầu đặc, xoay riêng phần hình; đuôi tuyết nằm sau đường bay.</summary>
    // Gắn động lên GameObject cầu tuyết (YetiSnowball) khi Yeti ném chiêu 1.
    public class SnowballVfx : MonoBehaviour
    {
        private Material trailMaterial;

        // Tạo object con hiển thị sprite (xoay lăn riêng) và gắn TrailRenderer làm vệt tuyết phía sau.
        public Transform Setup(Sprite sprite, float size, int sortingOrder = 120)
        {
            if (sprite == null) return null;

            // Không xoay root: root giữ đường bay và vệt đuôi, chỉ hình cầu lăn.
            var body = new GameObject("SnowballBody");
            body.transform.SetParent(transform, false);
            var view = body.AddComponent<SpriteRenderer>();
            view.sprite = sprite;
            view.sortingOrder = sortingOrder;
            // NOTE: Quy đổi localScale theo bounds.size.x để mọi sprite đều có đường kính đúng bằng size.
            body.transform.localScale = Vector3.one *
                (size / Mathf.Max(0.01f, sprite.bounds.size.x));

            var trail = gameObject.AddComponent<TrailRenderer>();
            trail.time = 0.16f;
            trail.minVertexDistance = 0.08f;
            trail.widthMultiplier = size * 0.42f;
            trail.widthCurve = AnimationCurve.Linear(0f, 1f, 1f, 0f);
            trail.startColor = new Color(0.82f, 0.94f, 1f, 0.38f);
            trail.endColor = new Color(0.82f, 0.94f, 1f, 0f);
            trail.numCapVertices = 4;
            trail.numCornerVertices = 3;
            trail.sortingOrder = sortingOrder - 1;
            Shader shader = Shader.Find("Sprites/Default");
            if (shader != null)
            {
                // NOTE: Tạo instance Material riêng thay vì dùng chung để tránh rò rỉ hoặc ghi đè màu vệt khác.
                trailMaterial = new Material(shader);
                trail.sharedMaterial = trailMaterial;
            }
            return body.transform;
        }

        // Giải phóng Material tạo bằng code khi hủy object để tránh memory leak.
        private void OnDestroy()
        {
            if (trailMaterial == null) return;
            // NOTE: Phân biệt Destroy vs DestroyImmediate phòng trường hợp dọn dẹp ngoài Play Mode.
            if (Application.isPlaying) Destroy(trailMaterial);
            else DestroyImmediate(trailMaterial);
        }
    }
}
