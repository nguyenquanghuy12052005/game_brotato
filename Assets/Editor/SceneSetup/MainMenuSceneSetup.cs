using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Công cụ Editor quản lý scene MainMenu.unity: tự động ép Play từ MainMenu khi mở BalancingTest và tạo mới scene MainMenu.
public static class MainMenuSceneSetup
{
    // ======================== Điều hướng Scene khi bấm Play ========================

    public const string ScenePath = "Assets/Scenes/Main/MainMenu.unity";
    private const string BalancingScenePath = "Assets/Scenes/Main/BalancingTest.unity";
    private const string PreviousStartScene = "Brotato.MainMenu.PreviousPlayStart";

    // Tự động theo dõi chuyển scene trong Edit Mode để cập nhật playModeStartScene kịp thời.
    [InitializeOnLoadMethod]
    private static void ConfigurePlayStart()
    {
        EditorSceneManager.activeSceneChangedInEditMode += (_, scene) => SetPlayStartFor(scene);
        EditorApplication.delayCall += () => SetPlayStartFor(SceneManager.GetActiveScene());
        EditorApplication.playModeStateChanged += state =>
        {
            if (state == PlayModeStateChange.EnteredEditMode) SetPlayStartFor(SceneManager.GetActiveScene());
        };
    }

    // NOTE: Nếu đang mở BalancingTest.unity thì ép Unity Play bắt đầu từ MainMenu.unity;
    // khi chuyển sang scene khác sẽ khôi phục lại playModeStartScene trước đó lưu trong SessionState.
    private static void SetPlayStartFor(Scene scene)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        var menu = AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath);
        if (menu == null) return;

        var current = EditorSceneManager.playModeStartScene;
        const string unset = "<unset>";
        if (scene.path == BalancingScenePath)
        {
            if (current == menu) return;
            SessionState.SetString(PreviousStartScene, current != null ? AssetDatabase.GetAssetPath(current) : "");
            EditorSceneManager.playModeStartScene = menu;
            return;
        }

        string previous = SessionState.GetString(PreviousStartScene, unset);
        if (previous == unset) return;
        if (current == menu)
            EditorSceneManager.playModeStartScene = string.IsNullOrEmpty(previous)
                ? null : AssetDatabase.LoadAssetAtPath<SceneAsset>(previous);
        SessionState.EraseString(PreviousStartScene);
    }

    // ======================== Menu Editor (Tạo Scene MainMenu) ========================

    private const string ArtRoot = "Assets/Resources/BrotatoMenu";
    private const string InputPath = "Assets/Settings/InputSystem_Actions.inputactions";

    // Mở MainMenu.unity nếu đã tồn tại, hoặc dựng mới đầy đủ Camera, Canvas, EventSystem và MainMenuController.
    [MenuItem("Tools/Brotato/Mở hoặc tạo MainMenu")]
    public static void Build()
    {
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null)
        {
            EditorSceneManager.OpenScene(ScenePath);
            return;
        }
        ConfigureTextures();
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var camera = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener)).GetComponent<Camera>();
        camera.tag = "MainCamera";
        camera.orthographic = true;
        camera.clearFlags = CameraClearFlags.Color;
        camera.backgroundColor = new Color(.045f, .03f, .08f);
        camera.transform.position = new Vector3(0, 0, -10f);
        // NOTE: CullingMask = 0 để camera không render thế giới 2D/3D vì menu chỉ dùng ScreenSpaceOverlay Canvas.
        camera.cullingMask = 0;

        var canvasObject = new GameObject("MainCanvas", typeof(RectTransform), typeof(Canvas),
            typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = .5f;

        var eventObject = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        var input = eventObject.GetComponent<InputSystemUIInputModule>();
        SetInput(input);
        var controller = new GameObject("MainMenuController").AddComponent<MainMenuController>();
        var serialized = new SerializedObject(controller);
        serialized.FindProperty("canvas").objectReferenceValue = canvas;
        serialized.FindProperty("eventSystem").objectReferenceValue = eventObject.GetComponent<EventSystem>();
        serialized.ApplyModifiedPropertiesWithoutUndo();

        if (!EditorSceneManager.SaveScene(scene, ScenePath))
            throw new System.InvalidOperationException("Không lưu được " + ScenePath);
        Debug.Log("BROTATO MAIN MENU SCENE SAVED: " + ScenePath);
    }

    // ======================== Helpers (Texture & Input System) ========================

    // Thiết lập import texture UI không nén; riêng ảnh chân dung nhân vật (/Portraits/) dùng FilterMode.Point cho nét pixel art.
    private static void ConfigureTextures()
    {
        foreach (string id in AssetDatabase.FindAssets("t:Texture2D", new[] { ArtRoot }))
        {
            string path = AssetDatabase.GUIDToAssetPath(id);
            if (AssetImporter.GetAtPath(path) is not TextureImporter importer) continue;
            importer.alphaIsTransparency = path.EndsWith(".png", System.StringComparison.OrdinalIgnoreCase);
            importer.filterMode = path.Contains("/Portraits/") ? FilterMode.Point : FilterMode.Bilinear;
            importer.mipmapEnabled = false;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
        }
    }

    // Nối InputSystemUIInputModule vào action map "UI" trong InputSystem_Actions, fallback về mặc định nếu thiếu action.
    private static void SetInput(InputSystemUIInputModule input)
    {
        var references = AssetDatabase.LoadAllAssetsAtPath(InputPath).OfType<InputActionReference>()
            .Where(reference => reference.action?.actionMap?.name == "UI")
            .GroupBy(reference => reference.action.name)
            .ToDictionary(group => group.Key, group => group.First());
        if (new[] { "Navigate", "Submit", "Cancel", "Point", "Click", "ScrollWheel" }
            .Any(name => !references.ContainsKey(name)))
        {
            input.AssignDefaultActions();
            return;
        }
        input.actionsAsset = AssetDatabase.LoadAssetAtPath<InputActionAsset>(InputPath);
        input.move = references["Navigate"];
        input.submit = references["Submit"];
        input.cancel = references["Cancel"];
        input.point = references["Point"];
        input.leftClick = references["Click"];
        input.scrollWheel = references["ScrollWheel"];
    }
}
