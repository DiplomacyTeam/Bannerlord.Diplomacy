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
