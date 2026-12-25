using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

// Attach once to ToxicWaste. Effects have no physics components.
[RequireComponent(typeof(Tilemap), typeof(TilemapRenderer))]
public class ToxicWaterFX : MonoBehaviour
{
    [Header("Pipe tilemaps and Industrial sprites")]
    public Tilemap decor;
    public Tilemap foreground;
    [Range(0f,1f)] public float foregroundOpacity = .8f;

    void FindMaps()
    {
        if (!transform.parent) return;
        if (!decor) decor = transform.parent.Find("Decor")?.GetComponent<Tilemap>();
        if (!foreground) foreground = transform.parent.Find("Foreground")?.GetComponent<Tilemap>();
    }
    public Sprite waveA, waveB, foamA, foamB, outlet;
    [Header("Continuous flow")]
    public Sprite flowA, flowB;
    [Min(.05f)] public float flowFrameTime = .14f;

    [Header("Timing in seconds")]
    [Min(0.06f)] public float frameTime = 0.28f;
    [Min(0.2f)] public float bubbleInterval = 2.8f;
    [Min(0.5f)] public float dripInterval = 2.2f;
    [Min(1)] public int maxDropTiles = 10;

    // Unity calls Reset when this component is first added in the Editor.
    void Reset()
    {
        FindMaps();
#if UNITY_EDITOR
        Sprite Load(string id) => UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>(
            "Assets/World2Assets/Tiles/tile_" + id + ".png");
        waveA = Load("0013");
        waveB = Load("0029");
        foamA = Load("0094");
        foamB = Load("0095");
        outlet = Load("0107");
        flowA = Load("0078");
        flowB = Load("0079");
#endif
    }

    class Surface
    {
        public Vector3Int cell;
        public Color colour;
        public TileFlags flags;
        public SpriteRenderer art, bubble, drop, left, right;
        public float x, y, bubbleX, bubbleStart, splashStart = -10f;
        public SpriteRenderer mouth;
        public Tilemap pipeMap;
        public Vector3Int pipeCell;
        public Color pipeColor;
        public TileFlags pipeFlags;
        public bool front;
        public List<SpriteRenderer> stream;
        public float nozzleY, dropStart, flight;
    }

    readonly List<Surface> surfaces = new List<Surface>();
    readonly System.Random random = new System.Random(73);
    Tilemap water;
    TilemapRenderer layer;
    GameObject effects;
    Sprite ring, bead, stripA, stripB;

    // The bottom of the Kenney outlet contains an 8-pixel-wide stream.
    // Reuse a 6-pixel section three times per empty cell at native scale.
    Sprite Strip(Sprite frame)
    {
        Rect r = frame.rect;
        return Sprite.Create(frame.texture, new Rect(r.x + 5, r.y, 8, 6),
            new Vector2(.5f, .5f), 18f, 0, SpriteMeshType.FullRect);
    }

    Sprite cap, rimL, rimR, coreA, coreB;

    // Crop the supplied 18x18 frames to separate the fluid from the pipe rim.
    Sprite Crop(Sprite frame, int x, int y, int w, int h)
    {
        Rect r = frame.rect;
        return Sprite.Create(frame.texture, new Rect(r.x+x, r.y+y, w, h),
            new Vector2(.5f,.5f), 18f, 0, SpriteMeshType.FullRect);
    }

    SpriteRenderer PipeVisual(Surface s, string label, Sprite sprite, bool liquid = true)
    {
        var sr = Visual(label, sprite, 0);
        var source = s.pipeMap.GetComponent<TilemapRenderer>();
        sr.sortingLayerID = source.sortingLayerID;
        sr.sortingOrder = source.sortingOrder + 1;
        sr.sharedMaterial = source.sharedMaterial;
        if (liquid && s.front) sr.color = new Color(1,1,1,foregroundOpacity);
        return sr;
    }

    void Metal(Surface s, Sprite piece, Vector3 position)
    {
        var sr = PipeVisual(s, "Pipe rim", piece, false);
        sr.transform.position = position;
        sr.enabled = true;
    }

    void AddFlow(Surface s, Vector3 mouth, int gap)
    {
        // Hide the static outlet during play to avoid a second opaque stream behind it.
        s.pipeColor = s.pipeMap.GetColor(s.pipeCell);
        s.pipeFlags = s.pipeMap.GetTileFlags(s.pipeCell);
        s.pipeMap.SetTileFlags(s.pipeCell, s.pipeFlags & ~TileFlags.LockColor);
        s.pipeMap.SetColor(s.pipeCell, Color.clear);
        if (s.front)
        {
            if (!cap)
            {
                cap = Crop(flowA,0,10,18,8);
                rimL = Crop(flowA,0,0,5,10);
                rimR = Crop(flowA,13,0,5,10);
                coreA = Crop(flowA,5,0,8,10);
                coreB = Crop(flowB,5,0,8,10);
            }
            Metal(s, cap, mouth + Vector3.up * (5f/18));
            Metal(s, rimL, mouth + new Vector3(-6.5f,-4f,0)/18f);
            Metal(s, rimR, mouth + new Vector3(6.5f,-4f,0)/18f);
            s.mouth = PipeVisual(s,"Outlet liquid",coreA);
            s.mouth.transform.position = mouth + Vector3.down * (4f/18);
        }
        else
        {
            s.mouth = PipeVisual(s,"Flowing outlet",flowA);
            s.mouth.transform.position = mouth;
        }
        s.mouth.enabled = true;
        s.stream = new List<SpriteRenderer>();
        if (gap == 0) return;
        if (!stripA) { stripA = Strip(flowA); stripB = Strip(flowB); }
        for (int j = 0; j < gap * 3; j++)
        {
            var part = PipeVisual(s,"Falling waste",stripA);
            part.transform.position = mouth + Vector3.down * (.5f + (j + .5f) / 3f);
            part.enabled = true;
            s.stream.Add(part);
        }
    }
    float clock;
    float Range(float a, float b) => Mathf.Lerp(a, b, (float)random.NextDouble());

    // Tiny, point-filtered pixel sprites created once per scene.
    Sprite Pixels(string[] rows)
    {
        int w = rows[0].Length, h = rows.Length;
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Point;
        tex.wrapMode = TextureWrapMode.Clamp;
        for (int j = 0; j < h; j++)
            for (int i = 0; i < w; i++)
            {
                char c = rows[j][i];
                tex.SetPixel(i, h - 1 - j, c == '.' ? Color.clear :
                    c == '+' ? new Color32(205, 255, 190, 255) :
                    new Color32(59, 238, 140, 255));
            }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(.5f, .5f),
                             18f, 0, SpriteMeshType.FullRect);
    }

    SpriteRenderer Visual(string label, Sprite sprite, int order)
    {
        var go = new GameObject(label);
        go.layer = gameObject.layer;
        go.transform.SetParent(effects.transform, false);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sharedMaterial = layer.sharedMaterial;
        sr.sortingLayerID = layer.sortingLayerID;
        sr.sortingOrder = layer.sortingOrder + order;
        sr.sprite = sprite;
        sr.enabled = false;
        return sr;
    }

    void OnEnable()
    {
        FindMaps();
        water = GetComponent<Tilemap>();
        layer = GetComponent<TilemapRenderer>();
        if (!waveA || !waveB || !foamA || !foamB)
        {
            Debug.LogWarning("Assign the four Industrial water sprites or reset ToxicWaterFX.", this);
            return;
        }
        if ((!decor && !foreground) || !outlet || !flowA || !flowB)
            Debug.LogWarning("Check the pipe tilemaps and the three outlet sprites in ToxicWaterFX.", this);

        effects = new GameObject("Water visuals");
        effects.transform.SetParent(transform, false);
        ring = Pixels(new[] { ".++.", "+..#", "#..#", ".##." });
        bead = Pixels(new[] { ".#.", ".#.", "+##", "###", ".#." });
        clock = 0;
        foreach (var cell in water.cellBounds.allPositionsWithin)
        {
            if (!water.HasTile(cell) || water.HasTile(cell + Vector3Int.up)) continue;
            Sprite original = water.GetSprite(cell);
            if (original != waveA && original != waveB && original != foamA && original != foamB)
                continue;

            Vector3 pos = water.GetCellCenterWorld(cell);
            var s = new Surface
            {
                cell = cell,
                x = pos.x,
                y = pos.y + .5f,
                flags = water.GetTileFlags(cell),
                colour = water.GetColor(cell)
            };
            surfaces.Add(s);
            s.art = Visual("Surface", original, 0);
            s.art.transform.position = pos;
            s.art.color = s.colour * water.color;
            s.art.enabled = true;
            // Hide only the artwork. Never remove tiles or change collider shapes.
            water.SetTileFlags(cell, s.flags & ~TileFlags.LockColor);
            water.SetColor(cell, Color.clear);
            s.bubble = Visual("Bubble", ring, 1);
            s.bubbleStart = Range(0, bubbleInterval);
            s.bubbleX = Range(-.28f, .28f);
            // Use the nearest outlet. At equal height, prefer the foreground.
            for (int i = 1; i <= maxDropTiles; i++)
            {
                Vector3 test = pos + Vector3.up * i;
                if (TryPipe(s, foreground, test, i) || TryPipe(s, decor, test, i)) break;
            }
        }
    }

    bool TryPipe(Surface s, Tilemap map, Vector3 test, int distance)
    {
        if (!map || !map.gameObject.activeInHierarchy) return false;
        Vector3Int p = map.WorldToCell(test);
        Sprite pipe = map.GetSprite(p);
        if (!pipe) return false;
        bool flowing = flowA && flowB && (pipe == flowA || pipe == flowB);
        if (!flowing && (pipe != outlet || distance < 2)) return false;
        s.pipeMap = map;
        s.pipeCell = p;
        s.front = map == foreground;
        Vector3 mouth = map.GetCellCenterWorld(p);
        if (flowing) AddFlow(s, mouth, distance - 1);
        else
        {
            float height = mouth.y - .5f - s.y;
            if (height < .4f) return false;
            s.nozzleY = s.y + height;
            s.flight = Mathf.Sqrt(height / 9f);
            s.dropStart = Range(.1f, 1f);
            s.drop = PipeVisual(s,"Drip",bead);
            s.left = Visual("Splash L", bead, 1);
            s.right = Visual("Splash R", bead, 1);
        }
        return true;
    }

    void Place(SpriteRenderer sr, float x, float y, float scale)
    {
        sr.enabled = true;
        sr.transform.position = new Vector3(Mathf.Round(x * 18) / 18f,
            Mathf.Round(y * 18) / 18f, transform.position.z);
        sr.transform.localScale = Vector3.one * scale;
    }

    void Update()
    {
        if (Time.deltaTime <= 0f) return;
        clock += Time.deltaTime;
        foreach (var s in surfaces)
        {
            float t = clock - s.bubbleStart;
            if (t >= .95f)
            {
                s.bubble.enabled = false;
                s.bubbleStart = clock + bubbleInterval * Range(.45f, 1.35f);
                s.bubbleX = Range(-.28f, .28f);
            }
            else if (t >= 0)
            {
                float x = s.x + s.bubbleX + .055f * Mathf.Sin(t * 8);
                Place(s.bubble, x, s.y - .7f + t, t > .82f ? 1.25f : .8f);
            }

            if (s.drop)
            {
                float age = clock - s.dropStart;
                float fall = Mathf.Max(0, age - .38f);
                if (age >= 0 && fall < s.flight)
                {
                    float scale = Mathf.Lerp(.25f, 1f, age / .38f);
                    Place(s.drop, s.x, s.nozzleY - .12f * scale - 9f * fall * fall, scale);
                }
                else if (fall >= s.flight)
                {
                    s.drop.enabled = false;
                    s.splashStart = clock;
                    s.dropStart = clock + dripInterval * Range(.65f, 1.25f);
                }
                float u = clock - s.splashStart;
                if (u < .32f)
                {
                    float y = s.y + 3.2f * u - 10f * u * u;
                    Place(s.left, s.x - 1.3f * u, y, .5f);
                    Place(s.right, s.x + 1.3f * u, y, .5f);
                }
                else s.left.enabled = s.right.enabled = false;
            }
            if (s.mouth)
            {
                // Both parts switch on the same tick, even when the pool waves are slower.
                bool first = (Mathf.FloorToInt(clock / Mathf.Max(.05f, flowFrameTime)) & 1) == 0;
                s.mouth.sprite = s.front ? (first ? coreA : coreB) : (first ? flowA : flowB);
                s.art.sprite = first ? foamA : foamB;
                for (int i = 0; i < s.stream.Count; i++)
                    s.stream[i].sprite = (first == (i % 2 == 0)) ? stripA : stripB;
                continue;
            }
            bool crest = (Mathf.FloorToInt(clock / Mathf.Max(.06f, frameTime)
                          + s.cell.x * .23f) & 1) == 0;
            bool splash = clock - s.splashStart < .45f;
            s.art.sprite = splash ? (crest ? foamA : foamB) : (crest ? waveA : waveB);
        }
    }

    void OnDisable()
    {
        foreach (var s in surfaces)
        {
            if (s.mouth && s.pipeMap && s.pipeMap.HasTile(s.pipeCell))
            {
                s.pipeMap.SetColor(s.pipeCell, s.pipeColor);
                s.pipeMap.SetTileFlags(s.pipeCell, s.pipeFlags);
            }
            if (!water || !water.HasTile(s.cell)) continue;
            water.SetColor(s.cell, s.colour);
            water.SetTileFlags(s.cell, s.flags);
        }
        surfaces.Clear();
        if (effects) { effects.SetActive(false); Destroy(effects); }
        foreach (var piece in new[] { cap, rimL, rimR, coreA, coreB })
            if (piece) Destroy(piece);
        if (stripA) Destroy(stripA);
        if (stripB) Destroy(stripB);
        if (ring) { Destroy(ring.texture); Destroy(ring); }
        if (bead) { Destroy(bead.texture); Destroy(bead); }
    }
}
