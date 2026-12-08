[System.Serializable]
public class ArcherCombatModifiers
{
    public bool eightWaySplit;
    public bool sniping;
    public int rapidFireShotCount;
    public int reloadStacks;
    public int reloadShotCounter;

    public bool focusFire;
    public int focusFireCardStacks;
    /// <summary>연속 평타당 피해 보너스 %. SO value(기본) + 카드 중첩 보너스.</summary>
    public int focusFireDamagePercentPerStack;
    public int focusFireStacks;
    public MonsterStat focusFireTarget;

    public bool starfall;
    public int starfallArrowCount;
    public int starfallDamagePercent;
    public float starfallWidth;
    public float starfallRearOffset;
    public float starfallBelowOffset;
    public float starfallShotDelay;
    public float starfallShotDelayMin;
    public float starfallShotDelayMax;
}
