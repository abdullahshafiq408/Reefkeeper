using UnityEngine;

/// <summary>
/// FACTORY pattern. The only place in the game that creates creatures, algae patches and effects.
/// The starting reef, the Add Small Fish action and breeding all call Spawn().
/// Builds its own "prefab" templates in code, so no prefab assets are needed.
/// </summary>
public class SpawnFactory : MonoBehaviour
{
    public SpeciesConfig smallFishConfig;
    public SpeciesConfig predatorConfig;

    /// <summary>Area where creatures swim (world units).</summary>
    public static Rect ReefArea { get; private set; } = new Rect(-7.6f, -3.3f, 15.2f, 7.3f);

    ObjectPool pool;
    PopulationTracker tracker;
    Transform templateRoot;
    GameObject fishTemplate, predatorTemplate, algaeTemplate, bubbleTemplate, ghostTemplate;

    void Awake()
    {
        pool = GetComponent<ObjectPool>();
        tracker = GetComponent<PopulationTracker>();
        ReefArea = new Rect(-7.6f, -3.3f, 15.2f, 7.3f);

        var rootGo = new GameObject("Templates");
        rootGo.SetActive(false);
        templateRoot = rootGo.transform;
        templateRoot.SetParent(transform, false);

        fishTemplate = BuildCreatureTemplate(smallFishConfig, false);
        predatorTemplate = BuildCreatureTemplate(predatorConfig, true);
        algaeTemplate = BuildAlgaeTemplate();
        bubbleTemplate = BuildEffectTemplate("Bubble", SpriteMaker.Circle, 6);
        ghostTemplate = BuildEffectTemplate("Death effect", SpriteMaker.Fish, 4);
    }

    public SpeciesConfig ConfigFor(Species s) => s == Species.Predator ? predatorConfig : smallFishConfig;

    // ---------------- creatures ----------------

    /// <summary>
    /// Starting creatures get random hunger and age so they don't all eat and breed on the same day
    /// (an established reef, not a reef of newborns).
    /// </summary>
    public void SpawnStartingReef()
    {
        for (int i = 0; i < smallFishConfig.startPopulation; i++)
            Spawn(Species.SmallFish, Random.Range(0f, 40f), Random.Range(3, 10));
        for (int i = 0; i < predatorConfig.startPopulation; i++)
            Spawn(Species.Predator, Random.Range(0f, 35f), Random.Range(6, 12));
    }

    /// <summary>Creates one creature. Returns null if the species is at its cap.</summary>
    public Creature Spawn(Species species, float hunger = 0f, int ageDays = 0, Vector3? at = null, bool isBirth = false)
    {
        var cfg = ConfigFor(species);
        if (tracker.Count(species) >= cfg.maxPopulation) return null;

        Vector3 pos = at ?? RandomPoint();
        pos.z = 0f;
        var obj = pool.Get(species == Species.Predator ? predatorTemplate : fishTemplate, pos);
        var creature = obj.GetComponent<Creature>();
        creature.Init(cfg, hunger, ageDays, tracker, pool, this);

        if (isBirth)
        {
            SpawnBubbles(pos, 4);
            EventBus.RaiseCreatureBorn(creature);
        }
        return creature;
    }

    public static Vector3 RandomPoint()
    {
        return new Vector3(Random.Range(ReefArea.xMin, ReefArea.xMax), Random.Range(ReefArea.yMin, ReefArea.yMax), 0f);
    }

    // ---------------- algae and effects ----------------

    public GameObject CreateAlgaePatch(Vector3 position, float height)
    {
        var obj = pool.Get(algaeTemplate, position);
        obj.transform.localScale = new Vector3(2.4f, height, 1f);
        return obj;
    }

    public void SpawnBubbles(Vector3 position, int count)
    {
        for (int i = 0; i < count; i++)
        {
            var p = position + (Vector3)(Random.insideUnitCircle * 0.25f);
            var obj = pool.Get(bubbleTemplate, p);
            obj.GetComponent<FadeEffect>().Play(pool,
                new Vector2(0f, Random.Range(0.6f, 1.2f)),
                Random.Range(1.4f, 2.4f),
                new Color(1f, 1f, 1f, 0.75f),
                Random.Range(0.1f, 0.22f),
                0.4f);
        }
    }

    /// <summary>A faded, upside-down copy of a dead creature that floats up and disappears.</summary>
    public void SpawnDeathEffect(Vector3 position, Sprite sprite, Color color, float scale, bool flipX)
    {
        var obj = pool.Get(ghostTemplate, position);
        var sr = obj.GetComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.flipX = flipX;
        sr.flipY = true;
        color.a = 0.8f;
        obj.GetComponent<FadeEffect>().Play(pool, new Vector2(0f, 0.5f), 1.6f, color, scale, 0f);
    }

    // ---------------- templates (built in code) ----------------

    GameObject BuildCreatureTemplate(SpeciesConfig cfg, bool predator)
    {
        var go = new GameObject(cfg.displayName);
        go.SetActive(false);
        go.transform.SetParent(templateRoot, false);
        go.transform.localScale = Vector3.one * cfg.bodyScale;

        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = cfg.sprite ? cfg.sprite : SpriteMaker.Fish;
        sr.color = cfg.color;
        sr.sortingOrder = predator ? 2 : 1;

        var col = go.AddComponent<CircleCollider2D>();
        col.radius = 0.35f;
        var rb = go.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;

        var ring = new GameObject("SelectionRing");
        ring.transform.SetParent(go.transform, false);
        ring.transform.localScale = Vector3.one * 1.3f;
        var rsr = ring.AddComponent<SpriteRenderer>();
        rsr.sprite = SpriteMaker.Ring;
        rsr.color = new Color(0.85f, 0.15f, 0.15f);
        rsr.sortingOrder = 8;
        ring.SetActive(false);

        // COMPONENT pattern: a creature is built from small, swappable behaviours.
        go.AddComponent<Creature>();
        go.AddComponent<MovementBehavior>();
        go.AddComponent<CreatureStateMachine>();
        if (predator) go.AddComponent<HuntBehavior>();
        else go.AddComponent<EatBehavior>();
        go.AddComponent<BreedBehavior>();
        return go;
    }

    GameObject BuildAlgaeTemplate()
    {
        var go = new GameObject("Algae patch");
        go.SetActive(false);
        go.transform.SetParent(templateRoot, false);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = SpriteMaker.Seaweed;
        sr.color = new Color(0.18f, 0.55f, 0.34f);
        sr.sortingOrder = -3;
        go.AddComponent<Sway>();
        return go;
    }

    GameObject BuildEffectTemplate(string name, Sprite sprite, int sortingOrder)
    {
        var go = new GameObject(name);
        go.SetActive(false);
        go.transform.SetParent(templateRoot, false);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingOrder = sortingOrder;
        go.AddComponent<FadeEffect>();
        return go;
    }
}
