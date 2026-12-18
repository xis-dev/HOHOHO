
using System;
using System.Collections;
using UnityEngine;

[RequireComponent(typeof(Health), typeof(SpriteRenderer), typeof(CollisionDamageSource))]
public class Enemy : MonoBehaviour
{
    [SerializeField] private float moveSpeed;
    [SerializeField] private Transform lookAheadPos;
    private Health _health;
    private SpriteRenderer _sr;
    private CollisionDamageSource _collisionDmgSrc;


    private void Awake()
    {
        _health = GetComponent<Health>();
        _sr = GetComponent<SpriteRenderer>();
        _collisionDmgSrc = GetComponent<CollisionDamageSource>();
        
        _health.OnDeath += OnDeath;
        _health.OnDamaged += TakeDamage;
    }

    private void TakeDamage(float dmg)
    {
        var color = Vector3.Lerp(new Vector3(0, 1, 0), new Vector3(1, 0, 0), _health.CurrentHealth / _health.MaxHealth);
        _sr.color = new Color(color.x, color.y, color.z);
    }
    private void OnDeath()
    {
        Destroy(gameObject);
    }
    

}