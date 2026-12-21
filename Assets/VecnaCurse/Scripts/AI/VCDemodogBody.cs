using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Procedural animation for the demodog model, which has a rig but no clips. Each frame the bones go back to
/// their rest pose and are then turned in world space about the dog's own axes:
/// a diagonal trot (legs swing and knees fold, faster and wider with speed), body bob, spine and tail sway,
/// the head tracking <see cref="VCDemodog.LookTarget"/>, the petal jaw opening with <see cref="VCDemodog.Mouth"/>,
/// a stretched leap pose, a flinch when hit and a fall onto its side when it dies.
/// The sign fields flip directions if a rig differs.
/// </summary>
[DefaultExecutionOrder(100)]
public class VCDemodogBody : MonoBehaviour
{
    [SerializeField] private VCDemodog dog;
    [SerializeField] private Transform model;
    [SerializeField] private float legSign = 1f;
    [SerializeField] private float stride = 1.6f;

    class Bone
    {
        public Transform t;
        public Quaternion rest;
        public Vector3 splay; // petals: the axis they open about, in head space
    }

    Bone pelvis, spine0, spine1, spine2, neck, neck1, headBone;
    Bone armL, armR, foreL, foreR, handL, handR, hipL, hipR, kneeL, kneeR, footL, footR;
    readonly List<Bone> tail = new List<Bone>();
    readonly List<Bone> petals = new List<Bone>();
    readonly List<Bone> ordered = new List<Bone>();
    Vector3 modelRest;
    Quaternion modelRestRot;
    float phase, die;

    void Awake()
    {
        if (dog == null) dog = GetComponent<VCDemodog>();
        var map = new Dictionary<string, Transform>();
        foreach (Transform t in model.GetComponentsInChildren<Transform>(true)) map[t.name] = t;
        Bone B(string n) { if (!map.TryGetValue(n, out Transform t)) return null; var b = new Bone { t = t, rest = t.localRotation }; ordered.Add(b); return b; }
        pelvis = B("bip_pelvis"); spine0 = B("bip_spine_0"); spine1 = B("bip_spine_1"); spine2 = B("bip_spine_2");
        neck = B("bip_neck"); neck1 = B("bip_neck_1"); headBone = B("bip_head");
        armL = B("bip_upperarm_l"); armR = B("bip_upperarm_r"); foreL = B("bip_lowerarm_l"); foreR = B("bip_lowerarm_r");
        handL = B("bip_hand_l"); handR = B("bip_hand_r");
        hipL = B("bip_hip_l"); hipR = B("bip_hip_r"); kneeL = B("bip_knee_l"); kneeR = B("bip_knee_r");
        footL = B("bip_foot_l"); footR = B("bip_foot_r");
        foreach (string n in new[] { "bip_tail", "bip_tail_1", "bip_tail_2", "bip_tail_3" }) { Bone b = B(n); if (b != null) tail.Add(b); }
        foreach (string n in new[] { "def_JawUpr_joint.L", "def_JawUpr_joint.R", "def_JawLwr_joint.L", "def_JawLwr_joint.R", "def_JawMid_joint", "def_JawMidLwr_joint" })
        {
            Bone b = B(n);
            if (b == null || headBone == null) continue;
            // Open outward: about the axis across the petal's length and its offset from the head's centre line.
            Vector3 along = headBone.t.InverseTransformDirection(b.t.up);
            Vector3 outward = headBone.t.InverseTransformPoint(b.t.position);
            outward -= Vector3.Project(outward, along);
            if (outward.sqrMagnitude < 1e-6f) outward = Vector3.forward;
            b.splay = Vector3.Cross(along, outward).normalized;
            petals.Add(b);
        }
        modelRest = model.localPosition;
        modelRestRot = model.localRotation;
    }

    float groundOffset;
    readonly RaycastHit[] hits = new RaycastHit[8];

    /// <summary>Height of the solid floor under the dog relative to its root (0 when nothing is found).</summary>
    float FloorOffset()
    {
        Vector3 from = transform.position + Vector3.up * 0.45f;
        int n = Physics.RaycastNonAlloc(from, Vector3.down, hits, 1.1f, ~0, QueryTriggerInteraction.Ignore);
        float best = float.MaxValue;
        for (int i = 0; i < n; i++)
        {
            if (hits[i].collider.transform.IsChildOf(transform)) continue;
            if (hits[i].distance < best) best = hits[i].distance;
        }
        if (best == float.MaxValue) return 0f;
        return Mathf.Clamp(from.y - best - transform.position.y, -0.35f, 0.35f);
    }

    void LateUpdate()
    {
        if (dog == null) return;
        foreach (Bone bone in ordered) bone.t.localRotation = bone.rest;

        VCDemodog.State s = dog.Current;
        float dt = Time.deltaTime;
        float speed = dog.Speed01;
        bool leaping = s == VCDemodog.State.Lunge;
        Vector3 right = transform.right, up = transform.up, fwd = transform.forward;

        // ---- Death: roll onto the side and curl. ----
        die = s == VCDemodog.State.Dead ? Mathf.MoveTowards(die, 1f, dt * 1.8f) : 0f;
        float d = Mathf.SmoothStep(0f, 1f, die);
        model.localRotation = Quaternion.AngleAxis(85f * d, Vector3.forward) * modelRestRot;

        // ---- Gait ----
        phase += dt * Mathf.Lerp(3.5f, 11f, speed) * (speed > 0.03f ? 1f : 0f);
        float amp = Mathf.Lerp(0f, 32f, Mathf.Clamp01(speed * stride)) * (1f - d);
        float a = Mathf.Sin(phase), b = Mathf.Sin(phase + Mathf.PI);
        float liftA = Mathf.Max(0f, Mathf.Cos(phase)), liftB = Mathf.Max(0f, Mathf.Cos(phase + Mathf.PI));
        float bob = Mathf.Abs(Mathf.Sin(phase)) * 0.05f * speed;
        float breathe = Mathf.Sin(Time.time * 2.2f);
        // Session 29 (headset: the dog looked like it walked in the air). Swung legs reach less far down, so the
        // body sinks with the stride; and the model follows the real floor under it, not the NavMesh, which can sit
        // a few centimetres above the floor and steps over stairs as a slope.
        float strideDrop = 0.045f * Mathf.Clamp01(speed * stride) * (1f - d);
        if (!leaping) groundOffset = Mathf.Lerp(groundOffset, FloorOffset(), 1f - Mathf.Exp(-dt * 15f));
        else groundOffset = Mathf.Lerp(groundOffset, 0f, 1f - Mathf.Exp(-dt * 15f));
        model.localPosition = modelRest + new Vector3(0f, bob - strideDrop + groundOffset + 0.24f * d, 0f); // rolled onto its side about the feet, the body needs lifting to rest on the floor

        // Spine: sway with the gait, stretch in a leap, hunch when stunned, jolt when hit.
        float stunned = s == VCDemodog.State.Stunned ? 1f : 0f;
        float leapPose = leaping ? Mathf.Sin(dog.LeapT * Mathf.PI) : 0f;
        Turn(spine0, up, a * 4f * speed);
        Turn(spine1, right, -6f * leapPose + 10f * stunned + 8f * dog.Flinch + breathe * 1.2f);
        Turn(spine2, up, -a * 4f * speed);

        // Diagonal trot: front-left with back-right, front-right with back-left.
        float s0 = legSign;
        Turn(armL, right, s0 * (a * amp - 45f * leapPose + 15f * stunned));
        Turn(foreL, right, s0 * (-liftA * amp * 0.9f + 20f * leapPose));
        Turn(armR, right, s0 * (b * amp - 45f * leapPose + 15f * stunned));
        Turn(foreR, right, s0 * (-liftB * amp * 0.9f + 20f * leapPose));
        Turn(hipL, right, s0 * (b * amp * 0.9f + 40f * leapPose));
        Turn(kneeL, right, s0 * (liftB * amp * 0.8f - 10f * leapPose));
        Turn(hipR, right, s0 * (a * amp * 0.9f + 40f * leapPose));
        Turn(kneeR, right, s0 * (liftA * amp * 0.8f - 10f * leapPose));
        // Dead: legs fold in.
        if (d > 0f)
        {
            Turn(armL, right, -35f * d); Turn(armR, right, -25f * d);
            Turn(hipL, right, 30f * d); Turn(hipR, right, 20f * d);
        }

        // Tail.
        for (int i = 0; i < tail.Count; i++)
            Turn(tail[i], up, Mathf.Sin(Time.time * (3f + speed * 6f) - i * 0.7f) * (6f + speed * 10f) * (1f - d));

        // Head: look at the target, split over the neck and head, limited.
        if (headBone != null && d < 1f)
        {
            Vector3 to = dog.LookTarget - headBone.t.position;
            Vector3 local = Quaternion.Inverse(transform.rotation) * to;
            float yaw = Mathf.Clamp(Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg, -55f, 55f);
            float pitch = Mathf.Clamp(-Mathf.Atan2(local.y, new Vector2(local.x, local.z).magnitude) * Mathf.Rad2Deg, -35f, 35f);
            yaw *= 1f - d; pitch *= 1f - d;
            Turn(neck1, up, yaw * 0.5f); Turn(neck1, right, pitch * 0.5f);
            Turn(headBone, up, yaw * 0.5f); Turn(headBone, right, pitch * 0.5f - 15f * stunned);
        }

        // Petal jaw.
        float open = dog.Mouth * 55f;
        foreach (Bone p in petals)
            p.t.rotation = Quaternion.AngleAxis(open, headBone.t.TransformDirection(p.splay)) * p.t.rotation;
    }

    static void Turn(Bone b, Vector3 axis, float degrees)
    {
        if (b == null || Mathf.Abs(degrees) < 0.01f) return;
        b.t.rotation = Quaternion.AngleAxis(degrees, axis) * b.t.rotation;
    }
}
