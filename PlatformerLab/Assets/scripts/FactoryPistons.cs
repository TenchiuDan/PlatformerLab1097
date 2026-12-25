using UnityEngine;
using UnityEngine.Tilemaps;

[RequireComponent(typeof(Tilemap), typeof(TilemapRenderer))]
public class FactoryPistons : MonoBehaviour
{
    [System.Serializable]
    public class Timing
    {
        [Min(0)] public float startDelay;
        [Min(0.1f)] public float travel = 3.8f;
        [Min(0.1f)] public float moveSeconds = 2f;
        [Min(0)] public float topPause = 0.6f;
        [Min(0)] public float bottomPause = 1.2f;
    }

    public Timing piston1 = new Timing();
    public Timing piston2 = new Timing { startDelay = 2.4f, moveSeconds = 2.2f };
    public Timing piston3 = new Timing { startDelay = 1f, moveSeconds = 2.4f };
    public Timing piston4 = new Timing { startDelay = 3.5f, moveSeconds = 2.1f };

    // World2 preview cell rectangles, including the bottom-left cell.
    private readonly RectInt[] areas = {
        new RectInt(243, -8, 3, 2), new RectInt(249, -8, 3, 2),
        new RectInt(255, -8, 4, 2), new RectInt(261, -8, 4, 2)
    };

    private readonly Rigidbody2D[] bodies = new Rigidbody2D[4];
    private readonly BoxCollider2D[] boxes = new BoxCollider2D[4];
    private readonly Collider2D[] contacts = new Collider2D[16];
    private readonly Vector2[] starts = new Vector2[4];
    private Timing[] timings;
    private float elapsed;
    private int ground;


    void Start()
    {
        Tilemap source = GetComponent<Tilemap>();
        TilemapRenderer art = GetComponent<TilemapRenderer>();
        ground = LayerMask.NameToLayer("Ground");
        if (ground < 0 || GetComponent<Collider2D>() != null)
        {
            Debug.LogError("Use the Ground layer in the project and remove colliders from the preview.", this);
            enabled = false;
            return;
        }

        for (int i = 0; i < areas.Length; i++)
        {
            foreach (Vector2Int cell in areas[i].allPositionsWithin)
            {
                if (source.HasTile(new Vector3Int(cell.x, cell.y, 0))) continue;
                Debug.LogError("Missing piston preview tile at " + cell, this);
                enabled = false;
                return;
            }
        }

        timings = new Timing[] { piston1, piston2, piston3, piston4 };
        for (int i = 0; i < areas.Length; i++)
        {
            RectInt area = areas[i];
            GameObject part = new GameObject("Piston " + (i + 1));
            part.layer = ground;
            part.transform.SetParent(transform.parent, false);
            part.transform.position = source.CellToWorld(new Vector3Int(area.x, area.y, 0));

            Tilemap tiles = part.AddComponent<Tilemap>();
            TilemapRenderer renderer2D = part.AddComponent<TilemapRenderer>();
            renderer2D.sharedMaterial = art.sharedMaterial;
            renderer2D.sortingLayerID = art.sortingLayerID;
            renderer2D.sortingOrder = art.sortingOrder;
            tiles.tileAnchor = source.tileAnchor;
            foreach (Vector2Int cell in area.allPositionsWithin)
            {
                Vector3Int from = new Vector3Int(cell.x, cell.y, 0);
                Vector3Int to = new Vector3Int(cell.x - area.x, cell.y - area.y, 0);
                tiles.SetTile(to, source.GetTile(from));
                tiles.SetTileFlags(to, TileFlags.None);
                tiles.SetTransformMatrix(to, source.GetTransformMatrix(from));
                tiles.SetColor(to, source.GetColor(from));
            }

            Rigidbody2D body = part.AddComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Kinematic;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            BoxCollider2D box = part.AddComponent<BoxCollider2D>();
            box.size = new Vector2(area.width - 0.04f, area.height);
            box.offset = new Vector2(area.width * 0.5f, area.height * 0.5f);
            bodies[i] = body;
            boxes[i] = box;
            starts[i] = body.position;
        }
        art.enabled = false;
    }

    // One full cycle is bottom pause, rise, top pause, descent.
    private float Height(Timing t)
    {
        float move = Mathf.Max(0.1f, t.moveSeconds);
        float time = Mathf.Max(0f, elapsed - t.startDelay);
        float phase = Mathf.Repeat(time, t.bottomPause + 2f * move + t.topPause);
        phase -= t.bottomPause;
        if (phase <= 0f) return 0f;
        if (phase < move) return t.travel * phase / move;
        phase -= move + t.topPause;
        if (phase <= 0f) return t.travel;
        return t.travel * (1f - phase / move);
    }

    void FixedUpdate()
    {
        elapsed += Time.fixedDeltaTime;
        for (int i = 0; i < bodies.Length; i++)
        {
            Vector2 next = starts[i] + Vector2.up * Height(timings[i]);
            float rise = next.y - bodies[i].position.y;
            if (rise > 0f && WouldCrush(boxes[i], rise))
            {
                GameManager.Instance.PlayerDied();
                return;
            }
            bodies[i].MovePosition(next);
        }
    }

    // Walker has an upright box collider. Only check a rider touching the top.
    // Probe the space required by their head during the next physics step.
    private bool WouldCrush(BoxCollider2D platform, float rise)
    {
        int count = platform.GetContacts(contacts);
        float top = platform.bounds.max.y;
        for (int i = 0; i < count; i++)
        {
            Collider2D rider = contacts[i];
            if (!rider.CompareTag("Player")) continue;
            Bounds b = rider.bounds;
            if (Mathf.Abs(b.min.y - top) > 0.06f) continue;
            float overlap = Mathf.Min(b.max.x, platform.bounds.max.x)
                          - Mathf.Max(b.min.x, platform.bounds.min.x);
            if (overlap <= 0.01f) continue;

            float head = top + b.size.y;
            Vector2 centre = new Vector2(b.center.x, head + rise * 0.5f);
            Vector2 size = new Vector2(b.size.x - 0.04f, rise + 0.04f);
            Collider2D ceiling = Physics2D.OverlapBox(centre, size, 0f, 1 << ground);
            if (ceiling != null && !ceiling.isTrigger && ceiling != platform)
                return true;
        }
        return false;
    }
}
