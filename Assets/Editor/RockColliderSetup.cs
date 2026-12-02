using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

/// <summary>
/// Sinh collider chặn cho các chòm núi đá trong 4 tilemap Ground.
///
/// Tile trong dự án đều có ColliderType = None nên không có gì chặn quái, và
/// texture không bật Read/Write nên không đọc pixel trực tiếp được. Tool này
/// tạm bật Read/Write cho các texture liên quan, đọc màu trung bình của sprite,
/// phân biệt "núi đá" (xám/nâu, ít bão hoà) với "cỏ/nền" (xanh, bão hoà cao),
/// gom các ô đá liền nhau thành chòm rồi sinh một BoxCollider2D bao quanh
/// mỗi chòm. Sau đó trả Read/Write về như cũ.
///
/// CHẠY: Tools > Brotato > Sinh Collider Cho Núi Đá
/// </summary>
public static class RockColliderSetup
{
    private const string ScenePath = "Assets/Scenes/GameScene.unity";

    private const float MinValue = 0.18f;
    private const float MaxValue = 0.75f;
    private const float MaxSaturation = 0.38f;
    private const int MinBlobCells = 3;

    [MenuItem("Tools/Brotato/Sinh Collider Cho Núi Đá")]
    public static void Build()
    {
        if (EditorApplication.isPlaying)
        {
            EditorApplication.isPlaying = false;
            Debug.LogError("Đã thoát Play Mode. Chạy lại menu này.");
            return;
        }

        Scene scene = SceneManager.GetActiveScene();
        if (scene.path != ScenePath)
        {
            scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        }

        int removed = RemoveOldBlockers();
        if (removed > 0) Debug.Log($"[Rock] Đã xoá {removed} collider cũ.");

        var touchedTextures = new HashSet<Texture2D>();
        Tilemap[] tilemaps = Object.FindObjectsByType<Tilemap>(FindObjectsSortMode.None);
        int totalBlobs = 0;

        try
        {
            foreach (Tilemap map in tilemaps)
            {
                if (!map.name.EndsWith("_Ground")) continue;

                List<Vector2Int> rocks = FindRockCells(map, touchedTextures);
                if (rocks.Count == 0)
                {
                    Debug.Log($"[Rock] {map.name}: không thấy ô đá nào.");
                    continue;
                }

                List<List<Vector2Int>> blobs = GroupBlobs(rocks, MinBlobCells);
                GameObject root = new GameObject($"RockBlocker_{map.name}");
                root.transform.SetParent(map.transform.parent != null ? map.transform.parent : map.transform, false);
                root.transform.localPosition = Vector3.zero;
                root.layer = map.gameObject.layer;

                foreach (List<Vector2Int> blob in blobs)
                    AddBoxForBlob(map, blob, root.transform);

                totalBlobs += blobs.Count;
                Debug.Log($"[Rock] {map.name}: {rocks.Count} ô đá -> {blobs.Count} chòm.");
            }
        }
        finally
        {
            // Trả Read/Write về false cho các texture đã bật.
            foreach (Texture2D tex in touchedTextures)
            {
                string path = AssetDatabase.GetAssetPath(tex);
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null || !importer.isReadable) continue;
                importer.isReadable = false;
                importer.SaveAndReimport();
            }
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Debug.Log($"[Rock] Xong. Tổng {totalBlobs} chòm đá có collider.");
    }

    private static int RemoveOldBlockers()
    {
        int removed = 0;
        foreach (GameObject go in Object.FindObjectsByType<GameObject>(FindObjectsSortMode.None))
        {
            if (!go.name.StartsWith("RockBlocker_")) continue;
            Object.DestroyImmediate(go);
            removed++;
        }
        return removed;
    }

    private static List<Vector2Int> FindRockCells(Tilemap map, HashSet<Texture2D> touched)
    {
        var result = new List<Vector2Int>();
        BoundsInt bounds = map.cellBounds;

        for (int y = bounds.yMin; y < bounds.yMax; y++)
        for (int x = bounds.xMin; x < bounds.xMax; x++)
        {
            var cell = new Vector3Int(x, y, 0);
            TileBase tile = map.GetTile(cell);
            if (tile == null) continue;

            // Bật Read/Write theo nhu cầu cho texture của sprite này.
            if (!EnsureReadable(tile, touched)) continue;

            if (LooksLikeRock(tile)) result.Add(new Vector2Int(x, y));
        }
        return result;
    }

    private static bool EnsureReadable(TileBase tile, HashSet<Texture2D> touched)
    {
        var t = tile as Tile;
        if (t == null || t.sprite == null) return false;

        Texture2D tex = t.sprite.texture;
        if (tex == null) return false;
        if (tex.isReadable) return true;
        if (touched.Contains(tex)) return false;   // đã thử và không bật được

        string path = AssetDatabase.GetAssetPath(tex);
        var importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null)
        {
            touched.Add(tex);
            return false;
        }

        importer.isReadable = true;
        importer.SaveAndReimport();
        touched.Add(tex);
        return tex.isReadable;
    }

    private static bool LooksLikeRock(TileBase tile)
    {
        var t = tile as Tile;
        if (t == null || t.sprite == null) return false;

        Sprite sprite = t.sprite;
        Texture2D tex = sprite.texture;
        if (tex == null || !tex.isReadable) return false;

        Rect rect = sprite.textureRect;
        int rx = Mathf.RoundToInt(rect.x), ry = Mathf.RoundToInt(rect.y);
        int rw = Mathf.RoundToInt(rect.width), rh = Mathf.RoundToInt(rect.height);

        float sumV = 0f, sumS = 0f;
        int samples = 0;

        for (int i = 0; i < 6; i++)
        for (int j = 0; j < 6; j++)
        {
            int px = rx + rw * (i + 1) / 7;
            int py = ry + rh * (j + 1) / 7;
            if (px >= tex.width || py >= tex.height) continue;

            Color c = tex.GetPixel(px, py);
            if (c.a < 0.5f) continue;

            Color.RGBToHSV(c, out _, out float s, out float v);
            sumS += s;
            sumV += v;
            samples++;
        }

        if (samples < 8) return false;

        float sat = sumS / samples;
        float val = sumV / samples;
        return sat <= MaxSaturation && val >= MinValue && val <= MaxValue;
    }

    private static List<List<Vector2Int>> GroupBlobs(List<Vector2Int> cells, int minCells)
    {
        var remaining = new HashSet<Vector2Int>(cells);
        var blobs = new List<List<Vector2Int>>();

        while (remaining.Count > 0)
        {
            Vector2Int start = default;
            foreach (Vector2Int c in remaining) { start = c; break; }

            var blob = new List<Vector2Int>();
            var queue = new Queue<Vector2Int>();
            queue.Enqueue(start);
            remaining.Remove(start);

            while (queue.Count > 0)
            {
                Vector2Int cur = queue.Dequeue();
                blob.Add(cur);

                for (int dy = -1; dy <= 1; dy++)
                for (int dx = -1; dx <= 1; dx++)
                {
                    if (dx == 0 && dy == 0) continue;
                    var next = new Vector2Int(cur.x + dx, cur.y + dy);
                    if (!remaining.Contains(next)) continue;
                    remaining.Remove(next);
                    queue.Enqueue(next);
                }
            }

            if (blob.Count >= minCells) blobs.Add(blob);
        }
        return blobs;
    }

    private static void AddBoxForBlob(Tilemap map, List<Vector2Int> blob, Transform parent)
    {
        int minX = int.MaxValue, maxX = int.MinValue;
        int minY = int.MaxValue, maxY = int.MinValue;

        foreach (Vector2Int c in blob)
        {
            minX = Mathf.Min(minX, c.x); maxX = Mathf.Max(maxX, c.x);
            minY = Mathf.Min(minY, c.y); maxY = Mathf.Max(maxY, c.y);
        }

        Vector3 bottomLeft = map.CellToWorld(new Vector3Int(minX, minY, 0));
        Vector3 topRight = map.CellToWorld(new Vector3Int(maxX + 1, maxY + 1, 0));

        var go = new GameObject($"RockBlob_{minX}_{minY}");
        go.transform.SetParent(parent, false);
        go.transform.position = (bottomLeft + topRight) * 0.5f;
        go.layer = map.gameObject.layer;

        var box = go.AddComponent<BoxCollider2D>();
        box.size = new Vector2(Mathf.Abs(topRight.x - bottomLeft.x), Mathf.Abs(topRight.y - bottomLeft.y));
        box.offset = Vector2.zero;
        box.isTrigger = false;
    }
}
