namespace Diplomacy.CivilWar
{
    internal static class RebelFactionManager
    {
        public static IEnumerable<Factions.RebelFaction> GetRebelFaction(TaleWorlds.CampaignSystem.Kingdom kingdom)
            => kingdom.Factions.ToList();
        public static void DestroyRebelFaction(Factions.RebelFaction faction) => faction.ParentKingdom.Factions.Remove(faction);
    }
}
