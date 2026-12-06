using UnityEngine;

[RequireComponent(typeof(Camera))]
public class CameraFollow : MonoBehaviour
{
    [SerializeField] private Transform target;
    [SerializeField, Min(1f)] private float viewSize = 6f;
    private float cameraZ;

    // Biên map hiện tại. Camera không được nhìn ra ngoài.
    private float centerX;
    private float halfWidth = float.MaxValue;
    private float halfHeight = float.MaxValue;

    private Camera cam;

    private void Awake()
    {
        cameraZ = transform.position.z;
        cam = GetComponent<Camera>();
        cam.orthographicSize = viewSize;
    }

    private void Start()
    {
        FollowTarget();
    }

    private void LateUpdate()
    {
        FollowTarget();
    }

    // MapManager gọi khi đổi map. halfWidth/halfHeight là nửa kích thước vùng chơi.
    public void SetMapBounds(float mapCenterX, float mapHalfWidth, float mapHalfHeight)
    {
        centerX = mapCenterX;
        halfWidth = mapHalfWidth;
        halfHeight = mapHalfHeight;
    }

    private void FollowTarget()
    {
        if (target == null || cam == null)
        {
            return;
        }

        float x = target.position.x;
        float y = target.position.y;

        // Kẹp tâm camera để khung hình không lòi ra ngoài map.
        float camHalfHeight = cam.orthographicSize;
        float camHalfWidth = camHalfHeight * cam.aspect;

        float minX = centerX - halfWidth + camHalfWidth;
        float maxX = centerX + halfWidth - camHalfWidth;
        x = minX > maxX ? centerX : Mathf.Clamp(x, minX, maxX);

        float minY = -halfHeight + camHalfHeight;
        float maxY = halfHeight - camHalfHeight;
        y = minY > maxY ? 0f : Mathf.Clamp(y, minY, maxY);

        transform.position = new Vector3(x, y, cameraZ);
    }
}
