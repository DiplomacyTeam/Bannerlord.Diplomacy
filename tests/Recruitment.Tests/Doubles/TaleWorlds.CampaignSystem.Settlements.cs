namespace TaleWorlds.CampaignSystem.Settlements
{
    public sealed class Town
    {
        private Clan? _ownerClan;
        public Settlement Settlement { get; }
        public bool IsTown => Settlement.IsTown;
        public bool IsCastle => !Settlement.IsTown;
        public float Prosperity { get; set; }
        public bool IsOwnerUnassigned { get; set; }

        public Town() : this(new()) { }
        public Town(Settlement settlement)
        {
            Settlement = settlement;
            settlement.Town = this;
        }

        public Clan? OwnerClan
        {
            get => _ownerClan;
            set
            {
                _ownerClan?.Settlements.Remove(Settlement);
                _ownerClan = value;
                _ownerClan?.Settlements.Add(Settlement);
            }
        }
    }

    public sealed class Settlement
    {
        public TaleWorlds.Localization.TextObject Name { get; set; } = new("Settlement");
        public Party.PartyBase Party { get; } = new();
        public Town? Town { get; set; }
        public bool IsTown { get; set; }
        public bool IsFortification { get; set; } = true;
        public bool IsUnderSiege { get; set; }
    }
}
