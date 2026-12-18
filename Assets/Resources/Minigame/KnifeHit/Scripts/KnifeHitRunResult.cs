namespace MiniGames.KnifeHit
{
    // Kết quả chung cuộc của một lượt chơi Knife Hit.
    public enum KnifeHitRunOutcome
    {
        Victory,
        Defeat
    }

    // Struct chỉ đọc chứa dữ liệu tổng kết sau khi hoàn thành một lượt chơi Knife Hit.
    // Được truyền qua sự kiện KnifeHitController.RunCompleted để hệ thống ngoài xử lý thưởng/phạt.
    public readonly struct KnifeHitRunResult
    {
        public KnifeHitRunOutcome Outcome { get; }
        public int SuccessfulThrowCount { get; }
        public int RequiredThrowCount { get; }
        public int RemainingThrowCount { get; }
        public float DurationSeconds { get; }

        public KnifeHitRunResult(KnifeHitRunOutcome outcome, int successfulThrowCount,
            int requiredThrowCount, int remainingThrowCount, float durationSeconds)
        {
            Outcome = outcome;
            SuccessfulThrowCount = successfulThrowCount;
            RequiredThrowCount = requiredThrowCount;
            RemainingThrowCount = remainingThrowCount;
            DurationSeconds = durationSeconds;
        }
    }
}
