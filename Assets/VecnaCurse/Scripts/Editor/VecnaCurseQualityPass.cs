using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Brings the scene up to the current Blender kits and textures after the first headset test: refreshes the merged
/// meshes in place, swaps the bathroom fittings and crate, rebuilds the vine traps, adds the story locks, applies the
/// surface textures and renders at full eye resolution. Safe to run again. It does not rebuild the scene's objects.
/// </summary>
public static class VecnaCurseQualityPass
{
    const string ScenePath = "Assets/Save The Hawkins/Scenes/Vecna Curse.unity";
    const string Pipeline = "Assets/Settings/Mobile_RPAsset.asset";

    [MenuItem("Save The Hawkins/Vecna Curse/Run Quality Pass (models, surfaces, story locks)")]
    public static void Run()
    {
        // The traps save the scene themselves, so they go first.
        VecnaCurseVineTrapBuilder.Build();

        var scene = EditorSceneManager.OpenScene(ScenePath);
        VecnaCurseCreelInteriorBuilder.RefreshMeshes(scene);
        VecnaCurseUpsideDownBuilder.RefreshMeshes(scene);
        VecnaCurseMindscapeBuilder.RefreshMeshes(scene);

        foreach (string fitting in new[] { "Tub", "Sink", "Toilet" })
        {
            Transform holder = VecnaCurseRealmKit.FindInScene(scene, "VC_" + fitting);
            if (holder != null) VecnaCurseUpperFloorBuilder.Fitting(holder, fitting);
            else Debug.LogWarning("[Rebuild] not found: VC_" + fitting);
        }

        Transform act3 = VecnaCurseRealmKit.FindInScene(scene, "VC_Act3");
        Transform crate = act3.Find("VC_GunCrate");
        if (crate != null && crate.GetComponent<MeshFilter>() != null)
        {
            Object.DestroyImmediate(crate.gameObject);
            VecnaCurseActsBuilder.Crate(act3, "VC_GunCrate", new Vector3(-6.4f, 0f, 93.5f));
        }
        VecnaCurseActsBuilder.StoryLocks(act3);

        VecnaCurseSurfaceDetail.Apply();

        var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(Pipeline);
        pipeline.renderScale = 1f;
        EditorUtility.SetDirty(pipeline);

        Check();
        foreach (MeshCollider c in Object.FindObjectsByType<MeshCollider>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (c.sharedMesh == null) Debug.LogError($"[Rebuild] {c.name} has lost its collision mesh");
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Debug.Log("[Rebuild] quality pass finished");
    }

    /// <summary>One metre per UV unit, projected along the strongest axis of each vertex normal.</summary>
    static void BoxUV(Mesh mesh)
    {
        Vector3[] v = mesh.vertices, n = mesh.normals;
        var uv = new Vector2[v.Length];
        for (int i = 0; i < v.Length; i++)
        {
            Vector3 a = new Vector3(Mathf.Abs(n[i].x), Mathf.Abs(n[i].y), Mathf.Abs(n[i].z));
            uv[i] = a.y >= a.x && a.y >= a.z ? new Vector2(v[i].x, v[i].z) : a.x >= a.z ? new Vector2(v[i].z, v[i].y) : new Vector2(v[i].x, v[i].y);
        }
        mesh.uv = uv;
    }

    /// <summary>A normal map needs UVs and tangents; without them a surface turns black or flat.</summary>
    static void Check()
    {
        var seen = new HashSet<string>();
        foreach (MeshFilter f in Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            var r = f.GetComponent<MeshRenderer>();
            if (r == null || f.sharedMesh == null) continue;
            foreach (Material m in r.sharedMaterials)
            {
                if (m == null || !m.HasProperty("_BumpMap") || m.GetTexture("_BumpMap") == null) continue;
                bool uv = f.sharedMesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.TexCoord0);
                bool tangent = f.sharedMesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.Tangent);
                if (uv && tangent) continue;
                string path = AssetDatabase.GetAssetPath(f.sharedMesh);
                if (!uv && path.EndsWith(".asset")) { BoxUV(f.sharedMesh); f.sharedMesh.RecalculateTangents(); EditorUtility.SetDirty(f.sharedMesh); continue; }
                if (uv && path.EndsWith(".asset")) { f.sharedMesh.RecalculateTangents(); EditorUtility.SetDirty(f.sharedMesh); continue; }
                if (seen.Add(f.sharedMesh.name + m.name)) Debug.LogWarning($"[Rebuild] {f.name} ({f.sharedMesh.name}, {m.name}): uv {uv}, tangents {tangent}");
            }
        }
    }
}
