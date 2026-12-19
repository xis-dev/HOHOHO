using System.Collections;
using UnityEngine;

public class PresentBurst : MonoBehaviour
{
    [SerializeField] private GameObject presentPrefab;
    [SerializeField] private bool spawnPickable = true;
    [SerializeField, Min(0)] private int count = 1;            // used by Spawn() with no argument
    [SerializeField, Min(1)] private int maxPerBurst = 8;      // cap so a one-shot trap doesn't spawn 50
    [SerializeField] private Transform spawnPoint;             // defaults to this transform
    [SerializeField] private Vector2 speedRange = new Vector2(3f, 6f);
    [SerializeField, Range(0f, 90f)] private float spreadAngle = 50f; // degrees either side of straight up
    [SerializeField] private float maxSpin = 360f;             // degrees per second
    // Only works if spawn pickable is false
    [SerializeField, Min(0f)] private float despawnAfter = 0f;


    public void Spawn()
    {
        Spawn(count);
    }

    public void Spawn(int amount)
    {
        if (!presentPrefab)
        {
            Debug.LogError("[PresentBurst] Present prefab is not assigned.", this);
            return;
        }

        amount = Mathf.Min(amount, maxPerBurst);
        Vector3 origin = spawnPoint ? spawnPoint.position : transform.position;

        for (int i = 0; i < amount; i++)
        {
            float angle = Random.Range(-spreadAngle, spreadAngle);
            Vector2 dir = Quaternion.Euler(0f, 0f, angle) * Vector2.up;

            GameObject obj = Instantiate(presentPrefab, origin, Quaternion.identity);
            if (obj.TryGetComponent(out Rigidbody2D rb))
            {
                rb.bodyType = RigidbodyType2D.Kinematic;
                rb.linearVelocity = dir * Random.Range(speedRange.x, speedRange.y);
                rb.angularVelocity = Random.Range(-maxSpin, maxSpin);
            }

            if (obj.TryGetComponent(out Pickup pickup))
            {
                pickup.Pickable = spawnPickable;
            }

        }
    }

}
