using UnityEngine;

public class Projectile : MonoBehaviour
{
    
    [SerializeField] private float speed = 10.0f;
    [SerializeField] private float damage = 1.0f;
    [SerializeField, Min(0.01f)] private float lifetime = 5.0f;
    private LayerMask _targetLayers;

    
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        GetComponent<Rigidbody2D>().linearVelocity = transform.right * speed;
        Destroy(gameObject, lifetime);
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if ((_targetLayers & (1 << other.gameObject.layer)) == 0) return;
        Health health = other.GetComponentInParent<Health>();
        if (health)
        {
            if ((_targetLayers.value & (1 << health.gameObject.layer)) == 0) return;
            health.DealDamage(damage);
        }
        
        Destroy(gameObject);
    }

    public void SetTargetLayers(LayerMask targetLayers)
    {
        _targetLayers = targetLayers;
    }

    public void SetDamage(float amount)
    {
        damage = Mathf.Max(0f, amount);
    }
}
