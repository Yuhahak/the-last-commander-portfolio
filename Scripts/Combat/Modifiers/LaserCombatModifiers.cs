[System.Serializable]
public class LaserCombatModifiers
{
    public float thrustHalfWidthPercent;
    public int lineHitBonusPercentPerEnemy;
    public int lineHitBonusMaxEnemies;
    public int lineHitBonusStacks;
    public bool denseLaser;
    public int denseLaserStacks;
    public int denseLaserRangeReductionPercent;
    public int denseLaserDamageBonusPercent;

    public int heatCardStacks;
    public int energyRecoverPercent;
    public int fanShotStacks;
    public int auxBeamChancePercent;

    public MonsterStat heatTarget;
    public int heatStacksOnTarget;

    public float basicBeamDurationBonus;

    public bool beamWiden;
    public float beamWidenPercent = 200f;

    public bool beamDurationExtend;
    public float beamDurationBonusSeconds = 2f;

    public bool rapidTick;
    public float rapidTickIntervalSeconds = 0.5f;

    /// <summary>락온: 빔 안 최단거리 1마리에게 주기 미사일.</summary>
    public const float DefaultLockOnIntervalSeconds = 0.1f;
    /// <summary>락온 미사일 피해 = 공격력 %.</summary>
    public const int DefaultLockOnDamagePercent = 150;

    public bool lockOnMissiles;
    public float lockOnIntervalSeconds = DefaultLockOnIntervalSeconds;
    public int lockOnDamagePercent = DefaultLockOnDamagePercent;
    public float lockOnScatterMinRadius = 0.45f;
    public float lockOnScatterMaxRadius = 0.95f;
    public float lockOnMissileSpeed = 16f;
    public float lockOnMissileScale = 0.55f;

    public bool HasSkillEpic() =>
        beamWiden || beamDurationExtend || rapidTick || lockOnMissiles;
}
