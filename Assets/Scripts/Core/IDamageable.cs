using UnityEngine;

/// Info about a single hit. Arrows set isFire when they were dipped in a campfire.
public struct DamageInfo
{
    public int amount;
    public bool isFire;
    public Vector3 point;
    public GameObject source;

    public DamageInfo(int amount, bool isFire = false, Vector3 point = default, GameObject source = null)
    {
        this.amount = amount;
        this.isFire = isFire;
        this.point = point;
        this.source = source;
    }
}

/// Anything that can be hit: the player, bosses, breakable props.
public interface IDamageable
{
    void TakeDamage(DamageInfo info);
}
