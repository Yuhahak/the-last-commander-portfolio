namespace TheLastCommander
{
    /// <summary>HeroData.heroId 문자열 상수. SO에 저장된 값과 맞춰 둔다.</summary>
    public static class HeroIds
    {
        public const string Knight = "Knight";
        public const string Archer = "Archer";
        public const string Mage = "Mage";
        public const string IceMage = "IceMage";
        public const string LightningMage = "LightningMage";
        public const string Laser = "Laser";
        public const string BattleCleric = "BattleCleric";
        public const string Ninja = "Ninja";
        public const string Bard = "Bard";

        public static bool Matches(HeroData data, string heroId) =>
            data != null && data.heroId == heroId;
    }
}
