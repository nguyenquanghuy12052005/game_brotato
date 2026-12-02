using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Di chuyển có né vật cản (núi đá của tilemap).
///
/// Quái dùng Rigidbody2D.MovePosition nên Unity không tự chặn khi đụng tường.
/// Hàm dưới đây thử đi thẳng trước; nếu bị chặn thì thử lệch dần sang hai bên
/// cho tới khi tìm được hướng trống — nhờ vậy quái đi vòng qua chòm núi.
///
/// Phía né được ghi nhớ vài frame để quái không rung trái-phải liên tục.
/// </summary>
public static class EnemySteering
{
    // Góc lệch thử (độ), 0 = đi thẳng.
    private static readonly float[] Offsets = { 0f, 25f, 50f, 75f, 90f, 115f, 140f, 165f };

    private const float MemorySeconds = 0.8f;

    private class Memory
    {
        public float Side;      // -1 trái, +1 phải, 0 chưa có
        public float Expires;   // Time.time hết hạn
    }

    private static readonly Dictionary<int, Memory> memories = new Dictionary<int, Memory>();

    /// <summary>
    /// Dời rigidbody theo vector step, né vật cản. Trả về true nếu có di chuyển.
    /// radius = nửa bề rộng thân quái (dùng để dò trước).
    /// </summary>
    public static bool MoveAvoiding(Rigidbody2D body, Vector2 step, float radius, int instanceId)
    {
        if (body == null || step.sqrMagnitude <= 0.0001f) return false;

        Vector2 from = body.position;

        Memory memory;
        memories.TryGetValue(instanceId, out memory);
        float side = memory != null && Time.time < memory.Expires ? memory.Side : 0f;

        // Thử thứ tự: nếu đã có phía ưu tiên thì thử phía đó trước.
        for (int i = 0; i < Offsets.Length; i++)
        {
            float offset = Offsets[i];
            if (offset == 0f)
            {
                if (!Blocked(from, step, radius, body))
                {
                    body.MovePosition(from + step);
                    if (memory != null) memory.Side = 0f;
                    return true;
                }
                continue;
            }

            // Thử phía ưu tiên trước, rồi phía kia.
            float first = side != 0f ? side : 1f;
            for (int s = 0; s < 2; s++)
            {
                float signed = offset * (s == 0 ? first : -first);
                Vector2 direction = Rotate(step, signed);

                if (Blocked(from, direction, radius, body)) continue;

                memories[instanceId] = new Memory
                {
                    Side = Mathf.Sign(signed),
                    Expires = Time.time + MemorySeconds
                };
                body.MovePosition(from + direction);
                return true;
            }

            if (side == 0f) break;   // chưa có ưu tiên thì đã thử cả 2 phía
        }

        return false;
    }

    private static Vector2 Rotate(Vector2 v, float degrees)
    {
        float rad = degrees * Mathf.Deg2Rad;
        float c = Mathf.Cos(rad), s = Mathf.Sin(rad);
        return new Vector2(v.x * c - v.y * s, v.x * s + v.y * c);
    }

    // Đường đi có bị núi đá chặn không?
    private static bool Blocked(Vector2 from, Vector2 step, float radius, Rigidbody2D self)
    {
        float distance = step.magnitude;
        if (distance < 0.0001f) return false;

        RaycastHit2D[] hits = Physics2D.CircleCastAll(from, radius, step / distance, distance);
        foreach (RaycastHit2D hit in hits)
        {
            if (hit.collider == null) continue;
            if (hit.rigidbody == self) continue;        // bỏ qua chính mình
            if (hit.collider.isTrigger) continue;       // bỏ qua quái, đạn, Player
            return true;                                // còn lại = núi đá
        }
        return false;
    }
}
