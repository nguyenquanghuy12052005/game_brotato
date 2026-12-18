using UnityEngine;

// Quản lý các hiệu ứng trạng thái và dịch chuyển cưỡng bức trên kẻ địch: làm chậm, độc, choáng, đẩy lùi và lực hút Lốc lửa.
// Được gắn lên GameObject kẻ địch (cả trong sân thử GunSkillTest lẫn trận đấu thật BalancingTest).
[RequireComponent(typeof(Rigidbody2D))]
public sealed class GunSkillTargetEffects : MonoBehaviour
{
    private const float SlowDuration = 1.5f;
    private Rigidbody2D body;
    private EnemyController movement;
    private float normalSpeed;
    private float slowFraction;
    private float slowUntil;
    private float poisonSlow;
    private float stunUntil;

    internal bool IsStunned => Time.time < stunUntil;
    // Hệ số tốc độ sau khống chế: choáng giữ nguyên tại chỗ (0), nếu không lấy mức làm chậm cao nhất giữa băng và độc.
    internal float MoveMultiplier => IsStunned ? 0f : 1f - Mathf.Max(slowFraction, poisonSlow);

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        movement = GetComponent<EnemyController>();
    }

    // Áp dụng làm chậm từ đạn băng (1.5 giây); bỏ qua nếu đang có mức làm chậm mạnh hơn.
    internal void ApplySlow(float fraction)
    {
        if (movement == null || fraction < slowFraction) return;
        CaptureSpeed();
        slowFraction = fraction;
        slowUntil = Time.time + SlowDuration;
        RefreshSpeed();
    }

    // Cập nhật mức làm chậm do độc Plasma (do coroutine bên GunCoreTwo tự quản lý thời hạn).
    internal void SetPoisonSlow(float fraction)
    {
        if (movement == null || fraction == poisonSlow) return;
        CaptureSpeed();
        poisonSlow = fraction;
        RefreshSpeed();
    }

    // Làm choáng mục tiêu trong `duration` giây (lấy thời điểm kết thúc muộn hơn nếu bị chồng choáng).
    internal void Stun(float duration)
    {
        CaptureSpeed();
        stunUntil = Mathf.Max(stunUntil, Time.time + duration);
        body.linearVelocity = Vector2.zero;
        RefreshSpeed();
    }

    internal void ClearStun()
    {
        if (stunUntil == 0f) return;
        stunUntil = 0f;
        RefreshSpeed();
    }

    // Lưu lại tốc độ gốc của quái trước khi áp bất kỳ hiệu ứng khống chế nào.
    private void CaptureSpeed()
    {
        // NOTE: Chỉ đọc MoveSpeed khi chưa bị slow/poison/stun để tránh ghi đè normalSpeed bằng giá trị đã bị giảm.
        if (movement != null && slowFraction == 0f && poisonSlow == 0f && stunUntil == 0f)
            normalSpeed = movement.MoveSpeed;
    }

    private void RefreshSpeed()
    {
        if (movement != null)
            movement.SetMoveSpeed(normalSpeed * MoveMultiplier);
    }

    private void Update()
    {
        bool slowExpired = slowFraction != 0f && Time.time >= slowUntil;
        bool stunExpired = stunUntil != 0f && !IsStunned;
        if (!slowExpired && !stunExpired) return;
        if (slowExpired) slowFraction = 0f;
        if (stunExpired) stunUntil = 0f;
        RefreshSpeed();
    }

    internal bool IgnorePush { get; set; }
    internal bool LiveRun { get; set; }

    public void Push(Vector2 displacement)
    {
        if (IgnorePush) return;
        MoveWithinArena(body.position + displacement);
    }

    // Hút mục tiêu vào tâm Lốc lửa nếu nằm trong bán kính `radius`.
    internal void PullToward(Vector2 center, float radius, float step)
    {
        Vector2 position = body.position;
        if ((center - position).sqrMagnitude > radius * radius) return;
        // NOTE: Boss (IgnorePush = true) miễn nhiễm đẩy lùi thường nhưng vẫn bị kéo vào tâm lốc với 55% tốc độ.
        // Bosses resist ordinary knockback and are drawn into the tornado more slowly.
        MoveWithinArena(Vector2.MoveTowards(position, center, step * (IgnorePush ? 0.55f : 1f)));
    }

    // Dịch chuyển vị trí nhưng luôn kẹp trong ranh giới bản đồ thật (LiveRun) hoặc khung sân thử.
    private void MoveWithinArena(Vector2 position)
    {
        if (LiveRun)
        {
            body.position = TryGetComponent(out BalancingMapBoundary boundary)
                ? boundary.ClampActor(position) : position;
            return;
        }

        // NOTE: Giữ các bia tập luyện không bị đẩy hoặc hút văng ra khỏi vùng nhìn sân thử.
        // Keep practice targets inside the shooting area.
        body.position = new Vector2(Mathf.Clamp(position.x, -7.5f, 7.5f),
            Mathf.Clamp(position.y, -4.5f, 4.5f));
    }

}
