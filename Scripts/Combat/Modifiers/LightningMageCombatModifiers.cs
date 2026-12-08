[System.Serializable]
public class LightningMageCombatModifiers
{
    public const int DefaultChainCount = 3;
    public const float ChainHopSpeedMultiplier = 1.45f;

    /// <summary>전하 충전: 평타 N회 → 다음 낙뢰 피해 보너스.</summary>
    public const int StaticChargeBaseRequiredShots = 10;
    public const int StaticChargeRequiredShotsFloor = 7;
    // 장당 +10%. 1/2/3스택 = 낙뢰 +10%/+20%/+30%
    public const int StaticChargeBaseDamagePercent = 10;
    public const int StaticChargeDamagePercentPerCardStack = 10;

    /// <summary>전격 가속: 스킬 사용 후 공속 %.</summary>
    public const int SkillHasteAttackSpeedPercent = 50;
    public const float SkillHasteBaseDurationSeconds = 3f;
    public const float SkillHasteDurationPerExtraStackSeconds = 1f;

    /// <summary>피뢰침: 스턴 적 평타 타격 시 미니 낙뢰 피해 % (스킬 낙뢰 대비).</summary>
    public const int LightningRodBaseDamagePercent = 20;
    public const int LightningRodDamagePercentPerStack = 10;
    public const int LightningRodMaxDamagePercent = 40;
    public const float LightningRodVfxScale = 0.75f;

    public const int DefaultSkyStrikeCount = 3;
    /// <summary>레거시. 기본 낙뢰 경직은 제거됨(0). 천벌만 DefaultJudgmentStunSeconds 사용.</summary>
    public const float DefaultSkillStunSeconds = 0f;
    // 0.15초면 데미지 숫자 지속(~0.6초)과 겹쳐 동시에 최대 4개만 보여 "4회"로 오인되기 쉽다.
    public const float SkyStrikeInterval = 0.25f;

    /// <summary>정전기: 주기마다 소형 낙뢰(기본 스킬 대비).</summary>
    public const float StaticElectricityIntervalSeconds = 1.5f;
    public const int StaticElectricityDamagePercent = 60;
    public const float StaticElectricityVfxScale = 0.85f;
    public const float StaticElectricityAoeRadiusScale = 0.7f;

    public const float DefaultJudgmentStunSeconds = 0.4f;
    public const int DefaultJudgmentDamagePercent = 65;
    /// <summary>천벌 시작 전 대기. 0이면 즉시 다단 낙뢰.</summary>
    public const float JudgmentImpactDelay = 0f;
    public const int JudgmentStrikeCount = 3;
    public const float JudgmentStrikeInterval = 0.14f;
    public const float JudgmentShakeDuration = 0.38f;

    /// <summary>오버로드 버스트: 낙뢰마다 추가 폭발 (화염 잔불과 별도).</summary>
    public const int OverloadBurstCount = 3;
    public const int OverloadBurstDamagePercent = 35;
    public const float OverloadBurstRadius = 0.75f;
    public const float OverloadBurstInterval = 0.48f;

    public bool judgment;
    public int judgmentDamagePercent;
    public float judgmentStunSeconds;

    public int lightningRodDamagePercent;

    public float skillHasteDurationSeconds;
    public float skillHasteUntilTime;

    /// <summary>전하 충전 카드 중첩.</summary>
    public int staticChargeCardStacks;
    public int staticChargeShotCounter;
    public bool staticChargeReady;
    /// <summary>이번 낙뢰 시전에 적용 중인 피해 보너스 %.</summary>
    public int activeSkillChargeDamagePercent;

    /// <summary>스킬 쿨 가산(초). 천벌 등.</summary>
    public float skillCooldownBonusSeconds;

    public bool staticElectricity;
    public int staticElectricityDamagePercent;
    public float staticElectricityNextTime;

    public bool overloadBurst;
    public int overloadBurstCount;
    public int overloadBurstDamagePercent;
    public float overloadBurstRadius;
}
