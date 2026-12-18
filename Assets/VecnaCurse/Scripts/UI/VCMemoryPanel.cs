using TMPro;
using UnityEngine;

/// <summary>
/// The panel that pops up in front of the player while a memory photo is held: the photo shown large, its
/// memory text and, for photos with writing on the back, what is written there. It pops in, follows the view
/// lazily and closes a moment after the photo is let go.
/// </summary>
public class VCMemoryPanel : MonoBehaviour
{
    public static VCMemoryPanel Instance { get; private set; }

    [SerializeField] private Transform panel;
    [SerializeField] private Renderer picture;
    [SerializeField] private TMP_Text title;
    [SerializeField] private TMP_Text body;
    [SerializeField] private float distance = 0.8f;
    [SerializeField] private float pictureHeight = 0.4f;
    [SerializeField] private float pictureCentreX = -0.23f;

    Transform head;
    float hold, scale;

    void Awake()
    {
        Instance = this;
        panel.localScale = Vector3.zero;
        panel.gameObject.SetActive(false);
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    /// <summary>Opens the panel with this photo. It stays while <see cref="KeepOpen"/> is called, then for a few seconds.</summary>
    public void Show(Material photo, string heading, string text, string backText)
    {
        if (head == null && Camera.main != null) head = Camera.main.transform;
        picture.sharedMaterial = photo;
        Texture tex = photo != null ? photo.GetTexture("_BaseMap") : null;
        float aspect = tex != null && tex.height > 0 ? tex.width / (float)tex.height : 1.4f;
        float w = Mathf.Min(pictureHeight * aspect, 0.46f);
        picture.transform.localScale = new Vector3(w, w / aspect, 1f);
        picture.transform.localPosition = new Vector3(pictureCentreX, 0f, -0.002f);
        title.text = heading;
        string s = text;
        if (!string.IsNullOrEmpty(backText))
            s += "\n\n<color=#FFD36B>Written on the back:</color>\n<i>" + backText.Replace("\n", " ") + "</i>";
        body.text = s;
        hold = 6f;
        if (!panel.gameObject.activeSelf)
        {
            panel.gameObject.SetActive(true);
            Place(true);
        }
    }

    /// <summary>Called every frame the photo is held.</summary>
    public void KeepOpen() => hold = Mathf.Max(hold, 4f);

    void Place(bool snap)
    {
        if (head == null) return;
        Vector3 fwd = Vector3.ProjectOnPlane(head.forward, Vector3.up);
        if (fwd.sqrMagnitude < 1e-4f) fwd = head.up;
        fwd.Normalize();
        Vector3 target = head.position + fwd * distance - Vector3.up * 0.08f;
        Quaternion rot = Quaternion.LookRotation(fwd, Vector3.up);
        if (snap) { panel.SetPositionAndRotation(target, rot); return; }
        // Lazy follow: only catch up once the panel has drifted well out of view.
        Vector3 to = panel.position - head.position;
        if (Vector3.Angle(Vector3.ProjectOnPlane(to, Vector3.up), fwd) > 28f || Mathf.Abs(to.magnitude - distance) > 0.35f)
        {
            panel.position = Vector3.Lerp(panel.position, target, Time.deltaTime * 4f);
            panel.rotation = Quaternion.Slerp(panel.rotation, rot, Time.deltaTime * 4f);
        }
    }

    void Update()
    {
        if (!panel.gameObject.activeSelf) return;
        if (head == null && Camera.main != null) head = Camera.main.transform;
        hold -= Time.deltaTime;
        scale = Mathf.MoveTowards(scale, hold > 0f ? 1f : 0f, Time.deltaTime * 5f);
        float s = scale < 1f ? Mathf.SmoothStep(0f, 1f, scale) : 1f;
        panel.localScale = Vector3.one * s;
        Place(false);
        if (scale <= 0f && hold <= 0f) panel.gameObject.SetActive(false);
    }
}
