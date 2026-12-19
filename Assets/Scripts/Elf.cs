using System.Collections;
using UnityEngine;

[RequireComponent(typeof(Shooter))]
public class Elf : Enemy
{

    public enum Mode { Patrol, Stationary }

    [Header("Elf")]
    [SerializeField] private Mode mode = Mode.Patrol;
    [SerializeField, Min(0.1f)] private float minAttackInterval = 1.6f;
    [SerializeField, Min(0.1f)] private float maxAttackInterval = 2.6f;
    [SerializeField, Min(0f)] private float windupDuration = 0.45f;
    [SerializeField] private Color windupColor = Color.white;

    private Shooter _shooter;
    private Coroutine _windup;
    private bool _winding;
    private float _nextShotTime;

    private Animator _animator;
    private static readonly int ShotPerformed = Animator.StringToHash("shotPerformed");
    private static readonly int IsWalking = Animator.StringToHash("isWalking");

    protected override bool CanTurn => mode == Mode.Patrol && !_winding;

    protected override void Awake()
    {
        base.Awake();
        _shooter = GetComponent<Shooter>();
        _shooter.SetFacingDirection(Facing < 0);
        _animator = GetComponent<Animator>();
    }

    private void OnValidate() => maxAttackInterval = Mathf.Max(maxAttackInterval, minAttackInterval);
    private void OnDisable() => CancelWindup();

    protected override void Think(PlayerCharacter player)
    {
        if (_winding || Time.time < _nextShotTime || !CanSee(player)) return;
        _windup = StartCoroutine(WindupAndShoot(player));
    }

    protected override void Move()
    {
        if (_winding || mode == Mode.Stationary)
        {
            rb.linearVelocityX = 0f;
            _animator.SetBool(IsWalking, false);
        } 
        else
        {
            base.Move();
            _animator.SetBool(IsWalking, true);
        }
    }

    protected override void OnBecameActive() => _nextShotTime = Time.time + RandomCooldown();
    protected override void OnBecameInactive() => CancelWindup();

    protected override void OnHurt(float dmg)
    {
        CancelWindup();
        _nextShotTime = Time.time + RandomCooldown();
    }

    private IEnumerator WindupAndShoot(PlayerCharacter player)
    {
        _winding = true;
        yield return FlashTint(windupDuration, windupColor);

        bool fired = false;
        if (player && CanSee(player))
        {
            _shooter.ShootAt(AimPoint(player));
            _animator.SetTrigger(ShotPerformed);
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
        if (_winding) RestoreColor();
        _winding = false;
    }

    private float RandomCooldown() => Random.Range(minAttackInterval, maxAttackInterval);
}
