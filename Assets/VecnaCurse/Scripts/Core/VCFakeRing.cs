using System.Collections;
using UnityEngine;

/// <summary>
/// Milestone 31 (Act 2): "a fake checkpoint ring turns red: a trap". Looks exactly like a checkpoint ring
/// (cyan, spinning). Step into it and it turns blood red, the chime is replaced by a scream, the curse jumps,
/// the nearby lights cut out for a moment, and nothing is saved. Then it burns out. Once per playthrough.
/// </summary>
public class VCFakeRing : MonoBehaviour
{
    public const string Item = "scare.fakering";
    static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

    [SerializeField] private Renderer[] glows;
    [SerializeField] private Transform spin;
    [SerializeField] private AudioSource scream;
    [SerializeField] private Light[] lights;
    [SerializeField] private float radius = 1.2f;
    [SerializeField] private float curseJump = 25f;

    MaterialPropertyBlock block;
    Transform head;
    float red, fade = 1f;
    bool sprung;

    void Awake() => block = new MaterialPropertyBlock();

    void Start()
    {
        if (VCPlayerState.Count(Item) > 0) gameObject.SetActive(false);
    }

    void Update()
    {
        if (head == null && Camera.main != null) head = Camera.main.transform;
        if (spin != null) spin.Rotate(0f, (sprung ? 300f : 50f) * Time.deltaTime, 0f, Space.Self);
        Color c = Color.Lerp(new Color(0.25f, 0.8f, 1f), new Color(1f, 0.05f, 0.02f), red) * (0.8f + 0.2f * Mathf.Sin(Time.time * 3f)) * fade;
        c.a = fade;
        block.SetColor(BaseColorId, c);
        foreach (Renderer r in glows) if (r != null) r.SetPropertyBlock(block);
        if (sprung || head == null) return;
        Vector3 flat = new Vector3(head.position.x, transform.position.y, head.position.z);
        if (Vector3.Distance(flat, transform.position) < radius && Mathf.Abs(head.position.y - transform.position.y) < 2.5f) StartCoroutine(Spring());
    }

    IEnumerator Spring()
    {
        sprung = true;
        VCPlayerState.AddItem(Item);
        if (scream != null) scream.Play();
        VCHaptics.Pulse(1f, 0.5f);
        VCPlayerState.SetCurse(VCPlayerState.Curse + curseJump);
        for (float t = 0f; t < 0.25f; t += Time.deltaTime) { red = t / 0.25f; yield return null; }
        red = 1f;
        foreach (Light l in lights) if (l != null) l.enabled = false;
        yield return new WaitForSeconds(1.5f);
        foreach (Light l in lights) if (l != null) l.enabled = true;
        for (float t = 0f; t < 1.5f; t += Time.deltaTime) { fade = 1f - t / 1.5f; yield return null; }
        gameObject.SetActive(false);
    }
}
