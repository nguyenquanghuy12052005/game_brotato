using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

// Phần mở rộng của HexcoreSkillPreviewSetup để kiểm thử tự động tương tác bàn phím, free-play và chụp ảnh UI.
public static partial class HexcoreSkillPreviewSetup
{
    // ======================== Cấu hình & Trạng thái QA Tương tác ========================
    private const string VerifyingInteraction = "HexcoreSkillPreview.VerifyingInteraction";
    private const string InteractionFolder = "Library/HexcoreInteraction";
    private static readonly string[] HeadingNames = { "N", "NE", "E", "SE", "S", "SW", "W", "NW" };
    private static readonly Key[][] Wasd =
    {
        new[] { Key.W }, new[] { Key.W, Key.D }, new[] { Key.D }, new[] { Key.S, Key.D },
        new[] { Key.S }, new[] { Key.S, Key.A }, new[] { Key.A }, new[] { Key.W, Key.A }
    };
    private static readonly Key[][] Arrows =
    {
        new[] { Key.UpArrow }, new[] { Key.UpArrow, Key.RightArrow }, new[] { Key.RightArrow },
        new[] { Key.DownArrow, Key.RightArrow }, new[] { Key.DownArrow },
        new[] { Key.DownArrow, Key.LeftArrow }, new[] { Key.LeftArrow }, new[] { Key.UpArrow, Key.LeftArrow }
    };
    private static Keyboard testKeyboard;
    private static int interactionStep, movementCase, testedSkill;
    private static double interactionStart;
    private static Vector3 interactionOrigin, spawn;
    private static float jumpHeight;
    private static bool tookUi;

    private static bool CaptureInteractionUi =>
        Array.IndexOf(Environment.GetCommandLineArgs(), "-hexcoreInteractionUi") >= 0;

    // ======================== Điểm vào & Vòng lặp Kiểm thử Tương tác ========================
    // Mở scene preview, focus Game View nếu cần chụp UI và kích hoạt Play Mode kiểm thử tương tác.
    public static void VerifyInteraction()
    {
        EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        if (CaptureInteractionUi)
        {
            var gameView = EditorWindow.GetWindow(typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView"));
            gameView.Focus();
        }
        SessionState.SetBool(VerifyingInteraction, true);
        EnterVerification();
    }

    // Máy trạng thái từng bước kiểm thử: di chuyển 8 hướng x 4 form, cast skill Q1/R1, replay và reset.
    private static bool AdvanceInteraction(MeleeController preview)
    {
        if (testKeyboard == null)
        {
            if (!preview.InFreePlay || preview.CastingInFreePlay)
                throw new InvalidOperationException("Scene must start ready for free movement.");
            // NOTE: Thêm thiết bị Keyboard ảo qua Input System để giả lập phím WASD/Arrows mà không phụ thuộc thao tác tay.
            testKeyboard = InputSystem.AddDevice<Keyboard>("HexcorePreviewQA");
            spawn = preview.ActorPosition;
            StartMovement(preview);
            return false;
        }

        double elapsed = EditorApplication.timeSinceStartup - interactionStart;
        if (interactionStep == 1 && elapsed > .59)
        {
            int direction = movementCase % 8;
            float angle = direction * Mathf.PI / 4;
            Vector3 delta = preview.ActorPosition - interactionOrigin;
            Vector3 expected = new(Mathf.Sin(angle), Mathf.Cos(angle));
            if (delta.magnitude < .35f || Vector3.Dot(delta.normalized, expected) < .98f ||
                preview.Phase != "Run · " + HeadingNames[direction])
                throw new InvalidOperationException($"Incorrect movement for form {movementCase / 8 + 1}, {HeadingNames[direction]}.");
            // NOTE: Với các hướng chéo (index lẻ), kiểm tra tên sprite để chắc chắn anim Run không lấy nhầm hướng lân cận.
            if (direction % 2 != 0 && !preview.CurrentSprite.name.StartsWith(HeadingNames[direction] + "_", StringComparison.Ordinal))
                throw new InvalidOperationException("Run loop sampled a neighboring direction.");
            Press();
            AdvanceInteractionStep(2);
        }
        else if (interactionStep == 2 && elapsed > .16)
        {
            if (preview.Phase != "Idle · " + HeadingNames[movementCase % 8] || preview.CastingInFreePlay)
                throw new InvalidOperationException("Idle did not retain the last keyboard heading.");
            if (++movementCase < 32) StartMovement(preview);
            else
            {
                Debug.Log("HEXCORE KEYBOARD QA: 4 forms × 8 directions, WASD and arrow input, Run/Idle.");
                StartTestCast(preview, 0, 0);
            }
        }
        else if (interactionStep == 3)
        {
            if (preview.CastingInFreePlay)
            {
                jumpHeight = Mathf.Max(jumpHeight, preview.ActorPosition.y - interactionOrigin.y);
                // NOTE: Chụp màn hình Game View đúng thời điểm nhân vật đang nhảy trên không của R1 (skill 12) để kiểm tra UI.
                if (testedSkill == 12 && preview.Elapsed > .49f && CaptureInteractionUi && !tookUi)
                {
                    Directory.CreateDirectory(InteractionFolder);
                    ScreenCapture.CaptureScreenshot(Path.GetFullPath(InteractionFolder + "/GameViewAfter.png"));
                    tookUi = true;
                }
            }
            if (elapsed < .18) return false;
            if (elapsed > .35) Press();
            if (preview.CastingInFreePlay) return false;
            Vector3 delta = preview.ActorPosition - interactionOrigin;
            float expected = testedSkill == 0 ? 2.05f : .72f;
            if (Mathf.Abs(delta.x - expected) > .025f || Mathf.Abs(delta.y) > .015f ||
                testedSkill == 12 && jumpHeight < .50f)
                throw new InvalidOperationException("Dash or leap did not commit the skill endpoint.");
            if (testedSkill == 0) StartTestCast(preview, 2, 12);
            else
            {
                interactionOrigin = preview.ActorPosition;
                preview.Replay();
                if (!preview.CastingInFreePlay || Vector3.Distance(preview.ActorPosition, interactionOrigin) > .015f)
                    throw new InvalidOperationException("Replay moved the free-play actor back to the demo origin.");
                AdvanceInteractionStep(4);
            }
        }
        else if (interactionStep == 4 && elapsed > .20)
        {
            Press(Key.R);
            AdvanceInteractionStep(5);
        }
        else if (interactionStep == 5 && elapsed > .15)
        {
            Press();
            if (Vector3.Distance(preview.ActorPosition, spawn) > .015f || preview.CastingInFreePlay || preview.HasEffect)
                throw new InvalidOperationException("Explicit reset did not restore the spawn and clear the effect.");
            Debug.Log("HEXCORE FREE CAST QA: Space, Q1 displacement, R1 airborne/landing, replay in place, explicit R reset.");
            if (CaptureInteractionUi && !File.Exists(InteractionFolder + "/GameViewAfter.png"))
                throw new InvalidOperationException("Game View screenshot not written.");
            CaptureTransparencyCases(preview);
            return true;
        }
        return false;
    }

    // ======================== Helpers Điều khiển & Chụp kiểm tra ========================
    // Chuyển form khi đủ 8 hướng và gửi tổ hợp phím WASD (form chẵn) hoặc phím mũi tên (form lẻ) tương ứng.
    private static void StartMovement(MeleeController preview)
    {
        int form = movementCase / 8;
        if (movementCase != 0 && movementCase % 8 == 0)
        {
            preview.SelectSkill(form, form * 3, 2, 2, false, false);
            preview.EnableFreePlay();
        }
        interactionOrigin = preview.ActorPosition;
        Press((form % 2 == 0 ? Wasd : Arrows)[movementCase % 8]);
        AdvanceInteractionStep(1);
    }

    // Chọn form/skill mục tiêu rồi giữ hướng D + Space để kích hoạt free-cast trong Play Mode.
    private static void StartTestCast(MeleeController preview, int form, int skill)
    {
        testedSkill = skill;
        jumpHeight = 0;
        preview.SelectSkill(form, skill, 2, 2, false, false);
        preview.EnableFreePlay();
        interactionOrigin = preview.ActorPosition;
        Press(Key.D, Key.Space);
        AdvanceInteractionStep(3);
    }

    // Chụp các frame cao trào của R3 (VanAnh) và kiểm tra shader gold VFX có hoạt động, không bị hồng pixel.
    private static void CaptureTransparencyCases(MeleeController preview)
    {
        var material = Load<Material>(PlayerRoot + "MeleeUltimates/VanAnh/HexcoreGoldVfx.mat");
        if (material.shader == null || material.shader.name != "Brotato/HEXCORE Gold VFX" || !material.shader.isSupported)
            throw new InvalidOperationException("Preview gold material failed to load its shader.");
        var camera = UnityEngine.Object.FindFirstObjectByType<Camera>();
        float previousSize = camera.orthographicSize;
        camera.orthographicSize = 2.4f;
        preview.SelectSkill(1, 14, 2, 3, false, false);
        for (int frame = 16; frame <= 19; frame++)
        {
            preview.ReviewAt(frame * .075f + .003f, true);
            CaptureFrame(camera, InteractionFolder, "VanAnh-" + frame, 320, 180, rejectPink: true);
        }
        camera.orthographicSize = previousSize;
    }

    // Đẩy sự kiện trạng thái phím bấm vào hàng đợi Input System cho bàn phím ảo.
    private static void Press(params Key[] keys) => InputSystem.QueueStateEvent(testKeyboard, new KeyboardState(keys));

    // Chuyển sang bước kiểm thử tiếp theo và ghi lại mốc thời gian bắt đầu.
    private static void AdvanceInteractionStep(int next)
    {
        interactionStep = next;
        interactionStart = EditorApplication.timeSinceStartup;
    }

    // Dọn thiết bị bàn phím ảo và đưa toàn bộ biến trạng thái kiểm thử tương tác về mặc định.
    private static void ResetInteractionVerification()
    {
        // NOTE: Gỡ Keyboard ảo khỏi Input System khi kết thúc để tránh nhiễu input trong Editor sau khi thoát Play Mode.
        if (testKeyboard != null) InputSystem.RemoveDevice(testKeyboard);
        testKeyboard = null;
        SessionState.SetBool(VerifyingInteraction, false);
        interactionStep = movementCase = 0;
        tookUi = false;
    }
}
