using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Random events (proposal Table 4). First event on Day 4, then every 4-6 days.
/// The warning is raised at the start of the day BEFORE the event; the event hits at the
/// start of its own day, so the player always gets one full day to prepare.
/// </summary>
public class EventScheduler : MonoBehaviour
{
    public int firstEventDay = 4;
    public int minGap = 4;
    public int maxGap = 6;

    public const string Heatwave = "Heatwave";
    public const string OilSpill = "Oil spill";
    public const string AlgaeBloom = "Algae bloom";

    EnvironmentState environment;
    AlgaeGrowth algae;
    PopulationTracker tracker;

    int nextEventDay;
    string nextEvent;
    readonly List<(int day, string note, Action effect)> delayed = new List<(int, string, Action)>();

    public string UpcomingEventName => nextEvent;
    public int UpcomingEventDay => nextEventDay;

    void Awake()
    {
        environment = GetComponent<EnvironmentState>();
        algae = GetComponent<AlgaeGrowth>();
        tracker = GetComponent<PopulationTracker>();
    }

    void Start()
    {
        if (nextEventDay == 0) ScheduleFirst();
    }

    void ScheduleFirst()
    {
        nextEventDay = firstEventDay;
        nextEvent = PickEvent();
    }

    public static string WarningText(string evt)
    {
        switch (evt)
        {
            case Heatwave: return "Heatwave tomorrow: +1.5°C per day for 3 days. Algae grows at half speed at 30°C or more.";
            case OilSpill: return "Oil spill tomorrow: pollution +40 and 10% of the algae will die.";
            default: return "Algae bloom tomorrow: +60 algae, but 3 days later 30% of algae and 10% of small fish die.";
        }
    }

    public static string TriggerText(string evt)
    {
        switch (evt)
        {
            case Heatwave: return "HEATWAVE! The water warms by 1.5°C a day for 3 days.";
            case OilSpill: return "OIL SPILL! Pollution +40 and 10% of the algae died.";
            default: return "ALGAE BLOOM! +60 algae now. In 3 days the oxygen will crash.";
        }
    }

    /// <summary>Called by DayCycleManager at the start of every day.</summary>
    public void OnDayStart(int day)
    {
        if (nextEventDay == 0) ScheduleFirst();

        // delayed effects (heatwave days 2-3, bloom die-off)
        for (int i = delayed.Count - 1; i >= 0; i--)
        {
            if (delayed[i].day != day) continue;
            tracker.AddNote(delayed[i].note);
            delayed[i].effect();
            delayed.RemoveAt(i);
        }

        if (day == nextEventDay - 1)
            EventBus.RaiseEventWarning(nextEvent, nextEventDay);

        if (day == nextEventDay)
        {
            Trigger(nextEvent, day);
            nextEventDay = day + UnityEngine.Random.Range(minGap, maxGap + 1);
            nextEvent = PickEvent();
        }
    }

    void Trigger(string e, int day)
    {
        tracker.AddNote($"Event: {e}");
        switch (e)
        {
            case Heatwave:
                environment.ChangeTemperature(1.5f);
                delayed.Add((day + 1, "Heatwave continues (+1.5°C)", () => environment.ChangeTemperature(1.5f)));
                delayed.Add((day + 2, "Heatwave continues (+1.5°C)", () => environment.ChangeTemperature(1.5f)));
                break;

            case OilSpill:
                environment.ChangePollution(40f);
                RemoveAlgae(0.10f);
                break;

            default: // AlgaeBloom
                algae.Add(60f);
                delayed.Add((day + 3, "Algae bloom die-off (low oxygen)", BloomDieOff));
                break;
        }

        if (GameManager.Instance) GameManager.Instance.SetState(GameState.EventActive);
        EventBus.RaiseEventTriggered(e);
        EventBus.RaisePopulationChanged();
    }

    void RemoveAlgae(float fraction)
    {
        float before = algae.Amount;
        algae.RemovePercent(fraction);
        tracker.ReportAlgaeLoss(Mathf.RoundToInt(before - algae.Amount), DeathCause.Event);
    }

    void BloomDieOff()
    {
        RemoveAlgae(0.30f);
        var fish = tracker.GetLiving(Species.SmallFish);
        int kill = Mathf.RoundToInt(fish.Count * 0.10f);
        for (int i = 0; i < kill && fish.Count > 0; i++)
        {
            int idx = UnityEngine.Random.Range(0, fish.Count);
            fish[idx].Die(DeathCause.Event);
            fish.RemoveAt(idx);
        }
        EventBus.RaisePopulationChanged();
    }

    static string PickEvent()
    {
        switch (UnityEngine.Random.Range(0, 3))
        {
            case 0: return Heatwave;
            case 1: return OilSpill;
            default: return AlgaeBloom;
        }
    }
}
