
using UnityEngine;
using UnityEngine.InputSystem;

// Place on an empty scene object covering the ladder, not on Walker or Decor.
// Run after WalkerController so only climbing overrides normal movement.
[DefaultExecutionOrder(100)]
[RequireComponent(typeof(BoxCollider2D))]
public class HangingLadder : MonoBehaviour
{
    [SerializeField, Min(0.1f)] private float climbSpeed = 4f;
    [SerializeField, Min(0.1f)] private float centreSpeed = 8f;
    [SerializeField, Min(0.1f)] private float jumpSpeed = 16.6f;
    [SerializeField, Min(0.1f)] private float sideSpeed = 6f;
    [SerializeField] private AudioClip jumpClip = null;

    private BoxCollider2D zone;
    private BoxCollider2D walker;
    private Rigidbody2D body;
    private InputAction move, jump;
    private bool climbing, jumpQueued, waitForRelease;
    private float oldGravity;

    void Reset()
    {
        BoxCollider2D box = GetComponent<BoxCollider2D>();
        box.isTrigger = true;
        box.size = new Vector2(1f, 8f);
    }

    void Awake()
    {
        zone = GetComponent<BoxCollider2D>();
        zone.isTrigger = true;
        move = InputSystem.actions.FindAction("Move");
        jump = InputSystem.actions.FindAction("Jump");
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (walker != null || !other.CompareTag("Player")) return;
        if (!(other is BoxCollider2D box) || other.attachedRigidbody == null) return;
        walker = box;
        body = other.attachedRigidbody;
    }

    void Update()
    {
        if (climbing && Time.timeScale > 0f && jump.WasPressedThisFrame())
            jumpQueued = true;
    }

    void FixedUpdate()
    {
        if (body == null || walker == null) return;
        Vector2 input = move.ReadValue<Vector2>();
        bool pressingVertical = Mathf.Abs(input.y) > 0.25f;

        // Holding Up after a jump should not pull Walker back onto the ladder.
        if (waitForRelease)
        {
            if (!pressingVertical) waitForRelease = false;
            return;
        }

        Bounds b = walker.bounds;
        Bounds ladder = zone.bounds;
        if (!climbing)
        {
            if (!pressingVertical) return;
            if (input.y < 0f && b.center.y <= ladder.min.y) return;
            oldGravity = body.gravityScale;
            body.gravityScale = 0f;
            climbing = true;
        }

        if (jumpQueued)
        {
            Release();
            waitForRelease = true;
            float direction = Mathf.Abs(input.x) > .2f ? Mathf.Sign(input.x) : 0f;
            body.linearVelocity = new Vector2(direction * sideSpeed, jumpSpeed);
            if (jumpClip && AudioManager.Instance != null)
                AudioManager.Instance.PlaySfx(jumpClip);
            return;
        }
        if (input.y < -.25f && b.center.y <= ladder.min.y + .02f)
        {
            Release();
            waitForRelease = true;
            body.linearVelocity = Vector2.down * climbSpeed;
            return;
        }

        float dt = Time.fixedDeltaTime;
        float x = Mathf.MoveTowards(b.center.x, ladder.center.x, centreSpeed * dt);
        // Keep the head below the ceiling above the last rung.
        float top = ladder.max.y - b.extents.y - .05f;
        float vertical = pressingVertical ? Mathf.Sign(input.y) * climbSpeed : 0f;
        float y = Mathf.Min(top, b.center.y + vertical * dt);
        body.linearVelocity = new Vector2(x - b.center.x, y - b.center.y) / dt;
    }

    void Release()
    {
        if (climbing && body != null) body.gravityScale = oldGravity;
        climbing = false;
        jumpQueued = false;
    }

    void OnTriggerExit2D(Collider2D other)
    {
        if (other == walker) ClearWalker();
    }

    void OnDisable() => ClearWalker();

    void ClearWalker()
    {
        Release();
        walker = null;
        body = null;
        waitForRelease = false;
    }


}
