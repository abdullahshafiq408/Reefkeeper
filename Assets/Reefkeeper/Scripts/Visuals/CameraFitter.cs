using UnityEngine;

/// <summary>
/// Keeps the reef (ReefScenery.WorldRect) exactly inside the "Reef View" panel of the UI,
/// for any screen size or Game-view aspect ratio.
/// </summary>
[RequireComponent(typeof(Camera))]
public class CameraFitter : MonoBehaviour
{
    RectTransform reefView;
    Rect world;
    Camera cam;
    readonly Vector3[] corners = new Vector3[4];

    public void Init(RectTransform view, Rect worldRect)
    {
        reefView = view;
        world = worldRect;
        cam = GetComponent<Camera>();
        cam.orthographic = true;
        Fit();
    }

    void LateUpdate() => Fit();

    void Fit()
    {
        if (reefView == null || cam == null || Screen.height <= 0) return;

        reefView.GetWorldCorners(corners);       // for a Screen Space Overlay canvas these are screen pixels
        float px0 = corners[0].x, py0 = corners[0].y, px1 = corners[2].x, py1 = corners[2].y;
        float pw = px1 - px0, ph = py1 - py0;
        if (pw < 10f || ph < 10f) return;

        // world units per screen pixel, so that the whole reef fits inside the panel
        float unitsPerPixel = Mathf.Max(world.width / pw, world.height / ph);
        cam.orthographicSize = unitsPerPixel * Screen.height / 2f;

        float panelCenterX = (px0 + px1) / 2f, panelCenterY = (py0 + py1) / 2f;
        float camX = world.center.x - (panelCenterX - Screen.width / 2f) * unitsPerPixel;
        float camY = world.center.y - (panelCenterY - Screen.height / 2f) * unitsPerPixel;
        transform.position = new Vector3(camX, camY, -10f);
    }
}
