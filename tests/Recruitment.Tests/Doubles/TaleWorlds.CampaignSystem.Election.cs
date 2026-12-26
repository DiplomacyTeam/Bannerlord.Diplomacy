namespace TaleWorlds.CampaignSystem.Election
{
    using Settlements;

    // The game runs a decision in the kingdom its proposer belongs to, whichever kingdom it was added to.
    public abstract class KingdomDecision
    {
        public Clan Proposer { get; }
        public Kingdom Kingdom { get; }
        protected KingdomDecision(Clan proposerClan) => (Proposer, Kingdom) = (proposerClan, proposerClan.Kingdom);
    }

    public sealed class KingSelectionKingdomDecision : KingdomDecision
    {
        public Clan? Excluded { get; }
        public KingSelectionKingdomDecision(Clan proposerClan, Clan? clanToExclude = null) : base(proposerClan) => Excluded = clanToExclude;
    }

    public sealed class SettlementClaimantDecision : KingdomDecision
    {
        public Settlement Settlement { get; }
        public Clan Excluded { get; }
        public SettlementClaimantDecision(Clan proposerClan, Settlement settlement, Hero capturerHero, Clan clanToExclude) : base(proposerClan)
            => (Settlement, Excluded) = (settlement, clanToExclude);
    }
}
