using System.Collections;
using TheLastCommander;
using UnityEngine;

public static class KnightSkillCombatHandler
{
    const int DefaultWaveCount = 3;
    const float DefaultWaveInterval = 1f;
    const int DefaultDamagePercent = 80;

    const float BarrageSpawnOffset = 0.35f;
    const float BarrageHitRadius = 0.25f;
    const float BarrageSfxVolumeScale = 0.45f;
    const float BarrageSfxPitchMin = 0.92f;
    const float BarrageSfxPitchMax = 1.12f;

    public static IEnumerator ShockwaveRoarRoutine(HeroStat owner)
    {
        if (owner == null || !owner.modifiers.knight.shockwaveRoar)
            yield break;

        HeroCombatModifiers mods = owner.modifiers;
        int waveCount = mods.knight.shockwaveRoarWaveCount > 0
            ? mods.knight.shockwaveRoarWaveCount
            : DefaultWaveCount;
        float interval = mods.knight.shockwaveRoarWaveInterval > 0f
            ? mods.knight.shockwaveRoarWaveInterval
            : DefaultWaveInterval;
        int damagePercent = mods.knight.shockwaveRoarDamagePercent > 0
            ? mods.knight.shockwaveRoarDamagePercent
            : DefaultDamagePercent;
        float stunSeconds = Mathf.Max(0f, mods.knight.shockwaveRoarHitStopSeconds);

        int damage = Mathf.Max(
            1,
            Mathf.RoundToInt(owner.GetEffectiveAttackDamage() * damagePercent / 100f));
        float hitStop = stunSeconds > 0f
            ? stunSeconds + mods.knight.hitStopBonus
            : 0f;

        for (int wave = 0; wave < waveCount; wave++)
        {
            if (wave > 0)
            {
                yield return BattleTimeController.WaitForSeconds(interval);
                while (BattleManager.Instance != null && BattleManager.Instance.IsCombatPaused)
                    yield return null;
            }

            if (owner == null || owner.heroState == HeroState.Die)
                yield break;

            if (BattleUnitRegistry.Instance != null)
            {
                var context = new DamageContext
                {
                    owner = owner,
                    hitStopBonus = hitStop
                };
                BattleUnitRegistry.Instance.DamageAllMonsters(damage, context);
            }

            CombatPresentation.Instance?.PlayKnightShockwaveRoar(owner);
        }

    }

    /// <summary>
    /// 검무: 도발 시작 시 전방 고정 방향 부채꼴로 관통 검기를 난사한다.
    /// 타겟팅·적 존재 여부와 무관하게 발사한다.
    /// </summary>
    public static IEnumerator SteadfastRoarBarrageRoutine(HeroStat owner)
    {
        if (owner == null || !owner.modifiers.knight.steadfastRoar)
            yield break;

        // 도발 중 GetActiveBasicAttack()은 클리브(속도 0)로 바뀌므로, 항상 기본 검기 SO를 쓴다.
        BasicAttackData attack = owner.heroData != null ? owner.heroData.basicAttack : null;
        if (attack == null || attack.projectilePrefab == null)
            yield break;

        KnightCombatModifiers knight = owner.modifiers.knight;
        int shotCount = knight.steadfastRoarShotCount > 0
            ? knight.steadfastRoarShotCount
            : KnightCombatModifiers.SteadfastRoarDefaultShotCount;
        int damagePercent = knight.steadfastRoarDamagePercent > 0
            ? knight.steadfastRoarDamagePercent
            : KnightCombatModifiers.SteadfastRoarDefaultDamagePercent;
        float fanAngle = knight.steadfastRoarFanAngle > 0f
            ? knight.steadfastRoarFanAngle
            : KnightCombatModifiers.SteadfastRoarDefaultFanAngle;
        float shotDelay = knight.steadfastRoarShotDelay > 0f
            ? knight.steadfastRoarShotDelay
            : KnightCombatModifiers.SteadfastRoarDefaultShotDelay;

        int damage = Mathf.Max(
            1,
            Mathf.RoundToInt(owner.GetEffectiveAttackDamage() * damagePercent / 100f));
        Vector3 forward = Vector3.up;
        float range = attack.range > 0f ? attack.range : 7.5f;
        float travelDistance = BattleModeRules.ApplyHeroRangeBonus(range);
        float speed = SkillCombatResolver.GetProjectileSpeed(owner, attack.projectileSpeed);
        if (speed <= 0.01f)
            speed = 15f;

        var combatProfile = new ProjectileCombatProfile
        {
            pierceCount = ProjectileCombatProfile.InfinitePierce
        };

        // 시작 레벨업 등 일시정지 중에 시전되면, 풀린 뒤에 난사해 안 보이는 문제를 막는다.
        while (BattleManager.Instance != null && BattleManager.Instance.IsCombatPaused)
            yield return null;

        CombatPresentation.Instance?.PlayKnightMeleeCast(owner);

        float halfFan = fanAngle * 0.5f;
        // 구간을 나눠 한 칸씩 뽑은 뒤 순서를 섞어, 같은 방향으로 몰리지 않게 난사.
        float[] shotAngles = BuildShuffledFanAngles(shotCount, halfFan);

        for (int i = 0; i < shotCount; i++)
        {
            if (i > 0)
            {
                float delay = shotDelay * Random.Range(0.45f, 1.55f);
                yield return YieldCache.Realtime(delay);
                while (BattleManager.Instance != null && BattleManager.Instance.IsCombatPaused)
                    yield return null;
            }

            if (owner == null || owner.heroState == HeroState.Die)
                yield break;

            Vector3 direction = RotateVector(forward, shotAngles[i]);
            if (direction.sqrMagnitude < 0.0001f)
                continue;

            PlayBarrageShotSfx(attack);
            SpawnBarrageProjectile(
                owner,
                attack,
                direction,
                damage,
                speed,
                travelDistance,
                combatProfile);
        }

    }

    static void PlayBarrageShotSfx(BasicAttackData attack)
    {
        if (attack?.fireSfx == null)
            return;

        float volume = attack.fireSfxVolume * BarrageSfxVolumeScale;
        float pitch = Random.Range(BarrageSfxPitchMin, BarrageSfxPitchMax);
        CombatAudio.Play(attack.fireSfx, volume, pitch);
    }

    static void SpawnBarrageProjectile(
        HeroStat owner,
        BasicAttackData attack,
        Vector3 direction,
        int damage,
        float speed,
        float travelDistance,
        ProjectileCombatProfile combatProfile)
    {
        Vector3 spawnPos = owner.transform.position + direction.normalized * BarrageSpawnOffset;
        ProjectileSpawner.Spawn(new ProjectileSpawnRequest
        {
            prefab = attack.projectilePrefab,
            spawnPosition = spawnPos,
            direction = direction,
            damage = damage,
            speed = speed,
            maxTravelDistance = travelDistance,
            hitRadius = BarrageHitRadius,
            aoeRadius = 0f,
            scale = attack.projectileScale,
            color = attack.projectileColor,
            combatProfile = combatProfile,
            isSkillProjectile = true,
            owner = owner
        });
    }

    /// <summary>
    /// 부채꼴을 N등분한 뒤 각 구간에서 각도를 뽑고, 발사 순서만 셔플한다.
    /// → 공간은 고르게, 연출은 불규칙.
    /// </summary>
    static float[] BuildShuffledFanAngles(int shotCount, float halfFanDegrees)
    {
        var angles = new float[Mathf.Max(1, shotCount)];
        if (shotCount <= 1 || halfFanDegrees <= 0f)
        {
            angles[0] = 0f;
            return angles;
        }

        float span = halfFanDegrees * 2f;
        float slot = span / shotCount;
        for (int i = 0; i < shotCount; i++)
        {
            float slotMin = -halfFanDegrees + slot * i;
            float slotMax = slotMin + slot;
            // 칸 안에서도 살짝 흔들되, 칸 밖으로 거의 안 나가게.
            angles[i] = Random.Range(slotMin + slot * 0.08f, slotMax - slot * 0.08f);
        }

        // Fisher–Yates 셔플: 발사 순서를 무작위로.
        for (int i = shotCount - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            (angles[i], angles[j]) = (angles[j], angles[i]);
        }

        return angles;
    }

    static Vector3 RotateVector(Vector3 vector, float degrees)
    {
        float radians = degrees * Mathf.Deg2Rad;
        float cos = Mathf.Cos(radians);
        float sin = Mathf.Sin(radians);
        return new Vector3(
            vector.x * cos - vector.y * sin,
            vector.x * sin + vector.y * cos,
            0f);
    }
}
