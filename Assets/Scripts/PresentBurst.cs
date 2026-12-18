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

    private float _destroyTimerPadding = 0.5f;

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
                rb.simulated = false;
                rb.linearVelocity = dir * Random.Range(speedRange.x, speedRange.y);
                rb.angularVelocity = Random.Range(-maxSpin, maxSpin);
            }

            if (obj.TryGetComponent(out Pickup pickup))
            {
                pickup.Pickable = spawnPickable;
            }

            if (despawnAfter > 0.0f && !spawnPickable)
            {
                Destroy(obj, despawnAfter + _destroyTimerPadding); 
                StartCoroutine(FadeAndDestroy(obj, despawnAfter));
            }
        }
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
