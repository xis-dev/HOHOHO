using System.Collections;
using System.Collections.Generic;
using Unity.Cinemachine;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.InputSystem;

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

    [Header("Damage Feedback")]
    [SerializeField] private CinemachineImpulseSource impulseSource;   
    [SerializeField] private float damageShakeForce = 0.5f;

    [Header("Aim Assist")]
    [SerializeField] private LayerMask aimAssistTargetLayers;       
    [SerializeField, Range(0f, 45f)] private float aimAssistAngle = 20f; // half cone angle 
    [SerializeField, Min(0f)] private float aimAssistRange = 10f;

    [Header("Present Droppings")] [SerializeField]
    private float destroyTimer = 2.0f;

    private GameplayActions _gameplayActions;

    private Rigidbody2D _rb;
    private SpriteRenderer _sr;
    private Animator _animator;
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
    private bool _hasWalkingParameter;
    private bool _hasJumpingParameter;
    private bool _hasShotParameter;
    private bool _hasOnGroundParameter;
    private readonly HashSet<Door> _nearbyDoors = new HashSet<Door>();
    private readonly Collider2D[] _aimAssistHits = new Collider2D[16];

    private const float GroundCheckDistance = 0.1f;
    private const float GroundCheckOffset = 0.05f;
    private const float GroundCheckBoxHeight = 0.05f;
    private static readonly int IsWalking = Animator.StringToHash("isWalking");
    private static readonly int IsJumping = Animator.StringToHash("isJumping");
    private static readonly int PerformShot = Animator.StringToHash("performShot");
    private static readonly int OnGround = Animator.StringToHash("onGround");
    
    [SerializeField] private GameObject presentPrefab;
    [SerializeField] private float firstPresentDistance = 0.7f;
    [SerializeField] private float stackPresentDistance = 0.9f;
    private int _stackedPresents;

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
        _animator = GetComponent<Animator>();
        _hasWalkingParameter = HasAnimatorParameter(IsWalking, AnimatorControllerParameterType.Bool);
        _hasJumpingParameter = HasAnimatorParameter(IsJumping, AnimatorControllerParameterType.Bool);
        _hasShotParameter = HasAnimatorParameter(PerformShot, AnimatorControllerParameterType.Trigger);
        _hasOnGroundParameter = HasAnimatorParameter(OnGround, AnimatorControllerParameterType.Bool);
        CacheFacingObjects();
        _health = GetComponent<Health>();
        _shooter = GetComponent<Shooter>();
        _collisionDmgDest = GetComponentInChildren<CollisionDamageDest>();
        _picker = GetComponentInChildren<PickupComponent>();

        if (!impulseSource) impulseSource = GetComponent<CinemachineImpulseSource>();
        
        _picker.OnPicked += HandlePickup;
        
        _collisionDmgDest.OnDamaged += HandleCollisionDamage;
        _collisionDmgDest.OnInvulnerabilityChanged += HandleInvulnerabilityChanged;
        
        _health.OnDamaged += OnTakeDamage;
        _health.SetHealth(1.0f);

        presentPrefab.TryGetComponent(out Pickup pickup);
        AddStackedPresent(pickup);
        
    }

    private bool HasAnimatorParameter(int parameterHash, AnimatorControllerParameterType parameterType)
    {
        if (!_animator) return false;

        foreach (var parameter in _animator.parameters)
        {
            if (parameter.nameHash == parameterHash && parameter.type == parameterType) return true;
        }

        return false;
    }

    private void UpdateAnimator()
    {
        if (!_animator) return;

        if (_hasWalkingParameter) _animator.SetBool(IsWalking, _rb && Mathf.Abs(_rb.linearVelocityX) > 0.01f);
        if (_hasJumpingParameter) _animator.SetBool(IsJumping, !_isGrounded);
        if (_hasOnGroundParameter) _animator.SetBool(OnGround, _isGrounded);
    }

    private void HandlePickup(Pickup pickup)
    {
        _health.HealMaxHp(1.0f);
        AddStackedPresent(pickup);
        
        GameManager.Instance.PlayerPresentPickup();
    }


    private readonly List<Rigidbody2D> _stackedBodies = new();
private void AddStackedPresent(Pickup pickup)
{
    Rigidbody2D prev = _stackedPresents > 0 ? _stackedBodies[_stackedPresents - 1] : null;

    Vector2 spawnPos;
    float spawnRot;
    if (!prev)
    {
        spawnPos = transform.TransformPoint(new Vector3(0f, firstPresentDistance, 0f));
        spawnRot = 0f;
    }
    else
    {
        Vector2 up = Quaternion.Euler(0f, 0f, prev.rotation) * Vector2.up;
        spawnPos = prev.position + up * (stackPresentDistance * transform.lossyScale.y);
        spawnRot = prev.rotation;
    }

    var present = Instantiate(presentPrefab, spawnPos, Quaternion.Euler(0f, 0f, spawnRot), transform);
    present.TryGetComponent(out SpriteRenderer sr);
    sr.sprite = pickup.sprite;
    if (present.TryGetComponent<Pickup>(out var pr)) pr.Pickable = false;

    present.TryGetComponent(out Rigidbody2D rb);

    if (!prev)
    {
        rb.bodyType = RigidbodyType2D.Kinematic;
    }
    else
    {
        rb.bodyType = RigidbodyType2D.Dynamic;
        // avoids random jerk on spawn
        rb.linearVelocity = prev.linearVelocity; 

        var joint = present.AddComponent<FixedJoint2D>();
        joint.connectedBody = prev;
        joint.autoConfigureConnectedAnchor = true;
        joint.dampingRatio = 1.0f;
        joint.frequency = 8.0f;
    }

    _stackedBodies.Add(rb);
    ++_stackedPresents;
}

    private IEnumerator Displace(GameObject present)
    {
        yield return new WaitForFixedUpdate();
        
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

    private void PopPresentOff()
    {
        // Pop present off the top
        if (_stackedBodies.Count <= 0) return;
        
        var rb = _stackedBodies[_stackedPresents - 1];
        rb.bodyType = RigidbodyType2D.Dynamic;
        rb.gameObject.TryGetComponent(out FixedJoint2D joint);

        rb.TryGetComponent(out Collider2D col);
        col.enabled = false;

        rb.TryGetComponent(out Pickup pick);
        pick.DestroyAfter(destroyTimer);

        if (joint)
        {
            joint.connectedBody = null;
            joint.enabled = false;
        }
        _stackedBodies.RemoveAt(_stackedPresents - 1);
        --_stackedPresents;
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
        }

        if (_gameplayActions != null)
        {
            _gameplayActions.Player.Jump.performed -= OnJumpPerformed;
            _gameplayActions.Player.Shoot.performed -= OnShootPerformed;
            _gameplayActions.Player.Interact.performed -= OnInteractPerformed;
            _gameplayActions.Disable();
            _gameplayActions.Dispose();
        }
        
    }

    void OnTakeDamage(float dmg)
    {
        impulseSource?.GenerateImpulseWithForce(damageShakeForce);
        PopPresentOff();
    }

    
    private void OnShootPerformed(InputAction.CallbackContext obj)
    {
        if (!_gameplayInputEnabled) return;
        if (_health.CurrentHealth <= 1)
        {
            impulseSource?.GenerateImpulseWithForce(damageShakeForce);
            return;
        } 

        if (TryGetAimAssistTarget(out Vector2 target))
        {
            _shooter.ShootOverrideSpriteAt(target,_stackedBodies[_stackedPresents - 1].GetComponent<SpriteRenderer>().sprite);
        }
        else
        {
            // Reset shot point rotation
            _shooter.SetFacingDirection(_isFacingLeft);
            _shooter.ShootOverrideSprite(_stackedBodies[_stackedPresents - 1].GetComponent<SpriteRenderer>().sprite);
        }

        if (_animator && _hasShotParameter) _animator.SetTrigger(PerformShot);

        _health.SetHealth(_health.CurrentHealth - 1);
        if (_stackedBodies.Count > 0)
        {
            var rb = _stackedBodies[_stackedPresents - 1];
            _stackedBodies.RemoveAt(_stackedPresents - 1);
            Destroy(rb.gameObject);
            --_stackedPresents;
        }
    }

    private bool TryGetAimAssistTarget(out Vector2 target)
    {
        target = default;
        if (aimAssistTargetLayers.value == 0 || aimAssistAngle <= 0f) return false;

        Vector2 origin = _groundCollider ? (Vector2)_groundCollider.bounds.center : (Vector2)transform.position;
        Vector2 forward = _isFacingLeft ? Vector2.left : Vector2.right;

        ContactFilter2D filter = new ContactFilter2D();
        filter.SetLayerMask(aimAssistTargetLayers);
        filter.useTriggers = true;
        int count = Physics2D.OverlapCircle(origin, aimAssistRange, filter, _aimAssistHits);

        float bestScore = float.MaxValue;
        for (int i = 0; i < count; i++)
        {
            Collider2D hit = _aimAssistHits[i];
            if (!hit || !hit.GetComponentInParent<Enemy>()) continue;

            Vector2 point = hit.bounds.center;
            Vector2 toTarget = point - origin;
            float distance = toTarget.magnitude;
            if (distance < 0.01f) continue;

            float angle = Vector2.Angle(forward, toTarget);
            if (angle > aimAssistAngle) continue;
            if (Physics2D.Raycast(origin, toTarget / distance, distance, groundLayer)) continue;

            // Prefer targets that are both well aligned and close.
            float score = angle / aimAssistAngle + distance / Mathf.Max(0.01f, aimAssistRange);
            if (score < bestScore)
            {
                bestScore = score;
                target = point;
            }
        }

        return bestScore < float.MaxValue;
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
        if (!_gameplayInputEnabled)
        {
            _isGrounded = CheckGrounded();
            UpdateAnimator();
            return;
        }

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
                UpdateAnimator();
                return;
            }

            _rb.linearVelocityY = 0.0f;
            _rb.AddForce(Vector2.up * jumpForce, ForceMode2D.Impulse);
            _jumpRequested = false;
        }

        UpdateAnimator();
    }

}
