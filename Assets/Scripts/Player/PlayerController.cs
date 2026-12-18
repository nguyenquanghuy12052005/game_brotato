using UnityEngine;
using UnityEngine.InputSystem;

// Điều khiển di chuyển WASD qua Input System và kẹp vị trí nhân vật trong biên bản đồ.
// Gắn lên object Player gốc (cùng Rigidbody2D không trọng lực và khóa xoay).
[RequireComponent(typeof(Rigidbody2D))]
public class PlayerController : MonoBehaviour
{
    [Header("Di chuyển & Hiển thị")]
    [Tooltip("Tốc độ di chuyển gốc của nhân vật (đơn vị world mỗi giây).")]
    [SerializeField] private float moveSpeed = 5f;
    [Tooltip("Transform hiển thị con sẽ xoay theo hướng di chuyển nếu được gán.")]
    [SerializeField] private Transform playerVisual;

    [Header("Biên map")]
    [Tooltip("Nửa bề rộng vùng chơi. Map rộng 30 ô nên 15 là vừa khít.")]
    [SerializeField, Min(1f)] private float halfWidth = 14f;
    [Tooltip("Nửa chiều cao vùng chơi tính từ tâm dọc của bản đồ.")]
    [SerializeField, Min(1f)] private float halfHeight = 8f;
    [Tooltip("Tọa độ X tâm của vùng bản đồ hiện tại (cập nhật khi chuyển map).")]
    [SerializeField] private float centerX;

    private Rigidbody2D playerRigidbody;
    private Vector2 movementInput;
    public Vector2 MovementInput => movementInput;
    public float ExternalSpeedMultiplier { get; set; } = 1f;
    public float LevelUpSpeedMultiplier { get; set; } = 1f;

    private PlayerHealth combatHealth;

    private void Awake()
    {
        combatHealth = GetComponent<PlayerHealth>();
        playerRigidbody = GetComponent<Rigidbody2D>();
    }

    // MapManager gọi khi sang map mới: dời tâm biên theo vùng mới.
    public void SetMapBounds(float mapCenterX, float mapHalfWidth, float mapHalfHeight)
    {
        centerX = mapCenterX;
        halfWidth = mapHalfWidth;
        halfHeight = mapHalfHeight;
    }

    // Đọc phím WASD và chuẩn hóa vector nhập để tốc độ đi chéo không vượt quá đi thẳng.
    private void Update()
    {
        Keyboard keyboard = Keyboard.current;

        if (keyboard == null)
        {
            movementInput = Vector2.zero;
            return;
        }

        float horizontalInput = 0f;
        float verticalInput = 0f;

        if (keyboard.aKey.isPressed)
        {
            horizontalInput -= 1f;
        }

        if (keyboard.dKey.isPressed)
        {
            horizontalInput += 1f;
        }

        if (keyboard.sKey.isPressed)
        {
            verticalInput -= 1f;
        }

        if (keyboard.wKey.isPressed)
        {
            verticalInput += 1f;
        }

        movementInput = new Vector2(horizontalInput, verticalInput).normalized;
        UpdateFacingDirection();
    }



// Xoay Transform hiển thị theo hướng di chuyển nếu playerVisual được gán.
private void UpdateFacingDirection()
{
    if (playerVisual != null && movementInput.sqrMagnitude > 0f)
    {
        float angle = Mathf.Atan2(movementInput.y, movementInput.x) * Mathf.Rad2Deg;
        playerVisual.rotation = Quaternion.Euler(0f, 0f, angle);
    }
}

    // Tính bước di chuyển vật lý theo toàn bộ hệ số tốc độ và giới hạn vị trí trong biên bản đồ.
    private void FixedUpdate()
    {
        // NOTE: Gộp cả 3 hệ số giảm/tăng tốc (chiến đấu/địa hình, nguồn ngoài và thẻ lên cấp) và chặn âm bằng Mathf.Max(0f, ...).
        Vector2 nextPosition = playerRigidbody.position
            + movementInput * moveSpeed * (combatHealth != null ? combatHealth.CombatMoveMultiplier : 1f) * Mathf.Max(0f, ExternalSpeedMultiplier)
                * Mathf.Max(0f, LevelUpSpeedMultiplier) * Time.fixedDeltaTime;

        // Không cho đi sang vùng map khác: giữ trong biên của map hiện tại.
        nextPosition.x = Mathf.Clamp(nextPosition.x, centerX - halfWidth, centerX + halfWidth);
        nextPosition.y = Mathf.Clamp(nextPosition.y, -halfHeight, halfHeight);

        // NOTE: Nếu map có BalancingMapBoundary (như cảnh BalancingTest), áp dụng thêm hàm kẹp ranh giới riêng của map.
        if (TryGetComponent(out BalancingMapBoundary boundary))
            nextPosition = boundary.ClampActor(nextPosition);
        playerRigidbody.MovePosition(nextPosition);
    }
}
