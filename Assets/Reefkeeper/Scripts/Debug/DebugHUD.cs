using UnityEngine;

/// <summary>
/// Optional developer panel for balancing (turn on "Show Debug Panel" on ReefkeeperBootstrap).
/// "Simulate to Day 30" runs the rest of the game instantly with NO player actions,
/// which tests the proposal's target that an unattended reef survives about 20-30% of runs.
/// Results are also written to the CSV log (path printed in the Console).
/// </summary>
public class DebugHUD : MonoBehaviour
{
    DayCycleManager dayCycle;
    PopulationTracker tracker;
    EventScheduler events;
    bool open = true;

    void Awake()
    {
        dayCycle = GetComponent<DayCycleManager>();
        tracker = GetComponent<PopulationTracker>();
        events = GetComponent<EventScheduler>();
    }

    void OnGUI()
    {
        var gm = GameManager.Instance;
        if (gm == null) return;

        GUILayout.BeginArea(new Rect(10, Screen.height - 230, 300, 220), GUI.skin.box);
        open = GUILayout.Toggle(open, " Debug panel");
        if (open)
        {
            GUILayout.Label($"State: {gm.State}   Day {gm.Day}");
            GUILayout.Label($"Algae {tracker.AlgaeCount}  Fish {tracker.Count(Species.SmallFish)}  Predators {tracker.Count(Species.Predator)}");
            if (events) GUILayout.Label($"Next event: {events.UpcomingEventName} on Day {events.UpcomingEventDay}");
            if (!gm.IsOver && GUILayout.Button("End day now")) dayCycle.EndDay();
            if (!gm.IsOver && GUILayout.Button("Simulate to Day 30 (no actions)")) dayCycle.SimulateToEnd();
            if (gm.IsOver) GUILayout.Label(gm.EndTitle);
        }
        GUILayout.EndArea();
    }
}
