using System;
using System.Collections;
using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class Pickup : MonoBehaviour
{
    [SerializeField, Min(0f)] private float pickupSpeed = 8f;
    [SerializeField, Min(0f)] private float pickupRadiusTolerance = 1.0f;
    [SerializeField] private bool pickable = true;
    [SerializeField] public Sprite sprite;

    private Collider2D[] _colliders;
    private Rigidbody2D _rigidbody;
    private Transform _picker;
    private bool _isBeingPickedUp;
    private bool _hasBeenPickedUp;

    private bool destroyed = false;

    private const float DestroyTimerPadding = 0.5f;
    public bool Pickable
    {
        get => pickable;
        set => pickable = value;
    }
    public event Action<Pickup> OnPicked = delegate { };

    private void Awake()
    {
        _colliders = GetComponentsInChildren<Collider2D>();
        _rigidbody = GetComponent<Rigidbody2D>();

        sprite = GetComponent<SpriteRenderer>().sprite;
    }

    public bool Pick(GameObject picker, bool pickInstantly = false)
    {
        if (!pickable || !picker || _isBeingPickedUp || _hasBeenPickedUp) return false;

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

    public void DestroyAfter(float time)
    {
        if (destroyed) return;
        destroyed = true;
        foreach (var col in _colliders)
        {
            col.enabled = false;
        }
        StartCoroutine(FadeAndDestroy(gameObject, time));
    }
    
    private IEnumerator FadeAndDestroy(GameObject obj, float lifetime)
    {
        float fade = Mathf.Min(0.3f, lifetime);
        yield return new WaitForSeconds(lifetime - fade);
        if (!obj) yield break;

        SpriteRenderer[] sprites = obj.GetComponentsInChildren<SpriteRenderer>();
        for (float t = 0f; t < fade; t += Time.deltaTime)
        {
            if (!obj) yield break;
            float alpha = 1f - t / fade;
            foreach (SpriteRenderer s in sprites)
            {
                if (!s) continue;
                Color c = s.color;
                c.a = alpha;
                s.color = c;
            }
            yield return null;
        }

        if (obj) Destroy(obj);
    }
}
