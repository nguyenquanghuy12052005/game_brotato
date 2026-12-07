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
        public Text KnifeCounter => knifeCounter;
        public Text InstructionText => instructionText;
        public GameObject ResultPanel => resultPanel;
        public Button RetryButton => retryButton;
        public bool IsFoundationReady => config != null && config.IsValid &&
                                         target != null && target.IsConfigured &&
                                         throwOrigin != null && projectileRoot != null &&
                                         knifeCounter != null && instructionText != null &&
                                         resultPanel != null && retryButton != null;

        private void Awake()
        {
            State = GameState.Ready;
            if (!IsFoundationReady)
            {
                Debug.LogError("KnifeHitController: thiếu tham chiếu Inspector hoặc config không hợp lệ.", this);
                return;
            }

            knifeCounter.text = $"Dao còn lại: {config.RequiredKnifeCount}";
            instructionText.text = "Điều khiển: chuột trái hoặc Space (sắp có).";
            resultPanel.SetActive(false);
            retryButton.interactable = false;
        }
    }
}
