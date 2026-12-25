using Diplomacy.CivilWar.Actions;
using Diplomacy.CivilWar.Factions;

using System;
using System.Collections.Generic;
using System.Linq;

using TaleWorlds.CampaignSystem;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.Localization;

namespace Diplomacy.CivilWar.Plots
{
    /// <summary>Lets a ruler pick a suspect and decide what to do about them.</summary>
    internal static class SuspectInquiry
    {
        private enum Response
        {
            Speak,
            Arrest
        }

        public static readonly TextObject Title = new("{=SPsusTtl}Deal With Suspects");

        /// <param name="faction">The plot to list the suspects of.</param>
        /// <param name="onSpeak">Called with the leader of the chosen clan.</param>
        /// <param name="onArrest">Called with the chosen clan once the player confirmed its leader's arrest.</param>
        public static void Show(RebelFaction faction, Action<Hero> onSpeak, Action<Clan> onArrest)
        {
            var suspects = SecretPlotManager.GetSuspects(faction).Where(c => c.Leader is not null).Select(c => CreateSuspectElement(c, faction)).ToList();
            MBInformationManager.ShowMultiSelectionInquiry(new MultiSelectionInquiryData(
                Title.ToString(),
                new TextObject("{=SPsusTxt}Choose a clan to act against. Without proof, a suspect may well be innocent.").ToString(),
                suspects, true, 1, 1,
                GameTexts.FindText("str_ok").ToString(), GameTexts.FindText("str_cancel").ToString(),
                selected =>
                {
                    if (selected.FirstOrDefault()?.Identifier is Clan clan)
                        ShowResponses(clan, faction, onSpeak, onArrest);
                }, null), true);
        }

        private static InquiryElement CreateSuspectElement(Clan clan, RebelFaction faction)
        {
            var isInformant = SecretPlotManager.IsInformant(clan, faction);
            var label = new TextObject("{=SPsusLbl}{CLAN} ({EVIDENCE})").SetTextVariable("CLAN", clan.Name)
                .SetTextVariable("EVIDENCE", GetEvidenceText(clan, faction));
            return new InquiryElement(clan, label.ToString(), null, !isInformant, GetSuspectHint(clan, faction).ToString());
        }

        private static TextObject GetSuspectHint(Clan clan, RebelFaction faction)
        {
            if (SecretPlotManager.IsInformant(clan, faction))
                return new TextObject("{=SPhntInf}They report to you, and will stay loyal if the plotters rise.");
            if (SecretPlotManager.GetEvidence(clan, faction) != EvidenceLevel.Proven)
                return new TextObject("{=SPhntSus}Confront them to learn the truth, or wait for proof.");
            return clan == faction.SponsorClan
                ? new TextObject("{=SPhntLed}They lead the plot. They can be bought off, blackmailed, or arrested.")
                : new TextObject("{=SPhntPrv}They can be bought off, blackmailed, turned into an informant, or arrested.");
        }

        public static TextObject GetEvidenceText(Clan clan, RebelFaction faction)
            => SecretPlotManager.IsInformant(clan, faction)
                ? new TextObject("{=SPevInfo}Your informant")
                : SecretPlotManager.GetEvidence(clan, faction) == EvidenceLevel.Proven
                    ? new TextObject("{=SPevProv}Proven")
                    : new TextObject("{=SPevSusp}Suspected");

        private static void ShowResponses(Clan clan, RebelFaction faction, Action<Hero> onSpeak, Action<Clan> onArrest)
        {
            var canArrest = ArrestPlotterAction.CanApply(clan, out var refusal);
            var responses = new List<InquiryElement>
            {
                new(Response.Speak, new TextObject("{=SPactSpk}Speak to them").ToString(), null, true,
                    new TextObject("{=SPactSpH}Opens the page of their leader. Meet them in person or send a messenger, and bring up the plot.").ToString()),
                new(Response.Arrest, new TextObject("{=SPactArr}Have their leader arrested").ToString(), null, canArrest,
                    (canArrest ? GetArrestWarning(clan, faction) : refusal).ToString())
            };
            MBInformationManager.ShowMultiSelectionInquiry(new MultiSelectionInquiryData(
                clan.Name.ToString(),
                new TextObject("{=SPactTxt}What do you want to do about {CLAN}?").SetTextVariable("CLAN", clan.Name).ToString(),
                responses, true, 1, 1,
                GameTexts.FindText("str_ok").ToString(), GameTexts.FindText("str_cancel").ToString(),
                selected =>
                {
                    switch (selected.FirstOrDefault()?.Identifier)
                    {
                        case Response.Speak:
                            onSpeak(clan.Leader);
                            break;
                        case Response.Arrest:
                            ConfirmArrest(clan, faction, onArrest);
                            break;
                    }
                }, null), true);
        }

        private static void ConfirmArrest(Clan clan, RebelFaction faction, Action<Clan> onArrest)
            => InformationManager.ShowInquiry(new InquiryData(
                new TextObject("{=SPcnfTtl}Arrest {LEADER}?").SetTextVariable("LEADER", clan.Leader.Name).ToString(),
                GetArrestWarning(clan, faction).ToString(),
                true,
                true,
                new TextObject("{=SPcnfYes}Order the Arrest").ToString(),
                GameTexts.FindText("str_cancel").ToString(),
                () => onArrest(clan),
                null), true);

        private static TextObject GetArrestWarning(Clan clan, RebelFaction faction)
        {
            if (SecretPlotManager.GetEvidence(clan, faction) != EvidenceLevel.Proven)
                return new TextObject("{=SPcnfSus}You have no proof. {LEADER} will be warned, and the plotters will rise at once, along with every clan that fears to be next. This starts a civil war.")
                    .SetTextVariable("LEADER", clan.Leader.Name);

            return (faction.SponsorClan == clan
                    ? new TextObject("{=SPcnfLed}You have proof. {LEADER} will be taken to the dungeon of {SETTLEMENT}, and the plot will collapse without its leader. They and their friends will hold it against you.")
                    : new TextObject("{=SPcnfPrv}You have proof. {LEADER} will be taken to the dungeon of {SETTLEMENT}, and their clan will leave the plot. They and their friends will hold it against you."))
                .SetTextVariable("LEADER", clan.Leader.Name)
                .SetTextVariable("SETTLEMENT", ArrestPlotterAction.GetDungeon()?.Name ?? TextObject.GetEmpty());
        }
    }
}
