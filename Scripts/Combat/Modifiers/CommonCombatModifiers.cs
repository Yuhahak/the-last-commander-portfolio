[System.Serializable]
public class CommonCombatModifiers
{
    /// <summary>카드 등으로 누적되는 공격력% 상한. 일시 버프는 별도 경로면 이 한도를 넘을 수 있다.</summary>
    public const float MaxAttackDamagePercent = 100f;

    public float attackSpeedPercent;
    public float attackDamagePercent;
    public float skillCooldownPercent;
    /// <summary>에픽 등으로 스킬 쿨에 초 단위 가산. % 감소와 별개.</summary>
    public float skillCooldownBonusSeconds;
    public float damageTakenPercent;
    public float aoeRadiusPercent;
    public float projectileSpeedPercent;

    // Lv20 궁극기 에픽 쿨 가산(초)
    public const float ArcherStarfallCooldownBonusSeconds = 6f;
    public const float MageMeteorStormCooldownBonusSeconds = 8f;
    public const float LightningJudgmentCooldownBonusSeconds = 8f;
    public const float NinjaReaperCooldownBonusSeconds = 10f;
    public const float KnightShockwaveRoarCooldownBonusSeconds = 5f;
    public const float LaserLockOnCooldownBonusSeconds = 7f;
    public const float BardCrescendoCooldownBonusSeconds = 3f;
}
