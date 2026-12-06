using System.Collections.Generic;
using UnityEngine;

// Đọc các sprite đã đặt trong scene; không sinh lại map hoặc sửa collider núi.
public class MapTerrainEffects : MonoBehaviour
{
    private sealed class Patch
    {
        public SpriteRenderer renderer;
        public Vector2[][] outlines;

        public bool Contains(Vector3 world)
        {
            if (renderer == null || !renderer.enabled || !renderer.gameObject.activeInHierarchy)
                return false;
            Bounds bounds = renderer.bounds;
            if (world.x < bounds.min.x || world.x > bounds.max.x ||
                world.y < bounds.min.y || world.y > bounds.max.y) return false;
            Vector3 local = renderer.transform.InverseTransformPoint(world);
            Vector2 point = new Vector2(renderer.flipX ? -local.x : local.x,
                                        renderer.flipY ? -local.y : local.y);
            if (outlines.Length == 0)
            {
                // Fallback khi sprite không có outline: ellipse, không dùng cả góc PNG.
                Bounds spriteBounds = renderer.sprite.bounds;
                Vector2 offset = point - (Vector2)spriteBounds.center;
                Vector2 radius = spriteBounds.extents;
                if (radius.x <= 0f || radius.y <= 0f) return false;
                return offset.x * offset.x / (radius.x * radius.x) +
                       offset.y * offset.y / (radius.y * radius.y) <= 1f;
            }
            // Even/odd hỗ trợ cả nhiều phần rời nhau và đường viền lỗ bên trong.
            bool inside = false;
            foreach (Vector2[] outline in outlines)
            {
                for (int i = 0, j = outline.Length - 1; i < outline.Length; j = i++)
                {
                    Vector2 a = outline[i];
                    Vector2 b = outline[j];
                    if ((a.y > point.y) != (b.y > point.y) &&
                        point.x < (b.x - a.x) * (point.y - a.y) / (b.y - a.y) + a.x)
                        inside = !inside;
                }
            }
            return inside;
        }
    }

    private readonly List<Patch> moon = new List<Patch>();
    private readonly List<Patch> lava = new List<Patch>();
    private readonly List<Patch> snow = new List<Patch>();
    private MapManager maps;
    private GameManager game;
    private PlayerController player;
    private PlayerHealth health;
    private bool wasInLava;
    private int previousMap = -1;

    private void Awake()
    {
        maps = GetComponent<MapManager>();
        if (maps == null) maps = FindFirstObjectByType<MapManager>();
        game = FindFirstObjectByType<GameManager>();
        player = FindFirstObjectByType<PlayerController>();
        if (player != null) health = player.GetComponent<PlayerHealth>();

        Dictionary<Sprite, Vector2[][]> shapes = new Dictionary<Sprite, Vector2[][]>();
        foreach (SpriteRenderer renderer in FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None))
        {
            if (renderer.sprite == null || renderer.transform.parent == null) continue;
            string root = renderer.transform.parent.name;
            string sprite = renderer.sprite.name;
            List<Patch> destination = null;
            if (root == "Tilemap_Moon_Decor" && sprite.StartsWith("oil_")) destination = moon;
            else if (root == "Tilemap_Inferno_Decor" &&
                     (sprite.StartsWith("lava_") || sprite.StartsWith("lava2_") ||
                      sprite.StartsWith("lava3_") || sprite.StartsWith("lava4_"))) destination = lava;
            else if (root == "Tilemap_Tundra_Decor" && sprite.StartsWith("snowpile3_")) destination = snow;
            if (destination == null) continue;

            Vector2[][] outlines;
            if (!shapes.TryGetValue(renderer.sprite, out outlines))
            {
                outlines = new Vector2[renderer.sprite.GetPhysicsShapeCount()][];
                for (int i = 0; i < outlines.Length; i++)
                {
                    List<Vector2> points = new List<Vector2>();
                    renderer.sprite.GetPhysicsShape(i, points);
                    outlines[i] = points.ToArray();
                }
                shapes.Add(renderer.sprite, outlines);
            }
            destination.Add(new Patch { renderer = renderer, outlines = outlines });
        }
    }

    private void FixedUpdate()
    {
        if (maps == null || player == null) return;
        if (maps.CurrentMap != previousMap)
        {
            previousMap = maps.CurrentMap;
            wasInLava = false;
            player.SetTerrainSlow(1f);
        }
        if (Time.timeScale <= 0f || (game != null && !game.IsPlaying) ||
            !player.enabled || (health != null && health.CurrentHealth <= 0))
        {
            player.SetTerrainSlow(1f);
            return;
        }

        Vector3 position = player.transform.position;
        player.SetTerrainSlow(maps.CurrentMap == 3 && Contains(snow, position) ? 0.5f : 1f);
        bool inLava = maps.CurrentMap == 2 && Contains(lava, position);
        // Hợp toàn bộ sprite của hồ: đi qua đường ghép ô không gây thêm hit.
        if (inLava && !wasInLava && health != null) health.TakeDamage(2);
        wasInLava = inLava;
    }

    private void OnDisable()
    {
        if (player != null) player.SetTerrainSlow(1f);
        wasInLava = false;
    }

    private static bool Contains(List<Patch> patches, Vector3 position)
    {
        foreach (Patch patch in patches)
            if (patch.Contains(position)) return true;
        return false;
    }

    // Chỉ bổ sung vị trí; EnemySpawner vẫn sở hữu quota/cap và lọc lính thường.
    public bool TryGetMoonSpawn(Vector3 playerPosition, float minDistance, out Vector3 position)
    {
        position = Vector3.zero;
        if (maps == null || maps.CurrentMap != 1 || moon.Count == 0) return false;
        int start = Random.Range(0, moon.Count);
        for (int i = 0; i < moon.Count; i++)
        {
            Patch patch = moon[(start + i) % moon.Count];
            if (patch.renderer == null) continue;
            Vector3 candidate = patch.renderer.bounds.center;
            candidate.z = playerPosition.z;
            if (!patch.Contains(candidate) || Vector2.Distance(candidate, playerPosition) < minDistance)
                continue;
            // Tôn trọng núi đã chỉnh tay; không thêm collider vào vũng.
            bool blocked = false;
            foreach (Collider2D collider in Physics2D.OverlapCircleAll(candidate, 0.5f))
            {
                if (collider.enabled && !collider.isTrigger) { blocked = true; break; }
            }
            if (blocked) continue;
            position = candidate;
            return true;
        }
        return false; // Parent giữ đường sinh viền cũ để không kẹt quota.
    }
}
