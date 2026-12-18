using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace MiniGames.KnifeHit
{
    // Bộ điều phối chính của minigame Knife Hit, gắn lên object gốc quản lý minigame.
    // Điều khiển trạng thái lượt chơi, sinh dao ném, xử lý trúng/trượt và cập nhật UI kết quả.
    public sealed class KnifeHitController : MonoBehaviour
    {
        // Các trạng thái vòng đời của một lượt chơi Knife Hit.
        public enum GameState
        {
            Ready,
            Playing,
            Victory,
            Defeat
        }

        // ======================== Cấu hình Inspector ========================

        [Header("Module")]
        [Tooltip("Asset cấu hình thông số luật chơi, tốc độ và va chạm.")]
        [SerializeField] private KnifeHitConfig config;
        [Tooltip("Component bia gỗ xoay tròn và kiểm tra va chạm sweep.")]
        [SerializeField] private KnifeHitTarget target;
        [Tooltip("Vị trí xuất phát khi sinh prefab dao ném.")]
        [SerializeField] private Transform throwOrigin;
        [Tooltip("Transform cha chứa dao đang bay để giữ Hierarchy gọn gàng.")]
        [SerializeField] private Transform projectileRoot;
        [Tooltip("Hình ảnh dao chờ sẵn ở vị trí ném, ẩn đi khi đang có dao bay hoặc kết thúc lượt.")]
        [SerializeField] private Transform knifePreview;
        [Tooltip("Component nhận input ném dao từ người chơi.")]
        [SerializeField] private KnifeHitInput input;
        [Tooltip("Prefab dao bay được sinh ra mỗi lần ném.")]
        [SerializeField] private KnifeHitProjectile projectilePrefab;

        [Header("UI")]
        [Tooltip("Text hiển thị số dao còn lại cần ném.")]
        [SerializeField] private Text knifeCounter;
        [Tooltip("Text hiển thị số dao đã cắm thành công / tổng số dao yêu cầu.")]
        [SerializeField] private Text successfulThrowCounter;
        [Tooltip("Text hướng dẫn trạng thái hiện tại cho người chơi.")]
        [SerializeField] private Text instructionText;
        [Tooltip("Panel tổng hiển thị khi kết thúc lượt chơi.")]
        [SerializeField] private GameObject resultPanel;
        [Tooltip("Panel con hiển thị khi người chơi thắng.")]
        [SerializeField] private GameObject victoryPanel;
        [Tooltip("Text nội dung kết quả thắng.")]
        [SerializeField] private Text victoryText;
        [Tooltip("Panel con hiển thị khi người chơi thua.")]
        [SerializeField] private GameObject defeatPanel;
        [Tooltip("Text nội dung kết quả thua.")]
        [SerializeField] private Text defeatText;
        [Tooltip("Nút chơi lại (bị ẩn/vô hiệu hóa khi đang ở lượt thử BossAttempt).")]
        [SerializeField] private Button retryButton;

        // ======================== Thuộc tính & Trạng thái Runtime ========================

        public GameState State { get; private set; } = GameState.Ready;
        public KnifeHitConfig Config => config;
        public KnifeHitTarget Target => target;
        public Transform ThrowOrigin => throwOrigin;
        public Transform ProjectileRoot => projectileRoot;
        public Transform KnifePreview => knifePreview;
        public KnifeHitInput Input => input;
        public KnifeHitProjectile ProjectilePrefab => projectilePrefab;
        public Text KnifeCounter => knifeCounter;
        public Text SuccessfulThrowCounter => successfulThrowCounter;
        public Text InstructionText => instructionText;
        public GameObject ResultPanel => resultPanel;
        public GameObject VictoryPanel => victoryPanel;
        public Text VictoryText => victoryText;
        public GameObject DefeatPanel => defeatPanel;
        public Text DefeatText => defeatText;
        public Button RetryButton => retryButton;
        public bool IsFoundationReady => config != null && config.IsValid &&
                                         target != null && target.IsConfigured &&
                                         throwOrigin != null && projectileRoot != null &&
                                         knifeCounter != null && successfulThrowCounter != null &&
                                         instructionText != null &&
                                         resultPanel != null && victoryPanel != null && victoryText != null &&
                                         defeatPanel != null && defeatText != null && retryButton != null;
        public bool IsCoreGameplayReady => IsFoundationReady && knifePreview != null &&
                                           input != null && projectilePrefab != null;

        private KnifeHitProjectile activeProjectile;
        private float nextThrowTime;
        private int remainingKnives;
        private int successfulThrowCount;
        private bool inputSubscribed;
        private bool runResultPublished;
        private bool runHasStarted;
        private float runStartedAt;
        private int retryInputBlockedThroughFrame = -1;

        public int RemainingKnives => remainingKnives;
        public int SuccessfulThrowCount => successfulThrowCount;
        public event Action<Vector3> ThrowStarted;
        public event Action<KnifeHitThrowResult> ThrowResolved;
        public event Action<KnifeHitRunResult> RunCompleted;
        internal bool BossAttempt { get; set; }

        // ======================== Unity Lifecycle ========================

        private void Awake()
        {
            State = GameState.Ready;
            if (!IsFoundationReady)
            {
                Debug.LogError("KnifeHitController: thiếu tham chiếu Inspector hoặc config không hợp lệ.", this);
                return;
            }

            ResetRunUiAndState();
        }

        private void OnEnable()
        {
            if (retryButton != null) retryButton.onClick.AddListener(OnRetryClicked);
            EnableInputForState();
        }

        private void OnDisable()
        {
            if (retryButton != null) retryButton.onClick.RemoveListener(OnRetryClicked);
            DisableInput();
            ClearActiveProjectile();
            if (knifePreview != null) knifePreview.gameObject.SetActive(true);
        }

        // NOTE: Kiểm tra va chạm ở LateUpdate để đảm bảo Projectile.Update và Target.Update
        // đều đã cập nhật xong vị trí/góc xoay của frame hiện tại.
        private void LateUpdate()
        {
            if (activeProjectile == null || !activeProjectile.IsFlying || target == null) return;

            if (target.TryFindFirstHit(activeProjectile, out KnifeHitCollision.SweepHit hit))
            {
                if (hit.Kind == KnifeHitCollision.HitKind.Target)
                    ResolveSuccessfulHit(activeProjectile, hit);
                else
                    ResolveFailure(activeProjectile, KnifeHitOutcome.KnifeCollision, hit.Point,
                        "Dao va chạm với dao đã cắm.");
                return;
            }

            if (target.IsBeyondUpperBoundary(activeProjectile))
                ResolveFailure(activeProjectile, KnifeHitOutcome.MissOrOutOfBounds, Vector2.zero,
                    "Dao đã bay qua mục tiêu.");
        }

        // NOTE: Dự phòng click chuột trái trực tiếp lên vùng RetryButton khi kết thúc lượt,
        // tránh trường hợp overlay/EventSystem không bắt được click.
        private void Update()
        {
            if ((State != GameState.Victory && State != GameState.Defeat) || retryButton == null ||
                Mouse.current == null || !Mouse.current.leftButton.wasPressedThisFrame)
                return;

            RectTransform retryRect = retryButton.transform as RectTransform;
            if (retryRect != null && RectTransformUtility.RectangleContainsScreenPoint(retryRect,
                    Mouse.current.position.ReadValue(), null))
                OnRetryClicked();
        }

        // ======================== Logic chính ========================

        // Xử lý yêu cầu ném dao: kiểm tra điều kiện hợp lệ, cooldown và sinh prefab dao bay.
        private void HandleThrowRequested()
        {
            // NOTE: Chặn frame vừa bấm RetryButton (retryInputBlockedThroughFrame) để cú click đó không ném luôn dao đầu tiên.
            if (!IsCoreGameplayReady || (State != GameState.Ready && State != GameState.Playing) ||
                activeProjectile != null || remainingKnives <= 0 || Time.unscaledTime < nextThrowTime ||
                Time.frameCount <= retryInputBlockedThroughFrame)
                return;

            // NOTE: Dùng Time.unscaledTime để cooldown và thời lượng lượt chơi vẫn chạy đúng ngay cả khi Time.timeScale = 0.
            if (State == GameState.Ready)
            {
                State = GameState.Playing;
                runHasStarted = true;
                runStartedAt = Time.unscaledTime;
            }
            nextThrowTime = Time.unscaledTime + config.ThrowCooldown;
            knifePreview.gameObject.SetActive(false);

            Vector3 spawnPosition = throwOrigin.position;
            activeProjectile = Instantiate(projectilePrefab, spawnPosition, Quaternion.identity, projectileRoot);
            activeProjectile.Initialize(config.ProjectileSpeed);
            ThrowStarted?.Invoke(spawnPosition);
        }

        // Xử lý khi dao bay chạm trúng vòng tròn bia: gắn dao lên bia, trừ số dao còn lại và kiểm tra thắng.
        private void ResolveSuccessfulHit(KnifeHitProjectile projectile, KnifeHitCollision.SweepHit hit)
        {
            if (projectile != activeProjectile || !projectile.IsFlying) return;
            int projectileId = projectile.GetInstanceID();
            if (!target.TryAttachProjectile(projectile, hit, out string failureReason))
            {
                Debug.LogError("[KnifeHit] Knife attachment failed: " + failureReason, this);
                ResolveFailure(projectile, KnifeHitOutcome.KnifeCollision, hit.Point,
                    "Không thể gắn dao vào mục tiêu.");
                return;
            }

            activeProjectile = null;
            remainingKnives = Mathf.Max(0, remainingKnives - 1);
            successfulThrowCount++;
            UpdateCounters();
            bool completed = remainingKnives == 0;
            State = completed ? GameState.Victory : GameState.Playing;
            if (knifePreview != null) knifePreview.gameObject.SetActive(!completed);
            ThrowResolved?.Invoke(new KnifeHitThrowResult(KnifeHitOutcome.SuccessfulHit,
                projectileId, hit.Point, remainingKnives));
            if (completed) CompleteRun(KnifeHitRunOutcome.Victory, "Bạn đã hoàn thành lượt chơi!");
            else instructionText.text = "Dao đã cắm! Tiếp tục ném.";
        }

        // Xử lý khi dao va chạm dao đã cắm hoặc bay vượt biên trên: dừng bay, hủy prefab và kết thúc thua.
        private void ResolveFailure(KnifeHitProjectile projectile, KnifeHitOutcome outcome,
            Vector2 contactPoint, string instruction)
        {
            if (projectile != activeProjectile) return;
            projectile.StopFlight();
            int projectileId = projectile.GetInstanceID();
            activeProjectile = null;
            State = GameState.Defeat;
            if (knifePreview != null) knifePreview.gameObject.SetActive(false);
            Destroy(projectile.gameObject);
            ThrowResolved?.Invoke(new KnifeHitThrowResult(outcome, projectileId,
                contactPoint, remainingKnives));
            CompleteRun(KnifeHitRunOutcome.Defeat, instruction);
        }

        // Chốt kết quả lượt chơi một lần duy nhất, khóa input và phát sự kiện RunCompleted cho hệ thống ngoài.
        private void CompleteRun(KnifeHitRunOutcome outcome, string message)
        {
            if (runResultPublished) return;
            runResultPublished = true;
            State = outcome == KnifeHitRunOutcome.Victory ? GameState.Victory : GameState.Defeat;
            if (target != null) target.enabled = false;
            if (knifePreview != null) knifePreview.gameObject.SetActive(false);
            instructionText.text = message;
            victoryText.text = $"VICTORY\nĐã cắm {successfulThrowCount}/{config.RequiredKnifeCount} dao";
            defeatText.text = $"DEFEAT\nĐã cắm {successfulThrowCount}/{config.RequiredKnifeCount} dao";
            victoryPanel.SetActive(outcome == KnifeHitRunOutcome.Victory);
            defeatPanel.SetActive(outcome == KnifeHitRunOutcome.Defeat);
            resultPanel.SetActive(true);
            retryButton.interactable = !BossAttempt;
            if (BossAttempt) retryButton.gameObject.SetActive(false);
            DisableInput();
            RunCompleted?.Invoke(new KnifeHitRunResult(outcome, successfulThrowCount,
                config.RequiredKnifeCount, remainingKnives, runHasStarted ? Time.unscaledTime - runStartedAt : 0f));
        }

        // ======================== Cập nhật UI & Helpers ========================

        // Khởi động lại lượt chơi mới khi bấm Retry (không cho phép khi BossAttempt = true).
        private void OnRetryClicked()
        {
            if (BossAttempt || (State != GameState.Victory && State != GameState.Defeat)) return;

            retryInputBlockedThroughFrame = Time.frameCount;
            ClearActiveProjectile();
            if (target != null)
            {
                target.enabled = false;
                target.ResetForNewRun();
                target.enabled = true;
            }
            ResetRunUiAndState();
            EnableInputForState();
        }

        // Đưa toàn bộ UI và biến đếm về trạng thái ban đầu trước khi ném dao đầu tiên.
        private void ResetRunUiAndState()
        {
            State = GameState.Ready;
            remainingKnives = config.RequiredKnifeCount;
            successfulThrowCount = 0;
            nextThrowTime = Time.unscaledTime;
            runStartedAt = 0f;
            runHasStarted = false;
            runResultPublished = false;
            if (knifePreview != null) knifePreview.gameObject.SetActive(true);
            knifeCounter.text = $"Dao còn: {remainingKnives}";
            successfulThrowCounter.text = $"Đã cắm: 0/{config.RequiredKnifeCount}";
            instructionText.text = "Chuột trái hoặc Space để ném dao.";
            victoryPanel.SetActive(false);
            defeatPanel.SetActive(false);
            resultPanel.SetActive(false);
            retryButton.interactable = false;
        }

        // Cập nhật text đếm số dao còn lại và số dao đã cắm.
        private void UpdateCounters()
        {
            knifeCounter.text = $"Dao còn: {remainingKnives}";
            successfulThrowCounter.text = $"Đã cắm: {successfulThrowCount}/{config.RequiredKnifeCount}";
        }

        // Bật nhận input ném dao và đăng ký sự kiện ThrowRequested khi lượt chơi chưa kết thúc.
        private void EnableInputForState()
        {
            if (input == null || State == GameState.Victory || State == GameState.Defeat) return;
            input.enabled = true;
            if (inputSubscribed) return;
            input.ThrowRequested += HandleThrowRequested;
            inputSubscribed = true;
        }

        // Hủy đăng ký sự kiện và tắt component input để tránh nhận lệnh ném ngoài ý muốn.
        private void DisableInput()
        {
            if (input == null) return;
            if (inputSubscribed)
            {
                input.ThrowRequested -= HandleThrowRequested;
                inputSubscribed = false;
            }
            input.enabled = false;
        }

        // Dừng và xóa dao đang bay dở (nếu có) khi tắt minigame hoặc chơi lại.
        private void ClearActiveProjectile()
        {
            if (activeProjectile == null) return;
            activeProjectile.StopFlight();
            Destroy(activeProjectile.gameObject);
            activeProjectile = null;
        }
    }
}
