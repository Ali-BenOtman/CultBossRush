using System;
using System.Collections;
using UnityEngine;

/// Heart-based health. Every hit costs 1 heart (or more if amount > 1).
/// After a hit you get a short invincibility window with a blink.
public class PlayerHealth : MonoBehaviour, IDamageable
{
    [SerializeField] int maxHearts = 3;
    [SerializeField] float invulnerableAfterHit = 1f;
    [Tooltip("Renderers that blink while you're invincible after a hit.")]
    [SerializeField] Renderer[] blinkRenderers;
    [SerializeField] AudioSource hurtAudio;

    public int Hearts { get; private set; }
    public int MaxHearts => maxHearts;
    public bool IsDead { get; private set; }

    /// Set by PlayerMovement during the dodge roll.
    public bool DodgeInvulnerable { get; set; }

    public bool IsInvulnerable => IsDead || DodgeInvulnerable || Time.time < invulnerableUntil;

    public event Action<int, int> OnHeartsChanged; // (current, max)
    public event Action OnHit;
    public event Action OnDied;

    float invulnerableUntil;

    void Awake() => Hearts = maxHearts;

    public void TakeDamage(DamageInfo info)
    {
        if (IsInvulnerable) return;

        Hearts = Mathf.Max(0, Hearts - Mathf.Max(1, info.amount));
        invulnerableUntil = Time.time + invulnerableAfterHit;
        if (hurtAudio) hurtAudio.Play();
        OnHit?.Invoke();
        OnHeartsChanged?.Invoke(Hearts, maxHearts);

        if (Hearts <= 0)
        {
            IsDead = true;
            OnDied?.Invoke();
        }
        else
        {
            StartCoroutine(Blink());
        }
    }

    public void Heal(int amount)
    {
        if (IsDead) return;
        Hearts = Mathf.Min(maxHearts, Hearts + amount);
        OnHeartsChanged?.Invoke(Hearts, maxHearts);
    }

    IEnumerator Blink()
    {
        bool hidden = false;
        while (Time.time < invulnerableUntil)
        {
            hidden = !hidden;
            SetRenderers(!hidden);
            yield return new WaitForSeconds(0.08f);
        }
        SetRenderers(true);
    }

    void SetRenderers(bool on)
    {
        if (blinkRenderers == null) return;
        foreach (var r in blinkRenderers) if (r) r.enabled = on;
    }
}
