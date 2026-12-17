using UnityEngine;

/// <summary>Turns the object steadily around a local axis (siren lights, fans).</summary>
public class VCSpin : MonoBehaviour
{
    [SerializeField] private Vector3 axis = Vector3.up;
    [SerializeField] private float degreesPerSecond = 120f;

    void Update()
    {
        transform.Rotate(axis, degreesPerSecond * Time.deltaTime, Space.Self);
    }
}
