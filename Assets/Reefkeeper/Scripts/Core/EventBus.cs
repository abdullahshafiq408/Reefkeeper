using System;

/// <summary>
/// OBSERVER pattern. Senders raise events here; the HUD, graph, tooltip, game-over screen
/// and audio subscribe to them. Senders and listeners never reference each other directly.
///
/// Listeners subscribe in OnEnable and unsubscribe in OnDisable.
/// ClearAll() is called on every (re)start as a safety net.
/// </summary>
public static class EventBus
{
    public static event Action<int> DayStarted;                 // day number
    public static event Action<int> DayEnded;                   // day number
    public static event Action PopulationChanged;
    public static event Action<float> ReefHealthChanged;        // new reef health
    public static event Action<string, int> EventWarning;       // event name, day it will hit
    public static event Action<string> EventTriggered;          // event name
    public static event Action<ReefAction> ActionPerformed;
    public static event Action<Creature, DeathCause> CreatureDied;
    public static event Action<Creature> CreatureBorn;
    public static event Action<GameState> GameStateChanged;
    public static event Action GameWon;
    public static event Action<string> GameLost;                // human-readable reason

    public static void RaiseDayStarted(int day) => DayStarted?.Invoke(day);
    public static void RaiseDayEnded(int day) => DayEnded?.Invoke(day);
    public static void RaisePopulationChanged() => PopulationChanged?.Invoke();
    public static void RaiseReefHealthChanged(float health) => ReefHealthChanged?.Invoke(health);
    public static void RaiseEventWarning(string name, int day) => EventWarning?.Invoke(name, day);
    public static void RaiseEventTriggered(string name) => EventTriggered?.Invoke(name);
    public static void RaiseActionPerformed(ReefAction action) => ActionPerformed?.Invoke(action);
    public static void RaiseCreatureDied(Creature c, DeathCause cause) => CreatureDied?.Invoke(c, cause);
    public static void RaiseCreatureBorn(Creature c) => CreatureBorn?.Invoke(c);
    public static void RaiseGameStateChanged(GameState s) => GameStateChanged?.Invoke(s);
    public static void RaiseGameWon() => GameWon?.Invoke();
    public static void RaiseGameLost(string reason) => GameLost?.Invoke(reason);

    public static void ClearAll()
    {
        DayStarted = null; DayEnded = null; PopulationChanged = null; ReefHealthChanged = null;
        EventWarning = null; EventTriggered = null; ActionPerformed = null; CreatureDied = null;
        CreatureBorn = null; GameStateChanged = null; GameWon = null; GameLost = null;
    }
}
