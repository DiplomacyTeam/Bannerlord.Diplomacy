// The parts of the mod that civil wars touch, but that these tests aren't about.
namespace Diplomacy.CivilWar.Plots
{
    using Factions;

    internal sealed class SecretPlotManager
    {
        public static SecretPlotManager? Instance { get; set; } = new();
        public static bool IsEnabled { get; set; }
        public static HashSet<RebelFaction> Hidden { get; } = new();

        public static bool IsSecret(RebelFaction faction) => Hidden.Contains(faction);
        public static bool IsHidden(RebelFaction faction) => Hidden.Contains(faction);
        public static bool IsPledgedLoyal(TaleWorlds.CampaignSystem.Clan clan) => false;
        public static TaleWorlds.Localization.TextObject GetKnownName(RebelFaction faction) => faction.Name;

        public void Expose(RebelFaction faction) { }
        public void Forget(RebelFaction faction) { }
        public void RememberMembers(RebelFaction faction) { }
    }
}

namespace Diplomacy.CivilWar.Factions
{
    using TaleWorlds.CampaignSystem;

    // Winning a secession renames the new kingdom and its banner, which needs the game.
    internal sealed class SecessionFaction : RebelFaction
    {
        public SecessionFaction(Clan sponsorClan) : base(sponsorClan) { }
        public override RebelDemandType RebelDemandType => RebelDemandType.Secession;
        public override float LeaderInfluenceOnSuccess => 500f;
        public override float MemberInfluenceOnSuccess => 100f;
        public override float LeaderInfluenceOnFailure => -500f;
        public override float MemberInfluenceOnFailure => -100f;
        public override bool ConsolidateOnSuccess => false;
        protected override void ApplyDemand() => throw new NotSupportedException();
    }

    internal static class FactionNameGenerator
    {
        public static TaleWorlds.Localization.TextObject GenerateFactionName(Clan clan) => new(clan.Name + " Rebels");
    }
}

namespace Diplomacy.Extensions
{
    internal static class EnemyKingdomExtensions
    {
        public static IEnumerable<TaleWorlds.CampaignSystem.Kingdom> GetEnemyKingdoms(this TaleWorlds.CampaignSystem.Kingdom kingdom)
            => Enumerable.Empty<TaleWorlds.CampaignSystem.Kingdom>();
    }
}

namespace Diplomacy.Helpers
{
    internal static class TributeHelper
    {
        public static int GetBaseValueForTrubute(TaleWorlds.CampaignSystem.Kingdom kingdom, TaleWorlds.CampaignSystem.Kingdom other) => 0;
    }
}

namespace Diplomacy.WarExhaustion
{
    internal sealed class WarExhaustionManager
    {
        public enum WarResult { None, Loss, Tie, PyrrhicVictory }
        public static WarExhaustionManager? Instance { get; set; }
        public WarResult GetWarResult(TaleWorlds.CampaignSystem.Kingdom kingdom, TaleWorlds.CampaignSystem.Kingdom other, bool checkStates = true) => WarResult.None;
    }
}