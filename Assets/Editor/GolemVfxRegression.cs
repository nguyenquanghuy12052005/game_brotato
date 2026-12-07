using System;
using System.Reflection;
using UnityEditor;
using UnityEngine;

/// <summary>Kiểm tra mesh/neo miệng, không thay thế đánh giá hình ảnh trong Play Mode.</summary>
public static class GolemVfxRegression
{
    [MenuItem("Tools/Brotato/Check Golem Fire VFX")]
    public static void Run()
    {
        var go = new GameObject("GolemFireCheck");
        var texture = new Texture2D(32, 16);
        var sprite = Sprite.Create(texture, new Rect(0, 0, 32, 16), Vector2.zero, 16f);
        try
        {
            Vector3 mouth = new Vector3(3f, 4f, 0f);
            var fire = go.AddComponent<FireConeVfx>();
            fire.Setup(sprite, 1f, mouth, Quaternion.Euler(0f, 0f, 125f), 4f);
            Mesh mesh = go.GetComponent<MeshFilter>().sharedMesh;
            Vector3[] initial = mesh.vertices;
            MethodInfo deform = typeof(FireConeVfx).GetMethod("Deform", BindingFlags.Instance | BindingFlags.NonPublic);
            deform.Invoke(fire, new object[] { 0.4f });
            Vector3[] changed = mesh.vertices;
            if (go.transform.position != mouth) throw new Exception("Mouth anchor moved.");
            bool animated = false;
            for (int i = 0; i < initial.Length; i++)
            {
                if (Mathf.Abs(initial[i].x) < 0.0001f && (changed[i] - initial[i]).sqrMagnitude > 0.000001f)
                    throw new Exception("Left edge must stay fixed during animation.");
                if ((changed[i] - initial[i]).sqrMagnitude > 0.000001f) animated = true;
            }
            if (!animated || Mathf.Abs(mesh.bounds.size.x - 8f) > 0.001f)
                throw new Exception("Fire deformation/length incorrect.");
            Vector3 center = go.transform.TransformPoint(changed[2 * 25 + 12]);
            if (!fire.ContainsPoint(center)) throw new Exception("Center of fire must hit.");
            foreach (Vector3 outside in new[] { new Vector3(-1f, 0f), new Vector3(9f, 0f), new Vector3(4f, -3f) })
                if (fire.ContainsPoint(go.transform.TransformPoint(outside)))
                    throw new Exception("Behind, beyond or beside fire must not hit.");
            Debug.Log("Golem fire geometry/hit-area PASS; review appearance in Play Mode separately.");
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(go);
            UnityEngine.Object.DestroyImmediate(sprite);
            UnityEngine.Object.DestroyImmediate(texture);
        }
    }
}
