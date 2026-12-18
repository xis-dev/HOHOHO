using System;
using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class Pickup : MonoBehaviour
{
    [SerializeField, Min(0f)] private float pickupSpeed = 8f;
    [SerializeField, Min(0f)] private float pickupRadiusTolerance = 1.0f;

    private bool _pickable = true;
    private Collider2D[] _colliders;
    private Rigidbody2D _rigidbody;
    private Transform _picker;
    private bool _isBeingPickedUp;
    private bool _hasBeenPickedUp;

    public bool Pickable
    {
        get => _pickable;
        set => _pickable = value;
    }
    public event Action<Pickup> OnPicked = delegate { };

    private void Awake()
    {
        _colliders = GetComponentsInChildren<Collider2D>();
        _rigidbody = GetComponent<Rigidbody2D>();
    }

    public bool Pick(GameObject picker, bool pickInstantly = false)
    {
        if (!_pickable || !picker || _isBeingPickedUp || _hasBeenPickedUp) return false;

        _isBeingPickedUp = true;
        _picker = picker.transform;
        foreach (var pickupCollider in _colliders)
        {
            pickupCollider.enabled = false;
        }

        if (_rigidbody)
        {
            _rigidbody.simulated = false;
        }

        if (pickInstantly) CompletePick();
        return true;
    }

    private void Update()
    {
        if (!_isBeingPickedUp) return;
        if (!_picker)
        {
            Destroy(gameObject);
            return;
        }

        transform.position = Vector3.MoveTowards(
            transform.position,
            _picker.position,
            pickupSpeed * Time.deltaTime);

        float tolerance = Mathf.Max(0f, pickupRadiusTolerance);
        if ((transform.position - _picker.position).sqrMagnitude <= tolerance * tolerance)
        {
            CompletePick();
        }
    }

    private void CompletePick()
    {
        if (_hasBeenPickedUp) return;

        _hasBeenPickedUp = true;
        Destroy(gameObject);
        OnPicked.Invoke(this);
    }
}
