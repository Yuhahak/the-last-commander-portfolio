[System.Serializable]
public class IceMageCombatModifiers
{
    public const float DefaultBasicSlowSeconds = 0.5f;
    public const int DefaultBasicSlowPercent = 20;
    public const int MaxSlowPercent = 50;
    public const float DefaultSkillFreezeSeconds = 1.2f;
    public const int DeepColdSlowPercentPerStack = 5;
    /// <summary>마법사 명중 폭발과 동일: 기본 반경 + 중첩당 반경.</summary>
    public const float IceShardSplashRadius = 0.5f;
    public const float IceShardSplashRadiusPerStack = 0.25f;
    public const float IceShardSplashMultiplier = 0.25f;

    public const float DefaultIceFieldDuration = 5f;
    public const float DefaultIceFieldTickInterval = 0.5f;
    public const int DefaultIceFieldSlowPercent = 30;
    public const int DefaultIceFieldTickDamagePercent = 15;

    // 프로스트 필드 에픽: 틱 가속 없음(CC 특화). 범위+슬로우만.
    public const float FrostFieldEpicRadiusBonus = 0.4f; // 기본 장판 0.8 → 1.2
    public const int FrostFieldEpicSlowPercent = 50;

    public const int DefaultFreezeExplosionDamagePercent = 30;
    public const float AbsoluteZeroFreezeSeconds = 3f;
    public const int DefaultIceAgeDamagePercent = 200;
    public const float IceAgeDuration = 7f;
    public const float IceAgeTickInterval = 0.5f;
    public const int IceAgeTickCount = 15;
    public const float IceAgeSkillCooldownBonusSeconds = 8f;
    /// <summary>지속 종료 후 VFX가 바로 끊기지 않도록 페이드아웃 시간.</summary>
    public const float IceAgeVfxFadeOutSeconds = 1.25f;

    public const float MiniIceFieldRadiusScale = 0.3f;
    public const float MiniIceFieldDurationScale = 0.5f;
    public const float MiniIceFieldDamageScale = 0.5f;
    public const float MiniIceFieldVisualMinScale = 0.2f;
    public const int MiniIceFieldBaseProcPercent = 10;
    public const int MiniIceFieldProcPercentPerStack = 10;

    public float basicSlowBonusSeconds;
    public int basicSlowPercentBonus;
    public int iceShardStacks;

    public bool frostVolleyDistinctTargets;

    public int miniIceFieldProcPercent;

    public bool frostField;
    public float frostFieldTickInterval;
    public float frostFieldRadius;
    public int frostFieldSlowPercent;

    public bool freezeExplosion;
    public int freezeExplosionDamagePercent;

    public bool absoluteZero;
    public float absoluteZeroFreezeSeconds;

    public bool iceAge;
    public int iceAgeDamagePercent;
    public float skillCooldownBonusSeconds;
}
