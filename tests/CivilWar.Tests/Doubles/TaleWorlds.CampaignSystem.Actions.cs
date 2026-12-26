namespace TaleWorlds.CampaignSystem.Actions
{
    public static class ChangeKingdomAction
    {
        public static void ApplyByJoinToKingdom(Clan clan, Kingdom kingdom, bool showNotification = true) => Move(clan, kingdom);
        public static void ApplyByLeaveKingdomAsMercenary(Clan clan, bool showNotification = true) => Move(clan, null);
        public static void ApplyByLeaveByKingdomDestruction(Clan clan, bool showNotification = true) => Move(clan, null);

        // A clan that changes kingdom arrives without influence, which the mod has to give back.
        private static void Move(Clan clan, Kingdom? kingdom)
        {
            clan.Kingdom?.Clans.Remove(clan);
            clan.Kingdom = kingdom!;
            clan.Influence = 0;
            kingdom?.Clans.Add(clan);
        }
    }

    public static class DestroyKingdomAction
    {
        public static void Apply(Kingdom kingdom) => kingdom.IsEliminated = true;
    }

    public static class MakePeaceAction
    {
        public static void Apply(Kingdom kingdom, Kingdom other) { }
    }
}
