using UnityEngine;
using UnityEngine.InputSystem;

/// Over-the-shoulder orbit camera with lock-on (Tab or middle mouse).
/// Put this on the Main Camera (not parented to the player).
public class ThirdPersonCamera : MonoBehaviour
{
    public Transform target;
    public Vector3 pivotOffset = new Vector3(0f, 1.6f, 0f);
    public float distance = 5f;
    public float shoulderOffset = 0.6f;
    public float mouseSensitivity = 0.12f;
    public float minPitch = -30f, maxPitch = 70f;

    [Header("Collision")]
    public float collisionRadius = 0.25f;
    [Tooltip("Untick the Player layer here so the camera doesn't bump into the player.")]
    public LayerMask collisionMask = ~0;

    [Header("Lock-on")]
    public float lockOnRange = 40f;
    public float lockOnTurnSpeed = 8f;

    public LockOnTarget CurrentLock { get; private set; }

    float yaw, pitch = 15f;

    void Start()
    {
        SetCursorLocked(true);
        if (target) yaw = target.eulerAngles.y;
    }

    public static void SetCursorLocked(bool locked)
    {
        Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !locked;
    }

    void LateUpdate()
    {
        if (!target) return;
        var mouse = Mouse.current;
        var kb = Keyboard.current;
        bool playing = Time.timeScale > 0f;

        // Browsers drop the mouse lock when you press Esc. Click again to re-lock it.
        if (playing && Cursor.lockState != CursorLockMode.Locked && mouse != null && mouse.leftButton.wasPressedThisFrame)
            SetCursorLocked(true);

        if (playing && ((kb != null && kb.tabKey.wasPressedThisFrame) || (mouse != null && mouse.middleButton.wasPressedThisFrame)))
            ToggleLock();

        if (CurrentLock && (!CurrentLock.isActiveAndEnabled ||
            Vector3.Distance(target.position, CurrentLock.transform.position) > lockOnRange))
            CurrentLock = null;

        Vector3 pivot = target.position + pivotOffset;

        if (CurrentLock)
        {
            Vector3 to = CurrentLock.AimPoint - pivot;
            float wantYaw = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg;
            yaw = Mathf.LerpAngle(yaw, wantYaw, lockOnTurnSpeed * Time.deltaTime);
            pitch = Mathf.Lerp(pitch, 12f, lockOnTurnSpeed * Time.deltaTime);
        }
        else if (playing && mouse != null && Cursor.lockState == CursorLockMode.Locked)
        {
            Vector2 d = mouse.delta.ReadValue() * mouseSensitivity;
            yaw += d.x;
            pitch = Mathf.Clamp(pitch - d.y, minPitch, maxPitch);
        }

        Quaternion rot = Quaternion.Euler(pitch, yaw, 0f);
        Vector3 desired = pivot + rot * new Vector3(shoulderOffset, 0f, -distance);

        Vector3 dir = desired - pivot;
        float len = dir.magnitude;
        if (Physics.SphereCast(pivot, collisionRadius, dir / len, out RaycastHit hit, len, collisionMask, QueryTriggerInteraction.Ignore))
            desired = pivot + dir / len * Mathf.Max(0.3f, hit.distance - 0.05f);

        transform.SetPositionAndRotation(desired, rot);
    }

    void ToggleLock()
    {
        if (CurrentLock) { CurrentLock = null; return; }

        float best = lockOnRange;
        foreach (var t in LockOnTarget.All)
        {
            float d = Vector3.Distance(target.position, t.transform.position);
            if (d < best) { best = d; CurrentLock = t; }
        }
    }
}
