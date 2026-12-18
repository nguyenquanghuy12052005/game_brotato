using System;
using System.Collections.Generic;
using System.IO;
using MiniGames.KnifeHit;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MiniGames.KnifeHit.Editor
{
    // Bộ công cụ Editor (menu Tools/Minigame/Knife Hit/...) giúp dựng nền scene, nối reference và kiểm tra hợp lệ cho minigame Knife Hit.
    // Thiết kế theo hướng không phá hủy (non-destructive): chỉ bổ sung phần còn thiếu, không tự ý ghi đè tùy chỉnh sẵn có của người dùng.
    internal static class KnifeHitFoundationBuilder
    {
        // ======================== Hằng số Đường dẫn & Thông số Mặc định ========================
        private const string ScenePath = "Assets/Scenes/Minigames/KnifeHit.unity";
        private const string ModulePath = "Assets/Resources/Minigame/KnifeHit";
        private const string SpritesPath = ModulePath + "/Sprites";
        private const string AudioPath = ModulePath + "/Audio";
        private const string ConfigsPath = ModulePath + "/Configs";
        private const string MaterialsPath = ModulePath + "/Materials";
        private const string PrefabsPath = ModulePath + "/Prefabs";
        private const string ConfigPath = ConfigsPath + "/KnifeHitConfig.asset";
        private const string ParticleMaterialPath = MaterialsPath + "/KnifeHitParticles.mat";
        private const string ProjectilePath = PrefabsPath + "/KnifeHitProjectile.prefab";
        private const float DefaultKnifeVisualScale = 0.45f;
        private const float LegacyProjectileVisualScale = 0.28f;
        private const float LegacyEmbeddedKnifeScale = 0.18f;
        private const string TargetSpritePath = SpritesPath + "/TargetPlaceholder.png";
        private const string KnifeSpritePath = SpritesPath + "/KnifePlaceholder.png";
        private const string BackgroundSpritePath = SpritesPath + "/BackgroundPlaceholder.png";
        private const string ArtTargetSpritePath = SpritesPath + "/EnchantedLog.png";
        private const string ArtKnifeSpritePath = SpritesPath + "/FantasyDagger.png";
        private const string ArtBackgroundSpritePath = SpritesPath + "/EnchantedForest.png";
        private const string ParticleTexturePath = SpritesPath + "/ParticleSpark.png";

        // ======================== Menu Tools (Build, Validate, Setup & Capture) ========================
        // Tạo hoặc bổ sung đầy đủ asset, hierarchy, UI, âm thanh, VFX và kiểm tra lại toàn bộ scene KnifeHit.
        [MenuItem("Tools/Minigame/Knife Hit/Build Foundation")]
        private static void BuildFoundation()
        {
            try
            {
                if (!TryPrepareScene(out Scene scene, out bool wasLoaded)) return;
                if (!ConfirmRootAdoption(scene) || !ValidateExistingObjectPlacements(scene) ||
                    !ConfirmCameraAdjustment(scene))
                {
                    CloseIfOpenedHere(scene, wasLoaded);
                    Debug.LogWarning("[KnifeHit] Build Foundation đã hủy; không thay đổi scene hay asset.");
                    return;
                }

                EnsureFolder(SpritesPath);
                EnsureFolder(AudioPath);
                EnsureFolder(ConfigsPath);
                EnsureFolder(MaterialsPath);
                EnsureFolder(PrefabsPath);
                var createdAssets = new List<string>();
                var reusedAssets = new List<string>();

                Sprite targetSprite = LoadOrCreateSprite(TargetSpritePath, CreateTargetTexture,
                    createdAssets, reusedAssets);
                Sprite knifeSprite = LoadOrCreateSprite(KnifeSpritePath, CreateKnifeTexture,
                    createdAssets, reusedAssets);
                Sprite backgroundSprite = LoadOrCreateSprite(BackgroundSpritePath, CreateBackgroundTexture,
                    createdAssets, reusedAssets);
                Sprite artTarget = LoadAuthoredSprite(ArtTargetSpritePath, targetSprite, createdAssets, reusedAssets);
                Sprite artKnife = LoadAuthoredSprite(ArtKnifeSpritePath, knifeSprite, createdAssets, reusedAssets);
                Sprite artBackground = LoadAuthoredSprite(ArtBackgroundSpritePath, backgroundSprite, createdAssets, reusedAssets);
                KnifeHitConfig config = LoadOrCreateConfig(createdAssets, reusedAssets);
                float knifeVisualScale = EnsureKnifeVisibilityScale(config, createdAssets, reusedAssets);
                Texture2D particleTexture = LoadOrCreateParticleTexture(createdAssets, reusedAssets);
                Material particleMaterial = LoadOrCreateParticleMaterial(particleTexture, createdAssets, reusedAssets);
                AudioClip throwClip = LoadModuleAudio("KnifeThrow", createdAssets, reusedAssets);
                AudioClip embedClip = LoadModuleAudio("KnifeEmbed", createdAssets, reusedAssets);
                AudioClip clashClip = LoadModuleAudio("KnifeClash", createdAssets, reusedAssets);
                AudioClip victoryClip = LoadModuleAudio("KnifeVictory", createdAssets, reusedAssets);
                AudioClip defeatClip = LoadModuleAudio("KnifeDefeat", createdAssets, reusedAssets);
                EnsureProjectilePrefab(artKnife, knifeSprite, knifeVisualScale, createdAssets, reusedAssets);

                bool otherScenesLoaded = SceneManager.sceneCount > 1;
                EditorSceneManager.SetActiveScene(scene);
                var createdObjects = new List<string>();
                var reusedObjects = new List<string>();
                BuildSceneObjects(scene, artTarget, artKnife, artBackground, targetSprite, knifeSprite, config,
                    knifeVisualScale,
                    throwClip, embedClip, clashClip, victoryClip, defeatClip, particleMaterial,
                    createdObjects, reusedObjects);

                EditorSceneManager.MarkSceneDirty(scene);
                if (!EditorSceneManager.SaveScene(scene))
                    throw new IOException($"Không lưu được scene {ScenePath}.");

                EditorSceneManager.SetActiveScene(scene);
                string validation = ValidateScene(scene, out List<string> failures);
                if (failures.Count == 0)
                {
                    Debug.Log("[KnifeHit] BUILD FOUNDATION: PASS\n" +
                              $"Scene: {ScenePath}\nTạo object/component: {JoinOrNone(createdObjects)}\n" +
                              $"Dùng lại object: {JoinOrNone(reusedObjects)}\n" +
                              $"Tạo asset: {JoinOrNone(createdAssets)}\n" +
                              $"Giữ nguyên asset có sẵn: {JoinOrNone(reusedAssets)}\n" + validation);
                }
                else
                {
                    Debug.LogError("[KnifeHit] BUILD FOUNDATION: FAIL\n- " +
                                   string.Join("\n- ", failures) + "\n" + validation);
                }

                Selection.activeGameObject = FindUniqueByName(scene, "KnifeHitRoot");
                if (otherScenesLoaded)
                    Debug.Log("[KnifeHit] Scene được mở Additive để giữ nguyên các scene đang mở. " +
                              "Đóng scene khác trước khi vào Play Mode.");
            }
            catch (Exception exception)
            {
                Debug.LogError("[KnifeHit] BUILD FOUNDATION: FAIL — " + exception.Message);
                Debug.LogException(exception);
            }
        }

        // Kiểm tra cấu trúc scene, asset và Inspector references của nền móng KnifeHit mà không sửa đổi dữ liệu.
        [MenuItem("Tools/Minigame/Knife Hit/Validate Foundation")]
        private static void ValidateFoundation()
        {
            try
            {
                if (!File.Exists(ToFullPath(ScenePath)))
                    throw new FileNotFoundException("Không tìm thấy scene KH-02.", ScenePath);

                Scene scene = SceneManager.GetSceneByPath(ScenePath);
                if (!scene.IsValid() || !scene.isLoaded)
                {
                    Scene active = SceneManager.GetActiveScene();
                    if (active.IsValid() && active.isLoaded && active.isDirty &&
                        !EditorUtility.DisplayDialog("Knife Hit validation",
                            "Scene đang hoạt động có thay đổi chưa lưu. Validation sẽ mở KnifeHit Additive và không lưu scene đó. Tiếp tục?",
                            "Tiếp tục", "Hủy"))
                    {
                        Debug.LogWarning("[KnifeHit] VALIDATE FOUNDATION: CANCELLED.");
                        return;
                    }
                    scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
                }

                string report = ValidateScene(scene, out List<string> failures);
                if (failures.Count == 0)
                    Debug.Log("[KnifeHit] VALIDATE FOUNDATION: PASS\n" + report);
                else
                    Debug.LogError("[KnifeHit] VALIDATE FOUNDATION: FAIL\n- " + string.Join("\n- ", failures));
            }
            catch (Exception exception)
            {
                Debug.LogError("[KnifeHit] VALIDATE FOUNDATION: FAIL — " + exception.Message);
                Debug.LogException(exception);
            }
        }

        // Chụp ảnh màn hình Game View hiện tại vào thư mục Evidence khi đang chạy Play Mode.
        [MenuItem("Tools/Minigame/Knife Hit/Capture Game View Evidence")]
        private static void CaptureGameViewEvidence()
        {
            if (!EditorApplication.isPlaying)
            {
                Debug.LogWarning("[KnifeHit] Capture Game View Evidence chỉ dùng khi Play Mode đang chạy.");
                return;
            }

            KnifeHitController controller = UnityEngine.Object.FindFirstObjectByType<KnifeHitController>();
            string state = controller != null ? controller.State.ToString() : "Unknown";
            int count = controller != null ? controller.SuccessfulThrowCount : 0;
            EnsureFolder("Assets/Resources/Minigame/KnifeHit/Evidence");
            string stem = $"Assets/Resources/Minigame/KnifeHit/Evidence/KH10_POLISH_01_{state}_{count:00}";
            string path = stem + ".png";
            int suffix = 2;
            while (File.Exists(ToFullPath(path))) path = stem + $"_{suffix++:00}.png";

            ScreenCapture.CaptureScreenshot(ToFullPath(path));
            Debug.Log($"[KnifeHit] Screenshot capture requested: {path} (Game View state={state}, attached={count}).");
        }

        // Gắn script KnifeHitProjectile vào prefab (nếu thiếu) và nối KnifeInput/KnifePreview/ProjectilePrefab vào Controller.
        [MenuItem("Tools/Minigame/Knife Hit/Setup Core Gameplay")]
        private static void SetupCoreGameplay()
        {
            Scene scene = default;
            bool wasLoaded = false;
            try
            {
                if (!TryPrepareScene(out scene, out wasLoaded)) return;

                GameObject root = FindUniqueByName(scene, "KnifeHitRoot");
                GameObject controllerObject = FindUniqueByName(scene, "KnifeHitController");
                GameObject projectileRoot = FindUniqueByName(scene, "ProjectileRoot");
                Transform preview = projectileRoot != null ? projectileRoot.transform.Find("KnifePreview") : null;
                KnifeHitController controller = controllerObject != null
                    ? controllerObject.GetComponent<KnifeHitController>() : null;
                KnifeHitConfig config = AssetDatabase.LoadAssetAtPath<KnifeHitConfig>(ConfigPath);
                GameObject prefabAsset = AssetDatabase.LoadAssetAtPath<GameObject>(ProjectilePath);

                if (root == null || controller == null || preview == null || config == null || prefabAsset == null)
                    throw new InvalidOperationException("Foundation KH-02 chưa đầy đủ. Chạy Validate Foundation và sửa lỗi trước.");
                if (controller.Input != null && controller.Input.gameObject != controllerObject)
                    throw new InvalidOperationException("Input reference hiện trỏ sang object khác; builder dừng để giữ nguyên cấu hình người dùng.");
                if (controller.ProjectilePrefab != null &&
                    AssetDatabase.GetAssetPath(controller.ProjectilePrefab.gameObject) != ProjectilePath)
                    throw new InvalidOperationException("ProjectilePrefab hiện trỏ tới asset khác; builder dừng để không ghi đè reference.");
                if (controller.KnifePreview != null && controller.KnifePreview != preview)
                    throw new InvalidOperationException("KnifePreview reference không khớp hierarchy; builder không thay thế reference.");

                KnifeHitInput[] inputs = controllerObject.GetComponents<KnifeHitInput>();
                if (inputs.Length > 1)
                    throw new InvalidOperationException("KnifeHitController có nhiều KnifeHitInput component.");

                bool prefabNeedsChange = prefabAsset.GetComponent<KnifeHitProjectile>() == null;
                if (prefabNeedsChange && !EditorUtility.DisplayDialog("Setup Knife Hit Core Gameplay",
                        "Menu sẽ thêm KnifeHitProjectile vào prefab hiện có, giữ nguyên các component/visual và lưu prefab. Tiếp tục?",
                        "Thêm component", "Hủy"))
                {
                    CloseIfOpenedHere(scene, wasLoaded);
                    Debug.LogWarning("[KnifeHit] SETUP CORE GAMEPLAY: CANCELLED; không có thay đổi.");
                    return;
                }

                KnifeHitProjectile projectileComponent = prefabAsset.GetComponent<KnifeHitProjectile>();
                if (prefabNeedsChange)
                {
                    GameObject prefabContents = PrefabUtility.LoadPrefabContents(ProjectilePath);
                    try
                    {
                        projectileComponent = prefabContents.GetComponent<KnifeHitProjectile>();
                        if (projectileComponent == null)
                            projectileComponent = Undo.AddComponent<KnifeHitProjectile>(prefabContents);
                        PrefabUtility.SaveAsPrefabAsset(prefabContents, ProjectilePath);
                    }
                    finally
                    {
                        PrefabUtility.UnloadPrefabContents(prefabContents);
                    }
                    AssetDatabase.SaveAssets();
                    prefabAsset = AssetDatabase.LoadAssetAtPath<GameObject>(ProjectilePath);
                    projectileComponent = prefabAsset != null ? prefabAsset.GetComponent<KnifeHitProjectile>() : null;
                }
                if (projectileComponent == null)
                    throw new InvalidOperationException("Không thể thêm/đọc KnifeHitProjectile trên prefab.");

                KnifeHitInput input = inputs.Length == 1 ? inputs[0] : Undo.AddComponent<KnifeHitInput>(controllerObject);
                var serialized = new SerializedObject(controller);
                AssignIfEmpty(serialized, "knifePreview", preview);
                AssignIfEmpty(serialized, "input", input);
                AssignIfEmpty(serialized, "projectilePrefab", projectileComponent);
                serialized.ApplyModifiedProperties();
                EditorSceneManager.MarkSceneDirty(scene);
                if (!EditorSceneManager.SaveScene(scene))
                    throw new IOException("Không lưu được scene " + ScenePath);

                string report = ValidateCoreGameplayScene(scene, out List<string> failures);
                if (failures.Count == 0)
                    Debug.Log("[KnifeHit] SETUP CORE GAMEPLAY: PASS\nScene: " + ScenePath +
                              "\nInput: Mouse Left + Space; Projectile prefab and Inspector references configured.\n" + report);
                else
                    Debug.LogError("[KnifeHit] SETUP CORE GAMEPLAY: FAIL\n- " +
                                   string.Join("\n- ", failures) + "\n" + report);
            }
            catch (Exception exception)
            {
                Debug.LogError("[KnifeHit] SETUP CORE GAMEPLAY: FAIL — " + exception.Message);
                Debug.LogException(exception);
            }
        }

        // Kiểm tra các kết nối Core Gameplay (Input, Preview, ProjectilePrefab, Scale đồng nhất).
        [MenuItem("Tools/Minigame/Knife Hit/Validate Core Gameplay")]
        private static void ValidateCoreGameplay()
        {
            try
            {
                Scene scene = SceneManager.GetSceneByPath(ScenePath);
                if (!scene.IsValid() || !scene.isLoaded)
                {
                    Scene active = SceneManager.GetActiveScene();
                    if (active.IsValid() && active.isLoaded && active.isDirty &&
                        !EditorUtility.DisplayDialog("Validate Knife Hit Core Gameplay",
                            "KnifeHit sẽ mở Additive để kiểm tra; scene đang hoạt động không được lưu. Tiếp tục?",
                            "Tiếp tục", "Hủy"))
                    {
                        Debug.LogWarning("[KnifeHit] VALIDATE CORE GAMEPLAY: CANCELLED.");
                        return;
                    }
                    scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
                }

                string report = ValidateCoreGameplayScene(scene, out List<string> failures);
                if (failures.Count == 0)
                    Debug.Log("[KnifeHit] VALIDATE CORE GAMEPLAY: PASS\n" + report);
                else
                    Debug.LogError("[KnifeHit] VALIDATE CORE GAMEPLAY: FAIL\n- " +
                                   string.Join("\n- ", failures) + "\n" + report);
            }
            catch (Exception exception)
            {
                Debug.LogError("[KnifeHit] VALIDATE CORE GAMEPLAY: FAIL — " + exception.Message);
                Debug.LogException(exception);
            }
        }

        // Kiểm tra các tham số va chạm hình học trong KnifeHitConfig và sửa riêng các field lỗi về giá trị mặc định.
        [MenuItem("Tools/Minigame/Knife Hit/Setup Collision")]
        private static void SetupCollision()
        {
            Scene scene = default;
            bool wasLoaded = false;
            try
            {
                if (!TryPrepareScene(out scene, out wasLoaded)) return;
                KnifeHitConfig config = AssetDatabase.LoadAssetAtPath<KnifeHitConfig>(ConfigPath);
                if (config == null) throw new InvalidOperationException("KnifeHitConfig asset is missing.");

                var serializedConfig = new SerializedObject(config);
                SerializedProperty padding = serializedConfig.FindProperty("collisionDistancePadding");
                SerializedProperty step = serializedConfig.FindProperty("collisionSweepStepDistance");
                SerializedProperty depth = serializedConfig.FindProperty("knifeEmbedDepth");
                SerializedProperty scale = serializedConfig.FindProperty("embeddedKnifeScale");
                SerializedProperty angle = serializedConfig.FindProperty("collisionAngleThreshold");
                if (padding == null || step == null || depth == null || scale == null || angle == null)
                    throw new MissingFieldException("Collision config fields are missing; allow Unity to finish compiling first.");

                bool needsRepair = padding.floatValue < 0f || padding.floatValue > 0.05f || step.floatValue <= 0f ||
                                   step.floatValue > 0.1f || depth.floatValue <= 0f ||
                                   depth.floatValue >= config.TargetRadius || scale.floatValue < 0.05f ||
                                   scale.floatValue > 0.5f || angle.floatValue <= 0f || angle.floatValue > 0.5f;
                if (needsRepair)
                {
                    if (!EditorUtility.DisplayDialog("Setup Knife Hit Collision",
                            "Một hoặc nhiều thông số hình học không hợp lệ. Chỉ field lỗi sẽ được đặt về defaults: angle 0.12 rad, padding 0.01, sweep step 0.01, embed depth 0.1, knife scale 0.45.",
                            "Sửa field lỗi", "Hủy"))
                    {
                        CloseIfOpenedHere(scene, wasLoaded);
                        Debug.LogWarning("[KnifeHit] SETUP COLLISION: CANCELLED; config không thay đổi.");
                        return;
                    }

                    if (padding.floatValue < 0f || padding.floatValue > 0.05f) padding.floatValue = 0.01f;
                    if (step.floatValue <= 0f || step.floatValue > 0.1f) step.floatValue = 0.01f;
                    if (depth.floatValue <= 0f || depth.floatValue >= config.TargetRadius)
                        depth.floatValue = Mathf.Min(0.1f, config.TargetRadius * 0.25f);
                    if (scale.floatValue < 0.05f || scale.floatValue > 0.5f) scale.floatValue = DefaultKnifeVisualScale;
                    if (angle.floatValue <= 0f || angle.floatValue > 0.5f) angle.floatValue = 0.12f;
                    serializedConfig.ApplyModifiedProperties();
                    EditorUtility.SetDirty(config);
                    AssetDatabase.SaveAssets();
                }

                string report = ValidateCollisionScene(scene, out List<string> failures);
                if (failures.Count == 0)
                    Debug.Log("[KnifeHit] SETUP COLLISION: PASS\nScene: " + ScenePath +
                              "\nCollision is geometric/swept; no physics components or shared actions added.\n" + report);
                else
                    Debug.LogError("[KnifeHit] SETUP COLLISION: FAIL\n- " +
                                   string.Join("\n- ", failures) + "\n" + report);
                CloseIfOpenedHere(scene, wasLoaded);
            }
            catch (Exception exception)
            {
                CloseIfOpenedHere(scene, wasLoaded);
                Debug.LogError("[KnifeHit] SETUP COLLISION: FAIL — " + exception.Message);
                Debug.LogException(exception);
            }
        }

        // Chạy kiểm tra scene va chạm cùng bộ test hình học swept collision.
        [MenuItem("Tools/Minigame/Knife Hit/Validate Collision")]
        private static void ValidateCollision()
        {
            try
            {
                Scene scene = SceneManager.GetSceneByPath(ScenePath);
                bool wasLoaded = scene.IsValid() && scene.isLoaded;
                if (!wasLoaded)
                {
                    Scene active = SceneManager.GetActiveScene();
                    if (active.IsValid() && active.isLoaded && active.isDirty &&
                        !EditorUtility.DisplayDialog("Validate Knife Hit Collision",
                            "KnifeHit sẽ mở Additive để kiểm tra; scene đang hoạt động không được lưu. Tiếp tục?",
                            "Tiếp tục", "Hủy"))
                    {
                        Debug.LogWarning("[KnifeHit] VALIDATE COLLISION: CANCELLED.");
                        return;
                    }
                    scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
                }

                string report = ValidateCollisionScene(scene, out List<string> failures);
                if (failures.Count == 0)
                    Debug.Log("[KnifeHit] VALIDATE COLLISION: PASS\n" + report);
                else
                    Debug.LogError("[KnifeHit] VALIDATE COLLISION: FAIL\n- " +
                                   string.Join("\n- ", failures) + "\n" + report);
                if (!wasLoaded && scene.IsValid() && scene.isLoaded && !scene.isDirty)
                    EditorSceneManager.CloseScene(scene, true);
            }
            catch (Exception exception)
            {
                Debug.LogError("[KnifeHit] VALIDATE COLLISION: FAIL — " + exception.Message);
                Debug.LogException(exception);
            }
        }

        // ======================== Kiểm tra Va chạm & Gameplay Trong Scene ========================
        // Tổng hợp kiểm tra reference va chạm, thông số Sprite và chạy các phép thử hình học cắt tia/lưỡi dao.
        private static string ValidateCollisionScene(Scene scene, out List<string> failures)
        {
            string gameplayReport = ValidateCoreGameplayScene(scene, out failures);
            GameObject targetObject = FindUniqueByName(scene, "TargetRoot", failures);
            GameObject projectileRoot = FindUniqueByName(scene, "ProjectileRoot", failures);
            KnifeHitTarget target = targetObject != null ? targetObject.GetComponent<KnifeHitTarget>() : null;
            KnifeHitConfig config = AssetDatabase.LoadAssetAtPath<KnifeHitConfig>(ConfigPath);
            GameObject projectilePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(ProjectilePath);
            Sprite knifeSprite = AssetDatabase.LoadAssetAtPath<Sprite>(KnifeSpritePath);

            if (target == null || !target.IsConfigured) failures.Add("KnifeHitTarget is missing collision references/config.");
            if (config == null || config.CollisionDistancePadding < 0f ||
                config.CollisionSweepStepDistance <= 0f || config.KnifeEmbedDepth <= 0f ||
                config.EmbeddedKnifeScale <= 0f || config.CollisionAngleThreshold <= 0f)
                failures.Add("Collision geometry config has invalid values.");

            if (target != null && config != null)
            {
                int initialKnives = CountSpriteChildren(target.EmbeddedKnives);
                if (initialKnives != config.InitialEmbeddedKnifeCount)
                    failures.Add($"EmbeddedKnives expected {config.InitialEmbeddedKnifeCount} initial sprite knives, found {initialKnives}.");
                if (target.TargetVisual != null && target.TargetVisual.sprite != null)
                {
                    float visualRadius = Mathf.Max(target.TargetVisual.sprite.bounds.extents.x,
                        target.TargetVisual.sprite.bounds.extents.y) * target.TargetVisual.transform.localScale.x;
                    if (Mathf.Abs(visualRadius - config.TargetRadius) > 0.2f)
                        failures.Add($"Configured target radius {config.TargetRadius:F2} differs too much from target sprite radius {visualRadius:F2}.");
                }
            }

            var spriteDiagnostics = new List<string>();
            if (knifeSprite == null)
                failures.Add("Knife placeholder sprite is missing.");
            else
            {
                bool validShape = KnifeHitCollision.BladeShape.TryFromSprite(knifeSprite,
                    out KnifeHitCollision.BladeShape shape, out string shapeFailure);
                if (!validShape)
                    failures.Add("Knife sprite geometry is invalid: " + shapeFailure);
                else if (shape.TipOffset.y <= shape.BaseOffset.y || shape.HalfWidth <= 0f)
                    failures.Add("Knife sprite does not provide a valid blade segment.");

                Rect spriteRect = knifeSprite.rect;
                Vector2 normalizedPivot = new Vector2(
                    spriteRect.width > 0f ? knifeSprite.pivot.x / spriteRect.width : 0f,
                    spriteRect.height > 0f ? knifeSprite.pivot.y / spriteRect.height : 0f);
                spriteDiagnostics.Add("Sprite Rect: " + spriteRect);
                spriteDiagnostics.Add("Sprite Pivot Pixels: " + knifeSprite.pivot);
                spriteDiagnostics.Add("Sprite Pivot Normalized: " + normalizedPivot);
                spriteDiagnostics.Add("Sprite Bounds: min " + knifeSprite.bounds.min + ", max " + knifeSprite.bounds.max);
                spriteDiagnostics.Add("Pixels Per Unit: " + knifeSprite.pixelsPerUnit.ToString("F3"));
                spriteDiagnostics.Add("Knife Tip Local: " + (validShape ? shape.TipOffset.ToString() : "INVALID"));

                Transform projectileTransform = projectilePrefab != null ? projectilePrefab.transform : null;
                Transform previewTransform = projectileRoot != null
                    ? FindDescendant(projectileRoot.transform, "KnifePreview") : null;
                spriteDiagnostics.Add("Projectile Scale: " + (projectileTransform != null
                    ? projectileTransform.localScale.ToString() : "MISSING"));
                spriteDiagnostics.Add("Preview Scale: " + (previewTransform != null
                    ? previewTransform.localScale.ToString() : "MISSING"));
                spriteDiagnostics.Add("Embedded Scale: " + (config != null
                    ? config.EmbeddedKnifeScale.ToString("F3") : "MISSING"));
            }

            KnifeHitProjectile projectileLogic = projectilePrefab != null
                ? projectilePrefab.GetComponent<KnifeHitProjectile>() : null;
            if (projectileLogic == null || !projectileLogic.HasBladeShape)
                failures.Add("Projectile prefab needs one KnifeHitProjectile with a readable blade shape.");
            if (projectileRoot == null || projectileRoot.transform.Find("KnifePreview") == null)
                failures.Add("ProjectileRoot/KnifePreview hierarchy is incomplete.");

            int geometryChecks = RunCollisionGeometryChecks(out List<string> geometryFailures);
            failures.AddRange(geometryFailures);
            return gameplayReport + $"\nInitial knives: {CountSpriteChildren(target != null ? target.EmbeddedKnives : null)}" +
                   $"\nGeometry checks: {geometryChecks} passed" +
                   (spriteDiagnostics.Count > 0 ? "\n" + string.Join("\n", spriteDiagnostics) : "");
        }

        private static Transform FindDescendant(Transform root, string objectName)
        {
            if (root == null) return null;
            if (root.name == objectName) return root;
            for (int i = 0; i < root.childCount; i++)
            {
                Transform found = FindDescendant(root.GetChild(i), objectName);
                if (found != null) return found;
            }
            return null;
        }

        private static int CountSpriteChildren(Transform parent)
        {
            if (parent == null) return 0;
            int count = 0;
            for (int i = 0; i < parent.childCount; i++)
            {
                SpriteRenderer renderer = parent.GetChild(i).GetComponent<SpriteRenderer>();
                if (renderer != null && renderer.sprite != null) count++;
            }
            return count;
        }

        // Chạy nhanh các unit check toán học cho swept circle, swept blade và chuyển đổi pivot gắn dao.
        private static int RunCollisionGeometryChecks(out List<string> failures)
        {
            failures = new List<string>();
            int passed = 0;
            if (KnifeHitCollision.TrySegmentCircle(new Vector2(0f, -2f), new Vector2(0f, 2f), 1f,
                    out float circleTime, out Vector2 circlePoint, out _))
            {
                if (Mathf.Abs(circleTime - 0.25f) < 0.001f && Vector2.Distance(circlePoint, Vector2.down) < 0.001f)
                    passed++;
                else failures.Add("Swept circle entry time/contact point is inaccurate.");
            }
            else failures.Add("Swept circle test missed a direct target hit.");

            if (!KnifeHitCollision.TrySegmentCircle(new Vector2(1.1f, -2f), new Vector2(1.1f, 2f), 1f,
                    out _, out _, out _)) passed++;
            else failures.Add("Swept circle test reported a clear miss as a hit.");

            var bladeStart = new KnifeHitCollision.BladeSegment(
                new Vector2(-1f, -0.2f), new Vector2(-1f, 0.2f), 0.005f);
            var bladeEnd = new KnifeHitCollision.BladeSegment(
                new Vector2(1f, -0.2f), new Vector2(1f, 0.2f), 0.005f);
            var obstacle = new KnifeHitCollision.BladeSegment(
                new Vector2(0f, -0.4f), new Vector2(0f, 0.4f), 0.005f);
            if (KnifeHitCollision.TrySweptBladeAgainstStaticBlade(bladeStart, bladeEnd,
                    obstacle, 0.005f, out _, out _)) passed++;
            else failures.Add("Swept blade test missed a crossing between frame endpoints.");

            var separatedStart = new KnifeHitCollision.BladeSegment(
                new Vector2(1f, -0.2f), new Vector2(1f, 0.2f), 0.005f);
            if (!KnifeHitCollision.TrySweptBladeAgainstStaticBlade(separatedStart, separatedStart,
                    obstacle, 0.005f, out _, out _)) passed++;
            else failures.Add("Blade test reported separated parallel knives as a collision.");

            var pivots = new[]
            {
                Vector2.zero,
                new Vector2(23f, 94.5f),
                new Vector2(23f, 0f),
                new Vector2(11.5f, 141.75f)
            };
            var shapes = new KnifeHitCollision.BladeShape[pivots.Length];
            Rect knifeRect = new Rect(9f, 37f, 46f, 189f);
            const float knifePpu = 100f;
            bool allPivotShapesValid = true;
            for (int i = 0; i < pivots.Length; i++)
            {
                if (!KnifeHitCollision.BladeShape.TryFromSpriteMetrics(knifeRect, pivots[i], knifePpu,
                        out shapes[i], out string failure))
                {
                    failures.Add("Pivot geometry rejected " + pivots[i] + ": " + failure);
                    allPivotShapesValid = false;
                }
            }
            if (allPivotShapesValid) passed++;

            bool physicalGeometryMatches = allPivotShapesValid;
            if (physicalGeometryMatches)
            {
                for (int shapeIndex = 1; shapeIndex < shapes.Length && physicalGeometryMatches; shapeIndex++)
                {
                    for (int partIndex = 0; partIndex < shapes[0].PartCount; partIndex++)
                    {
                        KnifeHitCollision.BladeSegment reference = shapes[0].GetPart(partIndex);
                        KnifeHitCollision.BladeSegment candidate = shapes[shapeIndex].GetPart(partIndex);
                        Vector2 referenceBasePixels = reference.Base * knifePpu + pivots[0];
                        Vector2 candidateBasePixels = candidate.Base * knifePpu + pivots[shapeIndex];
                        Vector2 referenceTipPixels = reference.Tip * knifePpu + pivots[0];
                        Vector2 candidateTipPixels = candidate.Tip * knifePpu + pivots[shapeIndex];
                        if (Vector2.Distance(referenceBasePixels, candidateBasePixels) > 0.001f ||
                            Vector2.Distance(referenceTipPixels, candidateTipPixels) > 0.001f ||
                            Mathf.Abs(reference.Radius - candidate.Radius) > 0.00001f)
                        {
                            physicalGeometryMatches = false;
                            break;
                        }
                    }
                }
            }
            if (physicalGeometryMatches) passed++;
            else failures.Add("Equivalent sprite pivots produced different physical blade geometry.");

            bool attachmentCasesPassed = allPivotShapesValid;
            Vector2 contact = new Vector2(1.25f, -0.4f);
            Vector2[] normals = { Vector2.up, Vector2.right, Vector2.down, Vector2.left };
            float[] rotations = { 0f, 45f, -90f, 180f };
            float[] scales = { 0.45f, 0.56f, 0.28f, 0.18f };
            const float embedDepth = 0.1f;
            for (int shapeIndex = 0; shapeIndex < shapes.Length && attachmentCasesPassed; shapeIndex++)
            for (int scaleIndex = 0; scaleIndex < scales.Length && attachmentCasesPassed; scaleIndex++)
            for (int caseIndex = 0; caseIndex < rotations.Length && attachmentCasesPassed; caseIndex++)
            {
                Quaternion rotation = Quaternion.Euler(0f, 0f, rotations[caseIndex]);
                Vector2 scale = Vector2.one * scales[scaleIndex];
                Vector2 normal = normals[caseIndex];
                Vector2 expectedTip = contact - normal * embedDepth;
                Vector2 origin = KnifeHitCollision.CalculateAttachmentOrigin(
                    contact, normal, embedDepth, shapes[shapeIndex].TipOffset, scale, rotation);
                Vector2 actualTip = origin + (Vector2)(rotation * Vector3.Scale(
                    shapes[shapeIndex].TipOffset, scale));
                if (!KnifeHitCollision.IsFinite(origin) ||
                    Vector2.Distance(actualTip, expectedTip) > 0.0001f ||
                    Mathf.Abs(Vector2.Distance(contact, actualTip) - embedDepth) > 0.0001f)
                    attachmentCasesPassed = false;
            }
            if (attachmentCasesPassed) passed++;
            else failures.Add("Attachment pivot/angle/scale/depth checks failed.");
            return passed;
        }

        private static void AssignIfEmpty(SerializedObject serialized, string propertyName, UnityEngine.Object value)
        {
            SerializedProperty property = serialized.FindProperty(propertyName);
            if (property == null) throw new MissingFieldException("Serialized field not found: " + propertyName);
            if (property.objectReferenceValue == null) property.objectReferenceValue = value;
        }

        // Kiểm tra các kết nối giữa Controller, Input, Preview, ProjectilePrefab và tỷ lệ scale thống nhất.
        private static string ValidateCoreGameplayScene(Scene scene, out List<string> failures)
        {
            string foundationReport = ValidateScene(scene, out failures);
            GameObject controllerObject = FindUniqueByName(scene, "KnifeHitController", failures);
            GameObject projectileRoot = FindUniqueByName(scene, "ProjectileRoot", failures);
            KnifeHitController controller = controllerObject != null
                ? controllerObject.GetComponent<KnifeHitController>() : null;
            KnifeHitConfig config = AssetDatabase.LoadAssetAtPath<KnifeHitConfig>(ConfigPath);
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ProjectilePath);
            KnifeHitProjectile prefabLogic = prefab != null ? prefab.GetComponent<KnifeHitProjectile>() : null;

            if (controller == null || !controller.IsCoreGameplayReady)
                failures.Add("Controller/Input/Preview/Projectile prefab references are incomplete.");
            else
            {
                if (controller.Input.gameObject != controllerObject)
                    failures.Add("KnifeHitInput must be on the controller GameObject.");
                if (controller.KnifePreview != projectileRoot.transform.Find("KnifePreview"))
                    failures.Add("KnifePreview reference does not match ProjectileRoot/KnifePreview.");
                if (controller.ProjectilePrefab != prefabLogic)
                    failures.Add("Controller projectile prefab reference does not match module prefab.");
                if (controller.Config != config || controller.Target.Config != config)
                    failures.Add("Controller and target must reference the module config.");
                Transform preview = controller.KnifePreview;
                if (preview != null && config != null &&
                    Vector3.Distance(preview.localScale, Vector3.one * config.EmbeddedKnifeScale) > 0.0001f)
                    failures.Add("KnifePreview scale phải đồng nhất với Config.EmbeddedKnifeScale.");
            }
            if (controllerObject != null && controllerObject.GetComponents<KnifeHitInput>().Length != 1)
                failures.Add("Controller object must contain exactly one KnifeHitInput.");
            if (prefabLogic == null) failures.Add("Projectile prefab is missing KnifeHitProjectile.");
            else if (prefab.GetComponents<KnifeHitProjectile>().Length != 1)
                failures.Add("Projectile prefab must contain exactly one KnifeHitProjectile.");
            if (prefab != null && config != null &&
                Vector3.Distance(prefab.transform.localScale, Vector3.one * config.EmbeddedKnifeScale) > 0.0001f)
                failures.Add("Projectile prefab scale phải đồng nhất với Config.EmbeddedKnifeScale.");
            if (config != null)
            {
                GameObject target = FindUniqueByName(scene, "TargetRoot");
                Transform embedded = target != null ? target.transform.Find("EmbeddedKnives") : null;
                if (embedded != null)
                    foreach (Transform knife in embedded)
                    {
                        if (!knife.name.StartsWith("EmbeddedKnife_", StringComparison.Ordinal)) continue;
                        if (Vector3.Distance(knife.localScale, Vector3.one * config.EmbeddedKnifeScale) > 0.0001f)
                            failures.Add(knife.name + " scale phải đồng nhất với Config.EmbeddedKnifeScale.");
                    }
                if (Mathf.Abs(config.EmbeddedKnifeScale - DefaultKnifeVisualScale) > 0.0001f)
                    failures.Add($"Knife visibility scale ngoài phạm vi prototype được phê duyệt: {config.EmbeddedKnifeScale:F3}.");
            }

            return foundationReport + "\nCore gameplay references: " +
                   (failures.Count == 0 ? "PASS" : "FAIL (" + failures.Count + " issues)");
        }

        // ======================== Chuẩn bị Scene & Xác nhận An toàn Dữ liệu ========================
        // NOTE: Mở scene KnifeHit ở chế độ Additive nếu chưa load để tránh ghi đè hay làm mất scene khác đang mở dở trong Editor.
        private static bool TryPrepareScene(out Scene scene, out bool wasLoaded)
        {
            scene = default;
            wasLoaded = false;
            if (!File.Exists(ToFullPath(ScenePath)))
            {
                Debug.LogError($"[KnifeHit] Không tìm thấy scene hiện có: {ScenePath}");
                return false;
            }

            scene = SceneManager.GetSceneByPath(ScenePath);
            wasLoaded = scene.IsValid() && scene.isLoaded;
            if (!wasLoaded)
            {
                Scene active = SceneManager.GetActiveScene();
                if (active.IsValid() && active.isLoaded && active.isDirty &&
                    !EditorUtility.DisplayDialog("Build Knife Hit Foundation",
                        "Scene đang hoạt động có thay đổi chưa lưu. KnifeHit sẽ mở Additive; builder không lưu scene đang hoạt động. Tiếp tục?",
                        "Tiếp tục", "Hủy"))
                    return false;

                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
            }

            if (!scene.IsValid() || !scene.isLoaded)
            {
                Debug.LogError($"[KnifeHit] Không mở được scene {ScenePath}.");
                return false;
            }

            if (scene.isDirty && !EditorUtility.DisplayDialog("Build Knife Hit Foundation",
                    "KnifeHit đang có thay đổi chưa lưu. Build sẽ thêm các thành phần còn thiếu và lưu scene. Tiếp tục?",
                    "Lưu và tiếp tục", "Hủy"))
                return false;

            return true;
        }

        private static void CloseIfOpenedHere(Scene scene, bool wasLoaded)
        {
            if (!wasLoaded && scene.IsValid() && scene.isLoaded && !scene.isDirty)
                EditorSceneManager.CloseScene(scene, true);
        }

        private static bool ConfirmRootAdoption(Scene scene)
        {
            List<GameObject> roots = FindAllByName(scene, "KnifeHitRoot");
            if (roots.Count > 1)
            {
                Debug.LogError("[KnifeHit] Có nhiều GameObject tên KnifeHitRoot; hãy xử lý trùng tên rồi chạy lại.");
                return false;
            }
            if (roots.Count == 1 && roots[0].transform.parent != null)
            {
                Debug.LogError("[KnifeHit] KnifeHitRoot phải là root của scene; builder không tự di chuyển object người dùng.");
                return false;
            }
            if (roots.Count == 0 || roots[0].GetComponentInChildren<KnifeHitController>(true) != null)
                return true;

            return EditorUtility.DisplayDialog("Build Knife Hit Foundation",
                "Scene đã có KnifeHitRoot nhưng chưa có KnifeHitController. Builder sẽ chỉ thêm các object/component còn thiếu; các object và component hiện có sẽ được giữ nguyên.",
                "Thêm thành phần còn thiếu", "Hủy");
        }

        private static bool ConfirmCameraAdjustment(Scene scene)
        {
            List<GameObject> cameras = FindAllByName(scene, "Main Camera");
            if (cameras.Count > 1)
            {
                Debug.LogError("[KnifeHit] Scene có nhiều GameObject tên Main Camera; builder dừng để tránh chọn nhầm.");
                return false;
            }
            if (cameras.Count == 0) return true;

            GameObject cameraObject = cameras[0];
            Camera camera = cameraObject.GetComponent<Camera>();
            GameObject root = FindUniqueByName(scene, "KnifeHitRoot");
            bool correctParent = root != null && cameraObject.transform.parent == root.transform;
            Vector3 expectedPosition = root != null
                ? root.transform.TransformPoint(new Vector3(0f, 0f, -10f))
                : new Vector3(0f, 0f, -10f);
            Quaternion expectedRotation = root != null ? root.transform.rotation : Quaternion.identity;
            bool defaultPosition = Vector3.Distance(cameraObject.transform.position, expectedPosition) < 0.001f;
            bool defaultRotation = Quaternion.Angle(cameraObject.transform.rotation, expectedRotation) < 0.01f;
            if (camera != null && camera.orthographic && Mathf.Approximately(camera.orthographicSize, 5f) &&
                correctParent && defaultPosition && defaultRotation && cameraObject.CompareTag("MainCamera") &&
                camera.clearFlags == CameraClearFlags.SolidColor &&
                camera.backgroundColor == new Color(0.08f, 0.1f, 0.16f, 1f))
                return true;

            return EditorUtility.DisplayDialog("Cấu hình camera Knife Hit",
                "Main Camera hiện có vị trí, parent hoặc cấu hình khác bố cục prototype. Builder cần đặt lại camera Orthographic Size 5 dưới KnifeHitRoot.",
                "Cập nhật camera", "Hủy");
        }

        // Kiểm tra trước cây hierarchy hiện có để phát hiện object trùng tên hoặc sai cha trước khi build.
        private static bool ValidateExistingObjectPlacements(Scene scene)
        {
            string[,] relationships =
            {
                { "Background", "KnifeHitRoot" },
                { "TargetRoot", "KnifeHitRoot" },
                { "TargetVisual", "TargetRoot" },
                { "EmbeddedKnives", "TargetRoot" },
                { "ThrowOrigin", "KnifeHitRoot" },
                { "ProjectileRoot", "KnifeHitRoot" },
                { "KnifePreview", "ProjectileRoot" },
                { "KnifeHitController", "KnifeHitRoot" },
                { "UI", "KnifeHitRoot" },
                { "KnifeCounter", "UI" },
                { "SuccessfulThrowCounter", "UI" },
                { "InstructionText", "UI" },
                { "ResultPanel", "UI" },
                { "VictoryPanel", "ResultPanel" },
                { "VictoryText", "VictoryPanel" },
                { "DefeatPanel", "ResultPanel" },
                { "DefeatText", "DefeatPanel" },
                { "RetryButton", "ResultPanel" },
                { "RetryLabel", "RetryButton" },
                { "Global Light 2D", "KnifeHitRoot" }
            };

            bool valid = true;
            for (int i = 0; i < relationships.GetLength(0); i++)
            {
                string objectName = relationships[i, 0];
                string parentName = relationships[i, 1];
                List<GameObject> matches = FindAllByName(scene, objectName);
                if (matches.Count > 1)
                {
                    Debug.LogError($"[KnifeHit] Có {matches.Count} object tên '{objectName}'; builder dừng để tránh tạo thêm bản trùng.");
                    valid = false;
                    continue;
                }
                if (matches.Count == 0) continue;

                GameObject expectedParent = FindUniqueByName(scene, parentName);
                if (expectedParent == null || matches[0].transform.parent != expectedParent.transform)
                {
                    Debug.LogError($"[KnifeHit] Object '{objectName}' có sẵn nhưng không nằm dưới '{parentName}'. " +
                                   "Builder không tự di chuyển nội dung người dùng.");
                    valid = false;
                }
            }

            GameObject embeddedContainer = FindUniqueByName(scene, "EmbeddedKnives");
            var seenEmbeddedNames = new HashSet<string>();
            foreach (GameObject candidate in FindAllByPrefix(scene, "EmbeddedKnife_"))
            {
                if (seenEmbeddedNames.Add(candidate.name) && FindAllByName(scene, candidate.name).Count > 1)
                {
                    Debug.LogError($"[KnifeHit] Có nhiều object tên '{candidate.name}'; builder dừng để tránh trùng dao placeholder.");
                    valid = false;
                }
                if (embeddedContainer != null && candidate.transform.parent == embeddedContainer.transform) continue;
                Debug.LogError($"[KnifeHit] '{candidate.name}' không nằm trong EmbeddedKnives; builder dừng để tránh tạo tên trùng.");
                valid = false;
            }
            return valid;
        }

        // ======================== Dựng Hierarchy, Camera, Dao & UI trong Scene ========================
        // Tạo mới hoặc tái sử dụng các GameObject và component trong scene KnifeHit rồi nối reference còn thiếu.
        private static void BuildSceneObjects(Scene scene, Sprite targetSprite, Sprite knifeSprite,
            Sprite backgroundSprite, Sprite placeholderTarget, Sprite placeholderKnife, KnifeHitConfig config,
            float knifeVisualScale,
            AudioClip throwClip, AudioClip embedClip, AudioClip clashClip, AudioClip victoryClip, AudioClip defeatClip,
            Material particleMaterial,
            List<string> created, List<string> reused)
        {
            GameObject root = FindUniqueByName(scene, "KnifeHitRoot");
            bool rootCreated = root == null;
            if (rootCreated)
            {
                root = new GameObject("KnifeHitRoot");
                SceneManager.MoveGameObjectToScene(root, scene);
                created.Add("KnifeHitRoot");
            }
            else reused.Add("KnifeHitRoot");

            Camera camera = EnsureCamera(scene, root.transform, created, reused);
            EnsureGlobalLight(root.transform, created, reused);
            GameObject background = EnsureChild(root.transform, "Background", created, reused);
            SpriteRenderer backgroundRenderer = EnsureComponent<SpriteRenderer>(background, created, reused);
            if (backgroundRenderer.sprite == null || backgroundRenderer.sprite == BackgroundPlaceholder())
            {
                backgroundRenderer.sprite = backgroundSprite;
                background.transform.localScale = Vector3.one;
                backgroundRenderer.sortingOrder = -10;
            }
            if (IsNew(background, created))
            {
                background.transform.localPosition = new Vector3(0f, 0f, 2f);
                background.transform.localScale = backgroundRenderer.sprite == BackgroundPlaceholder()
                    ? new Vector3(18f, 10f, 1f) : Vector3.one;
                backgroundRenderer.sortingOrder = -10;
            }

            GameObject targetRoot = EnsureChild(root.transform, "TargetRoot", created, reused);
            if (IsNew(targetRoot, created)) targetRoot.transform.localPosition = new Vector3(0f, 1f, 0f);
            GameObject targetVisual = EnsureChild(targetRoot.transform, "TargetVisual", created, reused);
            SpriteRenderer targetRenderer = EnsureComponent<SpriteRenderer>(targetVisual, created, reused);
            if (targetRenderer.sprite == null || targetRenderer.sprite == placeholderTarget)
            {
                targetRenderer.sprite = targetSprite;
                targetVisual.transform.localScale = Vector3.one;
            }
            if (IsNew(targetVisual, created)) targetRenderer.sortingOrder = 1;
            GameObject embeddedKnives = EnsureChild(targetRoot.transform, "EmbeddedKnives", created, reused);
            CreateInitialKnifePlaceholders(embeddedKnives.transform, knifeSprite, config, knifeVisualScale, created, reused);
            foreach (Transform child in embeddedKnives.transform)
            {
                SpriteRenderer embeddedRenderer = child.GetComponent<SpriteRenderer>();
                if (embeddedRenderer != null && embeddedRenderer.sprite == placeholderKnife)
                    embeddedRenderer.sprite = knifeSprite;
            }
            KnifeHitTarget target = EnsureComponent<KnifeHitTarget>(targetRoot, created, reused);
            SetReferenceIfEmpty(target, "targetRoot", targetRoot.transform);
            SetReferenceIfEmpty(target, "targetVisual", targetRenderer);
            SetReferenceIfEmpty(target, "embeddedKnives", embeddedKnives.transform);
            SetReferenceIfEmpty(target, "config", config);

            GameObject throwOrigin = EnsureChild(root.transform, "ThrowOrigin", created, reused);
            if (IsNew(throwOrigin, created)) throwOrigin.transform.localPosition = new Vector3(0f, -3.55f, 0f);
            GameObject projectileRoot = EnsureChild(root.transform, "ProjectileRoot", created, reused);
            GameObject preview = EnsureChild(projectileRoot.transform, "KnifePreview", created, reused);
            SpriteRenderer previewRenderer = EnsureComponent<SpriteRenderer>(preview, created, reused);
            if (previewRenderer.sprite == null || previewRenderer.sprite == placeholderKnife)
                previewRenderer.sprite = knifeSprite;
            if (IsNew(preview, created))
            {
                preview.transform.localPosition = throwOrigin.transform.localPosition - projectileRoot.transform.localPosition;
                preview.transform.localScale = Vector3.one * knifeVisualScale;
                previewRenderer.sortingOrder = 5;
            }
            SetKnifeScaleIfAtKnownDefault(preview.transform, knifeVisualScale, LegacyProjectileVisualScale);

            CreateOrReuseUI(root.transform, created, reused, out Text counter,
                out Text successfulCounter, out Text instruction,
                out GameObject resultPanel, out GameObject victoryPanel, out Text victoryText,
                out GameObject defeatPanel, out Text defeatText, out Button retry);
            GameObject controllerObject = EnsureChild(root.transform, "KnifeHitController", created, reused);
            KnifeHitController controller = EnsureComponent<KnifeHitController>(controllerObject, created, reused);
            SetReferenceIfEmpty(controller, "config", config);
            SetReferenceIfEmpty(controller, "target", target);
            SetReferenceIfEmpty(controller, "throwOrigin", throwOrigin.transform);
            SetReferenceIfEmpty(controller, "projectileRoot", projectileRoot.transform);
            SetReferenceIfEmpty(controller, "knifeCounter", counter);
            SetReferenceIfEmpty(controller, "successfulThrowCounter", successfulCounter);
            SetReferenceIfEmpty(controller, "instructionText", instruction);
            SetReferenceIfEmpty(controller, "resultPanel", resultPanel);
            SetReferenceIfEmpty(controller, "victoryPanel", victoryPanel);
            SetReferenceIfEmpty(controller, "victoryText", victoryText);
            SetReferenceIfEmpty(controller, "defeatPanel", defeatPanel);
            SetReferenceIfEmpty(controller, "defeatText", defeatText);
            SetReferenceIfEmpty(controller, "retryButton", retry);

            GameObject feedbackRootObject = EnsureChild(root.transform, "FeedbackVfxRoot", created, reused);
            GameObject audioObject = EnsureChild(root.transform, "KnifeHitAudio", created, reused);
            AudioSource audioSource = EnsureComponent<AudioSource>(audioObject, created, reused,
                out bool addedAudioSource);
            if (IsNew(audioObject, created) || addedAudioSource)
            {
                audioSource.playOnAwake = false;
                audioSource.loop = false;
                audioSource.spatialBlend = 0f;
                audioSource.volume = 0.75f;
            }
            KnifeHitFeedback feedback = EnsureComponent<KnifeHitFeedback>(controllerObject, created, reused);
            SetReferenceIfEmpty(feedback, "controller", controller);
            SetReferenceIfEmpty(feedback, "audioSource", audioSource);
            SetReferenceIfEmpty(feedback, "feedbackRoot", feedbackRootObject.transform);
            SetReferenceIfEmpty(feedback, "particleMaterial", particleMaterial);
            SetReferenceIfEmpty(feedback, "throwClip", throwClip);
            SetReferenceIfEmpty(feedback, "embedClip", embedClip);
            SetReferenceIfEmpty(feedback, "clashClip", clashClip);
            SetReferenceIfEmpty(feedback, "victoryClip", victoryClip);
            SetReferenceIfEmpty(feedback, "defeatClip", defeatClip);
            if (camera == null) throw new InvalidOperationException("Không tạo/cấu hình được Main Camera.");
        }

        private static Camera EnsureCamera(Scene scene, Transform root, List<string> created,
            List<string> reused)
        {
            GameObject cameraObject = FindUniqueByName(scene, "Main Camera");
            if (cameraObject == null)
            {
                cameraObject = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
                cameraObject.tag = "MainCamera";
                cameraObject.transform.SetParent(root, false);
                cameraObject.transform.localPosition = new Vector3(0f, 0f, -10f);
                created.Add("KnifeHitRoot/Main Camera");
            }
            else
            {
                reused.Add("Main Camera");
                if (cameraObject.transform.parent != root)
                {
                    Undo.SetTransformParent(cameraObject.transform, root, "Place Knife Hit camera under root");
                }
            }
            cameraObject.transform.localPosition = new Vector3(0f, 0f, -10f);
            cameraObject.transform.localRotation = Quaternion.identity;

            Camera camera = cameraObject.GetComponent<Camera>();
            if (camera == null) camera = Undo.AddComponent<Camera>(cameraObject);
            if (cameraObject.GetComponent<AudioListener>() == null) Undo.AddComponent<AudioListener>(cameraObject);
            if (!camera.orthographic || !Mathf.Approximately(camera.orthographicSize, 5f))
            {
                camera.orthographic = true;
                camera.orthographicSize = 5f;
                EditorUtility.SetDirty(camera);
            }
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.08f, 0.1f, 0.16f, 1f);
            cameraObject.tag = "MainCamera";
            return camera;
        }

        private static void EnsureGlobalLight(Transform root, List<string> created, List<string> reused)
        {
            GameObject lightObject = EnsureChild(root, "Global Light 2D", created, reused);
            Light2D light = lightObject.GetComponent<Light2D>();
            if (light == null)
            {
                light = Undo.AddComponent<Light2D>(lightObject);
                light.lightType = Light2D.LightType.Global;
                light.intensity = 1f;
            }
        }

        private static void CreateInitialKnifePlaceholders(Transform container, Sprite knifeSprite,
            KnifeHitConfig config, float knifeVisualScale, List<string> created, List<string> reused)
        {
            foreach (Transform existing in container)
            {
                SpriteRenderer existingRenderer = existing.GetComponent<SpriteRenderer>();
                if (existing.name.StartsWith("EmbeddedKnife_", StringComparison.Ordinal) ||
                    existingRenderer != null && existingRenderer.sprite == knifeSprite)
                    SetKnifeScaleIfAtKnownDefault(existing, knifeVisualScale, LegacyEmbeddedKnifeScale);
            }

            int index = 1;
            while (CountKnifePlaceholders(container, knifeSprite) < config.InitialEmbeddedKnifeCount)
            {
                string name = $"EmbeddedKnife_{index++:00}";
                if (container.Find(name) != null) continue;
                GameObject knife = EnsureChild(container, name, created, reused);
                SpriteRenderer renderer = EnsureComponent<SpriteRenderer>(knife, created, reused);
                if (renderer.sprite == null) renderer.sprite = knifeSprite;
                if (!IsNew(knife, created)) continue;

                int ordinal = CountKnifePlaceholders(container, knifeSprite) - 1;
                float angle = (-135f + ordinal * 90f) * Mathf.Deg2Rad;
                knife.transform.localPosition = new Vector3(
                    Mathf.Cos(angle) * config.TargetRadius,
                    Mathf.Sin(angle) * config.TargetRadius,
                    0f);
                knife.transform.localRotation = Quaternion.Euler(0f, 0f, angle * Mathf.Rad2Deg + 90f);
                knife.transform.localScale = Vector3.one * knifeVisualScale;
                renderer.sortingOrder = 2;
            }
        }

        private static void SetKnifeScaleIfAtKnownDefault(Transform knife, float targetScale, float legacyScale)
        {
            if (knife == null) return;
            Vector3 current = knife.localScale;
            Vector3 legacy = Vector3.one * legacyScale;
            Vector3 target = Vector3.one * targetScale;
            if (Vector3.Distance(current, legacy) <= 0.0001f)
                knife.localScale = target;
        }

        private static int CountKnifePlaceholders(Transform container, Sprite knifeSprite)
        {
            int count = 0;
            for (int i = 0; i < container.childCount; i++)
            {
                Transform child = container.GetChild(i);
                SpriteRenderer renderer = child.GetComponent<SpriteRenderer>();
                if (child.name.StartsWith("EmbeddedKnife_", StringComparison.Ordinal) ||
                    renderer != null && renderer.sprite == knifeSprite)
                    count++;
            }
            return count;
        }

        private static void CreateOrReuseUI(Transform root, List<string> created, List<string> reused,
            out Text counter, out Text successfulCounter, out Text instruction,
            out GameObject resultPanel, out GameObject victoryPanel, out Text victoryText,
            out GameObject defeatPanel, out Text defeatText, out Button retry)
        {
            GameObject canvasObject = EnsureChild(root, "UI", created, reused);
            Canvas canvas = EnsureComponent<Canvas>(canvasObject, created, reused, out bool addedCanvas);
            if (addedCanvas) canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = EnsureComponent<CanvasScaler>(canvasObject, created, reused, out bool addedScaler);
            if (addedScaler)
            {
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920f, 1080f);
                scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
                scaler.matchWidthOrHeight = 0.5f;
            }
            EnsureComponent<GraphicRaycaster>(canvasObject, created, reused);
            EnsureUiEventSystem(root, created, reused);

            GameObject topHud = EnsureChild(canvasObject.transform, "TopHudBacking", created, reused);
            Image topHudImage = EnsureComponent<Image>(topHud, created, reused, out bool addedTopHudImage);
            if (IsNew(topHud, created) || addedTopHudImage)
            {
                topHudImage.color = new Color(0.015f, 0.035f, 0.07f, 0.78f);
                topHudImage.raycastTarget = false;
            }
            ConfigureRectIfNew(topHud, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
                Vector2.zero, Vector2.zero, created);
            if (IsNew(topHud, created))
            {
                RectTransform hudRect = topHud.GetComponent<RectTransform>();
                hudRect.anchorMin = new Vector2(0f, 1f);
                hudRect.anchorMax = new Vector2(1f, 1f);
                hudRect.pivot = new Vector2(0.5f, 1f);
                hudRect.anchoredPosition = Vector2.zero;
                hudRect.sizeDelta = new Vector2(0f, 138f);
            }
            topHud.transform.SetAsFirstSibling();

            Text title = EnsureText(canvasObject.transform, "KnifeHitTitle", "THỬ THÁCH DAO",
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -94f),
                new Vector2(500f, 40f), 26, TextAnchor.MiddleCenter, created, reused);
            title.color = new Color(0.92f, 0.78f, 0.42f, 1f);

            counter = EnsureText(canvasObject.transform, "KnifeCounter", "Dao còn: 8",
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(42f, -34f),
                new Vector2(400f, 56f), 30, TextAnchor.MiddleLeft, created, reused);
            successfulCounter = EnsureText(canvasObject.transform, "SuccessfulThrowCounter", "Đã cắm: 0/8",
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-52f, -34f),
                new Vector2(360f, 56f), 28, TextAnchor.MiddleRight, created, reused);
            instruction = EnsureText(canvasObject.transform, "InstructionText",
                "Chuột trái hoặc Space để ném dao.", new Vector2(0.5f, 0f),
                new Vector2(0.5f, 0f), new Vector2(0f, 28f), new Vector2(900f, 52f),
                26, TextAnchor.MiddleCenter, created, reused);
            if (!IsNew(instruction.gameObject, created) && instruction.text == "Chuột trái hoặc Space để ném dao.")
                instruction.fontSize = 26;
            RemoveLegacyProgressBar(canvasObject.transform, created, reused);

            resultPanel = EnsureChild(canvasObject.transform, "ResultPanel", created, reused);
            Image panelImage = EnsureComponent<Image>(resultPanel, created, reused, out bool addedPanelImage);
            if (IsNew(resultPanel, created) || addedPanelImage ||
                panelImage.color == new Color(0.015f, 0.03f, 0.07f, 0.72f))
                panelImage.color = new Color(0.015f, 0.025f, 0.045f, 0.56f);
            ConfigureRectIfNew(resultPanel, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
                Vector2.zero, Vector2.zero, created);
            RectTransform resultRect = resultPanel.GetComponent<RectTransform>();
            if (!IsNew(resultPanel, created) && resultRect != null &&
                resultRect.anchorMin == new Vector2(0.5f, 0.5f) &&
                resultRect.anchorMax == new Vector2(0.5f, 0.5f) &&
                resultRect.sizeDelta == new Vector2(460f, 220f))
            {
                resultRect.anchorMin = Vector2.zero;
                resultRect.anchorMax = Vector2.one;
                resultRect.anchoredPosition = Vector2.zero;
                resultRect.sizeDelta = Vector2.zero;
            }

            victoryPanel = EnsureChild(resultPanel.transform, "VictoryPanel", created, reused);
            Image victoryImage = EnsureComponent<Image>(victoryPanel, created, reused, out bool addedVictoryImage);
            if (IsNew(victoryPanel, created) || addedVictoryImage) victoryImage.color = new Color(0.08f, 0.22f, 0.17f, 0.98f);
            ConfigureRectIfNew(victoryPanel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(560f, 340f), created);
            ResizeDefaultResultCard(victoryPanel);
            victoryText = EnsureText(victoryPanel.transform, "VictoryText", "CHIẾN THẮNG!\nĐã cắm 8/8 dao",
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, 36, TextAnchor.MiddleCenter, created, reused);

            defeatPanel = EnsureChild(resultPanel.transform, "DefeatPanel", created, reused);
            Image defeatImage = EnsureComponent<Image>(defeatPanel, created, reused, out bool addedDefeatImage);
            if (IsNew(defeatPanel, created) || addedDefeatImage) defeatImage.color = new Color(0.27f, 0.08f, 0.12f, 0.98f);
            ConfigureRectIfNew(defeatPanel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(560f, 340f), created);
            ResizeDefaultResultCard(defeatPanel);
            defeatText = EnsureText(defeatPanel.transform, "DefeatText", "THẤT BẠI\nHãy thử lại!",
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, 36, TextAnchor.MiddleCenter, created, reused);

            GameObject retryObject = EnsureChild(resultPanel.transform, "RetryButton", created, reused);
            Image buttonImage = EnsureComponent<Image>(retryObject, created, reused, out bool addedButtonImage);
            bool addedButton = retryObject.GetComponent<Button>() == null;
            retry = EnsureComponent<Button>(retryObject, created, reused);
            if (retry.targetGraphic == null) retry.targetGraphic = buttonImage;
            if (IsNew(retryObject, created) || addedButtonImage)
            {
                buttonImage.color = new Color(0.45f, 0.28f, 0.12f, 1f);
            }
            if (IsNew(retryObject, created) || addedButton)
            {
                retry.interactable = false;
            }
            ConfigureRectIfNew(retryObject, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f), new Vector2(0f, -112f), new Vector2(280f, 68f), created);
            RectTransform retryRect = retryObject.GetComponent<RectTransform>();
            if (!IsNew(retryObject, created) && retryRect != null &&
                retryRect.sizeDelta == new Vector2(220f, 54f) && retryRect.anchorMin == new Vector2(0.5f, 0f))
            {
                retryRect.anchorMin = new Vector2(0.5f, 0.5f);
                retryRect.anchorMax = new Vector2(0.5f, 0.5f);
                retryRect.anchoredPosition = new Vector2(0f, -112f);
                retryRect.sizeDelta = new Vector2(280f, 68f);
            }
            Text retryLabel = EnsureText(retryObject.transform, "RetryLabel", "CHƠI LẠI", Vector2.zero,
                Vector2.one, Vector2.zero, Vector2.zero, 24, TextAnchor.MiddleCenter, created, reused);
            if (IsNew(retryLabel.gameObject, created) || retryLabel.text == "CHƠI LẠI")
            {
                retryLabel.color = new Color(1f, 0.91f, 0.69f, 1f);
                retryLabel.fontSize = 26;
            }
            if (retryLabel.text == "Chơi lại (KH-05)") retryLabel.text = "CHƠI LẠI";
            if (IsNew(resultPanel, created)) resultPanel.SetActive(false);
            if (IsNew(victoryPanel, created)) victoryPanel.SetActive(false);
            if (IsNew(defeatPanel, created)) defeatPanel.SetActive(false);
        }

        // NOTE: Giữ lại ThrowProgressBar nếu người dùng đã tùy chỉnh nội dung; chỉ xóa tự động nếu đúng là thanh sinh mặc định cũ.
        private static void RemoveLegacyProgressBar(Transform canvas, List<string> created, List<string> reused)
        {
            Transform legacy = canvas.Find("ThrowProgressBar");
            if (legacy == null) return;

            Transform fill = legacy.childCount == 1 && legacy.GetChild(0).name == "Fill"
                ? legacy.GetChild(0) : null;
            bool generatedOnly = fill != null && fill.childCount == 0 &&
                                 IsGeneratedProgressBarImage(legacy.gameObject) &&
                                 IsGeneratedProgressBarImage(fill.gameObject);
            if (generatedOnly)
            {
                Undo.DestroyObjectImmediate(legacy.gameObject);
                created.Add("Removed legacy ThrowProgressBar/Fill UI");
                return;
            }

            if (legacy.gameObject.activeSelf)
            {
                Undo.RecordObject(legacy.gameObject, "Hide legacy Knife Hit progress bar");
                legacy.gameObject.SetActive(false);
                EditorSceneManager.MarkSceneDirty(canvas.gameObject.scene);
            }
            reused.Add("Preserved customized legacy ThrowProgressBar in inactive state");
            Debug.LogWarning("[KnifeHit] ThrowProgressBar có nội dung tùy chỉnh nên được giữ lại nhưng ẩn. " +
                             "Controller không còn tham chiếu hoặc cần thanh này.");
        }

        private static bool IsGeneratedProgressBarImage(GameObject gameObject)
        {
            if (gameObject.GetComponent<Image>() == null || gameObject.GetComponents<Image>().Length != 1 ||
                gameObject.GetComponents<Graphic>().Length != 1)
                return false;

            foreach (Component component in gameObject.GetComponents<Component>())
                if (!(component is RectTransform) && !(component is CanvasRenderer) && !(component is Image))
                    return false;
            return true;
        }

        private static void ResizeDefaultResultCard(GameObject panel)
        {
            RectTransform rect = panel.GetComponent<RectTransform>();
            if (rect == null || rect.sizeDelta != new Vector2(520f, 260f)) return;
            if (rect.anchoredPosition == new Vector2(0f, 40f)) rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = new Vector2(560f, 340f);
        }

        private static Text EnsureText(Transform parent, string name, string value, Vector2 anchorMin,
            Vector2 anchorMax, Vector2 position, Vector2 size, int fontSize, TextAnchor alignment,
            List<string> created, List<string> reused)
        {
            GameObject textObject = EnsureChild(parent, name, created, reused);
            Text text = EnsureComponent<Text>(textObject, created, reused, out bool addedText);
            if (IsNew(textObject, created) || addedText)
            {
                RectTransform rect = textObject.GetComponent<RectTransform>();
                rect.anchorMin = anchorMin;
                rect.anchorMax = anchorMax;
                rect.pivot = (anchorMin + anchorMax) * 0.5f;
                rect.anchoredPosition = position;
                rect.sizeDelta = size;
                text.text = value;
                text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                text.fontSize = fontSize;
                text.alignment = alignment;
                text.color = Color.white;
                text.raycastTarget = false;
            }
            else if (name == "KnifeCounter" && text.text.StartsWith("Dao còn:"))
            {
                text.fontSize = 34;
                text.color = new Color(0.94f, 0.88f, 0.68f, 1f);
            }
            else if (name == "SuccessfulThrowCounter" && text.text.StartsWith("Đã cắm:"))
            {
                text.fontSize = 32;
                text.color = new Color(0.67f, 0.92f, 0.78f, 1f);
            }
            return text;
        }

        private static void EnsureUiEventSystem(Transform root, List<string> created, List<string> reused)
        {
            EventSystem[] systems = root.GetComponentsInChildren<EventSystem>(true);
            if (systems.Length > 1)
                throw new InvalidOperationException("KnifeHit scene có nhiều EventSystem; builder giữ nguyên để tránh nhân đôi input module.");

            GameObject eventSystemObject;
            if (systems.Length == 1)
            {
                eventSystemObject = systems[0].gameObject;
                reused.Add("EventSystem");
            }
            else
            {
                eventSystemObject = EnsureChild(root, "KnifeHitEventSystem", created, reused);
                EnsureComponent<EventSystem>(eventSystemObject, created, reused);
            }

            if (eventSystemObject.GetComponent<StandaloneInputModule>() != null)
                throw new InvalidOperationException("KnifeHitEventSystem đang dùng StandaloneInputModule; không thêm input module thứ hai.");
            EnsureComponent<InputSystemUIInputModule>(eventSystemObject, created, reused);
        }

        private static void ConfigureRectIfNew(GameObject gameObject, Vector2 anchorMin,
            Vector2 anchorMax, Vector2 pivot, Vector2 position, Vector2 size, List<string> created)
        {
            if (!IsNew(gameObject, created)) return;
            RectTransform rect = gameObject.GetComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = pivot;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        // ======================== Tạo & Nạp Asset (Config, Texture, Material, Prefab, Audio) ========================
        private static GameObject EnsureChild(Transform parent, string name, List<string> created,
            List<string> reused)
        {
            GameObject found = null;
            for (int i = 0; i < parent.childCount; i++)
            {
                Transform child = parent.GetChild(i);
                if (child.name != name) continue;
                if (found != null) throw new InvalidOperationException($"Có object trùng tên '{name}' dưới '{parent.name}'.");
                found = child.gameObject;
            }
            if (found != null)
            {
                reused.Add(name);
                return found;
            }

            var createdObject = new GameObject(name);
            Undo.RegisterCreatedObjectUndo(createdObject, "Create Knife Hit foundation object");
            createdObject.transform.SetParent(parent, false);
            created.Add(name);
            return createdObject;
        }

        private static T EnsureComponent<T>(GameObject gameObject, List<string> created,
            List<string> reused) where T : Component
        {
            return EnsureComponent<T>(gameObject, created, reused, out _);
        }

        private static T EnsureComponent<T>(GameObject gameObject, List<string> created,
            List<string> reused, out bool added) where T : Component
        {
            T component = gameObject.GetComponent<T>();
            if (component != null)
            {
                added = false;
                return component;
            }
            component = Undo.AddComponent<T>(gameObject);
            if (component == null) throw new InvalidOperationException($"Không thêm được {typeof(T).Name} vào {gameObject.name}.");
            created.Add(typeof(T).Name + " on " + gameObject.name);
            added = true;
            return component;
        }

        private static bool IsNew(GameObject gameObject, List<string> created)
        {
            return created.Contains(gameObject.name);
        }

        // NOTE: Chỉ gán property khi đang null để không bao giờ ghi đè reference người dùng đã tự nối trong Inspector.
        private static void SetReferenceIfEmpty(Component component, string propertyName, UnityEngine.Object value)
        {
            var serialized = new SerializedObject(component);
            SerializedProperty property = serialized.FindProperty(propertyName);
            if (property == null || property.objectReferenceValue != null) return;
            property.objectReferenceValue = value;
            serialized.ApplyModifiedProperties();
            EditorUtility.SetDirty(component);
            EditorSceneManager.MarkSceneDirty(component.gameObject.scene);
        }

        private static KnifeHitConfig LoadOrCreateConfig(List<string> created, List<string> reused)
        {
            KnifeHitConfig config = AssetDatabase.LoadAssetAtPath<KnifeHitConfig>(ConfigPath);
            if (config != null)
            {
                reused.Add(ConfigPath);
                return config;
            }
            if (File.Exists(ToFullPath(ConfigPath)))
                throw new InvalidOperationException("Config asset đã có file nhưng không load được; builder không ghi đè: " + ConfigPath);
            config = ScriptableObject.CreateInstance<KnifeHitConfig>();
            AssetDatabase.CreateAsset(config, ConfigPath);
            EditorUtility.SetDirty(config);
            AssetDatabase.SaveAssetIfDirty(config);
            created.Add(ConfigPath);
            return config;
        }

        private static float EnsureKnifeVisibilityScale(KnifeHitConfig config,
            List<string> created, List<string> reused)
        {
            var serialized = new SerializedObject(config);
            SerializedProperty scale = serialized.FindProperty("embeddedKnifeScale");
            if (scale == null) throw new MissingFieldException("KnifeHitConfig.embeddedKnifeScale is missing.");

            if (Mathf.Approximately(scale.floatValue, LegacyEmbeddedKnifeScale))
            {
                scale.floatValue = DefaultKnifeVisualScale;
                serialized.ApplyModifiedProperties();
                EditorUtility.SetDirty(config);
                AssetDatabase.SaveAssetIfDirty(config);
                created.Add($"KnifeHitConfig.embeddedKnifeScale {LegacyEmbeddedKnifeScale:F2} -> {DefaultKnifeVisualScale:F2}");
            }
            else
            {
                reused.Add($"KnifeHitConfig.embeddedKnifeScale {scale.floatValue:F2}");
            }

            return scale.floatValue;
        }

        private static Texture2D LoadOrCreateParticleTexture(List<string> created, List<string> reused)
        {
            Texture2D texture = AssetDatabase.LoadAssetAtPath<Texture2D>(ParticleTexturePath);
            if (texture != null)
            {
                reused.Add(ParticleTexturePath);
                return texture;
            }
            if (File.Exists(ToFullPath(ParticleTexturePath)))
                throw new InvalidOperationException("Particle texture đã tồn tại nhưng không load được; builder không ghi đè: " + ParticleTexturePath);

            const int size = 16;
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = (x + 0.5f - size * 0.5f) / (size * 0.5f);
                float dy = (y + 0.5f - size * 0.5f) / (size * 0.5f);
                float distance = Mathf.Sqrt(dx * dx + dy * dy);
                byte alpha = distance <= 0.60f ? (byte)255 :
                    distance <= 0.82f ? (byte)180 :
                    distance <= 1f ? (byte)72 : (byte)0;
                pixels[y * size + x] = new Color32(255, 255, 255, alpha);
            }

            var generated = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "ParticleSpark",
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
            generated.SetPixels32(pixels);
            generated.Apply(false, false);
            File.WriteAllBytes(ToFullPath(ParticleTexturePath), generated.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(generated);
            AssetDatabase.ImportAsset(ParticleTexturePath, ImportAssetOptions.ForceSynchronousImport);
            var importer = AssetImporter.GetAtPath(ParticleTexturePath) as TextureImporter;
            if (importer == null) throw new InvalidOperationException("Không tạo được TextureImporter cho particle texture.");
            importer.textureType = TextureImporterType.Default;
            importer.alphaSource = TextureImporterAlphaSource.FromInput;
            importer.alphaIsTransparency = true;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.isReadable = true;
            importer.SaveAndReimport();
            texture = AssetDatabase.LoadAssetAtPath<Texture2D>(ParticleTexturePath);
            if (texture == null) throw new InvalidOperationException("Không import được particle texture.");
            created.Add(ParticleTexturePath);
            return texture;
        }

        // Nạp hoặc sinh mới Material dùng shader URP Particles/Unlit chế độ trong suốt để tránh lỗi ô vuông đục hoặc thiếu shader (magenta).
        private static Material LoadOrCreateParticleMaterial(Texture2D particleTexture,
            List<string> created, List<string> reused)
        {
            Material material = AssetDatabase.LoadAssetAtPath<Material>(ParticleMaterialPath);
            Shader particleShader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (particleShader == null)
                throw new InvalidOperationException("Không tìm thấy URP Particles/Unlit shader cho hiệu ứng 2D.");
            if (material != null)
            {
                bool isPreviousGeneratedMaterial = material.shader != null &&
                    material.shader.name == "Sprites/Default" && material.mainTexture == null;
                bool isUnconfiguredUrpMaterial = material.shader == particleShader && material.mainTexture == null;
                if (isPreviousGeneratedMaterial || isUnconfiguredUrpMaterial)
                {
                    material.shader = particleShader;
                    material.mainTexture = particleTexture;
                    ConfigureTransparentParticleMaterial(material);
                    EditorUtility.SetDirty(material);
                    AssetDatabase.SaveAssetIfDirty(material);
                    created.Add("Particle material URP/alpha configuration: " + ParticleMaterialPath);
                }
                else
                {
                    reused.Add(ParticleMaterialPath);
                }
                return material;
            }
            if (File.Exists(ToFullPath(ParticleMaterialPath)))
                throw new InvalidOperationException("Particle material đã tồn tại nhưng không load được; builder không ghi đè: " + ParticleMaterialPath);

            material = new Material(particleShader) { name = "KnifeHitParticles" };
            material.mainTexture = particleTexture;
            ConfigureTransparentParticleMaterial(material);
            AssetDatabase.CreateAsset(material, ParticleMaterialPath);
            EditorUtility.SetDirty(material);
            AssetDatabase.SaveAssetIfDirty(material);
            created.Add(ParticleMaterialPath);
            return material;
        }

        // Cấu hình thông số blend Alpha/Transparent và tắt ZWrite cho material hạt URP 2D.
        private static void ConfigureTransparentParticleMaterial(Material material)
        {
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_Blend", 0f);
            material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            material.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
            material.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
            material.SetFloat("_ZWrite", 0f);
            material.SetOverrideTag("RenderType", "Transparent");
            material.renderQueue = (int)RenderQueue.Transparent;
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            material.DisableKeyword("_ALPHAMODULATE_ON");
        }

        private static Sprite LoadOrCreateSprite(string path, Func<Texture2D> createTexture,
            List<string> created, List<string> reused)
        {
            Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite != null)
            {
                reused.Add(path);
                return sprite;
            }
            if (File.Exists(ToFullPath(path)))
                throw new InvalidOperationException($"Đã có file {path} nhưng không import được Sprite; builder không ghi đè file. Hãy kiểm tra Inspector/importer.");

            Texture2D texture = createTexture();
            File.WriteAllBytes(ToFullPath(path), texture.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) throw new InvalidOperationException($"Không tạo được TextureImporter cho {path}.");
            importer.textureType = TextureImporterType.Sprite;
            importer.spritePixelsPerUnit = 100f;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.SaveAndReimport();
            sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite == null) throw new InvalidOperationException($"Không import được Sprite {path}.");
            created.Add(path);
            return sprite;
        }

        private static void EnsureProjectilePrefab(Sprite knifeSprite, Sprite placeholderKnife,
            float knifeVisualScale, List<string> created, List<string> reused)
        {
            GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(ProjectilePath);
            if (existing != null)
            {
                reused.Add(ProjectilePath);
                SpriteRenderer existingRenderer = existing.GetComponent<SpriteRenderer>();
                bool replacePlaceholder = existingRenderer != null && existingRenderer.sprite == placeholderKnife;
                bool upgradeKnownScale = Vector3.Distance(existing.transform.localScale,
                    Vector3.one * LegacyProjectileVisualScale) <= 0.0001f;
                if (replacePlaceholder || upgradeKnownScale)
                {
                    GameObject contents = PrefabUtility.LoadPrefabContents(ProjectilePath);
                    try
                    {
                        SpriteRenderer prefabRenderer = contents.GetComponent<SpriteRenderer>();
                        bool changed = false;
                        if (prefabRenderer != null && prefabRenderer.sprite == placeholderKnife)
                        {
                            prefabRenderer.sprite = knifeSprite;
                            changed = true;
                        }
                        Vector3 desiredScale = Vector3.one * knifeVisualScale;
                        if (Vector3.Distance(contents.transform.localScale,
                                Vector3.one * LegacyProjectileVisualScale) <= 0.0001f)
                        {
                            contents.transform.localScale = desiredScale;
                            changed = true;
                        }
                        if (changed)
                        {
                            PrefabUtility.SaveAsPrefabAsset(contents, ProjectilePath);
                            created.Add("Updated KnifeHitProjectile " + (upgradeKnownScale ? "sprite/visibility scale" : "sprite"));
                        }
                    }
                    finally { PrefabUtility.UnloadPrefabContents(contents); }
                }
                return;
            }
            if (File.Exists(ToFullPath(ProjectilePath)))
                throw new InvalidOperationException($"Prefab path đã có file không đọc được; builder không ghi đè: {ProjectilePath}.");

            var projectile = new GameObject("KnifeHitProjectile");
            projectile.transform.localScale = Vector3.one * knifeVisualScale;
            SpriteRenderer renderer = projectile.AddComponent<SpriteRenderer>();
            renderer.sprite = knifeSprite;
            renderer.sortingOrder = 10;
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(projectile, ProjectilePath);
            Undo.DestroyObjectImmediate(projectile);
            if (prefab == null) throw new IOException("Không lưu được prefab " + ProjectilePath);
            created.Add(ProjectilePath);
        }

        private static Sprite BackgroundPlaceholder() => AssetDatabase.LoadAssetAtPath<Sprite>(BackgroundSpritePath);

        // Nạp audio từ thư mục module và ép import setting chuẩn (Mono, PCM, DecompressOnLoad) để phát tức thì không trễ.
        private static AudioClip LoadModuleAudio(string clipName, List<string> created, List<string> reused)
        {
            string path = AudioPath + "/" + clipName + ".wav";
            if (!File.Exists(ToFullPath(path)))
                throw new FileNotFoundException("Thiếu audio feedback của Knife Hit: " + path, ToFullPath(path));

            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            AudioImporter importer = AssetImporter.GetAtPath(path) as AudioImporter;
            if (importer == null) throw new InvalidOperationException("Không tạo được AudioImporter cho " + path);
            AudioImporterSampleSettings sampleSettings = importer.defaultSampleSettings;
            bool changed = !importer.forceToMono || importer.loadInBackground ||
                           sampleSettings.loadType != AudioClipLoadType.DecompressOnLoad ||
                           sampleSettings.compressionFormat != AudioCompressionFormat.PCM;
            importer.forceToMono = true;
            importer.loadInBackground = false;
            sampleSettings.loadType = AudioClipLoadType.DecompressOnLoad;
            sampleSettings.compressionFormat = AudioCompressionFormat.PCM;
            importer.defaultSampleSettings = sampleSettings;
            if (changed) importer.SaveAndReimport();
            AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            if (clip == null) throw new InvalidOperationException("Không import được AudioClip " + path);
            if (changed) created.Add("Audio import settings: " + path);
            else reused.Add(path);
            return clip;
        }

        // Nạp sprite art chính thức (hoặc dùng fallback placeholder nếu chưa có) và chuẩn hóa PPU = 100, Point filter.
        private static Sprite LoadAuthoredSprite(string path, Sprite fallback, List<string> created,
            List<string> reused)
        {
            if (!File.Exists(ToFullPath(path))) return fallback;
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) throw new InvalidOperationException("Không tạo được TextureImporter cho " + path);
            bool changed = importer.textureType != TextureImporterType.Sprite ||
                           importer.spriteImportMode != SpriteImportMode.Single ||
                           !Mathf.Approximately(importer.spritePixelsPerUnit, 100f) ||
                           importer.filterMode != FilterMode.Point ||
                           importer.textureCompression != TextureImporterCompression.Uncompressed ||
                           importer.mipmapEnabled || !importer.alphaIsTransparency;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 100f;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            if (changed) importer.SaveAndReimport();
            Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite == null) throw new InvalidOperationException("Không import được art Sprite " + path);
            if (changed) created.Add("Importer settings: " + path);
            else reused.Add(path);
            return sprite;
        }

        private static void EnsureFolder(string assetFolder)
        {
            if (AssetDatabase.IsValidFolder(assetFolder)) return;
            string parent = Path.GetDirectoryName(assetFolder)?.Replace('\\', '/');
            if (string.IsNullOrEmpty(parent)) throw new InvalidOperationException("Đường dẫn folder không hợp lệ: " + assetFolder);
            EnsureFolder(parent);
            string guid = AssetDatabase.CreateFolder(parent, Path.GetFileName(assetFolder));
            if (string.IsNullOrEmpty(guid)) throw new IOException("Không tạo được folder " + assetFolder);
        }

        private static string ToFullPath(string assetPath) =>
            Path.GetFullPath(Path.Combine(Application.dataPath, "..", assetPath));

        // ======================== Kiểm tra Toàn vẹn Scene (Validation) & Tạo Texture Placeholder ========================
        // Kiểm tra toàn diện cấu trúc scene, camera, UI, EventSystem, config, prefab, particle material và Missing Script.
        private static string ValidateScene(Scene scene, out List<string> failures)
        {
            failures = new List<string>();
            if (!scene.IsValid() || !scene.isLoaded)
            {
                failures.Add("KnifeHit scene chưa được load trong Editor.");
                return string.Join("\n", failures);
            }

            GameObject root = FindUniqueByName(scene, "KnifeHitRoot", failures);
            if (root == null)
            {
                failures.Add("Thiếu GameObject KnifeHitRoot.");
                return BuildReport(scene, failures);
            }
            RequireUniqueChild(scene, root.transform, "Main Camera", failures);
            RequireUniqueChild(scene, root.transform, "Global Light 2D", failures);
            RequireUniqueChild(scene, root.transform, "Background", failures);
            GameObject targetRoot = RequireUniqueChild(scene, root.transform, "TargetRoot", failures);
            RequireUniqueChild(scene, root.transform, "ThrowOrigin", failures);
            RequireUniqueChild(scene, root.transform, "ProjectileRoot", failures);
            GameObject feedbackRoot = RequireUniqueChild(scene, root.transform, "FeedbackVfxRoot", failures);
            GameObject audioObject = RequireUniqueChild(scene, root.transform, "KnifeHitAudio", failures);
            GameObject controllerObject = RequireUniqueChild(scene, root.transform, "KnifeHitController", failures);
            GameObject ui = RequireUniqueChild(scene, root.transform, "UI", failures);
            KnifeHitConfig config = AssetDatabase.LoadAssetAtPath<KnifeHitConfig>(ConfigPath);
            Material particleMaterial = AssetDatabase.LoadAssetAtPath<Material>(ParticleMaterialPath);
            if (particleMaterial == null || particleMaterial.shader == null ||
                particleMaterial.shader.name != "Universal Render Pipeline/Particles/Unlit")
                failures.Add("KnifeHitParticles.mat cần dùng URP Particles/Unlit shader.");
            else if (!particleMaterial.IsKeywordEnabled("_SURFACE_TYPE_TRANSPARENT") ||
                     !Mathf.Approximately(particleMaterial.GetFloat("_Surface"), 1f) ||
                     !Mathf.Approximately(particleMaterial.GetFloat("_ZWrite"), 0f) ||
                     particleMaterial.renderQueue != (int)RenderQueue.Transparent)
                failures.Add("URP particle material phải dùng Alpha/Transparent blend, ZWrite tắt và Transparent queue.");
            else if (!(particleMaterial.mainTexture is Texture2D particleTexture) || !particleTexture.isReadable ||
                     particleTexture.GetPixel(0, 0).a > 0.02f ||
                     particleTexture.GetPixel(particleTexture.width / 2, particleTexture.height / 2).a < 0.9f)
                failures.Add("Particle material cần texture RGBA đọc được, trong suốt ở góc và đặc ở tâm để không vẽ ô vuông.");

            GameObject cameraObject = FindUniqueByName(scene, "Main Camera", failures);
            Camera camera = cameraObject != null ? cameraObject.GetComponent<Camera>() : null;
            if (camera == null) failures.Add("Main Camera thiếu Camera component.");
            else if (!camera.orthographic || !Mathf.Approximately(camera.orthographicSize, 5f))
                failures.Add("Camera phải là Orthographic với Size = 5.");
            if (cameraObject != null && !cameraObject.CompareTag("MainCamera"))
                failures.Add("Main Camera phải dùng tag MainCamera.");

            if (targetRoot != null)
            {
                GameObject visual = RequireUniqueChild(scene, targetRoot.transform, "TargetVisual", failures);
                RequireUniqueChild(scene, targetRoot.transform, "EmbeddedKnives", failures);
                SpriteRenderer renderer = visual != null ? visual.GetComponent<SpriteRenderer>() : null;
                if (renderer == null || renderer.sprite == null) failures.Add("TargetVisual thiếu SpriteRenderer/Sprite.");
                KnifeHitTarget target = targetRoot.GetComponent<KnifeHitTarget>();
                if (target == null || !target.IsConfigured) failures.Add("KnifeHitTarget thiếu Inspector references hoặc config hợp lệ.");
                else if (target.TargetRoot != targetRoot.transform || target.TargetVisual != renderer ||
                         target.EmbeddedKnives != targetRoot.transform.Find("EmbeddedKnives"))
                    failures.Add("KnifeHitTarget đang trỏ sai TargetRoot/TargetVisual/EmbeddedKnives.");
            }

            KnifeHitController controller = controllerObject != null
                ? controllerObject.GetComponent<KnifeHitController>() : null;
            if (controller == null || !controller.IsFoundationReady)
                failures.Add("KnifeHitController thiếu component hoặc một hay nhiều Inspector references.");
            else
            {
                KnifeHitTarget sceneTarget = targetRoot != null ? targetRoot.GetComponent<KnifeHitTarget>() : null;
                if (controller.Target != sceneTarget || controller.Config != sceneTarget?.Config ||
                    controller.ThrowOrigin != root.transform.Find("ThrowOrigin") ||
                    controller.ProjectileRoot != root.transform.Find("ProjectileRoot"))
                    failures.Add("KnifeHitController đang trỏ sai config/target/throw origin/projectile root.");
                if (ui != null && (controller.KnifeCounter != ui.transform.Find("KnifeCounter")?.GetComponent<Text>() ||
                    controller.SuccessfulThrowCounter != ui.transform.Find("SuccessfulThrowCounter")?.GetComponent<Text>() ||
                    controller.InstructionText != ui.transform.Find("InstructionText")?.GetComponent<Text>() ||
                    controller.ResultPanel != ui.transform.Find("ResultPanel")?.gameObject ||
                    controller.VictoryPanel != ui.transform.Find("ResultPanel/VictoryPanel")?.gameObject ||
                    controller.VictoryText != ui.transform.Find("ResultPanel/VictoryPanel/VictoryText")?.GetComponent<Text>() ||
                    controller.DefeatPanel != ui.transform.Find("ResultPanel/DefeatPanel")?.gameObject ||
                    controller.DefeatText != ui.transform.Find("ResultPanel/DefeatPanel/DefeatText")?.GetComponent<Text>() ||
                    controller.RetryButton != ui.transform.Find("ResultPanel/RetryButton")?.GetComponent<Button>()))
                    failures.Add("KnifeHitController đang trỏ sai UI references.");
                if (controller.Config != config)
                    failures.Add("KnifeHitController phải tham chiếu Config asset của module.");
            }

            KnifeHitFeedback feedback = controllerObject != null
                ? controllerObject.GetComponent<KnifeHitFeedback>() : null;
            AudioSource audioSource = audioObject != null ? audioObject.GetComponent<AudioSource>() : null;
            if (feedback == null || !feedback.IsConfigured || feedback.Controller != controller ||
                feedback.Source != audioSource || feedback.FeedbackRoot != feedbackRoot?.transform)
                failures.Add("KnifeHitFeedback thiếu component hoặc sai Controller/AudioSource/FeedbackVfxRoot reference.");
            if (feedback != null && !feedback.HasCompleteAudioSet)
                failures.Add("KnifeHitFeedback cần đủ năm AudioClip của Knife Hit.");
            if (feedback != null && feedback.ParticleMaterial == null)
                failures.Add("KnifeHitFeedback thiếu material particle; burst có thể hiện magenta.");
            if (audioSource != null && (audioSource.playOnAwake || audioSource.loop || audioSource.spatialBlend != 0f))
                failures.Add("KnifeHitAudio cần AudioSource 2D, không loop và không tự phát.");

            if (ui != null)
            {
                RequireUniqueChild(scene, ui.transform, "KnifeCounter", failures);
                RequireUniqueChild(scene, ui.transform, "SuccessfulThrowCounter", failures);
                RequireUniqueChild(scene, ui.transform, "InstructionText", failures);
                Transform progressBar = ui.transform.Find("ThrowProgressBar");
                if (progressBar != null && progressBar.gameObject.activeSelf)
                    failures.Add("ThrowProgressBar dư thừa phải được gỡ khỏi HUD hoặc ẩn.");
                GameObject panel = RequireUniqueChild(scene, ui.transform, "ResultPanel", failures);
                if (panel != null)
                {
                    GameObject victory = RequireUniqueChild(scene, panel.transform, "VictoryPanel", failures);
                    GameObject defeat = RequireUniqueChild(scene, panel.transform, "DefeatPanel", failures);
                    if (victory == null || victory.transform.Find("VictoryText")?.GetComponent<Text>() == null)
                        failures.Add("VictoryPanel cần VictoryText.");
                    if (defeat == null || defeat.transform.Find("DefeatText")?.GetComponent<Text>() == null)
                        failures.Add("DefeatPanel cần DefeatText.");
                    GameObject retryObject = RequireUniqueChild(scene, panel.transform, "RetryButton", failures);
                    if (retryObject == null || retryObject.GetComponent<Button>() == null)
                        failures.Add("RetryButton cần Button component.");
                    else if (retryObject.GetComponent<Button>().interactable)
                        failures.Add("RetryButton phải disabled khi lượt mới chưa có kết quả.");
                    if (retryObject != null && retryObject.GetComponentInChildren<Text>(true) == null)
                        failures.Add("RetryButton thiếu nhãn Text.");
                    if (panel.activeSelf || (victory != null && victory.activeSelf) || (defeat != null && defeat.activeSelf))
                        failures.Add("ResultPanel cần inactive cho tới khi gameplay kết thúc.");
                }
                Canvas canvas = ui.GetComponent<Canvas>();
                CanvasScaler scaler = ui.GetComponent<CanvasScaler>();
                if (canvas == null || canvas.renderMode != RenderMode.ScreenSpaceOverlay)
                    failures.Add("UI cần Canvas Screen Space Overlay.");
                if (scaler == null || scaler.uiScaleMode != CanvasScaler.ScaleMode.ScaleWithScreenSize ||
                    scaler.referenceResolution != new Vector2(1920f, 1080f))
                    failures.Add("UI cần CanvasScaler Scale With Screen Size, 1920×1080.");
            }

            EventSystem[] eventSystems = root.GetComponentsInChildren<EventSystem>(true);
            if (eventSystems.Length != 1) failures.Add("KnifeHit cần đúng một EventSystem trong scene.");
            else
            {
                if (eventSystems[0].GetComponent<InputSystemUIInputModule>() == null)
                    failures.Add("KnifeHitEventSystem thiếu InputSystemUIInputModule.");
                if (eventSystems[0].GetComponent<StandaloneInputModule>() != null)
                    failures.Add("KnifeHit không được dùng StandaloneInputModule với Input System.");
            }

            if (config == null) failures.Add("Thiếu Config asset: " + ConfigPath);
            else if (!config.IsValid) failures.Add("Config asset có thông số không hợp lệ.");
            else if (config.RequiredKnifeCount != 8 || config.InitialEmbeddedKnifeCount != 2 ||
                     !Mathf.Approximately(config.RotationSpeedDegreesPerSecond, 90f) ||
                     !Mathf.Approximately(config.ProjectileSpeed, 15f) ||
                     !Mathf.Approximately(config.ThrowCooldown, 0.2f) ||
                     !Mathf.Approximately(config.TargetRadius, 1.28f) ||
                     !Mathf.Approximately(config.CollisionAngleThreshold, 0.12f))
                failures.Add("Config không khớp thông số prototype KH-02; asset hiện có được giữ nguyên, không tự ghi đè.");

            GameObject projectile = AssetDatabase.LoadAssetAtPath<GameObject>(ProjectilePath);
            SpriteRenderer projectileRenderer = projectile != null ? projectile.GetComponent<SpriteRenderer>() : null;
            if (projectileRenderer == null || projectileRenderer.sprite == null)
                failures.Add("Thiếu prefab projectile hoặc SpriteRenderer/Sprite: " + ProjectilePath);
            if (projectile != null && (projectile.GetComponent<Rigidbody2D>() != null ||
                projectile.GetComponent<Collider2D>() != null))
                failures.Add("KH-03 projectile prefab không được có physics/collider; chuyển động hiện do script điều khiển.");
            if (projectile != null)
            {
                foreach (MonoBehaviour behaviour in projectile.GetComponents<MonoBehaviour>())
                    if (!(behaviour is KnifeHitProjectile))
                        failures.Add("Projectile prefab có MonoBehaviour ngoài KnifeHitProjectile: " +
                                     (behaviour != null ? behaviour.GetType().Name : "Missing Script"));
                if (GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(projectile) > 0)
                    failures.Add("Projectile prefab có Missing Script.");
            }

            if (targetRoot != null && config != null)
            {
                Transform embedded = targetRoot.transform.Find("EmbeddedKnives");
                Sprite knifeSprite = AssetDatabase.LoadAssetAtPath<Sprite>(KnifeSpritePath);
                if (embedded == null || CountKnifePlaceholders(embedded, knifeSprite) < config.InitialEmbeddedKnifeCount)
                    failures.Add($"EmbeddedKnives cần ít nhất {config.InitialEmbeddedKnifeCount} placeholder dao.");
            }

            GameObject lightObject = FindUniqueByName(scene, "Global Light 2D", failures);
            if (lightObject == null || lightObject.GetComponent<Light2D>() == null ||
                lightObject.GetComponent<Light2D>().lightType != Light2D.LightType.Global)
                failures.Add("Global Light 2D cần Light2D component loại Global.");

            ValidateSpriteImport(TargetSpritePath, failures);
            ValidateSpriteImport(KnifeSpritePath, failures);
            ValidateSpriteImport(BackgroundSpritePath, failures);
            ValidateNoMissingScripts(scene, failures);
            ValidateNoDuplicateRequiredNames(scene, failures);
            return BuildReport(scene, failures);
        }

        private static void ValidateSpriteImport(string path, List<string> failures)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (importer == null || sprite == null)
            {
                failures.Add("Thiếu placeholder Sprite: " + path);
                return;
            }
            if (importer.textureType != TextureImporterType.Sprite ||
                !Mathf.Approximately(importer.spritePixelsPerUnit, 100f) || importer.filterMode != FilterMode.Point)
                failures.Add("Sprite import cần Sprite (2D and UI), PPU 100, Point filter: " + path);
        }

        private static void ValidateNoMissingScripts(Scene scene, List<string> failures)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            foreach (Transform transform in root.GetComponentsInChildren<Transform>(true))
            {
                int missing = GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(transform.gameObject);
                if (missing > 0) failures.Add($"{GetHierarchyPath(transform)} có {missing} Missing Script.");
            }
        }

        private static void ValidateNoDuplicateRequiredNames(Scene scene, List<string> failures)
        {
            string[] requiredNames =
            {
                "KnifeHitRoot", "Main Camera", "Global Light 2D", "Background", "TargetRoot", "TargetVisual",
                "EmbeddedKnives", "ThrowOrigin", "ProjectileRoot", "KnifePreview",
                "KnifeHitController", "FeedbackVfxRoot", "KnifeHitAudio", "UI", "KnifeCounter", "InstructionText", "ResultPanel",
                "SuccessfulThrowCounter", "VictoryPanel", "VictoryText",
                "DefeatPanel", "DefeatText", "RetryButton", "RetryLabel"
            };
            foreach (string name in requiredNames)
            {
                int count = FindAllByName(scene, name).Count;
                if (count != 1) failures.Add($"GameObject '{name}' cần xuất hiện đúng một lần trong scene (hiện có {count}).");
            }
            var checkedEmbeddedNames = new HashSet<string>();
            foreach (GameObject knife in FindAllByPrefix(scene, "EmbeddedKnife_"))
            {
                if (!checkedEmbeddedNames.Add(knife.name)) continue;
                int count = FindAllByName(scene, knife.name).Count;
                if (count > 1) failures.Add($"GameObject '{knife.name}' bị trùng ({count} bản).");
            }
        }

        private static GameObject RequireUniqueChild(Scene scene, Transform parent, string name,
            List<string> failures)
        {
            if (parent == null) return null;
            GameObject found = null;
            int count = 0;
            for (int i = 0; i < parent.childCount; i++)
            {
                Transform child = parent.GetChild(i);
                if (child.name != name) continue;
                count++;
                found = child.gameObject;
            }
            if (count != 1) failures.Add($"{GetHierarchyPath(parent)} cần đúng một child '{name}' (hiện có {count}).");
            return count == 1 ? found : null;
        }

        private static GameObject FindUniqueByName(Scene scene, string name, List<string> failures = null)
        {
            List<GameObject> matches = FindAllByName(scene, name);
            if (matches.Count > 1)
            {
                failures?.Add($"Scene có {matches.Count} GameObject tên '{name}'.");
                return null;
            }
            return matches.Count == 1 ? matches[0] : null;
        }

        private static List<GameObject> FindAllByName(Scene scene, string name)
        {
            var matches = new List<GameObject>();
            if (!scene.IsValid() || !scene.isLoaded) return matches;
            foreach (GameObject root in scene.GetRootGameObjects())
            foreach (Transform transform in root.GetComponentsInChildren<Transform>(true))
                if (transform.name == name) matches.Add(transform.gameObject);
            return matches;
        }

        private static List<GameObject> FindAllByPrefix(Scene scene, string prefix)
        {
            var matches = new List<GameObject>();
            if (!scene.IsValid() || !scene.isLoaded) return matches;
            foreach (GameObject root in scene.GetRootGameObjects())
            foreach (Transform transform in root.GetComponentsInChildren<Transform>(true))
                if (transform.name.StartsWith(prefix, StringComparison.Ordinal)) matches.Add(transform.gameObject);
            return matches;
        }

        private static string BuildReport(Scene scene, List<string> failures)
        {
            int gameObjects = 0;
            if (scene.IsValid() && scene.isLoaded)
                foreach (GameObject root in scene.GetRootGameObjects())
                    gameObjects += root.GetComponentsInChildren<Transform>(true).Length;
            return $"Scene: {ScenePath}\nGameObjects trong scene: {gameObjects}\n" +
                   (failures.Count == 0 ? "Validation: PASS" : "Validation: FAIL (" + failures.Count + " lỗi)");
        }

        private static string JoinOrNone(List<string> items) =>
            items.Count == 0 ? "không có" : string.Join(", ", items);

        private static string GetHierarchyPath(Transform transform)
        {
            string path = transform.name;
            while (transform.parent != null)
            {
                transform = transform.parent;
                path = transform.name + "/" + path;
            }
            return path;
        }

        // Sinh texture hình tròn vân gỗ placeholder khi chưa có sprite art EnchantedLog.
        private static Texture2D CreateTargetTexture()
        {
            const int size = 256;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var pixels = new Color32[size * size];
            Vector2 center = new Vector2((size - 1) * 0.5f, (size - 1) * 0.5f);
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float radius = Vector2.Distance(new Vector2(x, y), center) / (size * 0.5f);
                if (radius > 0.96f) continue;
                float angle = Mathf.Atan2(y - center.y, x - center.x);
                float grain = Mathf.Abs(Mathf.Sin(radius * 42f + Mathf.Sin(angle * 3f) * 1.4f));
                Color color = Color.Lerp(new Color(0.29f, 0.13f, 0.065f),
                    new Color(0.72f, 0.43f, 0.2f), grain * 0.52f + 0.22f);
                if (radius > 0.86f) color *= 0.58f;
                pixels[y * size + x] = color;
            }
            texture.SetPixels32(pixels);
            texture.Apply();
            return texture;
        }

        private static Texture2D CreateKnifeTexture()
        {
            const int width = 64;
            const int height = 256;
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            var pixels = new Color32[width * height];
            for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                float centerX = (width - 1) * 0.5f;
                float halfWidth = Mathf.Clamp((224f - y) * 0.45f, 1f, 7f);
                bool blade = y >= 118 && y <= 224 && Mathf.Abs(x - centerX) <= halfWidth;
                bool guard = y >= 108 && y < 119 && x >= 10 && x <= 53;
                bool handle = y >= 48 && y < 108 && Mathf.Abs(x - centerX) <= 6f;
                bool pommel = y >= 38 && y < 49 && Mathf.Abs(x - centerX) <= 9f;
                if (blade) pixels[y * width + x] = new Color32(205, 222, 229, 255);
                else if (guard || pommel) pixels[y * width + x] = new Color32(221, 166, 64, 255);
                else if (handle) pixels[y * width + x] = new Color32(92, 54, 35, 255);
            }
            texture.SetPixels32(pixels);
            texture.Apply();
            return texture;
        }

        private static Texture2D CreateBackgroundTexture()
        {
            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            texture.SetPixels(new[]
            {
                new Color(0.12f, 0.18f, 0.25f), new Color(0.12f, 0.18f, 0.25f),
                new Color(0.18f, 0.23f, 0.27f), new Color(0.18f, 0.23f, 0.27f)
            });
            texture.Apply();
            return texture;
        }
    }
}
