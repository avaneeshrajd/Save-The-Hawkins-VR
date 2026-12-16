using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Procedural vines that creep across the floor towards a target and reach up at the end.
/// The meshes are built once at start; growth only changes how many indices are drawn,
/// so it costs almost nothing per frame. Call SetProgress(0..1) to drive the growth.
/// </summary>
public class VCVineGrowth : MonoBehaviour
{
    [SerializeField] private Material material;
    [SerializeField] private int seed = 1986;
    [SerializeField] private int vineCount = 10;
    [Tooltip("Where the vines end, in this object's local space (the floor under the panel).")]
    [SerializeField] private Vector3 target = new Vector3(0f, 0f, 2.3f);
    [SerializeField] private Vector2 startDistance = new Vector2(5f, 7.5f);
    [Tooltip("Height the vine tips reach as they rise at the end.")]
    [SerializeField] private Vector2 tipHeight = new Vector2(0.25f, 0.9f);
    [Tooltip("Vines keep at least this far from the player standing at the origin.")]
    [SerializeField] private float clearRadius = 0.9f;
    [SerializeField] private float baseRadius = 0.085f;
    [SerializeField] private int segments = 56;
    [SerializeField] private int sides = 6;
    [Tooltip("How fast the visible growth catches up with the requested progress, per second.")]
    [SerializeField] private float catchUp = 0.08f;

    struct Vine
    {
        public Mesh mesh;
        public float delay;
        public int indicesPerSegment;
    }

    readonly List<Vine> vines = new List<Vine>();
    float requested;
    float shown;

    void Awake()
    {
        var rng = new System.Random(seed);
        for (int i = 0; i < vineCount; i++)
        {
            // Start points spread over the back and sides, so the vines come from all around the player.
            float angle = Mathf.Lerp(70f, 290f, (i + 0.5f) / vineCount) + Range(rng, -12f, 12f);
            float distance = Range(rng, startDistance.x, startDistance.y);
            Vector3 start = new Vector3(Mathf.Sin(angle * Mathf.Deg2Rad), 0f, Mathf.Cos(angle * Mathf.Deg2Rad)) * distance;
            Vector3 end = target + new Vector3(Range(rng, -0.9f, 0.9f), 0f, Range(rng, -0.25f, 0.35f));
            float tip = Range(rng, tipHeight.x, tipHeight.y);
            float wiggle = Range(rng, 0.15f, 0.35f);
            float frequency = Range(rng, 2f, 4f);
            float phase = Range(rng, 0f, 6.28f);
            float radius = baseRadius * Range(rng, 0.7f, 1.2f);

            var path = new Vector3[segments + 1];
            Vector3 side = Vector3.Cross(Vector3.up, (end - start).normalized);
            for (int s = 0; s <= segments; s++)
            {
                float t = (float)s / segments;
                Vector3 p = Vector3.Lerp(start, end, t);
                p += side * Mathf.Sin(t * frequency * Mathf.PI + phase) * wiggle * (1f - t * 0.7f);
                // Push the path out around the player.
                Vector3 flat = new Vector3(p.x, 0f, p.z);
                if (flat.magnitude < clearRadius)
                    p = flat.sqrMagnitude > 0.0001f ? flat.normalized * clearRadius : new Vector3(clearRadius, 0f, 0f);
                // Lie on the floor, then rise over the last 20%.
                float rise = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.8f, 1f, t));
                p.y = radius + rise * tip;
                path[s] = p;
            }

            Mesh mesh = BuildTube(path, radius);
            var go = new GameObject($"Vine{i + 1}");
            go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            vines.Add(new Vine { mesh = mesh, delay = Range(rng, 0f, 0.25f), indicesPerSegment = sides * 6 });
        }
        Show(0f);
    }

    void Update()
    {
        if (Mathf.Approximately(shown, requested)) return;
        shown = Mathf.MoveTowards(shown, requested, catchUp * Time.deltaTime);
        Show(shown);
    }

    /// <summary>Overall growth, 0 none to 1 fully grown. The vines catch up smoothly.</summary>
    public void SetProgress(float value) => requested = Mathf.Clamp01(value);

    void Show(float value)
    {
        foreach (Vine vine in vines)
        {
            float local = Mathf.Clamp01((value - vine.delay) / (1f - vine.delay));
            int count = Mathf.FloorToInt(local * segments) * vine.indicesPerSegment;
            vine.mesh.SetSubMesh(0, new SubMeshDescriptor(0, count), MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices);
        }
    }

    /// <summary>Tapering tube. Triangles are ordered from the root to the tip, so drawing fewer indices shortens the vine.</summary>
    Mesh BuildTube(Vector3[] path, float radius)
    {
        int rings = path.Length;
        var vertices = new Vector3[rings * sides];
        var normals = new Vector3[rings * sides];
        var indices = new int[(rings - 1) * sides * 6];
        for (int r = 0; r < rings; r++)
        {
            float t = (float)r / (rings - 1);
            Vector3 forward = (path[Mathf.Min(r + 1, rings - 1)] - path[Mathf.Max(r - 1, 0)]).normalized;
            Vector3 right = Vector3.Cross(Vector3.up, forward);
            if (right.sqrMagnitude < 0.0001f) right = Vector3.right;
            right.Normalize();
            Vector3 up = Vector3.Cross(forward, right);
            float size = radius * Mathf.Lerp(1f, 0.12f, t) * (1f + 0.25f * Mathf.Sin(t * 37f));
            for (int s = 0; s < sides; s++)
            {
                float a = s * Mathf.PI * 2f / sides;
                Vector3 n = right * Mathf.Cos(a) + up * Mathf.Sin(a);
                vertices[r * sides + s] = path[r] + n * size;
                normals[r * sides + s] = n;
            }
        }
        int k = 0;
        for (int r = 0; r < rings - 1; r++)
        {
            for (int s = 0; s < sides; s++)
            {
                int a = r * sides + s;
                int b = r * sides + (s + 1) % sides;
                int c = a + sides;
                int d = b + sides;
                indices[k++] = a; indices[k++] = c; indices[k++] = b;
                indices[k++] = b; indices[k++] = c; indices[k++] = d;
            }
        }
        var mesh = new Mesh { name = "VC_IntroVine" };
        mesh.vertices = vertices;
        mesh.normals = normals;
        mesh.triangles = indices;
        mesh.RecalculateBounds();
        return mesh;
    }

    static float Range(System.Random rng, float min, float max) => min + (float)rng.NextDouble() * (max - min);
}
