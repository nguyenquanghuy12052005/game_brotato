using System;
using System.Reflection;
using UnityEditor;
using UnityEngine;

/// <summary>Edit-mode checks only; does not replace checking the rendered effect in Play Mode.</summary>
public static class YetiVfxRegression
{
    [MenuItem("Tools/Brotato/Check Yeti VFX")]
    public static void Run()
    {
        var root = new GameObject("YetiVfxCheck");
        Texture2D texture = new Texture2D(8, 8);
        Sprite sprite = Sprite.Create(texture, new Rect(0, 0, 8, 8), Vector2.one * 0.5f, 8);
        try
        {
            Transform body = root.AddComponent<SnowballVfx>().Setup(sprite, 1.9f);
            Check(body != root.transform && body.parent == root.transform, "Only child visual should roll.");
            Check(root.GetComponentsInChildren<SpriteRenderer>().Length == 1, "Snowball must be one solid body, no satellites.");
            Check(Mathf.Abs(body.GetComponent<SpriteRenderer>().bounds.size.x - 1.9f) < 0.001f, "Snowball diameter.");
            Check(root.GetComponent<TrailRenderer>().time < 0.2f, "Keep the trail short.");

            var zoneObject = new GameObject("Zone");
            zoneObject.transform.SetParent(root.transform);
            zoneObject.transform.localScale = Vector3.one * 2f;
            var renderer = zoneObject.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            var zone = zoneObject.AddComponent<YetiFreezeZone>();
            zone.Setup(Vector2.zero, 2.2f, 1f, 2f, sprite);
            typeof(YetiFreezeZone).GetMethod("Update", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(zone, null);
            Check(zoneObject.transform.localScale == Vector3.one * 2f, "Danger boundary must not shrink.");
            Debug.Log("Yeti VFX structural checks PASS. Still needs visual Play Mode review.");
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(root);
            UnityEngine.Object.DestroyImmediate(sprite);
            UnityEngine.Object.DestroyImmediate(texture);
        }
    }

    private static void Check(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}
