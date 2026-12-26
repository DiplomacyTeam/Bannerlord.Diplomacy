namespace Diplomacy
{
    internal sealed class Settings
    {
        public static Settings Instance { get; set; } = new();
        public bool EnablePlayerFactionRecruitment { get; set; } = true;
        public int FactionRecruitmentInfluenceCost { get; set; } = 25;
        public int FactionRecruitmentPersuasionBonus { get; set; } = 25;
        public int FactionRecruitmentCooldownInDays { get; set; } = 14;
        public int FactionRecruitmentPledgeInDays { get; set; } = 30;
        public bool EnableFactionRecruitmentRelationshipEffect { get; set; } = true;
        public int FactionRecruitmentRelationshipEffect { get; set; } = 25;
        public bool EnableSecretPlots { get; set; } = true;
        public float PlotLetterInterceptionChance { get; set; } = 0.08f;
        public float PlotFalseLeadChance { get; set; } = 0.25f;
        public int MinimumPlotWarningInDays { get; set; } = 10;
        public int PlotterBuyOffCost { get; set; } = 10000;
        public int PlotterLoyaltyPledgeInDays { get; set; } = 60;
        public int FactionCreationInfluenceCost { get; set; } = 100;
        public int MinimumTimeSinceLastCivilWarInDays { get; set; } = 240;
        public int FactionTendency { get; set; }
        public float RequiredFactionStrength { get; set; } = 0.65f;
    }

    internal static class StringConstants
    {
        public const string NotEnoughInfluence = "Not enough influence";
        public const string NotEnoughGold = "Not enough gold";
        public const string NotEnoughFiefs = "Not enough fiefs";
    }
}
