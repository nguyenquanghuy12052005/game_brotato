using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Phần mở rộng (partial) của MainMenuController hiển thị màn hình tải Concept B và nạp scene gameplay bất đồng bộ.
public sealed partial class MainMenuController
{
    private const float LoadingBarWidth = 1620f;

    // Dựng giao diện màn hình tải theo map đích, khóa input menu và cập nhật thanh tiến độ cho đến khi scene sẵn sàng.
    private IEnumerator LoadWithConceptBScreen(bool resume, string mapName)
    {
        var screen = Box(frame, "Màn tải Concept B", 0, 0, 1920, 1080, Deep);
        screen.raycastTarget = true;
        DiscardModal();
        eventSystem.SetSelectedGameObject(null);
        foreach (var button in homeButtons) button.interactable = false;

        var root = screen.transform;
        DrawConceptBStage(root, mapName);

        Label(root, resume ? "CHƠI TIẾP" : "HÀNH TRÌNH MỚI", 30, 148, 672, 660, 52, Gold, true);
        var title = Label(root, mapName.ToUpperInvariant(), 144, 94, 709, 1110, 171, ColorOf("#FFF0C0"), true);
        title.fontStyle = FontStyle.BoldAndItalic;
        var titleShadow = title.gameObject.AddComponent<Shadow>();
        titleShadow.effectColor = ColorOf("#AA562A");
        titleShadow.effectDistance = new Vector2(0, -6);
        var status = Label(root, resume ? "Đang mở điểm lưu ở đầu bản đồ…" : "Đang chuẩn bị bản đồ đầu tiên…",
            32, 100, 887, 1060, 54, Ink);
        Label(root, "Điểm đến", 25, 1292, 891, 530, 42, Gold, true, TextAnchor.MiddleCenter);

        Box(root, "Rãnh tiến độ", 96, 978, LoadingBarWidth, 16, ColorOf("#57404A"));
        var bar = Picture(root, "Tiến độ tải", "Home/LoadingStripe", 96, 978, 0, 16);
        var percent = Label(root, "0%", 34, 1733, 953, 90, 64, Gold, true, TextAnchor.MiddleRight);

        // Present the loading screen before starting the asynchronous scene request.
        yield return null;
        AsyncOperation operation = SceneManager.LoadSceneAsync(gameplayScene);
        operation.allowSceneActivation = false;
        try
        {
            // NOTE: Unity giữ LoadSceneAsync tối đa ở 0.9 khi allowSceneActivation = false, nên chia cho 0.9 để hiển thị đủ 0%–100%.
            while (operation.progress < .9f)
            {
                SetLoadingProgress(bar, percent, operation.progress / .9f);
                yield return null;
            }
            SetLoadingProgress(bar, percent, 1f);
            status.text = "Đang vào chiến trường…";
            yield return null;
        }
        finally
        {
            operation.allowSceneActivation = true;
        }
    }

    // Vẽ các lớp ảnh nền chiến trường, ảnh map đích, khung overlay và logo cho màn hình tải.
    internal static void DrawConceptBStage(Transform root, string mapName)
    {
        Picture(root, "Chiến trường", "Home/Battlefield", 0, 0, 1920, 1080);
        Picture(root, "Ảnh bản đồ", "Maps/" + mapName.ToLowerInvariant(), 1292, 662, 530, 263);
        Picture(root, "Lớp màu và khung bản đồ", "Home/LoadingOverlay", 0, 0, 1920, 1080);
        Picture(root, "Logo BROTATO 2D", "Home/Logo", 1215, 38, 630, 255);
    }

    // Co giãn chiều rộng thanh tiến độ và lặp họa tiết sọc chéo (uvRect) tỷ lệ theo chiều dài hiện tại.
    private static void SetLoadingProgress(RawImage fill, Text percent, float progress)
    {
        float width = Mathf.Clamp01(progress) * LoadingBarWidth;
        fill.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width);
        fill.uvRect = new UnityEngine.Rect(0, 0, width / 36f, 1f);
        percent.text = Mathf.FloorToInt(Mathf.Clamp01(progress) * 100f) + "%";
    }
}
