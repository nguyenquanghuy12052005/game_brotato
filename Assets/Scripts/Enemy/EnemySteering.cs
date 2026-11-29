using UnityEngine;

/// <summary>
/// Di chuyển có né vật cản (núi đá của tilemap).
///
/// Quái di chuyển bằng Rigidbody2D.MovePosition nên Unity không tự chặn khi
/// đụng tường. Hàm dưới đây thử đi thẳng trước; nếu bị chặn thì thử lệch dần
/// sang hai bên cho tới khi tìm được hướng trống — nhờ vậy quái đi vòng qua
/// chòm núi thay vì xuyên qua.
/// </summary>
public static class EnemySteering
{
    // Các góc lệch thử lần lượt (độ). 0 = đi thẳng.
    private static readonly float[] Angles = { 0f, 35f, -35f, 70f, -70f, 100f, -100f };

    /// <summary>
    /// Dời rigidbody theo vector step, tự né vật cản. Trả về true nếu có di chuyển.
    /// </summary>
    public static bool MoveAvoiding(Rigidbody2D body, Vector2 step, float radius)
    {
        if (body == null || step.sqrMagnitude <= 0f) return false;

        Vector2 current = body.position;

        for (int i = 0; i < Angles.Length; i++)
        {
            float radians = Angles[i] * Mathf.Deg2Rad;
            float cos = Mathf.Cos(radians);
            float sin = Mathf.Sin(radians);

            // Xoay vector step quanh gốc toạ độ.
            Vector2 direction = new Vector2(
                step.x * cos - step.y * sin,
                step.x * sin + step.y * cos);

            if (HasObstacle(current, direction, radius)) continue;

            body.MovePosition(current + direction);
            return true;
        }

        return false;
    }

    // Trên đường đi tới có vật cản solid (núi đá) không?
    private static bool HasObstacle(Vector2 from, Vector2 step, float radius)
    {
        float distance = step.magnitude;
        if (distance < 0.0001f) return false;

        RaycastHit2D hit = Physics2D.CircleCast(from, radius, step / distance, distance);
        if (hit.collider == null) return false;

        // Collider trigger (quái, đạn, Player) không tính là vật cản.
        return !hit.collider.isTrigger;
    }
}
