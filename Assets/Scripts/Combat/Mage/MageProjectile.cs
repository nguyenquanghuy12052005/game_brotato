using System;
using UnityEngine;

// Đạn phép thuật của Pháp sư: hỗ trợ bay thẳng hoặc đuổi mục tiêu (homing), kiểm tra va chạm bằng OverlapCircleAll.
public sealed class MageProjectile : MonoBehaviour
{
    private Vector2 direction;
    private EnemyHealth target;
    private float speed;
    private float expiresAt;
    private Action<EnemyHealth> onHit;
    private bool consumed;

    // Khởi tạo hướng bay, mục tiêu đuổi (nếu có), tốc độ, thời gian tồn tại và callback khi trúng đích.
    public void Initialize(Vector2 aim, EnemyHealth homingTarget, float moveSpeed,
        float lifetime, Action<EnemyHealth> hitAction)
    {
        direction = aim.sqrMagnitude > 0.001f ? aim.normalized : Vector2.right;
        target = homingTarget;
        speed = moveSpeed;
        expiresAt = Time.time + lifetime;
        onHit = hitAction;
        // NOTE: Kiểm tra va chạm ngay tại điểm xuất phát phòng trường hợp quái đang đứng sát ngay đầu đũa phép.
        TryHit(transform.position);
    }

    // Cập nhật hướng đuổi mục tiêu, di chuyển đạn và kiểm tra va chạm mỗi frame.
    private void Update()
    {
        if (consumed) return;
        if (Time.time >= expiresAt) { Destroy(gameObject); return; }
        if (target != null && target.CurrentHealth > 0)
        {
            Vector2 toTarget = (Vector2)target.transform.position - (Vector2)transform.position;
            if (toTarget.sqrMagnitude > 0.001f) direction = toTarget.normalized;
        }

        Vector2 next = (Vector2)transform.position + direction * speed * Time.deltaTime;
        transform.position = next;
        transform.rotation = Quaternion.Euler(0f, 0f,
            Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);

        TryHit(next);
    }

    // Dò quái trong bán kính 0.23 quanh vị trí đạn; nếu có homing target thì chỉ trúng đúng mục tiêu đó.
    private void TryHit(Vector2 position)
    {
        foreach (Collider2D collider in Physics2D.OverlapCircleAll(position, 0.23f))
        {
            EnemyHealth enemy = collider.GetComponentInParent<EnemyHealth>();
            if (enemy == null || enemy.CurrentHealth <= 0 || (target != null && enemy != target)) continue;
            // NOTE: Đặt consumed = true trước khi gọi onHit để đảm bảo đạn chỉ kích hoạt sát thương một lần duy nhất.
            consumed = true;
            onHit?.Invoke(enemy);
            Destroy(gameObject);
            return;
        }
    }
}
