using TheLastCommander;
using UnityEngine;

public static class SkillCombatResolver
{
    const float MinSkillCooldown = 0.5f;
    const float MaxCooldownReductionPercent = 90f;
    const float MegaFireballAoeRadiusMultiplier = 1.5f;
    const float DefaultAoeSplashMultiplier = 0.6f;

    public static float GetCooldown(HeroStat hero, SkillData skill)
    {
        if (hero == null || skill == null)
            return 0f;

        HeroCombatModifiers modifiers = hero.modifiers;

        if (modifiers.skill.fixedCooldown > 0f)
            return Mathf.Max(MinSkillCooldown, modifiers.skill.fixedCooldown);

        float reduction = modifiers.common.skillCooldownPercent;

        if (CommanderBattleState.Instance != null)
            reduction += CommanderBattleState.Instance.GetSquadSkillCooldownReductionPercent();

        reduction += hero.GetBardSquadSkillCooldownPercent();

        reduction = Mathf.Clamp(reduction, -50f, MaxCooldownReductionPercent);
        float cooldown = skill.cooldown * (1f - reduction / 100f);

        if (modifiers.common.skillCooldownBonusSeconds > 0f)
            cooldown += modifiers.common.skillCooldownBonusSeconds;

        if (modifiers.iceMage.skillCooldownBonusSeconds > 0f)
            cooldown += modifiers.iceMage.skillCooldownBonusSeconds;

        if (modifiers.lightningMage.skillCooldownBonusSeconds > 0f)
            cooldown += modifiers.lightningMage.skillCooldownBonusSeconds;

        return Mathf.Max(MinSkillCooldown, cooldown);
    }

    public static int GetDamage(HeroStat hero, SkillData skill)
    {
        if (hero == null || skill == null)
            return 0;

        HeroCombatModifiers modifiers = hero.modifiers;
        float multiplier = skill.damageMultiplier * modifiers.skill.damageMultiplier;

        if (modifiers.skill.damagePercent > 0f)
            multiplier *= 1f + modifiers.skill.damagePercent / 100f;

        return Mathf.Max(1, Mathf.RoundToInt(hero.GetEffectiveAttackDamage() * multiplier));
    }

    /// <summary>메가 등 skill.damagePercent를 제외한 기본 스킬 피해.</summary>
    public static int GetBaseDamage(HeroStat hero, SkillData skill)
    {
        if (hero == null || skill == null)
            return 0;

        float multiplier = skill.damageMultiplier * hero.modifiers.skill.damageMultiplier;
        return Mathf.Max(1, Mathf.RoundToInt(hero.GetEffectiveAttackDamage() * multiplier));
    }

    public static float GetAoeRadius(HeroStat hero, SkillData skill)
    {
        if (hero == null || skill == null)
            return 0f;

        float radius = skill.aoeRadius;

        if (hero.modifiers.mage.megaFireball)
            radius *= MegaFireballAoeRadiusMultiplier;

        return ApplyAoeRadiusBonus(hero, radius);
    }

    public static int GetSplashDamage(int directDamage, SkillData skill)
    {
        if (directDamage <= 0)
            return 0;

        float multiplier = skill != null && skill.aoeDamageMultiplier > 0f
            ? skill.aoeDamageMultiplier
            : DefaultAoeSplashMultiplier;

        return Mathf.Max(1, Mathf.RoundToInt(directDamage * multiplier));
    }

    public static float ApplyAoeRadiusBonus(HeroStat hero, float baseRadius)
    {
        if (hero == null || baseRadius <= 0f)
            return baseRadius;

        float bonus = hero.modifiers.common.aoeRadiusPercent;
        if (bonus <= 0f)
            return baseRadius;

        return baseRadius * (1f + bonus / 100f);
    }

    public static float GetProjectileSpeed(
        HeroStat hero,
        float baseSpeed,
        float presentationSpeedMultiplier = 1f)
    {
        if (baseSpeed <= 0f)
            return baseSpeed;

        float multiplier = presentationSpeedMultiplier > 0f ? presentationSpeedMultiplier : 1f;

        if (hero != null && hero.modifiers.common.projectileSpeedPercent > 0f)
            multiplier *= 1f + hero.modifiers.common.projectileSpeedPercent / 100f;

        return baseSpeed * multiplier;
    }
}
