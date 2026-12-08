using System.Collections.Generic;

public struct DamageContext
{
    public HeroStat owner;
    public bool isSkillExplosion;
    public bool isSkillProjectile;
    public bool isDotDamage;
    public int chainExplosionRemaining;
    public HashSet<MonsterStat> ignoredMonsters;
    public float hitStopBonus;
    public bool isNinjaEchoProjectile;
    public bool isNinjaReaperProjectile;

    public static DamageContext None => default;
}
