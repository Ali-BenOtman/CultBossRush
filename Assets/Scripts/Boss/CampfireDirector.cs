using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// Cycles which campfires are lit. Fires flicker for warnTime before going out,
/// so the player knows to move to the next one.
public class CampfireDirector : MonoBehaviour
{
    [Tooltip("Leave empty to use every Campfire in the scene.")]
    public List<Campfire> fires = new List<Campfire>();
    public int litCount = 2;
    public float cycleTime = 10f;
    public float warnTime = 2f;
    public bool runOnStart = true;

    Coroutine loop;

    void Start()
    {
        if (fires.Count == 0) fires.AddRange(FindObjectsByTypeCompat());
        if (runOnStart) Begin();
    }

    static Campfire[] FindObjectsByTypeCompat()
    {
#if UNITY_2023_1_OR_NEWER
        return FindObjectsByType<Campfire>(FindObjectsSortMode.None);
#else
        return FindObjectsOfType<Campfire>();
#endif
    }

    public void Begin()
    {
        if (loop != null) StopCoroutine(loop);
        loop = StartCoroutine(Loop());
    }

    public void Stop()
    {
        if (loop != null) StopCoroutine(loop);
        loop = null;
    }

    public void SetLitCount(int count)
    {
        litCount = Mathf.Clamp(count, 0, fires.Count);
        Begin();
    }

    public void LightAll()
    {
        Stop();
        foreach (var f in fires) f.SetLit(true);
    }

    IEnumerator Loop()
    {
        // Wait one frame so every Campfire has run its own Start first.
        yield return null;
        bool first = true;

        while (true)
        {
            // Pick a new random set, preferring fires that aren't lit right now.
            var shuffled = new List<Campfire>(fires);
            for (int i = shuffled.Count - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                (shuffled[i], shuffled[j]) = (shuffled[j], shuffled[i]);
            }
            // Unlit fires first, so the safe spots actually move around.
            var ordered = new List<Campfire>();
            foreach (var f in shuffled) if (!f.IsLit) ordered.Add(f);
            foreach (var f in shuffled) if (f.IsLit) ordered.Add(f);
            shuffled = ordered;
            var next = new HashSet<Campfire>();
            for (int i = 0; i < litCount && i < shuffled.Count; i++) next.Add(shuffled[i]);

            foreach (var f in fires)
            {
                if (!f.IsLit || next.Contains(f)) continue;
                if (first) f.SetLit(false);          // start of the fight: just turn them off
                else f.WarnThenExtinguish(warnTime); // later: flicker first as a warning
            }
            first = false;

            // Light the new ones right away so there's always somewhere to run.
            foreach (var f in next) if (!f.IsLit) f.SetLit(true);

            yield return new WaitForSeconds(cycleTime);
        }
    }
}
