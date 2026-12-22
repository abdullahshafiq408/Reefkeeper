using UnityEngine;

/// <summary>
/// Visual movement only (the simulation happens in the daily tick).
/// CreatureStateMachine decides the mode:
///   Wander  - swim to random points (fish 2.0, predators 2.2 units/s)
///   Forage  - swim to random points near the seabed, where the algae grows
///   Flee    - swim away from a predator (fish 2.8 units/s)
///   Chase   - swim at a fish (predators 3.0 units/s, at most 3 s)
///   Idle    - stop
/// </summary>
public class MovementBehavior : MonoBehaviour
{
    public MoveMode Mode { get; private set; } = MoveMode.Wander;
    [HideInInspector] public float speedMultiplier = 1f;

    Creature self;
    SpriteRenderer sprite;
    Transform target;
    Vector3 wanderPoint;
    float bobPhase;

    void Awake()
    {
        self = GetComponent<Creature>();
        sprite = GetComponent<SpriteRenderer>();
        bobPhase = Random.value * 10f;
    }

    void OnEnable()
    {
        Mode = MoveMode.Wander;
        target = null;
        speedMultiplier = 1f;
        wanderPoint = PickPoint(false);
    }

    public void SetMode(MoveMode mode, Transform newTarget = null)
    {
        bool changed = mode != Mode;
        Mode = mode;
        target = newTarget;
        if (changed && (mode == MoveMode.Wander || mode == MoveMode.Forage)) wanderPoint = PickPoint(mode == MoveMode.Forage);
    }

    static Vector3 PickPoint(bool nearSeabed)
    {
        Rect a = SpawnFactory.ReefArea;
        float y = nearSeabed ? Random.Range(a.yMin, a.yMin + 1.6f) : Random.Range(a.yMin, a.yMax);
        return new Vector3(Random.Range(a.xMin, a.xMax), y, 0f);
    }

    void Update()
    {
        if (self == null || self.Config == null || !self.IsAlive || Mode == MoveMode.Idle) return;

        bool targetGone = target == null || !target.gameObject.activeInHierarchy;
        if ((Mode == MoveMode.Flee || Mode == MoveMode.Chase) && targetGone) SetMode(MoveMode.Wander);

        Vector3 pos = transform.position;
        Vector3 dest;
        float speed;

        switch (Mode)
        {
            case MoveMode.Flee:
                Vector3 away = pos - target.position;
                if (away.sqrMagnitude < 0.0001f) away = Random.insideUnitCircle;
                dest = pos + away.normalized * 2f;
                speed = self.Config.fastSpeed;
                break;

            case MoveMode.Chase:
                dest = target.position;
                speed = self.Config.fastSpeed;
                break;

            default:
                if ((pos - wanderPoint).sqrMagnitude < 0.05f) wanderPoint = PickPoint(Mode == MoveMode.Forage);
                dest = wanderPoint;
                speed = self.Config.wanderSpeed;
                break;
        }

        Vector3 next = Vector3.MoveTowards(pos, dest, speed * speedMultiplier * Time.deltaTime);
        next.y += Mathf.Sin(Time.time * 2f + bobPhase) * 0.003f;   // gentle bobbing

        Rect area = SpawnFactory.ReefArea;
        next.x = Mathf.Clamp(next.x, area.xMin, area.xMax);
        next.y = Mathf.Clamp(next.y, area.yMin, area.yMax);
        next.z = 0f;

        // the fish drawing faces RIGHT, so flip it when swimming left
        if (sprite && Mathf.Abs(next.x - pos.x) > 0.0005f) sprite.flipX = next.x < pos.x;

        transform.position = next;
    }
}
