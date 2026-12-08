[System.Serializable]
public class HeroCombatModifiers
{
    public CommonCombatModifiers common = new CommonCombatModifiers();
    public BasicAttackCombatModifiers basic = new BasicAttackCombatModifiers();
    public SkillCombatModifiers skill = new SkillCombatModifiers();
    public LaserCombatModifiers laser = new LaserCombatModifiers();
    public KnightCombatModifiers knight = new KnightCombatModifiers();
    public ArcherCombatModifiers archer = new ArcherCombatModifiers();
    public MageCombatModifiers mage = new MageCombatModifiers();
    public BattleClericCombatModifiers cleric = new BattleClericCombatModifiers();
    public LightningMageCombatModifiers lightningMage = new LightningMageCombatModifiers();
    public IceMageCombatModifiers iceMage = new IceMageCombatModifiers();
    public NinjaCombatModifiers ninja = new NinjaCombatModifiers();
    public BardCombatModifiers bard = new BardCombatModifiers();
}
