
using UnityEngine;

[RequireComponent(typeof(Health), typeof(SpriteRenderer), typeof(CollisionDamageSource))]
[RequireComponent(typeof(Rigidbody2D), typeof(Shooter))]
public class Enemy : MonoBehaviour
{
    [SerializeField, Min(0f)] private float moveSpeed = 1.5f;
    [SerializeField] private Transform lookAheadPos;
    [SerializeField] private LayerMask groundLayer;
    [SerializeField, Min(0.01f)] private float lookAheadDistance = 0.65f;
    [SerializeField, Min(0.01f)] private float groundCheckDistance = 1.25f;
    [SerializeField, Min(0.1f)] private float shootingInterval = 2f;

    private Health _health;
    private SpriteRenderer _sr;
    private Rigidbody2D _rb;
    private Collider2D _bodyCollider;
    private Shooter _shooter;
    private int _patrolDirection = 1;
    private float _nextShotTime;

    private void Awake()
    {
        _health = GetComponent<Health>();
        _sr = GetComponent<SpriteRenderer>();


        _rb = GetComponent<Rigidbody2D>();
        _bodyCollider = GetComponent<Collider2D>();
        _shooter = GetComponent<Shooter>();

        _health.OnDeath += OnDeath;
        _health.OnDamaged += TakeDamage;
    }

    private void Start()
    {
        _nextShotTime = Time.time + shootingInterval;
        if (groundLayer.value == 0)
        {
            Debug.LogError("[Enemy] Ground layer is not assigned.", this);
        }
    }

    private void Update()
    {
        if (Time.time < _nextShotTime || !GameManager.Instance) return;

        PlayerCharacter player = GameManager.Instance.Player;
        if (!player) return;

        _shooter.ShootAt(player.transform.position);
        _nextShotTime = Time.time + shootingInterval;
    }

    private void FixedUpdate()
    {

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
        var color = Vector3.Lerp(new Vector3(0, 1, 0), new Vector3(1, 0, 0), _health.CurrentHealth / _health.MaxHealth);
        _sr.color = new Color(color.x, color.y, color.z);
    }
    private void OnDeath()
    {
        Destroy(gameObject);
    }
}