using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Live population graph: algae, small fish and predators (×8 so they are visible),
/// with an extinction danger line. Redraws when PopulationChanged is raised.
/// Clicking a day asks WhyTooltip to explain what changed that day.
/// </summary>
public class PopulationGraph : MonoBehaviour
{
    public const float MaxY = 160f;
    public const float PredatorScale = 8f;

    PopulationTracker tracker;
    GraphLines lines;
    Text title;

    public void Init(RectTransform panel, PopulationTracker t)
    {
        tracker = t;

        title = UIFactory.MakeText("Title", panel, new Vector2(0.04f, 0.92f), new Vector2(0.98f, 0.99f), "POPULATION GRAPH (live)", 24, UIFactory.DarkText, TextAnchor.MiddleLeft, FontStyle.Bold);

        // legend
        AddLegend(panel, 0, GraphLines.AlgaeColor, "Algae");
        AddLegend(panel, 1, GraphLines.FishColor, "Small fish");
        AddLegend(panel, 2, GraphLines.PredatorColor, $"Predators (×{PredatorScale:0})");

        // plot area
        Vector2 plotMin = new Vector2(0.15f, 0.15f), plotMax = new Vector2(0.96f, 0.76f);
        var plot = UIFactory.MakeRect("Plot", panel, plotMin, plotMax);
        if (!plot.GetComponent<CanvasRenderer>()) plot.gameObject.AddComponent<CanvasRenderer>();
        lines = plot.gameObject.AddComponent<GraphLines>();
        lines.tracker = tracker;
        lines.DayClicked = OnDayClicked;

        // y labels
        for (int v = 0; v <= (int)MaxY; v += 40)
        {
            float y = Mathf.Lerp(plotMin.y, plotMax.y, v / MaxY);
            UIFactory.MakeText("Y " + v, panel, new Vector2(0.02f, y - 0.02f), new Vector2(plotMin.x - 0.015f, y + 0.02f), v.ToString(), 18, UIFactory.DarkText, TextAnchor.MiddleRight);
        }
        var yTitle = UIFactory.MakeText("Y title", panel, new Vector2(0f, 0.4f), new Vector2(0.06f, 0.52f), "", 18, UIFactory.DarkText, TextAnchor.MiddleCenter);
        yTitle.text = "Pop.";

        // x labels
        int[] days = { 0, 5, 10, 15, 20, 25, 30 };
        foreach (int d in days)
        {
            float x = Mathf.Lerp(plotMin.x, plotMax.x, d / (float)GameManager.LastDay);
            UIFactory.MakeText("X " + d, panel, new Vector2(x - 0.04f, 0.095f), new Vector2(x + 0.04f, 0.145f), d.ToString(), 18, UIFactory.DarkText, TextAnchor.MiddleCenter);
        }
        UIFactory.MakeText("X title", panel, new Vector2(0.4f, 0.055f), new Vector2(0.7f, 0.1f), "Day", 20, UIFactory.DarkText, TextAnchor.MiddleCenter);

        // danger line label
        float dangerY = Mathf.Lerp(plotMin.y, plotMax.y, GraphLines.DangerValue / MaxY);
        UIFactory.MakeText("Danger label", panel, new Vector2(plotMin.x + 0.01f, dangerY + 0.003f), new Vector2(0.9f, dangerY + 0.04f),
            "extinction danger line", 16, new Color(0.45f, 0.45f, 0.5f), TextAnchor.LowerLeft);

        UIFactory.MakeText("Hint", panel, new Vector2(0.04f, 0.008f), new Vector2(0.98f, 0.055f),
            "Click a day on the graph to see what caused each change", 18, new Color(0.35f, 0.38f, 0.45f), TextAnchor.MiddleLeft, FontStyle.Italic);

        Redraw();
    }

    void AddLegend(Transform panel, int row, Color c, string label)
    {
        float y1 = 0.9f - row * 0.045f, y0 = y1 - 0.04f;
        UIFactory.MakeImage("Legend line", panel, new Vector2(0.56f, (y0 + y1) / 2f - 0.004f), new Vector2(0.63f, (y0 + y1) / 2f + 0.004f), c, false);
        UIFactory.MakeText("Legend " + label, panel, new Vector2(0.645f, y0), new Vector2(0.99f, y1), label, 18, UIFactory.DarkText);
    }

    void OnEnable() => EventBus.PopulationChanged += Redraw;
    void OnDisable() => EventBus.PopulationChanged -= Redraw;

    void Redraw()
    {
        if (lines == null || tracker == null) return;
        lines.SetVerticesDirty();
        var h = tracker.History;
        if (h.Count > 0)
        {
            var last = h[h.Count - 1];
            title.text = $"POPULATION GRAPH (live)   <size=18>algae {last.algae} · fish {last.smallFish} · predators {last.predators}</size>";
        }
    }

    void OnDayClicked(int index)
    {
        if (WhyTooltip.Instance) WhyTooltip.Instance.ShowDay(index);
    }
}

/// <summary>Draws the graph lines as a UI mesh (no textures or packages needed).</summary>
public class GraphLines : MaskableGraphic, IPointerClickHandler
{
    public static readonly Color AlgaeColor = new Color(0.18f, 0.55f, 0.34f);
    public static readonly Color FishColor = new Color(0.96f, 0.65f, 0.14f);
    public static readonly Color PredatorColor = new Color(0.36f, 0.42f, 0.75f);
    static readonly Color GridColor = new Color(0.88f, 0.9f, 0.93f);
    static readonly Color AxisColor = new Color(0.25f, 0.27f, 0.32f);
    static readonly Color DangerColor = new Color(0.55f, 0.55f, 0.6f);
    public const float DangerValue = 10f;

    public PopulationTracker tracker;
    public System.Action<int> DayClicked;
    int selectedDay = -1;

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        Rect r = GetPixelAdjustedRect();

        for (int v = 40; v <= (int)PopulationGraph.MaxY; v += 40) Line(vh, P(r, 0, v), P(r, GameManager.LastDay, v), GridColor, 1.5f);
        Line(vh, new Vector2(r.xMin, r.yMin), new Vector2(r.xMin, r.yMax), AxisColor, 2f);
        Line(vh, new Vector2(r.xMin, r.yMin), new Vector2(r.xMax, r.yMin), AxisColor, 2f);

        for (float d = 0f; d < GameManager.LastDay; d += 0.6f)
            Line(vh, P(r, d, DangerValue), P(r, Mathf.Min(d + 0.3f, GameManager.LastDay), DangerValue), DangerColor, 2f);

        if (selectedDay >= 0)
            Line(vh, P(r, selectedDay, 0), P(r, selectedDay, PopulationGraph.MaxY), new Color(0.85f, 0.2f, 0.2f, 0.6f), 2f);

        if (tracker == null) return;
        var h = tracker.History;
        Series(vh, r, h, 0, AlgaeColor);
        Series(vh, r, h, 1, FishColor);
        Series(vh, r, h, 2, PredatorColor);
    }

    static float Value(PopulationTracker.DayRecord d, int which)
    {
        switch (which)
        {
            case 0: return d.algae;
            case 1: return d.smallFish;
            default: return d.predators * PopulationGraph.PredatorScale;
        }
    }

    void Series(VertexHelper vh, Rect r, List<PopulationTracker.DayRecord> h, int which, Color c)
    {
        for (int i = 1; i < h.Count; i++)
            Line(vh, P(r, h[i - 1].day, Value(h[i - 1], which)), P(r, h[i].day, Value(h[i], which)), c, 4f);
        for (int i = 0; i < h.Count; i++)
            Dot(vh, P(r, h[i].day, Value(h[i], which)), c, 4.5f);
    }

    static Vector2 P(Rect r, float day, float value)
    {
        return new Vector2(r.xMin + r.width * day / GameManager.LastDay,
                           r.yMin + r.height * Mathf.Clamp01(value / PopulationGraph.MaxY));
    }

    static void Line(VertexHelper vh, Vector2 a, Vector2 b, Color c, float width)
    {
        Vector2 dir = b - a;
        if (dir.sqrMagnitude < 0.0001f) return;
        dir.Normalize();
        Vector2 n = new Vector2(-dir.y, dir.x) * width * 0.5f;
        Quad(vh, a - n, a + n, b + n, b - n, c);
    }

    static void Dot(VertexHelper vh, Vector2 p, Color c, float s)
    {
        Quad(vh, p + new Vector2(-s, -s), p + new Vector2(-s, s), p + new Vector2(s, s), p + new Vector2(s, -s), c);
    }

    static void Quad(VertexHelper vh, Vector2 p0, Vector2 p1, Vector2 p2, Vector2 p3, Color c)
    {
        int i = vh.currentVertCount;
        UIVertex v = UIVertex.simpleVert;
        v.color = c;
        v.position = p0; vh.AddVert(v);
        v.position = p1; vh.AddVert(v);
        v.position = p2; vh.AddVert(v);
        v.position = p3; vh.AddVert(v);
        vh.AddTriangle(i, i + 1, i + 2);
        vh.AddTriangle(i + 2, i + 3, i);
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (tracker == null || tracker.History.Count == 0) return;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform, eventData.position, eventData.pressEventCamera, out Vector2 local)) return;

        Rect r = GetPixelAdjustedRect();
        int day = Mathf.Clamp(Mathf.RoundToInt((local.x - r.xMin) / r.width * GameManager.LastDay), 0, GameManager.LastDay);
        int last = tracker.History[tracker.History.Count - 1].day;
        if (day > last) day = last;
        int index = tracker.History.FindIndex(x => x.day == day);
        if (index < 0) return;

        selectedDay = day;
        SetVerticesDirty();
        DayClicked?.Invoke(index);
    }
}
