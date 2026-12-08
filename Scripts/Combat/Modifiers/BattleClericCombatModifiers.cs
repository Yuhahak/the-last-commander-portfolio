[System.Serializable]
public class BattleClericCombatModifiers
{
    /// <summary>스킬 힐: 대상 최대 HP 대비 비율. 일반/성벽 공통.</summary>
    public const int DefaultSkillHealPercent = 5;
    /// <summary>대축복: 스킬 힐 배율.</summary>
    public const int GreaterBlessingHealMultiplier = 2;
    public const int MercyPrayerChancePercent = 10;
    public const int DefaultMercyPrayerHealMaxHpPercent = 5;
    public const int MercyPrayerHealMaxHpPercentPerStack = 5;
    public const int DefaultBlessingAmplifyPercent = 5;
    public const int BlessingAmplifyPerStack = 5;
    public const int RevelationChancePercent = 10;
    public const int DefaultRevelationHealMaxHpPercent = 5;
    public const int RevelationHealMaxHpPercentPerStack = 5;
    public const int MiracleReviveHpPercent = 30;

    public int skillHealPercent;
    public int healAmplifyPercent;
    public int mercyPrayerHealMaxHpPercent;
    public int revelationHealMaxHpPercent;

    public bool greaterBlessing;
    /// <summary>성화: 스킬로 입힌 피해만큼 회복량 추가.</summary>
    public bool skillDamageAbsorb;

    public bool sanctuaryField;
    public float sanctuaryFieldDuration;
    public float sanctuaryFieldTickInterval;
    public float sanctuaryFieldRadius;
    public int sanctuaryFieldTickDamagePercent;

    public bool miracle;
    public bool miracleUsed;
}
