using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using TMPro;
using TMPro.EditorUtilities;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

[RequireComponent(typeof(Rigidbody2D), typeof(SpriteRenderer))]
public class PlayerCharacter : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created

    [SerializeField] private float moveSpeed;
    [SerializeField] private float jumpForce;
    [SerializeField, Min(0f)] private float collisionKnockbackForce = 12.0f;
    [SerializeField, Min(0f)] private float collisionKnockbackDuration = 0.5f;
    [SerializeField, Min(0.01f)] private float invulnerabilityFlashInterval = 0.1f;
    [SerializeField] private uint doubleJumps = 1;
    [SerializeField] private Transform feetPosition;
    [SerializeField] private LayerMask groundLayer;
    
    [SerializeField] private TMP_Text presentCounter;
    
    
    
    private GameplayActions _gameplayActions;

    private Rigidbody2D _rb;
    private SpriteRenderer _sr;
    private Health _health;
    private Shooter _shooter;
    private CollisionDamageDest _collisionDmgDest;
    private PickupComponent _picker;
    private Collider2D _groundCollider;

    private bool _jumpRequested;
    private bool _isGrounded;
    private bool _hasJumpedSinceGrounded;
    private float _knockbackTimeRemaining;
    private uint _availableDoubleJumps;
    private Coroutine _invulnerabilityFlash;
    private Transform[] _facingChildren;
    private Vector3[] _facingChildPositions;
    private SpriteRenderer[] _playerSprites;
    private bool[] _initialSpriteFlips;
    private bool[] _initialSpriteEnabled;
    private bool _isFacingLeft;
    private bool _gameplayInputEnabled = true;
    private readonly HashSet<Door> _nearbyDoors = new HashSet<Door>();

    private const float GroundCheckDistance = 0.1f;
    private const float GroundCheckOffset = 0.05f;
    private const float GroundCheckBoxHeight = 0.05f;

    void Start()
    {
        _gameplayActions = new GameplayActions();
        _gameplayActions.Enable();
        
        _gameplayActions.Player.Jump.performed += OnJumpPerformed;
        _gameplayActions.Player.Shoot.performed += OnShootPerformed;
        _gameplayActions.Player.Interact.performed += OnInteractPerformed;
        
        _rb = GetComponent<Rigidbody2D>();
        _groundCollider = GetComponent<Collider2D>();
        _sr = GetComponent<SpriteRenderer>();
        CacheFacingObjects();
        _health = GetComponent<Health>();
        _shooter = GetComponent<Shooter>();
        _collisionDmgDest = GetComponentInChildren<CollisionDamageDest>();
        _picker = GetComponentInChildren<PickupComponent>();
        
        _picker.OnPicked += HandlePickup;
        
        _collisionDmgDest.OnDamaged += HandleCollisionDamage;
        _collisionDmgDest.OnInvulnerabilityChanged += HandleInvulnerabilityChanged;
        
        _health.OnDamaged += OnTakeDamage;
        _health.OnHealthChanged += OnHealthChanged;
        _health.SetHealth(1.0f);
    }

    private void OnHealthChanged(float current, float max)
    {
        if (presentCounter) presentCounter.text = ((int)current).ToString();
    }

    private void HandlePickup(Pickup pickup)
    {
        _health.HealMaxHp(1.0f);
    }

    private void HandleCollisionDamage(float damage, Collider2D source)
    {
        if (damage <= 0f || !source) return;

        Vector2 direction = (Vector2)transform.position - (Vector2)source.bounds.center;
        if (direction.sqrMagnitude <= 0.0001f)
        {
            if (_isFacingLeft)
            {
                direction = Vector2.up + (_isFacingLeft ? Vector2.right / 2.0f : -Vector2.right / 2.0f);
                direction.Normalize();
            }
        }
        else
        {
            direction.Normalize();
            direction.y = Mathf.Max(direction.y, 0.25f);
            direction.Normalize();
        }

        // TODO: Remove later
        _rb.linearVelocity = Vector2.zero;
        _rb.AddForce(direction * collisionKnockbackForce, ForceMode2D.Impulse);
        _knockbackTimeRemaining = collisionKnockbackDuration;
        SetFacingDirection(direction.x);
    }

    private void HandleInvulnerabilityChanged(bool isInvulnerable)
    {
        if (isInvulnerable)
        {
            if (_invulnerabilityFlash != null) StopCoroutine(_invulnerabilityFlash);
            _invulnerabilityFlash = StartCoroutine(FlashWhileInvulnerable());
            return;
        }

        if (_invulnerabilityFlash != null) StopCoroutine(_invulnerabilityFlash);
        _invulnerabilityFlash = null;
        SetSpriteRenderersVisible(true);
    }

    private IEnumerator FlashWhileInvulnerable()
    {
        bool visible = true;
        while (true)
        {
            visible = !visible;
            SetSpriteRenderersVisible(visible);
            yield return new WaitForSeconds(Mathf.Max(0.01f, invulnerabilityFlashInterval));
        }
    }

    private void SetSpriteRenderersVisible(bool visible)
    {
        for (int i = 0; i < _playerSprites.Length; i++)
        {
            _playerSprites[i].enabled = _initialSpriteEnabled[i] && visible;
        }
    }

    private void CacheFacingObjects()
    {
        _facingChildren = new Transform[transform.childCount];
        _facingChildPositions = new Vector3[transform.childCount];
        for (int i = 0; i < transform.childCount; i++)
        {
            _facingChildren[i] = transform.GetChild(i);
            _facingChildPositions[i] = _facingChildren[i].localPosition;
        }

        _playerSprites = GetComponentsInChildren<SpriteRenderer>(true);
        _initialSpriteFlips = new bool[_playerSprites.Length];
        _initialSpriteEnabled = new bool[_playerSprites.Length];
        for (int i = 0; i < _playerSprites.Length; i++)
        {
            _initialSpriteFlips[i] = _playerSprites[i].flipX;
            _initialSpriteEnabled[i] = _playerSprites[i].enabled;
        }
    }

    private void SetFacingDirection(float horizontalDirection)
    {
        if (Mathf.Approximately(horizontalDirection, 0f)) return;

        bool facingLeft = horizontalDirection < 0f;
        if (_isFacingLeft == facingLeft) return;

        _isFacingLeft = facingLeft;
        float direction = facingLeft ? -1f : 1f;
        for (int i = 0; i < _facingChildren.Length; i++)
        {
            Vector3 position = _facingChildPositions[i];
            position.x *= direction;
            _facingChildren[i].localPosition = position;
        }

        for (int i = 0; i < _playerSprites.Length; i++)
        {
            _playerSprites[i].flipX = _initialSpriteFlips[i] ^ facingLeft;
        }

        if (_shooter) _shooter.SetFacingDirection(facingLeft);
    }

    private void OnDestroy()
    {
        if (_collisionDmgDest)
        {
            _collisionDmgDest.OnDamaged -= HandleCollisionDamage;
            _collisionDmgDest.OnInvulnerabilityChanged -= HandleInvulnerabilityChanged;
        }

        if (_picker) _picker.OnPicked -= HandlePickup;
        if (_health)
        {
            _health.OnDamaged -= OnTakeDamage;
            _health.OnHealthChanged -= OnHealthChanged;
        }

        if (_gameplayActions != null)
        {
            _gameplayActions.Player.Jump.performed -= OnJumpPerformed;
            _gameplayActions.Player.Shoot.performed -= OnShootPerformed;
            _gameplayActions.Disable();
            _gameplayActions.Dispose();
        }
        
    }

    void OnTakeDamage(float dmg)
    {
        var color = Vector3.Lerp(new Vector3(1, 0, 0), new Vector3(0, 1, 0), _health.CurrentHealth / _health.MaxHealth);
        _sr.color = new Color(color.x, color.y, color.z);
    }

    
    private void OnShootPerformed(InputAction.CallbackContext obj)
    {
        if (!_gameplayInputEnabled) return;
        _shooter.Shoot();
    }
    private void OnJumpPerformed(InputAction.CallbackContext obj)
    {
        if (!_gameplayInputEnabled) return;
        _jumpRequested = true;
    }

    private void OnInteractPerformed(InputAction.CallbackContext obj)
    {
        if (!_gameplayInputEnabled) return;

        Door closestDoor = null;
        float closestDistance = float.PositiveInfinity;
        foreach (Door door in _nearbyDoors)
        {
            if (!door) continue;

            float distance = (door.transform.position - transform.position).sqrMagnitude;
            if (distance < closestDistance)
            {
                closestDistance = distance;
                closestDoor = door;
            }
        }

        if (closestDoor) closestDoor.Interact();
    }

    public void RegisterNearbyDoor(Door door)
    {
        if (door) _nearbyDoors.Add(door);
    }

    public void UnregisterNearbyDoor(Door door)
    {
        if (door) _nearbyDoors.Remove(door);
    }

    public void SetGameplayInputEnabled(bool isEnabled)
    {
        _gameplayInputEnabled = isEnabled;
        if (!isEnabled)
        {
            _jumpRequested = false;
            if (_rb) _rb.linearVelocity = Vector2.zero;
        }

        if (_gameplayActions != null)
        {
            if (isEnabled) _gameplayActions.Enable();
            else _gameplayActions.Disable();
        }

    }

    public void TeleportTo(Transform destination)
    {
        if (!destination)
        {
            Debug.LogError("[PlayerCharacter] Cannot teleport to a missing destination.", this);
            return;
        }

        transform.SetPositionAndRotation(destination.position, destination.rotation);
        if (_rb)
        {
            _rb.linearVelocity = Vector2.zero;
            _rb.angularVelocity = 0f;
        }
    }

    private bool CheckGrounded()
    {
        if (_rb.linearVelocityY > 0.05f) return false;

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
        if (!_gameplayInputEnabled) return;

        if (_knockbackTimeRemaining > 0f)
        {
            _knockbackTimeRemaining -= Time.fixedDeltaTime;
        }
        else
        {
            float moveInput = _gameplayActions.Player.Move.ReadValue<float>();
            _rb.linearVelocityX = moveInput * moveSpeed;
            SetFacingDirection(moveInput);
        }

        _isGrounded = CheckGrounded();
        if (_isGrounded)
        {
            _availableDoubleJumps = doubleJumps;
            _hasJumpedSinceGrounded = false;
        }

        if (_jumpRequested)
        {
            if (_isGrounded || !_hasJumpedSinceGrounded)
            {
                _hasJumpedSinceGrounded = true;
            }
            else if (_availableDoubleJumps > 0)
            {
                --_availableDoubleJumps;
            }
            else
            {
                _jumpRequested = false;
                return;
            }

            _rb.linearVelocityY = 0.0f;
            _rb.AddForce(Vector2.up * jumpForce, ForceMode2D.Impulse);
            _jumpRequested = false;
        }

    }

}
