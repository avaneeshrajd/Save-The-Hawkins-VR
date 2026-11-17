using UnityEngine;

/// <summary>
/// Makes every child float: a slow vertical bob and a lazy spin, each with its own phase.
/// One component drives the whole field, so there is a single Update call.
/// </summary>
public class FloatingDebrisField : MonoBehaviour
{
    [SerializeField] private float bobHeight = 0.25f;
    [SerializeField] private float bobSpeed = 0.6f;
    [SerializeField] private float spinDegreesPerSecond = 9f;

    private Transform[] pieces;
    private Vector3[] basePositions;
    private Vector3[] spinAxes;
    private float[] phases;

    void Awake()
    {
        int count = transform.childCount;
        pieces = new Transform[count];
        basePositions = new Vector3[count];
        spinAxes = new Vector3[count];
        phases = new float[count];

        // Fixed seed so the motion looks the same every run.
        var random = new System.Random(66);
        for (int i = 0; i < count; i++)
        {
            pieces[i] = transform.GetChild(i);
            basePositions[i] = pieces[i].localPosition;
            phases[i] = (float)random.NextDouble() * Mathf.PI * 2f;
            spinAxes[i] = new Vector3((float)random.NextDouble() - 0.5f, 1f, (float)random.NextDouble() - 0.5f).normalized;
        }
    }

    void Update()
    {
        float time = Time.time;
        float delta = Time.deltaTime;
        for (int i = 0; i < pieces.Length; i++)
        {
            Transform piece = pieces[i];
            if (piece == null) continue;
            piece.localPosition = basePositions[i] + Vector3.up * (Mathf.Sin(time * bobSpeed + phases[i]) * bobHeight);
            piece.Rotate(spinAxes[i], spinDegreesPerSecond * delta, Space.Self);
        }
    }
}
