using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using HB = VecnaCurseHawkinsBuilder;
using IB = VecnaCurseIntroBuilder;

/// <summary>
/// Milestone 15: adds the checkpoint system to the Vecna Curse scene. One VCCheckpoints manager and the
/// first rings along the street to the Creel House porch (the remaining Chapter 1 rings are placed with
/// each act). A ring is a glowing band on the ground, a light pool and a fading light column.
/// </summary>
public static class VecnaCurseCheckpointBuilder
{
    const string ScenePath = "Assets/Save The Hawkins/Scenes/Vecna Curse.unity";
    const string MatFolder = "Assets/VecnaCurse/Materials/Hawkins";

    // Ring positions (x, z); y is found by a ray onto the ground. Order is the play order.
    static readonly Vector2[] Spots = { new(0.6f, 36f), new(-1f, 80f), new(0f, 126f), new(414.5f, 13f) };
    // Ring 4 (Act 2) is in the Creel basement, below the house floor: cast from just under its ceiling.
    static float CastHeight(int i) => i == 3 ? -1.5f : 20f;
    // Wrist-panel objective while each ring is the next target.
    static readonly string[] Objectives =
    {
        "Walk down the street. Something is wrong in Hawkins.",
        "Follow the walkie static toward the old house.",
        "Reach the porch of the Creel House.",
        "Go inside the Creel House.",
    };

    [MenuItem("Save The Hawkins/Vecna Curse/Run Milestone 15 Checkpoint Setup")]
    public static void Build()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath);
        GameObject old = GameObject.Find("VC_Checkpoints");
        if (old != null) Object.DestroyImmediate(old);

        var root = new GameObject("VC_Checkpoints");
        var start = new GameObject("ChapterStart").transform;
        start.SetParent(root.transform, false);

        Mesh ringMesh = HB.SaveMesh(Torus(1.2f, 0.06f, 48, 8), "VC_CheckpointRingMesh");
        Mesh beamMesh = HB.SaveMesh(Beam(1.15f, 9f, 32), "VC_CheckpointBeamMesh");
        Material glow = GlowMaterial();
        Material beamMat = BeamMaterial();
        Material pool = VecnaCurseRealmKit.PoolMaterial("VC_CheckpointPool", new Color(0.25f, 0.8f, 1f, 0.7f));

        var rings = new List<Object>();
        for (int i = 0; i < Spots.Length; i++)
        {
            Vector3 p = new Vector3(Spots[i].x, 0f, Spots[i].y);
            if (Physics.Raycast(new Vector3(p.x, CastHeight(i), p.z), Vector3.down, out RaycastHit hit, 40f)) p.y = hit.point.y;
            var ring = new GameObject($"Checkpoint{i + 1}");
            ring.transform.SetParent(root.transform, false);
            ring.transform.position = p;

            var spin = new GameObject("Spin").transform;
            spin.SetParent(ring.transform, false);
            spin.localPosition = new Vector3(0f, 0.08f, 0f);
            Renderer band = MeshChild(spin, "Ring", ringMesh, glow);
            Renderer beam = MeshChild(ring.transform, "Beam", beamMesh, beamMat);
            Renderer light = VecnaCurseRealmKit.AddPool(ring.transform, "Pool", new Vector3(0f, 0.03f, 0f), 3.2f, pool);

            var respawn = new GameObject("Respawn").transform;
            respawn.SetParent(ring.transform, false);

            var comp = ring.AddComponent<VCCheckpointRing>();
            var so = new SerializedObject(comp);
            so.FindProperty("respawn").objectReferenceValue = respawn;
            so.FindProperty("spin").objectReferenceValue = spin;
            so.FindProperty("objective").stringValue = Objectives[i];
            SerializedProperty list = so.FindProperty("glows");
            list.arraySize = 3;
            list.GetArrayElementAtIndex(0).objectReferenceValue = band;
            list.GetArrayElementAtIndex(1).objectReferenceValue = beam;
            list.GetArrayElementAtIndex(2).objectReferenceValue = light;
            so.ApplyModifiedPropertiesWithoutUndo();
            rings.Add(comp);
        }

        AudioSource effects = IB.AudioChild(root.transform, "Effects");
        effects.playOnAwake = false;
        effects.spatialBlend = 0f;
        var manager = root.AddComponent<VCCheckpoints>();
        var mso = new SerializedObject(manager);
        mso.FindProperty("chapter").intValue = 1;
        mso.FindProperty("pendingObjective").stringValue = "Search the basement.";
        SerializedProperty array = mso.FindProperty("rings");
        array.arraySize = rings.Count;
        for (int i = 0; i < rings.Count; i++) array.GetArrayElementAtIndex(i).objectReferenceValue = rings[i];
        mso.FindProperty("chapterStart").objectReferenceValue = start;
        mso.FindProperty("effects").objectReferenceValue = effects;
        mso.FindProperty("reachClip").objectReferenceValue = IB.LoadClip("VC_Intro_Flash.wav");
        mso.FindProperty("deathClip").objectReferenceValue = IB.LoadClip("VC_Intro_Hit.wav");
        mso.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log($"[VecnaCurse] Milestone 15: {rings.Count} checkpoint rings placed.");
    }

    /// <summary>
    /// Builds a yellow collectable marker (small spinning ring, light column, ground glow) at a ground point.
    /// Used for batteries, the flashlight and every later pickup; the marker fades away when collected.
    /// </summary>
    static readonly Dictionary<string, Mesh> MarkerMeshes = new Dictionary<string, Mesh>();

    public static VCCollectableMarker AddCollectableMarker(Transform parent, Vector3 groundWorld, float radius = 0.4f)
    {
        // Saving a mesh asset again replaces it and breaks earlier markers, so each size is saved once per
        // editor session and then reused.
        string key = Mathf.RoundToInt(radius * 100f).ToString();
        if (!MarkerMeshes.TryGetValue("ring" + key, out Mesh ringMesh) || ringMesh == null)
            MarkerMeshes["ring" + key] = ringMesh = HB.SaveMesh(Torus(radius, 0.022f, 32, 6), "VC_CollectRingMesh_" + key);
        if (!MarkerMeshes.TryGetValue("beam" + key, out Mesh beamMesh) || beamMesh == null)
            MarkerMeshes["beam" + key] = beamMesh = HB.SaveMesh(Beam(radius * 0.95f, 3.2f, 20), "VC_CollectBeamMesh_" + key);
        Material glow = GlowMaterial();
        Material beamMat = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GetAssetPath(glow).Replace("VC_CheckpointGlow", "VC_CheckpointBeam"));
        if (beamMat == null || beamMat.GetTexture("_BaseMap") == null) beamMat = BeamMaterial();
        Material pool = VecnaCurseRealmKit.PoolMaterial("VC_CollectPool", new Color(1f, 0.78f, 0.2f, 0.7f));

        var root = new GameObject("CollectMarker");
        root.transform.SetParent(parent, false);
        root.transform.position = groundWorld;
        var spin = new GameObject("Spin").transform;
        spin.SetParent(root.transform, false);
        spin.localPosition = new Vector3(0f, 0.05f, 0f);
        Renderer band = MeshChild(spin, "Ring", ringMesh, glow);
        Renderer beam = MeshChild(root.transform, "Beam", beamMesh, beamMat);
        Renderer light = VecnaCurseRealmKit.AddPool(root.transform, "Pool", new Vector3(0f, 0.025f, 0f), radius * 2.8f, pool);

        var marker = root.AddComponent<VCCollectableMarker>();
        var so = new SerializedObject(marker);
        so.FindProperty("spin").objectReferenceValue = spin;
        SerializedProperty list = so.FindProperty("glows");
        list.arraySize = 3;
        list.GetArrayElementAtIndex(0).objectReferenceValue = band;
        list.GetArrayElementAtIndex(1).objectReferenceValue = beam;
        list.GetArrayElementAtIndex(2).objectReferenceValue = light;
        so.ApplyModifiedPropertiesWithoutUndo();
        return marker;
    }

    static Renderer MeshChild(Transform parent, string name, Mesh mesh, Material material)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var r = go.AddComponent<MeshRenderer>();
        r.sharedMaterial = material;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows = false;
        return r;
    }

    // Additive glow with no texture; vertex alpha shapes the beam fade.
    static Material GlowMaterial()
    {
        Material m = VecnaCurseRealmKit.PoolMaterial("VC_CheckpointGlow", Color.white);
        m.SetTexture("_BaseMap", null);
        EditorUtility.SetDirty(m);
        return m;
    }

    // Additive, so the colour is the brightness: a soft grey at the ground fading to black at the top.
    static Material BeamMaterial()
    {
        const string texPath = "Assets/VecnaCurse/Textures/VC_CheckpointBeam.png";
        var tex = new Texture2D(4, 64, TextureFormat.RGBA32, false);
        for (int y = 0; y < 64; y++)
        {
            float v = Mathf.Pow(1f - y / 63f, 1.6f) * 0.38f;
            for (int x = 0; x < 4; x++) tex.SetPixel(x, y, new Color(v, v, v, 1f));
        }
        System.IO.File.WriteAllBytes(texPath, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(texPath);
        var ti = (TextureImporter)AssetImporter.GetAtPath(texPath);
        ti.wrapMode = TextureWrapMode.Clamp; ti.mipmapEnabled = false; ti.textureCompression = TextureImporterCompression.Uncompressed;
        ti.SaveAndReimport();
        Material m = VecnaCurseRealmKit.PoolMaterial("VC_CheckpointBeam", Color.white);
        m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(texPath));
        EditorUtility.SetDirty(m);
        return m;
    }

    static Mesh Torus(float radius, float tube, int segments, int sides)
    {
        var verts = new List<Vector3>(); var cols = new List<Color>(); var tris = new List<int>();
        for (int i = 0; i <= segments; i++)
        {
            float a = i * Mathf.PI * 2f / segments;
            Vector3 centre = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * radius;
            for (int j = 0; j <= sides; j++)
            {
                float b = j * Mathf.PI * 2f / sides;
                Vector3 n = new Vector3(Mathf.Cos(a) * Mathf.Cos(b), Mathf.Sin(b), Mathf.Sin(a) * Mathf.Cos(b));
                verts.Add(centre + n * tube);
                cols.Add(Color.white);
            }
        }
        for (int i = 0; i < segments; i++)
            for (int j = 0; j < sides; j++)
            {
                int a = i * (sides + 1) + j, b = a + sides + 1;
                tris.AddRange(new[] { a, b, a + 1, b, b + 1, a + 1 });
            }
        var mesh = new Mesh { name = "VC_CheckpointRing" };
        mesh.SetVertices(verts); mesh.SetColors(cols); mesh.SetTriangles(tris, 0);
        mesh.RecalculateNormals(); mesh.RecalculateBounds();
        return mesh;
    }

    // Open cylinder, both faces; v runs 0 at the ground to 1 at the top for the fade texture.
    static Mesh Beam(float radius, float height, int segments)
    {
        var verts = new List<Vector3>(); var cols = new List<Color>(); var tris = new List<int>(); var uvs = new List<Vector2>();
        for (int i = 0; i <= segments; i++)
        {
            float a = i * Mathf.PI * 2f / segments;
            Vector3 p = new Vector3(Mathf.Cos(a) * radius, 0f, Mathf.Sin(a) * radius);
            verts.Add(p); cols.Add(Color.white); uvs.Add(new Vector2((float)i / segments, 0f));
            verts.Add(p + Vector3.up * height); cols.Add(Color.white); uvs.Add(new Vector2((float)i / segments, 1f));
        }
        for (int i = 0; i < segments; i++)
        {
            int a = i * 2;
            tris.AddRange(new[] { a, a + 1, a + 2, a + 1, a + 3, a + 2 });
            tris.AddRange(new[] { a, a + 2, a + 1, a + 1, a + 2, a + 3 });
        }
        var mesh = new Mesh { name = "VC_CheckpointBeam" };
        mesh.SetVertices(verts); mesh.SetColors(cols); mesh.SetUVs(0, uvs); mesh.SetTriangles(tris, 0);
        mesh.RecalculateBounds();
        return mesh;
    }
}
