using System;
using UnityEngine;

/// Shared boss logic: health, 2 phases, death, food drop.
/// Each boss (Wendigo, Chronos, Cthulhu) inherits from this and writes its own attacks.
public abstract class BossBase : MonoBehaviour, IDamageable
{
    [Header("Boss")]
    public string bossId = "Wendigo";
    public string displayName = "The Wendigo";
    public int maxHealth = 20;
    [Range(0f, 1f)] public float phase2At = 0.5f;
    [Tooltip("Hearts given back to the player when phase 2 starts.")]
    public int healPlayerOnPhase2 = 1;

    [Header("Refs")]
    public Animator animator;
    [Tooltip("The food item that drops on death (burger, soda, fries).")]
    public GameObject foodDropPrefab;
    public Transform dropPoint;
    public AudioSource voice;
    public AudioClip hurtClip, deathClip, phase2Clip;

    public int Health { get; protected set; }
    public int Phase { get; protected set; } = 1;
    public bool IsDead { get; protected set; }

    public event Action<int, int> OnHealthChanged; // (current, max)
    public event Action<int> OnPhaseChanged;
    public event Action OnDefeated;

    protected Transform player;
    protected PlayerHealth playerHealth;

    protected virtual void Awake()
    {
        Health = maxHealth;
    }

    protected virtual void Start()
    {
        var p = GameObject.FindWithTag("Player");
        if (p)
        {
            player = p.transform;
            playerHealth = p.GetComponent<PlayerHealth>();
        }
        else Debug.LogWarning($"{name}: no object tagged 'Player' found.");
        OnHealthChanged?.Invoke(Health, maxHealth);
    }

    public void TakeDamage(DamageInfo info)
    {
        if (IsDead) return;

        if (!CanBeDamagedBy(info))
        {
            OnBlockedHit(info);
            return;
        }

        Health = Mathf.Max(0, Health - info.amount);
        OnHealthChanged?.Invoke(Health, maxHealth);
        PlayClip(hurtClip);
        OnHurt(info);

        if (Health <= 0) Die();
        else if (Phase == 1 && Health <= maxHealth * phase2At) EnterPhase2();
    }

    /// Return false for hits that shouldn't hurt (e.g. a normal arrow on the Wendigo).
    protected virtual bool CanBeDamagedBy(DamageInfo info) => true;
    protected virtual void OnBlockedHit(DamageInfo info) { }
    protected virtual void OnHurt(DamageInfo info) { }
    protected abstract void OnPhase2Start();
    protected virtual void OnDeath() { }

    void EnterPhase2()
    {
        Phase = 2;
        if (playerHealth) playerHealth.Heal(healPlayerOnPhase2);
        PlayClip(phase2Clip);
        OnPhaseChanged?.Invoke(2);
        OnPhase2Start();
    }

    void Die()
    {
        IsDead = true;
        StopAllCoroutines();
        AnimUtil.Trigger(animator, "Die");
        PlayClip(deathClip);

        var lockOn = GetComponent<LockOnTarget>();
        if (lockOn) lockOn.enabled = false;

        if (foodDropPrefab)
        {
            Vector3 pos = dropPoint ? dropPoint.position : transform.position + Vector3.up;
            var drop = Instantiate(foodDropPrefab, pos, Quaternion.identity);
            var pickup = drop.GetComponent<FoodPickup>();
            if (pickup && string.IsNullOrEmpty(pickup.bossId)) pickup.bossId = bossId;
        }
        else
        {
            // No food prefab yet: count the win straight away.
            GameManager.Instance.MarkDefeated(bossId);
        }

        OnDefeated?.Invoke();
        OnDeath();
    }

    // ---- Helpers for subclasses ----

    protected void PlayClip(AudioClip clip)
    {
        if (voice && clip) voice.PlayOneShot(clip);
    }

    protected float FlatDistanceToPlayer()
    {
        if (!player) return float.MaxValue;
        Vector3 d = player.position - transform.position;
        d.y = 0f;
        return d.magnitude;
    }

    protected Vector3 FlatDirectionToPlayer()
    {
        if (!player) return transform.forward;
        Vector3 d = player.position - transform.position;
        d.y = 0f;
        return d.sqrMagnitude > 0.0001f ? d.normalized : transform.forward;
    }

    protected void TurnTowards(Vector3 dir, float degreesPerSecond)
    {
        dir.y = 0f;
        if (dir.sqrMagnitude < 0.0001f) return;
        transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(dir), degreesPerSecond * Time.deltaTime);
    }

    /// Damages the player if they're within radius of center. Returns true on a hit.
    protected bool HitPlayerInSphere(Vector3 center, float radius, int damage = 1)
    {
        if (!player || !playerHealth) return false;
        Vector3 playerCenter = player.position + Vector3.up;
        if ((playerCenter - center).sqrMagnitude > radius * radius) return false;
        if (playerHealth.IsInvulnerable) return false;
        playerHealth.TakeDamage(new DamageInfo(damage, false, center, gameObject));
        return true;
    }
}
