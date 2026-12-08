using TheLastCommander;

public class BardCombatModifiers
{
    public const float DefaultOrchestraDuration = 10f;
    public const int DefaultOrchestraSelfAttackPercent = 12;
    public const int DefaultOrchestraSelfAttackSpeedPercent = 30;
    /// <summary>속주: 오케스트라 시작 시 아군 스킬 쿨타임 즉시 환급 %.</summary>
    public const int DefaultPrestoOpeningCooldownRefundPercent = 40;

    /// <summary>평타 N회마다 자가 버프. 공증 → 공속 → 공증 … 교대.</summary>
    public const int DefaultBasicSelfBuffRequiredShots = 10;
    public const int BasicSelfBuffRequiredShotsFloor = 5;
    public const float DefaultBasicSelfBuffDuration = 5f;
    public const float MaxBasicSelfBuffDuration = 8f;
    public const int DefaultBasicSelfBuffAttackPercent = 20;
    public const int DefaultBasicSelfBuffSpeedPercent = 20;

    /// <summary>즉흥 연주: 스택당 필요 평타 수 -1.</summary>
    public const int DefaultImprovisationShotsReduction = 1;
    /// <summary>템포 유지: 스택당 자가 버프 지속시간 증가(초).</summary>
    public const float DefaultTempoHoldDurationBonusSeconds = 1f;
    // 평타 10회마다 버프가 뜨므로, 공유는 체감되게 높게 잡는다.
    public const int AccompanimentBaseShareChancePercent = 35;
    public const int AccompanimentShareChancePercentPerStack = 15;
    public const int AccompanimentMaxShareChancePercent = 80;
    /// <summary>크레센도: 종료 피날레 기본 공격력 %.</summary>
    public const int DefaultCrescendoBaseDamagePercent = 120;
    /// <summary>크레센도: 팀 평타 발사 1회당 추가 공격력 %.</summary>
    public const int DefaultCrescendoDamagePercentPerBasic = 2;
    /// <summary>크레센도: 평타 가산 공격력 % 상한.</summary>
    public const int DefaultCrescendoBonusDamagePercentCap = 120;

    /// <summary>다운비트: 오케스트라 중 주기 음표 충격파.</summary>
    public const float DefaultDownbeatIntervalSeconds = 0.5f;
    public const int DefaultDownbeatDamagePercent = 70;
    public const float DefaultDownbeatRadius = 1.35f;
    public const float DefaultDownbeatVfxScale = 0.7f;

    public const float DefaultConductOrchestraExtensionPerBasicHit = 0.1f;
    public const float DefaultConductMaxOrchestraExtension = 5f;

    public int basicBuffRequiredShotsReduction;
    public float basicBuffDurationBonusSeconds;
    public int basicShotCountSinceBuff;
    /// <summary>false면 다음 버프가 공증, true면 공속.</summary>
    public bool nextBasicBuffIsAttackSpeed;

    /// <summary>하모니: 자가 버프를 아군에게 공유할 확률(%). 0이면 미보유.</summary>
    public int accompanimentShareChancePercent;

    /// <summary>속주: 오케스트라 시작 시 아군 전원 스킬 쿨타임 즉시 환급.</summary>
    public bool grandEnsemble;
    public int prestoOpeningCooldownRefundPercent = DefaultPrestoOpeningCooldownRefundPercent;

    public bool conduct;
    public float conductOrchestraExtensionPerBasicHit = DefaultConductOrchestraExtensionPerBasicHit;
    public float conductMaxOrchestraExtension = DefaultConductMaxOrchestraExtension;
    public float orchestraTempoExtension;

    public bool virtuoso;
    public int virtuosoEpicBonusPercent = 10;

    public bool requiem;
    public bool requiemTriggered;

    public bool crescendo;
    public int crescendoBaseDamagePercent = DefaultCrescendoBaseDamagePercent;
    public int crescendoDamagePercentPerBasic = DefaultCrescendoDamagePercentPerBasic;
    public int crescendoBonusDamagePercentCap = DefaultCrescendoBonusDamagePercentCap;
    public int orchestraBasicAttackCount;

    public bool downbeat;
    public int downbeatDamagePercent = DefaultDownbeatDamagePercent;
    public float downbeatNextTime;

    public bool orchestraActive;

    public int orchestraSelfBuffAttackPercent = DefaultOrchestraSelfAttackPercent;
    public int orchestraSelfBuffAttackSpeedPercent = DefaultOrchestraSelfAttackSpeedPercent;
    public bool orchestraSelfBuffActive;
    public int activeOrchestraSelfAttackPercent;
    public int activeOrchestraSelfAttackSpeedPercent;
    public int activeOrchestraSelfSkillCooldownPercent;
}
