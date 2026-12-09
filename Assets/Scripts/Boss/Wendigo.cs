using System.Collections;
using UnityEngine;

/// THE WENDIGO
/// Gimmick: fire. It won't come near a lit campfire, and only fire arrows hurt it.
/// Phase 1: Stalk (circles you), Slash (2-hit claw combo), Mimic Scream (calls in your friend's
///          voice from a fake direction, then lunges from the opposite side).
/// Phase 2 ("the dark"): lights go out, fewer fires, it kicks snow on the fire you're hiding at,
///          and gets a fast Lunge out of the darkness.
///
/// Movement is simple (no NavMesh): keep the arena floor flat and roughly circular.
public class Wendigo : BossBase
{
    [Header("Arena")]
    public Transform arenaCenter;
    public float arenaRadius = 25f;

    [Header("Movement")]
    public float stalkSpeed = 4f;
    public float runSpeed = 9f;
    public float turnSpeed = 360f;
    public float stalkDistance = 9f;
    public Vector2 stalkTimeRange = new Vector2(1.5f, 3f);
    [Tooltip("Extra distance it keeps from a lit fire's safe radius.")]
    public float firePadding = 1f;

    [Header("Slash")]
    public float slashRange = 2.8f;
    public float slashWindup = 0.6f;
    public float slashRadius = 1.8f;
    public int slashHits = 2;
    public float slashGap = 0.4f;
    public float slashRecover = 0.9f;
    public AudioClip slashClip;

    [Header("Mimic scream")]
    [Tooltip("Your friend's voice lines (\"Over here!\", \"Help me!\"). Record these for real: the jam bans AI audio.")]
    public AudioClip[] mimicClips;
    public AudioClip growlClip;
    public float screamFakeDistance = 12f;
    public float screamHiddenTime = 1.4f;
    public float lungeTelegraph = 0.45f;

    [Header("Lunge")]
    public float lungeSpeed = 22f;
    public float lungeDuration = 0.6f;
    public float lungeHitRadius = 1.6f;
    public float lungeRecover = 1f;

    [Header("Flinch (normal arrows)")]
    public float flinchTime = 0.5f;
    public float flinchCooldown = 2.5f;

    [Header("Phase 2: the dark")]
    public Light sunLight;
    public float darkSunIntensity = 0.02f;
    public Color darkAmbient = new Color(0.02f, 0.02f, 0.04f);
    public float darkenTime = 2.5f;
    public GameObject eyesGlow;
    public CampfireDirector campfireDirector;
    public int phase2LitFires = 1;
    public float kickWindup = 1.2f;
    public AudioClip roarClip;

    [Header("Visuals")]
    [Tooltip("Hidden while it 'vanishes' during the mimic scream.")]
    public Renderer[] bodyRenderers;
    [Tooltip("Snow footprints / breath particles. Keep visible in the dark.")]
    public ParticleSystem footprints;

    Coroutine brain;
    float nextFlinchTime;
    float circleSign = 1f;
    float groundY;
    bool busyUninterruptible;

    protected override void Start()
    {
        base.Start();
        groundY = transform.position.y;
        if (eyesGlow) eyesGlow.SetActive(false);
        brain = StartCoroutine(Brain());
    }

    // ---------------- Damage rules ----------------

    protected override bool CanBeDamagedBy(DamageInfo info) => info.isFire;

    protected override void OnBlockedHit(DamageInfo info)
    {
        // Normal arrows only make it flinch, with a cooldown so you can't stun-lock it.
        if (busyUninterruptible || Time.time < nextFlinchTime) return;
        nextFlinchTime = Time.time + flinchCooldown;
        Restart(Flinch());
    }

    protected override void OnHurt(DamageInfo info)
    {
        AnimUtil.Trigger(animator, "Hurt");
    }

    // ---------------- Brain ----------------

    void Restart(IEnumerator next)
    {
        if (brain != null) StopCoroutine(brain);
        ShowBody(true);
        brain = StartCoroutine(RunThenBrain(next));
    }

    IEnumerator RunThenBrain(IEnumerator first)
    {
        yield return first;
        yield return Brain();
    }

    IEnumerator Brain()
    {
        yield return new WaitForSeconds(1f);
        while (!IsDead)
        {
            yield return Stalk(Random.Range(stalkTimeRange.x, stalkTimeRange.y));
            if (IsDead || !player || (playerHealth && playerHealth.IsDead)) { yield return Idle(); continue; }
            yield return ChooseAttack();
        }
    }

    IEnumerator Idle()
    {
        AnimUtil.Float(animator, "Speed", 0f);
        yield return new WaitForSeconds(0.5f);
    }

    IEnumerator ChooseAttack()
    {
        Campfire safeFire = Campfire.SafeFireAt(player.position);
        float dist = FlatDistanceToPlayer();

        if (safeFire)
        {
            // Player is hiding at a fire.
            if (Phase == 2 && Random.value < 0.6f) yield return KickSnow(safeFire);
            else if (Random.value < 0.4f) yield return MimicScream();
            // else: keep stalking, it's scared.
            yield break;
        }

        if (dist <= slashRange + 1f) { yield return Slash(); yield break; }

        float r = Random.value;
        if (Phase == 1)
        {
            if (r < 0.35f) yield return MimicScream();
            else yield return ApproachAndSlash();
        }
        else
        {
            if (r < 0.4f) yield return Lunge();
            else if (r < 0.7f) yield return MimicScream();
            else yield return ApproachAndSlash();
        }
    }

    // ---------------- Movement ----------------

    IEnumerator Stalk(float duration)
    {
        if (Random.value < 0.3f) circleSign = -circleSign;
        float t = 0f;
        while (t < duration && player)
        {
            t += Time.deltaTime;

            // Circle around the player at stalkDistance.
            Vector3 fromPlayer = transform.position - player.position;
            fromPlayer.y = 0f;
            if (fromPlayer.sqrMagnitude < 0.01f) fromPlayer = -transform.forward;
            Vector3 orbit = Quaternion.Euler(0f, 25f * circleSign, 0f) * fromPlayer.normalized * stalkDistance;
            Vector3 goal = player.position + orbit;

            MoveTowardsPoint(goal, stalkSpeed);
            TurnTowards(FlatDirectionToPlayer(), turnSpeed);

            // Player left the fire and is close: stop circling and attack.
            if (t > 0.5f && !Campfire.SafeFireAt(player.position) && FlatDistanceToPlayer() < slashRange + 1f) break;
            yield return null;
        }
        AnimUtil.Float(animator, "Speed", 0f);
    }

    /// Moves toward a point but never steps into a lit fire's safe zone or out of the arena.
    /// Returns false if it was blocked by fire.
    bool MoveTowardsPoint(Vector3 goal, float speed)
    {
        goal = KeepOutOfFire(ClampToArena(goal));
        Vector3 next = Vector3.MoveTowards(transform.position, new Vector3(goal.x, groundY, goal.z), speed * Time.deltaTime);
        Vector3 safeNext = KeepOutOfFire(next);
        bool blocked = (safeNext - next).sqrMagnitude > 0.0001f;
        safeNext.y = groundY;
        AnimUtil.Float(animator, "Speed", speed / runSpeed);
        transform.position = safeNext;
        return !blocked;
    }

    Vector3 KeepOutOfFire(Vector3 p)
    {
        foreach (var c in Campfire.All)
        {
            if (!c.IsLit) continue;
            Vector3 d = p - c.transform.position;
            d.y = 0f;
            float min = c.safeRadius + firePadding;
            if (d.magnitude < min)
            {
                if (d.sqrMagnitude < 0.0001f) d = Vector3.forward;
                Vector3 pushed = c.transform.position + d.normalized * min;
                p = new Vector3(pushed.x, p.y, pushed.z);
            }
        }
        return p;
    }

    Vector3 ClampToArena(Vector3 p)
    {
        Vector3 center = arenaCenter ? arenaCenter.position : Vector3.zero;
        Vector3 d = p - center;
        d.y = 0f;
        if (d.magnitude > arenaRadius) d = d.normalized * arenaRadius;
        return new Vector3(center.x + d.x, p.y, center.z + d.z);
    }

    // ---------------- Attacks ----------------

    IEnumerator ApproachAndSlash()
    {
        float t = 0f;
        while (t < 3f && player && FlatDistanceToPlayer() > slashRange)
        {
            t += Time.deltaTime;
            if (Campfire.SafeFireAt(player.position)) yield break; // player reached a fire, give up
            MoveTowardsPoint(player.position, runSpeed);
            TurnTowards(FlatDirectionToPlayer(), turnSpeed);
            yield return null;
        }
        if (FlatDistanceToPlayer() <= slashRange + 0.5f) yield return Slash();
    }

    IEnumerator Slash()
    {
        AnimUtil.Float(animator, "Speed", 0f);
        for (int i = 0; i < slashHits; i++)
        {
            AnimUtil.Trigger(animator, "Slash");
            float wind = i == 0 ? slashWindup : slashGap;
            float t = 0f;
            while (t < wind)
            {
                t += Time.deltaTime;
                TurnTowards(FlatDirectionToPlayer(), turnSpeed * 0.5f); // tracks you a little during windup
                yield return null;
            }
            PlayClip(slashClip);
            Vector3 hitCenter = transform.position + transform.forward * (slashRange * 0.6f) + Vector3.up;
            HitPlayerInSphere(hitCenter, slashRadius);
            // small step forward with each swipe
            MoveTowardsPoint(transform.position + transform.forward * 0.8f, 20f);
        }
        yield return new WaitForSeconds(slashRecover);
    }

    IEnumerator MimicScream()
    {
        busyUninterruptible = true;
        AnimUtil.Trigger(animator, "Scream");
        PlayClip(growlClip);
        yield return new WaitForSeconds(0.6f);

        // Vanish into the trees.
        ShowBody(false);

        // Friend's voice from a fake direction...
        Vector3 fakeDir = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f) * Vector3.forward;
        if (mimicClips != null && mimicClips.Length > 0 && player)
        {
            var clip = mimicClips[Random.Range(0, mimicClips.Length)];
            if (clip) AudioSource.PlayClipAtPoint(clip, player.position + fakeDir * screamFakeDistance, 1f);
        }
        yield return new WaitForSeconds(screamHiddenTime);

        // ...then reappear on the OPPOSITE side and lunge. The quiet growl is the real tell.
        if (player)
        {
            Vector3 spot = KeepOutOfFire(ClampToArena(player.position - fakeDir * screamFakeDistance));
            spot.y = groundY;
            transform.position = spot;
            transform.rotation = Quaternion.LookRotation(FlatDirectionToPlayer());
        }
        ShowBody(true);
        PlayClip(growlClip);
        busyUninterruptible = false;
        yield return Lunge();
    }

    IEnumerator Lunge()
    {
        if (!player) yield break;
        AnimUtil.Trigger(animator, "LungeWindup");
        float t = 0f;
        while (t < lungeTelegraph)
        {
            t += Time.deltaTime;
            TurnTowards(FlatDirectionToPlayer(), turnSpeed * 2f);
            yield return null;
        }

        AnimUtil.Trigger(animator, "Lunge");
        busyUninterruptible = true;
        Vector3 dir = transform.forward;
        bool hit = false;
        t = 0f;
        while (t < lungeDuration)
        {
            t += Time.deltaTime;
            bool free = MoveTowardsPoint(transform.position + dir * 5f, lungeSpeed);
            if (!hit) hit = HitPlayerInSphere(transform.position + Vector3.up + dir * 0.8f, lungeHitRadius);
            if (!free) break; // stopped by fire, it recoils
            yield return null;
        }
        busyUninterruptible = false;
        AnimUtil.Float(animator, "Speed", 0f);
        yield return new WaitForSeconds(lungeRecover);
    }

    IEnumerator KickSnow(Campfire fire)
    {
        // Walk to the edge of the fire, kick snow on it, then lunge at the exposed player.
        Vector3 fromFire = transform.position - fire.transform.position;
        fromFire.y = 0f;
        Vector3 edge = fire.transform.position + fromFire.normalized * (fire.safeRadius + firePadding);

        float t = 0f;
        while (t < 4f && (transform.position - new Vector3(edge.x, groundY, edge.z)).sqrMagnitude > 0.25f)
        {
            t += Time.deltaTime;
            MoveTowardsPoint(edge, runSpeed);
            TurnTowards(fire.transform.position - transform.position, turnSpeed);
            yield return null;
        }

        AnimUtil.Trigger(animator, "Kick");
        yield return new WaitForSeconds(kickWindup);
        fire.WarnThenExtinguish(0.3f);
        yield return new WaitForSeconds(0.4f);
        yield return Lunge();
    }

    IEnumerator Flinch()
    {
        AnimUtil.Trigger(animator, "Flinch");
        AnimUtil.Float(animator, "Speed", 0f);
        yield return new WaitForSeconds(flinchTime);
    }

    // ---------------- Phase 2 ----------------

    protected override void OnPhase2Start()
    {
        Restart(Phase2Transition());
    }

    IEnumerator Phase2Transition()
    {
        busyUninterruptible = true;
        AnimUtil.Trigger(animator, "Roar");
        PlayClip(roarClip);

        float startSun = sunLight ? sunLight.intensity : 0f;
        Color startAmbient = RenderSettings.ambientLight;
        float t = 0f;
        while (t < darkenTime)
        {
            t += Time.deltaTime;
            float k = t / darkenTime;
            if (sunLight) sunLight.intensity = Mathf.Lerp(startSun, darkSunIntensity, k);
            RenderSettings.ambientLight = Color.Lerp(startAmbient, darkAmbient, k);
            yield return null;
        }

        if (eyesGlow) eyesGlow.SetActive(true);
        if (campfireDirector) campfireDirector.SetLitCount(phase2LitFires);
        busyUninterruptible = false;
    }

    protected override void OnDeath()
    {
        ShowBody(true);
        if (eyesGlow) eyesGlow.SetActive(false);
        if (campfireDirector) campfireDirector.LightAll();
    }

    void ShowBody(bool on)
    {
        if (bodyRenderers != null) foreach (var r in bodyRenderers) if (r) r.enabled = on;
        if (eyesGlow && Phase == 2) eyesGlow.SetActive(on);
        if (footprints)
        {
            if (on) footprints.Play();
            else footprints.Stop();
        }
    }
}
