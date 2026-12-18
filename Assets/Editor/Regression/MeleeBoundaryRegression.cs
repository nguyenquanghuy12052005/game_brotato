using System;
using System.Reflection;
using UnityEditor;
using UnityEngine;

// Kiểm tra collider và biên map trên bản sao tạm của bốn form.
public static class MeleeBoundaryRegression
{
    private static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);

    [MenuItem("Tools/Brotato/Check Melee Movement Bounds")]
    public static void Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Dừng Play Mode trước khi kiểm tra biên.");

        string[] forms = { "Swordsman", "Assassin", "DaoWarrior", "QiSwordsman" };
        Type boundaryType = typeof(MapManager).Assembly.GetType("BalancingMapBoundary", true);
        const BindingFlags hidden = BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;
        MethodInfo bind = boundaryType.GetMethod("Bind", hidden);
        MethodInfo clamp = boundaryType.GetMethod("ClampActor", hidden);
        MethodInfo awake = boundaryType.GetMethod("Awake", hidden);
        int checks = 0;

        foreach (string form in forms)
        {
            string path = $"Assets/Prefabs/Player/Melee/{form}/{form}Visual.prefab";
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null) throw new Exception("Thiếu prefab " + path);
            var actor = PrefabUtility.LoadPrefabContents(path);
            try
            {
                foreach (var animator in actor.GetComponentsInChildren<Animator>(true)) animator.enabled = false;
                var collider = actor.GetComponent<Collider2D>();
                if (collider == null) collider = actor.AddComponent<CircleCollider2D>();
                collider.enabled = true;
                collider.offset = new Vector2(.17f, -.11f);
                for (int map = 0; map < 4; map++)
                for (int direction = 0; direction < 8; direction++)
                {
                    float center = map * 35f;
                    var area = new Rect(center - 14f, -8f, 28f, 16f);
                    actor.transform.position = new Vector3(center, 0f, 0f);
                    actor.transform.rotation = Quaternion.Euler(0f, 0f, direction * 45f);
                    Physics2D.SyncTransforms();
                    var boundary = bind.Invoke(null, new object[] { actor, area });
                    awake.Invoke(boundary, null);
                    Vector2 offset = collider.transform.TransformVector(collider.offset);
                    Vector2 padding = collider.bounds.extents;
                    for (int step = 0; step < 20; step++)
                    {
                        // Cố ý dời transform trước khi đồng bộ physics để kiểm tra bounds cũ.
                        float angle = direction * Mathf.PI / 4f;
                        var point = new Vector2(center + Mathf.Cos(angle) * step * 1.7f,
                            Mathf.Sin(angle) * step * 1.7f);
                        actor.transform.position = new Vector3(point.x, point.y, 0f);
                        var result = (Vector2)clamp.Invoke(boundary, new object[] { point });
                        Vector2 edge = result + offset;
                        if (!Finite(result.x) || !Finite(result.y) ||
                            edge.x < area.xMin + padding.x - .01f || edge.x > area.xMax - padding.x + .01f ||
                            edge.y < area.yMin + padding.y - .01f || edge.y > area.yMax - padding.y + .01f)
                            throw new Exception($"Biên sai {form}, map {map}, hướng {direction}, bước {step}");
                        checks++;
                    }
                    foreach (float invalid in new[] { float.NaN, float.PositiveInfinity, float.NegativeInfinity })
                    {
                        var result = (Vector2)clamp.Invoke(boundary, new object[] { new Vector2(invalid, 0f) });
                        if (!Finite(result.x) || !Finite(result.y))
                            throw new Exception($"Tọa độ không hợp lệ ở {form}, map {map}, hướng {direction}");
                        checks++;
                    }
                }
            }
            finally { PrefabUtility.UnloadPrefabContents(actor); }
        }
        Debug.Log($"Melee boundary regression PASS: {checks} kiểm tra, 4 form, 4 map, 8 hướng.");
    }
}
