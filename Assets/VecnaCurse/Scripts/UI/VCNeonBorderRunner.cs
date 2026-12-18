using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// While pointed at, a short neon streak runs round the card border, corner to corner, lap after lap.
/// The streak is a chain of small images that fade from a bright head to a dim tail.
/// </summary>
public class VCNeonBorderRunner : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [SerializeField] private Image[] trail = new Image[0];
    [SerializeField] private Vector2 size = new Vector2(530f, 303f);
    [SerializeField] private Color colour = Color.cyan;
    [SerializeField] private float speed = 420f;
    [SerializeField] private float gap = 14f;

    float distance, intensity, target;

    public void OnPointerEnter(PointerEventData e) { target = 1f; distance = 0f; }
    public void OnPointerExit(PointerEventData e) => target = 0f;
    void OnDisable() { target = intensity = 0f; Apply(); }

    void Update()
    {
        float dt = Time.unscaledDeltaTime;
        intensity = Mathf.MoveTowards(intensity, target, dt * 5f);
        if (intensity > 0f) distance += speed * dt;
        Apply();
    }

    void Apply()
    {
        float lap = 2f * (size.x + size.y);
        for (int i = 0; i < trail.Length; i++)
        {
            Image piece = trail[i];
            if (piece == null) continue;
            piece.enabled = intensity > 0.01f;
            if (!piece.enabled) continue;
            float s = Mathf.Repeat(distance - i * gap, lap);
            piece.rectTransform.anchoredPosition = PointAt(s, out bool horizontal);
            piece.rectTransform.localRotation = Quaternion.Euler(0f, 0f, horizontal ? 0f : 90f);
            Color c = colour;
            c.a = intensity * (1f - (float)i / trail.Length);
            piece.color = c;
        }
    }

    // Clockwise from the top-left corner.
    Vector2 PointAt(float s, out bool horizontal)
    {
        float w = size.x, h = size.y, x0 = -w * 0.5f, y0 = h * 0.5f;
        horizontal = true;
        if (s < w) return new Vector2(x0 + s, y0);
        s -= w; horizontal = false;
        if (s < h) return new Vector2(-x0, y0 - s);
        s -= h; horizontal = true;
        if (s < w) return new Vector2(-x0 - s, -y0);
        s -= w; horizontal = false;
        return new Vector2(x0, -y0 + s);
    }
}
