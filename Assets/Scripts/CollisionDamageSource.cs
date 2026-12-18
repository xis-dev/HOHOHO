using System.Collections;
using UnityEngine;

public class CollisionDamageSource : MonoBehaviour
{
    [SerializeField] private float damage = 1.0f;
    [SerializeField] private float cooldownOnHit;

    private bool _canDamage = true;
    public virtual float Damage(Health health)
    {
        if (!_canDamage) return 0.0f;
        health.DealDamageMaxHp(damage);
        if (cooldownOnHit > 0.0f) StartCoroutine(DamageCooldown());
        return damage;
    }

    private IEnumerator DamageCooldown()
    {
        _canDamage = false;
        yield return new WaitForSeconds(cooldownOnHit);
        _canDamage = true;
    }
}