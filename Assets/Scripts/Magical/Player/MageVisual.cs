using UnityEngine;

// Cắt sprite sheet và phát hoạt ảnh đứng yên/chạy theo 4 hướng cho nhân vật Pháp sư.
// Gắn lên object hiển thị hình ảnh có SpriteRenderer và tham chiếu tới PlayerController.
[RequireComponent(typeof(SpriteRenderer))]
public sealed class MageVisual : MonoBehaviour
{
    [Header("Cấu hình sprite và hoạt ảnh")]
    [Tooltip("Texture sprite sheet kích thước 1664x640 gồm 13 cột x 4 hàng (mỗi ô 128x160).")]
    [SerializeField] private Texture2D characterSheet;
    [Tooltip("PlayerController cung cấp vector di chuyển để chọn hướng và trạng thái chạy.")]
    [SerializeField] private PlayerController controller;
    [Tooltip("Tốc độ phát hoạt ảnh bước chạy (khung hình mỗi giây).")]
    [SerializeField] private float framesPerSecond = 9f;

    private SpriteRenderer spriteRenderer;
    private Sprite[] frames;
    private int directionRow;
    private float animationTime;

    // Cắt trước toàn bộ 52 sprite (4 hướng x 13 cột) từ texture để chuyển khung hình nhanh trong Update.
    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        if (characterSheet == null || characterSheet.width != 1664 || characterSheet.height != 640)
        {
            Debug.LogError("Mage character sheet must be 13 x 4 cells of 128 x 160.", this);
            enabled = false;
            return;
        }

        frames = new Sprite[52];
        for (int row = 0; row < 4; row++)
            for (int column = 0; column < 13; column++)
                // NOTE: Tọa độ Rect của Sprite.Create tính Y từ đáy texture, nên đảo hàng bằng 640 - (row + 1) * 160.
                frames[row * 13 + column] = Sprite.Create(characterSheet,
                    new Rect(column * 128, 640 - (row + 1) * 160, 128, 160),
                    new Vector2(0.5f, 0.1f), 128f, 0, SpriteMeshType.FullRect);

        spriteRenderer.sprite = frames[0];
    }

    // Cập nhật hàng hướng (0: xuống, 1: trái, 2: phải, 3: lên) và khung chạy (cột 4..8) hoặc đứng yên (cột 0).
    private void Update()
    {
        if (controller == null || frames == null) return;
        Vector2 input = controller.MovementInput;
        bool moving = input.sqrMagnitude > 0.01f;
        if (moving)
        {
            if (Mathf.Abs(input.x) > Mathf.Abs(input.y)) directionRow = input.x < 0f ? 1 : 2;
            else directionRow = input.y > 0f ? 3 : 0;
            animationTime += Time.deltaTime;
        }
        else animationTime = 0f;

        int column = moving ? 4 + Mathf.FloorToInt(animationTime * framesPerSecond) % 5 : 0;
        spriteRenderer.sprite = frames[directionRow * 13 + column];
    }

    // Giải phóng các Sprite được tạo runtime bằng Sprite.Create khi hủy object.
    private void OnDestroy()
    {
        if (frames == null) return;
        foreach (Sprite frame in frames)
            if (frame != null) Destroy(frame);
    }
}
