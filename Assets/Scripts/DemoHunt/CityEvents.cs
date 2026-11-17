using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Unscripted world events in Demo Hunt:
/// - Power surge: every 90-150 s the city's lights flicker and die for 10 s; enemies get bolder.
/// - Fissure eruption: every 25-45 s a glowing road fissure near the player rumbles, flares and
///   spits out a Demogorgon (telegraphed so it is scary but fair).
/// Reuses the dressing already in the scene; no extra realtime lights except one short flare.
/// </summary>
public class CityEvents : MonoBehaviour
{
    public Vector2 surgeInterval = new Vector2(90f, 150f);
    public float surgeDuration = 10f;
    public Vector2 eruptionInterval = new Vector2(25f, 45f);
    public int maxAliveForEruption = 10;

    EnemySpawner spawner;
    AudioClip heartbeat;
    Transform cam;
    readonly List<Renderer> pools = new List<Renderer>();
    readonly List<Transform> fissures = new List<Transform>();
    Light sun;
    float sunIntensity, ambient;
    public static bool SurgeActive { get; private set; }

    public static CityEvents Create(EnemySpawner spawner, AudioClip heartbeat)
    {
        var e = new GameObject("City Events").AddComponent<CityEvents>();
        e.spawner = spawner;
        e.heartbeat = heartbeat;
        return e;
    }

    void Start()
    {
        cam = Camera.main != null ? Camera.main.transform : null;
        var dressing = GameObject.Find("Demo Hunt Dressing");
        if (dressing != null)
        {
            foreach (var r in dressing.GetComponentsInChildren<Renderer>())
                if ((r.name == "VC_LightPool" || r.name == "Headlight Pool") && r.enabled) pools.Add(r);
            var f = dressing.transform.Find("Fissures");
            if (f != null) foreach (Transform t in f) fissures.Add(t);
        }
        foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None))
            if (l.type == LightType.Directional) { sun = l; break; }
        StartCoroutine(SurgeLoop());
        StartCoroutine(EruptionLoop());
    }

    void OnDestroy() => SurgeActive = false;

    // ---------------------------------------------------------------- power surge
    IEnumerator SurgeLoop()
    {
        while (true)
        {
            yield return new WaitForSeconds(Random.Range(surgeInterval.x, surgeInterval.y));
            if (BossActive()) continue; // don't stack with the boss fight
            yield return Surge();
        }
    }

    IEnumerator Surge()
    {
        GameHUD.Radio("Power's failing across town... stay close to your flashlight!");
        GameFx.Play2D(GameFx.RadioStatic, 0.6f, 0.6f);
        // Lights stutter, then die.
        for (int i = 0; i < 6; i++)
        {
            SetPools(i % 2 == 1);
            yield return new WaitForSeconds(Random.Range(0.08f, 0.25f));
        }
        SurgeActive = true;
        SetPools(false);
        GameFx.Play2D(GameFx.Boom, 0.7f, 0.5f);
        GameFx.HapticBoth(0.5f, 0.3f);
        if (sun != null) { sunIntensity = sun.intensity; sun.intensity *= 0.25f; }
        ambient = RenderSettings.ambientIntensity;
        RenderSettings.ambientIntensity = ambient * 0.35f;
        AudioSource beat = heartbeat != null ? GameFx.Play2D(heartbeat, 0.7f, 1.15f) : null;

        // Enemies get bolder in the dark.
        var boosted = new Dictionary<DemogorgonAI, float>();
        float end = Time.time + surgeDuration;
        while (Time.time < end)
        {
            foreach (var ai in DemogorgonAI.All)
                if (ai != null && !boosted.ContainsKey(ai)) { boosted[ai] = ai.SpeedMultiplier; ai.SetSpeedMultiplier(ai.SpeedMultiplier * 1.25f); }
            yield return new WaitForSeconds(0.5f);
        }

        foreach (var kv in boosted) if (kv.Key != null) kv.Key.SetSpeedMultiplier(kv.Value);
        if (beat != null) beat.Stop();
        if (sun != null) sun.intensity = sunIntensity;
        RenderSettings.ambientIntensity = ambient;
        for (int i = 0; i < 4; i++) { SetPools(i % 2 == 0); yield return new WaitForSeconds(0.12f); }
        SetPools(true);
        SurgeActive = false;
        GameHUD.Radio("Power's back. For now.");
    }

    void SetPools(bool on)
    {
        foreach (var r in pools) if (r != null) r.enabled = on;
    }

    // ---------------------------------------------------------------- fissure eruptions
    IEnumerator EruptionLoop()
    {
        yield return new WaitForSeconds(20f);
        while (true)
        {
            yield return new WaitForSeconds(Random.Range(eruptionInterval.x, eruptionInterval.y));
            if (spawner == null || DemogorgonAI.AliveCount >= maxAliveForEruption) continue;
            Transform f = PickFissure();
            if (f != null) yield return Erupt(f.position);
        }
    }

    // A fissure 10-35 m away, preferring ones roughly in view so the player sees it happen.
    Transform PickFissure()
    {
        if (cam == null) return null;
        Transform best = null;
        float bestScore = float.MaxValue;
        foreach (var f in fissures)
        {
            Vector3 to = f.position - cam.position; to.y = 0f;
            float d = to.magnitude;
            if (d < 10f || d > 35f) continue;
            float facing = Vector3.Dot(to / d, Flat(cam.forward)); // 1 = straight ahead
            float score = Mathf.Abs(d - 18f) - facing * 12f + Random.value * 6f;
            if (score < bestScore) { bestScore = score; best = f; }
        }
        return best;
    }

    IEnumerator Erupt(Vector3 pos)
    {
        // Telegraph: rumble + red flare glowing up out of the crack.
        GameFx.Play3D(GameFx.Thunder, pos, 1f, 0.45f, 50f);
        GameFx.HapticBoth(0.25f, 1.2f);
        var flare = GameFx.GlowPrimitive(PrimitiveType.Sphere, new Color(1f, 0.2f, 0.08f, 0.5f), new Vector3(3f, 0.15f, 1.2f));
        flare.transform.position = pos + Vector3.up * 0.1f;
        var light = GameFx.CreateLight(flare.transform, Vector3.up * 0.8f, new Color(1f, 0.2f, 0.08f), 8f, 0f);
        for (float t = 0f; t < 1.6f; t += Time.deltaTime)
        {
            float k = t / 1.6f;
            light.intensity = k * 6f * (Random.value < 0.15f ? 0.4f : 1f);
            flare.transform.localScale = new Vector3(3f, 0.15f + k * 0.5f, 1.2f + k * 0.8f);
            yield return null;
        }

        // Burst: debris, boom, and a Demogorgon claws out.
        GameFx.Burst(pos + Vector3.up * 0.5f, 18, 5f, 0.9f, new Color(1f, 0.3f, 0.1f), new Color(0.2f, 0.2f, 0.2f));
        GameFx.Play3D(GameFx.Boom, pos, 1f, 0.6f, 60f);
        GameFx.HapticBoth(0.6f, 0.25f);
        if (UnityEngine.AI.NavMesh.SamplePosition(pos, out var hit, 3f, UnityEngine.AI.NavMesh.AllAreas))
        {
            var type = Random.value < 0.35f ? DemogorgonType.Pouncer : (Random.value < 0.5f ? DemogorgonType.Runner : DemogorgonType.Normal);
            spawner.SpawnAt(hit.position, type, true, 1f);
        }
        for (float t = 0f; t < 0.8f; t += Time.deltaTime) { light.intensity = Mathf.Lerp(6f, 0f, t / 0.8f); yield return null; }
        Destroy(flare);
    }

    static bool BossActive()
    {
        foreach (var ai in DemogorgonAI.All) if (ai != null && ai.GetComponent<BossDemogorgon>() != null) return true;
        return false;
    }

    static Vector3 Flat(Vector3 v) { v.y = 0f; return v.sqrMagnitude > 0.001f ? v.normalized : Vector3.forward; }
}
