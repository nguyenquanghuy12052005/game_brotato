using System;
using UnityEngine;

namespace MiniGames.KnifeHit
{
    public sealed class KnifeHitProjectile : MonoBehaviour
    {
        public enum EndReason
        {
            TargetZoneReached,
            UpperBoundaryPassed
        }

        private float speed;
        private float targetZoneY;
        private float upperBoundaryY;
        private bool initialized;
        private bool ended;

        public Vector3 PreviousPosition { get; private set; }
        public Vector3 CurrentPosition { get; private set; }
        public bool IsFlying => initialized && !ended;
        public event Action<KnifeHitProjectile, EndReason> Finished;

        public void Initialize(float movementSpeed, float targetY, float upperY)
        {
            if (movementSpeed <= 0f || upperY <= targetY)
                throw new ArgumentOutOfRangeException(nameof(movementSpeed),
                    "Projectile speed and vertical bounds must be valid.");

            speed = movementSpeed;
            targetZoneY = targetY;
            upperBoundaryY = upperY;
            PreviousPosition = transform.position;
            CurrentPosition = transform.position;
            initialized = true;
            ended = false;
        }

        private void Update()
        {
            if (!initialized || ended) return;

            PreviousPosition = transform.position;
            transform.position += Vector3.up * (speed * Time.deltaTime);
            CurrentPosition = transform.position;

            if (CurrentPosition.y >= upperBoundaryY)
                Finish(EndReason.UpperBoundaryPassed);
            else if (CurrentPosition.y >= targetZoneY)
                Finish(EndReason.TargetZoneReached);
        }

        private void Finish(EndReason reason)
        {
            if (ended) return;
            ended = true;
            Finished?.Invoke(this, reason);
        }
    }
}
