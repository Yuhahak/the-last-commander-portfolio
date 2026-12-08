using System.Collections;
using System.Collections.Generic;
using TheLastCommander;
using UnityEngine;

public static class MageSkillCombatHandler
{
    static readonly List<HeroStat> HeroScratch = new List<HeroStat>(8);

    const int EmberBurstCount = 5;
    const float EmberBurstInterval = 0.28f;
    const float DefaultEmberBurstRadius = 0.75f;
    const float EmberBurstDamageRatio = 0.55f;
    const float ChainSearchRadius = 8f;
    const float DefaultHitRadius = 0.25f;

    const int DefaultMeteorCount = 30;
    const int DefaultMeteorDamagePercent = 18;
    const float MeteorFallHeight = 5f;
    const float MeteorFallDuration = 0.4f;
    const float MeteorLaunchIntervalMin = 0.07f;
    const float MeteorLaunchIntervalMax = 0.12f;
    const float DefaultMeteorMapHalfWidth = 2.5f;
    const float MeteorMapEdgePadding = 0.35f;
    const float MeteorCellJitter = 0.12f;
    /// <summary>착탄 Y 하한: 영웅 라인보다 이만큼 위. 영웅 아래 착탄 방지.</summary>
    const float MeteorMinAboveHero = 1.1f;

    public static DamageContext CreateSkillExplosionContext(HeroStat owner, float aoeRadius)
    {
        if (owner == null || aoeRadius <= 0f)
            return DamageContext.None;

        return new DamageContext
        {
            owner = owner,
            isSkillExplosion = true
        };
    }

    public static void TriggerEpicEffectsOnSkillHit(
        HeroStat owner,
        Vector3 hitPosition,
        int hitDamage,
        bool fromChainExplosion = false)
    {
        if (owner == null)
            return;

        // 잔불·메테오 모두 본체 명중만. 연쇄 전이탄에서는 생략.
        if (owner.modifiers.mage.emberDeathExplosion && !fromChainExplosion)
            owner.StartCoroutine(EmberBurstExplosionRoutine(owner, hitPosition));

        if (owner.modifiers.mage.meteorStorm && !fromChainExplosion)
            owner.StartCoroutine(MeteorStormRoutine(owner, hitPosition));
    }

    public static void TryChainExplosionOnKill(in DamageContext context, Vector3 deathPosition)
    {
        HeroStat owner = context.owner;
        if (owner == null || !context.isSkillProjectile || !owner.modifiers.mage.chainExplosion)
            return;

        if (context.chainExplosionRemaining <= 0 || BattleUnitRegistry.Instance == null)
            return;

        SkillData skill = owner.heroData?.activeSkill;
        if (skill == null || skill.projectilePrefab == null)
            return;

        HashSet<MonsterStat> exclude = context.ignoredMonsters != null
            ? new HashSet<MonsterStat>(context.ignoredMonsters)
            : new HashSet<MonsterStat>();

        MonsterStat target = BattleUnitRegistry.Instance.FindNearestMonsterInRadius(
            deathPosition,
            ChainSearchRadius,
            Vector2.zero,
            exclude);

        if (target == null)
            return;

        Vector3 direction = target.transform.position - deathPosition;
        if (direction.sqrMagnitude < 0.0001f)
            direction = Vector3.up;

        SkillPresentationProfile presentation = SkillPresentationProfile.FromSkillModifiers(owner.modifiers);
        ProjectileCombatProfile combatProfile = ProjectileCombatProfile.FromSkill(owner.modifiers);
        float speedMultiplier = presentation.projectileSpeedMultiplier > 0f
            ? presentation.projectileSpeedMultiplier
            : 1f;

        ProjectileSpawner.Spawn(new ProjectileSpawnRequest
        {
            prefab = SkillLauncher.ResolveSkillProjectilePrefab(owner, skill),
            spawnPosition = deathPosition,
            direction = direction.normalized,
            damage = SkillCombatResolver.GetDamage(owner, skill),
            speed = SkillCombatResolver.GetProjectileSpeed(
                owner,
                skill.projectileSpeed,
                speedMultiplier),
            maxTravelDistance = BattleModeRules.ApplyHeroRangeBonus(skill.range),
            hitRadius = DefaultHitRadius,
            aoeRadius = SkillCombatResolver.GetAoeRadius(owner, skill),
            scale = skill.projectileScale,
            color = skill.projectileColor,
            combatProfile = combatProfile,
            isSkillProjectile = true,
            presentation = presentation,
            owner = owner,
            homingTarget = target,
            ignoredMonsters = exclude,
            chainExplosionRemaining = context.chainExplosionRemaining - 1,
            isChainExplosionProjectile = true
        });
    }

    public static System.Collections.IEnumerator EmberBurstExplosionRoutine(HeroStat owner, Vector3 position)
    {
        if (owner == null || !owner.modifiers.mage.emberDeathExplosion)
            yield break;

        SkillData skill = owner.heroData?.activeSkill;
        if (skill == null)
            yield break;

        int burstDamage = Mathf.Max(
            1,
            Mathf.RoundToInt(SkillCombatResolver.GetDamage(owner, skill) * EmberBurstDamageRatio));

        float radius = owner.modifiers.mage.emberDeathExplosionRadius > 0f
            ? owner.modifiers.mage.emberDeathExplosionRadius
            : DefaultEmberBurstRadius;
        radius = SkillCombatResolver.ApplyAoeRadiusBonus(owner, radius);

        for (int i = 0; i < EmberBurstCount; i++)
        {
            if (i > 0)
            {
                yield return BattleTimeController.WaitForSeconds(EmberBurstInterval);
                while (BattleManager.Instance != null && BattleManager.Instance.IsCombatPaused)
                    yield return null;
            }

            if (owner == null || owner.heroState == HeroState.Die)
                yield break;

            if (BattleUnitRegistry.Instance != null)
            {
                BattleUnitRegistry.Instance.DamageMonstersInRadius(
                    position,
                    radius,
                    burstDamage,
                    DamageContext.None);
            }

            CombatPresentation.Instance?.PlayMageEmberBurstExplosion(owner, position, radius);
        }
    }

    public static IEnumerator MeteorStormRoutine(HeroStat owner, Vector3 anchorPosition)
    {
        if (owner == null || !owner.modifiers.mage.meteorStorm)
            yield break;

        SkillData skill = owner.heroData?.activeSkill;
        if (skill == null)
            yield break;

        MageCombatModifiers mage = owner.modifiers.mage;
        int meteorCount = mage.meteorStormCount > 0 ? mage.meteorStormCount : DefaultMeteorCount;
        int damagePercent = mage.meteorStormDamagePercent > 0
            ? mage.meteorStormDamagePercent
            : DefaultMeteorDamagePercent;
        // 기본/메가 파이어볼과 동일한 스킬 AoE 반경을 쓴다.
        float radius = SkillCombatResolver.GetAoeRadius(owner, skill);

        int meteorDamage = Mathf.Max(
            1,
            Mathf.RoundToInt(SkillCombatResolver.GetDamage(owner, skill) * damagePercent / 100f));

        Vector3[] impacts = BuildEvenMeteorImpactPositions(owner, meteorCount);
        ShuffleMeteorImpacts(impacts);

        for (int i = 0; i < impacts.Length; i++)
        {
            if (i > 0)
            {
                yield return BattleTimeController.WaitForSeconds(
                    Random.Range(MeteorLaunchIntervalMin, MeteorLaunchIntervalMax));
                while (BattleManager.Instance != null && BattleManager.Instance.IsCombatPaused)
                    yield return null;
            }

            if (owner == null || owner.heroState == HeroState.Die)
                yield break;

            owner.StartCoroutine(SingleMeteorRoutine(owner, impacts[i], meteorDamage, radius));
        }
    }

    static IEnumerator SingleMeteorRoutine(
        HeroStat owner,
        Vector3 impactPosition,
        int damage,
        float radius)
    {
        Vector3 start = impactPosition + Vector3.up * MeteorFallHeight;
        GameObject fallVfx = CombatPresentation.Instance?.PlayMageMeteorFall(owner, start);

        float elapsed = 0f;
        try
        {
            while (elapsed < MeteorFallDuration)
            {
                if (owner == null || owner.heroState == HeroState.Die)
                    yield break;

                while (BattleManager.Instance != null && BattleManager.Instance.IsCombatPaused)
                    yield return null;

                elapsed += BattleTimeController.DeltaTime;
                float t = Mathf.Clamp01(elapsed / MeteorFallDuration);
                if (fallVfx != null)
                    fallVfx.transform.position = Vector3.Lerp(start, impactPosition, t);

                yield return null;
            }

            if (fallVfx != null)
                fallVfx.transform.position = impactPosition;

            if (owner == null || owner.heroState == HeroState.Die)
                yield break;

            CombatPresentation.Instance?.PlayMageMeteorImpact(owner, impactPosition, radius);

            if (BattleUnitRegistry.Instance != null && damage > 0)
            {
                BattleUnitRegistry.Instance.DamageMonstersInRadius(
                    impactPosition,
                    radius,
                    damage,
                    CreateSkillExplosionContext(owner, radius));
            }
        }
        finally
        {
            if (fallVfx != null)
                ProjectileVfxSpawner.Release(fallVfx);
        }
    }

    /// <summary>
    /// 맵 가로·세로를 칸으로 나눠 운석이 한쪽에 몰리지 않게 배치한다.
    /// </summary>
    static Vector3[] BuildEvenMeteorImpactPositions(HeroStat owner, int requestedCount)
    {
        int count = Mathf.Max(1, requestedCount);
        Vector3[] positions = new Vector3[count];
        ResolveMeteorMapBounds(owner, out float xMin, out float xMax, out float yMin, out float yMax);

        int columns = Mathf.CeilToInt(Mathf.Sqrt(count));
        int rows = Mathf.CeilToInt(count / (float)columns);

        for (int i = 0; i < count; i++)
        {
            int col = i % columns;
            int row = i / columns;
            float xT = (col + Random.Range(0.2f, 0.8f)) / columns;
            float yT = (row + Random.Range(0.2f, 0.8f)) / rows;
            float x = Mathf.Lerp(xMin, xMax, xT);
            float y = Mathf.Lerp(yMin, yMax, yT);
            x += Random.Range(-MeteorCellJitter, MeteorCellJitter);
            y += Random.Range(-MeteorCellJitter, MeteorCellJitter);
            positions[i] = new Vector3(
                Mathf.Clamp(x, xMin, xMax),
                Mathf.Clamp(y, yMin, yMax),
                0f);
        }

        return positions;
    }

    static void ResolveMeteorMapBounds(
        HeroStat owner,
        out float xMin,
        out float xMax,
        out float yMin,
        out float yMax)
    {
        if (owner != null && owner.IsSkillPreviewMode)
        {
            Vector3 center = BattleField.ResolveMapCenter(owner);
            xMin = center.x - DefaultMeteorMapHalfWidth;
            xMax = center.x + DefaultMeteorMapHalfWidth;
            // 프리뷰도 영웅(중앙) 아래로는 떨어지지 않게
            yMin = center.y + 0.4f;
            yMax = center.y + 2.2f;
            return;
        }

        if (MonsterSpawner.Instance != null)
        {
            MonsterSpawner.Instance.GetSpawnXRange(out xMin, out xMax);
            // 스폰 X는 스폰포인트 기준 오프셋이므로 월드 X로 변환
            float spawnX = MonsterSpawner.Instance.SpawnWorldPosition.x;
            xMin += spawnX;
            xMax += spawnX;
        }
        else
        {
            xMin = -DefaultMeteorMapHalfWidth;
            xMax = DefaultMeteorMapHalfWidth;
        }

        float topY = MonsterSpawner.Instance != null
            ? MonsterSpawner.Instance.SpawnWorldPosition.y
            : (BattleModeRules.IsWallDefense
                ? BattleCameraDirector.WallMonsterSpawnY
                : BattleCameraDirector.ExplorationMonsterSpawnY);

        float heroLineY = ResolveMeteorHeroLineY(owner);
        yMin = heroLineY + MeteorMinAboveHero;
        yMax = topY - MeteorMapEdgePadding;
        if (yMax < yMin)
        {
            yMax = yMin + 0.8f;
        }

        if (xMax - xMin < 1f)
        {
            float midX = (xMin + xMax) * 0.5f;
            xMin = midX - DefaultMeteorMapHalfWidth;
            xMax = midX + DefaultMeteorMapHalfWidth;
        }
    }

    static float ResolveMeteorHeroLineY(HeroStat owner)
    {
        float lineY = BattleField.Instance != null
            ? BattleField.Instance.AttackLineY
            : BattleCameraDirector.WallFrontY;

        float maxHeroY = float.NegativeInfinity;
        if (owner != null && owner.heroState != HeroState.Die)
            maxHeroY = owner.transform.position.y;

        if (BattleUnitRegistry.Instance != null)
        {
            BattleUnitRegistry.Instance.CopyAliveHeroesTo(HeroScratch);
            for (int i = 0; i < HeroScratch.Count; i++)
            {
                HeroStat hero = HeroScratch[i];
                if (hero == null || hero.heroState == HeroState.Die)
                    continue;
                if (hero.transform.position.y > maxHeroY)
                    maxHeroY = hero.transform.position.y;
            }
        }

        if (!float.IsNegativeInfinity(maxHeroY))
            lineY = Mathf.Max(lineY, maxHeroY);

        return lineY;
    }

    static void ShuffleMeteorImpacts(Vector3[] positions)
    {
        if (positions == null || positions.Length <= 1)
            return;

        for (int i = positions.Length - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            (positions[i], positions[j]) = (positions[j], positions[i]);
        }
    }
}
