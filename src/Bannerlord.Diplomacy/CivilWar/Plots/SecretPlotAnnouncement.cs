using MCM.Abstractions;

using TaleWorlds.CampaignSystem.GameState;
using TaleWorlds.Core;
using TaleWorlds.Engine;
using TaleWorlds.Library;
using TaleWorlds.Localization;

namespace Diplomacy.CivilWar.Plots
{
    /// <summary>
    /// Introduces secret plots once, as they change what players of existing campaigns are used to. That it was
    /// shown is kept in the mod's settings rather than in the save, so it doesn't return with every campaign.
    /// </summary>
    internal static class SecretPlotAnnouncement
    {
        public static void ShowOnce()
        {
            var settings = Settings.Instance!;
            if (!settings.ShowSecretPlotsAnnouncement || !settings.EnableSecretPlots || !IsPlayerReady())
                return;

            settings.ShowSecretPlotsAnnouncement = false;
            Save(settings);

            InformationManager.ShowInquiry(new InquiryData(
                new TextObject("{=SPannTtl}New in Diplomacy: Secret Plots").ToString(),
                new TextObject("{=SPannTxt}Rebel factions no longer announce themselves. They gather in secret, and you learn of them from intercepted letters: a rumor, a name, and sometimes proof.{newline} {newline}As a ruler you can confront suspects, buy plotters off, blackmail them, turn them into informants or have them arrested. Arrest someone without proof, and the plotters rise at once.{newline} {newline}Factions that already exist in your campaign stay public. You can change this at any time in the mod options, under Civil Wars.").ToString(),
                true,
                true,
                new TextObject("{=SPannYes}Keep It On").ToString(),
                new TextObject("{=SPannOff}Turn It Off").ToString(),
                null,
                () =>
                {
                    settings.EnableSecretPlots = false;
                    Save(settings);
                }), true);
        }

        private static bool IsPlayerReady()
            => Game.Current.GameStateManager.ActiveState is MapState && !InformationManager.IsAnyInquiryActive() && !LoadingWindow.IsLoadingWindowActive;

        private static void Save(Settings settings) => BaseSettingsProvider.Instance?.SaveSettings(settings);
    }
}
