[System.Serializable]
public class SkillCombatModifiers
{
    public int extraProjectile;
    public float damagePercent;
    public int extraFork;
    public int pierceCount;
    public int tauntDurationBonus;

    public float fixedCooldown;
    public float damageMultiplier = 1f;
    public bool infinitePierce;
}
