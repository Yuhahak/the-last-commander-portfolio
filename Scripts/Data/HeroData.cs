using UnityEngine;

namespace TheLastCommander
{
    [CreateAssetMenu(fileName = "Hero_", menuName = "The Last Commander/Hero Data")]
    public class HeroData : ScriptableObject
    {
        public string heroId;
        public string heroName;
        public HeroRole role;
        public Sprite portrait;
        public Sprite spr_Back;
        public GameObject battlePrefab;

        [Header("Puzzle")]
        [Tooltip("퍼즐 아이콘. 비어 있으면 portrait를 사용한다.")]
        public Sprite puzzleSprite;

        [Header("VFX")]
        public ArcherHeroVfx archerVfx;
        public MageHeroVfx mageVfx;
        public KnightHeroVfx knightVfx;
        public LaserHeroVfx laserVfx;
        public BattleClericHeroVfx battleClericVfx;
        public LightningMageHeroVfx lightningMageVfx;
        public IceMageHeroVfx iceMageVfx;
        public NinjaHeroVfx ninjaVfx;
        public BardHeroVfx bardVfx;

        public int baseHP;
        public int baseAttack;

        public BasicAttackData basicAttack;

        [Tooltip("도발 등 특수 상태일 때 basicAttack 대신 사용. 비어 있으면 basicAttack만 사용.")]
        public BasicAttackData basicAttackWhileTaunt;

        public SkillData activeSkill;

        public CardData[] rareCards;
        public CardData[] epicCards;

        [Header("Progression")]
        public bool unlockedByDefault = true;
        public int unlockGoldCost;

        public string[] tags;

        public Sprite ResolvePuzzleSprite() =>
            puzzleSprite != null ? puzzleSprite : portrait;
    }
}
