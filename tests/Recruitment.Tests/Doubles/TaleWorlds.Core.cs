namespace TaleWorlds.Core
{
    public sealed class SkillObject { }

    public static class DefaultSkills
    {
        public static SkillObject Charm { get; } = new();
    }

    // Tests decide what is rolled. Values are from 0 up to, but not including, 1.
    public static class MBRandom
    {
        public static Func<float> Next { get; set; } = () => 0f;
        public static float RandomFloat => Next();
        public static int RandomInt(int maxValue) => (int) (Next() * maxValue);
    }

    public sealed class InquiryData
    {
        public InquiryData(string titleText, string text, bool isAffirmativeOptionShown, bool isNegativeOptionShown, string affirmativeText,
            string? negativeText, Action? affirmativeAction, Action? negativeAction)
        {
            TitleText = titleText;
            Text = text;
        }
        public string TitleText { get; }
        public string Text { get; }
    }

    public static class GameTexts
    {
        public static TaleWorlds.Localization.TextObject FindText(string id, string? variation = null) => new(id);
    }
}
