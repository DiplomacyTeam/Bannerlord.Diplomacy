namespace TaleWorlds.CampaignSystem.CharacterDevelopment
{
    public sealed class TraitObject { }

    public static class DefaultTraits
    {
        public static TraitObject Honor { get; } = new();
        public static TraitObject Calculating { get; } = new();
    }
}
