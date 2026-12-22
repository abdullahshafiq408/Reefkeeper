using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Builds the whole game in code: systems, creatures, scenery, UI, audio and camera setup.
///
/// You do not need to add this to a scene. When you press Play in ANY scene that does not already
/// contain it, it creates itself automatically (see AutoStart). To balance the game in the Inspector,
/// use the menu  Reefkeeper > Add Game To Open Scene, which adds this component with SpeciesConfig assets.
///
/// Restart (Play Again) destroys everything this object built and builds it again from Day 1.
/// </summary>
[DefaultExecutionOrder(-200)]
public class ReefkeeperBootstrap : MonoBehaviour
{
    [Header("Balancing assets (leave empty to use the proposal's numbers)")]
    public SpeciesConfig algaeConfig;
    public SpeciesConfig smallFishConfig;
    public SpeciesConfig predatorConfig;

    [Header("Game settings")]
    [Tooltip("Real seconds per game day")] public float secondsPerDay = 25f;
    [Tooltip("0 = different every run. Any other number = the same run every time (good for a rehearsed demo).")]
    public int randomSeed = 0;
    public bool showTitleScreen = true;
    [Tooltip("Shows a small developer panel with a 'Simulate to Day 30' balance test")]
    public bool showDebugPanel = false;

    static ReefkeeperBootstrap current;
    static bool titleShown;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        current = null;
        titleShown = false;
        CreatureStateMachine.Tracker = null;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void AutoStart()
    {
        if (FindFirstObjectByType<ReefkeeperBootstrap>() != null) return;
        if (FindFirstObjectByType<GameManager>() != null) return;
        new GameObject("Reefkeeper").AddComponent<ReefkeeperBootstrap>();
    }

    void Awake()
    {
        current = this;
        Build();
    }

    void OnDestroy()
    {
        if (current == this) current = null;
    }

    bool restartRequested;

    /// <summary>Play Again: rebuild everything from Day 1 with the same settings (done at the end of this frame).</summary>
    public static void Restart()
    {
        if (current != null) current.restartRequested = true;
    }

    void LateUpdate()
    {
        if (!restartRequested) return;
        restartRequested = false;
        DoRestart(this);
    }

    static void DoRestart(ReefkeeperBootstrap old)
    {
        var settings = old;
        var go = new GameObject("Reefkeeper");
        go.SetActive(false);
        var fresh = go.AddComponent<ReefkeeperBootstrap>();
        fresh.algaeConfig = settings.algaeConfig;
        fresh.smallFishConfig = settings.smallFishConfig;
        fresh.predatorConfig = settings.predatorConfig;
        fresh.secondsPerDay = settings.secondsPerDay;
        fresh.randomSeed = settings.randomSeed;
        fresh.showTitleScreen = settings.showTitleScreen;
        fresh.showDebugPanel = settings.showDebugPanel;

        old.gameObject.SetActive(false);   // stops everything immediately and unsubscribes all listeners
        Destroy(old.gameObject);
        go.SetActive(true);                 // builds the new game
    }

    // ---------------- building ----------------

    void Build()
    {
        EventBus.ClearAll();
        Time.timeScale = 1f;
        if (randomSeed != 0) Random.InitState(randomSeed);

        var algaeCfg = algaeConfig ? algaeConfig : SpeciesConfig.CreateDefault(Species.Algae);
        var fishCfg = smallFishConfig ? smallFishConfig : SpeciesConfig.CreateDefault(Species.SmallFish);
        var predCfg = predatorConfig ? predatorConfig : SpeciesConfig.CreateDefault(Species.Predator);

        var cam = SetUpCamera();
        EnsureGlobalLight2D();
        EnsureEventSystem();

        // Systems: all on one GameObject. It is built inactive so every component exists before any Awake runs.
        var systems = new GameObject("Systems");
        systems.SetActive(false);
        systems.transform.SetParent(transform, false);
        systems.AddComponent<GameManager>();
        var env = systems.AddComponent<EnvironmentState>();
        var algae = systems.AddComponent<AlgaeGrowth>();
        algae.config = algaeCfg;
        var tracker = systems.AddComponent<PopulationTracker>();
        systems.AddComponent<ObjectPool>();
        var factory = systems.AddComponent<SpawnFactory>();
        factory.smallFishConfig = fishCfg;
        factory.predatorConfig = predCfg;
        systems.AddComponent<EventScheduler>();
        var actions = systems.AddComponent<ActionManager>();
        var dayCycle = systems.AddComponent<DayCycleManager>();
        dayCycle.secondsPerDay = secondsPerDay;
        if (showDebugPanel) systems.AddComponent<DebugHUD>();
        systems.SetActive(true);
        CreatureStateMachine.Tracker = tracker;

        // Scenery
        var scenery = new GameObject("Reef scenery").AddComponent<ReefScenery>();
        scenery.transform.SetParent(transform, false);
        scenery.Init(factory);

        // UI
        var canvas = BuildCanvas();
        var hud = canvas.gameObject.AddComponent<HUDController>();
        hud.Init(canvas.transform, actions, env, tracker, dayCycle);
        canvas.gameObject.AddComponent<PopulationGraph>().Init(hud.GraphPanel, tracker);
        canvas.gameObject.AddComponent<WhyTooltip>().Init(hud.ReefView, tracker, env, algae);
        canvas.gameObject.AddComponent<GameOverScreen>().Init(canvas.transform, tracker, env);
        if (showTitleScreen && !titleShown)
        {
            titleShown = true;
            canvas.gameObject.AddComponent<TitleScreen>().Init(canvas.transform);
        }

        // Camera keeps the reef inside the Reef View panel
        var fitter = cam.GetComponent<CameraFitter>();
        if (!fitter) fitter = cam.gameObject.AddComponent<CameraFitter>();
        fitter.Init(hud.ReefView, ReefScenery.WorldRect);

        // Audio
        var audio = new GameObject("Audio");
        audio.transform.SetParent(transform, false);
        audio.AddComponent<AudioManager>();
    }

    Camera SetUpCamera()
    {
        var cam = Camera.main;
        if (cam == null)
        {
            var go = new GameObject("Main Camera");
            go.tag = "MainCamera";
            cam = go.AddComponent<Camera>();
        }
        cam.orthographic = true;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = UIFactory.Page;
        cam.transform.rotation = Quaternion.identity;
        cam.transform.position = new Vector3(0f, 0f, -10f);
        if (!cam.GetComponent<Physics2DRaycaster>()) cam.gameObject.AddComponent<Physics2DRaycaster>();   // lets you click creatures
        if (FindFirstObjectByType<AudioListener>() == null) cam.gameObject.AddComponent<AudioListener>();
        return cam;
    }

    /// <summary>
    /// The Universal 2D template lights sprites with 2D lights. If the scene has no 2D light,
    /// add a Global Light 2D (found by name, so this also compiles in non-URP projects).
    /// </summary>
    void EnsureGlobalLight2D()
    {
        try
        {
            var type = System.Type.GetType("UnityEngine.Rendering.Universal.Light2D, Unity.RenderPipelines.Universal.Runtime");
            if (type == null || FindFirstObjectByType(type) != null) return;
            var go = new GameObject("Global Light 2D");
            go.transform.SetParent(transform, false);
            var light = go.AddComponent(type);
            var prop = type.GetProperty("lightType");
            if (prop != null && prop.CanWrite) prop.SetValue(light, System.Enum.Parse(prop.PropertyType, "Global"));
        }
        catch (System.Exception e)
        {
            Debug.LogWarning("[Reefkeeper] Could not add a Global Light 2D: " + e.Message);
        }
    }

    void EnsureEventSystem()
    {
        if (FindFirstObjectByType<EventSystem>() != null) return;
        var go = new GameObject("EventSystem");
        go.transform.SetParent(transform, false);
        go.AddComponent<EventSystem>();
#if ENABLE_INPUT_SYSTEM
        var module = go.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
        module.AssignDefaultActions();   // mouse clicks on UI and on creatures
#else
        go.AddComponent<StandaloneInputModule>();
#endif
    }

    Canvas BuildCanvas()
    {
        var go = new GameObject("Canvas", typeof(RectTransform));
        go.transform.SetParent(transform, false);
        var canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10;
        var scaler = go.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        go.AddComponent<GraphicRaycaster>();
        return canvas;
    }
}
