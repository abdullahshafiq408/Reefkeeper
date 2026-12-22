using UnityEngine;

/// <summary>Title and how-to-play screen, shown once when the game starts.</summary>
public class TitleScreen : MonoBehaviour
{
    GameObject root;

    public void Init(Transform canvas)
    {
        var dim = UIFactory.MakeImage("Title screen", canvas, Vector2.zero, Vector2.one, new Color(0.05f, 0.12f, 0.2f, 0.85f), false, true);
        root = dim.gameObject;
        var card = UIFactory.MakePanel("Card", root.transform, new Vector2(0.22f, 0.1f), new Vector2(0.78f, 0.9f), Color.white, UIFactory.Navy, 4f, true);

        UIFactory.MakeText("Title", card.transform, new Vector2(0.05f, 0.84f), new Vector2(0.95f, 0.97f), "REEFKEEPER", 72, UIFactory.Navy, TextAnchor.MiddleCenter, FontStyle.Bold);
        UIFactory.MakeText("Subtitle", card.transform, new Vector2(0.05f, 0.77f), new Vector2(0.95f, 0.85f),
            "Keep a damaged coral reef balanced for 30 days", 28, new Color(0.3f, 0.35f, 0.45f), TextAnchor.MiddleCenter, FontStyle.Italic);

        string how =
            "You are the caretaker of a reef damaged by pollution and rising temperatures. You cannot control the creatures. They swim, eat, flee, breed and starve on their own.\n\n" +
            "<b>Each day</b>\n" +
            "1. Look at the reef and the population graph to find out what is going wrong.\n" +
            "2. Spend up to 3 action points: Plant Algae, Add Small Fish, Remove Predators, Cool Water or Clean Pollution. Every action has a drawback.\n" +
            "3. Press <b>Start Day</b> and watch what happens.\n\n" +
            "<b>Win:</b> on Day 30, algae ≥ 20, small fish ≥ 10, predators ≥ 2 and reef health ≥ 40.\n" +
            "<b>Lose:</b> any species goes extinct, or reef health reaches 0.\n\n" +
            "Random events (heatwave, oil spill, algae bloom) are announced one day ahead. " +
            "Click any creature or any day on the graph to see <b>why</b> things are happening.";
        var text = UIFactory.MakeText("How to play", card.transform, new Vector2(0.07f, 0.2f), new Vector2(0.93f, 0.76f), how, 24, UIFactory.DarkText, TextAnchor.UpperLeft);
        text.resizeTextForBestFit = true;
        text.resizeTextMinSize = 12;
        text.resizeTextMaxSize = 24;
        text.verticalOverflow = VerticalWrapMode.Truncate;

        UIFactory.MakeButton("Start", card.transform, new Vector2(0.3f, 0.05f), new Vector2(0.7f, 0.16f), UIFactory.ButtonBlue, "START CARETAKING", 30, Close);
        root.transform.SetAsLastSibling();
    }

    void Close()
    {
        if (root) root.SetActive(false);
    }
}
