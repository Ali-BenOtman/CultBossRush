using System.Collections.Generic;
using UnityEngine;

/// Calls Animator parameters only if they exist, so scripts work before the
/// teammate's animations are hooked up (no console spam for missing params).
public static class AnimUtil
{
    static readonly Dictionary<Animator, HashSet<int>> cache = new Dictionary<Animator, HashSet<int>>();

    static bool Has(Animator a, int hash)
    {
        if (a == null || a.runtimeAnimatorController == null) return false;
        if (!cache.TryGetValue(a, out var set))
        {
            set = new HashSet<int>();
            foreach (var p in a.parameters) set.Add(p.nameHash);
            cache[a] = set;
        }
        return set.Contains(hash);
    }

    public static void Trigger(Animator a, string name)
    {
        int h = Animator.StringToHash(name);
        if (Has(a, h)) a.SetTrigger(h);
    }

    public static void Float(Animator a, string name, float value)
    {
        int h = Animator.StringToHash(name);
        if (Has(a, h)) a.SetFloat(h, value);
    }

    public static void Bool(Animator a, string name, bool value)
    {
        int h = Animator.StringToHash(name);
        if (Has(a, h)) a.SetBool(h, value);
    }
}
