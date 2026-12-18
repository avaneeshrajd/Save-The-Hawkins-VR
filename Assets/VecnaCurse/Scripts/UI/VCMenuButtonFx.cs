using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Terminal-style feedback for a Home menu button. When pointed at, the fill glows, the button
/// grows slightly, a "&gt;" marker shows, a soft beep plays and the controllers buzz lightly.
/// A press flashes the fill.
/// </summary>
public class VCMenuButtonFx : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler
{
    [SerializeField] private Image fill;
    [SerializeField] private Graphic[] edges = new Graphic[0];
    [SerializeField] private TMP_Text label;
    [SerializeField] private GameObject marker;
    [SerializeField] private AudioSource hoverSource;
    [SerializeField] private Color fillColour = new Color(0.85f, 0.1f, 0.05f, 1f);
    [SerializeField] private Color labelIdle = new Color(1f, 0.86f, 0.8f);
    [SerializeField] private Color edgeIdle = new Color(0.8f, 0.12f, 0.06f, 0.75f);
    [SerializeField] private Color labelHover = Color.white;
    [SerializeField] private Color edgeHover = Color.white;

    float hover, target, flash;

    void OnEnable()
    {
        hover = target = flash = 0f;
        Apply();
    }

    public void OnPointerEnter(PointerEventData e)
    {
        if (TryGetComponent(out Selectable s) && !s.interactable) return;
        target = 1f;
        if (hoverSource != null) hoverSource.Play();
        VCHaptics.Pulse(0.12f, 0.03f);
    }

    public void OnPointerExit(PointerEventData e) => target = 0f;

    public void OnPointerDown(PointerEventData e)
    {
        if (TryGetComponent(out Selectable s) && !s.interactable) return;
        flash = 1f;
        VCHaptics.Pulse(0.35f, 0.06f);
    }

    void Update()
    {
        float dt = Time.unscaledDeltaTime;
        hover = Mathf.MoveTowards(hover, target, dt * 8f);
        flash = Mathf.MoveTowards(flash, 0f, dt * 4f);
        Apply();
    }

    void Apply()
    {
        if (fill != null)
        {
            Color c = fillColour;
            c.a = Mathf.Clamp01(0.06f + 0.5f * hover + 0.45f * flash);
            fill.color = c;
        }
        foreach (Graphic g in edges)
            if (g != null) g.color = Color.Lerp(edgeIdle, edgeHover, Mathf.Max(hover * 0.6f, flash));
        if (label != null) label.color = Color.Lerp(labelIdle, labelHover, hover);
        if (marker != null) marker.SetActive(hover > 0.4f);
        transform.localScale = Vector3.one * (1f + 0.05f * hover);
    }
}
