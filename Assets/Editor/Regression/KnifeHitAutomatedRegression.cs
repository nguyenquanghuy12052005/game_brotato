using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;
using Stopwatch = System.Diagnostics.Stopwatch;

namespace MiniGames.KnifeHit.EditorTests
{
    // Công cụ kiểm thử hồi quy tự động (Edit Mode + Play Mode) cho minigame Knife Hit trong Unity Editor.
    // Chạy qua menu Tools/Minigame/Knife Hit/Run Regression hoặc CLI -batchmode; tự xuất báo cáo vào thư mục Evidence.
    // Explicitly started with -executeMethod. Runtime changes are made only while in Play Mode.
    public static class KnifeHitAutomatedRegression
    {
        // ======================== Hằng số đường dẫn & Trạng thái Runner ========================
        private const string ScenePath = "Assets/Scenes/Minigames/KnifeHit.unity";
        private const string ConfigPath = "Assets/Resources/Minigame/KnifeHit/Configs/KnifeHitConfig.asset";
        private const string ProjectilePath = "Assets/Resources/Minigame/KnifeHit/Prefabs/KnifeHitProjectile.prefab";
        private const string KnifeSpritePath = "Assets/Resources/Minigame/KnifeHit/Sprites/FantasyDagger.png";
        private const string TargetSpritePath = "Assets/Resources/Minigame/KnifeHit/Sprites/EnchantedLog.png";
        private const string AudioPath = "Assets/Resources/Minigame/KnifeHit/Audio";
        private const string ParticleTexturePath = "Assets/Resources/Minigame/KnifeHit/Sprites/ParticleSpark.png";
        private const string ParticleMaterialPath = "Assets/Resources/Minigame/KnifeHit/Materials/KnifeHitParticles.mat";
        private const string EvidenceDirectory = "Assets/Resources/Minigame/KnifeHit/Evidence";
        private const string SessionPath = "Temp/KnifeHitRegressionSession.txt";
        private const string PerformancePath = "Temp/KnifeHitPerformance.csv";
        private const string PendingKey = "KnifeHit.AutoRegression.Pending";
        private const string FinishKey = "KnifeHit.AutoRegression.Finish";
        private const string ExitCodeKey = "KnifeHit.AutoRegression.ExitCode";
        private const double TimeoutSeconds = 300.0;

        private static Stack<IEnumerator> playRoutineStack;
        private static double deadline;
        private static bool runtimeError;
        private static string evidencePrefixOverride;

        static KnifeHitAutomatedRegression()
        {
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
        }

        // ======================== Điều phối Chạy Kiểm thử (Batch & Play Mode) ========================
        // Điểm vào cho Unity CLI -batchmode để chạy toàn bộ bộ kiểm thử không cần thao tác tay.
        public static void RunBatch()
        {
            if (!Application.isBatchMode)
                throw new InvalidOperationException("RunBatch is intended for Unity -batchmode.");
            BeginRegression();
        }

        [MenuItem("Tools/Minigame/Knife Hit/Run Regression")]
        private static void RunInteractiveRegression()
        {
            if (Application.isBatchMode)
            {
                BeginRegression();
                return;
            }
            evidencePrefixOverride = "KH10_POLISH_01";
            BeginRegression();
        }

        // Chuẩn bị thư mục tạm, dựng lại nền scene, chạy các test Edit Mode rồi bật Play Mode để chạy phần runtime.
        private static void BeginRegression()
        {
            if (EditorApplication.isPlaying)
                throw new InvalidOperationException("Stop Play Mode before starting Knife Hit regression.");

            Directory.CreateDirectory("Temp");
            if (File.Exists(SessionPath)) File.Delete(SessionPath);
            if (File.Exists(PerformancePath)) File.Delete(PerformancePath);
            Record("ENV", "Editor method entered after script compilation", "PASS",
                "Unity Editor compilation completed sufficiently to load the test runner assembly.");
            Record("ENV", "Unity version", Application.unityVersion, "ProjectVersion.txt is checked by the host command.");
            Record("ENV", "Git HEAD", Environment.GetEnvironmentVariable("KH04_GIT_HEAD") ?? "not supplied",
                "Branch feature/minigame-knife-hit");

            try
            {
                if (!EditorApplication.ExecuteMenuItem("Tools/Minigame/Knife Hit/Build Foundation"))
                    throw new InvalidOperationException("Could not run the explicit Knife Hit Build Foundation command before testing.");
                AssetDatabase.SaveAssets();
                RunEditModeCases();
                EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
                SessionState.SetBool(PendingKey, true);
                EditorApplication.isPlaying = true;
            }
            catch (Exception exception)
            {
                Record("RUNNER", "Edit Mode setup", "FAIL", exception.ToString());
                FinishBatch(false);
            }
        }

        // NOTE: Lưu cờ qua SessionState vì chuyển giữa Edit Mode và Play Mode sẽ làm domain reload và mất toàn bộ biến static.
        private static void OnPlayModeStateChanged(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.EnteredPlayMode && SessionState.GetBool(PendingKey, false))
            {
                SessionState.SetBool(PendingKey, false);
                runtimeError = false;
                Application.logMessageReceived += OnLogMessage;
                deadline = EditorApplication.timeSinceStartup + TimeoutSeconds;
                playRoutineStack = new Stack<IEnumerator>();
                playRoutineStack.Push(RunPlayModeCases());
                EditorApplication.update += TickPlayMode;
            }
            else if (state == PlayModeStateChange.EnteredEditMode && SessionState.GetBool(FinishKey, false))
            {
                FinalizeBatch();
            }
        }

        // NOTE: Tự vận hành stack IEnumerator trên EditorApplication.update để chạy coroutine kiểm thử mà không cần gắn MonoBehaviour vào scene.
        private static void TickPlayMode()
        {
            try
            {
                if (!EditorApplication.isPlaying) throw new Exception("Unity left Play Mode before tests completed.");
                if (EditorApplication.timeSinceStartup > deadline) throw new TimeoutException("Play Mode regression exceeded the 300 second limit.");
                while (playRoutineStack.Count > 0)
                {
                    IEnumerator currentRoutine = playRoutineStack.Peek();
                    if (!currentRoutine.MoveNext())
                    {
                        (currentRoutine as IDisposable)?.Dispose();
                        playRoutineStack.Pop();
                        continue;
                    }

                    if (currentRoutine.Current is IEnumerator nestedRoutine)
                    {
                        playRoutineStack.Push(nestedRoutine);
                        continue;
                    }
                    return;
                }
                CompletePlayMode();
            }
            catch (Exception exception)
            {
                Record("PLAY", "Play Mode runner", "FAIL", exception.ToString());
                CompletePlayMode();
            }
        }

        private static void CompletePlayMode()
        {
            EditorApplication.update -= TickPlayMode;
            Application.logMessageReceived -= OnLogMessage;
            int failures = Count("FAIL");
            SessionState.SetInt(ExitCodeKey, failures == 0 && !runtimeError ? 0 : 1);
            SessionState.SetBool(FinishKey, true);
            EditorApplication.isPlaying = false;
        }

        private static void FinalizeBatch()
        {
            SessionState.SetBool(FinishKey, false);
            int failures = Count("FAIL");
            int passes = Count("PASS");
            Directory.CreateDirectory(EvidenceDirectory);
            WriteEvidence(passes, failures);
            bool passed = failures == 0 && !runtimeError;
            if (passed) UnityEngine.Debug.Log("[KnifeHit Regression] PASS — " + passes + " assertions; evidence: " + EvidenceDirectory);
            else UnityEngine.Debug.LogError("[KnifeHit Regression] FAIL — " + failures + " failures; evidence: " + EvidenceDirectory);
            evidencePrefixOverride = null;
            if (Application.isBatchMode) EditorApplication.Exit(passed ? 0 : 1);
        }

        private static void FinishBatch(bool passed)
        {
            SessionState.SetInt(ExitCodeKey, passed ? 0 : 1);
            SessionState.SetBool(FinishKey, true);
            FinalizeBatch();
            if (Application.isBatchMode) EditorApplication.Exit(passed ? 0 : 1);
        }

        private static void OnLogMessage(string message, string stackTrace, LogType type)
        {
            if (type != LogType.Error && type != LogType.Exception && type != LogType.Assert) return;
            runtimeError = true;
            Record("PLAY", "Runtime Console " + type, "FAIL", message + (string.IsNullOrEmpty(stackTrace) ? "" : "\n" + stackTrace));
        }

        private static void Record(string suite, string name, string result, string detail)
        {
            Directory.CreateDirectory("Temp");
            string safeDetail = (detail ?? "").Replace('\r', ' ').Replace('\n', ' ').Replace('|', '/');
            File.AppendAllText(SessionPath, suite + "|" + name.Replace('|', '/') + "|" + result + "|" + safeDetail + "\n");
        }

        private static int Count(string result)
        {
            if (!File.Exists(SessionPath)) return 0;
            return File.ReadAllLines(SessionPath).Count(line => line.Split('|').Length > 2 && line.Split('|')[2] == result);
        }

        private static void Check(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
            Record("ASSERT", message, "PASS", "");
        }

        private static void EditCase(string name, Action test)
        {
            try
            {
                test();
                Record("EDIT", name, "PASS", "");
            }
            catch (Exception exception)
            {
                Record("EDIT", name, "FAIL", exception.ToString());
            }
        }

        // Chạy một test case coroutine trong Play Mode, luôn dọn fixture dù pass hay fail.
        private static IEnumerator PlayCase(string name, IEnumerator test)
        {
            Exception failure = null;
            var nestedRoutines = new Stack<IEnumerator>();
            nestedRoutines.Push(test);
            while (nestedRoutines.Count > 0)
            {
                bool hasNext = false;
                object current = null;
                try
                {
                    IEnumerator activeRoutine = nestedRoutines.Peek();
                    hasNext = activeRoutine.MoveNext();
                    if (hasNext) current = activeRoutine.Current;
                }
                catch (Exception exception)
                {
                    failure = exception;
                }
                if (failure != null) break;
                if (!hasNext)
                {
                    (nestedRoutines.Pop() as IDisposable)?.Dispose();
                    continue;
                }
                if (current is IEnumerator nestedRoutine)
                {
                    nestedRoutines.Push(nestedRoutine);
                    continue;
                }
                yield return current;
            }

            if (failure == null) Record("PLAY", name, "PASS", "");
            else Record("PLAY", name, "FAIL", failure.ToString());
            DestroyFixtures();
            yield return null;
        }

        // ======================== Các Test Case Edit Mode (Hình học & Sprite) ========================
        // Chạy nhóm kiểm tra toán học va chạm swept, chuyển đổi pivot sprite và các trường hợp dữ liệu đầu vào lỗi.
        private static void RunEditModeCases()
        {
            EditCase("Compile/load Editor regression runner", () =>
                Check(Type.GetType("MiniGames.KnifeHit.KnifeHitController, Assembly-CSharp") != null,
                    "Runtime KnifeHitController assembly is available to the Editor test assembly"));
            EditCase("Four pivot shapes and physical equivalence", TestPivotGeometry);
            EditCase("Sprite bounds conversion and production tip", TestActualSpriteMetrics);
            EditCase("Wood sweep hit, miss, tangent and high-speed traversal", TestSweptCircleGeometry);
            EditCase("Embedded handle/guard/blade sweep and clearance", TestSweptBladeGeometry);
            EditCase("Pivot-aware attachment offsets, angles, scales and depth", TestAttachmentGeometry);
            EditCase("Reject invalid geometry inputs", TestInvalidGeometry);
        }

        private static void TestPivotGeometry()
        {
            Rect rect = new Rect(9f, 37f, 46f, 189f);
            const float ppu = 100f;
            Vector2[] pivots =
            {
                Vector2.zero,
                new Vector2(23f, 94.5f),
                new Vector2(23f, 0f),
                new Vector2(11.5f, 141.75f)
            };
            KnifeHitCollision.BladeShape[] shapes = new KnifeHitCollision.BladeShape[pivots.Length];
            for (int i = 0; i < pivots.Length; i++)
            {
                Check(KnifeHitCollision.BladeShape.TryFromSpriteMetrics(rect, pivots[i], ppu,
                    out shapes[i], out string failure), "Pivot " + pivots[i] + " creates valid geometry: " + failure);
                Check(KnifeHitCollision.IsFinite(shapes[i].TipOffset) &&
                      shapes[i].TipOffset.y > shapes[i].BaseOffset.y,
                    "Pivot " + pivots[i] + " produces finite local tip/base coordinates");
            }

            for (int i = 1; i < shapes.Length; i++)
            for (int part = 0; part < shapes[0].PartCount; part++)
            {
                KnifeHitCollision.BladeSegment expected = shapes[0].GetPart(part);
                KnifeHitCollision.BladeSegment actual = shapes[i].GetPart(part);
                Check(Vector2.Distance(expected.Base * ppu + pivots[0], actual.Base * ppu + pivots[i]) < 0.001f &&
                      Vector2.Distance(expected.Tip * ppu + pivots[0], actual.Tip * ppu + pivots[i]) < 0.001f &&
                      Mathf.Abs(expected.Radius - actual.Radius) < 0.00001f,
                    "Physical part " + part + " is invariant for pivot case " + i);
            }

            Check(Mathf.Approximately(23f / rect.width, 0.5f) &&
                  Mathf.Approximately(94.5f / rect.height, 0.5f),
                "Center pivot pixel values normalize to (0.5, 0.5)");
        }

        private static void TestActualSpriteMetrics()
        {
            Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(KnifeSpritePath);
            Check(sprite != null, "Fantasy dagger sprite is loaded from the module");
            Check(sprite != null && sprite.rect.width == 46f && sprite.rect.height == 189f &&
                  Mathf.Approximately(sprite.pixelsPerUnit, 100f) && sprite.texture.filterMode == FilterMode.Point,
                "Fantasy dagger keeps the KH04 collision silhouette size at 100 PPU with Point filtering");
            Check(KnifeHitCollision.BladeShape.TryFromSprite(sprite,
                out KnifeHitCollision.BladeShape shape, out string failure), "Loaded Sprite rect/pivot/PPU/bounds validate: " + failure);
            Vector2 expectedMin = -sprite.pivot / sprite.pixelsPerUnit;
            Vector2 expectedMax = (sprite.rect.size - sprite.pivot) / sprite.pixelsPerUnit;
            Check(Vector2.Distance(sprite.bounds.min, expectedMin) < 0.0001f &&
                  Vector2.Distance(sprite.bounds.max, expectedMax) < 0.0001f,
                "Sprite.bounds matches pixel pivot and pixels-per-unit conversion");
            Check(KnifeHitCollision.IsFinite(shape.TipOffset) && shape.TipOffset.y > shape.BaseOffset.y,
                "Loaded knife tip local point is finite and above its handle base");
            Sprite target = AssetDatabase.LoadAssetAtPath<Sprite>(TargetSpritePath);
            KnifeHitConfig config = AssetDatabase.LoadAssetAtPath<KnifeHitConfig>(ConfigPath);
            Check(target != null && target.rect.width == 256f && target.rect.height == 256f &&
                  Mathf.Approximately(target.pixelsPerUnit, 100f) && target.texture.filterMode == FilterMode.Point,
                "Enchanted log sprite is square, 100 PPU and Point filtered");
            Check(target != null && config != null &&
                  Mathf.Abs(target.bounds.extents.x - config.TargetRadius) < 0.001f &&
                  Mathf.Abs(target.bounds.extents.y - config.TargetRadius) < 0.001f,
                "Enchanted log Sprite bounds match configured collision radius");
        }

        private static void TestSweptCircleGeometry()
        {
            Check(KnifeHitCollision.TrySegmentCircle(new Vector2(0f, -2f), new Vector2(0f, 2f), 1f,
                    out float hitTime, out Vector2 hitPoint, out Vector2 hitNormal) &&
                  Mathf.Abs(hitTime - 0.25f) < 0.001f && Vector2.Distance(hitPoint, Vector2.down) < 0.001f &&
                  Vector2.Distance(hitNormal, Vector2.down) < 0.001f,
                "A through-center segment returns the first lower boundary contact");
            Check(!KnifeHitCollision.TrySegmentCircle(new Vector2(1.1f, -2f), new Vector2(1.1f, 2f), 1f,
                    out _, out _, out _), "A path outside the target circle is a miss");
            Check(KnifeHitCollision.TrySegmentCircle(new Vector2(1f, -2f), new Vector2(1f, 2f), 1f,
                    out float edgeTime, out Vector2 edgePoint, out _) &&
                  Mathf.Abs(edgeTime - 0.5f) < 0.001f && Vector2.Distance(edgePoint, Vector2.right) < 0.001f,
                "An exact tangent boundary is detected");
            Check(KnifeHitCollision.TrySegmentCircle(new Vector2(0f, -100f), new Vector2(0f, 100f), 1f,
                    out float fastTime, out Vector2 fastPoint, out _) &&
                  Mathf.Abs(fastTime - 0.495f) < 0.0001f && Vector2.Distance(fastPoint, Vector2.down) < 0.001f,
                "A high-speed segment crossing the entire circle does not tunnel");
        }

        private static void TestSweptBladeGeometry()
        {
            var start = new KnifeHitCollision.BladeSegment(new Vector2(-1f, -0.2f), new Vector2(-1f, 0.2f), 0.005f);
            var end = new KnifeHitCollision.BladeSegment(new Vector2(1f, -0.2f), new Vector2(1f, 0.2f), 0.005f);
            var crossing = new KnifeHitCollision.BladeSegment(new Vector2(0f, -0.4f), new Vector2(0f, 0.4f), 0.005f);
            Check(KnifeHitCollision.TrySweptBladeAgainstStaticBlade(start, end, crossing, 0.005f,
                    out float time, out Vector2 contact) && time >= 0f && time <= 1f && KnifeHitCollision.IsFinite(contact),
                "Swept blade detects a between-frame crossing with finite contact");
            var separated = new KnifeHitCollision.BladeSegment(new Vector2(1f, -0.2f), new Vector2(1f, 0.2f), 0.005f);
            Check(!KnifeHitCollision.TrySweptBladeAgainstStaticBlade(separated, separated, crossing, 0.005f,
                    out _, out _), "Separated parallel blades remain a clear miss");
            var threshold = new KnifeHitCollision.BladeSegment(new Vector2(0.985f, -0.4f), new Vector2(0.985f, 0.4f), 0.005f);
            Check(KnifeHitCollision.TrySweptBladeAgainstStaticBlade(separated, separated, threshold, 0.005f,
                    out _, out _), "Blade contact at configured combined radius/padding is detected");

            Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(KnifeSpritePath);
            KnifeHitCollision.BladeShape shape = KnifeHitCollision.BladeShape.FromSprite(sprite);
            string[] partNames = { "handle", "guard", "blade" };
            for (int partIndex = 0; partIndex < shape.PartCount; partIndex++)
            {
                KnifeHitCollision.BladeSegment obstacle = shape.GetPart(partIndex);
                Vector2 midpoint = (obstacle.Base + obstacle.Tip) * 0.5f;
                var movingStart = new KnifeHitCollision.BladeSegment(
                    midpoint + new Vector2(-2f, -0.01f), midpoint + new Vector2(-2f, 0.01f), 0.001f);
                var movingEnd = new KnifeHitCollision.BladeSegment(
                    midpoint + new Vector2(2f, -0.01f), midpoint + new Vector2(2f, 0.01f), 0.001f);
                Check(KnifeHitCollision.TrySweptBladeAgainstStaticBlade(movingStart, movingEnd, obstacle, 0f,
                        out float partTime, out Vector2 partContact) && partTime >= 0f && partTime <= 1f &&
                      KnifeHitCollision.IsFinite(partContact),
                    "Production swept collision detects the incoming blade crossing the embedded knife " + partNames[partIndex]);
            }
        }

        private static void TestAttachmentGeometry()
        {
            Rect rect = new Rect(0f, 0f, 46f, 189f);
            Vector2[] pivots = { Vector2.zero, new Vector2(23f, 94.5f), new Vector2(23f, 0f), new Vector2(11.5f, 141.75f) };
            Vector2[] normals = { Vector2.up, Vector2.right, Vector2.down, Vector2.left };
            float[] angles = { 0f, 45f, -90f, 180f };
            float[] scales = { 0.45f, 0.56f, 0.28f, 0.18f };
            Vector2 contact = new Vector2(1.25f, -0.4f);
            const float depth = 0.1f;
            foreach (Vector2 pivot in pivots)
            {
                Check(KnifeHitCollision.BladeShape.TryFromSpriteMetrics(rect, pivot, 100f,
                    out KnifeHitCollision.BladeShape shape, out _), "Attachment geometry shape for pivot " + pivot);
                for (int s = 0; s < scales.Length; s++)
                for (int angle = 0; angle < angles.Length; angle++)
                {
                    Quaternion rotation = Quaternion.Euler(0f, 0f, angles[angle]);
                    Vector2 scale = Vector2.one * scales[s];
                    Vector2 expectedTip = contact - normals[angle] * depth;
                    Vector2 origin = KnifeHitCollision.CalculateAttachmentOrigin(
                        contact, normals[angle], depth, shape.TipOffset, scale, rotation);
                    Vector2 actualTip = origin + (Vector2)(rotation * Vector3.Scale(shape.TipOffset, scale));
                    Check(KnifeHitCollision.IsFinite(origin) &&
                          Vector2.Distance(actualTip, expectedTip) < 0.0001f &&
                          Mathf.Abs(Vector2.Distance(contact, actualTip) - depth) < 0.0001f,
                        "Attachment tip/depth at pivot " + pivot + ", angle " + angles[angle] + ", scale " + scales[s]);
                }
            }
        }

        private static void TestInvalidGeometry()
        {
            Check(!KnifeHitCollision.BladeShape.TryFromSpriteMetrics(new Rect(0, 0, 46, 189), Vector2.zero, 0f,
                    out _, out _), "Zero PPU is rejected");
            Check(!KnifeHitCollision.BladeShape.TryFromSpriteMetrics(new Rect(0, 0, float.NaN, 189), Vector2.zero, 100f,
                    out _, out _), "NaN rect dimensions are rejected");
            Check(!KnifeHitCollision.BladeShape.TryFromSpriteMetrics(new Rect(0, 0, 46, 189),
                    new Vector2(float.PositiveInfinity, 0f), 100f, out _, out _), "Infinite pivot is rejected");
            Vector2 fallbackOrigin = KnifeHitCollision.CalculateAttachmentOrigin(Vector2.one,
                Vector2.zero, 0.1f, Vector2.up, Vector2.one, Quaternion.identity);
            Check(Vector2.Distance(fallbackOrigin, new Vector2(1f, -0.1f)) < 0.0001f,
                "Zero contact normal uses deterministic upward fallback");
        }

        // ======================== Các Test Case Play Mode (Gameplay, Loop & Hiệu năng) ========================
        // Kiểm tra binding Space/chuột trái của KnifeHitInput và cơ chế chống trùng lặp ném trong cùng 1 frame.
        private static IEnumerator TestInputBindings()
        {
            var inputObject = new GameObject("KH04_Input_Binding_Test");
            KnifeHitInput input = inputObject.AddComponent<KnifeHitInput>();
            yield return null;
            try
            {
                InputAction action = GetFieldValue<InputAction>(input, "throwAction");
                Check(action != null && action.enabled, "Production KnifeHitInput action is created and enabled in Play Mode");
                string[] paths = action != null ? action.bindings.Select(binding => binding.path).ToArray() : Array.Empty<string>();
                Check(paths.Contains("<Keyboard>/space"), "Production throw action binds Space");
                Check(paths.Contains("<Mouse>/leftButton"), "Production throw action binds mouse-left");

                int requests = 0;
                input.ThrowRequested += () => requests++;
                MethodInfo performed = typeof(KnifeHitInput).GetMethod("OnThrowPerformed",
                    BindingFlags.Instance | BindingFlags.NonPublic);
                if (performed == null) throw new MissingMethodException(typeof(KnifeHitInput).FullName, "OnThrowPerformed");
                performed.Invoke(input, new object[] { default(InputAction.CallbackContext) });
                performed.Invoke(input, new object[] { default(InputAction.CallbackContext) });
                Check(requests == 1, "Production callback deduplicates multiple throw sources in one frame");
                yield return null;
                performed.Invoke(input, new object[] { default(InputAction.CallbackContext) });
                Check(requests == 2, "Production callback accepts a new request on the next frame");
                input.enabled = false;
                Check(action == null || !action.enabled, "Disabling KnifeHitInput disables its InputAction");
            }
            finally
            {
                if (inputObject != null) Object.Destroy(inputObject);
            }
        }

        // Danh sách tuần tự các kịch bản Play Mode từ kiểm tra scene đã lưu, gameplay thắng/thua đến đo hiệu năng.
        private static IEnumerator RunPlayModeCases()
        {
            yield return PlayCase("KH04-P01 saved scene wiring and initialization", TestSavedSceneInitialization());
            yield return PlayCase("KH08 feedback events, audio and effect lifecycle", TestFeedbackLifecycle());
            yield return PlayCase("KH09 seeded human-cadence timing simulation", TestDifficultySimulation());
            yield return PlayCase("KH-03 input binding configuration and same-frame deduplication", TestInputBindings());
            yield return PlayCase("KH04-P02 gameplay throw request and successful attachment", TestSuccessfulThrow());
            yield return PlayCase("KH04-P03 two initial knives and defeat on knife collision", TestInitialKnifeCollision());
            yield return PlayCase("KH04-P04 collision with a newly attached knife", TestNewKnifeCollision());
            yield return PlayCase("KH04-P05 eight successful hits reach Victory", TestFullVictory());
            yield return PlayCase("KH05 result events, Retry after Victory/Defeat and 20 reset cycles", TestGameLoopAndRetry());
            yield return PlayCase("KH04-P06 reverse rotation and successful hit", TestReverseRotation());
            yield return PlayCase("KH04-P07 projectile speeds 15, 30 and 60 units/s", TestHighSpeeds());
            yield return PlayCase("KH04-P08 angles 359, 0 and 1 degrees in both rotation directions", TestBoundaryAngles());
            yield return PlayCase("KH04-P09 cooldown and result uniqueness", TestInputAndResultUniqueness());
            yield return PlayCase("KH04-P10 controller disable and fixture teardown", TestCleanup());
            yield return PlayCase("KH04 performance samples for 2, 5 and 10 embedded knives", TestPerformance());
            if (runtimeError) Record("PLAY", "No Unity runtime Console errors", "FAIL", "One or more Unity errors/exceptions occurred during Play Mode.");
            else Record("PLAY", "No Unity runtime Console errors", "PASS", "No Error, Exception or Assert logs captured.");
        }

        private static IEnumerator TestSavedSceneInitialization()
        {
            yield return WaitFrames(3);
            Check(SceneManager.GetActiveScene().path == ScenePath, "The saved KnifeHit scene is active in Play Mode");
            KnifeHitController controller = Object.FindFirstObjectByType<KnifeHitController>();
            Check(controller != null && controller.IsCoreGameplayReady, "Saved scene controller and Inspector references are valid");
            Check(controller != null && controller.Config.RequiredKnifeCount == 8 && controller.RemainingKnives == 8,
                "Saved scene counter initializes to eight throws");
            Check(controller != null && controller.Target.EmbeddedKnifeCount == 2,
                "Saved scene contains exactly two initial embedded knives");
            Check(controller != null && controller.Config != null &&
                  Mathf.Approximately(controller.Config.EmbeddedKnifeScale, 0.45f) &&
                  Vector3.Distance(controller.KnifePreview.localScale, Vector3.one * 0.45f) < 0.0001f &&
                  Vector3.Distance(controller.ProjectilePrefab.transform.localScale, Vector3.one * 0.45f) < 0.0001f,
                "Saved scene preview and projectile use the shared 0.45 knife visibility scale");
            if (controller != null)
            {
                Transform embedded = controller.Target.EmbeddedKnives;
                bool embeddedScaleMatches = true;
                foreach (Transform knife in embedded)
                    if (knife.name.StartsWith("EmbeddedKnife_", StringComparison.Ordinal) &&
                        Vector3.Distance(knife.localScale, Vector3.one * controller.Config.EmbeddedKnifeScale) > 0.0001f)
                        embeddedScaleMatches = false;
                Check(embeddedScaleMatches, "Initial embedded knives use the same configured visual scale");
                Check(controller.KnifeCounter != null && controller.SuccessfulThrowCounter != null &&
                      controller.InstructionText != null && controller.InstructionText.text.Contains("Space"),
                    "HUD retains both counters and the mouse/Space instruction");
                Transform progressBar = controller.KnifeCounter.transform.parent.Find("ThrowProgressBar");
                Check(progressBar == null || !progressBar.gameObject.activeSelf,
                    "HUD has no active duplicate throw progress bar");
            }
            Check(Camera.main != null && Camera.main.orthographic, "Saved KnifeHit camera is orthographic");
            EventSystem[] eventSystems = Object.FindObjectsByType<EventSystem>(FindObjectsSortMode.None);
            Check(eventSystems.Length == 1 && eventSystems[0].GetComponent<InputSystemUIInputModule>() != null,
                "Saved scene provides exactly one EventSystem with the Input System UI module");
            KnifeHitFeedback feedback = controller != null ? controller.GetComponent<KnifeHitFeedback>() : null;
            Check(feedback != null && feedback.IsConfigured && feedback.Controller == controller &&
                  feedback.FeedbackRoot != null && feedback.HasCompleteAudioSet,
                "Saved scene has complete feedback references and all five module audio clips");
            Check(feedback != null && feedback.Source != null && !feedback.Source.playOnAwake &&
                  !feedback.Source.loop && Mathf.Approximately(feedback.Source.spatialBlend, 0f),
                "Feedback AudioSource is local 2D and does not play on scene load");

            int missingScripts = 0;
            int duplicateRequiredNames = 0;
            string[] names = { "KnifeHit", "TargetRoot", "TargetVisual", "EmbeddedKnives", "ThrowOrigin", "ProjectileRoot", "KnifePreview", "KnifeHitController", "FeedbackVfxRoot", "KnifeHitAudio" };
            var counts = new Dictionary<string, int>();
            foreach (GameObject root in SceneManager.GetActiveScene().GetRootGameObjects())
            foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
            {
                foreach (Component component in child.GetComponents<Component>())
                    if (component == null) missingScripts++;
                if (names.Contains(child.name))
                {
                    if (!counts.ContainsKey(child.name)) counts[child.name] = 0;
                    counts[child.name]++;
                }
            }
            Check(missingScripts == 0, "Saved scene has no Missing Script components");
            foreach (string name in names)
                if (counts.TryGetValue(name, out int count) && count > 1) duplicateRequiredNames++;
            Check(duplicateRequiredNames == 0, "Required Knife Hit hierarchy objects are not duplicated");

            // Keep the authored scene loaded for P01, but prevent its controls from consuming virtual test input.
            controller.enabled = false;
            if (controller.Target != null) controller.Target.enabled = false;
        }

        private static IEnumerator TestFeedbackLifecycle()
        {
            Fixture fixture = CreateFixture(0, 1, 60f, 0.1f, 0.001f, false);
            GameObject effectRoot = NewChild(fixture.Root.transform, "FeedbackVfxRoot");
            AudioSource audioSource = fixture.Controller.gameObject.AddComponent<AudioSource>();
            KnifeHitFeedback feedback = fixture.Controller.gameObject.AddComponent<KnifeHitFeedback>();
            SetField(feedback, "controller", fixture.Controller);
            SetField(feedback, "audioSource", audioSource);
            SetField(feedback, "feedbackRoot", effectRoot.transform);
            SetField(feedback, "particleMaterial", AssetDatabase.LoadAssetAtPath<Material>(ParticleMaterialPath));
            SetField(feedback, "throwClip", AssetDatabase.LoadAssetAtPath<AudioClip>(AudioPath + "/KnifeThrow.wav"));
            SetField(feedback, "embedClip", AssetDatabase.LoadAssetAtPath<AudioClip>(AudioPath + "/KnifeEmbed.wav"));
            SetField(feedback, "clashClip", AssetDatabase.LoadAssetAtPath<AudioClip>(AudioPath + "/KnifeClash.wav"));
            SetField(feedback, "victoryClip", AssetDatabase.LoadAssetAtPath<AudioClip>(AudioPath + "/KnifeVictory.wav"));
            SetField(feedback, "defeatClip", AssetDatabase.LoadAssetAtPath<AudioClip>(AudioPath + "/KnifeDefeat.wav"));
            Check(feedback.HasCompleteAudioSet, "Five authored module WAV clips load as AudioClip assets");

            TriggerGameplayThrow(fixture);
            Check(effectRoot.transform.childCount == 1, "ThrowStarted emits one throw particle burst");
            ParticleSystemRenderer burstRenderer = effectRoot.transform.GetChild(0).GetComponent<ParticleSystemRenderer>();
            Check(burstRenderer != null && burstRenderer.sharedMaterial == feedback.ParticleMaterial &&
                  burstRenderer.sharedMaterial.shader.name == "Universal Render Pipeline/Particles/Unlit" &&
                  burstRenderer.sharedMaterial.IsKeywordEnabled("_SURFACE_TYPE_TRANSPARENT") &&
                  Mathf.Approximately(burstRenderer.sharedMaterial.GetFloat("_Surface"), 1f) &&
                  Mathf.Approximately(burstRenderer.sharedMaterial.GetFloat("_ZWrite"), 0f) &&
                  burstRenderer.sharedMaterial.renderQueue == (int)RenderQueue.Transparent,
                "Throw burst uses the module URP particle shader with transparent alpha blending");
            Texture2D particleTexture = burstRenderer.sharedMaterial.mainTexture as Texture2D;
            Check(particleTexture != null && particleTexture.name == "ParticleSpark" && particleTexture.isReadable &&
                  particleTexture.GetPixel(0, 0).a <= 0.02f &&
                  particleTexture.GetPixel(particleTexture.width / 2, particleTexture.height / 2).a >= 0.9f,
                "Burst material uses a readable circular alpha texture, not a solid square");
            ParticleSystem.MainModule burstMain = effectRoot.transform.GetChild(0).GetComponent<ParticleSystem>().main;
            ParticleSystem.EmissionModule throwEmission = effectRoot.transform.GetChild(0).GetComponent<ParticleSystem>().emission;
            Check(burstMain.startSize.constantMax <= 0.08f && burstMain.startLifetime.constantMax <= 0.09f &&
                  Mathf.Approximately(throwEmission.GetBurst(0).count.constant, 3f) &&
                  burstRenderer.sortingOrder == 12,
                "Throw spark count, size, lifetime and sprite sorting stay subtle");
            Check(audioSource.isPlaying, "ThrowStarted plays its short audio cue");
            int resultBefore = fixture.ResultCount;
            yield return WaitForResult(fixture, resultBefore, 3f);
            Check(fixture.LastResult.Outcome == KnifeHitOutcome.SuccessfulHit && effectRoot.transform.childCount >= 3,
                "Successful attachment and Victory emit independent hit and result effects");
            Check(FeedbackBurstsMeetPresentationBudget(effectRoot.transform),
                "Impact and Victory bursts use transparent URP material, restrained count/size/lifetime and shrink/fade");
            Check(fixture.Controller.VictoryPanel.transform.localScale.x < 1f,
                "Victory panel starts its short unscaled result animation");

            yield return WaitSeconds(1f);
            Check(effectRoot.transform.childCount == 0 &&
                  Mathf.Approximately(fixture.Controller.VictoryPanel.transform.localScale.x, 1f),
                "Particle bursts and result animation finish and clean up");

            fixture.Controller.RetryButton.onClick.Invoke();
            yield return null;
            feedback.enabled = false;
            TriggerGameplayThrow(fixture);
            Check(effectRoot.transform.childCount == 0, "Disabling feedback unsubscribes its gameplay events");
            int nextResult = fixture.ResultCount;
            yield return WaitForResult(fixture, nextResult, 3f);
            feedback.enabled = true;
            fixture.Controller.RetryButton.onClick.Invoke();
            yield return null;
            TriggerGameplayThrow(fixture);
            Check(effectRoot.transform.childCount == 1, "Re-enabling feedback subscribes once without duplicate bursts");
            DestroyFixtures();
        }

        private static bool FeedbackBurstsMeetPresentationBudget(Transform root)
        {
            for (int i = 0; i < root.childCount; i++)
            {
                ParticleSystem particles = root.GetChild(i).GetComponent<ParticleSystem>();
                ParticleSystemRenderer renderer = root.GetChild(i).GetComponent<ParticleSystemRenderer>();
                if (particles == null || renderer == null || renderer.sharedMaterial == null ||
                    renderer.sharedMaterial.shader == null ||
                    renderer.sharedMaterial.shader.name != "Universal Render Pipeline/Particles/Unlit" ||
                    !renderer.sharedMaterial.IsKeywordEnabled("_SURFACE_TYPE_TRANSPARENT") ||
                    renderer.sortingLayerName != "Default" || renderer.sortingOrder != 12)
                    return false;

                ParticleSystem.MainModule main = particles.main;
                ParticleSystem.EmissionModule emission = particles.emission;
                var bursts = new ParticleSystem.Burst[1];
                int burstCount = emission.GetBursts(bursts);
                if (main.startSize.constantMax > 0.16f || main.startLifetime.constantMax > 0.24f ||
                    !particles.sizeOverLifetime.enabled || !particles.colorOverLifetime.enabled ||
                    burstCount != 1 || bursts[0].count.constant > 14f)
                    return false;
            }
            return root.childCount >= 3;
        }

        // Mô phỏng 24 lượt chơi với nhịp bấm ngẫu nhiên kiểu người chơi để kiểm chứng độ khó có cả thắng lẫn thua.
        private static IEnumerator TestDifficultySimulation()
        {
            const int simulatedRuns = 24;
            const double reactionMinimum = 0.45;
            const double reactionMaximum = 1.35;
            var random = new System.Random(90210);
            var successDurations = new List<float>();
            int victories = 0;
            Fixture fixture = CreateFixture(2, 8, 15f, 90f, 0.2f);

            for (int run = 0; run < simulatedRuns; run++)
            {
                int runResultBefore = fixture.RunResultCount;
                for (int throwIndex = 0; throwIndex < 8; throwIndex++)
                {
                    int resultBefore = fixture.ResultCount;
                    TriggerGameplayThrow(fixture);
                    yield return WaitForResult(fixture, resultBefore, 2f);
                    if (fixture.Controller.State == KnifeHitController.GameState.Victory ||
                        fixture.Controller.State == KnifeHitController.GameState.Defeat)
                        break;

                    float reactionDelay = (float)(reactionMinimum +
                        random.NextDouble() * (reactionMaximum - reactionMinimum));
                    yield return WaitSeconds(reactionDelay);
                }

                bool ended = fixture.Controller.State == KnifeHitController.GameState.Victory ||
                             fixture.Controller.State == KnifeHitController.GameState.Defeat;
                Check(ended && fixture.RunResultCount == runResultBefore + 1,
                    "Simulated run " + (run + 1) + " reaches exactly one terminal RunResult");
                if (fixture.LastRunResult.Outcome == KnifeHitRunOutcome.Victory)
                {
                    victories++;
                    successDurations.Add(fixture.LastRunResult.DurationSeconds);
                }

                fixture.Controller.RetryButton.onClick.Invoke();
                yield return null;
                Check(fixture.Controller.State == KnifeHitController.GameState.Ready &&
                      fixture.Target.EmbeddedKnifeCount == 2,
                    "Simulation reset " + (run + 1) + " restores the two-knife baseline");
            }

            successDurations.Sort();
            float median = successDurations.Count == 0 ? 0f :
                successDurations.Count % 2 == 1
                    ? successDurations[successDurations.Count / 2]
                    : (successDurations[successDurations.Count / 2 - 1] +
                       successDurations[successDurations.Count / 2]) * 0.5f;
            float mean = successDurations.Count == 0 ? 0f : successDurations.ToArray().Average();
            Check(victories > 0 && victories < simulatedRuns,
                "Seeded cadence includes both successful and failed runs");
            Record("BALANCE", "Seeded player-cadence simulation", "PASS",
                string.Format(System.Globalization.CultureInfo.InvariantCulture,
                    "runs={0}; interval={1:F2}-{2:F2}s; wins={3} ({4:P0}); successful duration mean={5:F2}s, median={6:F2}s; config=8 knives/2 initial/90deg-s/15u-s/0.2s",
                    simulatedRuns, reactionMinimum, reactionMaximum, victories,
                    (float)victories / simulatedRuns, mean, median));
            DestroyFixtures();
        }

        private static IEnumerator TestSuccessfulThrow()
        {
            Fixture fixture = CreateFixture(0, 8, 60f, 0.001f, 0.01f);
            yield return null;
            Check(fixture.Controller.IsCoreGameplayReady && fixture.Controller.State == KnifeHitController.GameState.Ready,
                "Runtime fixture is wired and starts in Ready");
            int resultsBefore = fixture.ResultCount;
            TriggerGameplayThrow(fixture);
            yield return WaitForResult(fixture, resultsBefore, 3f);
            Check(fixture.LastResult.Outcome == KnifeHitOutcome.SuccessfulHit,
                "Production throw-request handler starts a projectile that reaches a real swept wood collision");
            Check(fixture.Controller.RemainingKnives == 7 && fixture.Target.EmbeddedKnifeCount == 1,
                "Successful hit adds one embedded knife and decrements the counter once");
            Check(fixture.LastResult.RemainingKnives == 7 && fixture.ResultCount == resultsBefore + 1,
                "Exactly one success result carries the updated counter");
            Transform attached = fixture.Target.EmbeddedKnives.GetChild(0);
            KnifeHitCollision.BladeShape shape = KnifeHitCollision.BladeShape.FromSprite(attached.GetComponent<SpriteRenderer>().sprite);
            Vector2 actualTip = fixture.Target.TargetRoot.InverseTransformPoint(attached.TransformPoint(shape.TipOffset));
            Vector2 expectedTip = fixture.LastResult.TargetLocalContactPoint -
                                  fixture.LastResult.TargetLocalContactPoint.normalized * fixture.Config.KnifeEmbedDepth;
            Check(Vector2.Distance(actualTip, expectedTip) < 0.005f,
                "Attached sprite tip is within tolerance at the configured inset depth without sideways pivot offset");
            Check(attached.IsChildOf(fixture.Target.EmbeddedKnives) && !attached.GetComponent<KnifeHitProjectile>().IsFlying,
                "Same projectile is stopped and parented under EmbeddedKnives");
            Check(CountFlying(fixture.ProjectileRoot) == 0, "Successful projectile leaves no active flight object");
        }

        private static IEnumerator TestInitialKnifeCollision()
        {
            Fixture fixture = CreateFixture(2, 8, 60f, 0.001f, 0.01f, true, new[] { -90f, 60f });
            yield return null;
            int startCount = fixture.Target.EmbeddedKnives.childCount;
            int resultsBefore = fixture.ResultCount;
            TriggerGameplayThrow(fixture);
            yield return WaitForResult(fixture, resultsBefore, 3f);
            Check(fixture.LastResult.Outcome == KnifeHitOutcome.KnifeCollision,
                "Incoming blade hits an initial embedded knife before wood contact");
            Check(fixture.Controller.State == KnifeHitController.GameState.Defeat && fixture.Controller.RemainingKnives == 8,
                "Initial knife collision enters Defeat without decrementing the counter");
            Check(fixture.Target.EmbeddedKnives.childCount == startCount,
                "Failed throw adds no knife (before=" + startCount + ", after=" + fixture.Target.EmbeddedKnives.childCount + ")");
            Check(CountFlying(fixture.ProjectileRoot) == 0,
                "Failed throw leaves no flying projectile (count=" + CountFlying(fixture.ProjectileRoot) + ")");
            Check(!fixture.Input.enabled, "Defeat locks the throw input");
        }

        private static IEnumerator TestNewKnifeCollision()
        {
            Fixture fixture = CreateFixture(0, 8, 60f, 0.001f, 0.01f);
            yield return null;
            int before = fixture.ResultCount;
            TriggerGameplayThrow(fixture);
            yield return WaitForResult(fixture, before, 3f);
            Check(fixture.LastResult.Outcome == KnifeHitOutcome.SuccessfulHit && fixture.Target.EmbeddedKnifeCount == 1,
                "First projectile completes a real successful attachment");

            before = fixture.ResultCount;
            TriggerGameplayThrow(fixture);
            yield return WaitForResult(fixture, before, 3f);
            Check(fixture.LastResult.Outcome == KnifeHitOutcome.KnifeCollision,
                "Second real throw detects the knife attached by the first throw");
            Check(fixture.Controller.RemainingKnives == 7 && fixture.Target.EmbeddedKnifeCount == 1,
                "New-knife collision neither decrements remaining count nor duplicates attachment");
        }

        private static IEnumerator TestFullVictory()
        {
            Fixture fixture = CreateFixture(2, 8, 60f, 0.001f, 0.005f);
            yield return null;
            for (int throwIndex = 0; throwIndex < 8; throwIndex++)
            {
                Check(FindSafeTargetAngle(fixture, 1f, out float safeAngle),
                    "Production collision query finds a safe lane for victory throw " + (throwIndex + 1));
                SetTargetAngle(fixture.Target, safeAngle);
                yield return null;
                int before = fixture.ResultCount;
                TriggerGameplayThrow(fixture);
                yield return WaitForResult(fixture, before, 3f);
                Check(fixture.LastResult.Outcome == KnifeHitOutcome.SuccessfulHit,
                    "Victory throw " + (throwIndex + 1) + " reaches wood through the selected lane");
                Check(fixture.Controller.RemainingKnives == 7 - throwIndex &&
                      fixture.Target.EmbeddedKnifeCount == 3 + throwIndex,
                    "Victory throw " + (throwIndex + 1) + " adds/decrements exactly once");
            }
            Check(fixture.Controller.State == KnifeHitController.GameState.Victory && fixture.Controller.RemainingKnives == 0,
                "Eight successful throws reach Victory with zero remaining");
            Check(fixture.Target.EmbeddedKnifeCount == 10, "Two initial plus eight thrown knives produce exactly ten attachments");
            int resultCount = fixture.ResultCount;
            TriggerGameplayThrow(fixture);
            yield return WaitFrames(2);
            yield return WaitFrames(3);
            Check(fixture.ResultCount == resultCount && CountFlying(fixture.ProjectileRoot) == 0,
                "Victory cannot accept another throw or publish another result");
        }

        // Kiểm tra 20 chu kỳ thắng -> bấm Retry -> reset và thêm 1 lượt thua để đảm bảo không rò rỉ listener hay dao thừa.
        private static IEnumerator TestGameLoopAndRetry()
        {
            Fixture fixture = CreateFixture(2, 2, 120f, 0.001f, 0.01f);
            yield return null;
            Quaternion initialRotation = fixture.Target.TargetRoot.localRotation;
            int runResultStart = fixture.RunResultCount;

            for (int cycle = 0; cycle < 20; cycle++)
            {
                for (int throwIndex = 0; throwIndex < 2; throwIndex++)
                {
                    Check(FindSafeTargetAngle(fixture, 2f, out float safeAngle),
                        "Retry cycle " + (cycle + 1) + " finds a safe target lane for throw " + (throwIndex + 1));
                    SetTargetAngle(fixture.Target, safeAngle);
                    yield return null;
                    int resultBefore = fixture.ResultCount;
                    TriggerGameplayThrow(fixture);
                    yield return WaitForResult(fixture, resultBefore, 3f);
                    Check(fixture.LastResult.Outcome == KnifeHitOutcome.SuccessfulHit,
                        "Retry cycle " + (cycle + 1) + " completes throw " + (throwIndex + 1) + " through real collision");
                }

                Check(fixture.Controller.State == KnifeHitController.GameState.Victory &&
                      fixture.Controller.SuccessfulThrowCount == 2 && fixture.Controller.RemainingKnives == 0,
                    "Run " + (cycle + 1) + " reaches Victory from actual throws");
                Check(fixture.RunResultCount == runResultStart + cycle + 1 &&
                      fixture.LastRunResult.Outcome == KnifeHitRunOutcome.Victory &&
                      fixture.LastRunResult.SuccessfulThrowCount == 2,
                    "RunCompleted publishes one Victory summary with the successful throw count");
                Check(fixture.Controller.ResultPanel.activeSelf && fixture.Controller.VictoryPanel.activeSelf &&
                      !fixture.Controller.DefeatPanel.activeSelf && fixture.Controller.RetryButton.interactable,
                    "Victory displays only its result panel and enables Retry");
                Check(!fixture.Target.enabled && !fixture.Input.enabled && CountFlying(fixture.ProjectileRoot) == 0,
                    "Victory stops target rotation, disables input and leaves no flying projectile");

                fixture.Controller.RetryButton.onClick.Invoke();
                yield return null;
                Check(fixture.Controller.State == KnifeHitController.GameState.Ready &&
                      fixture.Controller.RemainingKnives == 2 && fixture.Controller.SuccessfulThrowCount == 0,
                    "Retry returns Victory to Ready and resets the counters");
                Check(fixture.Target.enabled && Quaternion.Angle(fixture.Target.TargetRoot.localRotation, initialRotation) < 0.01f,
                    "Retry re-enables rotation at the original target angle");
                Check(fixture.Target.EmbeddedKnives.childCount == 2 && fixture.Target.EmbeddedKnifeCount == 2,
                    "Retry removes only the run's attachments and restores the two original knives");
                Check(!fixture.Controller.ResultPanel.activeSelf && !fixture.Controller.VictoryPanel.activeSelf &&
                      !fixture.Controller.DefeatPanel.activeSelf &&
                      fixture.Controller.RetryButton.onClick.GetPersistentEventCount() == 0,
                    "Retry hides result UI and uses no serialized duplicate listener");
                Check(fixture.Controller.KnifeCounter != null && fixture.Controller.SuccessfulThrowCounter != null &&
                      fixture.Controller.InstructionText != null &&
                      fixture.Controller.KnifeCounter.transform.parent.Find("ThrowProgressBar") == null,
                    "Retry keeps both counters/instructions with no progress bar or stale UI reference");
                Check(fixture.Input.enabled && CountFlying(fixture.ProjectileRoot) == 0,
                    "Retry restores input and clears all previous projectiles");
            }

            Check(FindCollidingTargetAngle(fixture, out float collisionAngle),
                "The initial embedded knives provide a real Defeat collision lane after repeated resets");
            SetTargetAngle(fixture.Target, collisionAngle);
            yield return null;
            int throwBefore = fixture.ResultCount;
            TriggerGameplayThrow(fixture);
            yield return WaitForResult(fixture, throwBefore, 3f);
            Check(fixture.Controller.State == KnifeHitController.GameState.Defeat &&
                  fixture.LastRunResult.Outcome == KnifeHitRunOutcome.Defeat &&
                  fixture.RunResultCount == runResultStart + 21,
                "Defeat publishes one independent RunResult after a real knife collision");
            Check(fixture.Controller.DefeatPanel.activeSelf && !fixture.Controller.VictoryPanel.activeSelf &&
                  fixture.Controller.SuccessfulThrowCount == 0 && fixture.Controller.RemainingKnives == 2,
                "Defeat presents its own panel and preserves run progress/counters");
            Check(!fixture.Target.enabled && !fixture.Input.enabled && CountFlying(fixture.ProjectileRoot) == 0,
                "Defeat stops rotation/input and cleans the colliding projectile");

            fixture.Controller.RetryButton.onClick.Invoke();
            yield return null;
            Check(fixture.Controller.State == KnifeHitController.GameState.Ready &&
                  fixture.Target.EmbeddedKnives.childCount == 2 && fixture.Input.enabled &&
                  !fixture.Controller.ResultPanel.activeSelf,
                "Retry after Defeat restores the original scene gameplay setup");
            Check(fixture.RunResultCount == runResultStart + 21,
                "Retry itself does not emit a duplicate RunCompleted callback");
        }

        private static IEnumerator TestReverseRotation()
        {
            Fixture fixture = CreateFixture(0, 8, 30f, -90f, 0.01f);
            yield return WaitFrames(2);
            float before = fixture.Target.TargetRoot.eulerAngles.z;
            yield return WaitSeconds(0.15f);
            float delta = Mathf.DeltaAngle(before, fixture.Target.TargetRoot.eulerAngles.z);
            Check(delta < -5f, "Target rotates in the configured negative direction");
            int resultIndex = fixture.ResultCount;
            TriggerGameplayThrow(fixture);
            yield return WaitForResult(fixture, resultIndex, 3f);
            Check(fixture.LastResult.Outcome == KnifeHitOutcome.SuccessfulHit,
                "Swept wood collision succeeds while target rotates in reverse");
        }

        private static IEnumerator TestHighSpeeds()
        {
            float[] speeds = { 15f, 30f, 60f };
            foreach (float speed in speeds)
            {
                Fixture fixture = CreateFixture(0, 8, speed, 0.001f, 0.01f);
                yield return null;
                int before = fixture.ResultCount;
                TriggerGameplayThrow(fixture);
                yield return WaitForResult(fixture, before, 3f);
                Check(fixture.LastResult.Outcome == KnifeHitOutcome.SuccessfulHit,
                    "Actual Play Mode swept collision succeeds at " + speed + " units/s");
                Check(fixture.Controller.RemainingKnives == 7 && CountFlying(fixture.ProjectileRoot) == 0,
                    "Speed " + speed + " resolves once and cleans up the flying object");
                DestroyFixtures();
                yield return null;
            }
        }

        private static IEnumerator TestBoundaryAngles()
        {
            float[] angles = { 359f, 0f, 1f };
            float[] speeds = { 90f, -90f };
            foreach (float speed in speeds)
            foreach (float angle in angles)
            {
                Fixture fixture = CreateFixture(0, 8, 60f, speed, 0.01f);
                fixture.Target.TargetRoot.rotation = Quaternion.Euler(0f, 0f, angle);
                yield return null;
                float before = fixture.Target.TargetRoot.eulerAngles.z;
                yield return WaitSeconds(0.04f);
                float delta = Mathf.DeltaAngle(before, fixture.Target.TargetRoot.eulerAngles.z);
                Check(speed > 0f ? delta > 0f : delta < 0f,
                    "Target crosses angle " + angle + " degrees in the " + (speed > 0f ? "positive" : "negative") + " direction");
                int resultIndex = fixture.ResultCount;
                TriggerGameplayThrow(fixture);
                yield return WaitForResult(fixture, resultIndex, 3f);
                Check(fixture.LastResult.Outcome == KnifeHitOutcome.SuccessfulHit,
                    "Swept wood collision succeeds near angle " + angle + " at rotation speed " + speed);
                DestroyFixtures();
                yield return null;
            }
        }

        private static IEnumerator TestInputAndResultUniqueness()
        {
            Fixture duplicateFixture = CreateFixture(0, 8, 60f, 0.001f, 0.4f);
            yield return null;
            int duplicateBefore = duplicateFixture.ResultCount;
            TriggerGameplayThrow(duplicateFixture);
            TriggerGameplayThrow(duplicateFixture);
            yield return WaitFrames(2);
            Check(CountFlying(duplicateFixture.ProjectileRoot) == 1,
                "Repeated throw requests while a projectile is active create only one projectile");
            yield return WaitForResult(duplicateFixture, duplicateBefore, 3f);
            Check(duplicateFixture.ResultCount == duplicateBefore + 1,
                "One active projectile publishes a single result");
            TriggerGameplayThrow(duplicateFixture);
            Check(duplicateFixture.ResultCount == duplicateBefore + 1 && CountFlying(duplicateFixture.ProjectileRoot) == 0,
                "Cooldown rejects an immediate additional throw request");
            Check(duplicateFixture.Controller.RemainingKnives == 7,
                "Rejected cooldown request cannot decrement the counter twice");
        }

        private static IEnumerator TestCleanup()
        {
            Fixture fixture = CreateFixture(0, 8, 15f, 0.001f, 0.01f);
            yield return null;
            TriggerGameplayThrow(fixture);
            yield return WaitFrames(2);
            Check(CountFlying(fixture.ProjectileRoot) == 1, "A projectile is active before controller disable");
            fixture.Controller.enabled = false;
            yield return WaitFrames(2);
            Check(CountFlying(fixture.ProjectileRoot) == 0, "Disabling controller destroys the transient projectile");
            Check(!fixture.Input.enabled, "Disabling controller releases/disables the Input System action");
            fixture.Controller.enabled = true;
            yield return null;
            Check(fixture.Input.enabled, "Re-enabling a nonterminal controller re-enables input exactly once");

            UnityEngine.SceneManagement.Scene cleanupScene = SceneManager.CreateScene("KH04_Cleanup_Unload_Test");
            SceneManager.MoveGameObjectToScene(fixture.Root, cleanupScene);
            AsyncOperation unload = SceneManager.UnloadSceneAsync(cleanupScene);
            if (unload == null) throw new InvalidOperationException("Cleanup test scene unload was not started.");
            while (!unload.isDone) yield return null;
            Check(fixture.Root == null && fixture.Controller == null && fixture.Input == null,
                "Unloading a runtime fixture scene destroys controller/input and releases their lifecycle subscriptions");
            Check(GameObject.Find("KH04_Runtime_Test_Fixture") == null,
                "Runtime fixture scene unload removes all projectile/test GameObjects");
            DestroyFixtures();
            yield return WaitFrames(2);
        }

        // Đo thời gian xử lý va chạm (mean/p95/max ms) với 2, 5, 10 dao cắm sẵn ở các tốc độ 15, 30, 60 units/s và ghi CSV.
        private static IEnumerator TestPerformance()
        {
            File.WriteAllText(PerformancePath, "embedded_knives,projectile_speed_units_s,samples,mean_ms,p95_ms,max_ms,substeps_estimate,gc_allocation_bytes\n");
            int[] counts = { 2, 5, 10 };
            float[] speeds = { 15f, 30f, 60f };
            foreach (int count in counts)
            foreach (float speed in speeds)
            {
                Fixture fixture = CreateFixture(count, 8, speed, 0.001f, 0.01f);
                for (int i = fixture.Target.EmbeddedKnifeCount; i < count; i++)
                    AddEmbeddedKnife(fixture, 35f + i * (240f / Mathf.Max(1, count)));
                yield return null;
                KnifeHitProjectile probe = Object.Instantiate(fixture.ProjectilePrefab,
                    new Vector3(0f, -1.55f, 0f), Quaternion.identity, fixture.ProjectileRoot);
                probe.Initialize(speed);
                float frameTravel = speed / 60f;
                SetAutoProperty(probe, "PreviousPosition", new Vector3(0f, -1.55f, 0f));
                SetAutoProperty(probe, "CurrentPosition", new Vector3(0f, -1.55f + frameTravel, 0f));
                SetField(fixture.Target, "rotationStepDegrees", 0f);

                const int samples = 40;
                var elapsed = new List<double>(samples);
                for (int sample = 0; sample < samples; sample++)
                {
                    Stopwatch stopwatch = Stopwatch.StartNew();
                    bool hit = fixture.Target.TryFindFirstHit(probe, out _);
                    stopwatch.Stop();
                    Check(hit, "Performance sample resolves target path with " + count + " knives at " + speed + " units/s");
                    elapsed.Add(stopwatch.Elapsed.TotalMilliseconds);
                }
                elapsed.Sort();
                double mean = elapsed.Average();
                double p95 = elapsed[Mathf.Clamp(Mathf.CeilToInt(samples * 0.95f) - 1, 0, samples - 1)];
                double max = elapsed[elapsed.Count - 1];
                int substeps = Mathf.Max(1, Mathf.CeilToInt(frameTravel / fixture.Config.CollisionSweepStepDistance));
                File.AppendAllText(PerformancePath, string.Format(System.Globalization.CultureInfo.InvariantCulture,
                    "{0},{1},{2},{3:F6},{4:F6},{5:F6},{6},not-captured\n", count, speed, samples, mean, p95, max, substeps));
                Record("PERF", "Knife collision timing", "PASS",
                    string.Format(System.Globalization.CultureInfo.InvariantCulture,
                        "knives={0}; speed={1}; mean={2:F4}ms; p95={3:F4}ms; max={4:F4}ms; substeps~{5}; GC allocation not captured",
                        count, speed, mean, p95, max, substeps));
                DestroyFixtures();
                yield return null;
            }
        }

        // ======================== Tạo Fixture Runtime & Helpers ========================
        // Gói các đối tượng tạm tạo ra cho mỗi test case Play Mode độc lập để dễ dọn dẹp sau khi chạy xong.
        private sealed class Fixture
        {
            public GameObject Root;
            public KnifeHitConfig Config;
            public KnifeHitTarget Target;
            public KnifeHitController Controller;
            public KnifeHitInput Input;
            public Transform ThrowOrigin;
            public Transform ProjectileRoot;
            public Transform KnifePreview;
            public KnifeHitProjectile ProjectilePrefab;
            public int ResultCount;
            public int RunResultCount;
            public KnifeHitThrowResult LastResult;
            public KnifeHitRunResult LastRunResult;
        }

        private static Fixture activeFixture;

        // Dựng một màn chơi KnifeHit cô lập trong RAM dùng config và prefab thật của module để test không làm bẩn scene gốc.
        private static Fixture CreateFixture(int initialKnives, int requiredKnives, float projectileSpeed,
            float rotationSpeed, float cooldown, bool addInitialKnives = true, float[] initialAngles = null)
        {
            DestroyFixtures();
            KnifeHitConfig sourceConfig = AssetDatabase.LoadAssetAtPath<KnifeHitConfig>(ConfigPath);
            GameObject projectileAsset = AssetDatabase.LoadAssetAtPath<GameObject>(ProjectilePath);
            Sprite knifeSprite = AssetDatabase.LoadAssetAtPath<Sprite>(KnifeSpritePath);
            Sprite targetSprite = AssetDatabase.LoadAssetAtPath<Sprite>(TargetSpritePath);
            if (sourceConfig == null || projectileAsset == null || knifeSprite == null || targetSprite == null)
                throw new FileNotFoundException("Knife Hit runtime fixture assets are incomplete.");

            var fixture = new Fixture();
            fixture.Config = Object.Instantiate(sourceConfig);
            fixture.Config.name = "KH04_Test_Config_RuntimeOnly";
            SetField(fixture.Config, "requiredKnifeCount", requiredKnives);
            SetField(fixture.Config, "initialEmbeddedKnifeCount", initialKnives);
            SetField(fixture.Config, "projectileSpeed", projectileSpeed);
            SetField(fixture.Config, "rotationSpeedDegreesPerSecond", rotationSpeed);
            SetField(fixture.Config, "throwCooldown", cooldown);
            SetField(fixture.Config, "targetRadius", 1.28f);
            SetField(fixture.Config, "collisionAngleThreshold", 0.12f);
            SetField(fixture.Config, "collisionDistancePadding", 0.01f);
            SetField(fixture.Config, "collisionSweepStepDistance", 0.01f);
            SetField(fixture.Config, "knifeEmbedDepth", 0.1f);
            SetField(fixture.Config, "embeddedKnifeScale", sourceConfig.EmbeddedKnifeScale);
            if (!fixture.Config.IsValid) throw new InvalidOperationException("Runtime-only test config is invalid.");

            fixture.Root = new GameObject("KH04_Runtime_Test_Fixture");
            fixture.Root.SetActive(false);
            GameObject targetObject = NewChild(fixture.Root.transform, "TargetRoot");
            GameObject targetVisualObject = NewChild(targetObject.transform, "TargetVisual");
            SpriteRenderer targetRenderer = targetVisualObject.AddComponent<SpriteRenderer>();
            targetRenderer.sprite = targetSprite;
            GameObject embeddedObject = NewChild(targetObject.transform, "EmbeddedKnives");
            fixture.Target = targetObject.AddComponent<KnifeHitTarget>();
            SetField(fixture.Target, "targetRoot", targetObject.transform);
            SetField(fixture.Target, "targetVisual", targetRenderer);
            SetField(fixture.Target, "embeddedKnives", embeddedObject.transform);
            SetField(fixture.Target, "config", fixture.Config);

            GameObject throwOriginObject = NewChild(fixture.Root.transform, "ThrowOrigin");
            throwOriginObject.transform.position = new Vector3(0f, -4f, 0f);
            fixture.ThrowOrigin = throwOriginObject.transform;
            GameObject projectileRootObject = NewChild(fixture.Root.transform, "ProjectileRoot");
            fixture.ProjectileRoot = projectileRootObject.transform;
            GameObject previewObject = NewChild(fixture.Root.transform, "KnifePreview");
            previewObject.AddComponent<SpriteRenderer>().sprite = knifeSprite;
            previewObject.transform.localScale = Vector3.one * fixture.Config.EmbeddedKnifeScale;
            fixture.KnifePreview = previewObject.transform;

            GameObject canvasObject = NewChild(fixture.Root.transform, "TestCanvas");
            canvasObject.AddComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            GameObject counterObject = NewChild(canvasObject.transform, "KnifeCounter");
            Text counter = counterObject.AddComponent<Text>();
            GameObject successCounterObject = NewChild(canvasObject.transform, "SuccessfulThrowCounter");
            Text successCounter = successCounterObject.AddComponent<Text>();
            GameObject instructionObject = NewChild(canvasObject.transform, "InstructionText");
            Text instruction = instructionObject.AddComponent<Text>();
            GameObject resultPanel = NewChild(canvasObject.transform, "ResultPanel");
            resultPanel.AddComponent<Image>();
            GameObject victoryPanel = NewChild(resultPanel.transform, "VictoryPanel");
            victoryPanel.AddComponent<Image>();
            GameObject victoryTextObject = NewChild(victoryPanel.transform, "VictoryText");
            Text victoryText = victoryTextObject.AddComponent<Text>();
            GameObject defeatPanel = NewChild(resultPanel.transform, "DefeatPanel");
            defeatPanel.AddComponent<Image>();
            GameObject defeatTextObject = NewChild(defeatPanel.transform, "DefeatText");
            Text defeatText = defeatTextObject.AddComponent<Text>();
            GameObject buttonObject = NewChild(resultPanel.transform, "RetryButton");
            buttonObject.AddComponent<Image>();
            Button retry = buttonObject.AddComponent<Button>();

            GameObject controllerObject = NewChild(fixture.Root.transform, "KnifeHitController");
            fixture.Input = controllerObject.AddComponent<KnifeHitInput>();
            fixture.Controller = controllerObject.AddComponent<KnifeHitController>();
            fixture.ProjectilePrefab = projectileAsset.GetComponent<KnifeHitProjectile>();
            SetField(fixture.Controller, "config", fixture.Config);
            SetField(fixture.Controller, "target", fixture.Target);
            SetField(fixture.Controller, "throwOrigin", fixture.ThrowOrigin);
            SetField(fixture.Controller, "projectileRoot", fixture.ProjectileRoot);
            SetField(fixture.Controller, "knifePreview", fixture.KnifePreview);
            SetField(fixture.Controller, "input", fixture.Input);
            SetField(fixture.Controller, "projectilePrefab", fixture.ProjectilePrefab);
            SetField(fixture.Controller, "knifeCounter", counter);
            SetField(fixture.Controller, "successfulThrowCounter", successCounter);
            SetField(fixture.Controller, "instructionText", instruction);
            SetField(fixture.Controller, "resultPanel", resultPanel);
            SetField(fixture.Controller, "victoryPanel", victoryPanel);
            SetField(fixture.Controller, "victoryText", victoryText);
            SetField(fixture.Controller, "defeatPanel", defeatPanel);
            SetField(fixture.Controller, "defeatText", defeatText);
            SetField(fixture.Controller, "retryButton", retry);
            fixture.Controller.ThrowResolved += result =>
            {
                fixture.ResultCount++;
                fixture.LastResult = result;
            };
            fixture.Controller.RunCompleted += result =>
            {
                fixture.RunResultCount++;
                fixture.LastRunResult = result;
            };
            activeFixture = fixture;
            if (addInitialKnives)
            {
                float[] defaults = initialAngles ?? new[] { 60f, 120f, 30f, 150f, 0f, 180f, 45f, 135f, 15f, 165f };
                for (int i = 0; i < initialKnives; i++) AddEmbeddedKnife(fixture, defaults[i % defaults.Length]);
            }
            fixture.Root.SetActive(true);
            return fixture;
        }

        private static GameObject NewChild(Transform parent, string name)
        {
            var child = new GameObject(name);
            child.transform.SetParent(parent, false);
            return child;
        }

        private static void AddEmbeddedKnife(Fixture fixture, float radialAngleDegrees)
        {
            Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(KnifeSpritePath);
            KnifeHitCollision.BladeShape shape = KnifeHitCollision.BladeShape.FromSprite(sprite);
            Quaternion rotation = Quaternion.Euler(0f, 0f, radialAngleDegrees + 90f);
            Vector2 radial = new Vector2(Mathf.Cos(radialAngleDegrees * Mathf.Deg2Rad),
                Mathf.Sin(radialAngleDegrees * Mathf.Deg2Rad));
            Vector2 tip = radial * (fixture.Config.TargetRadius - fixture.Config.KnifeEmbedDepth);
            Vector2 rootPosition = tip - (Vector2)(rotation * Vector3.Scale(shape.TipOffset,
                Vector3.one * fixture.Config.EmbeddedKnifeScale));
            GameObject knife = NewChild(fixture.Target.EmbeddedKnives, "EmbeddedKnife_Test_" + fixture.Target.EmbeddedKnives.childCount);
            knife.transform.localPosition = rootPosition;
            knife.transform.localRotation = rotation;
            knife.transform.localScale = Vector3.one * fixture.Config.EmbeddedKnifeScale;
            knife.AddComponent<SpriteRenderer>().sprite = sprite;
        }

        private static bool FindSafeTargetAngle(Fixture fixture, float angleStep, out float safeAngle)
        {
            KnifeHitProjectile probe = Object.Instantiate(fixture.ProjectilePrefab,
                fixture.ThrowOrigin.position, Quaternion.identity, fixture.ProjectileRoot);
            probe.Initialize(fixture.Config.ProjectileSpeed);
            Vector3 start = fixture.ThrowOrigin.position;
            Vector3 end = new Vector3(0f, 0.5f, start.z);
            SetAutoProperty(probe, "PreviousPosition", start);
            SetAutoProperty(probe, "CurrentPosition", end);
            SetField(fixture.Target, "rotationStepDegrees", 0f);

            for (float angle = -180f; angle < 180f; angle += Mathf.Max(0.25f, angleStep))
            {
                SetTargetAngle(fixture.Target, angle);
                if (fixture.Target.TryFindFirstHit(probe, out KnifeHitCollision.SweepHit hit) &&
                    hit.Kind == KnifeHitCollision.HitKind.Target)
                {
                    safeAngle = angle;
                    probe.StopFlight();
                    Object.Destroy(probe.gameObject);
                    return true;
                }
            }
            probe.StopFlight();
            Object.Destroy(probe.gameObject);
            safeAngle = 0f;
            return false;
        }

        private static bool FindCollidingTargetAngle(Fixture fixture, out float collisionAngle)
        {
            KnifeHitProjectile probe = Object.Instantiate(fixture.ProjectilePrefab,
                fixture.ThrowOrigin.position, Quaternion.identity, fixture.ProjectileRoot);
            probe.Initialize(fixture.Config.ProjectileSpeed);
            Vector3 start = fixture.ThrowOrigin.position;
            Vector3 end = new Vector3(0f, 0.5f, start.z);
            SetAutoProperty(probe, "PreviousPosition", start);
            SetAutoProperty(probe, "CurrentPosition", end);
            SetField(fixture.Target, "rotationStepDegrees", 0f);

            for (float angle = -180f; angle < 180f; angle += 1f)
            {
                SetTargetAngle(fixture.Target, angle);
                if (fixture.Target.TryFindFirstHit(probe, out KnifeHitCollision.SweepHit hit) &&
                    hit.Kind == KnifeHitCollision.HitKind.EmbeddedKnife)
                {
                    collisionAngle = angle;
                    probe.StopFlight();
                    Object.Destroy(probe.gameObject);
                    return true;
                }
            }

            probe.StopFlight();
            Object.Destroy(probe.gameObject);
            collisionAngle = 0f;
            return false;
        }

        // Đặt góc mục tiêu đồng thời đồng bộ trạng thái góc trước/hiện tại trong KnifeHitTarget để swept collision tính đúng ngay lập tức.
        private static void SetTargetAngle(KnifeHitTarget target, float angle)
        {
            Quaternion rotation = Quaternion.Euler(0f, 0f, angle);
            target.TargetRoot.rotation = rotation;
            SetField(target, "previousRootPosition", target.TargetRoot.position);
            SetField(target, "currentRootPosition", target.TargetRoot.position);
            SetField(target, "previousRootRotation", rotation);
            SetField(target, "currentRootRotation", rotation);
            SetField(target, "rotationStepDegrees", 0f);
        }

        private static int CountFlying(Transform projectileRoot)
        {
            return projectileRoot == null ? 0 : projectileRoot.GetComponentsInChildren<KnifeHitProjectile>(true)
                .Count(projectile => projectile != null && projectile.IsFlying);
        }

        // NOTE: Gọi trực tiếp HandleThrowRequested qua reflection vì sự kiện Input ảo từ Editor không đi tới InputAction của Player trong batchmode.
        private static void TriggerGameplayThrow(Fixture fixture)
        {
            MethodInfo requestThrow = typeof(KnifeHitController).GetMethod("HandleThrowRequested",
                BindingFlags.Instance | BindingFlags.NonPublic);
            if (requestThrow == null) throw new MissingMethodException(typeof(KnifeHitController).FullName,
                "HandleThrowRequested");
            requestThrow.Invoke(fixture.Controller, null);
        }

        private static IEnumerator WaitForResult(Fixture fixture, int before, float timeoutSeconds)
        {
            float end = Time.realtimeSinceStartup + timeoutSeconds;
            while (fixture.ResultCount <= before && Time.realtimeSinceStartup < end) yield return null;
            if (fixture.ResultCount <= before)
            {
                InputAction throwAction = GetFieldValue<InputAction>(fixture.Input, "throwAction");
                throw new TimeoutException("No KnifeHitThrowResult arrived within " + timeoutSeconds +
                    " seconds. Input enabled=" +
                    fixture.Input.enabled + ", state=" + fixture.Controller.State +
                    ", action enabled=" + (throwAction != null && throwAction.enabled) +
                    ", binding controls=" + (throwAction != null ? throwAction.controls.Count : -1) +
                    ", timeScale=" + Time.timeScale + ", frame=" + Time.frameCount + ".");
            }
        }

        private static IEnumerator WaitFrames(int frames)
        {
            for (int i = 0; i < frames; i++) yield return null;
        }

        private static IEnumerator WaitSeconds(float seconds)
        {
            float end = Time.realtimeSinceStartup + seconds;
            while (Time.realtimeSinceStartup < end) yield return null;
        }

        private static void DestroyFixtures()
        {
            if (activeFixture == null) return;
            if (activeFixture.Root != null) Object.Destroy(activeFixture.Root);
            if (activeFixture.Config != null) Object.Destroy(activeFixture.Config);
            activeFixture = null;
        }

        private static void SetField(object target, string name, object value)
        {
            if (target == null) throw new ArgumentNullException(nameof(target));
            FieldInfo field = target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
            if (field == null) throw new MissingFieldException(target.GetType().FullName, name);
            field.SetValue(target, value);
        }

        private static T GetFieldValue<T>(object target, string name) where T : class
        {
            if (target == null) return null;
            FieldInfo field = target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
            return field != null ? field.GetValue(target) as T : null;
        }

        private static void SetAutoProperty(object target, string propertyName, object value)
        {
            SetField(target, "<" + propertyName + ">k__BackingField", value);
        }

        // ======================== Xuất Báo cáo & Bằng chứng Kiểm thử ========================
        // Tổng hợp kết quả phiên chạy thành file Markdown báo cáo, JUnit-style XML (Edit/Play) và CSV hiệu năng.
        private static void WriteEvidence(int passes, int failures)
        {
            string prefix = EvidencePrefix();
            string[] lines = File.Exists(SessionPath) ? File.ReadAllLines(SessionPath) : Array.Empty<string>();
            var report = new StringBuilder();
            report.AppendLine("# Knife Hit Automated Regression Report");
            report.AppendLine();
            report.AppendLine("- Unity: " + Application.unityVersion);
            report.AppendLine("- Git HEAD at run start: " + (Environment.GetEnvironmentVariable("KH04_GIT_HEAD") ?? "not supplied"));
            report.AppendLine("- Result: " + (failures == 0 ? "PASS" : "FAIL"));
            report.AppendLine("- Passed assertions/results: " + passes);
            report.AppendLine("- Failed assertions/results: " + failures);
            report.AppendLine("- Runtime Console errors: " + (runtimeError ? "captured" : "none captured"));
            report.AppendLine("- Play Mode: real Unity Editor Play Mode executed by the Editor-only regression runner. Projectile movement, swept collision, attachment, failure and victory ran through production components.");
            report.AppendLine("- Input: the production action's Space and mouse-left binding paths and its same-frame request deduplication are checked in Play Mode. The callback is invoked via reflection because Editor-injected virtual-device events do not reach Player-mode InputActions in this batch setup. Play Mode collision scenarios invoke the production controller request handler via reflection; keyboard/mouse end-to-end input is not verified here.");
            report.AppendLine("- Limitations: visual judgement and player-build FPS are not tested. GC allocations were not measured.");
            report.AppendLine("- Human evidence: user supplied 12/12 PASS for KH-04-FIX-01, recorded separately from this automated run.");
            report.AppendLine();
            report.AppendLine("## Results");
            report.AppendLine();
            report.AppendLine("| Suite | Check | Result | Detail |");
            report.AppendLine("|---|---|---|---|");
            foreach (string line in lines)
            {
                string[] fields = line.Split('|');
                if (fields.Length < 4) continue;
                report.AppendLine("| " + fields[0] + " | " + fields[1] + " | " + fields[2] + " | " + fields[3].Replace("|", "/") + " |");
            }
            File.WriteAllText(Path.Combine(EvidenceDirectory, prefix + "_Automated_Test_Report.md"), report.ToString());
            WriteXml(Path.Combine(EvidenceDirectory, prefix + "_EditMode_Results.xml"), lines, "EDIT");
            WriteXml(Path.Combine(EvidenceDirectory, prefix + "_PlayMode_Results.xml"), lines, "PLAY");
            File.WriteAllText(Path.Combine(EvidenceDirectory, prefix + "_Regression_Report.md"),
                "# " + prefix + " Regression Summary\n\n" +
                "Automated suites cover the saved scene, runtime success/defeat/attachment/victory/retry, feedback lifecycle, reverse and boundary rotation, input bindings, cleanup, sprite geometry and swept collision. See `" + prefix + "_Automated_Test_Report.md` for per-assertion output.\n\n" +
                "User-reported manual result: 12/12 PASS for KH-04-FIX-01. Automated and manual evidence are kept separate.\n");
            if (File.Exists(PerformancePath))
                File.Copy(PerformancePath, Path.Combine(EvidenceDirectory, prefix + "_Performance_Report.csv"), true);
            AssetDatabase.Refresh();
        }

        private static string EvidencePrefix()
        {
            string requested = evidencePrefixOverride ?? Environment.GetEnvironmentVariable("KNIFE_HIT_EVIDENCE_PREFIX");
            return !string.IsNullOrWhiteSpace(requested) && requested.All(character => char.IsLetterOrDigit(character) || character == '_')
                ? requested.ToUpperInvariant() : "KH10";
        }

        private static void WriteXml(string path, string[] lines, string suite)
        {
            var xml = new StringBuilder();
            var selected = lines.Select(line => line.Split('|')).Where(fields => fields.Length >= 4 && fields[0] == suite).ToArray();
            int passed = selected.Count(fields => fields[2] == "PASS");
            int failed = selected.Count(fields => fields[2] == "FAIL");
            xml.AppendLine("<?xml version=\"1.0\" encoding=\"utf-8\"?>");
            xml.AppendLine("<test-run name=\"Knife Hit " + suite + "\" total=\"" + selected.Length + "\" passed=\"" + passed + "\" failed=\"" + failed + "\" result=\"" + (failed == 0 ? "Passed" : "Failed") + "\">");
            foreach (string[] fields in selected)
            {
                string name = SecurityElementEscape(fields[1]);
                string detail = SecurityElementEscape(fields[3]);
                xml.AppendLine("  <test-case name=\"" + name + "\" result=\"" + (fields[2] == "PASS" ? "Passed" : "Failed") + "\"><output>" + detail + "</output></test-case>");
            }
            xml.AppendLine("</test-run>");
            File.WriteAllText(path, xml.ToString());
        }

        private static string SecurityElementEscape(string value)
        {
            return System.Security.SecurityElement.Escape(value ?? string.Empty) ?? string.Empty;
        }
    }
}
