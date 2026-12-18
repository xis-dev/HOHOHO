using System.Collections.Generic;
using UnityEngine;

public class PlatformGrid : MonoBehaviour
{
    [System.Serializable]
    public struct Profile
    {
        public float maxSpeedX;     // horizontal speed, on the ground and in the air
        public float maxJumpSpeed;  // max launch vy; jump height = v^2 / (2g)
    }

    public struct Edge
    {
        public Vector2Int to;
        public Vector2 launchVelocity;
        public bool isWalk;
        public float cost;
    }

    [SerializeField] private Collider2D areaBounds;
    [SerializeField] private LayerMask groundLayer;   
    [SerializeField, Min(0.1f)] private float cellSize = 1f;  
    [SerializeField] private int maxJumpSearch = 6;       // how far sideways a jump edge may search
    [SerializeField] private int maxFallSearch = 12;        // how far down a fall edge may search
    [SerializeField] private int maxExpansions = 3000;
    // Jump penalty so walking is preferred
    [SerializeField] private float jumpPenalty = 0.3f; 
    
    // Grid array
    private bool[,] _solid;
    private Vector2 _origin;
    private int _w, _h;
    private readonly List<Edge> _edgeBuf = new List<Edge>();

    public bool IsBaked => _solid != null;

    public bool ContainsPosition(Vector2 position)
    {
        return areaBounds && areaBounds.bounds.Contains(position);
    }

    private void Start()
    {
        Bake();
    }

    public void Bake()
    {
        Bounds b = areaBounds.bounds;
        _origin = b.min;
        _w = Mathf.CeilToInt(b.size.x / cellSize);
        _h = Mathf.CeilToInt(b.size.y / cellSize);
        _solid = new bool[_w, _h];

        Physics2D.SyncTransforms();
        Vector2 box = Vector2.one * (cellSize * 0.8f);
        for (int x = 0; x < _w; x++)
        {
            for (int y = 0; y < _h; y++)
            {
                Vector2 center = CellCenter(new Vector2Int(x, y));
                _solid[x, y] = Physics2D.OverlapBox(center, box, 0f, groundLayer) != null;
            }
        }
    }
    
    public Vector2Int WorldToCell(Vector2 p)
    {
        return new Vector2Int(
            Mathf.FloorToInt((p.x - _origin.x) / cellSize),
            Mathf.FloorToInt((p.y - _origin.y) / cellSize));
    }

    public Vector2 CellCenter(Vector2Int c)
    {
        return _origin + new Vector2(c.x + 0.5f, c.y + 0.5f) * cellSize;
    }

    private bool InBounds(int x, int y) => x >= 0 && y >= 0 && x < _w && y < _h;
    private bool Free(Vector2Int c) => InBounds(c.x, c.y) && !_solid[c.x, c.y];
    private bool Standable(Vector2Int c) => Free(c) && InBounds(c.x, c.y - 1) && _solid[c.x, c.y - 1];

    // The standable cell at or below a world position 
    public bool TryGetGroundCell(Vector2 world, out Vector2Int cell)
    {
        cell = WorldToCell(world);
        for (int i = 0; i < 24; i++)
        {
            if (Standable(cell)) return true;
            cell.y--;
        }
        return false;
    }
    
    private bool TryLaunch(Vector2Int a, Vector2Int b, Profile p, float g, out Vector2 v, out float airTime)
    {
        v = default;
        airTime = 0f;

        Vector2 from = CellCenter(a), to = CellCenter(b);
        float dx = to.x - from.x, dy = to.y - from.y;

        float h = Mathf.Max(dy, 0f) + cellSize * 0.5f;
        float vy = Mathf.Sqrt(2f * g * h);
        if (vy > p.maxJumpSpeed) return false;

        float t = vy / g + Mathf.Sqrt(2f * (h - dy) / g);
        float vx = dx / t;
        if (Mathf.Abs(vx) > p.maxSpeedX) return false;

        // Sample the arc and make sure it doesn't pass through solid cells.
        int steps = Mathf.Max(6, Mathf.CeilToInt(t / 0.05f));
        for (int i = 1; i < steps; i++)
        {
            float s = t * i / steps;
            Vector2 pt = from + new Vector2(vx * s, vy * s - 0.5f * g * s * s);
            if (!Free(WorldToCell(pt))) return false;
        }

        v = new Vector2(vx, vy);
        airTime = t;
        return true;
    }

    private void GetEdges(Vector2Int n, Profile p, float g, List<Edge> buf)
    {
        buf.Clear();

        float walkCost = cellSize / p.maxSpeedX;
        for (int dir = -1; dir <= 1; dir += 2)
        {
            var t = new Vector2Int(n.x + dir, n.y);
            if (Standable(t)) buf.Add(new Edge { to = t, isWalk = true, cost = walkCost });
        }

        int maxUp = Mathf.CeilToInt(p.maxJumpSpeed * p.maxJumpSpeed / (2f * g) / cellSize);
        for (int dy = -maxFallSearch; dy <= maxUp; dy++)
        {
            for (int dx = -maxJumpSearch; dx <= maxJumpSearch; dx++)
            {
                if (dx == 0 && dy == 0) continue;
                if (dy == 0 && Mathf.Abs(dx) == 1) continue; // plain walking covers this

                var t = new Vector2Int(n.x + dx, n.y + dy);
                if (!Standable(t)) continue;
                if (TryLaunch(n, t, p, g, out Vector2 v, out float airTime))
                {
                    buf.Add(new Edge { to = t, launchVelocity = v, isWalk = false, cost = airTime + jumpPenalty });
                }
            }
        }
    }

    public bool FindFirstEdge(Vector2Int start, Vector2Int goal, Profile p, float g, out Edge first)
    {
        first = default;
        if (start == goal) return false;

        int Id(Vector2Int c) => c.x + c.y * _w;
        Vector2Int FromId(int id) => new Vector2Int(id % _w, id / _w);
        float H(Vector2Int c) => Mathf.Abs(c.x - goal.x) * cellSize / p.maxSpeedX;

        int startId = Id(start);
        var open = new SortedSet<(float f, int id)>();
        var gScore = new Dictionary<int, float>();
        var cameFrom = new Dictionary<int, (int prev, Edge edge)>();
        var closed = new HashSet<int>();

        gScore[startId] = 0f;
        open.Add((H(start), startId));

        int expansions = 0;
        while (open.Count > 0 && expansions++ < maxExpansions)
        {
            var top = open.Min;
            open.Remove(top);
            int id = top.id;
            if (!closed.Add(id)) continue;

            Vector2Int cur = FromId(id);
            if (cur == goal)
            {
                int c = id;
                while (true)
                {
                    var (prev, edge) = cameFrom[c];
                    if (prev == startId) { first = edge; return true; }
                    c = prev;
                }
            }

            GetEdges(cur, p, g, _edgeBuf);
            foreach (var next in _edgeBuf)
            {
                int nid = Id(next.to);
                if (closed.Contains(nid)) continue;

                float ng = gScore[id] + next.cost;
                if (gScore.TryGetValue(nid, out float old) && ng >= old) continue;

                gScore[nid] = ng;
                cameFrom[nid] = (id, next);
                open.Add((ng + H(next.to), nid));
            }
        }

        return false;
    }

    private void OnDrawGizmosSelected()
    {
        if (_solid == null) return;
        Gizmos.color = new Color(0f, 1f, 0f, 0.7f);
        for (int x = 0; x < _w; x++)
        {
            for (int y = 0; y < _h; y++)
            {
                var c = new Vector2Int(x, y);
                if (Standable(c)) Gizmos.DrawCube(CellCenter(c), Vector3.one * cellSize * 0.3f);
            }
        }
    }
}
