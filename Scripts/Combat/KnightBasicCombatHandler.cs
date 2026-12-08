using System.Collections.Generic;
using TheLastCommander;
using UnityEngine;

public static class KnightBasicCombatHandler
{
    static readonly List<HeroStat> HeroScratch = new List<HeroStat>(8);

    public static bool IsKnight(HeroStat owner) =>
        HeroIds.Matches(owner != null ? owner.heroData : null, HeroIds.Knight);

    /// <summary>
    /// 도발 중인 기사가 있으면 성벽 피감(%). 다수여도 중첩하지 않는다.
    /// </summary>
    public static int GetActiveTauntWallDamageReductionPercent()
    {
        if (BattleUnitRegistry.Instance == null)
            return 0;

        BattleUnitRegistry.Instance.CopyAliveHeroesTo(HeroScratch);
        for (int i = 0; i < HeroScratch.Count; i++)
        {
            HeroStat hero = HeroScratch[i];
            if (!IsKnight(hero) || !hero.IsSelfTauntActive())
                continue;

            return GameConstants.WallDefenseTauntDamageReductionPercent;
        }

        return 0;
    }

    public static int ResolveTauntCleaveInterval(int stacks)
    {
        if (stacks <= 0)
            return 0;

        return Mathf.Max(
            KnightCombatModifiers.TauntCleaveIntervalMin,
            KnightCombatModifiers.TauntCleaveIntervalBase - (stacks - 1));
    }

    public static void TryProcTauntCleave(HeroStat owner)
    {
        if (!IsKnight(owner))
            return;

        KnightCombatModifiers knight = owner.modifiers.knight;
        if (knight.tauntCleaveIntervalStacks <= 0)
            return;

        BasicAttackData cleave = owner.heroData.basicAttackWhileTaunt;
        if (cleave == null)
            return;

        knight.tauntCleaveAttackCounter++;
        int interval = ResolveTauntCleaveInterval(knight.tauntCleaveIntervalStacks);
        if (knight.tauntCleaveAttackCounter < interval)
            return;

        knight.tauntCleaveAttackCounter = 0;
        LaunchTauntCleave(owner, cleave);
    }

    static void LaunchTauntCleave(HeroStat owner, BasicAttackData cleave)
    {
        int damage = ResolveTauntCleaveDamage(owner, cleave);
        if (damage <= 0)
            return;

        CombatAudio.PlayBasicAttack(cleave);
        MeleeSlashHandler.Launch(
            owner,
            null,
            cleave.range,
            damage,
            1,
            0f,
            cleave.projectilePrefab,
            cleave.projectileScale,
            cleave.projectileColor,
            owner,
            cleave.meleeHalfWidth,
            false);
    }

    static int ResolveTauntCleaveDamage(HeroStat owner, BasicAttackData cleave)
    {
        float multiplier = cleave.damageMultiplier > 0f ? cleave.damageMultiplier : 1f;
        if (owner.IsSelfTauntActive()
            && owner.modifiers.knight.armed
            && owner.modifiers.knight.armedBasicDamagePercent > 0)
        {
            multiplier *= 1f + owner.modifiers.knight.armedBasicDamagePercent / 100f;
        }

        return Mathf.Max(1, Mathf.RoundToInt(owner.GetEffectiveAttackDamage() * multiplier));
    }
}