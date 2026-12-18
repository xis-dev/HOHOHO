using UnityEngine;

public class Projectile : MonoBehaviour
{
    
    [SerializeField] private float speed = 10.0f;
    [SerializeField] private float damage = 1.0f;
    [SerializeField, Min(0.01f)] private float lifetime = 5.0f;
    
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        GetComponent<Rigidbody2D>().linearVelocity = transform.right * speed;
        Destroy(gameObject, lifetime);
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        Health health = other.gameObject.GetComponent<Health>();
        if (health)
        {
            health.DealDamage(damage);
        }
        
        Destroy(gameObject);
    }

    public void SetDamage(float amount)
    {
        damage = Mathf.Max(0f, amount);
    }
}
