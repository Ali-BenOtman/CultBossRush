using UnityEngine;
using UnityEngine.InputSystem;

/// Test keys, only active in the Editor: K = lose a heart, H = heal one.
public class DebugKeys : MonoBehaviour
{
#if UNITY_EDITOR
    void Update()
    {
        var kb = Keyboard.current;
        var p = GetComponent<PlayerHealth>();
        if (kb == null || !p) return;
        if (kb.kKey.wasPressedThisFrame) p.TakeDamage(new DamageInfo(1));
        if (kb.hKey.wasPressedThisFrame) p.Heal(1);
    }
#endif
}
