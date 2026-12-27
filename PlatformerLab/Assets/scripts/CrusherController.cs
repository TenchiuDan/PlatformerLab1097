using UnityEngine;

// Place the crusher at its highest position. Distances are in world units.
[RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D), typeof(Animator))]
[RequireComponent(typeof(Hazard))]
public class CrusherController : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField, Min(0.1f)] private float travelDistance = 5f;
    [SerializeField, Min(0.1f)] private float fallSpeed = 18f;
    [SerializeField, Min(0.1f)] private float riseSpeed = 2.5f;

    [Header("Timing in seconds")]
    [SerializeField, Min(0f)] private float topPause = 1.8f;
    [SerializeField, Min(0f)] private float bottomPause = 0.6f;
    [SerializeField, Min(0f)] private float startDelay = 0f;

    [Header("Optional sound")]
    [SerializeField] private AudioClip impactClip = null;

    private enum Phase { Waiting, Falling, Landed, Rising }
    private Phase phase;
    private Rigidbody2D body;
    private Animator animator;
    private Vector2 top;
    private float timer;
    private static readonly int Angry = Animator.StringToHash("isAngry");

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        body.bodyType = RigidbodyType2D.Kinematic;
        GetComponent<BoxCollider2D>().isTrigger = true;
        animator = GetComponent<Animator>();
        top = body.position;
    }

    private void Start()
    {
        phase = Phase.Waiting;
        timer = topPause + startDelay;
        animator.SetBool(Angry, false);
    }

    private void FixedUpdate()
    {
        switch (phase)
        {
            case Phase.Waiting:
                timer -= Time.fixedDeltaTime;
                if (timer <= 0f)
                {
                    animator.SetBool(Angry, true);
                    phase = Phase.Falling;
                }
                break;

            case Phase.Falling:
                Vector2 bottom = top + Vector2.down * travelDistance;
                if (MoveTo(bottom, fallSpeed))
                {
                    phase = Phase.Landed;
                    timer = bottomPause;
                    PlayImpact();
                }
                break;

            case Phase.Landed:
                timer -= Time.fixedDeltaTime;
                if (timer <= 0f)
                {
                    animator.SetBool(Angry, false);
                    phase = Phase.Rising;
                }
                break;

            case Phase.Rising:
                if (MoveTo(top, riseSpeed))
                {
                    phase = Phase.Waiting;
                    timer = topPause;
                }
                break;
        }
    }

    private bool MoveTo(Vector2 destination, float speed)
    {
        if (body.position == destination) return true;
        Vector2 next = Vector2.MoveTowards(body.position, destination,
                                           speed * Time.fixedDeltaTime);
        body.MovePosition(next);
        return false;
    }

    private void PlayImpact()
    {
        if (!impactClip || !AudioManager.Instance) return;
        Camera cam = Camera.main;
        if (!cam) return;
        Vector3 p = cam.WorldToViewportPoint(transform.position);
        if (p.z > 0 && p.x >= 0 && p.x <= 1 && p.y >= 0 && p.y <= 1)
            AudioManager.Instance.PlaySfx(impactClip);
    }

    // Select the enemy in Scene view to preview its landing box.
    private void OnDrawGizmosSelected()
    {
        var box = GetComponent<BoxCollider2D>();
        if (!box) return;
        Vector3 start = Application.isPlaying && body ? (Vector3)top : transform.position;
        Vector3 end = start + Vector3.down * travelDistance;
        Gizmos.color = Color.yellow;
        Gizmos.DrawLine(start, end);
        Gizmos.DrawWireCube(end + transform.TransformVector(box.offset),
                            Vector3.Scale(box.size, transform.lossyScale));
    }
}
