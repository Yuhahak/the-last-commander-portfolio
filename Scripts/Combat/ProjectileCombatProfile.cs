using System.Collections.Generic;
using TheLastCommander;
using UnityEngine;

public struct ProjectileCombatProfile
{
    public const int InfinitePierce = -1;

    public int pierceCount;
    public int forkOnHit;
    public bool splitEightWayOnHit;

    public int hitExplosionStacks;
    public int manaAbsorbStacks;
    public int emberTransferCount;

    public bool HasInfinitePierce => pierceCount == InfinitePierce;

    public static ProjectileCombatProfile None => default;

    public static ProjectileCombatProfile FromBasicAttack(BasicAttackData attack, HeroStat owner)
    {
        HeroCombatModifiers modifiers = owner?.modifiers;

        if (modifiers == null && (attack == null || !attack.infinitePierce))
            return None;

        int pierceCount = modifiers?.basic.pierceCount ?? 0;
        if (attack != null && attack.infinitePierce)
            pierceCount = InfinitePierce;

        int emberTransferCount = modifiers?.basic.emberTransferCount ?? 0;
        if (LightningMageBasicCombatHandler.IsLightningMage(owner))
            emberTransferCount = LightningMageBasicCombatHandler.ResolveChainCount(owner);

        return new ProjectileCombatProfile
        {
            pierceCount = pierceCount,
            forkOnHit = modifiers?.basic.extraFork ?? 0,
            splitEightWayOnHit = false,
            hitExplosionStacks = modifiers?.basic.hitExplosionStacks ?? 0,
            manaAbsorbStacks = modifiers?.basic.manaAbsorbStacks ?? 0,
            emberTransferCount = emberTransferCount
        };
    }

    public static ProjectileCombatProfile FromSkill(HeroCombatModifiers modifiers, SkillData skill = null)
    {
        if (modifiers == null && (skill == null || !skill.infinitePierce))
            return None;

        int pierceCount = modifiers?.skill.pierceCount ?? 0;
        if (modifiers != null && modifiers.skill.infinitePierce)
            pierceCount = InfinitePierce;
        else if (skill != null && skill.infinitePierce)
            pierceCount = InfinitePierce;

        return new ProjectileCombatProfile
        {
            pierceCount = pierceCount,
            forkOnHit = modifiers?.skill.extraFork ?? 0,
            splitEightWayOnHit = modifiers != null && modifiers.archer.eightWaySplit
        };
    }

    public ProjectileCombatProfile WithoutOnHitSpawn()
    {
        return new ProjectileCombatProfile
        {
            pierceCount = pierceCount,
            forkOnHit = 0,
            splitEightWayOnHit = false,
            hitExplosionStacks = hitExplosionStacks,
            manaAbsorbStacks = manaAbsorbStacks,
            emberTransferCount = 0
        };
    }
}
