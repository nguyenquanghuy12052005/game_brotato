using UnityEngine;

namespace MiniGames.KnifeHit
{
    public sealed class KnifeHitTarget : MonoBehaviour
    {
        [SerializeField] private Transform targetRoot;
        [SerializeField] private SpriteRenderer targetVisual;
        [SerializeField] private Transform embeddedKnives;
        [SerializeField] private KnifeHitConfig config;

        public Transform TargetRoot => targetRoot;
        public SpriteRenderer TargetVisual => targetVisual;
        public Transform EmbeddedKnives => embeddedKnives;
        public KnifeHitConfig Config => config;
        public bool IsConfigured => targetRoot != null && targetVisual != null &&
                                    embeddedKnives != null && config != null && config.IsValid;
    }
}
