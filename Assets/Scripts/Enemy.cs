using System.Collections;
using UnityEngine;

[RequireComponent(typeof(Health), typeof(SpriteRenderer), typeof(CollisionDamageSource))]
[RequireComponent(typeof(Rigidbody2D), typeof(Shooter))]
public class Enemy : MonoBehaviour
{
    [Header("Patrol")]
    [SerializeField, Min(0f)] private float moveSpeed = 1.5f;
    [SerializeField] private Transform lookAheadPos;
    [SerializeField] private LayerMask groundLayer;
    [SerializeField, Min(0.01f)] private float lookAheadDistance = 0.65f;
    [SerializeField, Min(0.01f)] private float groundCheckDistance = 1.25f;

    [Header("Sight")]
    [SerializeField, Min(0f)] private float sightRange = 8f;
    [SerializeField] private bool onlySeeFront = true;   // ignore the player if they're behind the patrol direction

    [Header("Shooting")]
    [SerializeField, Min(0.1f)] private float minShootInterval = 1.6f;  // each cooldown is random in [min, max]
    [SerializeField, Min(0.1f)] private float maxShootInterval = 2.6f;
    [SerializeField, Min(0f)] private float windupDuration = 0.45f;     // frozen + flashing before the shot
    [SerializeField] private Color windupColor = Color.white;

    private Health _health;
    private SpriteRenderer _sr;
    private Rigidbody2D _rb;
    private Collider2D _bodyCollider;
    private Shooter _shooter;
    private PlayableArea _playableArea;
    private PresentBurst _presents;
    private int _patrolDirection = 1;
    private float _nextShotTime;
    private Color _baseColor;
    private Coroutine _windup;
    private bool _winding;
    private bool _wasActing;
    private bool _dead;

    private void Awake()
    {
        _health = GetComponent<Health>();
        _sr = GetComponent<SpriteRenderer>();
        _baseColor = _sr.color;

        _rb = GetComponent<Rigidbody2D>();
        _bodyCollider = GetComponent<Collider2D>();
        _shooter = GetComponent<Shooter>();
        _playableArea = GetComponentInParent<PlayableArea>();
        _presents = GetComponent<PresentBurst>();

        _health.OnDeath += OnDeath;
        _health.OnDamaged += TakeDamage;
    }

    private void Start()
    {
        if (groundLayer.value == 0)
        {
            Debug.LogError("[Enemy] Ground layer is not assigned.", this);
        }
    }

    private void OnValidate()
    {
        maxShootInterval = Mathf.Max(maxShootInterval, minShootInterval);
    }

    private void OnDisable()
    {
        CancelWindup();
    }

    private float RandomCooldown()
    {
        return Random.Range(minShootInterval, maxShootInterval);
    }

    // True only while the player is in this enemy's area and not mid fade/teleport.
    private bool CanAct()
    {
        GameManager gm = GameManager.Instance;
        if (!gm || !gm.Player || gm.IsTransitioning) return false;
        return !_playableArea || _playableArea.IsActive;
    }

    private void Update()
    {
        bool canAct = CanAct();

        // Every time we become active (game start, entering the area, end of a door fade),
        // restart the cooldown with a fresh random value so nobody fires on arrival.
        if (canAct && !_wasActing) _nextShotTime = Time.time + RandomCooldown();
        if (!canAct && _wasActing) CancelWindup();
        _wasActing = canAct;

        if (!canAct || _winding || Time.time < _nextShotTime) return;

        PlayerCharacter player = GameManager.Instance.Player;
        if (!CanSee(player)) return;

        _windup = StartCoroutine(WindupAndShoot(player));
    }

    private IEnumerator WindupAndShoot(PlayerCharacter player)
    {
        _winding = true;

        float elapsed = 0f;
        while (elapsed < windupDuration)
        {
            elapsed += Time.deltaTime;
            _sr.color = Color.Lerp(_baseColor, windupColor, Mathf.PingPong(elapsed * 10f, 1f));
            yield return null;
        }

        _sr.color = _baseColor;

        // Aim at where the player is NOW, not where they were when the windup started.
        bool fired = false;
        if (player && CanSee(player))
        {
            _shooter.ShootAt(AimPoint(player));
            fired = true;
        }

        _winding = false;
        _windup = null;
        _nextShotTime = Time.time + (fired ? RandomCooldown() : 0.25f);
    }

    private void CancelWindup()
    {
        if (_windup != null) StopCoroutine(_windup);
        _windup = null;
        if (_winding && _sr) _sr.color = _baseColor;
        _winding = false;
    }

    private Vector2 AimPoint(PlayerCharacter player)
    {
        return player.TryGetComponent(out Collider2D col) ? (Vector2)col.bounds.center : (Vector2)player.transform.position;
    }

    private bool CanSee(PlayerCharacter player)
    {
        if (!player) return false;

        Vector2 origin = _bodyCollider.bounds.center;
        Vector2 toTarget = AimPoint(player) - origin;
        float distance = toTarget.magnitude;

        if (distance > sightRange) return false;
        if (distance < 0.01f) return true;

        if (onlySeeFront && Mathf.Abs(toTarget.x) > 0.1f && Mathf.Sign(toTarget.x) != _patrolDirection)
        {
            return false;
        }

        // Anything on the ground layer between us and the player blocks sight.
        return !Physics2D.Raycast(origin, toTarget / distance, distance, groundLayer);
    }

    private void FixedUpdate()
    {
        if (_winding)
        {
            _rb.linearVelocityX = 0f;
            return;
        }

        if (HasGroundUnderfoot() && !HasGroundAhead())
        {
            _patrolDirection *= -1;
            _sr.flipX = _patrolDirection < 0;
        }

        _rb.linearVelocityX = _patrolDirection * moveSpeed;
    }

    private bool HasGroundUnderfoot()
    {
        Bounds bounds = _bodyCollider.bounds;
        Vector2 origin = new Vector2(bounds.center.x, bounds.min.y + 0.05f);
        return Physics2D.Raycast(origin, Vector2.down, 0.15f, groundLayer);
    }

    private bool HasGroundAhead()
    {
        Vector2 origin;
        if (lookAheadPos)
        {
            Vector3 localPosition = lookAheadPos.localPosition;
            localPosition.x = Mathf.Abs(localPosition.x) * _patrolDirection;
            origin = transform.TransformPoint(localPosition);
        }
        else
        {
            Bounds bounds = _bodyCollider.bounds;
            origin = new Vector2(
                bounds.center.x + _patrolDirection * (bounds.extents.x + lookAheadDistance),
                bounds.min.y + 0.05f);
        }

        return Physics2D.Raycast(origin, Vector2.down, groundCheckDistance, groundLayer);
    }

    private void TakeDamage(float dmg)
    {
        // Getting shot interrupts shooting
        CancelWindup();
        _nextShotTime = Time.time + RandomCooldown();

        var color = Vector3.Lerp(new Vector3(0, 1, 0), new Vector3(1, 0, 0), _health.CurrentHealth / _health.MaxHealth);
        _baseColor = new Color(color.x, color.y, color.z);
        _sr.color = _baseColor;
    }

    private void OnDeath()
    {
        if (_dead) return; 
        _dead = true;

        if (_presents) _presents.Spawn();
        Destroy(gameObject);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, sightRange);
    }
}
