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
            nextThrowTime = Time.time;
        }

        private void OnEnable()
        {
            if (input == null) return;
            input.enabled = true;
            input.ThrowRequested += HandleThrowRequested;
        }

        private void OnDisable()
        {
            if (input != null)
            {
                input.ThrowRequested -= HandleThrowRequested;
                input.enabled = false;
            }
            ClearActiveProjectile();
            if (knifePreview != null) knifePreview.gameObject.SetActive(true);
        }

        private void HandleThrowRequested()
        {
            if (!IsCoreGameplayReady || (State != GameState.Ready && State != GameState.Playing) ||
                activeProjectile != null || Time.time < nextThrowTime)
                return;

            State = GameState.Playing;
            nextThrowTime = Time.time + config.ThrowCooldown;
            knifePreview.gameObject.SetActive(false);

            Vector3 spawnPosition = throwOrigin.position;
            activeProjectile = Instantiate(projectilePrefab, spawnPosition, Quaternion.identity, projectileRoot);
            activeProjectile.Finished += HandleProjectileFinished;

            float centerY = target.TargetRoot.position.y;
            float targetZoneY = centerY - config.TargetRadius;
            float upperBoundaryY = centerY + config.TargetRadius + 1f;
            activeProjectile.Initialize(config.ProjectileSpeed, targetZoneY, upperBoundaryY);
        }

        private void HandleProjectileFinished(KnifeHitProjectile projectile, KnifeHitProjectile.EndReason reason)
        {
            if (projectile != activeProjectile) return;
            projectile.Finished -= HandleProjectileFinished;
            activeProjectile = null;
            Destroy(projectile.gameObject);
            if (knifePreview != null && isActiveAndEnabled)
                knifePreview.gameObject.SetActive(true);
        }

        private void ClearActiveProjectile()
        {
            if (activeProjectile == null) return;
            activeProjectile.Finished -= HandleProjectileFinished;
            Destroy(activeProjectile.gameObject);
            activeProjectile = null;
        }
    }
}
