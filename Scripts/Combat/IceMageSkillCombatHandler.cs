using System.Collections;
using System.Collections.Generic;
using TheLastCommander;
using UnityEngine;

public static class IceMageSkillCombatHandler
{
    static readonly List<MonsterStat> LivingScratch = new List<MonsterStat>(64);

    public static bool IsIceMage(HeroStat owner) => IceMageBasicCombatHandler.IsIceMage(owner);

    public static bool CanExecuteIceField(HeroStat owner)
    {
        if (!IsIceMage(owner) || BattleUnitRegistry.Instance == null)
            return false;

        return CombatTargeting.ResolveTarget(owner, true) != null;
    }

    public static bool TryLaunchIceField(HeroStat owner, SkillData skill, MonoBehaviour coroutineRunner)
    {
        if (!IsIceMage(owner) || skill == null || coroutineRunner == null)
            return false;

        MonsterStat target = CombatTargeting.ResolveTarget(owner, true);
        if (target == null)
            return false;

        owner.heroState = HeroState.Attack;
        Vector3 hitPosition = target.transform.position;

        CombatPresentation.Instance?.PlayIceMageIceFieldCast(owner);
        TryTriggerIceAge(owner, skill, coroutineRunner);
        coroutineRunner.StartCoroutine(IceFieldRoutine(owner, hitPosition, skill));
        CombatPresentation.Instance?.PlayDefaultSkillHitShake(owner);
        return true;
    }

    static float ResolveSkillAoeRadius(HeroStat owner, SkillData skill, bool applySkillFieldEpics)
    {
        float radius = SkillCombatResolver.GetAoeRadius(owner, skill);
        if (!applySkillFieldEpics)
            return radius;

        IceMageCombatModifiers ice = owner.modifiers.iceMage;
        if (ice.frostField && ice.frostFieldRadius > 0f)
            radius += ice.frostFieldRadius;

        return radius;
    }

    static void ResolveIceFieldParams(
        HeroStat owner,
        SkillData skill,
        bool applySkillFieldEpics,
        out float duration,
        out float interval,
        out float radius,
        out int slowPercent,
        out int tickDamagePercent)
    {
        IceMageCombatModifiers ice = owner.modifiers.iceMage;

        duration = skill.duration > 0f
            ? skill.duration
            : IceMageCombatModifiers.DefaultIceFieldDuration;

        // 미니 장판은 순수 기본 장판(빙하지대 틱/범위/슬로우 미적용)
        if (applySkillFieldEpics
            && ice.frostField
            && ice.frostFieldTickInterval > 0f)
        {
            interval = ice.frostFieldTickInterval;
        }
        else
        {
            interval = IceMageCombatModifiers.DefaultIceFieldTickInterval;
        }

        radius = ResolveSkillAoeRadius(owner, skill, applySkillFieldEpics);

        if (applySkillFieldEpics
            && ice.frostField
            && ice.frostFieldSlowPercent > 0)
        {
            slowPercent = ice.frostFieldSlowPercent;
        }
        else
        {
            slowPercent = IceMageCombatModifiers.DefaultIceFieldSlowPercent;
        }

        slowPercent = Mathf.Clamp(slowPercent, 0, IceMageCombatModifiers.MaxSlowPercent);

        tickDamagePercent = skill.aoeDamageMultiplier > 0f
            ? Mathf.RoundToInt(skill.aoeDamageMultiplier * 100f)
            : IceMageCombatModifiers.DefaultIceFieldTickDamagePercent;
    }

    static int ResolveIceFieldTickDamage(HeroStat owner, SkillData skill, int tickDamagePercent)
    {
        if (owner == null || skill == null)
            return 1;

        int percent = tickDamagePercent > 0
            ? tickDamagePercent
            : IceMageCombatModifiers.DefaultIceFieldTickDamagePercent;

        return Mathf.Max(
            1,
            Mathf.RoundToInt(owner.GetEffectiveAttackDamage() * skill.damageMultiplier * percent / 100f));
    }

    static int ResolveFreezeExplosionDamage(HeroStat owner, SkillData skill)
    {
        if (owner == null || skill == null)
            return 1;

        IceMageCombatModifiers ice = owner.modifiers.iceMage;
        int percent = ice.freezeExplosionDamagePercent > 0
            ? ice.freezeExplosionDamagePercent
            : IceMageCombatModifiers.DefaultFreezeExplosionDamagePercent;

        return Mathf.Max(
            1,
            Mathf.RoundToInt(owner.GetEffectiveAttackDamage() * skill.damageMultiplier * percent / 100f));
    }

    static int ResolveIceAgeDamage(HeroStat owner, SkillData skill)
    {
        if (owner == null || skill == null)
            return 1;

        IceMageCombatModifiers ice = owner.modifiers.iceMage;
        int percent = ice.iceAgeDamagePercent > 0
            ? ice.iceAgeDamagePercent
            : IceMageCombatModifiers.DefaultIceAgeDamagePercent;

        return Mathf.Max(
            1,
            Mathf.RoundToInt(owner.GetEffectiveAttackDamage() * skill.damageMultiplier * percent / 100f));
    }

    static int ResolveIceAgeTickDamage(HeroStat owner, SkillData skill)
    {
        int totalDamage = ResolveIceAgeDamage(owner, skill);
        return Mathf.Max(
            1,
            Mathf.RoundToInt(totalDamage / (float)IceMageCombatModifiers.IceAgeTickCount));
    }

    static float ResolveAbsoluteZeroFreezeSeconds(HeroStat owner)
    {
        if (owner == null)
            return IceMageCombatModifiers.AbsoluteZeroFreezeSeconds;

        float freezeSeconds = owner.modifiers.iceMage.absoluteZeroFreezeSeconds;
        return freezeSeconds > 0f
            ? freezeSeconds
            : IceMageCombatModifiers.AbsoluteZeroFreezeSeconds;
    }

    static void TryTriggerIceAge(HeroStat owner, SkillData skill, MonoBehaviour coroutineRunner)
    {
        if (owner == null || skill == null || !owner.modifiers.iceMage.iceAge || coroutineRunner == null)
            return;

        if (BattleUnitRegistry.Instance == null)
            return;

        coroutineRunner.StartCoroutine(IceAgeRoutine(owner, skill));
    }

    static void ApplyIceAgeTick(HeroStat owner, int tickDamage, in DamageContext context)
    {
        if (BattleUnitRegistry.Instance == null || tickDamage <= 0)
            return;

        float slowSeconds = IceMageBasicCombatHandler.ResolveBasicSlowSeconds(owner);
        float slowMultiplier = IceMageBasicCombatHandler.ResolveBasicSlowMultiplier(owner);

        BattleUnitRegistry.Instance.CopyLivingMonstersTo(LivingScratch);
        for (int i = 0; i < LivingScratch.Count; i++)
        {
            MonsterStat monster = LivingScratch[i];
            if (monster == null)
                continue;

            monster.TakeDamage(tickDamage, context);

            if (slowSeconds > 0f)
                monster.ApplySlow(slowSeconds, slowMultiplier);
        }
    }

    static IEnumerator IceAgeRoutine(HeroStat owner, SkillData skill)
    {
        float duration = IceMageCombatModifiers.IceAgeDuration;
        GameObject iceAgeVfx = CombatPresentation.Instance?.PlayIceMageIceAge(owner, duration);

        int tickDamage = ResolveIceAgeTickDamage(owner, skill);
        var context = new DamageContext
        {
            owner = owner,
            isSkillExplosion = true
        };

        try
        {
            for (int tick = 0; tick < IceMageCombatModifiers.IceAgeTickCount; tick++)
            {
                if (owner == null || owner.heroState == HeroState.Die)
                    yield break;

                ApplyIceAgeTick(owner, tickDamage, context);

                if (tick >= IceMageCombatModifiers.IceAgeTickCount - 1)
                    yield break;

                yield return BattleTimeController.WaitForSeconds(
                    IceMageCombatModifiers.IceAgeTickInterval);
                while (BattleManager.Instance != null && BattleManager.Instance.IsCombatPaused)
                    yield return null;
            }
        }
        finally
        {
            if (iceAgeVfx != null)
            {
                if (CombatPresentation.Instance != null)
                    CombatPresentation.Instance.ReleaseIceMageIceAge(iceAgeVfx);
                else
                    ProjectileVfxSpawner.Release(iceAgeVfx);
            }
        }
    }

    public static IEnumerator IceFieldRoutine(
        HeroStat owner,
        Vector3 position,
        SkillData skill,
        float radiusScale = 1f,
        float durationScale = 1f,
        float damageScale = 1f,
        bool applySkillFieldEpics = true)
    {
        if (!IsIceMage(owner) || skill == null)
            yield break;

        // applySkillFieldEpics=false(미니): 순수 기본 장판만.
        // 빙하지대·프로스트 버스트·절대영도·아이스에이지는 스킬 장판 전용.
        ResolveIceFieldParams(
            owner,
            skill,
            applySkillFieldEpics,
            out float duration,
            out float interval,
            out float radius,
            out int slowPercent,
            out int tickDamagePercent);
        duration *= Mathf.Max(0.1f, durationScale);
        radius *= Mathf.Max(0.1f, radiusScale);
        float slowMultiplier = 1f - slowPercent / 100f;
        int tickDamage = Mathf.Max(
            1,
            Mathf.RoundToInt(ResolveIceFieldTickDamage(owner, skill, tickDamagePercent) * Mathf.Max(0.1f, damageScale)));

        bool freezeExplosion = applySkillFieldEpics && owner.modifiers.iceMage.freezeExplosion;
        bool absoluteZero = applySkillFieldEpics && owner.modifiers.iceMage.absoluteZero;
        int explosionDamage = freezeExplosion ? ResolveFreezeExplosionDamage(owner, skill) : 0;
        float absoluteZeroFreezeSeconds = absoluteZero ? ResolveAbsoluteZeroFreezeSeconds(owner) : 0f;

        float elapsed = 0f;
        float visualMinScale = radiusScale < 1f
            ? IceMageCombatModifiers.MiniIceFieldVisualMinScale
            : 0.6f;
        GameObject fieldVfx = CombatPresentation.Instance?.PlayIceMageFrostField(
            owner,
            position,
            radius,
            visualMinScale);

        var context = new DamageContext
        {
            owner = owner,
            isSkillExplosion = true
        };

        var absoluteZeroFrozenTargets = absoluteZero ? new HashSet<MonsterStat>() : null;

        try
        {
            while (elapsed < duration)
            {
                if (owner == null || owner.heroState == HeroState.Die)
                    yield break;

                if (BattleUnitRegistry.Instance != null)
                {
                    bool playFreezeExplosion = freezeExplosion && explosionDamage > 0;
                    CombatRadiusDebug.ShowCircle(position, radius);
                    if (playFreezeExplosion)
                        CombatPresentation.Instance?.PlayIceMageFreezeExplosion(owner, position, radius);

                    BattleUnitRegistry.Instance.CopyLivingMonstersTo(LivingScratch);
                    for (int i = 0; i < LivingScratch.Count; i++)
                    {
                        MonsterStat monster = LivingScratch[i];
                        if (monster == null)
                            continue;

                        if (!monster.IsWithinAttackReach(position, radius))
                            continue;

                        monster.ApplySlow(interval + 0.1f, slowMultiplier);

                        if (absoluteZeroFrozenTargets != null
                            && absoluteZeroFreezeSeconds > 0f
                            && absoluteZeroFrozenTargets.Add(monster))
                        {
                            IceMageBasicCombatHandler.ApplyIceMageFreeze(
                                owner,
                                monster,
                                absoluteZeroFreezeSeconds);
                        }

                        monster.TakeDamage(tickDamage, context);

                        if (!playFreezeExplosion)
                            continue;

                        monster.TakeDamage(explosionDamage, context);
                    }
                }

                yield return BattleTimeController.WaitForSeconds(interval);
                while (BattleManager.Instance != null && BattleManager.Instance.IsCombatPaused)
                    yield return null;

                elapsed += interval;
            }
        }
        finally
        {
            if (fieldVfx != null)
                ProjectileVfxSpawner.Release(fieldVfx);
        }
    }
}
