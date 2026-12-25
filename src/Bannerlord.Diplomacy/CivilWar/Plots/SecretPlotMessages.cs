using Diplomacy.CivilWar.Factions;

using System.Collections.Generic;

using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.Localization;

namespace Diplomacy.CivilWar.Plots
{
    /// <summary>Tells the player what happens around secret plots. Popups are kept for what calls for a decision.</summary>
    internal static class SecretPlotMessages
    {
        public static void ShowClue(RebelFaction faction, PlotClue clue)
        {
            if (clue.IsFirst)
            {
                ShowFirstClue(faction, clue);
                return;
            }

            switch (clue.Kind)
            {
                case PlotClueKind.Suspicion:
                    Log(new TextObject("{=SPsuspLg}Rumor has it that {CLAN} is involved in a plot: {PLOT}.").SetTextVariable("CLAN", clue.Clan!.Name)
                        .SetTextVariable("PLOT", SecretPlotManager.GetKnownName(faction)));
                    break;
                case PlotClueKind.Proof:
                    ShowProof(faction, clue.Clan!);
                    break;
                case PlotClueKind.Demand:
                    Log(new TextObject("{=SPdemdLg}An intercepted letter reveals what the plotters are after. {DEMAND}")
                        .SetTextVariable("DEMAND", faction.DemandDescription));
                    break;
                case PlotClueKind.Cleared:
                    ShowCleared(clue.Clan!);
                    break;
            }
        }

        private static void ShowFirstClue(RebelFaction faction, PlotClue clue)
        {
            var news = clue.Kind == PlotClueKind.Proof
                ? new TextObject("{=SPfstPrf}A courier was stopped on the road with a sealed letter. Clans of your kingdom are gathering in secret against {RULER}. The letter bears the seal of {CLAN}, which is all the proof you need against them.")
                : new TextObject("{=SPfstSus}A courier was stopped on the road with a sealed letter. Clans of your kingdom are gathering in secret against {RULER}. The letter mentions {CLAN}, but it proves nothing.");
            ShowNews(new TextObject("{=SPfstTtl}Whispers of Treason"),
                news.SetTextVariable("RULER", faction.ParentKingdom.Leader?.Name ?? TextObject.GetEmpty())
                    .SetTextVariable("CLAN", clue.Clan!.Name),
                faction);
        }

        private static void ShowProof(RebelFaction faction, Clan clan)
        {
            var news = clan == faction.SponsorClan
                ? new TextObject("{=SPprfLed}An intercepted letter bears the seal of {CLAN}, and it gives orders to the other plotters. They are the ones leading the plot.")
                : new TextObject("{=SPprfTxt}An intercepted letter bears the seal of {CLAN}. There is no doubt left that they are part of the plot.");
            ShowNews(new TextObject("{=SPprfTtl}Proof of Treason"), news.SetTextVariable("CLAN", clan.Name), faction);
        }

        private static void ShowNews(TextObject title, TextObject news, RebelFaction faction)
        {
            var advice = SecretPlotManager.CanPlayerAct(faction)
                ? new TextObject("{=SPadvRul}Speak to them about it, in person or by messenger, or open Factions on the kingdom screen to act. An arrest without proof will set off the rebellion.")
                : new TextObject("{=SPadvVas}You can find the plot under Factions on the kingdom screen, and join it if you share its cause.");
            ShowPopup(title, new TextObject("{=SPnewsBd}{NEWS}{newline} {newline}{ADVICE}").SetTextVariable("NEWS", news).SetTextVariable("ADVICE", advice));
        }

        public static void ShowCleared(Clan clan)
            => Log(new TextObject("{=SPclrdLg}{CLAN} turns out to have no part in the plot.").SetTextVariable("CLAN", clan.Name));

        public static void ShowRivalPlot(RebelFaction faction)
            => Log(new TextObject("{=SPrivlLg}Asking around for supporters, you hear that others are already plotting against {RULER}.")
                .SetTextVariable("RULER", faction.ParentKingdom.Leader?.Name ?? TextObject.GetEmpty()));

        public static void ShowPlotEnded(TextObject plotName)
            => Log(new TextObject("{=SPendLog}A plot has fallen apart: {PLOT}.").SetTextVariable("PLOT", plotName));

        public static void ShowClanLeft(Clan clan)
            => Log(new TextObject("{=SPleftLg}{CLAN} no longer wants any part in the plot.").SetTextVariable("CLAN", clan.Name));

        public static void ShowInformantExposed(Clan clan)
            => ShowPopup(new TextObject("{=SPinfTtl}Informant Discovered"),
                new TextObject("{=SPinfTxt}The plotters have found out that {CLAN} was reporting to you, and cast them out. They will be more careful from now on.")
                    .SetTextVariable("CLAN", clan.Name));

        public static void ShowInformantsStayedLoyal(IEnumerable<Clan> informants)
        {
            foreach (var clan in informants)
                Log(new TextObject("{=SPstayLg}{CLAN} refuses to take up arms against you, as agreed.").SetTextVariable("CLAN", clan.Name));
        }

        public static void ShowArrest(Clan clan, Settlement dungeon, bool ledPlot)
        {
            var text = ledPlot
                ? new TextObject("{=SParsLed}{LEADER} of {CLAN} has been seized and taken to the dungeon of {SETTLEMENT}. Without its leader, the plot has collapsed.")
                : new TextObject("{=SParsTxt}{LEADER} of {CLAN} has been seized and taken to the dungeon of {SETTLEMENT}.");
            ShowPopup(new TextObject("{=SParsTtl}Plotter Arrested"), text.SetTextVariable("LEADER", clan.Leader.Name)
                .SetTextVariable("CLAN", clan.Name).SetTextVariable("SETTLEMENT", dungeon.Name));
        }

        public static void ShowFailedArrest(Clan clan)
            => Log(new TextObject("{=SPfailLg}{LEADER} of {CLAN} was warned in time and escaped. The plotters are rising.")
                .SetTextVariable("LEADER", clan.Leader.Name).SetTextVariable("CLAN", clan.Name));

        private static void Log(TextObject text) => InformationManager.DisplayMessage(new InformationMessage(text.ToString()));

        private static void ShowPopup(TextObject title, TextObject text)
            => InformationManager.ShowInquiry(new InquiryData(title.ToString(), text.ToString(), true, false,
                GameTexts.FindText("str_ok").ToString(), null, null, null), true);
    }
}
