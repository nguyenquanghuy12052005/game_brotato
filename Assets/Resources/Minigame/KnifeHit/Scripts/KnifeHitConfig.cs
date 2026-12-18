using UnityEngine;

namespace MiniGames.KnifeHit
{
    // ScriptableObject lưu toàn bộ thông số cân bằng và va chạm cho minigame Knife Hit.
    // Tạo asset từ menu Mini Games/Knife Hit/Config rồi gán vào KnifeHitController và KnifeHitTarget.
    [CreateAssetMenu(menuName = "Mini Games/Knife Hit/Config", fileName = "KnifeHitConfig")]
    public sealed class KnifeHitConfig : ScriptableObject
    {
        [Header("Luật chơi & Di chuyển")]
        [Tooltip("Tổng số dao người chơi cần ném trúng để hoàn thành lượt chơi.")]
        [SerializeField, Min(1)] private int requiredKnifeCount = 8;
        [Tooltip("Số dao đã cắm sẵn trên bia khi bắt đầu lượt chơi.")]
        [SerializeField, Min(0)] private int initialEmbeddedKnifeCount = 2;
        [Tooltip("Tốc độ xoay của bia theo độ/giây (giá trị khác 0).")]
        [SerializeField] private float rotationSpeedDegreesPerSecond = 90f;
        [Tooltip("Tốc độ bay thẳng lên của dao khi ném (đơn vị world/giây).")]
        [SerializeField, Min(0.1f)] private float projectileSpeed = 15f;
        [Tooltip("Thời gian cooldown tối thiểu giữa hai lần ném dao liên tiếp (giây).")]
        [SerializeField, Min(0f)] private float throwCooldown = 0.2f;

        [Header("Kích thước bia & Va chạm")]
        [Tooltip("Bán kính vòng tròn va chạm của bia gỗ trong local space.")]
        [SerializeField, Min(0.1f)] private float targetRadius = 1.28f;
        [Tooltip("Ngưỡng góc xoay tối đa (radian) cho mỗi substep kiểm tra va chạm.")]
        [SerializeField, Range(0.01f, 0.5f)] private float collisionAngleThreshold = 0.12f;
        [Tooltip("Khoảng đệm bán kính cộng thêm khi kiểm tra dao bay va chạm dao đã cắm.")]
        [SerializeField, Range(0f, 0.05f)] private float collisionDistancePadding = 0.01f;
        [Tooltip("Độ dài bước dịch chuyển tối đa cho mỗi substep khi sweep va chạm.")]
        [SerializeField, Range(0.001f, 0.1f)] private float collisionSweepStepDistance = 0.01f;

        [Header("Gắn dao lên bia")]
        [Tooltip("Độ sâu mũi dao cắm ngập vào bề mặt bia tính từ điểm tiếp xúc.")]
        [SerializeField, Min(0.01f)] private float knifeEmbedDepth = 0.1f;
        [Tooltip("Tỉ lệ scale hiển thị của dao sau khi cắm cố định lên bia.")]
        [SerializeField, Range(0.05f, 0.5f)] private float embeddedKnifeScale = 0.45f;

        public int RequiredKnifeCount => requiredKnifeCount;
        public int InitialEmbeddedKnifeCount => initialEmbeddedKnifeCount;
        public float RotationSpeedDegreesPerSecond => rotationSpeedDegreesPerSecond;
        public float ProjectileSpeed => projectileSpeed;
        public float ThrowCooldown => throwCooldown;
        public float TargetRadius => targetRadius;
        public float CollisionAngleThreshold => collisionAngleThreshold;
        public float CollisionDistancePadding => collisionDistancePadding;
        public float CollisionSweepStepDistance => collisionSweepStepDistance;
        public float KnifeEmbedDepth => knifeEmbedDepth;
        public float EmbeddedKnifeScale => embeddedKnifeScale;

        // Kiểm tra toàn bộ thông số cấu hình có nằm trong miền hợp lệ hay không.
        public bool IsValid => requiredKnifeCount > 0 &&
                                initialEmbeddedKnifeCount >= 0 &&
                                rotationSpeedDegreesPerSecond != 0f &&
                                projectileSpeed > 0f &&
                                throwCooldown >= 0f &&
                                targetRadius > 0f &&
                                collisionAngleThreshold > 0f &&
                                collisionAngleThreshold <= 0.5f &&
                                collisionDistancePadding >= 0f && collisionDistancePadding <= 0.05f &&
                                collisionSweepStepDistance > 0f && collisionSweepStepDistance <= 0.1f &&
                                knifeEmbedDepth > 0f && knifeEmbedDepth < targetRadius &&
                                embeddedKnifeScale >= 0.05f && embeddedKnifeScale <= 0.5f;

        // Tự động kẹp giá trị khi chỉnh sửa trong Inspector để tránh cấu hình sai (ví dụ knifeEmbedDepth >= targetRadius).
        private void OnValidate()
        {
            requiredKnifeCount = Mathf.Max(1, requiredKnifeCount);
            initialEmbeddedKnifeCount = Mathf.Clamp(initialEmbeddedKnifeCount, 0, requiredKnifeCount);
            projectileSpeed = Mathf.Max(0.1f, projectileSpeed);
            throwCooldown = Mathf.Max(0f, throwCooldown);
            targetRadius = Mathf.Max(0.1f, targetRadius);
            collisionAngleThreshold = Mathf.Clamp(collisionAngleThreshold, 0.01f, 0.5f);
            collisionDistancePadding = Mathf.Clamp(collisionDistancePadding, 0f, 0.05f);
            collisionSweepStepDistance = Mathf.Clamp(collisionSweepStepDistance, 0.001f, 0.1f);
            knifeEmbedDepth = Mathf.Clamp(knifeEmbedDepth, 0.01f, Mathf.Max(0.01f, targetRadius * 0.5f));
            embeddedKnifeScale = Mathf.Clamp(embeddedKnifeScale, 0.05f, 0.5f);
        }
    }
}
