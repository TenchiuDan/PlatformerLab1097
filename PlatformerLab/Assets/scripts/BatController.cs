using UnityEngine;

// The Animator loops Bat_Flying. This script controls movement and contact.
[RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D))]
public class BatController : MonoBehaviour
{
    [Header("Horizontal patrol")]
    [SerializeField, Min(0f)] private float halfRange = 1.6f;
    [SerializeField, Min(0.01f)] private float speed = 1.6f;
    [SerializeField] private bool startLeft;

    [Header("Vertical bob")]
    [SerializeField, Min(0f)] private float bobHeight = 0.3f;
    [SerializeField, Min(0.1f)] private float bobPeriod = 2f;

    [Header("Stomp")]
    [SerializeField, Min(0f)] private float stompBounce = 10f;
    [SerializeField, Min(0)] private int points = 100;
    [SerializeField] private AudioClip stompClip = null;

    [Header("Wing sound")]
    [SerializeField] private AudioClip flapClip = null;
    [SerializeField, Range(0f, 1f)] private float flapVolume = 0.3f;
    [SerializeField, Min(1.1f)] private float hearingRange = 12f;
    private AudioSource wings;
    private Transform listener;
    private bool wingsPaused;


    private Rigidbody2D body;
    private BoxCollider2D hitbox;
    private Vector2 centre;
    private float elapsed;
    private float previousTop;
    private bool defeated;


    void OnEnable()
    {
        if (!flapClip || defeated) return;
        // A separate source keeps the looping wings independent of the stomp.
        if (!wings) wings = gameObject.AddComponent<AudioSource>();
        wings.playOnAwake = false;
        wings.spatialBlend = 0f;
        wings.loop = true;
        wings.clip = flapClip;
        wings.volume = 0f;
        wingsPaused = false;
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        listener = player ? player.transform : null;
        wings.Play();
    }

    void Update()
    {
        if (!wings || defeated) return;
        bool paused = Time.timeScale == 0f;
        if (paused != wingsPaused)
        {
            if (paused) wings.Pause();
            else wings.UnPause();
            wingsPaused = paused;
        }
        if (paused) return;

        // Measure in 2D so camera depth does not affect volume.
        Transform ear = listener ? listener : (Camera.main ? Camera.main.transform : null);
        float distance = ear ? Vector2.Distance(transform.position, ear.position) : 0f;
        float gain = 1f - Mathf.InverseLerp(1f, hearingRange, distance);
        wings.volume = flapVolume * gain;
    }

    void OnDisable()
    {
        if (wings) wings.Stop();
    }

    void Reset()
    {
        GetComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Kinematic;
        BoxCollider2D box = GetComponent<BoxCollider2D>();
        box.isTrigger = true;
        box.size = new Vector2(0.8f, 0.65f);
        box.offset = Vector2.zero;
    }

    void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        body.bodyType = RigidbodyType2D.Kinematic;
        hitbox = GetComponent<BoxCollider2D>();
        hitbox.isTrigger = true;
        centre = body.position;
        previousTop = hitbox.bounds.max.y;
    }

    void FixedUpdate()
    {
        previousTop = hitbox.bounds.max.y;
        elapsed += Time.fixedDeltaTime;

        // Start in the middle and reverse direction at each endpoint.
        float x = 0f;
        if (halfRange > 0f)
        {
            x = Mathf.PingPong(halfRange + elapsed * speed, 2f * halfRange) - halfRange;
            if (startLeft) x = -x;
        }

        // One full sine wave per bobPeriod seconds.
        float y = bobHeight * Mathf.Sin(2f * Mathf.PI * elapsed / bobPeriod);
        body.MovePosition(centre + new Vector2(x, y));
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (defeated || !other.CompareTag("Player")) return;
        Rigidbody2D player = other.attachedRigidbody;
        if (player == null) return;

        // Reconstruct the previous foot height so fast falls still count.
        Vector2 v = player.linearVelocity;
        float feet = other.bounds.min.y;
        float previousFeet = feet - v.y * Time.fixedDeltaTime;
        bool descending = v.y < -0.01f;
        bool crossedTop = previousFeet >= previousTop - 0.04f
                       && feet <= hitbox.bounds.max.y + 0.02f
                       && other.bounds.center.y > hitbox.bounds.center.y;

        if (!descending || !crossedTop)
        {
            GameManager.Instance.PlayerDied();
            return;
        }

        defeated = true;
        hitbox.enabled = false;
        player.linearVelocity = new Vector2(v.x, stompBounce);
        GameManager.Instance.AddScore(points);
        if (stompClip && AudioManager.Instance)
            AudioManager.Instance.PlaySfx(stompClip);
        Destroy(gameObject);
    }

    void OnDrawGizmosSelected()
    {
        Vector3 origin = Application.isPlaying && body
            ? new Vector3(centre.x, centre.y, transform.position.z)
            : transform.position;
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireCube(origin, new Vector3(2f * halfRange, 2f * bobHeight, 0f));
    }
}
