using System;
using UnityEngine;
using UnityEngine.UI;

namespace MiniGames.KnifeHit
{
    public sealed class KnifeHitController : MonoBehaviour
    {
        public enum GameState
        {
            Ready,
            Playing,
            Victory,
            Defeat
        }

        [Header("Module")]
        [SerializeField] private KnifeHitConfig config;
        [SerializeField] private KnifeHitTarget target;
        [SerializeField] private Transform throwOrigin;
        [SerializeField] private Transform projectileRoot;
        [SerializeField] private Transform knifePreview;
        [SerializeField] private KnifeHitInput input;
        [SerializeField] private KnifeHitProjectile projectilePrefab;

        [Header("UI")]
        [SerializeField] private Text knifeCounter;
        [SerializeField] private Text instructionText;
        [SerializeField] private GameObject resultPanel;
        [SerializeField] private Button retryButton;

        public GameState State { get; private set; } = GameState.Ready;
        public KnifeHitConfig Config => config;
        public KnifeHitTarget Target => target;
        public Transform ThrowOrigin => throwOrigin;
        public Transform ProjectileRoot => projectileRoot;
        public Transform KnifePreview => knifePreview;
        public KnifeHitInput Input => input;
        public KnifeHitProjectile ProjectilePrefab => projectilePrefab;
        public Text KnifeCounter => knifeCounter;
        public Text InstructionText => instructionText;
        public GameObject ResultPanel => resultPanel;
        public Button RetryButton => retryButton;
        public bool IsFoundationReady => config != null && config.IsValid &&
                                         target != null && target.IsConfigured &&
                                         throwOrigin != null && projectileRoot != null &&
                                         knifeCounter != null && instructionText != null &&
                                         resultPanel != null && retryButton != null;
        public bool IsCoreGameplayReady => IsFoundationReady && knifePreview != null &&
                                           input != null && projectilePrefab != null;

        private KnifeHitProjectile activeProjectile;
        private float nextThrowTime;
        private int remainingKnives;
        private bool inputSubscribed;

        public int RemainingKnives => remainingKnives;
        public event Action<KnifeHitThrowResult> ThrowResolved;

        private void Awake()
        {
            State = GameState.Ready;
            if (!IsFoundationReady)
            {
                Debug.LogError("KnifeHitController: thiếu tham chiếu Inspector hoặc config không hợp lệ.", this);
                return;
            }

            knifeCounter.text = $"Dao còn lại: {config.RequiredKnifeCount}";
            instructionText.text = "Điều khiển: chuột trái hoặc Space để ném dao.";
            resultPanel.SetActive(false);
            retryButton.interactable = false;
            remainingKnives = config.RequiredKnifeCount;
            nextThrowTime = Time.time;
        }

        private void OnEnable()
        {
            EnableInputForState();
        }

        private void OnDisable()
        {
            DisableInput();
            ClearActiveProjectile();
            if (knifePreview != null) knifePreview.gameObject.SetActive(true);
        }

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

        private void HandleThrowRequested()
        {
            if (!IsCoreGameplayReady || (State != GameState.Ready && State != GameState.Playing) ||
                activeProjectile != null || remainingKnives <= 0 || Time.time < nextThrowTime)
                return;

            State = GameState.Playing;
            nextThrowTime = Time.time + config.ThrowCooldown;
            knifePreview.gameObject.SetActive(false);

            Vector3 spawnPosition = throwOrigin.position;
            activeProjectile = Instantiate(projectilePrefab, spawnPosition, Quaternion.identity, projectileRoot);
            activeProjectile.Initialize(config.ProjectileSpeed);
        }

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
            knifeCounter.text = $"Dao còn lại: {remainingKnives}";
            bool completed = remainingKnives == 0;
            State = completed ? GameState.Victory : GameState.Playing;
            if (knifePreview != null) knifePreview.gameObject.SetActive(!completed);
            instructionText.text = completed ? "Hoàn thành!" : "Dao đã gắn. Ném tiếp!";
            if (completed) DisableInput();
            ThrowResolved?.Invoke(new KnifeHitThrowResult(KnifeHitOutcome.SuccessfulHit,
                projectileId, hit.Point, remainingKnives));
        }

        private void ResolveFailure(KnifeHitProjectile projectile, KnifeHitOutcome outcome,
            Vector2 contactPoint, string instruction)
        {
            if (projectile != activeProjectile) return;
            projectile.StopFlight();
            int projectileId = projectile.GetInstanceID();
            activeProjectile = null;
            State = GameState.Defeat;
            if (knifePreview != null) knifePreview.gameObject.SetActive(false);
            instructionText.text = instruction;
            DisableInput();
            Destroy(projectile.gameObject);
            ThrowResolved?.Invoke(new KnifeHitThrowResult(outcome, projectileId,
                contactPoint, remainingKnives));
        }

        private void EnableInputForState()
        {
            if (input == null || State == GameState.Victory || State == GameState.Defeat) return;
            input.enabled = true;
            if (inputSubscribed) return;
            input.ThrowRequested += HandleThrowRequested;
            inputSubscribed = true;
        }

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

        private void ClearActiveProjectile()
        {
            if (activeProjectile == null) return;
            activeProjectile.StopFlight();
            Destroy(activeProjectile.gameObject);
            activeProjectile = null;
        }
    }
}
