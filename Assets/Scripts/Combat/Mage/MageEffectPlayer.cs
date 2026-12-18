using UnityEngine;

// Trình phát animation theo từng khung hình Sprite[] cho hiệu ứng Pháp sư, được khởi tạo động bởi MageEffectLibrary.Play.
public sealed class MageEffectPlayer : MonoBehaviour
{
    private SpriteRenderer spriteRenderer;
    private Sprite[] frames;
    private float fps;
    private float elapsed;
    private float animationElapsed;
    private float animationSpeed = 1f;
    private int frameLimit;
    private bool loop;
    private MageAim followingAim;
    private float followDistance;
    private float startScale, endScale, scaleDuration;

    // Bám theo hướng ngắm của MageAim ở khoảng cách cố định (dùng cho chiêu IceBreath).
    public void FollowAim(MageAim aim, float distance)
    {
        followingAim = aim;
        followDistance = distance;
        UpdateAimPosition();
    }

    // Phóng to hiệu ứng dần từ fromScale lên toScale trong khoảng thời gian duration.
    public void Grow(float fromScale, float toScale, float duration)
    {
        startScale = fromScale;
        endScale = toScale;
        scaleDuration = Mathf.Max(0.01f, duration);
        transform.localScale = Vector3.one * startScale;
    }

    // Điều chỉnh tốc độ phát khung hình animation (giới hạn tối thiểu 0.05 để tránh đứng hình).
    public void SetAnimationSpeed(float speed)
    {
        animationSpeed = Mathf.Max(0.05f, speed);
    }

    // Giới hạn số khung hình tối đa được phép phát nhằm cắt bớt phần đuôi animation nếu cần.
    public void SetFrameLimit(int count)
    {
        frameLimit = frames == null ? 0 : Mathf.Clamp(count, 1, frames.Length);
    }

    // Gán renderer, mảng khung hình, FPS và chế độ lặp trước khi bắt đầu phát.
    public void Initialize(SpriteRenderer renderer, Sprite[] animationFrames, float framesPerSecond, bool shouldLoop)
    {
        spriteRenderer = renderer;
        frames = animationFrames;
        frameLimit = frames.Length;
        fps = framesPerSecond;
        loop = shouldLoop;
        spriteRenderer.sprite = frames[0];
    }

    private void Update()
    {
        if (frames == null) return;
        // NOTE: Tách elapsed (đo tiến độ phóng to) khỏi animationElapsed (đo khung hình) để việc đổi tốc độ animation không làm lệch thời gian Grow.
        elapsed += Time.deltaTime;
        animationElapsed += Time.deltaTime * animationSpeed;
        if (followingAim != null) UpdateAimPosition();
        if (scaleDuration > 0f)
            transform.localScale = Vector3.one * Mathf.Lerp(startScale, endScale,
                Mathf.Clamp01(elapsed / scaleDuration));
        int frame = Mathf.FloorToInt(animationElapsed * fps);
        if (frame >= frameLimit)
        {
            if (!loop)
            {
                Destroy(gameObject);
                return;
            }
            frame %= frameLimit;
        }
        spriteRenderer.sprite = frames[frame];
    }

    // Cập nhật vị trí và góc xoay của hiệu ứng theo điểm cast và hướng ngắm hiện tại.
    private void UpdateAimPosition()
    {
        transform.position = followingAim.CastPoint + followingAim.Direction * followDistance;
        transform.rotation = Quaternion.Euler(0f, 0f,
            Mathf.Atan2(followingAim.Direction.y, followingAim.Direction.x) * Mathf.Rad2Deg);
    }
}
