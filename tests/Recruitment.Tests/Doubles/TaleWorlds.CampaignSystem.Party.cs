namespace TaleWorlds.CampaignSystem.Party
{
    public sealed class PartyBase
    {
        public bool IsSettlement { get; set; } = true;
        public Kingdom? MapFaction { get; set; }
    }

    public sealed class Army
    {
        public MobileParty LeaderParty { get; set; } = null!;
    }

    public sealed class MobileParty
    {
        public Hero? LeaderHero { get; set; }
        public Army? Army { get; set; }
        public object? MapEvent { get; set; }
        public object? SiegeEvent { get; set; }
        public bool IsActive { get; set; } = true;
        public bool IsDisbanding { get; set; }
        public bool IsCurrentlyAtSea { get; set; }
    }
}
