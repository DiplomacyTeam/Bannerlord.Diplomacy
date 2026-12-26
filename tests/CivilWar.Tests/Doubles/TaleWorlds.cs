// What civil wars need from the game on top of the stand-ins shared with the recruitment tests.
namespace JetBrains.Annotations
{
    internal sealed class UsedImplicitlyAttribute : Attribute { }
}

namespace TaleWorlds.Library
{
    public class MBReadOnlyList<T> : List<T>
    {
        public MBReadOnlyList(IEnumerable<T> items) : base(items) { }
    }

    public sealed class MBException : Exception
    {
        public MBException(string message) : base(message) { }
    }
}

namespace TaleWorlds.Core
{
    public static class Extensions
    {
        // Not random, so that tests know who takes over.
        public static T GetRandomElementInefficiently<T>(this IEnumerable<T> items) => items.First();
    }
}

namespace TaleWorlds.CampaignSystem
{
    public sealed class ExplainedNumber
    {
        public ExplainedNumber(float baseNumber, bool includeDescriptions) => ResultNumber = baseNumber;
        public float ResultNumber { get; private set; }
        public Dictionary<string, float> Lines { get; } = new();

        public void Add(float value, Localization.TextObject description)
        {
            ResultNumber += value;
            Lines[description.ToString()] = Lines.GetValueOrDefault(description.ToString()) + value;
        }
    }
}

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