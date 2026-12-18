using UnityEngine;

public class PlayableArea : MonoBehaviour
{
    [SerializeField] private Collider2D areaBounds;

    public Collider2D AreaBounds => areaBounds;

    public bool Contains(Vector2 position)
    {
        return areaBounds && areaBounds.OverlapPoint(position);
    }
}