using UnityEngine;
using UnityEngine.InputSystem;

// Điều khiển súng của nhân vật: tự động xoay hướng theo con trỏ chuột và bắn đạn theo chu kỳ fireRate.
public class WeaponAim : MonoBehaviour
{
    [Header("Shooting")]
    [Tooltip("Prefab viên đạn sẽ được sinh ra mỗi lần bắn.")]
    [SerializeField] private GameObject bulletPrefab;
    [Tooltip("Vị trí đầu nòng súng nơi viên đạn xuất phát.")]
    [SerializeField] private Transform firePoint;
    [Tooltip("Thời gian giãn cách giữa 2 lần bắn (giây).")]
    [SerializeField] private float fireRate = 0.2f;

    private Camera mainCamera;
    private SpriteRenderer spriteRenderer;
    private float nextFireTime;
    private float progressionDamageMultiplier = 1f;
    internal bool AimFromArena { get; set; }
    public float ProgressionDamageMultiplier => progressionDamageMultiplier;

    // Cập nhật hệ số nhân sát thương truyền vào cho mỗi viên đạn bắn ra.
    public void SetProgressionDamageMultiplier(float value) =>
        progressionDamageMultiplier = Mathf.Max(0f, value);

    private void Awake()
    {
        mainCamera = Camera.main;
        spriteRenderer = GetComponentInChildren<SpriteRenderer>();
    }

    private void Update()
    {
        // NOTE: Khi AimFromArena bật, bộ điều khiển đấu trường sẽ tự gọi RotateTowards từ ngoài để tránh xung đột với chuột mặc định.
        if (AimFromArena) return;
        RotateTowardsMouse();
        Shoot();
    }

    // Quy đổi tọa độ chuột màn hình sang không gian thế giới rồi xoay súng về hướng đó.
    internal void RotateTowardsMouse()
    {
        if (mainCamera == null || Mouse.current == null)
        {
            return;
        }

        // Lấy vị trí chuột trên màn hình
        Vector2 mouseScreenPosition =
            Mouse.current.position.ReadValue();

        // Chuyển vị trí chuột sang World Position
        Vector3 mouseWorldPosition =
            mainCamera.ScreenToWorldPoint(
                new Vector3(
                    mouseScreenPosition.x,
                    mouseScreenPosition.y,
                    -mainCamera.transform.position.z
                )
            );

        RotateTowards(mouseWorldPosition);
    }

    // Xoay vũ khí hướng về một tọa độ thế giới và lật sprite theo chiều dọc khi ngắm sang bên trái.
    internal void RotateTowards(Vector3 worldPosition)
    {
        Vector2 aimDirection = worldPosition - transform.position;
        // NOTE: Bỏ qua cập nhật khi con trỏ trùng tâm vũ khí để tránh hướng quay bị nhảy đột ngột về 0 độ.
        if (aimDirection.sqrMagnitude < .000001f) return;

        // Tính góc xoay
        float angle =
            Mathf.Atan2(
                aimDirection.y,
                aimDirection.x
            ) * Mathf.Rad2Deg;

        // Xoay súng
        transform.rotation =
            Quaternion.Euler(0f, 0f, angle);

        // Lật sprite khi súng quay sang trái
        if (spriteRenderer != null)
        {
            spriteRenderer.flipY =
                angle > 90f || angle < -90f;
        }
    }

// Sinh đạn tại firePoint khi hết thời gian chờ fireRate và truyền hệ số sát thương hiện tại.
private void Shoot()
{
    if (bulletPrefab == null || firePoint == null)
    {
        return;
    }

    if (Time.time < nextFireTime)
    {
        return;
    }

    GameObject bulletObject = Instantiate(
        bulletPrefab,
        firePoint.position,
        firePoint.rotation
    );

    Bullet bullet = bulletObject.GetComponent<Bullet>();
    if (bullet != null) bullet.SetDamageMultiplier(progressionDamageMultiplier);

    nextFireTime = Time.time + fireRate;
}
}
