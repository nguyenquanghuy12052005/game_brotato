using UnityEngine;

// Điều khiển camera 2D bám theo đối tượng mục tiêu (thường là Player) trong khi giữ nguyên trục Z gốc.
// Gắn lên GameObject Main Camera.
[RequireComponent(typeof(Camera))]
public class CameraFollow : MonoBehaviour
{
    [Header("Mục tiêu theo dõi")]
    [Tooltip("Transform của đối tượng (thường là Player) mà camera sẽ bám theo.")]
    [SerializeField] private Transform target;
    private float cameraZ;

    private void Awake()
    {
        // NOTE: Lưu lại tọa độ Z ban đầu của camera 2D để tránh đặt về Z = 0 làm camera không nhìn thấy các lớp sprite.
        cameraZ = transform.position.z;
    }

    private void Start()
    {
        FollowTarget();
    }

    // NOTE: Cập nhật trong LateUpdate để chạy sau logic di chuyển ở Update/FixedUpdate, giúp camera không bị trễ 1 frame.
    private void LateUpdate()
    {
        FollowTarget();
    }

    // Di chuyển camera tới tọa độ X, Y của target và giữ nguyên Z ban đầu.
    private void FollowTarget()
    {
        if (target != null)
        {
            transform.position = new Vector3(target.position.x, target.position.y, cameraZ);
        }
    }
}
