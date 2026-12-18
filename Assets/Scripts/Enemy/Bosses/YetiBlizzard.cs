using System.Collections.Generic;
using UnityEngine;

namespace BalancingTestEnemies
{
    /// <summary>
    /// Bão tuyết toàn map, vẽ hoàn toàn bằng code — không asset, không Animator.
    ///
    /// Ba lớp tạo cảm giác bão thật:
    ///   1. Sương trắng mờ phủ kín map (một sprite gradient, alpha thấp).
    ///   2. Hạt tuyết lớn ở gần: to, nhanh, đậm, có vệt kéo.
    ///   3. Hạt tuyết nhỏ ở xa: li ti, chậm, mờ.
    /// Gió thổi chéo nên mọi hạt đều trôi ngang, tạo vệt nghiêng như mưa tuyết.
    /// </summary>
    // Gắn động lên GameObject hiệu ứng bão tuyết khi Yeti dùng chiêu 3.
    public class YetiBlizzard : MonoBehaviour
    {
        // ======================== Cấu hình Inspector ========================
        [Header("Mật độ hạt tuyết")]
        [Tooltip("Số lượng bông tuyết lớp gần (to, rơi nhanh, đậm).")]
        [SerializeField, Min(0)] private int largeFlakes = 90;
        [Tooltip("Số lượng bông tuyết lớp giữa (cỡ vừa).")]
        [SerializeField, Min(0)] private int smallFlakes = 320;
        [Tooltip("Số lượng bông tuyết lớp xa (li ti, rơi chậm, mờ).")]
        [SerializeField, Min(0)] private int tinyFlakes = 420;

        [Header("Chuyển động & Độ mờ")]
        [Tooltip("Tốc độ rơi thẳng đứng cơ bản của hạt tuyết (unit/giây).")]
        [SerializeField, Min(0.5f)] private float fallSpeed = 11f;
        [Tooltip("Tốc độ gió thổi ngang sang trái làm hạt bay chéo (unit/giây).")]
        [SerializeField, Min(0f)] private float windSpeed = 7f;
        [Tooltip("Độ mờ tối đa của lớp sương trắng phủ toàn map (0-1).")]
        [SerializeField, Range(0f, 1f)] private float fogOpacity = 0.28f;
        [Tooltip("Hệ số độ mờ chung áp dụng cho các hạt tuyết (0-1).")]
        [SerializeField, Range(0f, 1f)] private float flakeOpacity = 0.9f;

        // ======================== Dữ liệu & Trạng thái Runtime ========================
        // NOTE: Cache sprite tĩnh dùng chung giữa các lần bão để không tạo lại Texture2D gây tốn RAM.
        private static Sprite fogSprite;
        private static Sprite dotSprite;

        private struct Flake
        {
            public Transform Body;
            public SpriteRenderer View;
            public Vector2 Speed;
            public float SwayPhase;
            public float SwayAmount;
            public float Opacity;
        }

        private readonly List<Flake> flakes = new List<Flake>();
        private float minX, maxX, minY, maxY;
        private SpriteRenderer fog;
        private float startedAt, visualDuration;

        // ======================== Khởi tạo & Vòng đời ========================
        // Thiết lập vùng phủ theo kích thước map, sinh lớp sương cùng 3 lớp hạt rồi hẹn tự hủy sau duration.
        public void Setup(float duration, float centerX, float halfWidth, float halfHeight)
        {
            startedAt = Time.time;
            visualDuration = Mathf.Max(0.01f, duration);
            minX = centerX - halfWidth;
            maxX = centerX + halfWidth;
            minY = -halfHeight;
            maxY = halfHeight;

            CreateFog(centerX, halfWidth * 2f, halfHeight * 2f);
            SpawnFlakes(largeFlakes, 0);
            SpawnFlakes(smallFlakes, 1);
            SpawnFlakes(tinyFlakes, 2);

            Destroy(gameObject, visualDuration);
        }

        // Lớp sương: 1 sprite gradient trắng, alpha thấp, phủ kín map.
        private void CreateFog(float centerX, float width, float height)
        {
            var go = new GameObject("Fog");
            go.transform.SetParent(transform, false);
            go.transform.position = new Vector3(centerX, 0f, 0f);

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = GetFogSprite();
            sr.color = new Color(0.82f, 0.90f, 1f, 0f);
            sr.sortingOrder = 250;                                 // dưới hạt tuyết

            // Sprite 32px tạo với PPU 32 -> rộng đúng 1 unit. Scale = kích thước map.
            go.transform.localScale = new Vector3(width, height, 1f);
            fog = sr;
        }

        /// <summary>Spawn một lớp hạt. tier: 0 = lớn, 1 = vừa, 2 = li ti.</summary>
        private void SpawnFlakes(int count, int tier)
        {
            Sprite sprite = GetDotSprite();

            // Mỗi lớp khác cỡ và độ đậm để có chiều sâu.
            float minSize, maxSize, minAlpha, maxAlpha;
            int order;
            switch (tier)
            {
                case 0:  // gần: to, đậm
                    minSize = 0.10f; maxSize = 0.20f;
                    minAlpha = 0.80f; maxAlpha = 1f;
                    order = 320;
                    break;
                case 1:  // giữa
                    minSize = 0.05f; maxSize = 0.10f;
                    minAlpha = 0.45f; maxAlpha = 0.75f;
                    order = 310;
                    break;
                default: // xa: li ti, mờ
                    minSize = 0.025f; maxSize = 0.05f;
                    minAlpha = 0.20f; maxAlpha = 0.45f;
                    order = 300;
                    break;
            }

            for (int i = 0; i < count; i++)
            {
                var go = new GameObject("Flake");
                go.transform.SetParent(transform, false);

                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = sprite;
                sr.sortingOrder = order;

                float size = Random.Range(minSize, maxSize);

                // Kéo dài theo chiều rơi cho thành vệt, không phải chấm tròn.
                go.transform.localScale = new Vector3(size, size * Random.Range(1.5f, 3f), 1f);

                float opacity = flakeOpacity * Random.Range(minAlpha, maxAlpha);
                sr.color = new Color(1f, 1f, 1f, 0f);

                go.transform.position = new Vector3(
                    Random.Range(minX, maxX), Random.Range(minY, maxY), 0f);

                // Nghiêng vệt theo hướng gió cho khớp chuyển động.
                // NOTE: Cộng thêm 90 độ vì sprite vệt tuyết được kéo dài theo trục Y.
                float tilt = Mathf.Atan2(-fallSpeed, -windSpeed) * Mathf.Rad2Deg;
                go.transform.rotation = Quaternion.Euler(0f, 0f, tilt + 90f);

                // Lớp xa rơi chậm hơn -> cảm giác ở xa.
                float speedScale = tier == 0 ? Random.Range(0.95f, 1.3f)
                                 : tier == 1 ? Random.Range(0.6f, 0.9f)
                                             : Random.Range(0.35f, 0.6f);

                flakes.Add(new Flake
                {
                    Body = go.transform,
                    View = sr,
                    Speed = new Vector2(
                        -windSpeed * Random.Range(0.7f, 1.3f),
                        -fallSpeed * speedScale),
                    SwayPhase = Random.Range(0f, 6.28f),
                    SwayAmount = Random.Range(0.3f, 1.2f),
                    Opacity = opacity
                });
            }
        }

        // Cập nhật độ mờ fade-in/fade-out, gió giật theo sin và vị trí quấn biên của từng hạt tuyết.
        private void Update()
        {
            float dt = Time.deltaTime;
            float t = Time.time;
            float age = t - startedAt;
            float fadeTime = Mathf.Min(0.3f, visualDuration * 0.5f);
            // NOTE: Dùng min(age, visualDuration - age) để tạo độ mờ mượt cả lúc bão nổi lên lẫn lúc tan đi.
            float fade = Mathf.SmoothStep(0f, 1f,
                Mathf.Min(age, visualDuration - age) / fadeTime);
            float gust = 1f + 0.22f * Mathf.Sin(age * 2.4f);
            if (fog != null) fog.color = new Color(0.82f, 0.90f, 1f, fogOpacity * fade);

            for (int i = 0; i < flakes.Count; i++)
            {
                if (flakes[i].Body == null) continue;

                Vector3 p = flakes[i].Body.position;

                // Trôi chéo + lắc nhẹ ngang cho tự nhiên.
                float sway = Mathf.Sin(t * 2f + flakes[i].SwayPhase) * flakes[i].SwayAmount;
                p.x += (flakes[i].Speed.x * gust + sway) * dt;
                p.y += flakes[i].Speed.y * dt;

                // Quấn qua biên đối diện ngay, không để hạt nằm ngoài map gây khoảng trống.
                // NOTE: Dùng Mathf.Repeat để giữ mật độ tuyết đồng đều suốt thời gian hiệu ứng.
                p.x = minX + Mathf.Repeat(p.x - minX, maxX - minX);
                p.y = minY + Mathf.Repeat(p.y - minY, maxY - minY);

                flakes[i].Body.position = p;
                flakes[i].View.color = new Color(1f, 1f, 1f, flakes[i].Opacity * fade);
            }
        }

        // ======================== Texture sinh bằng code ========================
        // ---- Texture sinh bằng code ----

        // Chấm tròn mềm: tâm đậm, rìa trong suốt.
        private static Sprite GetDotSprite()
        {
            if (dotSprite != null) return dotSprite;

            const int s = 8;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;

            var px = new Color32[s * s];
            float half = (s - 1) * 0.5f;
            for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(half, half)) / half;
                float a = Mathf.Clamp01(1f - d * d);       // mềm dần ra rìa
                px[y * s + x] = new Color32(255, 255, 255, (byte)(255 * a));
            }

            tex.SetPixels32(px);
            tex.Apply();
            dotSprite = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), s);
            return dotSprite;
        }

        // Sương: gradient nhẹ, không đều, tránh cảm giác tấm phim phẳng.
        private static Sprite GetFogSprite()
        {
            if (fogSprite != null) return fogSprite;

            const int s = 32;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;

            var px = new Color32[s * s];
            for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                float nx = x / (float)(s - 1);
                float ny = y / (float)(s - 1);

                // Nhiễu mịn bằng sin nhiều tần số -> mảng sương loang lổ.
                float n =
                    Mathf.Sin(nx * 6.3f + ny * 2.1f) * 0.5f +
                    Mathf.Sin(ny * 9.7f - nx * 3.4f) * 0.35f +
                    Mathf.Sin((nx + ny) * 17.3f) * 0.15f;
                n = (n + 1f) * 0.5f;

                byte a = (byte)(255 * Mathf.Clamp01(0.45f + n * 0.55f));
                px[y * s + x] = new Color32(255, 255, 255, a);
            }

            tex.SetPixels32(px);
            tex.Apply();
            fogSprite = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), s);
            return fogSprite;
        }
    }
}
