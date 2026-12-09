using System.Collections.Generic;
using UnityEngine;

/// Put on anything the camera can lock on to (every boss).
public class LockOnTarget : MonoBehaviour
{
    public static readonly List<LockOnTarget> All = new List<LockOnTarget>();

    [Tooltip("Where the camera and arrows aim, relative to this object (e.g. chest height).")]
    public Vector3 aimOffset = new Vector3(0f, 1.5f, 0f);

    public Vector3 AimPoint => transform.TransformPoint(aimOffset);

    void OnEnable() => All.Add(this);
    void OnDisable() => All.Remove(this);

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(AimPoint, 0.25f);
    }
}
