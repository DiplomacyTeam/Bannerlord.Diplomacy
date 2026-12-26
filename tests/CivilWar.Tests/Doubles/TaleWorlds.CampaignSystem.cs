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
