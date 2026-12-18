using UnityEngine;

namespace MiniGames.KnifeHit
{
    // Kết quả có thể xảy ra sau mỗi lần ném dao trong minigame KnifeHit
    public enum KnifeHitOutcome
    {
        SuccessfulHit,
        KnifeCollision,
        MissOrOutOfBounds
    }

    // Struct chỉ đọc lưu kết quả chi tiết của một lượt ném dao (trạng thái, ID dao, điểm chạm local trên mục tiêu và số dao còn lại)
    public readonly struct KnifeHitThrowResult
    {
        public KnifeHitOutcome Outcome { get; }
        public int ProjectileInstanceId { get; }
        public Vector2 TargetLocalContactPoint { get; }
        public int RemainingKnives { get; }

        public KnifeHitThrowResult(KnifeHitOutcome outcome, int projectileInstanceId,
            Vector2 targetLocalContactPoint, int remainingKnives)
        {
            Outcome = outcome;
            ProjectileInstanceId = projectileInstanceId;
            TargetLocalContactPoint = targetLocalContactPoint;
            RemainingKnives = remainingKnives;
        }
    }
}
