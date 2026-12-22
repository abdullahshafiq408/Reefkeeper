using UnityEngine;

/// <summary>
/// Static reef decoration: water, sand, coral, light rays and ambient bubbles.
/// (Coral is a visual element, as in the proposal scope.)
/// </summary>
public class ReefScenery : MonoBehaviour
{
    /// <summary>The visible reef in world units. CameraFitter fits this rectangle into the Reef View panel.</summary>
    public static readonly Rect WorldRect = new Rect(-8f, -4.6f, 16f, 9f);

    public static readonly Color WaterColor = new Color(0.75f, 0.9f, 0.95f);
    public static readonly Color SandColor = new Color(0.92f, 0.84f, 0.65f);
    public static readonly Color CoralColor = new Color(0.94f, 0.55f, 0.55f);

    SpawnFactory factory;
    float bubbleTimer;

    public void Init(SpawnFactory f)
    {
        factory = f;
        Rect w = WorldRect;

        Quad("Water", new Vector2(w.center.x, w.center.y), new Vector2(w.width, w.height), WaterColor, -20);
        Quad("Deep water", new Vector2(w.center.x, w.yMax - 1.2f), new Vector2(w.width, 2.4f), new Color(0.82f, 0.94f, 0.98f), -19);

        // light rays
        for (int i = 0; i < 4; i++)
        {
            var ray = Quad("Light ray", new Vector2(-5.5f + i * 3.8f, 1.5f), new Vector2(0.6f, 9f), new Color(1f, 1f, 1f, 0.12f), -18);
            ray.transform.rotation = Quaternion.Euler(0f, 0f, -18f);
        }

        // sand
        Quad("Sand", new Vector2(w.center.x, w.yMin + 0.5f), new Vector2(w.width, 1.0f), SandColor, -6);
        for (int i = 0; i < 5; i++)
        {
            var mound = MakeSprite("Sand mound", SpriteMaker.Circle, new Vector2(-7f + i * 3.6f, w.yMin + 0.95f), new Vector2(3.4f, 0.7f), SandColor, -6);
            mound.transform.localScale = new Vector3(Random.Range(2.6f, 3.8f), Random.Range(0.5f, 0.8f), 1f);
        }

        // coral (decoration)
        float[] coralX = { -6.4f, -1.2f, 3.4f, 6.6f };
        foreach (float x in coralX)
        {
            MakeSprite("Coral", SpriteMaker.Circle, new Vector2(x, w.yMin + 1.05f), new Vector2(0.9f, 0.75f), CoralColor, -4);
            MakeSprite("Coral", SpriteMaker.Circle, new Vector2(x + 0.45f, w.yMin + 0.85f), new Vector2(0.6f, 0.5f), CoralColor * 0.95f, -4);
        }
    }

    void Update()
    {
        if (factory == null) return;
        bubbleTimer -= Time.deltaTime;
        if (bubbleTimer > 0f) return;
        bubbleTimer = Random.Range(0.6f, 1.6f);
        var area = SpawnFactory.ReefArea;
        factory.SpawnBubbles(new Vector3(Random.Range(area.xMin, area.xMax), area.yMin - 0.4f, 0f), Random.Range(1, 4));
    }

    GameObject Quad(string name, Vector2 center, Vector2 size, Color color, int order)
    {
        return MakeSprite(name, SpriteMaker.Square, center, size, color, order);
    }

    GameObject MakeSprite(string name, Sprite sprite, Vector2 center, Vector2 size, Color color, int order)
    {
        var go = new GameObject(name);
        go.transform.SetParent(transform, false);
        go.transform.position = new Vector3(center.x, center.y, 0f);
        float baseW = sprite.bounds.size.x, baseH = sprite.bounds.size.y;
        go.transform.localScale = new Vector3(size.x / baseW, size.y / baseH, 1f);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.color = color;
        sr.sortingOrder = order;
        return go;
    }
}
