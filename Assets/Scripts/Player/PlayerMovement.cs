using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

/// Camera-relative WASD movement with a dodge roll (Space).
/// The roll gives a short invincibility window.
/// Arenas change how you move by setting terrainSpeedMultiplier / terrainAcceleration
/// (see TerrainZone), so there's one controller for every map.
[RequireComponent(typeof(CharacterController))]
public class PlayerMovement : MonoBehaviour
{
    [Header("Move")]
    public float moveSpeed = 6f;
    [Tooltip("How fast you reach full speed. Lower = slippery.")]
    public float acceleration = 40f;
    public float turnSpeed = 720f;
    public float gravity = -25f;

    [Header("Dodge roll")]
    public float dodgeDistance = 5f;
    public float dodgeDuration = 0.35f;
    [Tooltip("Seconds of invincibility from the start of the roll.")]
    public float dodgeInvulnerableTime = 0.3f;
    public float dodgeCooldown = 0.6f;
    public AudioSource dodgeAudio;

    [Header("Refs")]
    public Transform cameraTransform;
    public Animator animator;

    // Set by terrain zones (snow, water, ice...). 1 = normal.
    [HideInInspector] public float terrainSpeedMultiplier = 1f;
    [HideInInspector] public float terrainAccelerationMultiplier = 1f;
    // Set by the bow while drawing.
    [HideInInspector] public float aimSpeedMultiplier = 1f;

    /// When set (aiming, lock-on) the player faces this way instead of where they move.
    public Vector3? FacingOverride { get; set; }
    public bool CanControl { get; set; } = true;
    public bool IsDodging { get; private set; }

    CharacterController controller;
    PlayerHealth health;
    Vector3 velocity;
    float verticalVelocity;
    float nextDodgeTime;

    void Awake()
    {
        controller = GetComponent<CharacterController>();
        health = GetComponent<PlayerHealth>();
        if (!cameraTransform && Camera.main) cameraTransform = Camera.main.transform;
        if (health) health.OnDied += () => CanControl = false;
    }

    void Update()
    {
        Vector3 wishDir = ReadMoveInput();

        if (!IsDodging)
        {
            var kb = Keyboard.current;
            if (CanControl && kb != null && kb.spaceKey.wasPressedThisFrame && Time.time >= nextDodgeTime)
            {
                StartCoroutine(Dodge(wishDir.sqrMagnitude > 0.01f ? wishDir.normalized : transform.forward));
            }
            else
            {
                float speed = moveSpeed * terrainSpeedMultiplier * aimSpeedMultiplier;
                float accel = acceleration * terrainAccelerationMultiplier;
                velocity = Vector3.MoveTowards(velocity, wishDir * speed, accel * Time.deltaTime);

                Vector3 face = FacingOverride ?? wishDir;
                face.y = 0f;
                if (face.sqrMagnitude > 0.001f)
                {
                    transform.rotation = Quaternion.RotateTowards(
                        transform.rotation, Quaternion.LookRotation(face), turnSpeed * Time.deltaTime);
                }
            }
        }

        if (controller.isGrounded && verticalVelocity < 0f) verticalVelocity = -2f;
        verticalVelocity += gravity * Time.deltaTime;

        Vector3 horizontal = IsDodging ? Vector3.zero : velocity;
        controller.Move((horizontal + Vector3.up * verticalVelocity) * Time.deltaTime);

        AnimUtil.Float(animator, "Speed", new Vector3(velocity.x, 0f, velocity.z).magnitude / Mathf.Max(0.01f, moveSpeed));
    }

    Vector3 ReadMoveInput()
    {
        var kb = Keyboard.current;
        if (!CanControl || kb == null) return Vector3.zero;

        Vector2 input = Vector2.zero;
        if (kb.wKey.isPressed) input.y += 1f;
        if (kb.sKey.isPressed) input.y -= 1f;
        if (kb.dKey.isPressed) input.x += 1f;
        if (kb.aKey.isPressed) input.x -= 1f;
        input = Vector2.ClampMagnitude(input, 1f);

        Vector3 fwd = cameraTransform ? cameraTransform.forward : Vector3.forward;
        fwd.y = 0f;
        fwd.Normalize();
        Vector3 right = new Vector3(fwd.z, 0f, -fwd.x);
        return fwd * input.y + right * input.x;
    }

    IEnumerator Dodge(Vector3 dir)
    {
        IsDodging = true;
        nextDodgeTime = Time.time + dodgeCooldown;
        velocity = Vector3.zero;
        transform.rotation = Quaternion.LookRotation(dir);
        AnimUtil.Trigger(animator, "Dodge");
        if (dodgeAudio) dodgeAudio.Play();
        if (health) health.DodgeInvulnerable = true;

        float t = 0f;
        float speed = dodgeDistance / dodgeDuration * terrainSpeedMultiplier;
        while (t < dodgeDuration)
        {
            t += Time.deltaTime;
            if (health && t >= dodgeInvulnerableTime) health.DodgeInvulnerable = false;
            controller.Move(dir * speed * Time.deltaTime);
            yield return null;
        }

        if (health) health.DodgeInvulnerable = false;
        velocity = dir * moveSpeed * 0.5f;
        IsDodging = false;
    }

    /// Use this to move the player instantly (CharacterController ignores transform.position otherwise).
    public void Teleport(Vector3 position, Quaternion rotation)
    {
        controller.enabled = false;
        transform.SetPositionAndRotation(position, rotation);
        controller.enabled = true;
        velocity = Vector3.zero;
    }
}
