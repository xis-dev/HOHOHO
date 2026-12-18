using System;
using System.Collections;
using UnityEngine;


[RequireComponent(typeof(Collider2D))]
public class Shooter : MonoBehaviour
{
    [SerializeField] private float shotCooldown = 0.5f;
    [SerializeField] private Transform shotPoint;
    [SerializeField] private GameObject bulletPrefab;

    private bool _canShoot = true;
    private bool _shotCounter;
    private Quaternion _initialShotPointRotation;

    private void Awake()
    {
        if (shotPoint) _initialShotPointRotation = shotPoint.localRotation;
    }

    private void Start()
    {
        
        StartCoroutine(ShotCooldown());
    }

    private IEnumerator ShotCooldown()
    {
        while (true) 
        {
            if (_canShoot)
            {
                yield return null;
                continue;
            }
            
            yield return new WaitForSeconds(shotCooldown);
            _canShoot = true;
            Debug.Log("Shot cooldown over.");
        }
    }

    public void SetFacingDirection(bool facingLeft)
    {
        if (!shotPoint) return;

        Vector3 eulerAngles = _initialShotPointRotation.eulerAngles;
        if (facingLeft) eulerAngles.z = 180f - eulerAngles.z;
        shotPoint.localRotation = Quaternion.Euler(eulerAngles);
    }

    public void Shoot()
    {
        var obj = Instantiate(bulletPrefab, shotPoint.position, shotPoint.rotation);
        var cols = GetComponentsInChildren<Collider2D>();
        foreach (var col in cols)
        {
            Physics2D.IgnoreCollision(obj.GetComponent<Collider2D>(), col);
        }

        if (obj)
        {
            _canShoot = false;
        }
    }

    private void OnDestroy()
    {
        StopAllCoroutines();
    }
}