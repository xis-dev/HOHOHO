using System.Collections;
using UnityEngine;

public class Reindeer : Enemy
{

    private enum State { Patrol, Windup, Charge, Recover }

    [SerializeField, Min(0f)] private float chargeSpeed = 9f;
    [SerializeField, Min(0.05f)] private float telegraphDuration = 0.5f;
    [SerializeField, Min(0.05f)] private float maxChargeDuration = 1.2f;
    [SerializeField, Min(0f)] private float recoverDuration = 0.9f;   // the window where it's easy to shoot
    [SerializeField, Min(0f)] private float ramCooldown = 1.5f;
    [SerializeField] private bool chargeOffLedges = false;
    [SerializeField] private Color telegraphColor = Color.white;
    
    [SerializeField, Min(0f)] private float maxHeightDifference = 0.75f;

    private State _state = State.Patrol;
    private Coroutine _ram;
    private float _nextRamTime;
    
    private Animator _animator;
    private static readonly int IsRushing = Animator.StringToHash("isRushing");
    private static readonly int IsWalking = Animator.StringToHash("isWalking");
    
    protected override bool CanTurn => _state == State.Patrol;

    private void OnDisable() => CancelRam();

    protected override void Awake()
    {
        base.Awake();
        _animator = GetComponent<Animator>();
    }

    protected override void Think(PlayerCharacter player)
    {
        if (_state != State.Patrol || Time.time < _nextRamTime || 
            !CanSee(player) || !OnSameLevel(player)) return;
        _ram = StartCoroutine(RamRoutine(player));
    }
    
    private bool OnSameLevel(PlayerCharacter player)
    {
        if (!player.TryGetComponent(out Collider2D col)) return false;
        return Mathf.Abs(col.bounds.min.y - bodyCollider.bounds.min.y) <= maxHeightDifference;
    }

    protected override void Move()
    {
        switch (_state)
        {
            case State.Patrol: 
                base.Move(); 
                _animator.SetBool(IsWalking, true);
                _animator.SetBool(IsRushing, false);
                break;
            case State.Charge: 
                rb.linearVelocityX = Facing * chargeSpeed; 
                _animator.SetBool(IsRushing, true);
                break;
            default:           
                rb.linearVelocityX = 0f; 
                _animator.SetBool(IsWalking, false);
                _animator.SetBool(IsRushing, true);
                break;
        }
    }

    protected override void OnBecameActive() => _nextRamTime = Time.time + ramCooldown;
    protected override void OnBecameInactive() => CancelRam();

    private IEnumerator RamRoutine(PlayerCharacter player)
    {
        // Stop, turn to player then flash
        _state = State.Windup;
        FaceToward(player.transform.position.x);
        yield return FlashTint(telegraphDuration, telegraphColor);

        // Charge in a locked direction until wall, ledge or timeout
        _state = State.Charge;
        _animator.SetBool(IsRushing, true);
        float t = 0f;
        while (t < maxChargeDuration && !HasWallAhead() && (chargeOffLedges || !LedgeAhead()))
        {
            t += Time.fixedDeltaTime;
            yield return new WaitForFixedUpdate();
        }

        // Recover: stands still, can be vulnerable
        _state = State.Recover;
        yield return new WaitForSeconds(recoverDuration);

        _state = State.Patrol;
        _animator.SetBool(IsRushing, false);
        _nextRamTime = Time.time + ramCooldown;
        _ram = null;
    }

    private bool LedgeAhead() => HasGroundUnderfoot() && !HasGroundAhead();

    private void CancelRam()
    {
        if (_ram != null) StopCoroutine(_ram);
        _ram = null;
        _state = State.Patrol;
        RestoreColor();
    }
}
