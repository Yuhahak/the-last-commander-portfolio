[System.Serializable]
public class NinjaCombatModifiers
{
    public const int DefaultExecuteThresholdPercent = 30;
    public const int DefaultExecuteDamageBonusPercent = 50;
    public const int DefaultSkillKillCooldownRecoverPercent = 50;

    public const int DefaultFinisherProcPercent = 10;
    public const int DefaultFinisherProcStepPercent = 10;
    public const int FinisherDamagePercent = 50;
    public const int MaxFinisherStacks = 4;

    public const int DefaultBleedProcPercent = 30;
    public const int DefaultBleedDamagePercent = 10;
    public const int DefaultBleedDamageStepPercent = 5;
    public const float DefaultBleedDurationSeconds = 3f;
    public const float DefaultBleedTickIntervalSeconds = 1f;
    public const int MaxBleedStacks = 4;

    public const int DefaultWeakSlayerHpThresholdPercent = 50;
    public const int DefaultWeakSlayerBonusPercent = 10;
    public const int DefaultWeakSlayerStepPercent = 5;
    public const int MaxWeakSlayerStacks = 3;

    public const int DefaultSkillTripleVolleyCount = 3;
    public const float DefaultSkillTripleVolleyDelay = 0.12f;

    public const float DefaultReaperDurationSeconds = 5f;

    public const int DefaultEchoTargetCount = 3;
    public const float DefaultEchoRadius = 7f;

    public const float DefaultShadowStrikeDotDurationSeconds = 5f;
    public const float DefaultShadowStrikeDotIntervalSeconds = 0.2f;
    public const int DefaultShadowStrikeDotTotalDamagePercent = 300;

    public int executeThresholdBonusPercent;
    public int executeDamageBonusPercent;

    public int finisherStacks;
    public int bleedStacks;
    public int weakSlayerStacks;

    public bool shadowStrikeKillCooldownPending;

    public bool skillTripleVolley;
    public bool reaper;
    public float reaperUntilTime;
    public bool reaperPausedForLevelUp;
    public float reaperPausedRemainingSeconds;
    public bool echoOnSkillKill;
    public bool shadowStrikeDot;
}
