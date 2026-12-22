using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Algae is simulated as ONE number (A), not as individual objects.
/// Growth per day = 0.25 × A × (1 − A / 150) × temperature modifier, minus 2% natural loss.
/// On screen, one seaweed patch is shown per 10 algae.
/// </summary>
public class AlgaeGrowth : MonoBehaviour
{
    public SpeciesConfig config;
    public int algaePerPatch = 10;

    public float Amount { get; private set; }
    public float Max => config.maxPopulation;

    readonly List<GameObject> patches = new List<GameObject>();
    SpawnFactory factory;

    void Awake()
    {
        Amount = config.startPopulation;
        factory = GetComponent<SpawnFactory>();
    }

    void Start()
    {
        int count = Mathf.CeilToInt(config.maxPopulation / (float)algaePerPatch);
        Rect a = SpawnFactory.ReefArea;
        for (int i = 0; i < count; i++)
        {
            float x = Mathf.Lerp(a.xMin + 0.3f, a.xMax - 0.3f, (i + Random.Range(0.15f, 0.85f)) / count);
            float y = a.yMin - Random.Range(0.25f, 0.55f);
            patches.Add(factory.CreateAlgaePatch(new Vector3(x, y, 0f), Random.Range(0.9f, 1.6f)));
        }
        // shuffle so patches disappear from random places, not left to right
        for (int i = patches.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            (patches[i], patches[j]) = (patches[j], patches[i]);
        }
        RefreshVisuals();
    }

    public void ApplyDailyGrowth(EnvironmentState env)
    {
        float a = Amount;
        float growth = config.growthRate * a * (1f - a / config.maxPopulation) * env.AlgaeGrowthMultiplier;
        float loss = a * config.naturalDeathRate;
        Amount = Mathf.Clamp(a + growth - loss, 0f, config.maxPopulation);
    }

    /// <summary>Used by EatBehavior. Returns false if there is not enough algae.</summary>
    public bool TryEat(float amount = 1f)
    {
        if (Amount < amount) return false;
        Amount -= amount;
        return true;
    }

    public void Add(float amount)
    {
        Amount = Mathf.Clamp(Amount + amount, 0f, config.maxPopulation);
        RefreshVisuals();
    }

    public void RemovePercent(float fraction)
    {
        Amount = Mathf.Max(0f, Amount * (1f - fraction));
        RefreshVisuals();
    }

    public void RefreshVisuals()
    {
        int visible = Mathf.CeilToInt(Amount / algaePerPatch);
        for (int i = 0; i < patches.Count; i++)
            if (patches[i]) patches[i].SetActive(i < visible);
    }
}
