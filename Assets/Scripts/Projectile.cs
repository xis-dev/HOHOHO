using UnityEngine;

public class Projectile : MonoBehaviour
{
    
    [SerializeField] private float speed = 10.0f;
    [SerializeField] private float damage = 1.0f;
    [SerializeField] private float lifetime;
    
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        GetComponent<Rigidbody2D>().linearVelocity = transform.right * speed;
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        Debug.Log(other.gameObject.name);
        Health health = other.gameObject.GetComponent<Health>();
        if (health)
        {
            health.DealDamageMaxHp(damage);
        }
        
        Destroy(gameObject);
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
