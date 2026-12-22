using UnityEngine;

/// <summary>
/// STATE pattern. Each creature is always in exactly one state:
///   Wandering, Foraging, Fleeing, Hunting, Starving or Dead.
/// Every state is its own class with Enter / Tick / Exit. Tick returns the next state.
/// The current state:
///   - tells MovementBehavior how to move (wander, forage near the seabed, flee, chase, stop)
///   - decides which daily behaviours may act (a fleeing fish cannot eat; a dead one does nothing)
/// </summary>
public class CreatureStateMachine : MonoBehaviour
{
    public static PopulationTracker Tracker;        // set by ReefkeeperBootstrap

    public const float FleeRadius = 3f;             // proposal: flee when a predator is within 3 units
    public const float SafeRadius = 4.5f;
    public const float HuntRadius = 6f;
    public const float ChaseSeconds = 3f;           // proposal: chase for at most 3 seconds
    public const float RestSeconds = 4f;
    const float ThinkInterval = 0.15f;

    // ---------------- the State classes ----------------

    public abstract class CreatureState
    {
        public abstract CreatureStateId Id { get; }
        public virtual void Enter(CreatureStateMachine m) { }
        public virtual void Exit(CreatureStateMachine m) { }
        public abstract CreatureState Tick(CreatureStateMachine m);
    }

    sealed class WanderingState : CreatureState
    {
        public override CreatureStateId Id => CreatureStateId.Wandering;
        public override void Enter(CreatureStateMachine m) => m.Move.SetMode(MoveMode.Wander);
        public override CreatureState Tick(CreatureStateMachine m)
        {
            if (m.IsFish)
            {
                if (m.FindThreat()) return Fleeing;
                if (m.Body.IsStarving) return Starving;
                if (m.Body.Hunger >= m.Body.Config.eatThreshold) return Foraging;
            }
            else
            {
                if (m.Body.IsStarving) return Starving;
                if (m.FindPrey()) return Hunting;
            }
            return this;
        }
    }

    sealed class ForagingState : CreatureState
    {
        public override CreatureStateId Id => CreatureStateId.Foraging;
        public override void Enter(CreatureStateMachine m) => m.Move.SetMode(MoveMode.Forage);
        public override CreatureState Tick(CreatureStateMachine m)
        {
            if (m.FindThreat()) return Fleeing;
            if (m.Body.IsStarving) return Starving;
            if (m.Body.Hunger < m.Body.Config.eatThreshold) return Wandering;
            return this;
        }
    }

    sealed class FleeingState : CreatureState
    {
        public override CreatureStateId Id => CreatureStateId.Fleeing;
        public override void Enter(CreatureStateMachine m) => m.Move.SetMode(MoveMode.Flee, m.Threat.transform);
        public override CreatureState Tick(CreatureStateMachine m)
        {
            bool safe = m.Threat == null || !m.Threat.IsAlive ||
                        (m.Threat.transform.position - m.transform.position).sqrMagnitude > SafeRadius * SafeRadius;
            if (!safe) return this;
            m.Threat = null;
            return m.Body.IsStarving ? Starving : Wandering;
        }
    }

    sealed class HuntingState : CreatureState
    {
        public override CreatureStateId Id => CreatureStateId.Hunting;
        public override void Enter(CreatureStateMachine m)
        {
            m.chaseEndTime = Time.time + ChaseSeconds;
            m.Move.SetMode(MoveMode.Chase, m.Target.transform);
        }
        public override void Exit(CreatureStateMachine m)
        {
            m.restUntil = Time.time + RestSeconds;
        }
        public override CreatureState Tick(CreatureStateMachine m)
        {
            if (Time.time < m.chaseEndTime && m.Target != null && m.Target.IsAlive) return this;
            return m.Body.IsStarving ? Starving : Wandering;
        }
    }

    sealed class StarvingState : CreatureState
    {
        public override CreatureStateId Id => CreatureStateId.Starving;
        public override void Enter(CreatureStateMachine m)
        {
            m.Move.SetMode(m.IsFish ? MoveMode.Forage : MoveMode.Wander);
            m.Move.speedMultiplier = 0.6f;
        }
        public override void Exit(CreatureStateMachine m) => m.Move.speedMultiplier = 1f;
        public override CreatureState Tick(CreatureStateMachine m)
        {
            if (m.IsFish && m.FindThreat()) return Fleeing;
            if (!m.IsFish && m.FindPrey()) return Hunting;
            if (!m.Body.IsStarving) return Wandering;
            return this;
        }
    }

    sealed class DeadState : CreatureState
    {
        public override CreatureStateId Id => CreatureStateId.Dead;
        public override void Enter(CreatureStateMachine m) => m.Move.SetMode(MoveMode.Idle);
        public override CreatureState Tick(CreatureStateMachine m) => this;
    }

    static readonly CreatureState Wandering = new WanderingState();
    static readonly CreatureState Foraging = new ForagingState();
    static readonly CreatureState Fleeing = new FleeingState();
    static readonly CreatureState Hunting = new HuntingState();
    static readonly CreatureState Starving = new StarvingState();
    static readonly CreatureState Dead = new DeadState();

    // ---------------- the machine ----------------

    public Creature Body { get; private set; }
    public MovementBehavior Move { get; private set; }
    public Creature Threat { get; private set; }
    public Creature Target { get; private set; }
    public CreatureStateId CurrentState => current != null ? current.Id : CreatureStateId.Wandering;

    CreatureState current;
    float nextThink, chaseEndTime, restUntil;

    bool IsFish => Body.Species == Species.SmallFish;

    void Awake()
    {
        Body = GetComponent<Creature>();
        Move = GetComponent<MovementBehavior>();
    }

    void OnEnable()
    {
        current = Wandering;
        Threat = null;
        Target = null;
        restUntil = 0f;
        nextThink = Time.time + Random.Range(0f, ThinkInterval);
        if (Move) { Move.speedMultiplier = 1f; Move.SetMode(MoveMode.Wander); }
    }

    void Update()
    {
        if (Body == null || Body.Config == null || !Body.IsAlive) return;
        if (Time.time < nextThink) return;
        nextThink = Time.time + ThinkInterval;
        ChangeState(current.Tick(this));
    }

    void ChangeState(CreatureState next)
    {
        if (next == null || next == current) return;
        current.Exit(this);
        current = next;
        current.Enter(this);
    }

    public void OnDied() => ChangeState(Dead);

    /// <summary>Which daily behaviours are allowed in the current state.</summary>
    public bool Allows(IDailyBehavior behavior)
    {
        if (current == Dead) return false;
        if (behavior is EatBehavior && current == Fleeing) return false;   // too busy running away to eat
        return true;
    }

    // ---------------- sensing ----------------

    bool FindThreat()
    {
        Threat = FindNearest(Species.Predator, FleeRadius);
        return Threat != null;
    }

    bool FindPrey()
    {
        if (Time.time < restUntil || Body.Hunger < Body.Config.eatThreshold) return false;
        Target = FindNearest(Species.SmallFish, HuntRadius);
        return Target != null;
    }

    Creature FindNearest(Species species, float radius)
    {
        if (Tracker == null) return null;
        Creature best = null;
        float bestSq = radius * radius;
        Vector3 pos = transform.position;
        var list = Tracker.Living;
        for (int i = 0; i < list.Count; i++)
        {
            var c = list[i];
            if (c == Body || c.Species != species || !c.IsAlive) continue;
            float d = (c.transform.position - pos).sqrMagnitude;
            if (d < bestSq) { bestSq = d; best = c; }
        }
        return best;
    }

    public int CountNearby(Species species, float radius)
    {
        if (Tracker == null) return 0;
        int n = 0;
        float r2 = radius * radius;
        Vector3 pos = transform.position;
        var list = Tracker.Living;
        for (int i = 0; i < list.Count; i++)
        {
            var c = list[i];
            if (c != Body && c.Species == species && c.IsAlive && (c.transform.position - pos).sqrMagnitude <= r2) n++;
        }
        return n;
    }
}
