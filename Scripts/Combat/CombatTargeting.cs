using UnityEngine;

public static class CombatTargeting
{
    public static MonsterStat ResolveTarget(HeroStat hero, bool forSkill)
    {
        if (hero == null || BattleUnitRegistry.Instance == null)
            return null;

        return BattleUnitRegistry.Instance.GetTargetForHero(hero);
    }

    public static Vector3 ResolveDirection(HeroStat hero, MonsterStat preferredTarget, bool forSkill)
    {
        MonsterStat aimTarget = preferredTarget;
        if (aimTarget == null || aimTarget.monsterState == MonsterState.Die)
            aimTarget = ResolveTarget(hero, forSkill);

        if (aimTarget == null)
            return Vector3.up;

        Vector3 toTarget = aimTarget.transform.position - hero.transform.position;
        return toTarget.sqrMagnitude < 0.0001f ? Vector3.up : toTarget.normalized;
    }
}
