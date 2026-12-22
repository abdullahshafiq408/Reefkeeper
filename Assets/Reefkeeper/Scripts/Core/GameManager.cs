using UnityEngine;

/// <summary>
/// SINGLETON. Holds the current day (1-30), the game state and the win/lose rules.
/// </summary>
[DefaultExecutionOrder(-100)]
public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }
    public const int LastDay = 30;

    [Header("Win minimums at the end of Day 30")]
    public int minAlgae = 20;
    public int minSmallFish = 10;
    public int minPredators = 2;
    public float minReefHealth = 40f;

    PopulationTracker tracker;
    EnvironmentState environment;

    public int Day { get; private set; } = 1;
    public GameState State { get; private set; } = GameState.ChoosingActions;
    public bool IsOver => State == GameState.Win || State == GameState.Lose;
    public bool IsChoosingPhase => State == GameState.ChoosingActions || State == GameState.EventActive;
    public string EndTitle { get; private set; } = "";
    public string EndReason { get; private set; } = "";

    void Awake()
    {
        if (Instance != null && Instance != this && Instance.isActiveAndEnabled) { Destroy(this); return; }
        Instance = this;
        tracker = GetComponent<PopulationTracker>();
        environment = GetComponent<EnvironmentState>();
    }

    void OnDisable()
    {
        if (Instance == this) Instance = null;
    }

    public void SetState(GameState newState)
    {
        if (IsOver || State == newState) return;
        State = newState;
        EventBus.RaiseGameStateChanged(newState);
    }

    public void NextDay() => Day++;

    public bool AllSpeciesAboveWinMinimums()
    {
        return tracker.AlgaeCount >= minAlgae
            && tracker.Count(Species.SmallFish) >= minSmallFish
            && tracker.Count(Species.Predator) >= minPredators;
    }

    /// <summary>Called by DayCycleManager after each daily tick. Returns true if the game ended.</summary>
    public bool CheckEndConditions()
    {
        int algae = tracker.AlgaeCount;
        int fish = tracker.Count(Species.SmallFish);
        int predators = tracker.Count(Species.Predator);

        string reason = null;
        if (fish <= 0) reason = tracker.ExplainExtinction(Species.SmallFish, Day);
        else if (predators <= 0) reason = tracker.ExplainExtinction(Species.Predator, Day);
        else if (algae <= 0) reason = tracker.ExplainExtinction(Species.Algae, Day);
        else if (environment.ReefHealth <= 0) reason = tracker.ExplainReefCollapse(Day, environment);

        if (reason != null)
        {
            End(false, "REEF LOST", reason);
            return true;
        }

        if (Day >= LastDay)
        {
            if (AllSpeciesAboveWinMinimums() && environment.ReefHealth >= minReefHealth)
            {
                End(true, "REEF SAVED!",
                    "The reef stayed balanced for all 30 days. The research station declares it stable. Well done, caretaker!");
            }
            else
            {
                var missing = new System.Text.StringBuilder("Day 30 was reached, but the reef is not stable yet:");
                if (algae < minAlgae) missing.Append($"\n- Algae {algae} (needs {minAlgae})");
                if (fish < minSmallFish) missing.Append($"\n- Small fish {fish} (needs {minSmallFish})");
                if (predators < minPredators) missing.Append($"\n- Predators {predators} (needs {minPredators})");
                if (environment.ReefHealth < minReefHealth) missing.Append($"\n- Reef health {environment.ReefHealth:0} (needs {minReefHealth:0})");
                End(false, "NOT STABLE YET", missing.ToString());
            }
            return true;
        }
        return false;
    }

    void End(bool won, string title, string reason)
    {
        EndTitle = title;
        EndReason = reason;
        State = won ? GameState.Win : GameState.Lose;
        EventBus.RaiseGameStateChanged(State);
        if (won) EventBus.RaiseGameWon();
        else EventBus.RaiseGameLost(reason);
    }

    /// <summary>Restart the reef from Day 1.</summary>
    public void Restart() => ReefkeeperBootstrap.Restart();
}
