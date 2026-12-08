using UnityEngine;

public static class BasicAttackDamageRules
{
    public const float BonusProjectileDamageRatio = 0.5f;

    public static int ScaleBonusDamage(int baseDamage)
    {
        return Mathf.Max(1, Mathf.RoundToInt(baseDamage * BonusProjectileDamageRatio));
    }
}
