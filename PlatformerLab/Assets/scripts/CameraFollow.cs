using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    [SerializeField] private Transform target;
    [SerializeField] private float smoothTime = 0.15f;

    [Header("Horizontal bounds")]
    [SerializeField] private float levelLeft = 0f;
    [SerializeField] private float levelRight = 120f;

    [Header("Vertical follow")]
    [SerializeField] private bool followY = false;
    [SerializeField] private float minCameraY = -6.5f;
    [SerializeField] private float maxCameraY = 6f;
    [SerializeField] private float verticalSmoothTime = 0.12f;

    private Camera cam;
    private float velocityX, velocityY;
    private float goalY;

    void Awake()
    {
        cam = GetComponent<Camera>();
    }

    void Start()
    {
        goalY = transform.position.y;

        transform.position = new Vector3(
            GoalX(),
            goalY,
            transform.position.z
        );
    }

    void LateUpdate()
    {
        if (Time.deltaTime <= 0f) return;

        float x = Mathf.SmoothDamp(
            transform.position.x,
            GoalX(),
            ref velocityX,
            smoothTime
        );

        float y = transform.position.y;

        if (followY)
        {
            float playerY = target.position.y;

            // Vertical dead zone
            goalY = Mathf.Clamp(
                goalY,
                playerY - 2f,
                playerY + 2.3f
            );

            // Vertical level boundaries
            goalY = Mathf.Clamp(
                goalY,
                minCameraY,
                maxCameraY
            );

            // Smooth vertical movement
            y = Mathf.SmoothDamp(
                y,
                goalY,
                ref velocityY,
                verticalSmoothTime
            );

            // Keep the player visible during fast falls
            y = Mathf.Clamp(
                y,
                playerY - 3.8f,
                playerY + 3.8f
            );

            y = Mathf.Clamp(y, minCameraY, maxCameraY);
        }

        transform.position = new Vector3(
            x,
            y,
            transform.position.z
        );
    }

    public void SnapToPlayer()
    {
        velocityX = velocityY = 0f;
        if (followY) goalY = Mathf.Clamp(target.position.y, minCameraY, maxCameraY);
        transform.position = new Vector3(GoalX(), goalY, transform.position.z);
    }

    float GoalX()
    {
        float halfWidth = cam.orthographicSize * cam.aspect;

        return Mathf.Clamp(
            target.position.x,
            levelLeft + halfWidth,
            levelRight - halfWidth
        );
    }
}
