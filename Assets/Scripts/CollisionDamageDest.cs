using System;
using System.Collections;
using Unity.VisualScripting;
using UnityEngine;

[RequireComponent(typeof(Health))]
public class CollisionDamageDest: MonoBehaviour
{
    [SerializeField] private float invulnOnDamaged = 0.5f;
    [SerializeField] private LayerMask damageLayers;

    private Health _health;
    public event Action<float, Collider2D> OnDamaged = delegate { };
    public event Action<bool> OnInvulnerabilityChanged = delegate { };

    private bool _canTakeDamage = true;

    private void Awake()
    {
        _health = GetComponent<Health>();
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        // Mask contains at least this current layer
        if (!_canTakeDamage) return;
        if ((damageLayers & (1 << other.gameObject.layer)) != 0)
        {
            var dmgSource = other.GetComponentInParent<CollisionDamageSource>();
            OnDamaged.Invoke(dmgSource.Damage(_health), other);
            StartCoroutine(DamageCooldown());
        }
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        OnTriggerEnter2D(other);
    }

    private IEnumerator DamageCooldown()
    {
        _canTakeDamage = false;
        OnInvulnerabilityChanged.Invoke(true);
        yield return new WaitForSeconds(invulnOnDamaged);
        _canTakeDamage = true;
        OnInvulnerabilityChanged.Invoke(false);
    }
}