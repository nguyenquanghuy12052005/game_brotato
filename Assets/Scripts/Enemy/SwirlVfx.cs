using UnityEngine;

/// <summary>
/// Cụm tuyết "đang bay": nhiều lớp sprite tuyết chồng nhau, mỗi lớp rung và
/// xoay nhẹ theo nhịp riêng — trông như tuyết tơi đang cuộn, thay vì một ảnh
/// tĩnh trượt trên màn hình.
///
/// Dùng cho viên tuyết Yeti ném ra và vòng cảnh báo đông cứng.
/// </summary>
public class SwirlVfx : MonoBehaviour
{
    [SerializeField, Min(1)] private int layers = 3;
    [SerializeField, Min(0f)] private float shake = 0.05f;
    [SerializeField, Min(1f)] private float spinSpeed = 90f;
    [SerializeField, Min(1f)] private float flickerSpeed = 14f;

    private SpriteRenderer[] views;
    private Vector3[] baseScales;
    private float[] phases;
    private float baseAlpha;

    /// <summary>Đặt cấu hình ban đầu. scale = kích thước mong muốn.</summary>
    public void Setup(Sprite sprite, float scale, float alpha = 1f, int sortingOrder = 120)
    {
        if (sprite == null) return;

        baseAlpha = alpha;
        views = new SpriteRenderer[layers];
        baseScales = new Vector3[layers];
        phases = new float[layers];

        for (int i = 0; i < layers; i++)
        {
            var go = new GameObject("Layer" + i);
            go.transform.SetParent(transform, false);

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = sortingOrder + i;

            float t = layers == 1 ? 0f : i / (float)(layers - 1);
            sr.color = new Color(1f, 1f, 1f, alpha * (1f - t * 0.5f));

            float s = scale * (1f + t * 0.35f);
            baseScales[i] = new Vector3(s, s, 1f);
            go.transform.localScale = baseScales[i];

            phases[i] = Random.Range(0f, 6.28f);
            views[i] = sr;
        }
    }

    private void Update()
    {
        if (views == null) return;

        float t = Time.time;

        for (int i = 0; i < views.Length; i++)
        {
            if (views[i] == null) continue;

            float p = phases[i] + t * flickerSpeed;

            // Rung + xoay nhẹ từng lớp -> tuyết tơi, không đứng yên.
            float dx = Mathf.Sin(p) * shake;
            float dy = Mathf.Cos(p * 1.3f) * shake;
            views[i].transform.localPosition = new Vector3(dx, dy, 0f);
            views[i].transform.localRotation =
                Quaternion.Euler(0f, 0f, Mathf.Sin(p * 0.6f) * 12f + t * spinSpeed * 0.1f);

            // Co giãn nhẹ.
            float pulse = 1f + Mathf.Sin(p * 2f) * 0.1f;
            Vector3 bs = baseScales[i];
            views[i].transform.localScale = new Vector3(
                bs.x * pulse, bs.y * (2f - pulse), 1f);

            Color c = views[i].color;
            c.a = baseAlpha * (0.7f + 0.3f * Mathf.Abs(Mathf.Sin(p * 2.5f)));
            views[i].color = c;
        }
    }
}
