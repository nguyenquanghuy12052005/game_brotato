using System.Collections.Generic;
using UnityEngine;

namespace MiniGames.KnifeHit
{
    // Quản lý bia gỗ xoay tròn, danh sách dao đã cắm và kiểm tra va chạm sweep theo từng substep.
    // Gắn lên object bia mục tiêu trong minigame Knife Hit.
    public sealed class KnifeHitTarget : MonoBehaviour
    {
        // ======================== Cấu hình Inspector ========================

        private const int MaximumSweepSubsteps = 2048;

        [Header("Tham chiếu bia")]
        [Tooltip("Transform gốc xoay tròn của bia gỗ (chứa hình ảnh bia và các dao đã cắm).")]
        [SerializeField] private Transform targetRoot;
        [Tooltip("SpriteRenderer hiển thị hình ảnh bia gỗ.")]
        [SerializeField] private SpriteRenderer targetVisual;
        [Tooltip("Transform cha chứa toàn bộ các dao đang cắm trên bia.")]
        [SerializeField] private Transform embeddedKnives;
        [Tooltip("Asset cấu hình bán kính bia, tốc độ xoay, ngưỡng sweep và tỉ lệ dao cắm.")]
        [SerializeField] private KnifeHitConfig config;

        // ======================== Trạng thái Runtime & Thuộc tính ========================

        private readonly List<Transform> embeddedKnifeObjects = new List<Transform>();
        private readonly List<Transform> initialEmbeddedKnives = new List<Transform>();
        private Quaternion initialRootLocalRotation;
        private Vector3 previousRootPosition;
        private Vector3 currentRootPosition;
        private Quaternion previousRootRotation;
        private Quaternion currentRootRotation;
        private float rotationStepDegrees;
        private bool poseInitialized;
        private bool hasLastAttachment;
        private Vector3 lastAttachmentWorldPoint;

        public Transform TargetRoot => targetRoot;
        public SpriteRenderer TargetVisual => targetVisual;
        public Transform EmbeddedKnives => embeddedKnives;
        public KnifeHitConfig Config => config;
        public int EmbeddedKnifeCount => embeddedKnifeObjects.Count;
        public bool IsConfigured => targetRoot != null && targetVisual != null &&
                                    embeddedKnives != null && config != null && config.IsValid;

        // ======================== Unity Lifecycle ========================

        private void Awake()
        {
            RefreshEmbeddedKnives();
            initialRootLocalRotation = targetRoot.localRotation;
            initialEmbeddedKnives.Clear();
            for (int i = 0; i < embeddedKnifeObjects.Count && i < config.InitialEmbeddedKnifeCount; i++)
                initialEmbeddedKnives.Add(embeddedKnifeObjects[i]);
            CaptureCurrentPose();
        }

        private void OnEnable()
        {
            rotationStepDegrees = 0f;
            CaptureCurrentPose();
        }

        // NOTE: Lưu lại pose trước khi xoay bằng Time.unscaledDeltaTime để LateUpdate nội suy chính xác giữa hai frame.
        private void Update()
        {
            if (targetRoot == null || config == null || !config.IsValid) return;

            CaptureCurrentPose();
            rotationStepDegrees = config.RotationSpeedDegreesPerSecond * Time.unscaledDeltaTime;
            targetRoot.Rotate(0f, 0f, rotationStepDegrees, Space.Self);
            currentRootPosition = targetRoot.position;
            currentRootRotation = targetRoot.rotation;
        }

        // ======================== Kiểm tra va chạm & Gắn dao ========================

        // Chia nhỏ bước chuyển động (substep) dựa trên quãng đường và góc xoay để tìm va chạm đầu tiên theo thời gian.
        // Kiểm tra song song mũi dao chạm vòng tròn bia và toàn bộ 3 phần dao bay va chạm các dao đã cắm.
        public bool TryFindFirstHit(KnifeHitProjectile projectile, out KnifeHitCollision.SweepHit hit)
        {
            hit = default;
            if (!IsConfigured || projectile == null || !projectile.IsFlying || !projectile.HasBladeShape)
                return false;

            List<KnifeHitCollision.BladeSegment> obstacles = GetEmbeddedBladeSegments();
            KnifeHitCollision.BladeSegment first = ToTargetLocal(projectile.GetWorldBladeAt(0f), 0f);
            KnifeHitCollision.BladeSegment last = ToTargetLocal(projectile.GetWorldBladeAt(1f), 1f);

            float angleDelta = Mathf.Abs(rotationStepDegrees) * Mathf.Deg2Rad;
            float reach = Mathf.Max(config.TargetRadius, first.Base.magnitude, first.Tip.magnitude,
                last.Base.magnitude, last.Tip.magnitude);
            float pathBound = Mathf.Max(Vector2.Distance(first.Base, last.Base),
                Vector2.Distance(first.Tip, last.Tip)) + angleDelta * reach;
            float distanceStep = Mathf.Max(0.001f, config.CollisionSweepStepDistance);
            float angleStep = Mathf.Max(0.001f, config.CollisionAngleThreshold);
            int distanceSteps = Mathf.CeilToInt(pathBound / distanceStep);
            int angularSteps = Mathf.CeilToInt(angleDelta / angleStep);
            // NOTE: Giới hạn số substep tối đa (MaximumSweepSubsteps) để tránh treo frame khi tốc độ xoay hoặc bay quá lớn.
            int substeps = Mathf.Clamp(Mathf.Max(1, Mathf.Max(distanceSteps, angularSteps)), 1,
                MaximumSweepSubsteps);

            for (int step = 0; step < substeps; step++)
            {
                float startTime = (float)step / substeps;
                float endTime = (float)(step + 1) / substeps;

                bool hasCandidate = false;
                KnifeHitCollision.SweepHit candidate = default;
                Vector2 previousTip = WorldPointToTargetLocal(projectile.GetWorldTipAt(startTime), startTime);
                Vector2 currentTip = WorldPointToTargetLocal(projectile.GetWorldTipAt(endTime), endTime);
                if (KnifeHitCollision.TrySegmentCircle(previousTip, currentTip,
                        config.TargetRadius, out float woodTime, out Vector2 woodPoint, out Vector2 woodNormal))
                {
                    candidate = new KnifeHitCollision.SweepHit
                    {
                        Kind = KnifeHitCollision.HitKind.Target,
                        Time = Mathf.Lerp(startTime, endTime, woodTime),
                        Point = woodPoint,
                        Normal = woodNormal,
                        EmbeddedKnifeIndex = -1
                    };
                    hasCandidate = true;
                }

                for (int partIndex = 0; partIndex < projectile.BladeShape.PartCount; partIndex++)
                {
                    KnifeHitCollision.BladeSegment movingStart = ToTargetLocal(
                        projectile.GetWorldBladePartAt(partIndex, startTime), startTime);
                    KnifeHitCollision.BladeSegment movingEnd = ToTargetLocal(
                        projectile.GetWorldBladePartAt(partIndex, endTime), endTime);
                    for (int obstacleIndex = 0; obstacleIndex < obstacles.Count; obstacleIndex++)
                    {
                        if (!KnifeHitCollision.TrySweptBladeAgainstStaticBlade(movingStart, movingEnd,
                                obstacles[obstacleIndex], config.CollisionDistancePadding,
                                out float knifeTime, out Vector2 knifePoint))
                            continue;

                        float globalTime = Mathf.Lerp(startTime, endTime, knifeTime);
                        // NOTE: Nếu đã có va chạm bia hoặc dao khác xảy ra sớm hơn (globalTime >= candidate.Time), bỏ qua ứng viên muộn hơn.
                        if (hasCandidate && globalTime >= candidate.Time) continue;
                        candidate = new KnifeHitCollision.SweepHit
                        {
                            Kind = KnifeHitCollision.HitKind.EmbeddedKnife,
                            Time = globalTime,
                            Point = knifePoint,
                            Normal = Vector2.zero,
                            EmbeddedKnifeIndex = obstacleIndex
                        };
                        hasCandidate = true;
                    }
                }

                if (!hasCandidate) continue;
                hit = candidate;
                return true;
            }

            return false;
        }

        // Gắn dao bay thành công vào dưới embeddedKnives, bù scale của targetRoot để giữ nguyên kích thước chuẩn.
        public bool TryAttachProjectile(KnifeHitProjectile projectile,
            KnifeHitCollision.SweepHit hit, out string failureReason)
        {
            failureReason = null;
            if (projectile == null || !projectile.IsFlying || hit.Kind != KnifeHitCollision.HitKind.Target)
            {
                failureReason = "Projectile or target contact is no longer valid.";
                return false;
            }
            if (!embeddedKnives.IsChildOf(targetRoot))
            {
                failureReason = "EmbeddedKnives must remain under TargetRoot.";
                return false;
            }
            if (!projectile.StopFlight())
            {
                failureReason = "Projectile flight has already ended.";
                return false;
            }

            KnifeHitCollision.BladeShape shape = projectile.BladeShape;
            Quaternion hitRootRotation = RotationAt(hit.Time);
            Quaternion relativeRotation = Quaternion.Inverse(hitRootRotation) * projectile.WorldRotation;
            // NOTE: Chia cho lossyScale của targetRoot để dao con giữ đúng kích thước EmbeddedKnifeScale dù bia có bị scale.
            Vector3 rootScale = targetRoot.lossyScale;
            Vector3 localScale = new Vector3(
                config.EmbeddedKnifeScale / Mathf.Max(0.0001f, Mathf.Abs(rootScale.x)),
                config.EmbeddedKnifeScale / Mathf.Max(0.0001f, Mathf.Abs(rootScale.y)),
                projectile.transform.lossyScale.z / Mathf.Max(0.0001f, Mathf.Abs(rootScale.z)));

            Vector2 normal = hit.Normal.sqrMagnitude > 0.000001f ? hit.Normal.normalized : Vector2.up;
            Vector2 embeddedTip = hit.Point - normal * config.KnifeEmbedDepth;
            Vector2 rootLocalOrigin = KnifeHitCollision.CalculateAttachmentOrigin(
                hit.Point, normal, config.KnifeEmbedDepth, shape.TipOffset,
                new Vector2(localScale.x, localScale.y), relativeRotation);

            projectile.transform.SetParent(embeddedKnives, false);
            projectile.transform.localPosition = TargetLocalPointToEmbeddedLocal(rootLocalOrigin);
            Quaternion currentRootRotation = targetRoot.rotation;
            Quaternion desiredWorldRotation = currentRootRotation * relativeRotation;
            projectile.transform.localRotation = Quaternion.Inverse(embeddedKnives.rotation) * desiredWorldRotation;
            projectile.transform.localScale = localScale;
            projectile.name = MakeUniqueEmbeddedName();

            if (!RegisterEmbeddedKnife(projectile.transform))
            {
                failureReason = "Attached knife could not be registered exactly once.";
                return false;
            }

            lastAttachmentWorldPoint = targetRoot.TransformPoint(embeddedTip);
            hasLastAttachment = true;
            CaptureCurrentPose();
            return true;
        }

        // ======================== Quản lý lượt chơi & Dao đã cắm ========================

        // Đăng ký một dao đã cắm hợp lệ vào danh sách theo dõi va chạm (tránh trùng lặp).
        public bool RegisterEmbeddedKnife(Transform knife)
        {
            if (knife == null || embeddedKnives == null || !knife.IsChildOf(embeddedKnives) ||
                embeddedKnifeObjects.Contains(knife))
                return false;

            SpriteRenderer renderer = knife.GetComponent<SpriteRenderer>();
            if (renderer == null || renderer.sprite == null) return false;
            embeddedKnifeObjects.Add(knife);
            return true;
        }

        // Reset bia về trạng thái đầu lượt: giữ lại dao cắm sẵn ban đầu và hủy các dao người chơi ném thêm.
        public void ResetForNewRun()
        {
            if (targetRoot == null || embeddedKnives == null) return;

            for (int i = embeddedKnives.childCount - 1; i >= 0; i--)
            {
                Transform child = embeddedKnives.GetChild(i);
                bool isInitial = initialEmbeddedKnives.Contains(child);
                if (isInitial) continue;

                child.gameObject.SetActive(false);
                child.SetParent(null, false);
                Destroy(child.gameObject);
            }

            embeddedKnifeObjects.Clear();
            foreach (Transform knife in initialEmbeddedKnives)
            {
                if (knife == null || !knife.IsChildOf(embeddedKnives)) continue;
                SpriteRenderer renderer = knife.GetComponent<SpriteRenderer>();
                if (renderer != null && renderer.sprite != null) embeddedKnifeObjects.Add(knife);
            }

            targetRoot.localRotation = initialRootLocalRotation;
            rotationStepDegrees = 0f;
            hasLastAttachment = false;
            lastAttachmentWorldPoint = Vector3.zero;
            poseInitialized = false;
            CaptureCurrentPose();
        }

        // Kiểm tra mũi dao đã bay vượt quá biên trên của bia (+1 đơn vị đệm) để xử lý thua trượt mục tiêu.
        public bool IsBeyondUpperBoundary(KnifeHitProjectile projectile)
        {
            if (projectile == null) return false;
            float upperY = targetRoot.position.y + config.TargetRadius + 1f;
            return projectile.GetWorldTipAt(1f).y > upperY;
        }

        // ======================== Chuyển đổi tọa độ & Helpers ========================

        // Thu thập toàn bộ các đoạn BladeSegment của những dao đang cắm, quy đổi về không gian local của targetRoot.
        private List<KnifeHitCollision.BladeSegment> GetEmbeddedBladeSegments()
        {
            RefreshEmbeddedKnives();
            var segments = new List<KnifeHitCollision.BladeSegment>(embeddedKnifeObjects.Count);
            foreach (Transform knife in embeddedKnifeObjects)
            {
                if (knife == null || !knife.gameObject.activeInHierarchy) continue;
                SpriteRenderer renderer = knife.GetComponent<SpriteRenderer>();
                if (renderer == null || !renderer.enabled || renderer.sprite == null) continue;

                KnifeHitCollision.BladeShape shape = KnifeHitCollision.BladeShape.FromSprite(renderer.sprite);
                for (int partIndex = 0; partIndex < shape.PartCount; partIndex++)
                {
                    KnifeHitCollision.BladeSegment part = shape.GetPart(partIndex);
                    Vector3 partBaseWorld = knife.TransformPoint(part.Base);
                    Vector3 partTipWorld = knife.TransformPoint(part.Tip);
                    Vector2 partBaseLocal = CurrentWorldPointToTargetLocal(partBaseWorld);
                    Vector2 partTipLocal = CurrentWorldPointToTargetLocal(partTipWorld);
                    Vector3 radiusX = knife.TransformVector(new Vector3(part.Radius, 0f, 0f));
                    Vector3 radiusY = knife.TransformVector(new Vector3(0f, part.Radius, 0f));
                    float radiusScale = Mathf.Max(CurrentWorldVectorToTargetLocal(radiusX).magnitude,
                        CurrentWorldVectorToTargetLocal(radiusY).magnitude);
                    segments.Add(new KnifeHitCollision.BladeSegment(partBaseLocal, partTipLocal,
                        radiusScale));
                }
            }
            return segments;
        }

        // Quy đổi một BladeSegment từ world space về targetRoot local space tại thời điểm nội suy time trong [0, 1].
        private KnifeHitCollision.BladeSegment ToTargetLocal(KnifeHitCollision.BladeSegment world, float time)
        {
            Vector2 basePoint = WorldPointToTargetLocal(world.Base, time);
            Vector2 tipPoint = WorldPointToTargetLocal(world.Tip, time);
            Vector3 targetScale = targetRoot.lossyScale;
            float minimumScale = Mathf.Max(0.0001f,
                Mathf.Min(Mathf.Abs(targetScale.x), Mathf.Abs(targetScale.y)));
            return new KnifeHitCollision.BladeSegment(basePoint, tipPoint, world.Radius / minimumScale);
        }

        private Vector2 WorldPointToTargetLocal(Vector2 worldPoint, float time) =>
            WorldPointToTargetLocal(new Vector3(worldPoint.x, worldPoint.y, targetRoot.position.z), time);

        private Vector2 WorldPointToTargetLocal(Vector3 worldPoint, float time)
        {
            Vector3 local = Quaternion.Inverse(RotationAt(time)) *
                            (worldPoint - Vector3.Lerp(previousRootPosition, currentRootPosition, time));
            Vector3 scale = targetRoot.lossyScale;
            local.x /= Mathf.Max(0.0001f, Mathf.Abs(scale.x));
            local.y /= Mathf.Max(0.0001f, Mathf.Abs(scale.y));
            return new Vector2(local.x, local.y);
        }

        private Vector2 WorldVectorToTargetLocal(Vector3 worldVector, float time)
        {
            Vector3 local = Quaternion.Inverse(RotationAt(time)) * worldVector;
            Vector3 scale = targetRoot.lossyScale;
            local.x /= Mathf.Max(0.0001f, Mathf.Abs(scale.x));
            local.y /= Mathf.Max(0.0001f, Mathf.Abs(scale.y));
            return new Vector2(local.x, local.y);
        }

        private Vector2 CurrentWorldPointToTargetLocal(Vector3 worldPoint) =>
            targetRoot.InverseTransformPoint(worldPoint);

        private Vector2 CurrentWorldVectorToTargetLocal(Vector3 worldVector) =>
            targetRoot.InverseTransformVector(worldVector);

        private Vector2 TargetLocalPointToEmbeddedLocal(Vector2 targetLocalPoint)
        {
            Vector3 world = targetRoot.TransformPoint(targetLocalPoint);
            return embeddedKnives.InverseTransformPoint(world);
        }

        private Quaternion RotationAt(float time) =>
            previousRootRotation * Quaternion.AngleAxis(rotationStepDegrees * Mathf.Clamp01(time), Vector3.forward);

        // Đồng bộ lại danh sách embeddedKnifeObjects với các child hợp lệ hiện có dưới embeddedKnives.
        private void RefreshEmbeddedKnives()
        {
            if (embeddedKnives == null) return;
            for (int i = embeddedKnifeObjects.Count - 1; i >= 0; i--)
                if (embeddedKnifeObjects[i] == null || !embeddedKnifeObjects[i].IsChildOf(embeddedKnives))
                    embeddedKnifeObjects.RemoveAt(i);

            for (int i = 0; i < embeddedKnives.childCount; i++)
            {
                Transform child = embeddedKnives.GetChild(i);
                if (embeddedKnifeObjects.Contains(child)) continue;
                SpriteRenderer renderer = child.GetComponent<SpriteRenderer>();
                if (renderer != null && renderer.sprite != null) embeddedKnifeObjects.Add(child);
            }
        }

        private string MakeUniqueEmbeddedName()
        {
            int suffix = 1;
            while (embeddedKnives.Find($"EmbeddedKnife_{suffix:00}") != null) suffix++;
            return $"EmbeddedKnife_{suffix:00}";
        }

        // Lưu pose (vị trí và góc xoay) của frame trước và hiện tại để phục vụ nội suy sweep giữa hai frame.
        private void CaptureCurrentPose()
        {
            if (targetRoot == null) return;
            Vector3 position = targetRoot.position;
            Quaternion rotation = targetRoot.rotation;
            if (!poseInitialized)
            {
                previousRootPosition = position;
                previousRootRotation = rotation;
                poseInitialized = true;
            }
            else
            {
                previousRootPosition = currentRootPosition;
                previousRootRotation = currentRootRotation;
            }
            currentRootPosition = position;
            currentRootRotation = rotation;
        }

#if UNITY_EDITOR
        private void OnDrawGizmosSelected()
        {
            if (targetRoot == null || config == null) return;
            Gizmos.color = Color.green;
            Gizmos.DrawWireSphere(targetRoot.position, config.TargetRadius * targetRoot.lossyScale.x);
            if (hasLastAttachment)
            {
                Gizmos.color = Color.magenta;
                Gizmos.DrawWireSphere(lastAttachmentWorldPoint, 0.035f);
            }
            Gizmos.color = Color.red;
            foreach (Transform knife in embeddedKnifeObjects)
            {
                if (knife == null) continue;
                SpriteRenderer renderer = knife.GetComponent<SpriteRenderer>();
                if (renderer == null || renderer.sprite == null) continue;
                KnifeHitCollision.BladeShape shape = KnifeHitCollision.BladeShape.FromSprite(renderer.sprite);
                for (int partIndex = 0; partIndex < shape.PartCount; partIndex++)
                {
                    KnifeHitCollision.BladeSegment part = shape.GetPart(partIndex);
                    Gizmos.DrawLine(knife.TransformPoint(part.Base), knife.TransformPoint(part.Tip));
                }
            }
        }
#endif
    }
}
