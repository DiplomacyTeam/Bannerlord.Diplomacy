namespace Diplomacy.CivilWar.Factions
{
    public enum RebelDemandType { Abdication, Secession, ClaimThrone }

    public sealed class RebelFaction
    {
        public TaleWorlds.Localization.TextObject Name { get; set; } = new("Other faction");
        public TaleWorlds.CampaignSystem.Clan SponsorClan { get; set; } = null!;
        public TaleWorlds.CampaignSystem.Kingdom ParentKingdom { get; set; } = null!;
        public RebelDemandType RebelDemandType { get; set; }
        public bool AtWar { get; set; }
        public List<TaleWorlds.CampaignSystem.Clan> Clans { get; } = new();
        public bool HasCriticalSupport { get; set; }
        public TaleWorlds.Localization.TextObject DemandDescription { get; set; } = new("The demand.");
        public void AddClan(TaleWorlds.CampaignSystem.Clan clan) => Clans.Add(clan);

        // Follows the production faction, except that the next sponsor isn't random.
        public void RemoveClan(TaleWorlds.CampaignSystem.Clan clan)
        {
            if (!Clans.Contains(clan))
                return;
            if (Clans.Count == 1)
            {
                RebelFactionManager.DestroyRebelFaction(this);
                return;
            }
            if (clan == TaleWorlds.CampaignSystem.Clan.PlayerClan && !AtWar)
                Plots.SecretPlotManager.Instance?.RememberMembers(this);
            Clans.Remove(clan);
            if (clan == SponsorClan)
                SponsorClan = Clans[0];
        }
    }
}
