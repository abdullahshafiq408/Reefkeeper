using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Shows win or lose when GameWon or GameLost is raised, explains the cause
/// (for example "Small fish went extinct on Day 19 ..."), and offers an immediate restart.
/// "Look at the graph" closes the overlay so the player can inspect what happened.
/// </summary>
public class GameOverScreen : MonoBehaviour
{
    PopulationTracker tracker;
    EnvironmentState env;
    GameObject root;
    Text title, reason, stats;

    public void Init(Transform canvas, PopulationTracker t, EnvironmentState e)
    {
        tracker = t; env = e;

        var dim = UIFactory.MakeImage("Game over", canvas, Vector2.zero, Vector2.one, new Color(0.05f, 0.1f, 0.16f, 0.7f), false, true);
        root = dim.gameObject;
        var card = UIFactory.MakePanel("Card", root.transform, new Vector2(0.27f, 0.2f), new Vector2(0.73f, 0.82f), Color.white, UIFactory.Navy, 4f, true);

        title = UIFactory.MakeText("Title", card.transform, new Vector2(0.05f, 0.8f), new Vector2(0.95f, 0.96f), "", 56, UIFactory.Navy, TextAnchor.MiddleCenter, FontStyle.Bold);
        reason = UIFactory.MakeText("Reason", card.transform, new Vector2(0.07f, 0.38f), new Vector2(0.93f, 0.8f), "", 28, UIFactory.DarkText, TextAnchor.MiddleCenter);
        reason.resizeTextForBestFit = true;
        reason.resizeTextMinSize = 14;
        reason.resizeTextMaxSize = 28;
        reason.verticalOverflow = VerticalWrapMode.Truncate;
        stats = UIFactory.MakeText("Stats", card.transform, new Vector2(0.05f, 0.24f), new Vector2(0.95f, 0.38f), "", 22, new Color(0.35f, 0.38f, 0.45f), TextAnchor.MiddleCenter);

        UIFactory.MakeButton("Play again", card.transform, new Vector2(0.08f, 0.05f), new Vector2(0.48f, 0.19f), UIFactory.ButtonBlue, "PLAY AGAIN", 28, Restart);
        UIFactory.MakeButton("Look at graph", card.transform, new Vector2(0.52f, 0.05f), new Vector2(0.92f, 0.19f), new Color(0.4f, 0.47f, 0.56f), "Look at the graph", 24, Close);

        root.SetActive(false);
    }

    void OnEnable()
    {
        EventBus.GameWon += OnWon;
        EventBus.GameLost += OnLost;
    }

    void OnDisable()
    {
        EventBus.GameWon -= OnWon;
        EventBus.GameLost -= OnLost;
    }

    void OnWon() => Show(true);
    void OnLost(string _) => Show(false);

    void Show(bool won)
    {
        var gm = GameManager.Instance;
        if (root == null || gm == null) return;
        title.text = gm.EndTitle;
        title.color = won ? new Color(0.15f, 0.6f, 0.35f) : UIFactory.AlertRed;
        reason.text = gm.EndReason;
        stats.text = $"Day {gm.Day}  ·  Algae {tracker.AlgaeCount}  ·  Small fish {tracker.Count(Species.SmallFish)}  ·  " +
                     $"Predators {tracker.Count(Species.Predator)}  ·  Reef health {env.ReefHealth:0}";
        root.SetActive(true);
        root.transform.SetAsLastSibling();
    }

    void Restart()
    {
        if (GameManager.Instance) GameManager.Instance.Restart();
    }

    void Close()
    {
        if (root) root.SetActive(false);
    }
}
