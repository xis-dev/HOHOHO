using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Serialization;

public class Health : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    [SerializeField] private float startHealth;
    
    public event Action OnDeath = delegate { };
    public event Action<float> OnDamaged = delegate { };
    
    // Called once health is changed by anything(healing, set, damage...)
    // Broadcasts current and max health
    public event Action<float, float> OnHealthChanged = delegate { };
    

    private float _currentHealth;
    private bool _isDead;
    public float CurrentHealth
    {
        get => _currentHealth;
        private set => _currentHealth = Mathf.Clamp(value, 0, _maxHealth);
    }

    private float _maxHealth;
    public float MaxHealth
    {
        get => _maxHealth;
        private set
        {
            _maxHealth = Mathf.Max(0, value);
            CurrentHealth = _currentHealth;
        }
    }


    private void Awake()
    {
        MaxHealth = startHealth;
        CurrentHealth = startHealth;
        
    }
    

    public void DealDamage(float amount)
    {
        if (_isDead) return;

        CurrentHealth -= amount; 
        OnDamaged.Invoke(amount);
        if (_currentHealth <= 0 && !_isDead)
        {
            _isDead = true;
            OnDeath.Invoke();
        }
        OnHealthChanged.Invoke(CurrentHealth, MaxHealth);
    }

    public void DealDamageMaxHp(float amount)
    {
        MaxHealth -= amount;
        Debug.Log(amount);
        DealDamage(amount);
    }

    public void HealMaxHp(float amount)
    {
        MaxHealth += amount;
        CurrentHealth += amount;
        
        OnHealthChanged.Invoke(CurrentHealth, MaxHealth);
    }

    public void SetHealth(float maxHealth)
    {
        MaxHealth = maxHealth;
        OnHealthChanged.Invoke(CurrentHealth, MaxHealth);
    }

    public void RestoreToFull()
    {
        CurrentHealth = MaxHealth;
        _isDead = false;
        OnHealthChanged.Invoke(CurrentHealth, MaxHealth);
    }
}
