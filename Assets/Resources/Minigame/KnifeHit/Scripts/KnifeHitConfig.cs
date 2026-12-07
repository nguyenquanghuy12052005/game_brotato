using UnityEngine;

namespace MiniGames.KnifeHit
{
    [CreateAssetMenu(menuName = "Mini Games/Knife Hit/Config", fileName = "KnifeHitConfig")]
    public sealed class KnifeHitConfig : ScriptableObject
    {
        [SerializeField, Min(1)] private int requiredKnifeCount = 8;
        [SerializeField, Min(0)] private int initialEmbeddedKnifeCount = 2;
        [SerializeField] private float rotationSpeedDegreesPerSecond = 90f;
        [SerializeField, Min(0.1f)] private float projectileSpeed = 15f;
        [SerializeField, Min(0f)] private float throwCooldown = 0.2f;
        [SerializeField, Min(0.1f)] private float targetRadius = 1.28f;
        [SerializeField, Range(0.01f, 0.5f)] private float collisionAngleThreshold = 0.12f;

        public int RequiredKnifeCount => requiredKnifeCount;
        public int InitialEmbeddedKnifeCount => initialEmbeddedKnifeCount;
        public float RotationSpeedDegreesPerSecond => rotationSpeedDegreesPerSecond;
        public float ProjectileSpeed => projectileSpeed;
        public float ThrowCooldown => throwCooldown;
        public float TargetRadius => targetRadius;
        public float CollisionAngleThreshold => collisionAngleThreshold;

        public bool IsValid => requiredKnifeCount > 0 &&
                                initialEmbeddedKnifeCount >= 0 &&
                                rotationSpeedDegreesPerSecond != 0f &&
                                projectileSpeed > 0f &&
                                throwCooldown >= 0f &&
                                targetRadius > 0f &&
                                collisionAngleThreshold > 0f;

        private void OnValidate()
        {
            requiredKnifeCount = Mathf.Max(1, requiredKnifeCount);
            initialEmbeddedKnifeCount = Mathf.Clamp(initialEmbeddedKnifeCount, 0, requiredKnifeCount);
            projectileSpeed = Mathf.Max(0.1f, projectileSpeed);
            throwCooldown = Mathf.Max(0f, throwCooldown);
            targetRadius = Mathf.Max(0.1f, targetRadius);
            collisionAngleThreshold = Mathf.Clamp(collisionAngleThreshold, 0.01f, 0.5f);
        }
    }
}
