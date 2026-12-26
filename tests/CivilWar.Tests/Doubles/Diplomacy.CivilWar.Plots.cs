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
