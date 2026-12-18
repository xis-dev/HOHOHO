using System;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class PickupComponent : MonoBehaviour
{
    private readonly HashSet<Pickup> _activePickups = new HashSet<Pickup>();

    public event Action<Pickup> OnPicked = delegate { };

    private void Awake()
    {
        GetComponent<Collider2D>().isTrigger = true;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        
        var pickup = other.GetComponentInParent<Pickup>();
        if (!pickup || !_activePickups.Add(pickup)) return;

        pickup.OnPicked += HandlePicked;
        if (!pickup.Pick(gameObject))
        {
            pickup.OnPicked -= HandlePicked;
            _activePickups.Remove(pickup);
        }
    }

    private void HandlePicked(Pickup pickup)
    {
        pickup.OnPicked -= HandlePicked;
        _activePickups.Remove(pickup);
        OnPicked.Invoke(pickup);
    }

    private void OnDestroy()
    {
        foreach (var pickup in _activePickups)
        {
            if (pickup) pickup.OnPicked -= HandlePicked;
        }
    }
}