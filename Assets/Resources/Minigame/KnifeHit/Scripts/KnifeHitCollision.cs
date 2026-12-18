using UnityEngine;

namespace MiniGames.KnifeHit
{
    // Thư viện toán học và hình học va chạm 2D cho minigame Knife Hit (không dùng Physics2D).
    // Cung cấp các hàm sweep kiểm tra dao bay trúng bia tròn hoặc va chạm dao đã cắm trên bia.
    public static class KnifeHitCollision
    {
        // ======================== Kiểu dữ liệu hình học & Kết quả va chạm ========================

        // Mô tả hình dạng dao gồm 3 đoạn (chuôi, chắn bảo vệ, lưỡi dao) quy đổi từ Sprite.
        public struct BladeShape
        {
            public BladeSegment HandleAndPommel;
            public BladeSegment Guard;
            public BladeSegment Blade;

            public Vector2 BaseOffset => HandleAndPommel.Base;
            public Vector2 TipOffset => Blade.Tip;
            public float HalfWidth => Mathf.Max(HandleAndPommel.Radius,
                Mathf.Max(Guard.Radius, Blade.Radius));
            public int PartCount => 3;

            // Lấy đoạn thành phần theo chỉ số: 0 = chuôi, 1 = chắn bảo vệ, 2 = lưỡi dao.
            public BladeSegment GetPart(int index)
            {
                switch (index)
                {
                    case 0: return HandleAndPommel;
                    case 1: return Guard;
                    case 2: return Blade;
                    default: throw new System.ArgumentOutOfRangeException(nameof(index));
                }
            }

            // Quy đổi trực tiếp từ Sprite sang BladeShape; trả về default nếu Sprite không hợp lệ.
            public static BladeShape FromSprite(Sprite sprite)
            {
                return TryFromSprite(sprite, out BladeShape shape, out _) ? shape : default;
            }

            // Kiểm tra tính hợp lệ của Sprite (rect, pivot, PPU, bounds) trước khi tạo BladeShape.
            public static bool TryFromSprite(Sprite sprite, out BladeShape shape, out string failure)
            {
                shape = default;
                failure = null;
                if (sprite == null)
                {
                    failure = "Sprite is missing.";
                    return false;
                }

                Rect rect = sprite.rect;
                Vector2 pivotPixels = sprite.pivot;
                float pixelsPerUnit = sprite.pixelsPerUnit;
                if (!IsFinite(rect.x) || !IsFinite(rect.y) || !IsFinite(rect.width) ||
                    !IsFinite(rect.height) || rect.width <= 0f || rect.height <= 0f ||
                    !IsFinite(pivotPixels) || !IsFinite(pixelsPerUnit) || pixelsPerUnit <= 0f)
                {
                    failure = "Sprite rect, pivot or PPU is invalid/non-finite.";
                    return false;
                }

                Vector2 expectedMin = -pivotPixels / pixelsPerUnit;
                Vector2 expectedMax = (rect.size - pivotPixels) / pixelsPerUnit;
                Bounds actualBounds = sprite.bounds;
                if (!IsFinite(actualBounds.min) || !IsFinite(actualBounds.max) ||
                    Vector2.Distance(actualBounds.min, expectedMin) > 0.0001f ||
                    Vector2.Distance(actualBounds.max, expectedMax) > 0.0001f)
                {
                    failure = "Sprite.bounds does not match rect/pivot/PPU local-space conversion.";
                    return false;
                }

                return TryFromSpriteMetrics(rect, pivotPixels, pixelsPerUnit, out shape, out failure);
            }

            // Tạo BladeShape từ thông số pixel của Sprite theo tỉ lệ chuẩn của hình dao.
            public static bool TryFromSpriteMetrics(Rect rect, Vector2 pivotPixels, float pixelsPerUnit,
                out BladeShape shape, out string failure)
            {
                shape = default;
                failure = null;
                if (!IsFinite(rect.x) || !IsFinite(rect.y) || !IsFinite(rect.width) ||
                    !IsFinite(rect.height) || rect.width <= 0f || rect.height <= 0f ||
                    !IsFinite(pivotPixels) || !IsFinite(pixelsPerUnit) || pixelsPerUnit <= 0f)
                {
                    failure = "Sprite rect, pivot or PPU is invalid/non-finite.";
                    return false;
                }

                Vector2 min = -pivotPixels / pixelsPerUnit;
                Vector2 max = (rect.size - pivotPixels) / pixelsPerUnit;
                float width = rect.width / pixelsPerUnit;
                float height = rect.height / pixelsPerUnit;
                float centerX = min.x + width * 0.5f;
                float bottom = min.y;
                // NOTE: Các hệ số 0.405f, 0.429f, 0.196f... phản ánh đúng tỉ lệ phần chuôi, chắn và lưỡi trên artwork dao.
                float guardY = bottom + height * 0.405f;
                float bladeStartY = bottom + height * 0.429f;

                shape = new BladeShape
                {
                    HandleAndPommel = new BladeSegment(
                        new Vector2(centerX, bottom + height * 0.01f),
                        new Vector2(centerX, bottom + height * 0.376f), width * 0.196f),
                    Guard = new BladeSegment(
                        new Vector2(min.x + width * 0.022f, guardY),
                        new Vector2(min.x + width * 0.956f, guardY), height * 0.029f),
                    Blade = new BladeSegment(new Vector2(centerX, bladeStartY),
                        new Vector2(centerX, max.y), width * 0.152f)
                };
                if (!IsFinite(shape.TipOffset) || !IsFinite(shape.BaseOffset) || !IsFinite(shape.HalfWidth))
                {
                    shape = default;
                    failure = "Sprite blade geometry contains NaN or Infinity.";
                    return false;
                }
                return true;
            }
        }

        // Phân loại đối tượng bị dao bay va chạm đầu tiên.
        public enum HitKind
        {
            Target,
            EmbeddedKnife
        }

        // Một đoạn thẳng có bán kính (capsule 2D) đại diện cho từng phần của dao.
        public struct BladeSegment
        {
            public Vector2 Base;
            public Vector2 Tip;
            public float Radius;

            public BladeSegment(Vector2 basePoint, Vector2 tipPoint, float radius)
            {
                Base = basePoint;
                Tip = tipPoint;
                Radius = Mathf.Max(0f, radius);
            }

            // Nội suy tuyến tính giữa hai đoạn dao theo tỉ lệ amount trong [0, 1].
            public BladeSegment Lerp(BladeSegment other, float amount) => new BladeSegment(
                Vector2.Lerp(Base, other.Base, amount),
                Vector2.Lerp(Tip, other.Tip, amount),
                Mathf.Lerp(Radius, other.Radius, amount));
        }

        // Thông tin va chạm theo thời gian chuẩn hóa Time trong [0, 1] của một bước sweep.
        public struct SweepHit
        {
            public HitKind Kind;
            public float Time;
            public Vector2 Point;
            public Vector2 Normal;
            public int EmbeddedKnifeIndex;
        }

        // ======================== Kiểm tra va chạm Sweep (Dao - Bia & Dao - Dao) ========================

        // Kiểm tra đoạn chuyển động [start, end] của mũi dao có cắt đường tròn tâm (0,0) bán kính radius hay không.
        // Giải phương trình bậc hai theo tham số t trong [0, 1] để tìm thời điểm chạm đầu tiên.
        public static bool TrySegmentCircle(Vector2 start, Vector2 end, float radius,
            out float time, out Vector2 point, out Vector2 normal)
        {
            radius = Mathf.Max(0f, radius);
            Vector2 direction = end - start;
            float c = Vector2.Dot(start, start) - radius * radius;
            // NOTE: Nếu c <= 0, điểm xuất phát đã nằm bên trong hoặc trên biên vòng tròn nên coi như chạm ngay tại t = 0.
            if (c <= 0f)
            {
                time = 0f;
                point = start;
                normal = start.sqrMagnitude > 0.000001f ? start.normalized : Vector2.up;
                return true;
            }

            float a = Vector2.Dot(direction, direction);
            if (a <= 0.000001f)
            {
                time = 0f;
                point = default;
                normal = default;
                return false;
            }

            float b = 2f * Vector2.Dot(start, direction);
            float discriminant = b * b - 4f * a * c;
            if (discriminant < 0f)
            {
                time = 0f;
                point = default;
                normal = default;
                return false;
            }

            float first = (-b - Mathf.Sqrt(discriminant)) / (2f * a);
            if (first < 0f || first > 1f)
            {
                time = 0f;
                point = default;
                normal = default;
                return false;
            }

            time = first;
            point = start + direction * first;
            normal = point.sqrMagnitude > 0.000001f ? point.normalized : Vector2.up;
            return true;
        }

        // ======================== Tính vị trí gắn dao & Tiện ích toán học ========================

        // Tính vị trí gốc local của dao khi cắm vào bia sao cho mũi dao ngập sâu đúng embedDepth theo pháp tuyến.
        public static Vector2 CalculateAttachmentOrigin(Vector2 contactPoint, Vector2 contactNormal,
            float embedDepth, Vector2 tipLocalOffset, Vector2 attachedScale, Quaternion localRotation)
        {
            Vector2 normal = contactNormal.sqrMagnitude > 0.000001f ? contactNormal.normalized : Vector2.up;
            Vector2 embeddedTip = contactPoint - normal * Mathf.Max(0f, embedDepth);
            Vector2 scaledTipOffset = Vector2.Scale(tipLocalOffset, attachedScale);
            Vector2 rotatedTipOffset = localRotation * scaledTipOffset;
            return embeddedTip - rotatedTipOffset;
        }

        // Kiểm tra giá trị số thực hữu hạn (không phải NaN hoặc Infinity).
        public static bool IsFinite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
        public static bool IsFinite(Vector2 value) => IsFinite(value.x) && IsFinite(value.y);
        public static bool IsFinite(Vector3 value) => IsFinite(value.x) && IsFinite(value.y) && IsFinite(value.z);

        // Kiểm tra va chạm sweep giữa đoạn dao đang di chuyển [previous, current] và đoạn dao tĩnh đã cắm.
        public static bool TrySweptBladeAgainstStaticBlade(BladeSegment previous, BladeSegment current,
            BladeSegment obstacle, float padding, out float time, out Vector2 contactPoint)
        {
            float endpointTravel = Mathf.Max(Vector2.Distance(previous.Base, current.Base),
                Vector2.Distance(previous.Tip, current.Tip));
            float collisionRadius = previous.Radius + obstacle.Radius + Mathf.Max(0f, padding);
            float boundedRadius = collisionRadius + endpointTravel * 0.5f;
            BladeSegment midpoint = previous.Lerp(current, 0.5f);
            float midpointDistance = SegmentDistanceSquared(midpoint.Base, midpoint.Tip,
                obstacle.Base, obstacle.Tip, out Vector2 movingPoint, out Vector2 obstaclePoint);

            float firstDistance = SegmentDistanceSquared(previous.Base, previous.Tip,
                obstacle.Base, obstacle.Tip, out _, out _);
            float lastDistance = SegmentDistanceSquared(current.Base, current.Tip,
                obstacle.Base, obstacle.Tip, out _, out _);
            // NOTE: Loại nhanh trường hợp chắc chắn không chạm dựa trên khoảng cách ở trung điểm cộng nửa quãng đường đi.
            if (midpointDistance > boundedRadius * boundedRadius &&
                firstDistance > collisionRadius * collisionRadius &&
                lastDistance > collisionRadius * collisionRadius)
            {
                time = 0f;
                contactPoint = default;
                return false;
            }

            if (firstDistance <= collisionRadius * collisionRadius)
                time = 0f;
            else if (midpointDistance <= collisionRadius * collisionRadius)
                time = RefineFirstContact(previous, midpoint, obstacle, collisionRadius, 0f, 0.5f);
            else if (lastDistance <= collisionRadius * collisionRadius)
                time = RefineFirstContact(midpoint, current, obstacle, collisionRadius, 0.5f, 1f);
            else
                time = 0.5f;

            BladeSegment atContact = previous.Lerp(current, time);
            SegmentDistanceSquared(atContact.Base, atContact.Tip, obstacle.Base, obstacle.Tip,
                out movingPoint, out obstaclePoint);
            contactPoint = (movingPoint + obstaclePoint) * 0.5f;
            return true;
        }

        // Tính bình phương khoảng cách ngắn nhất giữa hai đoạn thẳng [a0, a1] và [b0, b1], đồng thời trả về cặp điểm gần nhất.
        public static float SegmentDistanceSquared(Vector2 a0, Vector2 a1, Vector2 b0, Vector2 b1,
            out Vector2 closestA, out Vector2 closestB)
        {
            if (TryIntersection(a0, a1, b0, b1, out Vector2 intersection))
            {
                closestA = intersection;
                closestB = intersection;
                return 0f;
            }

            float best = float.PositiveInfinity;
            closestA = a0;
            closestB = b0;
            UpdateClosest(PointSegmentDistanceSquared(a0, b0, b1, out Vector2 onB), a0, onB,
                ref best, ref closestA, ref closestB);
            UpdateClosest(PointSegmentDistanceSquared(a1, b0, b1, out onB), a1, onB,
                ref best, ref closestA, ref closestB);
            UpdateClosest(PointSegmentDistanceSquared(b0, a0, a1, out Vector2 onA), onA, b0,
                ref best, ref closestA, ref closestB);
            UpdateClosest(PointSegmentDistanceSquared(b1, a0, a1, out onA), onA, b1,
                ref best, ref closestA, ref closestB);
            return best;
        }

        // Tìm thời điểm tiếp xúc đầu tiên chính xác hơn bằng tìm kiếm nhị phân 10 bước trong khoảng [startTime, endTime].
        private static float RefineFirstContact(BladeSegment start, BladeSegment end,
            BladeSegment obstacle, float radius, float startTime, float endTime)
        {
            float low = 0f;
            float high = 1f;
            for (int i = 0; i < 10; i++)
            {
                float middle = (low + high) * 0.5f;
                BladeSegment candidate = start.Lerp(end, middle);
                float distance = SegmentDistanceSquared(candidate.Base, candidate.Tip,
                    obstacle.Base, obstacle.Tip, out _, out _);
                if (distance <= radius * radius) high = middle;
                else low = middle;
            }
            return Mathf.Lerp(startTime, endTime, high);
        }

        // Tính bình phương khoảng cách từ một điểm tới đoạn thẳng [start, end].
        private static float PointSegmentDistanceSquared(Vector2 point, Vector2 start, Vector2 end,
            out Vector2 closest)
        {
            Vector2 delta = end - start;
            float length = delta.sqrMagnitude;
            float t = length > 0.000001f ? Mathf.Clamp01(Vector2.Dot(point - start, delta) / length) : 0f;
            closest = start + delta * t;
            return (point - closest).sqrMagnitude;
        }

        // Kiểm tra hai đoạn thẳng [a0, a1] và [b0, b1] có cắt nhau không bằng tích có hướng 2D.
        private static bool TryIntersection(Vector2 a0, Vector2 a1, Vector2 b0, Vector2 b1,
            out Vector2 intersection)
        {
            Vector2 r = a1 - a0;
            Vector2 s = b1 - b0;
            float denominator = Cross(r, s);
            float numeratorT = Cross(b0 - a0, s);
            float numeratorU = Cross(b0 - a0, r);
            if (Mathf.Abs(denominator) <= 0.000001f)
            {
                intersection = default;
                return false;
            }

            float t = numeratorT / denominator;
            float u = numeratorU / denominator;
            if (t < 0f || t > 1f || u < 0f || u > 1f)
            {
                intersection = default;
                return false;
            }

            intersection = a0 + r * t;
            return true;
        }

        private static void UpdateClosest(float distance, Vector2 pointA, Vector2 pointB,
            ref float best, ref Vector2 closestA, ref Vector2 closestB)
        {
            if (distance >= best) return;
            best = distance;
            closestA = pointA;
            closestB = pointB;
        }

        private static float Cross(Vector2 a, Vector2 b) => a.x * b.y - a.y * b.x;
    }
}
