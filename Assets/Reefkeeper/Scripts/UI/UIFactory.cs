using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

/// <summary>
/// Small helpers that build uGUI elements in code (so no UI prefabs or scene setup are needed).
/// Anchors are fractions of the parent (0..1), like in the Unity Rect Transform inspector.
/// </summary>
public static class UIFactory
{
    public static readonly Color Navy = new Color(0.13f, 0.23f, 0.34f);
    public static readonly Color Page = new Color(0.95f, 0.96f, 0.975f);
    public static readonly Color ButtonBlue = new Color(0.18f, 0.46f, 0.71f);
    public static readonly Color BannerYellow = new Color(1f, 0.87f, 0.54f);
    public static readonly Color BannerBorder = new Color(0.72f, 0.55f, 0.05f);
    public static readonly Color AlertRed = new Color(0.85f, 0.2f, 0.2f);
    public static readonly Color GoodGreen = new Color(0.3f, 0.77f, 0.55f);
    public static readonly Color DarkText = new Color(0.12f, 0.14f, 0.18f);

    static Font font;
    public static Font Font
    {
        get
        {
            if (!font) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            return font;
        }
    }

    public static RectTransform MakeRect(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        return rt;
    }

    public static Image MakeImage(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Color color, bool rounded = true, bool raycast = false)
    {
        var rt = MakeRect(name, parent, anchorMin, anchorMax);
        var img = rt.gameObject.AddComponent<Image>();
        img.color = color;
        if (rounded)
        {
            img.sprite = SpriteMaker.RoundedRect;
            img.type = Image.Type.Sliced;
        }
        img.raycastTarget = raycast;
        return img;
    }

    /// <summary>A rounded panel with a coloured border. Returns the inner (fill) image.</summary>
    public static Image MakePanel(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Color fill, Color border, float borderPx = 3f, bool raycast = false)
    {
        var outer = MakeImage(name, parent, anchorMin, anchorMax, border, true, raycast);
        var inner = MakeImage("Fill", outer.transform, Vector2.zero, Vector2.one, fill, true, false);
        inner.rectTransform.offsetMin = new Vector2(borderPx, borderPx);
        inner.rectTransform.offsetMax = new Vector2(-borderPx, -borderPx);
        return inner;
    }

    public static Text MakeText(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, string text, int size,
        Color color, TextAnchor align = TextAnchor.MiddleLeft, FontStyle style = FontStyle.Normal, float padding = 0f)
    {
        var rt = MakeRect(name, parent, anchorMin, anchorMax);
        rt.offsetMin = new Vector2(padding, 0f);
        rt.offsetMax = new Vector2(-padding, 0f);
        var t = rt.gameObject.AddComponent<Text>();
        t.font = Font;
        t.text = text;
        t.fontSize = size;
        t.color = color;
        t.alignment = align;
        t.fontStyle = style;
        t.supportRichText = true;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.raycastTarget = false;
        return t;
    }

    /// <summary>A rounded button. The label is the first Text child.</summary>
    public static Button MakeButton(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Color color,
        string label, int fontSize, UnityAction onClick)
    {
        var img = MakeImage(name, parent, anchorMin, anchorMax, color, true, true);
        var b = img.gameObject.AddComponent<Button>();
        b.targetGraphic = img;
        var colors = b.colors;
        colors.highlightedColor = new Color(1.1f, 1.1f, 1.1f, 1f);
        colors.pressedColor = new Color(0.8f, 0.8f, 0.8f, 1f);
        colors.disabledColor = new Color(0.6f, 0.6f, 0.65f, 0.55f);
        b.colors = colors;
        if (onClick != null) b.onClick.AddListener(onClick);
        MakeText("Label", img.transform, Vector2.zero, Vector2.one, label, fontSize, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold, 8f);
        return b;
    }

    public static string Hex(Color c) => ColorUtility.ToHtmlStringRGB(c);
}
