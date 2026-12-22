using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The main screen layout (proposal Figure 1):
///   top bar     - day, action points, reef health bar, temperature, pollution, game speed
///   banner      - hint, or the warning one day before each random event
///   day button  - Start Day / skip / play again
///   reef view   - frame around the world (creatures are drawn by the camera)
///   graph panel - filled by PopulationGraph
///   action bar  - the five action buttons with their costs; unavailable ones are disabled with a reason
/// It updates itself only when EventBus events are raised (no polling), except the day-progress bar.
/// </summary>
public class HUDController : MonoBehaviour
{
    public RectTransform ReefView { get; private set; }
    public RectTransform GraphPanel { get; private set; }

    ActionManager actions;
    EnvironmentState env;
    PopulationTracker tracker;
    DayCycleManager dayCycle;

    Text dayText, apText, healthText, tempText, pollutionText, speedText, bannerText, dayButtonText;
    Image healthFill, bannerFill, dayProgressFill;
    Button dayButton;
    readonly Dictionary<ReefAction, Button> buttons = new Dictionary<ReefAction, Button>();
    readonly Dictionary<ReefAction, Text> reasons = new Dictionary<ReefAction, Text>();

    string bannerMessage;
    int bannerDay = -1;
    bool bannerIsWarning;
    static readonly float[] Speeds = { 1f, 2f, 4f };
    int speedIndex;

    public void Init(Transform canvas, ActionManager a, EnvironmentState e, PopulationTracker t, DayCycleManager d)
    {
        actions = a; env = e; tracker = t; dayCycle = d;
        Build(canvas);
        Refresh();
    }

    void OnEnable()
    {
        EventBus.DayStarted += OnDayStarted;
        EventBus.DayEnded += OnAnyInt;
        EventBus.PopulationChanged += Refresh;
        EventBus.ReefHealthChanged += OnAnyFloat;
        EventBus.ActionPerformed += OnAction;
        EventBus.GameStateChanged += OnState;
        EventBus.EventWarning += OnWarning;
        EventBus.EventTriggered += OnEventTriggered;
    }

    void OnDisable()
    {
        EventBus.DayStarted -= OnDayStarted;
        EventBus.DayEnded -= OnAnyInt;
        EventBus.PopulationChanged -= Refresh;
        EventBus.ReefHealthChanged -= OnAnyFloat;
        EventBus.ActionPerformed -= OnAction;
        EventBus.GameStateChanged -= OnState;
        EventBus.EventWarning -= OnWarning;
        EventBus.EventTriggered -= OnEventTriggered;
    }

    void OnDayStarted(int day)
    {
        if (day != bannerDay) bannerMessage = null;
        Refresh();
    }

    void OnAnyInt(int _) => Refresh();
    void OnAnyFloat(float _) => Refresh();
    void OnAction(ReefAction _) => Refresh();
    void OnState(GameState _) => Refresh();

    void OnWarning(string evt, int day)
    {
        bannerMessage = "WARNING: " + EventScheduler.WarningText(evt);
        bannerDay = GameManager.Instance ? GameManager.Instance.Day : 0;
        bannerIsWarning = true;
        Refresh();
    }

    void OnEventTriggered(string evt)
    {
        bannerMessage = EventScheduler.TriggerText(evt);
        bannerDay = GameManager.Instance ? GameManager.Instance.Day : 0;
        bannerIsWarning = true;
        Refresh();
    }

    // ---------------- layout ----------------

    void Build(Transform canvas)
    {
        var root = UIFactory.MakeRect("HUD", canvas, Vector2.zero, Vector2.one);

        // Top bar
        var top = UIFactory.MakeImage("Top bar", root, new Vector2(0.008f, 0.905f), new Vector2(0.992f, 0.99f), UIFactory.Navy);
        dayText = UIFactory.MakeText("Day", top.transform, new Vector2(0.02f, 0f), new Vector2(0.16f, 1f), "", 30, Color.white, TextAnchor.MiddleLeft, FontStyle.Bold);
        apText = UIFactory.MakeText("Actions", top.transform, new Vector2(0.17f, 0f), new Vector2(0.35f, 1f), "", 30, Color.white, TextAnchor.MiddleLeft, FontStyle.Bold);
        UIFactory.MakeText("Reef health label", top.transform, new Vector2(0.36f, 0f), new Vector2(0.46f, 1f), "Reef Health", 28, Color.white, TextAnchor.MiddleRight, FontStyle.Bold);
        var barBack = UIFactory.MakeImage("Health bar", top.transform, new Vector2(0.47f, 0.28f), new Vector2(0.62f, 0.72f), new Color(0.29f, 0.4f, 0.5f));
        healthFill = UIFactory.MakeImage("Fill", barBack.transform, Vector2.zero, new Vector2(0.6f, 1f), UIFactory.GoodGreen);
        healthText = UIFactory.MakeText("Value", barBack.transform, Vector2.zero, Vector2.one, "", 22, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
        tempText = UIFactory.MakeText("Temp", top.transform, new Vector2(0.64f, 0f), new Vector2(0.77f, 1f), "", 30, Color.white, TextAnchor.MiddleLeft, FontStyle.Bold);
        pollutionText = UIFactory.MakeText("Pollution", top.transform, new Vector2(0.77f, 0f), new Vector2(0.9f, 1f), "", 30, Color.white, TextAnchor.MiddleLeft, FontStyle.Bold);
        var speedButton = UIFactory.MakeButton("Speed", top.transform, new Vector2(0.905f, 0.2f), new Vector2(0.99f, 0.8f), ButtonDark, "Speed 1x", 22, CycleSpeed);
        speedText = speedButton.GetComponentInChildren<Text>();

        // Banner + day button
        bannerFill = UIFactory.MakePanel("Banner", root, new Vector2(0.008f, 0.835f), new Vector2(0.47f, 0.893f), UIFactory.BannerYellow, UIFactory.BannerBorder);
        bannerText = UIFactory.MakeText("Text", bannerFill.transform, Vector2.zero, Vector2.one, "", 22, UIFactory.DarkText, TextAnchor.MiddleLeft, FontStyle.Normal, 16f);
        bannerText.resizeTextForBestFit = true;
        bannerText.resizeTextMinSize = 12;
        bannerText.resizeTextMaxSize = 24;
        bannerText.verticalOverflow = VerticalWrapMode.Truncate;

        dayButton = UIFactory.MakeButton("Day button", root, new Vector2(0.478f, 0.835f), new Vector2(0.645f, 0.893f), UIFactory.ButtonBlue, "", 24, OnDayButton);
        dayProgressFill = UIFactory.MakeImage("Progress", dayButton.transform, Vector2.zero, new Vector2(0f, 1f), new Color(1f, 1f, 1f, 0.25f));
        dayProgressFill.transform.SetAsFirstSibling();
        dayButtonText = dayButton.GetComponentsInChildren<Text>(true)[0];

        // Reef view frame (transparent, the camera draws the reef behind it)
        var frame = UIFactory.MakeImage("Reef view", root, new Vector2(0.008f, 0.19f), new Vector2(0.645f, 0.827f), UIFactory.Navy);
        frame.sprite = SpriteMaker.RoundedFrame;
        frame.type = Image.Type.Sliced;
        ReefView = frame.rectTransform;
        UIFactory.MakeText("Caption", frame.transform, new Vector2(0.015f, 0.93f), new Vector2(0.98f, 0.995f),
            "REEF VIEW (creatures move on their own; click one to see why)", 20, new Color(0.13f, 0.23f, 0.34f), TextAnchor.MiddleLeft, FontStyle.Italic);

        // Graph panel (content added by PopulationGraph)
        var graph = UIFactory.MakePanel("Graph panel", root, new Vector2(0.655f, 0.19f), new Vector2(0.992f, 0.893f), Color.white, UIFactory.Navy);
        GraphPanel = graph.rectTransform;

        // Action bar
        UIFactory.MakeText("Action bar label", root, new Vector2(0.008f, 0.152f), new Vector2(0.3f, 0.185f), "ACTION BAR", 20, UIFactory.Navy, TextAnchor.MiddleLeft, FontStyle.Bold);
        var all = (ReefAction[])System.Enum.GetValues(typeof(ReefAction));
        float w = 0.984f / all.Length;
        for (int i = 0; i < all.Length; i++)
        {
            var action = all[i];
            float x0 = 0.008f + i * w + 0.004f, x1 = 0.008f + (i + 1) * w - 0.004f;
            var b = UIFactory.MakeButton(action.ToString(), root, new Vector2(x0, 0.015f), new Vector2(x1, 0.15f), UIFactory.ButtonBlue,
                "", 26, () => actions.Perform(action));
            var label = b.GetComponentInChildren<Text>();
            label.rectTransform.anchorMin = new Vector2(0f, 0.45f);
            label.text = ActionManager.Label(action);
            UIFactory.MakeText("Cost", b.transform, new Vector2(0f, 0.22f), new Vector2(1f, 0.5f),
                $"{ActionManager.Cost(action)} AP  ·  {ActionManager.Effect(action)}", 18, new Color(0.88f, 0.93f, 1f), TextAnchor.MiddleCenter);
            reasons[action] = UIFactory.MakeText("Reason", b.transform, new Vector2(0f, 0.02f), new Vector2(1f, 0.24f),
                "", 16, new Color(1f, 0.9f, 0.5f), TextAnchor.MiddleCenter, FontStyle.Italic);
            buttons[action] = b;
        }
    }

    static readonly Color ButtonDark = new Color(0.22f, 0.36f, 0.5f);

    // ---------------- behaviour ----------------

    void OnDayButton()
    {
        var gm = GameManager.Instance;
        if (gm == null) return;
        if (gm.IsOver) gm.Restart();
        else if (gm.IsChoosingPhase) dayCycle.StartDay();
        else if (gm.State == GameState.DayRunning) dayCycle.EndDay();
    }

    void CycleSpeed()
    {
        speedIndex = (speedIndex + 1) % Speeds.Length;
        Time.timeScale = Speeds[speedIndex];
        if (speedText) speedText.text = $"Speed {Speeds[speedIndex]:0}x";
    }

    void Update()
    {
        var gm = GameManager.Instance;
        if (dayProgressFill == null || gm == null) return;
        float progress = gm.State == GameState.DayRunning ? dayCycle.DayProgress : 0f;
        dayProgressFill.rectTransform.anchorMax = new Vector2(progress, 1f);
    }

    static string Colored(string text, Color c) => $"<color=#{UIFactory.Hex(c)}>{text}</color>";

    public void Refresh()
    {
        var gm = GameManager.Instance;
        if (gm == null || dayText == null || actions == null) return;

        dayText.text = $"Day {gm.Day} / {GameManager.LastDay}";

        var dots = new System.Text.StringBuilder("Actions: ");
        for (int i = 0; i < actions.PointsPerDay; i++) dots.Append(i < actions.Points ? "● " : "○ ");
        apText.text = dots.ToString();

        float h = env.ReefHealth;
        healthFill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(h / 100f), 1f);
        healthFill.color = h >= 60f ? UIFactory.GoodGreen : h >= 30f ? new Color(0.95f, 0.75f, 0.2f) : UIFactory.AlertRed;
        healthText.text = $"{h:0}";

        Color hot = new Color(1f, 0.45f, 0.4f), warm = new Color(1f, 0.8f, 0.4f);
        string temp = $"Temp {env.Temperature:0.0}°C";
        tempText.text = env.Temperature >= 32f ? Colored(temp, hot) : env.Temperature >= 30f ? Colored(temp, warm) : temp;
        string pol = $"Pollution {env.Pollution:0}";
        pollutionText.text = env.Pollution >= 70f ? Colored(pol, hot) : env.Pollution >= 50f ? Colored(pol, warm) : pol;

        // banner
        if (gm.IsOver)
        {
            SetBanner(gm.State == GameState.Win ? "The reef is stable. You win!" : "The reef was lost. See why on the result screen, the graph and the tooltips.", false);
        }
        else if (bannerMessage != null)
        {
            SetBanner(bannerMessage, bannerIsWarning);
        }
        else if (gm.IsChoosingPhase)
        {
            SetBanner(actions.Points > 0
                ? $"Day {gm.Day}: you have {actions.Points} action point(s). Choose actions below, then press Start Day."
                : $"Day {gm.Day}: no action points left. Press Start Day to watch the reef.", false);
        }
        else
        {
            SetBanner("The day is running. Watch the reef, or click a creature or a graph point to see why things change.", false);
        }

        // day button
        if (gm.IsOver) dayButtonText.text = "PLAY AGAIN";
        else if (gm.IsChoosingPhase) dayButtonText.text = $"START DAY {gm.Day}  ►";
        else dayButtonText.text = $"Day {gm.Day} running... skip »";

        // action buttons
        foreach (var kv in buttons)
        {
            bool ok = actions.CanUse(kv.Key, out string reason);
            kv.Value.interactable = ok;
            reasons[kv.Key].text = ok || !gm.IsChoosingPhase ? "" : reason;
        }
    }

    void SetBanner(string text, bool warning)
    {
        bannerText.text = text;
        bannerFill.color = warning ? UIFactory.BannerYellow : new Color(0.93f, 0.96f, 1f);
        var border = bannerFill.transform.parent.GetComponent<Image>();
        if (border) border.color = warning ? UIFactory.BannerBorder : new Color(0.6f, 0.7f, 0.82f);
    }
}
