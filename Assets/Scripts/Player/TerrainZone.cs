using UnityEngine;

/// Put this on a trigger collider (snow patch, shallow water, ice...).
/// While the player stands in it, their movement changes.
[RequireComponent(typeof(Collider))]
public class TerrainZone : MonoBehaviour
{
    [Tooltip("0.6 = deep snow / water, 1 = normal, 1.3 = fast.")]
    public float speedMultiplier = 0.6f;
    [Tooltip("Below 1 makes the ground slippery (ice, slime).")]
    public float accelerationMultiplier = 1f;

    void Reset() => GetComponent<Collider>().isTrigger = true;

    void OnTriggerEnter(Collider other)
    {
        var pm = other.GetComponent<PlayerMovement>();
        if (!pm) return;
        pm.terrainSpeedMultiplier = speedMultiplier;
        pm.terrainAccelerationMultiplier = accelerationMultiplier;
    }

    void OnTriggerExit(Collider other)
    {
        var pm = other.GetComponent<PlayerMovement>();
        if (!pm) return;
        pm.terrainSpeedMultiplier = 1f;
        pm.terrainAccelerationMultiplier = 1f;
    }
}
