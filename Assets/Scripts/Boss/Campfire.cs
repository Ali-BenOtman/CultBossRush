using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// A campfire in the Wendigo arena.
/// While lit: the Wendigo won't come inside safeRadius, and the player can dip arrows within dipRadius.
public class Campfire : MonoBehaviour
{
    public static readonly List<Campfire> All = new List<Campfire>();

    public float safeRadius = 4f;
    public float dipRadius = 2f;
    public bool startLit = true;

    [Header("Visuals / audio")]
    public GameObject fireVisual;
    public Light fireLight;
    public AudioSource fireAudio;
    public AudioSource extinguishAudio;

    public bool IsLit { get; private set; }
    /// True while it's flickering out. It still counts as lit.
    public bool IsDying { get; private set; }

    float baseIntensity;
    Coroutine dying;

    void Awake()
    {
        if (fireLight) baseIntensity = fireLight.intensity;
    }

    void OnEnable() => All.Add(this);
    void OnDisable() => All.Remove(this);
    void Start() => SetLit(startLit);

    public void SetLit(bool lit)
    {
        if (dying != null) { StopCoroutine(dying); dying = null; }
        IsDying = false;
        bool was = IsLit;
        IsLit = lit;

        if (fireVisual) fireVisual.SetActive(lit);
        if (fireLight) { fireLight.enabled = lit; fireLight.intensity = baseIntensity; }
        if (fireAudio)
        {
            if (lit && !fireAudio.isPlaying) fireAudio.Play();
            else if (!lit) fireAudio.Stop();
        }
        if (was && !lit && extinguishAudio) extinguishAudio.Play();
    }

    /// Flickers for warnTime (so the player can react) then goes out.
    public void WarnThenExtinguish(float warnTime)
    {
        if (!IsLit || IsDying) return;
        dying = StartCoroutine(Dying(warnTime));
    }

    IEnumerator Dying(float warnTime)
    {
        IsDying = true;
        float t = 0f;
        while (t < warnTime)
        {
            t += Time.deltaTime;
            if (fireLight) fireLight.intensity = baseIntensity * (0.3f + 0.7f * Mathf.PerlinNoise(Time.time * 12f, 0f)) * (1f - t / warnTime * 0.6f);
            yield return null;
        }
        dying = null;
        SetLit(false);
    }

    static float FlatDist(Vector3 a, Vector3 b) { a.y = 0f; b.y = 0f; return Vector3.Distance(a, b); }

    /// The lit fire whose safe zone contains pos, or null.
    public static Campfire SafeFireAt(Vector3 pos)
    {
        foreach (var c in All) if (c.IsLit && FlatDist(c.transform.position, pos) <= c.safeRadius) return c;
        return null;
    }

    /// The lit fire close enough to dip arrows in, or null.
    public static Campfire DipFireAt(Vector3 pos)
    {
        foreach (var c in All) if (c.IsLit && FlatDist(c.transform.position, pos) <= c.dipRadius) return c;
        return null;
    }

    void OnDrawGizmos()
    {
        Gizmos.color = new Color(1f, 0.5f, 0f, 0.6f);
        Gizmos.DrawWireSphere(transform.position, safeRadius);
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, dipRadius);
    }
}
