namespace TaleWorlds.Core
{
    public static class Extensions
    {
        // Not random, so that tests know who takes over.
        public static T GetRandomElementInefficiently<T>(this IEnumerable<T> items) => items.First();
    }
}
