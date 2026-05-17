using System;
using UnityEngine;

[Serializable]
public struct NutcrackerAttackDefinition
{
    [Min(0f)] public float minDamage;
    [Min(0f)] public float maxDamage;
    [Min(0f)] public float cooldown;
    [Min(0f)] public float damageDelay;
    [Min(0f)] public float animationDuration;
    public int animationIndex;

    public float Damage => UnityEngine.Random.Range(minDamage, Mathf.Max(minDamage, maxDamage));
}
