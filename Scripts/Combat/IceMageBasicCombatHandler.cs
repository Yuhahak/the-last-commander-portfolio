using System.Collections.Generic;
using TheLastCommander;
using UnityEngine;

public static class IceMageBasicCombatHandler
{
    static readonly List<MonsterStat> LivingScratch = new List<MonsterStat>(64);

    public static bool IsIceMage(HeroStat owner) =>
        HeroIds.Matches(owner != null ? owner.heroData : null, HeroIds.IceMage);

    public static float ResolveBasicSlowSeconds(HeroStat owner)
    {
        if (!IsIceMage(owner))
            return 0f;

        return IceMageCombatModifiers.DefaultBasicSlowSeconds;
    }

    public static float ResolveBasicSlowMultiplier(HeroStat owner)
    {
        if (!IsIceMage(owner))
            return 1f;

        int slowPercent = IceMageCombatModifiers.DefaultBasicSlowPercent + owner.modifiers.iceMage.basicSlowPercentBonus;
        slowPercent = Mathf.Clamp(slowPercent, 0, IceMageCombatModifiers.MaxSlowPercent);
        return 1f - slowPercent / 100f;
    }

    public static float ResolveSkillFreezeSeconds(HeroStat owner)
    {
        if (!IsIceMage(owner))
            return 0f;

        return IceMageCombatModifiers.DefaultSkillFreezeSeconds + owner.modifiers.iceMage.basicSlowBonusSeconds;
    }

    public static float ResolveIceShardSplashRadius(int stacks)
    {
        if (stacks <= 0)
            return 0f;

        return IceMageCombatModifiers.IceShardSplashRadius
            + IceMageCombatModifiers.IceShardSplashRadiusPerStack * (stacks - 1);
    }

    public static void ApplyIceMageFreeze(HeroStat owner, MonsterStat target, float freezeSeconds)
    {
        if (!IsIceMage(owner) || target == null || freezeSeconds <= 0f)
            return;

        if (target.ApplyHitStop(freezeSeconds, CrowdControlSchool.Frost))
            CombatPresentation.Instance?.PlayIceMageMonsterFreeze(owner, target);
    }

    public static void TryApplyBasicSlow(HeroStat owner, MonsterStat target, Vector3 hitPosition)
    {
        if (!IsIceMage(owner) || target == null)
            return;

        // 처치로 풀 반환된 뒤면 슬로우는 의미가 없고, 좌표도 오염될 수 있다.
        if (BattleUnitRegistry.Instance != null && BattleUnitRegistry.Instance.IsLivingMonster(target))
        {
            float slowSeconds = ResolveBasicSlowSeconds(owner);
            if (slowSeconds > 0f)
                target.ApplySlow(slowSeconds, ResolveBasicSlowMultiplier(owner));
        }

        TryApplyIceShardSplash(owner, target, hitPosition);
        TryProcMiniIceField(owner, hitPosition);
    }

    static void TryProcMiniIceField(HeroStat owner, Vector3 hitPosition)
    {
        if (!IsIceMage(owner) || owner == null)
            return;

        int procPercent = owner.modifiers.iceMage.miniIceFieldProcPercent;
        if (procPercent <= 0 || Random.Range(0, 100) >= procPercent)
            return;

        SkillData skill = owner.heroData?.activeSkill;
        if (skill == null)
            return;

        owner.StartCoroutine(IceMageSkillCombatHandler.IceFieldRoutine(
            owner,
            hitPosition,
            skill,
            IceMageCombatModifiers.MiniIceFieldRadiusScale,
            IceMageCombatModifiers.MiniIceFieldDurationScale,
            IceMageCombatModifiers.MiniIceFieldDamageScale,
            applySkillFieldEpics: false));
    }

    static void TryApplyIceShardSplash(HeroStat owner, MonsterStat primaryTarget, Vector3 hitPosition)
    {
        if (!IsIceMage(owner) || primaryTarget == null || BattleUnitRegistry.Instance == null)
            return;

        if (owner.modifiers.iceMage.iceShardStacks <= 0)
            return;

        int stacks = owner.modifiers.iceMage.iceShardStacks;
        float radius = ResolveIceShardSplashRadius(stacks);

        int splashDamage = Mathf.Max(
            1,
            Mathf.RoundToInt(
                owner.GetEffectiveBasicAttackDamage() * IceMageCombatModifiers.IceShardSplashMultiplier));

        var context = new DamageContext { owner = owner };
        // 주타겟이 이미 풀로 갔어도 명중 좌표 기준으로 주변만 검사한다.
        Vector3 center = hitPosition;
        CombatRadiusDebug.ShowCircle(center, radius);

        BattleUnitRegistry.Instance.CopyLivingMonstersTo(LivingScratch);
        for (int i = 0; i < LivingScratch.Count; i++)
        {
            MonsterStat monster = LivingScratch[i];
            if (monster == null || monster == primaryTarget)
                continue;

            if (!monster.IsWithinAttackReach(center, radius))
                continue;

            monster.TakeDamage(splashDamage, context);
        }

        CombatPresentation.Instance?.PlayIceMageIceShardSplash(owner, center, radius);
    }
}
