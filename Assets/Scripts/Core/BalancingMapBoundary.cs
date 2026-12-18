using UnityEngine;

// Applies only to actors and cameras bound to the current BalancingTest map.
// Giới hạn vị trí actor (dựa theo collider) và vùng nhìn camera orthographic nằm gọn trong Rect của map hiện tại.
// NOTE: Đặt ExecutionOrder = 1000 để chạy sau script di chuyển và CameraFollow, đảm bảo vị trí cuối frame luôn nằm trong biên.
[DefaultExecutionOrder(1000)]
internal sealed class BalancingMapBoundary : MonoBehaviour
{
    private Rect area;
    private Rigidbody2D body;
    private Collider2D hitbox;
    private Camera view;
    private float wantedZoom, lastZoom;
    private Vector2 lastValidActorPosition;

    // Gắn (hoặc cập nhật) component giới hạn biên cho GameObject mục tiêu với vùng Rect của map.
    internal static BalancingMapBoundary Bind(GameObject target, Rect area)
    {
        if (!target.TryGetComponent(out BalancingMapBoundary boundary))
            boundary = target.AddComponent<BalancingMapBoundary>();
        boundary.area = area;
        return boundary;
    }

    private void Awake()
    {
        lastValidActorPosition = IsFinite((Vector2)transform.position) ? (Vector2)transform.position : Vector2.zero;
        body = GetComponent<Rigidbody2D>();
        hitbox = GetComponent<Collider2D>();
        view = GetComponent<Camera>();
        if (view != null) wantedZoom = lastZoom = view.orthographicSize;
    }

    private static bool IsFinite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
    private static bool IsFinite(Vector2 value) => IsFinite(value.x) && IsFinite(value.y);
    private static bool IsValidArea(Rect rect) => IsFinite(rect.x) && IsFinite(rect.y) &&
        IsFinite(rect.width) && IsFinite(rect.height) && rect.width > 0f && rect.height > 0f &&
        IsFinite(rect.center);

    // Kẹp một điểm bất kỳ vào bên trong hình chữ nhật area sau khi trừ đi khoảng đệm padding.
    internal static Vector2 ClampWithin(Rect area, Vector2 point, Vector2 padding)
    {
        if (!IsValidArea(area)) return IsFinite(point) ? point : Vector2.zero;
        if (!IsFinite(point)) point = area.center;
        if (!IsFinite(padding)) padding = Vector2.zero;
        float x = Mathf.Max(0f, area.width * .5f - padding.x);
        float y = Mathf.Max(0f, area.height * .5f - padding.y);
        Vector2 center = area.center;
        return new Vector2(Mathf.Clamp(point.x, center.x - x, center.x + x),
            Mathf.Clamp(point.y, center.y - y, center.y + y));
    }

    internal static Vector2 ClampIfBound(Component actor, Vector2 position) =>
        actor.TryGetComponent(out BalancingMapBoundary boundary) ? boundary.ClampActor(position) : position;

    // Tính vị trí hợp lệ cho actor dựa trên tâm và kích thước extents của Collider2D để thân nhân vật không lòi ra khỏi biên.
    internal Vector2 ClampActor(Vector2 position)
    {
        if (!IsFinite(position)) position = lastValidActorPosition;
        if (hitbox == null || !hitbox.enabled) return ClampWithin(area, position, Vector2.zero);
        Bounds shape = hitbox.bounds;
        // bounds.center có thể còn ở vị trí physics của frame trước khi transform đã di chuyển.
        // Dùng offset cục bộ để không cộng sai độ lệch khi bản đồ nằm xa gốc tọa độ.
        Vector2 offset = hitbox.transform.TransformVector(hitbox.offset);
        Vector2 padding = shape.extents;
        // Collider có thể chưa có bounds hợp lệ khi object vừa được kích hoạt hoặc đổi form.
        if (!IsFinite(offset) || !IsFinite(padding) || !IsFinite(position + offset))
            return ClampWithin(area, position, Vector2.zero);
        Vector2 result = ClampWithin(area, position + offset, padding) - offset;
        return IsFinite(result) ? result : ClampWithin(area, position, Vector2.zero);
    }

    private void FixedUpdate()
    {
        if (body != null) KeepActorInside();
    }

    private void LateUpdate()
    {
        if (view != null) KeepCameraInside();
        else KeepActorInside();
    }

    // Ép vị trí actor nằm trong biên và triệt tiêu thành phần vận tốc hướng ra ngoài để tránh rung giật khi ép tường.
    private void KeepActorInside()
    {
        Vector2 origin = body != null ? body.position : (Vector2)transform.position;
        bool validOrigin = IsFinite(origin);
        Vector2 inside = ClampActor(validOrigin ? origin : lastValidActorPosition);
        if (!IsFinite(inside)) return;
        lastValidActorPosition = inside;
        if (validOrigin && (inside - origin).sqrMagnitude < 0.000001f) return;
        if (body != null)
        {
            body.position = inside;
            Vector2 speed = body.linearVelocity;
            if (!validOrigin || !IsFinite(speed)) speed = Vector2.zero;
            else
            {
                if ((inside.x - origin.x) * speed.x < 0f) speed.x = 0f;
                if ((inside.y - origin.y) * speed.y < 0f) speed.y = 0f;
            }
            body.linearVelocity = speed;
        }
        else transform.position = new Vector3(inside.x, inside.y,
            IsFinite(transform.position.z) ? transform.position.z : 0f);
    }

    // Giới hạn orthographicSize tối đa theo tỉ lệ khung hình để camera không bao giờ chiếu ra ngoài vùng map.
    internal static float FitZoom(Rect area, float desired, float aspect) =>
        Mathf.Min(desired, Mathf.Min(area.height * .5f, area.width * .5f / Mathf.Max(.01f, aspect)));

    // Điều chỉnh zoom và kẹp tâm camera orthographic nằm gọn trong vùng map.
    internal void KeepCameraInside()
    {
        if (view == null || !view.orthographic || !IsValidArea(area)) return;
        float aspect = view.aspect;
        if (!IsFinite(aspect) || aspect <= 0f || !IsFinite(view.orthographicSize) || view.orthographicSize <= 0f) return;
        // NOTE: So sánh với lastZoom để nhận biết khi script khác chủ động đổi zoom, tránh ghi đè ý định zoom mới.
        if (!Mathf.Approximately(view.orthographicSize, lastZoom)) wantedZoom = view.orthographicSize;
        lastZoom = FitZoom(area, wantedZoom, aspect);
        if (!IsFinite(lastZoom) || lastZoom <= 0f) return;
        view.orthographicSize = lastZoom;

        Vector2 center = ClampWithin(area, transform.position,
            new Vector2(lastZoom * aspect, lastZoom));
        if (IsFinite(center))
            transform.position = new Vector3(center.x, center.y, IsFinite(transform.position.z) ? transform.position.z : -10f);
    }
}
