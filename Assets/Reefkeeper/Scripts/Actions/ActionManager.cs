using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The five player actions (proposal Table 5). 3 action points per day; unused points are lost.
/// Actions can only be used before the day starts (Choosing Actions / Event Active).
/// </summary>
public class ActionManager : MonoBehaviour
{
    public int pointsPerDay = 3;

    EnvironmentState environment;
    AlgaeGrowth algae;
    SpawnFactory factory;
    PopulationTracker tracker;

    public int Points { get; private set; }
    public int PointsPerDay => pointsPerDay;
    readonly Dictionary<ReefAction, int> usedToday = new Dictionary<ReefAction, int>();

    void Awake()
    {
        environment = GetComponent<EnvironmentState>();
        algae = GetComponent<AlgaeGrowth>();
        factory = GetComponent<SpawnFactory>();
        tracker = GetComponent<PopulationTracker>();
    }

    public static int Cost(ReefAction a) => a == ReefAction.CleanPollution ? 2 : 1;

    public static int DailyLimit(ReefAction a)
    {
        switch (a)
        {
            case ReefAction.PlantAlgae: return 2;
            case ReefAction.AddSmallFish: return 2;
            case ReefAction.CoolWater: return 1;
            case ReefAction.CleanPollution: return 1;
            default: return 3;   // RemovePredators: limited by AP and the "more than 2 predators" rule
        }
    }

    public static string Label(ReefAction a)
    {
        switch (a)
        {
            case ReefAction.PlantAlgae: return "Plant Algae";
            case ReefAction.AddSmallFish: return "Add Small Fish";
            case ReefAction.RemovePredators: return "Remove Predators";
            case ReefAction.CoolWater: return "Cool Water";
            default: return "Clean Pollution";
        }
    }

    public static string Effect(ReefAction a)
    {
        switch (a)
        {
            case ReefAction.PlantAlgae: return "+20 algae, pollution +3";
            case ReefAction.AddSmallFish: return "+6 fish, reef health -2";
            case ReefAction.RemovePredators: return "removes the 2 hungriest";
            case ReefAction.CoolWater: return "temperature -2°C";
            default: return "pollution -25";
        }
    }

    public void ResetPoints()
    {
        Points = pointsPerDay;
        usedToday.Clear();
    }

    /// <summary>Used by the HUD to enable/disable buttons and to show the reason.</summary>
    public bool CanUse(ReefAction a, out string reason)
    {
        reason = "";
        var gm = GameManager.Instance;
        if (gm == null || !gm.IsChoosingPhase) { reason = "Wait for the next day"; return false; }
        if (Points < Cost(a)) { reason = "Not enough action points"; return false; }
        usedToday.TryGetValue(a, out int used);
        if (used >= DailyLimit(a)) { reason = "Daily limit reached"; return false; }

        switch (a)
        {
            case ReefAction.PlantAlgae:
                if (algae.Amount >= 130f) { reason = "Algae is already dense (130+)"; return false; }
                break;
            case ReefAction.AddSmallFish:
                if (tracker.Count(Species.SmallFish) >= factory.ConfigFor(Species.SmallFish).maxPopulation) { reason = "Fish at population cap"; return false; }
                break;
            case ReefAction.RemovePredators:
                if (tracker.Count(Species.Predator) <= 2) { reason = "Only 2 or fewer predators left"; return false; }
                break;
        }
        return true;
    }

    public bool Perform(ReefAction a)
    {
        if (!CanUse(a, out _)) return false;

        switch (a)
        {
            case ReefAction.PlantAlgae:
                algae.Add(20f);
                environment.ChangePollution(3f);
                break;

            case ReefAction.AddSmallFish:
                for (int i = 0; i < 6; i++)
                {
                    var fish = factory.Spawn(Species.SmallFish, 20f, 0);
                    if (fish) factory.SpawnBubbles(fish.transform.position, 2);
                }
                environment.ChangeReefHealth(-2f);
                break;

            case ReefAction.RemovePredators:
                var preds = tracker.GetLiving(Species.Predator);
                preds.Sort((x, y) => y.Hunger.CompareTo(x.Hunger));   // hungriest first
                for (int i = 0; i < 2 && i < preds.Count; i++) preds[i].Die(DeathCause.Removed);
                break;

            case ReefAction.CoolWater:
                environment.ChangeTemperature(-2f);
                break;

            case ReefAction.CleanPollution:
                environment.ChangePollution(-25f);
                break;
        }

        Points -= Cost(a);
        usedToday.TryGetValue(a, out int used);
        usedToday[a] = used + 1;

        tracker.AddNote($"You used {Label(a)} ({Effect(a)})");
        EventBus.RaiseActionPerformed(a);
        EventBus.RaisePopulationChanged();
        return true;
    }
}
