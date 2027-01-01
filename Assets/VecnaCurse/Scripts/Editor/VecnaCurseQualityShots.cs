using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Renders fixed viewpoints of Chapter 1 to PNG, to compare models and materials before and after a change
/// without the headset. Never saves the scene.
/// Command line: -batchmode -quit -buildTarget Android -executeMethod VecnaCurseQualityShots.Run -shotDir "folder"
/// </summary>
public static class VecnaCurseQualityShots
{
    struct Shot
    {
        public string Name, Zone;
        public Vector3 Eye, Look;
        public bool Torch;
        public Shot(string name, string zone, Vector3 eye, Vector3 look, bool torch = true) { Name = name; Zone = zone; Eye = eye; Look = look; Torch = torch; }
    }

    const string Hawkins = "VC_Atmosphere_Hawkins";

    static readonly Shot[] Shots =
    {
        new Shot("01_street_barrier", Hawkins, new Vector3(0.4f, 1.6f, 113.8f), new Vector3(0.3f, 0.9f, 118f)),
        new Shot("02_lights_wall", Hawkins, new Vector3(-4f, 1.6f, 99f), new Vector3(-9.2f, 1.2f, 99f)),
        new Shot("03_dining_cupboard", Hawkins, new Vector3(405.2f, 1.6f, 4.6f), new Vector3(406.2f, 1.2f, 8f)),
        new Shot("04_living", Hawkins, new Vector3(394.4f, 1.6f, 5.8f), new Vector3(390.5f, 0.7f, 2f)),
        new Shot("05_dining_table", Hawkins, new Vector3(404f, 1.6f, 6.4f), new Vector3(406.5f, 0.6f, 3.2f)),
        new Shot("06_bedroom", Hawkins, new Vector3(398f, 1.6f, 11f), new Vector3(394.5f, 0.6f, 14.5f)),
        new Shot("07_clock_room", Hawkins, new Vector3(402f, 1.6f, 11.3f), new Vector3(405f, 1f, 15.5f)),
        new Shot("08_bathroom", Hawkins, new Vector3(401.6f, 5f, 10.6f), new Vector3(404f, 4f, 13.5f)),
        new Shot("09_basement", Hawkins, new Vector3(413f, -2.4f, 11.5f), new Vector3(418f, -3.2f, 17f)),
        new Shot("10_memory_gate", Hawkins, new Vector3(421.2f, -2.4f, 14.4f), new Vector3(425.5f, -2.9f, 12.6f), false),
        new Shot("11_ud_arrival", "VC_Atmosphere_UpsideDown", new Vector3(0f, 1.6f, -576f), new Vector3(0f, 1.2f, -600f), false),
        new Shot("13_hall_stairs", Hawkins, new Vector3(401.8f, 1.6f, 2f), new Vector3(398f, 1.3f, 7f)),
        new Shot("14_store_room", Hawkins, new Vector3(398.2f, 5f, 10.8f), new Vector3(395.5f, 4.2f, 13.5f)),
        new Shot("15_mindscape", "VC_Atmosphere_Mindscape", new Vector3(-700f, 1.6f, -12f), new Vector3(-700f, 1.5f, 6f), false),
        new Shot("16_creel_front", Hawkins, new Vector3(0f, 1.6f, 119f), new Vector3(0f, 4f, 135f)),
        new Shot("12_ud_trap", "VC_Atmosphere_UpsideDown", new Vector3(-0.5f, 1.6f, -595f), new Vector3(-2.5f, 0.2f, -598f)),
    };

    /// <summary>Quality pass and images in one editor session.</summary>
    public static void RunWithPass() { VecnaCurseQualityPass.Run(); Run(); }

    public static void Run()
    {
        string dir = null;
        string[] args = System.Environment.GetCommandLineArgs();
        for (int i = 0; i < args.Length - 1; i++) if (args[i] == "-shotDir") dir = args[i + 1];
        if (string.IsNullOrEmpty(dir)) throw new System.ArgumentException("-shotDir is missing");
        Directory.CreateDirectory(dir);

        EditorSceneManager.OpenScene("Assets/Save The Hawkins/Scenes/Vecna Curse.unity");
        foreach (VCCheckpointRing ring in Object.FindObjectsByType<VCCheckpointRing>(FindObjectsInactive.Include, FindObjectsSortMode.None)) ring.gameObject.SetActive(false);
        foreach (VCCollectableMarker marker in Object.FindObjectsByType<VCCollectableMarker>(FindObjectsInactive.Include, FindObjectsSortMode.None)) marker.gameObject.SetActive(false);
        foreach (Transform t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (t.name.Contains("DayDome") || t.name.Contains("DaySky")) t.gameObject.SetActive(false);
        var camGo = new GameObject("QualityShotCamera");
        var cam = camGo.AddComponent<Camera>();
        cam.fieldOfView = 80f;
        cam.nearClipPlane = 0.05f;
        cam.farClipPlane = 400f;
        cam.allowHDR = false;
        var torch = new GameObject("QualityShotTorch").AddComponent<Light>();
        torch.transform.SetParent(camGo.transform, false);
        torch.transform.localPosition = new Vector3(0.2f, -0.25f, 0f);
        torch.type = LightType.Spot;
        torch.color = new Color(1f, 0.9f, 0.72f);
        torch.intensity = 6f;
        torch.range = 14f;
        torch.spotAngle = 75f;
        torch.innerSpotAngle = 25f;

        var rt = new RenderTexture(1100, 900, 24) { antiAliasing = 4 };
        cam.targetTexture = rt;
        var image = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
        foreach (Shot s in Shots)
        {
            foreach (VCAtmosphereZone zone in Object.FindObjectsByType<VCAtmosphereZone>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (zone.name == s.Zone) zone.Apply();
            camGo.transform.SetPositionAndRotation(s.Eye, Quaternion.LookRotation(s.Look - s.Eye));
            torch.enabled = s.Torch;
            DynamicGI.UpdateEnvironment();
            cam.Render(); // the ambient light of a new zone only reaches the second frame
            cam.Render();
            RenderTexture.active = rt;
            image.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            image.Apply();
            RenderTexture.active = null;
            File.WriteAllBytes(Path.Combine(dir, s.Name + ".jpg"), image.EncodeToJPG(88));
        }
        Debug.Log($"[QualityShots] {Shots.Length} images written to {dir}");
    }
}
