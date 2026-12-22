using UnityEngine;

/// <summary>
/// Draws every sprite the game needs in code (fish, seaweed, bubbles, UI panels),
/// so the project needs no image files. Sprites are white so they can be tinted.
/// To use real art instead, assign a Sprite in the SpeciesConfig assets.
/// </summary>
public static class SpriteMaker
{
    static Sprite square, circle, ring, fish, seaweed, rounded, roundedFrame;

    public static Sprite Square => square ? square : (square = Make(BuildSquare(), 4, 4, new Vector2(0.5f, 0.5f), 4));
    public static Sprite Circle => circle ? circle : (circle = Make(BuildCircle(64), 64, 64, new Vector2(0.5f, 0.5f), 64));
    public static Sprite Ring => ring ? ring : (ring = Make(BuildRing(128), 128, 128, new Vector2(0.5f, 0.5f), 128));
    public static Sprite Fish => fish ? fish : (fish = Make(BuildFish(128, 64), 128, 64, new Vector2(0.5f, 0.5f), 128));
    public static Sprite Seaweed => seaweed ? seaweed : (seaweed = Make(BuildSeaweed(32, 128), 32, 128, new Vector2(0.5f, 0f), 128));
    public static Sprite RoundedRect => rounded ? rounded : (rounded = MakeSliced(BuildRounded(48, 14f, 0f), 48, 16));
    public static Sprite RoundedFrame => roundedFrame ? roundedFrame : (roundedFrame = MakeSliced(BuildRounded(48, 14f, 4f), 48, 16));

    static Sprite Make(Color32[] px, int w, int h, Vector2 pivot, float ppu)
    {
        var tex = NewTexture(px, w, h);
        return Sprite.Create(tex, new Rect(0, 0, w, h), pivot, ppu, 0, SpriteMeshType.FullRect);
    }

    static Sprite MakeSliced(Color32[] px, int size, int border)
    {
        var tex = NewTexture(px, size, size);
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0,
            SpriteMeshType.FullRect, new Vector4(border, border, border, border));
    }

    static Texture2D NewTexture(Color32[] px, int w, int h)
    {
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp,
            name = "Reefkeeper generated"
        };
        tex.SetPixels32(px);
        tex.Apply();
        return tex;
    }

    static Color32 C(float v, float a) => new Color32((byte)(v * 255), (byte)(v * 255), (byte)(v * 255), (byte)(Mathf.Clamp01(a) * 255));

    static Color32[] BuildSquare()
    {
        var px = new Color32[16];
        for (int i = 0; i < px.Length; i++) px[i] = C(1f, 1f);
        return px;
    }

    static Color32[] BuildCircle(int s)
    {
        var px = new Color32[s * s];
        float r = s / 2f - 1f;
        for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(s / 2f, s / 2f));
                px[y * s + x] = C(1f, r - d + 0.5f);
            }
        return px;
    }

    /// <summary>Dashed red selection circle, like the proposal sketch.</summary>
    static Color32[] BuildRing(int s)
    {
        var px = new Color32[s * s];
        float r = s / 2f - 4f;
        const float thickness = 6f;
        for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                float dx = x + 0.5f - s / 2f, dy = y + 0.5f - s / 2f;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                float edge = thickness / 2f - Mathf.Abs(d - r);
                float angle = Mathf.Atan2(dy, dx) + Mathf.PI;
                bool dash = ((int)(angle / (2f * Mathf.PI) * 18f)) % 2 == 0;
                px[y * s + x] = C(1f, dash ? edge + 0.5f : 0f);
            }
        return px;
    }

    /// <summary>A simple side-view fish facing RIGHT: oval body, triangle tail, dark eye.</summary>
    static Color32[] BuildFish(int w, int h)
    {
        var px = new Color32[w * h];
        float cx = 76f, cy = h / 2f, rx = 46f, ry = 22f;
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float fx = x + 0.5f, fy = y + 0.5f;
                Color32 col = C(1f, 0f);

                // tail
                float tailHalf = (40f - fx) * (24f / 34f);
                if (fx >= 6f && fx <= 40f && Mathf.Abs(fy - cy) <= tailHalf)
                {
                    bool tailEdge = Mathf.Abs(fy - cy) > tailHalf - 2.5f || fx < 8.5f;
                    col = tailEdge ? C(0.55f, 1f) : C(0.92f, 1f);
                }

                // body
                float nx = (fx - cx) / rx, ny = (fy - cy) / ry;
                float d = Mathf.Sqrt(nx * nx + ny * ny);
                if (d <= 1f)
                {
                    float alpha = Mathf.Clamp01((1f - d) * rx);
                    bool outline = d > 1f - 3f / ry;
                    var bodyCol = outline ? C(0.55f, alpha) : C(1f, 1f);
                    // small fin line
                    if (!outline && Mathf.Abs(fx - 70f) < 1.5f && fy < cy + 10f && fy > cy - 10f) bodyCol = C(0.82f, 1f);
                    col = alpha < 1f && col.a > 0 ? Color32.Lerp(col, bodyCol, alpha) : bodyCol;
                }

                // eye
                float ex = fx - 102f, ey = fy - (cy + 5f);
                if (ex * ex + ey * ey <= 20f) col = new Color32(25, 25, 30, 255);

                px[y * w + x] = col;
            }
        return px;
    }

    static Color32[] BuildSeaweed(int w, int h)
    {
        var px = new Color32[w * h];
        for (int y = 0; y < h; y++)
        {
            float t = y / (float)h;
            float center = w / 2f + 6f * Mathf.Sin(t * Mathf.PI * 3f);
            float half = 7f * (1f - 0.65f * t) + 1f;
            for (int x = 0; x < w; x++)
            {
                float d = Mathf.Abs(x + 0.5f - center);
                float shade = d > half - 2f ? 0.75f : 1f;
                px[y * w + x] = C(shade, half - d + 0.5f);
            }
        }
        return px;
    }

    /// <summary>Rounded rectangle for UI panels; thickness > 0 makes an outline-only frame.</summary>
    static Color32[] BuildRounded(int s, float radius, float thickness)
    {
        var px = new Color32[s * s];
        for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                float fx = x + 0.5f, fy = y + 0.5f;
                float qx = Mathf.Max(Mathf.Max(radius - fx, fx - (s - radius)), 0f);
                float qy = Mathf.Max(Mathf.Max(radius - fy, fy - (s - radius)), 0f);
                float outside = Mathf.Sqrt(qx * qx + qy * qy) - radius;   // signed distance-ish
                float inset = Mathf.Min(Mathf.Min(fx, s - fx), Mathf.Min(fy, s - fy));
                float distIn = (qx > 0f && qy > 0f) ? -outside : Mathf.Min(inset, -outside);
                float alpha = Mathf.Clamp01(distIn + 0.5f);
                if (thickness > 0f) alpha *= Mathf.Clamp01(thickness - distIn + 0.5f);
                px[y * s + x] = C(1f, alpha);
            }
        return px;
    }
}
