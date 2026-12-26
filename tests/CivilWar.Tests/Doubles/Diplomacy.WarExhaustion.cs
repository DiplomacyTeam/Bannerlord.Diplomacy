namespace Diplomacy.WarExhaustion
{
    internal sealed class WarExhaustionManager
    {
        public enum WarResult { None, Loss, Tie, PyrrhicVictory }
        public static WarExhaustionManager? Instance { get; set; }
        public WarResult GetWarResult(TaleWorlds.CampaignSystem.Kingdom kingdom, TaleWorlds.CampaignSystem.Kingdom other, bool checkStates = true) => WarResult.None;
    }
}
