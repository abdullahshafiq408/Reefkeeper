using UnityEngine;

/// <summary>
/// Data asset holding every tunable number for one species (proposal Table 2).
/// The game uses the proposal's numbers by default (CreateDefault).
/// To balance in the Inspector, use the menu  Reefkeeper > Add Game To Open Scene,
/// which creates three of these assets and links them to the game.
/// </summary>
[CreateAssetMenu(fileName = "SpeciesConfig", menuName = "Reefkeeper/Species Config")]
public class SpeciesConfig : ScriptableObject
{
    [Header("Identity")]
    public Species species = Species.SmallFish;
    public string displayName = "Small fish";
    public Color color = new Color(0.96f, 0.65f, 0.14f);
    [Tooltip("Size on screen in world units")] public float bodyScale = 0.7f;
    [Tooltip("Optional custom art. Leave empty to use the built-in fish drawing.")] public Sprite sprite;

    [Header("Population")]
    public int startPopulation = 24;
    public int maxPopulation = 80;

    [Header("Hunger (0-100), fish and predators")]
    public float hungerPerDay = 15f;
    [Tooltip("Eat (fish) or hunt (predators) when hunger is at or above this")] public float eatThreshold = 45f;
    public float hungerReliefOnEat = 45f;
    [Range(0f, 1f)] public float huntSuccessChance = 0.6f;

    [Header("Breeding, fish and predators")]
    [Range(0f, 1f)] public float breedChance = 0.2f;
    [Tooltip("Can breed only when hunger is BELOW this")] public float breedMaxHunger = 30f;
    public int breedMinAgeDays = 3;
    public int breedCooldownDays = 2;

    [Header("Deaths")]
    [Range(0f, 1f)] public float naturalDeathRate = 0.01f;

    [Header("Movement (units per second)")]
    public float wanderSpeed = 2f;
    [Tooltip("Flee speed for fish, chase speed for predators")] public float fastSpeed = 2.8f;

    [Header("Algae only")]
    [Tooltip("Growth per day = growthRate * A * (1 - A / max)")] public float growthRate = 0.25f;

    /// <summary>The exact numbers from the proposal (Section 1.5, Table 2).</summary>
    public static SpeciesConfig CreateDefault(Species s)
    {
        var c = CreateInstance<SpeciesConfig>();
        c.species = s;
        c.name = s + " (proposal defaults)";
        switch (s)
        {
            case Species.Algae:
                c.displayName = "Algae";
                c.color = new Color(0.18f, 0.55f, 0.34f);
                c.startPopulation = 70; c.maxPopulation = 150;
                c.naturalDeathRate = 0.02f;
                c.growthRate = 0.25f;
                break;

            case Species.SmallFish:
                c.displayName = "Small fish";
                c.color = new Color(0.96f, 0.65f, 0.14f);
                c.bodyScale = 0.7f;
                c.startPopulation = 24; c.maxPopulation = 80;
                c.hungerPerDay = 15f; c.eatThreshold = 45f; c.hungerReliefOnEat = 45f;
                c.breedChance = 0.2f; c.breedMaxHunger = 30f; c.breedMinAgeDays = 3; c.breedCooldownDays = 2;
                c.naturalDeathRate = 0.01f;
                c.wanderSpeed = 2.0f; c.fastSpeed = 2.8f;
                break;

            case Species.Predator:
                c.displayName = "Predator";
                c.color = new Color(0.36f, 0.42f, 0.75f);
                c.bodyScale = 1.5f;
                c.startPopulation = 4; c.maxPopulation = 12;
                c.hungerPerDay = 12f; c.eatThreshold = 40f; c.hungerReliefOnEat = 50f;
                c.huntSuccessChance = 0.6f;
                c.breedChance = 0.1f; c.breedMaxHunger = 25f; c.breedMinAgeDays = 6; c.breedCooldownDays = 4;
                c.naturalDeathRate = 0.005f;
                c.wanderSpeed = 2.2f; c.fastSpeed = 3.0f;
                break;
        }
        return c;
    }
}
