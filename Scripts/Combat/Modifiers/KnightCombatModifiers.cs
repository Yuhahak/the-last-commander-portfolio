[System.Serializable]
public class KnightCombatModifiers
{
    public const int TauntCleaveIntervalBase = 8;
    public const int TauntCleaveIntervalMin = 5;

    public const int SteadfastWillChanceFirst = 10;
    public const int SteadfastWillChancePerStack = 5;
    public const int SteadfastWillDefaultHpGainPercent = 8;
    /// <summary>전투 중 강인한 의지로 누적 가능한 최대 HP 증가율(기본 최대 HP 대비).</summary>
    public const float SteadfastWillMaxAccumulatedPercent = 50f;

    public int steadfastWillChancePercent;
    public int steadfastWillHpGainPercent;
    public float hitStopBonus;
    public int tauntCleaveIntervalStacks;
    public int tauntCleaveAttackCounter;

    public int thornReflectPercent;

    /// <summary>검무: 도발 시작 시 전방 관통 검기 난사.</summary>
    public bool steadfastRoar;
    public int steadfastRoarShotCount;
    public int steadfastRoarDamagePercent;
    public float steadfastRoarFanAngle;
    public float steadfastRoarShotDelay;

    public const int SteadfastRoarDefaultShotCount = 20;
    public const int SteadfastRoarDefaultDamagePercent = 40;
    /// <summary>전방 기준 전체 부채꼴 폭(±45° → 90°).</summary>
    public const float SteadfastRoarDefaultFanAngle = 90f;
    public const float SteadfastRoarDefaultShotDelay = 0.06f;

    /// <summary>전투 태세(무장): 도발 중 평타 사거리 증가(%). 카드 value와 무관.</summary>
    public const int ArmedBasicRangePercent = 50;

    public bool armed;
    public int armedBasicRangePercent;
    public int armedBasicDamagePercent;
    public int armedBasicAttackSpeedPercent;

    public bool shockwaveRoar;
    public int shockwaveRoarDamagePercent;
    public float shockwaveRoarHitStopSeconds;
    public int shockwaveRoarWaveCount;
    public float shockwaveRoarWaveInterval;
}
