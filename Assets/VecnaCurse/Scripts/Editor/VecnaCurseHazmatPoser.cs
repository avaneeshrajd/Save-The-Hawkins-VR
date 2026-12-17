using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Bakes posed copies of the owner's unrigged hazmat-suit model for the Home lab scientists.
/// The model stands in an A-pose and has no skeleton, so poses are made by rotating vertices
/// around estimated joints (hip, shoulder, elbow) with smooth blend weights: a simple procedural skin.
/// It works from one of the model's generated Mesh LOD levels to stay light on Quest.
/// </summary>
internal static class VecnaCurseHazmatPoser
{
    internal const string ModelPath = "Assets/Resources/hazmat-suit/source/hazmat suit model unrigged.fbx";
    const int LodLevel = 3;

    internal struct ArmPose
    {
        public Vector3 upper;    // direction of the upper arm, figure space (+Z forward, +X right)
        public Vector3 forearm;  // direction of the forearm
    }

    internal struct Pose
    {
        public float leanDegrees;   // forward lean of the upper body around the hips
        public ArmPose left, right;
    }

    internal class Result
    {
        public Mesh mesh;
        public Material[] materials;
        public Vector3 leftHand, rightHand, leftFoot, rightFoot, leftKnee, rightKnee, hip;
    }

    class Source
    {
        public Vector3[] v, n;
        public Vector2[] uv;
        public List<int>[] tris;
        public Material[] materials;
        public float height, hipY, shoulderY;
        public int glove = -1;
        public Vector3 lShoulder, rShoulder, lHandTip, rHandTip;
    }

    static Source cached;

    /// <summary>Builds and saves one posed mesh asset. Returns null if the model is missing.</summary>
    internal static Result Bake(Pose pose, string meshPath)
    {
        Source s = Load();
        if (s == null) return null;

        var v = (Vector3[])s.v.Clone();
        var n = (Vector3[])s.n.Clone();
        Vector3 hip = new Vector3(0f, s.hipY, 0f);
        Quaternion lean = Quaternion.Euler(pose.leanDegrees, 0f, 0f);
        Vector3 lHand = s.lHandTip, rHand = s.rHandTip;

        for (int i = 0; i < v.Length; i++)
        {
            Vector3 p = v[i], nn = n[i];
            // Arms first, in the rest pose, then the lean carries the whole upper body.
            float side = Mathf.Sign(p.x);
            Vector3 shoulder = side < 0 ? s.lShoulder : s.rShoulder;
            Vector3 tip = side < 0 ? s.lHandTip : s.rHandTip;
            ArmPose arm = side < 0 ? pose.left : pose.right;
            ApplyArm(ref p, ref nn, shoulder, tip, arm);

            float w = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(s.hipY - 0.05f, s.hipY + 0.2f, s.v[i].y));
            if (w > 0f)
            {
                Quaternion q = Quaternion.Slerp(Quaternion.identity, lean, w);
                p = hip + q * (p - hip);
                nn = q * nn;
            }
            v[i] = p;
            n[i] = nn;
        }
        // Hand points, through the same transforms (fully weighted).
        Vector3 Hand(Vector3 shoulder, Vector3 tip, ArmPose arm)
        {
            Vector3 p = tip, nn = Vector3.up;
            ApplyArm(ref p, ref nn, shoulder, tip, arm);
            return hip + lean * (p - hip);
        }
        lHand = Hand(s.lShoulder, s.lHandTip, pose.left);
        rHand = Hand(s.rShoulder, s.rHandTip, pose.right);
        // Better: the centre of each posed glove, so props sit in the palms rather than at the fingertips.
        if (s.glove >= 0)
        {
            Vector3 lSum = Vector3.zero, rSum = Vector3.zero;
            int lCount = 0, rCount = 0;
            var seen = new HashSet<int>();
            foreach (int i in s.tris[s.glove])
            {
                if (!seen.Add(i) || s.v[i].y < s.height * 0.35f) continue;
                if (s.v[i].x < 0f) { lSum += v[i]; lCount++; } else { rSum += v[i]; rCount++; }
            }
            if (lCount > 0) lHand = lSum / lCount;
            if (rCount > 0) rHand = rSum / rCount;
        }

        var mesh = new Mesh { indexFormat = v.Length > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 };
        mesh.vertices = v;
        mesh.normals = n;
        if (s.uv != null) mesh.uv = s.uv;
        mesh.subMeshCount = s.tris.Length;
        for (int k = 0; k < s.tris.Length; k++) mesh.SetTriangles(s.tris[k], k);
        mesh.RecalculateBounds();
        AssetDatabase.DeleteAsset(meshPath);
        AssetDatabase.CreateAsset(mesh, meshPath);

        float footX = 0.11f;
        return new Result
        {
            mesh = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath),
            materials = s.materials,
            leftHand = lHand, rightHand = rHand, hip = hip,
            leftFoot = new Vector3(-footX, 0.08f, 0f), rightFoot = new Vector3(footX, 0.08f, 0f),
            leftKnee = new Vector3(-footX, 0.5f, 0f), rightKnee = new Vector3(footX, 0.5f, 0f),
        };
    }

    /// <summary>Rotates a vertex of one arm: the shoulder turns the whole arm, the elbow the forearm.</summary>
    static void ApplyArm(ref Vector3 p, ref Vector3 nn, Vector3 shoulder, Vector3 tip, ArmPose arm)
    {
        Vector3 rest = tip - shoulder;
        float length = rest.magnitude;
        Vector3 dir = rest / length;
        float t = Vector3.Dot(p - shoulder, dir) / length;
        // Only vertices out past the torso edge belong to the arm.
        float w1 = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-0.04f, 0.1f, t));
        // Only vertices close to the arm's axis: keeps the legs and the torso side out of the bend.
        Vector3 along = p - shoulder;
        float radial = (along - dir * Vector3.Dot(along, dir)).magnitude;
        w1 *= 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.28f, 0.4f, radial));
        if (t > 1.15f) w1 = 0f;
        if (w1 <= 0f) return;
        Quaternion r1 = Quaternion.FromToRotation(dir, arm.upper.normalized);
        Quaternion q1 = Quaternion.Slerp(Quaternion.identity, r1, w1);
        Vector3 elbowRest = shoulder + dir * length * 0.5f;
        Vector3 elbow = shoulder + r1 * (elbowRest - shoulder);
        p = shoulder + q1 * (p - shoulder);
        nn = q1 * nn;
        float w2 = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.44f, 0.58f, t));
        if (w2 <= 0f) return;
        Quaternion r2 = Quaternion.FromToRotation(arm.upper.normalized, arm.forearm.normalized);
        Quaternion q2 = Quaternion.Slerp(Quaternion.identity, r2, w2);
        p = elbow + q2 * (p - elbow);
        nn = q2 * nn;
    }

    /// <summary>Reads the chosen LOD level into figure space: feet at y 0, facing +Z, centred on x and z.</summary>
    static Source Load()
    {
        if (cached != null) return cached;
        var model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
        if (model == null) { Debug.LogError("[VecnaCurse] Hazmat model missing: " + ModelPath); return null; }
        var importer = (ModelImporter)AssetImporter.GetAtPath(ModelPath);
        if (!importer.generateMeshLods || !importer.isReadable)
        {
            importer.generateMeshLods = true;
            importer.isReadable = true;
            importer.importAnimation = false;
            importer.SaveAndReimport();
            model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
        }
        var filter = model.GetComponentInChildren<MeshFilter>();
        Mesh m = filter.sharedMesh;
        int level = Mathf.Min(LodLevel, m.lodCount - 1);
        // Model axes: drop the file's position, keep its rotation and scale.
        Matrix4x4 toFigure = Matrix4x4.TRS(Vector3.zero, filter.transform.localRotation, filter.transform.localScale);

        Vector3[] sv = m.vertices, sn = m.normals;
        Vector2[] suv = m.uv;
        var remap = new Dictionary<int, int>();
        var v = new List<Vector3>();
        var n = new List<Vector3>();
        var uv = new List<Vector2>();
        var tris = new List<int>[m.subMeshCount];
        using (var data = Mesh.AcquireReadOnlyMeshData(m))
        {
            var indices = data[0].GetIndexData<uint>();
            for (int s = 0; s < m.subMeshCount; s++)
            {
                tris[s] = new List<int>();
                var sub = m.GetSubMesh(s);
                var lod = m.GetLod(s, level);
                int baseVertex = sub.baseVertex;
                for (int k = 0; k < lod.indexCount; k++)
                {
                    int src = (int)indices[(int)(sub.indexStart + lod.indexStart + k)] + baseVertex;
                    if (!remap.TryGetValue(src, out int dst))
                    {
                        dst = v.Count;
                        remap[src] = dst;
                        v.Add(toFigure.MultiplyPoint3x4(sv[src]));
                        n.Add(toFigure.MultiplyVector(sn[src]).normalized);
                        if (suv != null && suv.Length == sv.Length) uv.Add(suv[src]);
                    }
                    tris[s].Add(dst);
                }
            }
        }

        // Centre and stand on the floor.
        var b = new Bounds(v[0], Vector3.zero);
        foreach (Vector3 p in v) b.Encapsulate(p);
        Vector3 offset = new Vector3(-b.center.x, -b.min.y, -b.center.z);
        for (int i = 0; i < v.Count; i++) v[i] += offset;

        // Face +Z: the faceplate (last sub-mesh, named "faceplate") is on the front.
        int face = m.subMeshCount - 1;
        Vector3 faceCentre = Vector3.zero;
        foreach (int i in tris[face]) faceCentre += v[i];
        faceCentre /= Mathf.Max(1, tris[face].Count);
        float yaw = -Mathf.Atan2(faceCentre.x, faceCentre.z) * Mathf.Rad2Deg;
        // The arms of an A-pose run along the widest axis; facing is the other horizontal axis.
        Quaternion turn = Quaternion.Euler(0f, yaw, 0f);
        for (int i = 0; i < v.Count; i++) { v[i] = turn * v[i]; n[i] = turn * n[i]; }

        b = new Bounds(v[0], Vector3.zero);
        foreach (Vector3 p in v) b.Encapsulate(p);
        float height = b.size.y;

        // Joints, estimated from the shape: torso half-width at chest height, hand tips at the far x ends.
        float chestY = height * 0.7f;
        float torsoHalf = 0f;
        foreach (Vector3 p in v) if (Mathf.Abs(p.y - chestY) < 0.03f && Mathf.Abs(p.x) < 0.3f) torsoHalf = Mathf.Max(torsoHalf, Mathf.Abs(p.x));
        Vector3 lTip = Vector3.zero, rTip = Vector3.zero;
        foreach (Vector3 p in v)
        {
            if (p.y < height * 0.35f) continue;
            if (p.x < lTip.x) lTip = p;
            if (p.x > rTip.x) rTip = p;
        }
        float shoulderY = height * 0.81f;
        cached = new Source
        {
            v = v.ToArray(), n = n.ToArray(), uv = uv.Count == v.Count ? uv.ToArray() : null, tris = tris,
            materials = model.GetComponentInChildren<MeshRenderer>().sharedMaterials,
            height = height, hipY = height * 0.53f, shoulderY = shoulderY,
            lShoulder = new Vector3(-torsoHalf * 0.85f, shoulderY, 0f), rShoulder = new Vector3(torsoHalf * 0.85f, shoulderY, 0f),
            lHandTip = lTip, rHandTip = rTip,
        };
        for (int k = 0; k < cached.materials.Length; k++)
            if (cached.materials[k] != null && cached.materials[k].name.ToLower().Contains("glove")) cached.glove = k;
        Debug.Log($"[VecnaCurse] Hazmat source: {v.Count} vertices, height {height:0.00} m, torso half-width {torsoHalf:0.00}, hands {lTip} {rTip}.");
        return cached;
    }

    [MenuItem("Save The Hawkins/Vecna Curse/Debug/Clear Hazmat Cache")]
    internal static void ClearCache() => cached = null;
}
