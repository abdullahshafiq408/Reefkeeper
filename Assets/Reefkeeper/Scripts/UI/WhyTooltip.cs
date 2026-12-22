using System.Text;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The "why is this happening?" panel (proposal 1.4 and 1.7).
///   Click a creature  -> its hunger, food and threats nearby, and its likely outcome
///   Click a graph day -> what changed that day, using the recorded causes
/// Always includes the temperature and pollution effects that apply.
/// </summary>
public class WhyTooltip : MonoBehaviour
{
    public static WhyTooltip Instance { get; private set; }

    PopulationTracker tracker;
    EnvironmentState env;
    AlgaeGrowth algae;

    GameObject root;
    Text title, body;
    Creature shown;
    float refreshTimer;

    public void Init(RectTransform reefView, PopulationTracker t, EnvironmentState e, AlgaeGrowth a)
    {
        Instance = this;
        tracker = t; env = e; algae = a;

        var fill = UIFactory.MakePanel("Why tooltip", reefView, new Vector2(0.5f, 0.03f), new Vector2(0.985f, 0.5f), Color.white, UIFactory.AlertRed, 3f, true);
        root = fill.transform.parent.gameObject;
        title = UIFactory.MakeText("Title", fill.transform, new Vector2(0.04f, 0.8f), new Vector2(0.88f, 0.97f), "", 24, UIFactory.DarkText, TextAnchor.MiddleLeft, FontStyle.Bold);
        body = UIFactory.MakeText("Body", fill.transform, new Vector2(0.04f, 0.03f), new Vector2(0.97f, 0.8f), "", 20, UIFactory.DarkText, TextAnchor.UpperLeft);
        body.resizeTextForBestFit = true;
        body.resizeTextMinSize = 11;
        body.resizeTextMaxSize = 20;
        body.verticalOverflow = VerticalWrapMode.Truncate;
        UIFactory.MakeButton("Close", fill.transform, new Vector2(0.89f, 0.82f), new Vector2(0.98f, 0.97f), UIFactory.AlertRed, "X", 20, Hide);
        root.SetActive(false);
    }

    void OnEnable()
    {
        EventBus.CreatureDied += OnCreatureDied;
        EventBus.GameWon += HideOnGameEnd;
        EventBus.GameLost += HideOnGameEndReason;
    }

    void OnDisable()
    {
        EventBus.CreatureDied -= OnCreatureDied;
        EventBus.GameWon -= HideOnGameEnd;
        EventBus.GameLost -= HideOnGameEndReason;
        if (Instance == this) Instance = null;
    }

    void HideOnGameEnd() => Hide();
    void HideOnGameEndReason(string _) => Hide();

    public void Hide()
    {
        ClearCreature();
        if (root) root.SetActive(false);
    }

    void ClearCreature()
    {
        if (shown) shown.SetSelected(false);
        shown = null;
    }

    public void ShowCreature(Creature c)
    {
        if (c == null || !c.IsAlive || root == null) return;
        ClearCreature();
        shown = c;
        c.SetSelected(true);
        root.SetActive(true);
        refreshTimer = 0f;
        RefreshCreature();
    }

    public void ShowDay(int index)
    {
        if (root == null || index < 0 || index >= tracker.History.Count) return;
        ClearCreature();
        int day = tracker.History[index].day;
        title.text = day == 0 ? "How did the reef start?" : $"What happened on Day {day}?";
        body.text = tracker.ExplainDay(index);
        root.SetActive(true);
    }

    void Update()
    {
        if (shown == null || root == null || !root.activeSelf) return;
        refreshTimer -= Time.unscaledDeltaTime;
        if (refreshTimer > 0f) return;
        refreshTimer = 0.4f;
        RefreshCreature();
    }

    void OnCreatureDied(Creature c, DeathCause cause)
    {
        if (c != shown) return;
        string who = c.Species == Species.Predator ? "predator" : "fish";
        title.text = $"This {who} died";
        switch (cause)
        {
            case DeathCause.Eaten: body.text = "It was eaten by a predator."; break;
            case DeathCause.Starved: body.text = "It starved: its hunger reached 100."; break;
            case DeathCause.Pollution: body.text = "Pollution of 70 or more killed it."; break;
            case DeathCause.Removed: body.text = "You removed it with Remove Predators."; break;
            case DeathCause.Event: body.text = "It died in the algae-bloom oxygen crash."; break;
            default: body.text = "It died of natural causes."; break;
        }
        shown = null;
    }

    void RefreshCreature()
    {
        var c = shown;
        if (c == null || !c.IsAlive) return;
        var cfg = c.Config;
        bool fish = c.Species == Species.SmallFish;
        int daysLeft = Mathf.Max(1, Mathf.CeilToInt((100f - c.Hunger) / cfg.hungerPerDay));
        int algaeNow = tracker.AlgaeCount;
        var machine = c.StateMachine;
        var sb = new StringBuilder();

        sb.AppendLine($"{cfg.displayName} · hunger {c.Hunger:0}/100 (+{cfg.hungerPerDay:0} per day) · age {c.AgeDays} days");
        if (machine) sb.AppendLine($"State: {machine.CurrentState}");

        string outcome;
        bool trouble;
        if (fish)
        {
            int predatorsNear = machine ? machine.CountNearby(Species.Predator, CreatureStateMachine.FleeRadius) : 0;
            string low = algaeNow < 30 ? " (low)" : "";
            sb.AppendLine($"Algae on the reef: {algaeNow}{low}");
            sb.AppendLine($"Predators within 3 units: {predatorsNear}");

            if (algaeNow < 1 && c.Hunger >= cfg.eatThreshold) { outcome = $"No algae left: likely to starve in about {daysLeft} day(s)"; trouble = true; }
            else if (predatorsNear > 0) { outcome = "In danger: a predator is close, so it is fleeing instead of eating"; trouble = true; }
            else if (c.IsStarving) { outcome = $"Starving: must eat within about {daysLeft} day(s)"; trouble = true; }
            else if (c.Hunger >= cfg.eatThreshold) { outcome = "Hungry: will eat 1 algae at the end of the day"; trouble = false; }
            else if (c.AgeDays >= cfg.breedMinAgeDays && c.Hunger < cfg.breedMaxHunger && c.BreedCooldown == 0) { outcome = $"Healthy: {cfg.breedChance * 100f:0}% chance to breed each day"; trouble = false; }
            else { outcome = "Doing fine"; trouble = false; }
        }
        else
        {
            int fishNear = machine ? machine.CountNearby(Species.SmallFish, CreatureStateMachine.HuntRadius) : 0;
            int fishTotal = tracker.Count(Species.SmallFish);
            sb.AppendLine($"Small fish on the reef: {fishTotal} ({fishNear} within 6 units)");

            if (fishTotal == 0) { outcome = $"No prey left: will starve in about {daysLeft} day(s)"; trouble = true; }
            else if (c.IsStarving) { outcome = $"Starving: needs a catch within about {daysLeft} day(s)"; trouble = true; }
            else if (c.Hunger >= cfg.eatThreshold) { outcome = $"Hunting: one attack per day, {cfg.huntSuccessChance * 100f:0}% success"; trouble = false; }
            else if (c.AgeDays >= cfg.breedMinAgeDays && c.Hunger < cfg.breedMaxHunger && c.BreedCooldown == 0) { outcome = $"Well fed: {cfg.breedChance * 100f:0}% chance to breed each day"; trouble = false; }
            else { outcome = "Resting"; trouble = false; }
        }
        sb.AppendLine("-> " + outcome);

        if (env.Temperature >= 30f) sb.AppendLine($"- Water {env.Temperature:0.0}°C: algae grows at half speed");
        if (fish && env.Pollution >= 70f) sb.AppendLine("- Pollution 70 or more: +5% chance of dying each day");
        if (env.Temperature >= 32f) sb.AppendLine("- Water 32°C or more: reef health -3 per day");
        if (env.Pollution >= 50f) sb.AppendLine("- Pollution 50 or more: reef health -1 per day");

        string who = fish ? "fish" : "predator";
        title.text = trouble ? $"Why is this {who} in trouble?" : $"How is this {who} doing?";
        body.text = sb.ToString().TrimEnd();
    }
}
