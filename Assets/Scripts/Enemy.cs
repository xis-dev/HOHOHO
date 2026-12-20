using System.Collections;
using UnityEngine;

[RequireComponent(typeof(Health), typeof(SpriteRenderer), typeof(CollisionDamageSource))]
[RequireComponent(typeof(Rigidbody2D))]
public abstract class Enemy : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField, Min(0f)] protected float moveSpeed = 1.5f;
    [SerializeField] protected bool startFacingLeft;
    [SerializeField] protected bool startSpriteFlipped = true;
    [SerializeField] protected bool turnAtLedges = true;
    [SerializeField] protected bool turnAtWalls = true;
    [SerializeField] protected Transform lookAheadPos;
    [SerializeField] protected LayerMask groundLayer;
    [SerializeField, Min(0.01f)] private float lookAheadDistance = 0.65f;
    [SerializeField, Min(0.01f)] private float groundCheckDistance = 1.25f;

    [Header("Sight")]
    [SerializeField, Min(0f)] protected float sightRange = 8f;
    [SerializeField] protected bool onlySeeFront = true;

    [Header("Presents")] 
    [SerializeField, Min(0)] private int numPresentsToSpawn;
    [SerializeField] private GameObject[] presentPrefabs;
    [SerializeField] private float spawnRadius = 0.5f;

    protected Health health;
    protected SpriteRenderer sr;
    protected Rigidbody2D rb;
    protected Collider2D bodyCollider;

    protected Color BaseColor { get; private set; }
    protected int Facing { get; private set; } = 1;
    protected bool IsActive { get; private set; }

    private PlayableArea _playableArea;
    private bool _dead;

    protected virtual void Awake()
    {
        health = GetComponent<Health>();
        sr = GetComponent<SpriteRenderer>();
        rb = GetComponent<Rigidbody2D>();
        bodyCollider = GetComponent<Collider2D>();
        _playableArea = GetComponentInParent<PlayableArea>();
        BaseColor = sr.color;

        SetFacing(startFacingLeft ? -1 : 1);

        health.OnDeath += HandleDeath;
        health.OnDamaged += HandleDamaged;
    }

    protected virtual void OnDestroy()
    {
        if (!health) return;
        health.OnDeath -= HandleDeath;
        health.OnDamaged -= HandleDamaged;
    }

    private void Update()
    {
        bool canAct = CanAct();
        if (canAct && !IsActive) OnBecameActive();
        else if (!canAct && IsActive) OnBecameInactive();
        IsActive = canAct;

        if (canAct) Think(GameManager.Instance.Player);
    }

    private void FixedUpdate() => Move();

    protected abstract void Think(PlayerCharacter player);      
    protected virtual void Move() => Patrol(moveSpeed);          
    protected virtual bool CanTurn => true;                      
    protected virtual void OnBecameActive() { }
    protected virtual void OnBecameInactive() { }
    protected virtual void OnHurt(float dmg) { }

    private bool CanAct()
    {
        GameManager gm = GameManager.Instance;
        if (!gm || !gm.Player || gm.IsTransitioning) return false;
        return !_playableArea || _playableArea.IsActive;
    }

    protected void Patrol(float speed)
    {
        if (CanTurn)
        {
            bool ledge = turnAtLedges && HasGroundUnderfoot() && !HasGroundAhead();
            bool wall = turnAtWalls && HasWallAhead();
            if (ledge || wall) Flip();
        }
        rb.linearVelocityX = Facing * speed;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!CanTurn || !other.TryGetComponent<TurnTrigger>(out _)) return;
        // Only react if we're heading toward it (prevents double flips while overlapping)
        float toTrigger = other.bounds.center.x - bodyCollider.bounds.center.x;
        if (Mathf.Approximately(Mathf.Sign(toTrigger), Facing)) Flip();
    }

    protected void Flip() => SetFacing(-Facing);

    protected void SetFacing(int dir)
    {
        Facing = dir;
        sr.flipX = startSpriteFlipped ? dir > 0 : dir < 0;
    }

    protected void FaceToward(float worldX)
    {
        float d = worldX - transform.position.x;
        if (Mathf.Abs(d) > 0.01f) SetFacing(d < 0f ? -1 : 1);
    }

    protected Vector2 AimPoint(PlayerCharacter player)
    {
        return player.TryGetComponent(out Collider2D col) ? (Vector2)col.bounds.center : (Vector2)player.transform.position;
    }

    protected bool CanSee(PlayerCharacter player)
    {
        if (!player) return false;

        Vector2 origin = bodyCollider.bounds.center;
        Vector2 toTarget = AimPoint(player) - origin;
        float distance = toTarget.magnitude;

        if (distance > sightRange) return false;
        if (distance < 0.01f) return true;

        if (onlySeeFront && Mathf.Abs(toTarget.x) > 0.1f && Mathf.Sign(toTarget.x) != Facing)
            return false;

        return !Physics2D.Raycast(origin, toTarget / distance, distance, groundLayer);
    }

    protected bool HasGroundUnderfoot()
    {
        Bounds b = bodyCollider.bounds;
        return Physics2D.Raycast(new Vector2(b.center.x, b.min.y + 0.05f), Vector2.down, 0.15f, groundLayer);
    }

    protected bool HasGroundAhead()
    {
        Vector2 origin;
        if (lookAheadPos)
        {
            Vector3 lp = lookAheadPos.localPosition;
            lp.x = Mathf.Abs(lp.x) * Facing;
            origin = transform.TransformPoint(lp);
        }
        else
        {
            Bounds b = bodyCollider.bounds;
            origin = new Vector2(b.center.x + Facing * (b.extents.x + lookAheadDistance), b.min.y + 0.05f);
        }
        return Physics2D.Raycast(origin, Vector2.down, groundCheckDistance, groundLayer);
    }

    protected bool HasWallAhead()
    {
        Bounds b = bodyCollider.bounds;
        return Physics2D.Raycast(b.center, Vector2.right * Facing, b.extents.x + 0.1f, groundLayer);
    }

    // Pulses between the base colour and  tint. 
    protected IEnumerator FlashTint(float duration, Color tint)
    {
        float e = 0f;
        while (e < duration)
        {
            e += Time.deltaTime;
            sr.color = Color.Lerp(BaseColor, tint, Mathf.PingPong(e * 10f, 1f));
            yield return null;
        }
        sr.color = BaseColor;
    }

    protected void RestoreColor() => sr.color = BaseColor;

    private void HandleDamaged(float dmg)
    {
        OnHurt(dmg);
    }
    
    // Random point in half circle, used for spawning presents
    Vector2 RandomHalfCirclePoint(float radius) { 
        float angle = Random.Range(0f, Mathf.PI); 
        return new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius; 
    }   
    private void HandleDeath()
    {
        if (_dead) return;
        _dead = true;

        if (presentPrefabs.Length > 0)
        {
            int idx = Random.Range(0, presentPrefabs.Length);
            
            for (int i = 0; i < numPresentsToSpawn; ++i)
            {
                var randPoint = RandomHalfCirclePoint(spawnRadius);
                Vector2 spawnPos = new Vector2(transform.position.x, transform.position.y) + randPoint;
                var present = Instantiate(presentPrefabs[idx], spawnPos, Quaternion.identity);
            
                if (present.TryGetComponent(out Pickup pickup))
                {
                    pickup.Pickable = true;
                }
            
            }
        }
        
        Destroy(gameObject);
    }
}

