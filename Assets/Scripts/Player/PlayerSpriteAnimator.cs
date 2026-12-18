using UnityEngine;
using UnityEngine.InputSystem;

// Gan vao PlayerVisual; controller va HP van nam tren Player goc.
// Điều khiển chuyển state Idle/Run/Death theo 4 hướng trên Animator dựa vào phím WASD và sự kiện Died.
[RequireComponent(typeof(Animator), typeof(SpriteRenderer))]
public class PlayerSpriteAnimator : MonoBehaviour
{
    private Animator animator;
    private PlayerController movement;
    private PlayerHealth health;
    private string facing = "Down";
    private string currentState;
    private bool isDead;

    // Lấy Animator trên object hiện tại và tìm PlayerController/PlayerHealth trên object cha.
    private void Awake()
    {
        animator = GetComponent<Animator>();
        movement = GetComponentInParent<PlayerController>();
        health = GetComponentInParent<PlayerHealth>();
    }

    private void OnEnable()
    {
        if (health != null)
            health.Died += PlayDeath;
    }

    private void OnDisable()
    {
        if (health != null)
            health.Died -= PlayDeath;
    }

    // Đọc hướng phím WASD để chọn state Idle_<Hướng> hoặc Run_<Hướng>; dừng cập nhật nếu đã chết hoặc đang pause.
    private void Update()
    {
        if (isDead || Time.timeScale == 0f)
            return;

        Vector2 input = Vector2.zero;
        Keyboard keyboard = Keyboard.current;
        if (movement != null && movement.enabled && keyboard != null)
        {
            input.x = (keyboard.dKey.isPressed ? 1f : 0f)
                - (keyboard.aKey.isPressed ? 1f : 0f);
            input.y = (keyboard.wKey.isPressed ? 1f : 0f)
                - (keyboard.sKey.isPressed ? 1f : 0f);
        }

        // Di cheo uu tien huong ngang; dung lai giu huong vua di.
        if (input.x != 0f)
            facing = input.x > 0f ? "Right" : "Left";
        else if (input.y != 0f)
            facing = input.y > 0f ? "Up" : "Down";

        PlayState((input.sqrMagnitude > 0f ? "Run_" : "Idle_") + facing);
    }

    // Chuyển sang animation chết theo hướng cuối cùng khi nhân vật hết HP.
    private void PlayDeath()
    {
        isDead = true;
        // GameManager dung timeScale khi HP = 0; chi animation chet dung gio thuc.
        animator.updateMode = AnimatorUpdateMode.UnscaledTime;
        PlayState("Death_" + facing);
    }

    // Phát state Animator chỉ khi tên state thay đổi để tránh khởi động lại khung đầu mỗi frame.
    private void PlayState(string stateName)
    {
        if (currentState == stateName || animator.runtimeAnimatorController == null)
            return;

        currentState = stateName;
        animator.Play(stateName, 0, 0f);
    }
}
