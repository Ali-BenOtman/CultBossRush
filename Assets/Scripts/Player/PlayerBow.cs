using UnityEngine;
using UnityEngine.InputSystem;

/// Hold left mouse to draw, release to shoot. A longer draw = faster arrow.
/// Press E next to a lit campfire to dip your arrows: the next few shots are fire arrows.
public class PlayerBow : MonoBehaviour
{
    [Header("Refs")]
    public Arrow arrowPrefab;
    public Transform firePoint;
    public ThirdPersonCamera cameraRig;
    public Animator animator;
    [Tooltip("Flame on the bow/arrow tip that shows while you have fire arrows.")]
    public GameObject fireReadyVisual;
    public AudioSource drawAudio, shootAudio, igniteAudio;

    [Header("Shooting")]
    public float minDrawTime = 0.15f;
    public float fullDrawTime = 0.8f;
    public float minArrowSpeed = 20f;
    public float maxArrowSpeed = 45f;
    public float cooldown = 0.25f;
    [Tooltip("Movement speed while drawing (0.5 = half speed).")]
    public float drawMoveMultiplier = 0.5f;
    public float aimMaxDistance = 100f;
    [Tooltip("Untick the Player layer so you don't aim at yourself.")]
    public LayerMask aimMask = ~0;

    [Header("Fire arrows")]
    public int fireArrowsPerDip = 3;
    [Tooltip("If on, walking into a fire's dip range ignites your arrows automatically (no E needed).")]
    public bool autoDip = false;

    public int FireArrows { get; private set; }
    public bool IsDrawing { get; private set; }
    /// 0..1 draw strength, for a UI crosshair or animation.
    public float DrawAmount { get; private set; }
    /// True while standing close enough to a lit fire to dip. Use it for a "Press E" prompt.
    public bool CanDipNow { get; private set; }

    PlayerMovement movement;
    PlayerHealth health;
    Camera cam;
    float drawStart;
    float nextShotTime;

    void Awake()
    {
        movement = GetComponent<PlayerMovement>();
        health = GetComponent<PlayerHealth>();
        cam = Camera.main;
        if (!cameraRig && cam) cameraRig = cam.GetComponent<ThirdPersonCamera>();
        UpdateFireVisual();
    }

    void Update()
    {
        var mouse = Mouse.current;
        var kb = Keyboard.current;
        if (mouse == null || Time.timeScale == 0f || (health && health.IsDead) || (movement && !movement.CanControl))
        {
            CancelDraw();
            return;
        }

        // Dipping
        var fire = Campfire.DipFireAt(transform.position);
        CanDipNow = fire != null && FireArrows < fireArrowsPerDip;
        if (CanDipNow && (autoDip || (kb != null && kb.eKey.wasPressedThisFrame)))
        {
            FireArrows = fireArrowsPerDip;
            if (igniteAudio) igniteAudio.Play();
            AnimUtil.Trigger(animator, "Dip");
            UpdateFireVisual();
        }

        // Drawing
        bool dodging = movement && movement.IsDodging;
        if (mouse.leftButton.wasPressedThisFrame && Time.time >= nextShotTime && !dodging)
        {
            IsDrawing = true;
            drawStart = Time.time;
            AnimUtil.Bool(animator, "Drawing", true);
            if (drawAudio) drawAudio.Play();
        }

        if (IsDrawing)
        {
            if (dodging) { CancelDraw(); return; }

            DrawAmount = Mathf.Clamp01((Time.time - drawStart) / fullDrawTime);
            if (movement)
            {
                movement.aimSpeedMultiplier = drawMoveMultiplier;
                Vector3 f = AimTarget() - transform.position;
                f.y = 0f;
                movement.FacingOverride = f;
            }

            if (mouse.leftButton.wasReleasedThisFrame)
            {
                if (Time.time - drawStart >= minDrawTime) Shoot();
                CancelDraw();
            }
        }
    }

    Vector3 AimTarget()
    {
        if (cameraRig && cameraRig.CurrentLock) return cameraRig.CurrentLock.AimPoint;
        if (!cam) return transform.position + transform.forward * 20f;

        Ray ray = cam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
        if (Physics.Raycast(ray, out RaycastHit hit, aimMaxDistance, aimMask, QueryTriggerInteraction.Ignore))
            return hit.point;
        return ray.GetPoint(aimMaxDistance);
    }

    void Shoot()
    {
        if (!arrowPrefab) { Debug.LogWarning("PlayerBow: no arrow prefab assigned."); return; }

        Transform fp = firePoint ? firePoint : transform;
        Vector3 dir = (AimTarget() - fp.position).normalized;
        float speed = Mathf.Lerp(minArrowSpeed, maxArrowSpeed, DrawAmount);

        bool fire = FireArrows > 0;
        if (fire) FireArrows--;

        Arrow a = Instantiate(arrowPrefab, fp.position, Quaternion.LookRotation(dir));
        a.Launch(dir * speed, fire, gameObject);

        nextShotTime = Time.time + cooldown;
        AnimUtil.Trigger(animator, "Shoot");
        if (shootAudio) shootAudio.Play();
        UpdateFireVisual();
    }

    void CancelDraw()
    {
        if (!IsDrawing && DrawAmount == 0f) return;
        IsDrawing = false;
        DrawAmount = 0f;
        AnimUtil.Bool(animator, "Drawing", false);
        if (movement)
        {
            movement.aimSpeedMultiplier = 1f;
            movement.FacingOverride = null;
        }
    }

    void UpdateFireVisual()
    {
        if (fireReadyVisual) fireReadyVisual.SetActive(FireArrows > 0);
    }
}
