using UnityEngine;
using UnityEngine.InputSystem;

// Điều khiển hướng ngắm theo con trỏ chuột và xoay cây trượng của Pháp sư.
// Gắn lên object Player gốc; chạy trước Update thường để hướng ngắm sẵn sàng khi ra chiêu.
[DefaultExecutionOrder(-100)]
public sealed class MageAim : MonoBehaviour
{
    [Header("Cấu hình cây trượng")]
    [Tooltip("Transform của cây trượng dùng để xoay theo hướng chuột và xác định điểm xuất chiêu.")]
    [SerializeField] private Transform staff;
    [Tooltip("SpriteRenderer của cây trượng, dùng để lật dọc khi ngắm sang nửa trái.")]
    [SerializeField] private SpriteRenderer staffRenderer;
    [Tooltip("Độ lệch vị trí tay cầm trượng so với tâm nhân vật.")]
    [SerializeField] private Vector2 handOffset = new Vector2(0.28f, 0.33f);
    // Local X of the visible crystal tip in MageStaff.png (128 px, pivot at 0.38).
    [Tooltip("Khoảng cách cục bộ theo trục X từ gốc trượng đến đầu viên pha lê nơi bắn phép.")]
    [SerializeField] private float staffTipOffset = 0.64f;
    private Camera gameplayCamera;
    private float facingSign = 1f;

    public Vector2 Direction { get; private set; } = Vector2.right;
    // Tọa độ đầu trượng trong thế giới để làm điểm xuất phát đạn phép; fallback theo Direction nếu thiếu staff.
    public Vector2 CastPoint => staff != null
        ? staff.TransformPoint(new Vector3(staffTipOffset, 0f, 0f))
        : (Vector2)transform.position + Direction * staffTipOffset;

    private void Awake()
    {
        gameplayCamera = Camera.main;
    }

    // Gán lại camera gameplay khi scene dùng camera riêng hoặc chuyển vùng bản đồ.
    internal void BindGameplayCamera(Camera camera)
    {
        if (camera != null) gameplayCamera = camera;
    }

    private void Update()
    {
        if (gameplayCamera == null || Mouse.current == null || staff == null) return;
        Vector2 screen = Mouse.current.position.ReadValue();
        // NOTE: Truyền -camera.z làm chiều sâu khi đổi tọa độ chuột sang world space vì camera 2D đứng ở trục Z âm.
        Vector3 world = gameplayCamera.ScreenToWorldPoint(
            new Vector3(screen.x, screen.y, -gameplayCamera.transform.position.z));
        Vector2 delta = (Vector2)world - (Vector2)transform.position;
        if (delta.sqrMagnitude > 0.0001f) Direction = delta.normalized;

        // NOTE: Giữ ngưỡng |Direction.x| > 0.2f để tránh trượng giật qua lại hai bên khi ngắm gần thẳng đứng.
        if (Mathf.Abs(Direction.x) > 0.2f) facingSign = Mathf.Sign(Direction.x);
        staff.localPosition = new Vector3(handOffset.x * facingSign,
            handOffset.y + Direction.y * 0.06f, 0f);
        staff.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(Direction.y, Direction.x) * Mathf.Rad2Deg);
        if (staffRenderer != null) staffRenderer.flipY = Direction.x < 0f;
    }

    // Trả về điểm ngắm tại con trỏ chuột nhưng giới hạn trong bán kính maximumDistance tính từ nhân vật.
    public Vector2 PointAtMouse(float maximumDistance)
    {
        if (gameplayCamera == null || Mouse.current == null)
            return (Vector2)transform.position + Direction * maximumDistance;
        Vector2 screen = Mouse.current.position.ReadValue();
        Vector3 world = gameplayCamera.ScreenToWorldPoint(
            new Vector3(screen.x, screen.y, -gameplayCamera.transform.position.z));
        Vector2 delta = (Vector2)world - (Vector2)transform.position;
        return (Vector2)transform.position + Vector2.ClampMagnitude(delta, maximumDistance);
    }
}
