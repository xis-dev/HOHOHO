using System.Collections;
using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class Shooter : MonoBehaviour
{
    [SerializeField, Min(0f)] private float shotCooldown = 0.5f;
    [SerializeField] private Transform shotPoint;
    [SerializeField] private GameObject bulletPrefab;
    [SerializeField] private LayerMask projectileTargetLayers;
    [SerializeField] private float projectileDamageOverride = -1f;

    private bool _canShoot = true;
    private Quaternion _initialShotPointRotation;
    private Vector3 _initialShotPointPosition;

    private void Awake()
    {
        if (!shotPoint) return;
        _initialShotPointRotation = shotPoint.localRotation;
        _initialShotPointPosition = shotPoint.localPosition;
    }

    private IEnumerator ShotCooldown()
    {
        yield return new WaitForSeconds(shotCooldown);
        _canShoot = true;
    }

    public void SetFacingDirection(bool facingLeft)
    {
        if (!shotPoint) return;

        Vector3 eulerAngles = _initialShotPointRotation.eulerAngles;
        if (facingLeft) eulerAngles.z = 180f - eulerAngles.z;
        shotPoint.localRotation = Quaternion.Euler(eulerAngles);

        Vector3 localPosition = _initialShotPointPosition;
        localPosition.x = Mathf.Abs(localPosition.x) * (facingLeft ? -1f : 1f);
        shotPoint.localPosition = localPosition;
    }

    public void ShootAt(Vector2 targetPosition)
    {
        if (!shotPoint)
        {
            Debug.LogError("[Shooter] Shot point is not assigned.", this);
            return;
        }

        Vector2 direction = targetPosition - (Vector2)shotPoint.position;
        if (direction.sqrMagnitude <= 0.0001f) return;

        SetFacingDirection(direction.x < 0f);
        direction = targetPosition - (Vector2)shotPoint.position;
        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        shotPoint.rotation = Quaternion.Euler(0f, 0f, angle);
        Shoot(projectileDamageOverride);
    }

    public void ShootOverrideSpriteAt(Vector2 target, Sprite sprite)
    {
        if (sprite)
        {
            bulletPrefab.GetComponent<SpriteRenderer>().sprite = sprite;
        }
        ShootAt(target);
    }

    public void Shoot()
    {
        Shoot(projectileDamageOverride);
    }

    public void ShootOverrideSprite(Sprite sprite)
    {
        if (sprite)
        {
            bulletPrefab.GetComponent<SpriteRenderer>().sprite = sprite;
        }
        Shoot(projectileDamageOverride);
    }

    private void Shoot(float damageOverride)
    {
        if (!_canShoot) return;
        if (projectileTargetLayers.value == 0)
        {
            Debug.LogError("[Shooter] Projectile target layers are not assigned.", this);
            return;
        }
        

        if (!shotPoint)
        {
            Debug.LogError("[Shooter] Shot point is not assigned.", this);
            return;
        }

        if (!bulletPrefab)
        {
            Debug.LogError("[Shooter] Projectile prefab is not assigned.", this);
            return;
        }

        GameObject projectile = Instantiate(bulletPrefab, shotPoint.position, shotPoint.rotation);
        Collider2D projectileCollider = projectile.GetComponent<Collider2D>();
        if (!projectileCollider)
        {
            Debug.LogError("[Shooter] Projectile prefab has no Collider2D.", projectile);
            Destroy(projectile);
            return;
        }

        Projectile projectileComponent = projectile.GetComponent<Projectile>();
        if (!projectileComponent)
        {
            Debug.LogError("[Shooter] Projectile prefab has no Projectile component.", projectile);
            Destroy(projectile);
            return;
        }

        projectileComponent.SetTargetLayers(projectileTargetLayers);
        if (damageOverride >= 0f)
        {
            projectileComponent.SetDamage(damageOverride);
        }

        foreach (Collider2D ownCollider in GetComponentsInChildren<Collider2D>())
        {
            Physics2D.IgnoreCollision(projectileCollider, ownCollider);
        }

        _canShoot = false;
        StartCoroutine(ShotCooldown());
    }

    private void OnDestroy()
    {
        StopAllCoroutines();
    }
}