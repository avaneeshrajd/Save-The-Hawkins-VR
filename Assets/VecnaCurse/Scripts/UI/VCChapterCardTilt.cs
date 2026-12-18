using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>Tilts the centre chapter card a few degrees toward where the controller ray hits it.</summary>
public class VCChapterCardTilt : MonoBehaviour, IPointerMoveHandler, IPointerExitHandler
{
    [SerializeField] private float maxDegrees = 9f;

    public bool Active { get; set; }
    Vector2 target, current;

    public void OnPointerMove(PointerEventData e)
    {
        if (!Active) return;
        var rect = (RectTransform)transform;
        Vector3 local = transform.InverseTransformPoint(e.pointerCurrentRaycast.worldPosition);
        target = new Vector2(Mathf.Clamp(local.x / (rect.rect.width * 0.5f), -1f, 1f), Mathf.Clamp(local.y / (rect.rect.height * 0.5f), -1f, 1f));
    }

    public void OnPointerExit(PointerEventData e) => target = Vector2.zero;

    void Update()
    {
        if (!Active) target = Vector2.zero;
        current = Vector2.Lerp(current, target, 1f - Mathf.Exp(-Time.unscaledDeltaTime * 10f));
        transform.localRotation = Quaternion.Euler(current.y * maxDegrees, -current.x * maxDegrees, 0f);
    }
}
