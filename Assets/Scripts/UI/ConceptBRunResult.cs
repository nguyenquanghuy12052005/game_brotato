using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using static MainMenuController;

// Màn hình kết quả lượt chơi phong cách Concept B (GAME OVER, QUA MÀN, CHIẾN THẮNG).
// Được khởi tạo động trên Canvas ScreenSpaceOverlay khi kết thúc bản đồ hoặc kết thúc lượt chơi.
internal sealed class ConceptBRunResult : MonoBehaviour
{
    // ======================== Trạng thái & Khởi tạo tĩnh ========================
    private static readonly Color Ink = new Color32(255, 242, 220, 255);
    private Font font;
    private RectTransform stage;
    private EventSystem input;
    private GameObject previousSelection;
    private bool ownsInput;
    private bool submitted;

    // Tạo GameObject Canvas mới trong scene chỉ định và dựng toàn bộ giao diện kết quả cùng các nút hành động.
    internal static ConceptBRunResult Show(Scene scene, GameManager.GameState result, WaveManager waves,
        Action primary, Action returnToLobby)
    {
        var root = new GameObject("Kết quả · Concept B", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster));
        SceneManager.MoveGameObjectToScene(root, scene);
        var view = root.AddComponent<ConceptBRunResult>();
        view.Build(result, waves, primary, returnToLobby);
        return view;
    }

    // ======================== Dựng giao diện & Điều hướng ========================
    // Dựng bố cục 16:9, minh họa bản đồ hiện tại/kế tiếp, thông tin tiến độ và thiết lập điều hướng bàn phím/chuột.
    private void Build(GameManager.GameState result, WaveManager waves, Action primary, Action returnToLobby)
    {
        var canvas = GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 200;
        font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        var backdrop = Box(transform, "Nền kết quả", 0, 0, 0, 0, new Color32(24, 16, 25, 255));
        backdrop.rectTransform.anchorMax = Vector2.one;
        backdrop.rectTransform.anchorMin = Vector2.zero;
        backdrop.rectTransform.offsetMin = backdrop.rectTransform.offsetMax = Vector2.zero;
        backdrop.raycastTarget = true;
        stage = Rect("Khung 16:9", transform, 0, 0, 1920, 1080);
        stage.anchorMin = stage.anchorMax = stage.pivot = new Vector2(.5f, .5f);
        stage.anchoredPosition = Vector2.zero;
        FitStage();

        bool defeated = result == GameManager.GameState.GameOver;
        bool mapCleared = result == GameManager.GameState.MapClear;
        string currentMap = waves.CurrentBiomeName ?? BalancingRunSave.MapName(waves.CurrentMapNumber - 1);
        string displayMap = mapCleared ? waves.NextBiomeName ?? currentMap : currentMap;
        DrawConceptBStage(stage, displayMap);

        Color accent = defeated ? new Color32(255, 149, 119, 255) : new Color32(255, 208, 116, 255);
        string title = defeated ? "GAME OVER" : mapCleared ? "QUA MÀN" : "CHIẾN THẮNG";
        string category = mapCleared ? "HÀNH TRÌNH TIẾP DIỄN" : "KẾT QUẢ HÀNH TRÌNH";
        string stageLabel = waves.StageLabel.Replace("Phase ", "Giai đoạn ").Replace("Wave ", "Đợt ");
        string detail = defeated ? $"{currentMap} · Bản đồ {waves.CurrentMapNumber}/{waves.TotalMaps} · {stageLabel}"
            : mapCleared ? $"Đã hoàn thành {currentMap} · {waves.CurrentMapNumber}/{waves.TotalMaps} bản đồ"
            : $"Đã hoàn thành {waves.TotalMaps}/{waves.TotalMaps} bản đồ";
        string caption = mapCleared ? $"Bản đồ kế tiếp · {displayMap}" : $"Bản đồ dừng chân · {displayMap}";
        if (result == GameManager.GameState.Victory) caption = $"Bản đồ cuối · {displayMap}";

        Write(category, 30, 148, 672, 950, 52, accent, FontStyle.Bold);
        var headline = Write(title, 134, 94, 709, 1160, 171, accent, FontStyle.BoldAndItalic);
        headline.horizontalOverflow = HorizontalWrapMode.Overflow;
        var shadow = headline.gameObject.AddComponent<Shadow>();
        shadow.effectColor = defeated ? new Color32(111, 40, 44, 255) : new Color32(153, 76, 34, 255);
        shadow.effectDistance = new Vector2(0, -6);
        Write(detail, 32, 100, 887, 1130, 49, Ink);
        Write(caption, 25, 1292, 891, 530, 42, Ink, FontStyle.Bold, TextAnchor.MiddleCenter);

        var first = Command(defeated ? "Chơi lại" : mapCleared ? "Tiếp tục" : "Về sảnh", 96, 315, accent, true, primary);
        if (returnToLobby != null)
        {
            var second = Command("Về sảnh", 431, 247, new Color32(112, 84, 113, 255), false, returnToLobby);
            first.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnRight = second };
            second.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnLeft = first };
        }

        // NOTE: Nếu scene chưa có EventSystem, tạo tạm EventSystem cục bộ (ownsInput = true) để không làm mất focus của scene khác khi đóng.
        input = EventSystem.current;
        if (input == null)
        {
            var inputRoot = new GameObject("Điều khiển kết quả", typeof(EventSystem), typeof(InputSystemUIInputModule));
            inputRoot.transform.SetParent(transform, false);
            input = inputRoot.GetComponent<EventSystem>();
            input.firstSelectedGameObject = first.gameObject;
            ownsInput = true;
        }
        else previousSelection = input.currentSelectedGameObject;
        input.SetSelectedGameObject(first.gameObject);
    }

    // ======================== Unity Lifecycle & Helpers ========================
    // Đóng màn hình kết quả, trả lại focus trước đó cho EventSystem nếu không tự tạo mới, rồi hủy object.
    internal void Close()
    {
        if (!ownsInput && input != null) input.SetSelectedGameObject(previousSelection);
        gameObject.SetActive(false);
        Destroy(gameObject);
    }

    private void LateUpdate() => FitStage();

    // Co giãn khung 1920x1080 vừa khít màn hình hiện tại theo cạnh nhỏ hơn để giữ nguyên tỉ lệ 16:9.
    private void FitStage()
    {
        float scale = Mathf.Min(Screen.width / 1920f, Screen.height / 1080f);
        stage.localScale = Vector3.one * scale;
    }

    // Tạo một nút bấm phong cách Concept B (dùng MainMenuHomeButton) kèm viền focus và chặn bấm nhiều lần.
    private MainMenuHomeButton Command(string label, int x, int width, Color tint, bool primary, Action activate)
    {
        var hit = Box(stage, label, x, 965, width, 75, Color.clear);
        hit.raycastTarget = true;
        var face = Picture(hit.transform, "Mặt nút", "Home/ResultCommand", 0, 0, width, 75);
        face.rectTransform.anchorMin = face.rectTransform.anchorMax = face.rectTransform.pivot = new Vector2(.5f, .5f);
        face.rectTransform.anchoredPosition = Vector2.zero;
        face.color = tint;
        Write(label, 34, 0, 0, width, 67, primary ? new Color32(48, 24, 30, 255) : Ink,
            FontStyle.Bold, TextAnchor.MiddleCenter, face.transform);

        var outline = face.gameObject.AddComponent<Outline>();
        outline.effectDistance = new Vector2(3, -3);
        outline.effectColor = Ink;
        outline.enabled = false;

        var button = hit.gameObject.AddComponent<MainMenuHomeButton>();
        button.targetGraphic = face;
        button.FocusOutline = outline;
        button.MotionEnabled = PlayerPrefs.GetInt("Brotato.MainMenu.Motion", 1) == 1;
        var colors = button.colors;
        colors.normalColor = new Color(.87f, .87f, .87f);
        colors.selectedColor = colors.highlightedColor = Color.white;
        colors.colorMultiplier = 1.15f;
        button.colors = colors;
        button.onClick.AddListener(() =>
        {
            // NOTE: Cờ submitted đảm bảo callback chuyển cảnh chỉ chạy đúng 1 lần dù người chơi bấm liên tiếp.
            if (submitted) return;
            submitted = true;
            activate();
        });
        return button;
    }

    private Text Write(string value, int size, float x, float y, float width, float height, Color color,
        FontStyle style = FontStyle.Normal, TextAnchor alignment = TextAnchor.UpperLeft, Transform parent = null)
    {
        var text = Rect(value, parent != null ? parent : stage, x, y, width, height).gameObject.AddComponent<Text>();
        text.text = value;
        text.font = font;
        text.fontSize = size;
        text.fontStyle = style;
        text.color = color;
        text.alignment = alignment;
        text.raycastTarget = false;
        return text;
    }
}
