namespace TaleWorlds.CampaignSystem.Settlements
{
    public sealed class Town { }

    public sealed class Settlement
    {
        public TaleWorlds.Localization.TextObject Name { get; set; } = new("Settlement");
        public Party.PartyBase Party { get; } = new();
        public bool IsTown { get; set; }
        public bool IsFortification { get; set; } = true;
        public bool IsUnderSiege { get; set; }
    }
}
