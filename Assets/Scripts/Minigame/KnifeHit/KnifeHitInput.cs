using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace MiniGames.KnifeHit
{
    // Đọc input ném dao (chuột trái hoặc phím Space) bằng Unity Input System và phát sự kiện ThrowRequested.
    // Gắn lên object nhận input trong prefab/scene minigame Knife Hit.
    [DisallowMultipleComponent]
    public sealed class KnifeHitInput : MonoBehaviour
    {
        private InputAction throwAction;
        private int lastTriggerFrame = -1;

        public event Action ThrowRequested;

        // Tạo InputAction nội bộ và gán hai binding chuột trái + Space.
        private void Awake()
        {
            throwAction = new InputAction("Knife Hit Throw", InputActionType.Button);
            throwAction.AddBinding("<Mouse>/leftButton");
            throwAction.AddBinding("<Keyboard>/space");
        }

        private void OnEnable()
        {
            if (throwAction == null) return;
            throwAction.performed += OnThrowPerformed;
            throwAction.Enable();
        }

        private void OnDisable()
        {
            if (throwAction == null) return;
            throwAction.performed -= OnThrowPerformed;
            throwAction.Disable();
        }

        // Giải phóng InputAction khi object bị hủy để tránh rò rỉ tài nguyên Input System.
        private void OnDestroy()
        {
            if (throwAction == null) return;
            throwAction.Dispose();
            throwAction = null;
        }

        // Xử lý callback khi người chơi nhấn nút ném dao.
        private void OnThrowPerformed(InputAction.CallbackContext context)
        {
            // NOTE: Chặn gọi trùng trong cùng một frame (ví dụ nhấn đồng thời cả chuột trái lẫn Space).
            int frame = Time.frameCount;
            if (lastTriggerFrame == frame) return;
            lastTriggerFrame = frame;
            ThrowRequested?.Invoke();
        }
    }
}
