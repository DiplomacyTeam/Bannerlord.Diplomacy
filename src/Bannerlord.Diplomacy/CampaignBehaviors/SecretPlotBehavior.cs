using Diplomacy.CivilWar;
using Diplomacy.CivilWar.Actions;
using Diplomacy.CivilWar.Factions;
using Diplomacy.CivilWar.Plots;

using System;
using System.Linq;

using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Actions;
using TaleWorlds.Core;
using TaleWorlds.Localization;

namespace Diplomacy.CampaignBehaviors
{
    /// <summary>
    /// Lets the player find out about the plots in their kingdom day by day, and lets rulers speak to the plotters.
    /// </summary>
    internal sealed class SecretPlotBehavior : CampaignBehaviorBase
    {
        private SecretPlotManager _manager = new();
        private RebelFaction? _faction;
        private Clan? _plotter;
        private TextObject _response = TextObject.GetEmpty();
        private bool _admitted;

        public override void RegisterEvents()
        {
            CampaignEvents.OnSessionLaunchedEvent.AddNonSerializedListener(this, OnSessionLaunched);
            CampaignEvents.DailyTickEvent.AddNonSerializedListener(this, DailyTick);
            CampaignEvents.TickEvent.AddNonSerializedListener(this, _ => SecretPlotAnnouncement.ShowOnce());
        }

        public override void SyncData(IDataStore dataStore)
        {
            dataStore.SyncData("_secretPlotManager", ref _manager);
            if (dataStore.IsLoading)
            {
                _manager ??= new();
                _manager.Sync();
            }
        }

        private void OnSessionLaunched(CampaignGameStarter starter)
        {
            _manager.Initialize(RebelFactionManager.AllRebelFactions.Values.SelectMany(x => x));
            AddDialogues(starter);
        }

        #region Daily updates

        private void DailyTick()
        {
            // The records are kept tidy even while secret plots are disabled, so they can be enabled again.
            var endedPlots = _manager.RemoveEndedPlots();
            var formerPlotters = _manager.RemoveFormerMembers();
            if (!SecretPlotManager.IsEnabled)
            {
                // What the player gets to see now doesn't become a secret again.
                _manager.ExposeAll(RebelFactionManager.AllRebelFactions.Values.SelectMany(x => x));
                return;
            }
            if (Clan.PlayerClan.Kingdom is not { } kingdom)
                return;

            endedPlots.ForEach(SecretPlotMessages.ShowPlotEnded);
            formerPlotters.ForEach(SecretPlotMessages.ShowClanLeft);
            foreach (var faction in RebelFactionManager.GetRebelFaction(kingdom))
            {
                RiskInformants(faction);
                if (_manager.TryInterceptLetter(faction) is { } clue)
                    SecretPlotMessages.ShowClue(faction, clue);
            }
        }

        private void RiskInformants(RebelFaction faction)
        {
            foreach (var informant in faction.Clans.Where(c => SecretPlotManager.IsInformant(c, faction)).ToList())
            {
                // Somebody has to be left to find them out.
                if (faction.Clans.Count < 2 || MBRandom.RandomFloat >= SecretPlotRules.InformantDailyExposureChance)
                    continue;

                LeaveFactionAction.Apply(informant, faction);
                foreach (var plotter in faction.Clans.Where(c => c.Leader is not null))
                    ChangeRelationAction.ApplyRelationChangeBetweenHeroes(informant.Leader, plotter.Leader, SecretPlotRules.ExposedInformantRelation, false);
                var plot = _manager.GetOrAddPlot(faction);
                plot.RemoveSuspect(informant);
                plot.Alert(SecretPlotRules.AlertedDays);
                SecretPlotMessages.ShowInformantExposed(informant);
            }
        }

        #endregion

        #region Dialogues

        private void AddDialogues(CampaignGameStarter starter)
        {
            Campaign.Current.ConversationManager.ConversationEnd += EndConversation;

            starter.AddPlayerLine("diplomacy_plot_confront", "lord_talk_speak_diplomacy_2", "diplomacy_plot_answer",
                "{=SPdConfr}I hear your name whispered in connection with a plot. Is there any truth to it?",
                () => FindFaction(EvidenceLevel.Suspected) is not null, Confront, clickableConditionDelegate: ConfrontClickable);
            starter.AddPlayerLine("diplomacy_plot_accuse", "lord_talk_speak_diplomacy_2", "diplomacy_plot_answer",
                "{=SPdAccus}I know that you are plotting against me.",
                () => FindFaction(EvidenceLevel.Proven) is not null, Accuse);

            starter.AddDialogLine("diplomacy_plot_admit", "diplomacy_plot_answer", "diplomacy_plot_options",
                "{=SPdRespA}{SECRET_PLOT_RESPONSE}", () => _admitted && SetResponseText(), null);
            starter.AddDialogLine("diplomacy_plot_deny", "diplomacy_plot_answer", "lord_pretalk",
                "{=SPdRespB}{SECRET_PLOT_RESPONSE}", () => !_admitted && SetResponseText(), null);

            starter.AddPlayerLine("diplomacy_plot_buy_off", "diplomacy_plot_options", "diplomacy_plot_outcome",
                "{=SPdBuyOf}Everyone has a price. Take {PLOTTER_PRICE}{GOLD_ICON}, and stay out of it.",
                BuyOffOnCondition, BuyOff, clickableConditionDelegate: BuyOffClickable);
            starter.AddPlayerLine("diplomacy_plot_blackmail", "diplomacy_plot_options", "diplomacy_plot_outcome",
                "{=SPdBlack}I will keep your letters safe, for as long as you do as I say.",
                HasPlotter, Blackmail, clickableConditionDelegate: BlackmailClickable);
            starter.AddPlayerLine("diplomacy_plot_informant", "diplomacy_plot_options", "diplomacy_plot_outcome",
                "{=SPdInfor}Go back to your friends, and tell me everything they say.",
                HasPlotter, TurnInformant, clickableConditionDelegate: InformantClickable);
            starter.AddPlayerLine("diplomacy_plot_let_go", "diplomacy_plot_options", "lord_pretalk",
                "{=SPdLetGo}For now, just remember that I know.", null, EndConversation, 1);
            starter.AddDialogLine("diplomacy_plot_outcome", "diplomacy_plot_outcome", "lord_pretalk",
                "{=SPdRespC}{SECRET_PLOT_RESPONSE}", SetResponseText, null);
        }

        /// <summary>The faction that the player can speak to the current conversation partner about.</summary>
        private static RebelFaction? FindFaction(EvidenceLevel evidence)
        {
            if (Hero.OneToOneConversationHero is not { Clan: { } clan } hero || hero != clan.Leader || clan == Clan.PlayerClan || clan.Kingdom is null)
                return null;
            return RebelFactionManager.GetRebelFaction(clan.Kingdom).FirstOrDefault(f => SecretPlotManager.CanPlayerAct(f)
                && !SecretPlotManager.IsInformant(clan, f) && SecretPlotManager.GetEvidence(clan, f) == evidence);
        }

        private bool HasPlotter() => _faction is not null && _plotter is not null;

        private bool SetResponseText()
        {
            MBTextManager.SetTextVariable("SECRET_PLOT_RESPONSE", _response);
            return true;
        }

        private static TextObject GetChanceText(float chance)
            => new TextObject("{=SPchance}Chance of success: {CHANCE}%").SetTextVariable("CHANCE", (int) Math.Round(chance * 100f));

        private static bool ConfrontClickable(out TextObject hint)
        {
            hint = TextObject.GetEmpty();
            var clan = Hero.OneToOneConversationHero?.Clan;
            if (clan is null || FindFaction(EvidenceLevel.Suspected) is not { } faction || !ConfrontPlotterAction.CanPress(clan, faction, out hint))
                return false;
            hint = new TextObject("{=SPcnfHnt}Without proof, you have to judge whether they are lying. If you can't tell, they will resent the question, and plotters will be more careful.{newline}{CHANCE_TEXT}")
                .SetTextVariable("CHANCE_TEXT", GetChanceText(ConfrontPlotterAction.GetTruthChance(clan)));
            return true;
        }

        private void Confront()
        {
            _faction = FindFaction(EvidenceLevel.Suspected);
            _plotter = Hero.OneToOneConversationHero?.Clan;
            _admitted = false;
            if (!HasPlotter())
                return;

            switch (ConfrontPlotterAction.Confront(_plotter!, _faction!))
            {
                case ConfrontationResult.Confessed:
                    _admitted = true;
                    _response = new("{=SPaConfs}So you know. Yes, I listened to them. What will you do now?");
                    break;
                case ConfrontationResult.Cleared:
                    _response = new("{=SPaClear}I have no part in any plot, and I can account for every letter I have sent. See for yourself.");
                    SecretPlotMessages.ShowCleared(_plotter!);
                    break;
                case ConfrontationResult.Denied:
                    _response = new("{=SPaDenie}You insult me. I will not dignify that with an answer.");
                    break;
            }
        }

        private void Accuse()
        {
            _faction = FindFaction(EvidenceLevel.Proven);
            _plotter = Hero.OneToOneConversationHero?.Clan;
            _admitted = HasPlotter();
            _response = new("{=SPaAccus}Then there is no point in denying it. What do you want from me?");
        }

        private bool BuyOffOnCondition()
        {
            if (!HasPlotter())
                return false;
            MBTextManager.SetTextVariable("PLOTTER_PRICE", ConfrontPlotterAction.GetBuyOffCost(_plotter!, _faction!));
            MBTextManager.SetTextVariable("GOLD_ICON", StringConstants.GoldIcon);
            return true;
        }

        private bool BuyOffClickable(out TextObject hint)
        {
            hint = TextObject.GetEmpty();
            if (!HasPlotter() || !ConfrontPlotterAction.CanBuyOff(_plotter!, _faction!, out hint))
                return false;
            hint = new TextObject("{=SPbuyHnt}They leave the plot on good terms, and stay out of others for {DAYS} days.")
                .SetTextVariable("DAYS", Settings.Instance!.PlotterLoyaltyPledgeInDays);
            return true;
        }

        private void BuyOff()
        {
            if (!HasPlotter())
                return;
            ConfrontPlotterAction.BuyOff(_plotter!, _faction!);
            _response = new("{=SPaBuyOf}A generous offer. You will hear no more of this from me.");
        }

        private bool BlackmailClickable(out TextObject hint)
        {
            hint = new TextObject("{=SPblkHnt}They leave the plot, speak up for you at court (+{INFLUENCE} influence), and stay out of plots for {DAYS} days. They will hate you for it.")
                .SetTextVariable("INFLUENCE", SecretPlotRules.BlackmailInfluence)
                .SetTextVariable("DAYS", Settings.Instance!.PlotterLoyaltyPledgeInDays / 2);
            return true;
        }

        private void Blackmail()
        {
            if (!HasPlotter())
                return;
            ConfrontPlotterAction.Blackmail(_plotter!, _faction!);
            _response = new("{=SPaBlack}You leave me no choice. I will not forget this.");
        }

        private bool InformantClickable(out TextObject hint)
        {
            hint = TextObject.GetEmpty();
            if (!HasPlotter() || !ConfrontPlotterAction.CanTurnInformant(_plotter!, _faction!, out hint))
                return false;
            hint = new TextObject("{=SPinfHnt}They stay in the plot, but report to you and won't rebel. If they refuse, the plotters will be more careful.{newline}{CHANCE_TEXT}")
                .SetTextVariable("CHANCE_TEXT", GetChanceText(ConfrontPlotterAction.GetInformantChance(_plotter!)));
            return true;
        }

        private void TurnInformant()
        {
            if (!HasPlotter())
                return;
            _response = ConfrontPlotterAction.TryTurnInformant(_plotter!, _faction!)
                ? new("{=SPaInfYe}Very well. I will send word whenever they meet.")
                : new("{=SPaInfNo}I may be a plotter, but I don't betray my friends. They will hear that you know.");
        }

        private void EndConversation()
        {
            _faction = null;
            _plotter = null;
            _admitted = false;
        }

        #endregion
    }
}
