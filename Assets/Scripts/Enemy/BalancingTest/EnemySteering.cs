using System.Collections.Generic;
using UnityEngine;

namespace BalancingTestEnemies
{
    // Hệ thống điều hướng 2D cho quái (static helper): di chuyển có né núi đá bằng cách vòng qua mép.
    // Thứ tự xử lý mỗi bước: (1) thoát nếu lọt trong đá -> (2) đi thẳng -> (3) vòng góc đá -> (4) trượt dọc mặt đá.
    public static class EnemySteering
    {
        // ======================== Hằng số cấu hình ========================
        private const int ProbeCount = 5;
        private const float ProbePadding = 0.35f;

        // ======================== API di chuyển chính ========================

        // Dời Rigidbody2D theo vector step có né núi đá và kẹp trong biên map; trả về true nếu có dịch chuyển.
        public static bool MoveAvoiding(Rigidbody2D body, Vector2 step, float radius, int instanceId)
        {
            if (body == null || step.sqrMagnitude <= 0.0001f) return false;

            Vector2 from = body.position;
            float distance = step.magnitude;
            Vector2 direction = step / distance;

            // NOTE: Lọt trong đá thì đẩy ra nhưng vẫn tiếp tục tìm đường trong frame này;
            // nếu return sớm sẽ không bao giờ vòng qua góc được.
            Vector2 escape = PushOut(from, radius, body);
            if (escape != Vector2.zero)
            {
                from += escape;
            }

            // 2. Đi thẳng được thì đi thẳng.
            if (!Blocked(from, direction, distance, radius, body))
            {
                body.MovePosition(BalancingMapBoundary.ClampIfBound(body, from + step));
                return true;
            }

            // 3. Vòng qua góc đá.
            Vector2 corner = FindWaypoint(from, direction, distance, radius, body);
            if (corner != Vector2.zero)
            {
                Vector2 toCorner = corner - from;
                if (toCorner.sqrMagnitude > 0.000001f)
                {
                    Vector2 move = toCorner.normalized * Mathf.Min(distance, toCorner.magnitude);
                    body.MovePosition(BalancingMapBoundary.ClampIfBound(body, from + move));
                    return true;
                }
            }

            // 4. Trượt dọc mặt đá.
            Vector2 slide = SlideAlongWall(from, direction, distance, radius, body);
            if (slide != Vector2.zero)
            {
                body.MovePosition(BalancingMapBoundary.ClampIfBound(body, from + slide));
                return true;
            }

            return escape != Vector2.zero;
        }

        // ======================== Tìm đường vòng qua góc đá ========================

        // Quét các tia rẻ quạt phía trước để tìm góc khối đá có tổng quãng đường (quái -> góc -> đích) ngắn nhất.
        private static Vector2 FindWaypoint(Vector2 from, Vector2 direction,
                                            float distance, float radius, Rigidbody2D self)
        {
            var rocks = new List<Collider2D>();
            float probe = distance + radius + ProbePadding;

            for (int i = 0; i < ProbeCount; i++)
            {
                float spread = (i - (ProbeCount - 1) * 0.5f) * 20f;
                Vector2 dir = Rotate(direction, spread);

                // NOTE: Dùng OverlapCircle dọc theo tia thay vì CircleCast vì CircleCast bỏ sót
                // collider mà hình tròn đã chồng lên ngay từ điểm xuất phát (khi quái đang áp sát đá).
                GatherRocksAlong(from, dir, probe, radius, self, rocks);
            }

            if (rocks.Count == 0) return Vector2.zero;

            Vector2 goal = from + direction * Mathf.Max(distance, 4f);
            Vector2 best = Vector2.zero;
            float bestCost = float.MaxValue;

            foreach (Collider2D rock in rocks)
            {
                foreach (Vector2 corner in Corners(rock, radius))
                {
                    float cost = Vector2.Distance(from, corner) + Vector2.Distance(corner, goal);
                    if (cost < bestCost)
                    {
                        bestCost = cost;
                        best = corner;
                    }
                }
            }

            return best;
        }

        // Lấy các khối đá nằm dọc một hướng, kể cả khi đang chồng lên chúng.
        private static void GatherRocksAlong(Vector2 from, Vector2 direction, float probe,
                                             float radius, Rigidbody2D self, List<Collider2D> result)
        {
            int steps = Mathf.CeilToInt(probe / Mathf.Max(0.2f, radius));
            for (int s = 1; s <= steps; s++)
            {
                Vector2 point = from + direction * (probe * s / steps);
                Collider2D[] hits = Physics2D.OverlapCircleAll(point, radius + 0.05f);
                foreach (Collider2D c in hits)
                {
                    if (!IsRock(c, self)) continue;
                    if (!result.Contains(c)) result.Add(c);
                }
            }
        }

        // Trả về 4 góc ngoài của collider đá đã nới rộng theo bán kính thân quái.
        private static Vector2[] Corners(Collider2D rock, float radius)
        {
            Bounds b = rock.bounds;
            float pad = radius + 0.15f;
            float minX = b.min.x - pad, maxX = b.max.x + pad;
            float minY = b.min.y - pad, maxY = b.max.y + pad;

            return new[]
            {
                new Vector2(minX, minY), new Vector2(minX, maxY),
                new Vector2(maxX, minY), new Vector2(maxX, maxY)
            };
        }

        // ======================== Trượt & đẩy khỏi vật cản ========================

        // Tính bước di chuyển tiếp tuyến để quái trượt dọc theo mặt đá gần nhất khi bị bí hướng.
        private static Vector2 SlideAlongWall(Vector2 from, Vector2 direction,
                                              float distance, float radius, Rigidbody2D self)
        {
            Collider2D[] hits = Physics2D.OverlapCircleAll(from, radius + 1.5f);

            Vector2 bestNormal = Vector2.zero;
            float bestGap = float.MaxValue;

            foreach (Collider2D c in hits)
            {
                if (!IsRock(c, self)) continue;

                float gap = Vector2.Distance(from, c.ClosestPoint(from));
                if (gap >= bestGap) continue;

                bestGap = gap;
                bestNormal = NormalFrom(c, from);
            }

            if (bestNormal == Vector2.zero) return Vector2.zero;

            Vector2 tangent = direction - Vector2.Dot(direction, bestNormal) * bestNormal;
            if (tangent.sqrMagnitude < 0.000001f)
            {
                tangent = new Vector2(-bestNormal.y, bestNormal.x);
            }

            return tangent.normalized * distance;
        }

        // Tính vector đẩy quái ra ngoài nếu tâm đang bị lún vào bên trong collider đá.
        private static Vector2 PushOut(Vector2 from, float radius, Rigidbody2D self)
        {
            Collider2D[] hits = Physics2D.OverlapCircleAll(from, radius);
            Vector2 push = Vector2.zero;

            foreach (Collider2D c in hits)
            {
                if (!IsRock(c, self)) continue;

                float gap = Vector2.Distance(from, c.ClosestPoint(from));
                if (gap >= radius) continue;

                push += NormalFrom(c, from) * (radius - gap + 0.05f);
            }

            return push.sqrMagnitude < 0.000001f ? Vector2.zero : push * 1.2f;
        }

        // ======================== Helpers nhận diện & hình học ========================

        // Kiểm tra collider có phải núi đá không.
        // NOTE: Không dùng tag/layer vì Player đang Untagged và cùng layer 0 với đá;
        // nhận diện theo loại collider: đá là BoxCollider2D không trigger, còn Player có PlayerHealth/PlayerController.
        private static bool IsRock(Collider2D c, Rigidbody2D self)
        {
            if (c == null) return false;

            // Quái, đạn, mọi thứ trigger đều bỏ.
            if (c.isTrigger) return false;

            // Tự loại chính mình.
            if (self != null && c.attachedRigidbody == self) return false;

            // Player (và thứ gắn trên Player) không phải đá. Tìm component đặc trưng
            // của Player thay vì tag, vì Player đang Untagged.
            if (c.GetComponentInParent<PlayerHealth>() != null) return false;
            if (c.GetComponentInParent<PlayerController>() != null) return false;

            // Núi đá do RobodenMapBuilder sinh: BoxCollider2D rời.
            // TilemapCollider2D / CompositeCollider2D là nền, bỏ qua.
            return c is BoxCollider2D;
        }

        // Tính pháp tuyến hướng từ bề mặt collider ra vị trí hiện tại.
        private static Vector2 NormalFrom(Collider2D c, Vector2 from)
        {
            Vector2 closest = c.ClosestPoint(from);
            Vector2 away = from - closest;
            if (away.sqrMagnitude < 0.000001f)
            {
                away = from - (Vector2)c.bounds.center;
                if (away.sqrMagnitude < 0.000001f) away = Vector2.up;
            }
            return away.normalized;
        }

        // Xoay vector 2D một góc tính bằng độ.
        private static Vector2 Rotate(Vector2 v, float degrees)
        {
            float rad = degrees * Mathf.Deg2Rad;
            float c = Mathf.Cos(rad), s = Mathf.Sin(rad);
            return new Vector2(v.x * c - v.y * s, v.x * s + v.y * c);
        }

        // Kiểm tra đoạn đường phía trước có bị đá chặn không.
        // NOTE: Phải dùng bán kính đúng bằng thân quái; nếu thu nhỏ hơn, quái sẽ lách vào sát đá
        // rồi bị đẩy ra gây kẹt và đứng yên trước núi.
        private static bool Blocked(Vector2 from, Vector2 direction, float distance,
                                    float radius, Rigidbody2D self)
        {
            if (distance < 0.0001f) return false;

            RaycastHit2D[] hits = Physics2D.CircleCastAll(from, radius, direction, distance);
            foreach (RaycastHit2D hit in hits)
            {
                if (IsRock(hit.collider, self)) return true;
            }

            // NOTE: Kiểm tra thêm điểm cuối vì CircleCast không báo collider đang chồng sẵn
            // tại điểm xuất phát, tránh trường hợp quái áp sát đá đi xuyên vào trong.
            Vector2 end = from + direction * distance;
            Collider2D[] endHits = Physics2D.OverlapCircleAll(end, radius);
            foreach (Collider2D c in endHits)
            {
                if (IsRock(c, self)) return true;
            }

            return false;
        }
    }
}
