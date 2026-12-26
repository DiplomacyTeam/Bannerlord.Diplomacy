namespace TaleWorlds.CampaignSystem.CharacterDevelopment
{
    public sealed class TraitObject
    {
        public string StringId { get; set; } = "";
        public int MinValue => -2;
        public int MaxValue => 2;
    }

    public static class DefaultTraits
    {
        public static TraitObject Honor { get; } = new();
        public static TraitObject Calculating { get; } = new();
        public static TraitObject Valor { get; } = new();
        public static TraitObject Mercy { get; } = new();
        public static TraitObject Generosity { get; } = new();
    }
}
