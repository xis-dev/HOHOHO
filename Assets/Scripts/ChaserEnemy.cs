using UnityEngine;

// Add next to Enemy on the enemy prefab. Rigidbody2D: Linear Damping 0, Freeze Rotation Z.
// Every time the enemy enters a new cell (or every repathInterval) it re-runs A* and only
// executes the FIRST edge: walk one cell, or walk to the takeoff cell center and launch.
// Because it replans on every landing, a missed jump just gets corrected.
[RequireComponent(typeof(Rigidbody2D))]
public class EnemyChaser : MonoBehaviour
{
    [SerializeField] private PlatformGrid grid;          // auto-found in parents if empty
    [SerializeField] private Transform feetPosition;
    [SerializeField] private LayerMask groundLayer;
    [SerializeField] private float moveSpeed = 3f;
    [SerializeField] private float jumpSpeed = 9f;       // launch vy. Height = v^2 / (2 * g)
    [SerializeField] private float aggroRange = 15f;
    [SerializeField] private float repathInterval = 0.3f;
    [SerializeField, Min(0.01f)] private float takeoffTolerance = 0.1f;

    private Rigidbody2D _rb;
    private Transform _target;

    private float _nextRepath;
    private bool _needsPlan = true;
    private bool _hasPath;
    private bool _walkDirect;
    private Collider2D _groundCollider;
    private PlatformGrid.Edge _edge;
    private Vector2Int _startCell;
    private bool _reportedMissingGrid;
    private PlayableArea _playableArea;

    private const float GroundCheckDistance = 0.1f;
    private const float GroundCheckOffset = 0.05f;
    private const float GroundCheckBoxHeight = 0.05f;

    private void Awake()
    {
        _rb = GetComponent<Rigidbody2D>();
        _groundCollider = GetComponent<Collider2D>();
        _playableArea = GetComponentInParent<PlayableArea>();
    }

    private void Start()
    {
        if (!grid) grid = GetComponentInParent<PlatformGrid>();
        if (!grid) ResolveGridForPosition();
    }

    private bool IsGrounded()
    {
        if (_rb.linearVelocity.y > 0.05f) return false;

        Bounds bounds = _groundCollider ? _groundCollider.bounds : default;
        if (!_groundCollider && !feetPosition) return false;

        float width = _groundCollider ? bounds.size.x : 0.6f;
        float bottom = _groundCollider ? bounds.min.y : feetPosition.position.y;
        float centerX = _groundCollider ? bounds.center.x : feetPosition.position.x;
        Vector2 boxSize = new Vector2(Mathf.Max(0.01f, width * 0.9f), GroundCheckBoxHeight);
        Vector2 origin = new Vector2(centerX, bottom + GroundCheckOffset + GroundCheckBoxHeight * 0.5f);
        RaycastHit2D hit = Physics2D.BoxCast(
            origin,
            boxSize,
            0f,
            Vector2.down,
            GroundCheckDistance + GroundCheckOffset,
            groundLayer);
        return hit && hit.normal.y > 0.5f;
    }

    private void FixedUpdate()
    {
        if (_playableArea && GameManager.Instance && !_playableArea.IsActive)
        {
            _rb.linearVelocityX = 0f;
            _needsPlan = true;
            return;
        }

        if (!grid) ResolveGridForPosition();
        if (!grid || !grid.IsBaked)
        {
            _rb.linearVelocityX = 0f;
            return;
        }

        if (!grid.ContainsPosition(_rb.position))
        {
            grid = null;
            _needsPlan = true;
            _rb.linearVelocityX = 0f;
            ResolveGridForPosition();
            if (!grid || !grid.IsBaked) return;
        }

        if (!_target)
        {
            var player = FindAnyObjectByType<PlayerCharacter>();
            if (!player) return;
            _target = player.transform;
        }

        // Mid-air: leave the launch velocity alone.
        if (!IsGrounded()) return;

        if (Vector2.Distance(transform.position, _target.position) > aggroRange)
        {
            _rb.linearVelocityX = 0f;
            _needsPlan = true;
            return;
        }

        if (!grid.TryGetGroundCell(transform.position, out Vector2Int cell))
        {
            _rb.linearVelocityX = 0f;
            _needsPlan = true;
            return;
        }

        if (_needsPlan || cell != _startCell || Time.time >= _nextRepath)
        {
            Replan(cell);
        }

        Move();
    }

    private void ResolveGridForPosition()
    {
        PlatformGrid[] grids = FindObjectsByType<PlatformGrid>();
        foreach (PlatformGrid candidate in grids)
        {
            if (candidate && candidate.ContainsPosition(_rb.position))
            {
                grid = candidate;
                _reportedMissingGrid = false;
                return;
            }
        }

        if (_reportedMissingGrid) return;
        Debug.LogError(
            $"[EnemyChaser] No PlatformGrid contains '{name}'. Assign a grid or add one to its playable area.",
            this);
        _reportedMissingGrid = true;
    }

    private void Replan(Vector2Int cell)
    {
        _startCell = cell;
        _nextRepath = Time.time + repathInterval;
        _needsPlan = false;
        _hasPath = false;
        _walkDirect = false;

        if (!grid.TryGetGroundCell(_target.position, out Vector2Int goal)) return;

        if (goal == cell)
        {
            _walkDirect = true; // same cell as the player: just walk at them
            return;
        }

        var profile = new PlatformGrid.Profile { maxSpeedX = moveSpeed, maxJumpSpeed = jumpSpeed };
        float g = -Physics2D.gravity.y * _rb.gravityScale;
        _hasPath = grid.FindFirstEdge(cell, goal, profile, g, out _edge);
    }

    private void Move()
    {
        if (_walkDirect)
        {
            float dir = Mathf.Sign(_target.position.x - transform.position.x);
            _rb.linearVelocityX = dir * moveSpeed;
            return;
        }

        if (!_hasPath)
        {
            // Target unreachable for this enemy. Stand still rather than walk into a pit.
            _rb.linearVelocityX = 0f;
            return;
        }

        if (_edge.isWalk)
        {
            _rb.linearVelocityX = Mathf.Sign(_edge.to.x - _startCell.x) * moveSpeed;
            return;
        }

        float dx = grid.CellCenter(_startCell).x - transform.position.x;
        if (Mathf.Abs(dx) > takeoffTolerance)
        {
            _rb.linearVelocityX = Mathf.Sign(dx) * moveSpeed;
            return;
        }

        _rb.linearVelocity = _edge.launchVelocity;
        _needsPlan = true;
    }
}
