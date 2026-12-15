using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Serialization;

public class Health : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    [SerializeField] private float startHealth;
    
    public event Action<float> OnHealthChanged = delegate { };
    public event Action OnDeath = delegate { };
    public event Action<float> OnDamaged = delegate { };

    private float _currentHealth;
    public float CurrentHealth
    {
        get => _currentHealth;
        private set => _currentHealth = Mathf.Clamp(value, 0, _maxHealth);
    }

    private float _maxHealth;
    public float MaxHealth
    {
        get => _maxHealth;
        private set => _maxHealth = value;
    }


    private void Awake()
    {
        MaxHealth = startHealth;
        CurrentHealth = startHealth;
        
    }

    private void Start()
    {
        DealDamage(50.0f);
    }


    public void DealDamage(float amount)
    {
        CurrentHealth -= amount; 
        OnDamaged.Invoke(amount);
        Debug.LogFormat("I took {0} damage, now at: {1},", amount, CurrentHealth);
        if (_currentHealth <= 0)
        {
            OnDeath.Invoke();
        }
    }
}
