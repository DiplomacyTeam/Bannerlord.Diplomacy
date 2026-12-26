namespace Diplomacy.Extensions
{
    internal static class EnemyKingdomExtensions
    {
        public static IEnumerable<TaleWorlds.CampaignSystem.Kingdom> GetEnemyKingdoms(this TaleWorlds.CampaignSystem.Kingdom kingdom)
            => Enumerable.Empty<TaleWorlds.CampaignSystem.Kingdom>();
    }
}
