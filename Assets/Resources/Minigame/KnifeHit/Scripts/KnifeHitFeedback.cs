using System.Collections;
using UnityEngine;

namespace MiniGames.KnifeHit
{
    /// <summary>Presentation-only feedback. It observes gameplay results and never participates in collision.</summary>
    public sealed class KnifeHitFeedback : MonoBehaviour
    {
        [SerializeField] private KnifeHitController controller;
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private Transform feedbackRoot;
        [SerializeField] private AudioClip throwClip;
        [SerializeField] private AudioClip embedClip;
        [SerializeField] private AudioClip clashClip;
        [SerializeField] private AudioClip victoryClip;
        [SerializeField] private AudioClip defeatClip;

        private Coroutine resultAnimation;

        public KnifeHitController Controller => controller;
        public AudioSource Source => audioSource;
        public Transform FeedbackRoot => feedbackRoot;
        public bool IsConfigured => controller != null && audioSource != null && feedbackRoot != null;
        public bool HasCompleteAudioSet => throwClip != null && embedClip != null && clashClip != null &&
                                           victoryClip != null && defeatClip != null;

        private void Awake()
        {
            if (controller == null) controller = GetComponent<KnifeHitController>();
            if (audioSource == null) audioSource = GetComponent<AudioSource>();
        }

        private void OnEnable()
        {
            if (controller == null) return;
            controller.ThrowStarted += OnThrowStarted;
            controller.ThrowResolved += OnThrowResolved;
            controller.RunCompleted += OnRunCompleted;
        }

        private void OnDisable()
        {
            if (controller != null)
            {
                controller.ThrowStarted -= OnThrowStarted;
                controller.ThrowResolved -= OnThrowResolved;
                controller.RunCompleted -= OnRunCompleted;
            }
            if (resultAnimation != null) StopCoroutine(resultAnimation);
            resultAnimation = null;
            ClearEffects();
        }

        private void OnThrowStarted(Vector3 position)
        {
            Play(throwClip);
            Burst(position, new Color(1f, 0.78f, 0.32f), 5, 0.35f, 0.65f, 0.14f);
        }

        private void OnThrowResolved(KnifeHitThrowResult result)
        {
            Vector3 position = controller.Target != null
                ? controller.Target.transform.TransformPoint(result.TargetLocalContactPoint)
                : transform.position;
            if (result.Outcome == KnifeHitOutcome.SuccessfulHit)
            {
                Play(embedClip);
                Burst(position, new Color(1f, 0.82f, 0.38f), 9, 0.55f, 0.9f, 0.18f);
            }
            else
            {
                Play(clashClip);
                Burst(position, new Color(1f, 0.28f, 0.12f), 12, 0.75f, 1.2f, 0.22f);
            }
        }

        private void OnRunCompleted(KnifeHitRunResult result)
        {
            bool won = result.Outcome == KnifeHitRunOutcome.Victory;
            Play(won ? victoryClip : defeatClip);
            Transform panel = won ? controller.VictoryPanel.transform : controller.DefeatPanel.transform;
            panel.localScale = Vector3.one * 0.82f;
            if (resultAnimation != null) StopCoroutine(resultAnimation);
            resultAnimation = StartCoroutine(AnimateResult(panel));

            if (won && controller.Target != null)
                Burst(controller.Target.transform.position, new Color(0.76f, 0.43f, 0.19f), 22, 1.4f, 2.4f, 0.32f);
        }

        private IEnumerator AnimateResult(Transform panel)
        {
            const float duration = 0.24f;
            float elapsed = 0f;
            while (elapsed < duration && panel != null)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float eased = 1f - Mathf.Pow(1f - t, 3f);
                panel.localScale = Vector3.one * Mathf.Lerp(0.82f, 1f, eased);
                yield return null;
            }
            if (panel != null) panel.localScale = Vector3.one;
            resultAnimation = null;
        }

        private void Play(AudioClip clip)
        {
            if (clip != null && audioSource != null) audioSource.PlayOneShot(clip);
        }

        private void Burst(Vector3 position, Color color, int count, float speed, float size, float lifetime)
        {
            GameObject effect = new GameObject("KnifeHitBurst");
            effect.SetActive(false);
            if (feedbackRoot != null) effect.transform.SetParent(feedbackRoot, true);
            effect.transform.position = position;
            ParticleSystem particles = effect.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule main = particles.main;
            main.duration = lifetime;
            main.loop = false;
            main.playOnAwake = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(lifetime * 0.55f, lifetime);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.55f, speed);
            main.startSize = new ParticleSystem.MinMaxCurve(size * 0.55f, size);
            main.startColor = color;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = 0.12f;
            ParticleSystem.EmissionModule emission = particles.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });
            ParticleSystem.ShapeModule shape = particles.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.12f;
            ParticleSystemRenderer renderer = effect.GetComponent<ParticleSystemRenderer>();
            renderer.sortingOrder = 12;
            effect.SetActive(true);
            particles.Play();
            Destroy(effect, lifetime + 0.2f);
        }

        private void ClearEffects()
        {
            if (feedbackRoot == null) return;
            for (int i = feedbackRoot.childCount - 1; i >= 0; i--)
                Destroy(feedbackRoot.GetChild(i).gameObject);
        }
    }
}
