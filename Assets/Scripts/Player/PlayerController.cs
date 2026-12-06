using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody2D))]
public class PlayerController : MonoBehaviour
{
    [SerializeField] private float moveSpeed = 5f;
    [SerializeField] private Transform playerVisual;

    [Header("Biên map")]
    [Tooltip("Nửa bề rộng vùng chơi. Map rộng 36 ô nên 17 là vừa khít.")]
    [SerializeField, Min(1f)] private float halfWidth = 17f;
    [SerializeField, Min(1f)] private float halfHeight = 10f;
    [SerializeField] private float centerX;

    private Rigidbody2D playerRigidbody;
    private Vector2 movementInput;

    // Hiệu ứng từ trùm: làm chậm và đông cứng.
    private float terrainMultiplier = 1f;
    private float slowMultiplier = 1f;

    // Tuyết địa hình không ghi đè thời hạn bão tuyết; lấy slow mạnh nhất, không nhân chồng.
    public void SetTerrainSlow(float multiplier)
    {
        terrainMultiplier = Mathf.Clamp(multiplier, 0.05f, 1f);
    }
    private float slowUntil;
    private float frozenUntil;
    private GameObject frozenVisual;

    /// <summary>Giảm tốc độ di chuyển trong một khoảng thời gian (bão tuyết Yeti).</summary>
    public void ApplySlow(float multiplier, float duration)
    {
        slowMultiplier = Mathf.Clamp(multiplier, 0.05f, 1f);
        slowUntil = Time.time + Mathf.Max(0f, duration);
    }

    /// <summary>Khoá di chuyển hoàn toàn trong một khoảng thời gian (đông cứng).</summary>
    public void Freeze(float duration)
    {
        frozenUntil = Time.time + Mathf.Max(0f, duration);
        if (frozenVisual != null) frozenVisual.SetActive(true);
    }

    public bool IsFrozen => Time.time < frozenUntil;

    // Gắn object hình lồng băng vào Player để hiện khi bị đông cứng.
    public void SetFrozenVisual(GameObject visual)
    {
        frozenVisual = visual;
        if (frozenVisual != null) frozenVisual.SetActive(false);
    }

    private void Awake()
    {
        playerRigidbody = GetComponent<Rigidbody2D>();
    }

    // MapManager gọi khi sang map mới: dời tâm biên theo vùng mới.
    public void SetMapBounds(float mapCenterX, float mapHalfWidth, float mapHalfHeight)
    {
        centerX = mapCenterX;
        halfWidth = mapHalfWidth;
        halfHeight = mapHalfHeight;
    }

    private void Update()
    {
        // Hết đông cứng thì tắt hình lồng băng.
        if (frozenVisual != null && frozenVisual.activeSelf && !IsFrozen)
        {
            frozenVisual.SetActive(false);
        }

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



private void UpdateFacingDirection()
{
    if (playerVisual != null && movementInput.sqrMagnitude > 0f)
    {
        float angle = Mathf.Atan2(movementInput.y, movementInput.x) * Mathf.Rad2Deg;
        playerVisual.rotation = Quaternion.Euler(0f, 0f, angle);
    }
}

    private void FixedUpdate()
    {
        // Đông cứng: không di chuyển, giữ nguyên vị trí.
        if (IsFrozen)
        {
            return;
        }

        // Bão tuyết: giảm tốc, hết hạn thì trả lại bình thường.
        float speed = moveSpeed;
        if (Time.time >= slowUntil) slowMultiplier = 1f;
        speed *= Mathf.Min(slowMultiplier, terrainMultiplier);

        Vector2 nextPosition = playerRigidbody.position
            + movementInput * speed * Time.fixedDeltaTime;

        // Không cho đi sang vùng map khác: giữ trong biên của map hiện tại.
        nextPosition.x = Mathf.Clamp(nextPosition.x, centerX - halfWidth, centerX + halfWidth);
        nextPosition.y = Mathf.Clamp(nextPosition.y, -halfHeight, halfHeight);

        playerRigidbody.MovePosition(nextPosition);
    }
}
