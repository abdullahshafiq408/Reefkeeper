using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Runs the day loop:
///   BeginDay -> reset AP, run event warnings/events, state = ChoosingActions (or EventActive)
///   StartDay -> player presses "Start Day": state = DayRunning, timer runs (~25 s)
///   EndDay   -> the daily TICK: every numeric rule is applied once, then win/lose is checked
///
/// Tick order:
///   1. Environment drift (temperature, pollution, reef health)
///   2. Algae growth
///   3. Every creature in random order: age, hunger, eat/hunt, breed, deaths
///   4. Record the day (graph + CSV log), check win/lose
/// </summary>
public class DayCycleManager : MonoBehaviour
{
    [Tooltip("Real seconds per game day (proposal: about 25)")]
    public float secondsPerDay = 25f;

    EnvironmentState environment;
    AlgaeGrowth algae;
    PopulationTracker tracker;
    SpawnFactory factory;
    ActionManager actions;
    EventScheduler events;

    SimContext ctx;
    float timer;
    int tick;

    public float DayProgress => Mathf.Clamp01(timer / Mathf.Max(0.01f, secondsPerDay));

    void Awake()
    {
        environment = GetComponent<EnvironmentState>();
        algae = GetComponent<AlgaeGrowth>();
        tracker = GetComponent<PopulationTracker>();
        factory = GetComponent<SpawnFactory>();
        actions = GetComponent<ActionManager>();
        events = GetComponent<EventScheduler>();
    }

    void Start()
    {
        ctx = new SimContext { Environment = environment, Algae = algae, Tracker = tracker, Factory = factory };

        factory.SpawnStartingReef();
        algae.RefreshVisuals();
        tracker.RecordDay(0, environment);   // baseline point for the graph
        BeginDay();
    }

    void BeginDay()
    {
        var gm = GameManager.Instance;
        timer = 0f;
        actions.ResetPoints();
        gm.SetState(GameState.ChoosingActions);
        events.OnDayStart(gm.Day);           // may switch the state to EventActive
        EventBus.RaiseDayStarted(gm.Day);
    }

    /// <summary>"Start Day" button.</summary>
    public void StartDay()
    {
        var gm = GameManager.Instance;
        if (gm == null || !gm.IsChoosingPhase) return;
        timer = 0f;
        gm.SetState(GameState.DayRunning);
    }

    void Update()
    {
        var gm = GameManager.Instance;
        if (gm == null || gm.State != GameState.DayRunning) return;
        timer += Time.deltaTime;
        if (timer >= secondsPerDay) EndDay();
    }

    /// <summary>The daily tick. Also used by the "skip" button.</summary>
    public void EndDay()
    {
        var gm = GameManager.Instance;
        if (gm == null || gm.IsOver) return;

        tick++;
        ctx.Day = gm.Day;
        ctx.Tick = tick;
        tracker.CurrentTick = tick;

        // 1. Environment
        environment.ApplyDailyRules(gm.AllSpeciesAboveWinMinimums());

        // 2. Algae
        algae.ApplyDailyGrowth(environment);

        // 3. Creatures, in random order so nobody always gets first pick
        var snapshot = new List<Creature>(tracker.Living);
        Shuffle(snapshot);
        foreach (var c in snapshot) c.ApplyDailyRules(ctx);
        algae.RefreshVisuals();

        // 4. Record and check
        tracker.RecordDay(gm.Day, environment);
        EventBus.RaiseDayEnded(gm.Day);

        if (gm.CheckEndConditions()) return;
        gm.NextDay();
        BeginDay();
    }

    /// <summary>
    /// Balance test: run all remaining days instantly with NO player actions.
    /// Proposal target: an unattended reef survives about 20-30% of runs.
    /// </summary>
    public void SimulateToEnd()
    {
        int guard = 0;
        while (GameManager.Instance != null && !GameManager.Instance.IsOver && guard++ < 100) EndDay();
    }

    static void Shuffle<T>(List<T> list)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            (list[i], list[j]) = (list[j], list[i]);
        }
    }
}
