using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// Basic data for every animal: species, hunger (0-100), age and breeding cooldown.
/// Daily rules run in this order: age -> hunger -> behaviours (eat/hunt/breed) -> death checks.
/// Clicking a creature opens the "why" tooltip.
/// </summary>
public class Creature : MonoBehaviour, IPointerClickHandler
{
    public const float StarvingHunger = 80f;

    public SpeciesConfig Config { get; private set; }
    public Species Species => Config ? Config.species : Species.SmallFish;
    public float Hunger { get; private set; }
    public int AgeDays { get; private set; }
    public int BreedCooldown { get; set; }
    public bool IsAlive { get; private set; }
    public bool IsStarving => Hunger >= StarvingHunger;
    public DeathCause LastDeathCause { get; private set; }
    public CreatureStateMachine StateMachine { get; private set; }

    PopulationTracker tracker;
    ObjectPool pool;
    SpawnFactory factory;
    IDailyBehavior[] behaviors;
    SpriteRenderer sprite;
    GameObject selectionRing;
    int bornOnTick;

    void Awake()
    {
        behaviors = GetComponents<IDailyBehavior>();
        StateMachine = GetComponent<CreatureStateMachine>();
        sprite = GetComponent<SpriteRenderer>();
        var ring = transform.Find("SelectionRing");
        if (ring) selectionRing = ring.gameObject;
    }

    public void Init(SpeciesConfig cfg, float hunger, int ageDays, PopulationTracker t, ObjectPool p, SpawnFactory f)
    {
        Config = cfg;
        Hunger = hunger;
        AgeDays = ageDays;
        BreedCooldown = 0;
        tracker = t;
        pool = p;
        factory = f;
        IsAlive = true;
        bornOnTick = t.CurrentTick;   // babies born during a tick are not processed in that same tick
        SetSelected(false);
        UpdateLook();
        tracker.Register(this);
    }

    public void ApplyDailyRules(SimContext ctx)
    {
        if (!IsAlive || bornOnTick == ctx.Tick) return;

        AgeDays++;
        if (BreedCooldown > 0) BreedCooldown--;
        Hunger = Mathf.Min(100f, Hunger + Config.hungerPerDay);

        foreach (var b in behaviors)
        {
            // State pattern: the current state decides which behaviours may act.
            if (StateMachine && !StateMachine.Allows(b)) continue;
            b.OnDayTick(this, ctx);
            if (!IsAlive) return;
        }

        if (Hunger >= 100f) { Die(DeathCause.Starved); return; }
        if (Random.value < Config.naturalDeathRate) { Die(DeathCause.Natural); return; }
        if (Species == Species.SmallFish && Random.value < ctx.Environment.ExtraFishDeathRate)
        {
            Die(DeathCause.Pollution);
            return;
        }
        UpdateLook();
    }

    public void Feed(float hungerRelief)
    {
        Hunger = Mathf.Max(0f, Hunger - hungerRelief);
        UpdateLook();
    }

    /// <summary>Starving creatures look grey and washed out.</summary>
    public void UpdateLook()
    {
        if (!sprite || !Config) return;
        sprite.color = IsStarving ? Color.Lerp(Config.color, new Color(0.5f, 0.5f, 0.5f), 0.55f) : Config.color;
    }

    public void SetSelected(bool on)
    {
        if (selectionRing) selectionRing.SetActive(on);
    }

    public void Die(DeathCause cause)
    {
        if (!IsAlive) return;
        IsAlive = false;
        LastDeathCause = cause;
        if (StateMachine) StateMachine.OnDied();
        tracker.ReportDeath(this, cause);
        if (factory && sprite) factory.SpawnDeathEffect(transform.position, sprite.sprite, sprite.color, transform.localScale.x, sprite.flipX);
        EventBus.RaiseCreatureDied(this, cause);
        SetSelected(false);
        pool.Return(gameObject);
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (IsAlive && WhyTooltip.Instance) WhyTooltip.Instance.ShowCreature(this);
    }
}
