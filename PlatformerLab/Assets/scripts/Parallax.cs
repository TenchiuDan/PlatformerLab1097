using UnityEngine;

[DefaultExecutionOrder(100)]
public class Parallax : MonoBehaviour
{
    [SerializeField] private Transform cam;

    [Header("Parallax settings")]
    [Range(0f, 1f)]
    [SerializeField] private float factor = 0.5f;

    [Range(0f, 1f)]
    [SerializeField] private float verticalFactor = 0f;

    private Vector3 startPosition;
    private Vector3 camStartPosition;

    void Start()
    {
        startPosition = transform.position;
        camStartPosition = cam.position;
    }

    void LateUpdate()
    {
        float x = startPosition.x +
            (cam.position.x - camStartPosition.x) * factor;

        float y = startPosition.y +
            (cam.position.y - camStartPosition.y) * verticalFactor;

        transform.position = new Vector3(
            x,
            y,
            startPosition.z
        );
    }
}