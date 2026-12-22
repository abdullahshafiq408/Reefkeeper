using UnityEngine;

/// <summary>
/// A pooled visual effect (bubble or death effect): drifts, fades out, then returns itself to the pool.
/// </summary>
public class FadeEffect : MonoBehaviour
{
    SpriteRenderer sr;
    ObjectPool pool;
    Vector2 velocity;
    float life, age, wobble, phase;
    Color baseColor;

    void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
    }

    public void Play(ObjectPool p, Vector2 vel, float lifetime, Color color, float scale, float wobbleAmount)
    {
        pool = p;
        velocity = vel;
        life = Mathf.Max(0.05f, lifetime);
        age = 0f;
        wobble = wobbleAmount;
        phase = Random.value * 6f;
        baseColor = color;
        if (sr) sr.color = color;
        transform.localScale = Vector3.one * scale;
    }

    void Update()
    {
        age += Time.deltaTime;
        if (age >= life || transform.position.y > ReefScenery.WorldRect.yMax - 0.1f)
        {
            if (pool) pool.Return(gameObject); else gameObject.SetActive(false);
            return;
        }
        var p = transform.position + (Vector3)(velocity * Time.deltaTime);
        p.x += Mathf.Sin(age * 4f + phase) * wobble * Time.deltaTime;
        transform.position = p;

        if (sr)
        {
            var c = baseColor;
            c.a = baseColor.a * (1f - age / life);
            sr.color = c;
        }
    }
}

/// <summary>Makes seaweed sway gently.</summary>
public class Sway : MonoBehaviour
{
    float phase, speed, amount;

    void Awake()
    {
        phase = Random.value * 10f;
        speed = Random.Range(0.8f, 1.4f);
        amount = Random.Range(4f, 8f);
    }

    void Update()
    {
        transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Sin(Time.time * speed + phase) * amount);
    }
}
