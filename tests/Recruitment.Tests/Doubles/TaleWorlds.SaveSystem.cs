namespace TaleWorlds.SaveSystem
{
    [AttributeUsage(AttributeTargets.Field)]
    public sealed class SaveableFieldAttribute : Attribute
    {
        public SaveableFieldAttribute(int id) { }
    }

    [AttributeUsage(AttributeTargets.Property)]
    public sealed class SaveablePropertyAttribute : Attribute
    {
        public SaveablePropertyAttribute(int id) { }
    }
}
