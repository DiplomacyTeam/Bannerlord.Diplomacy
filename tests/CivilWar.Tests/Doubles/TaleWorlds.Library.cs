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
