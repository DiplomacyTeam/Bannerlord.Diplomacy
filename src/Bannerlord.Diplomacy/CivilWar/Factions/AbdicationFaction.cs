using Diplomacy.CivilWar.Actions;
using Diplomacy.CivilWar.Plots;

using System.Collections.Generic;

using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Election;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.Localization;

namespace Diplomacy.CivilWar.Factions
{
    internal class AbdicationFaction : RebelFaction
    {
        private static readonly TextObject _TAbdicateTitle = new("{=aWWzFITw}A Monarch Abdicates");
        public AbdicationFaction(Clan sponsorClan) : base(sponsorClan) { }

        public override RebelDemandType RebelDemandType => RebelDemandType.Abdication;

        public override float LeaderInfluenceOnSuccess => 500f;

        public override float MemberInfluenceOnSuccess => 100f;

        public override float LeaderInfluenceOnFailure => -500f;

        public override float MemberInfluenceOnFailure => -100f;

        public override bool ConsolidateOnSuccess => true;

        protected override void ApplyDemand()
        {
            var strVars = new Dictionary<string, object>
            {
                {"PARENT_KINGDOM", ParentKingdom.Name},
                {"REBELS", Name},
                {"LEADER", ParentKingdom.Leader?.Name ?? TextObject.GetEmpty()},
                {"PLAYER_PARTICIPATION", GetPlayerParticipationText(true)}
            };

            ConsolidateKingdomsAction.Apply(this);
            RebelFactionManager.DestroyRebelFaction(this);
            ParentKingdom.AddDecision(new KingSelectionKingdomDecision(SponsorClan, ParentKingdom.Leader?.Clan), true);

            InformationManager.ShowInquiry(
                new InquiryData(
                    _TAbdicateTitle.ToString(),
                    new TextObject("{=2Pv3DsVm}{PARENT_KINGDOM} has lost its civil war to the {REBELS}. {LEADER} will abdicate the throne. {PLAYER_PARTICIPATION}", strVars).ToString(),
                    true,
                    false,
                    GameTexts.FindText("str_ok").ToString(),
                    null,
                    null,
                    null), true);
        }

        public void DestroyFactionBecauseDemandSatisfied()
        {
            var isHidden = SecretPlotManager.IsHidden(this);
            var knownName = SecretPlotManager.GetKnownName(this);

            ConsolidateKingdomsAction.Apply(this);
            RebelFactionManager.DestroyRebelFaction(this);
            // it got what it wanted, so it isn't reported as a plot that fell apart
            SecretPlotManager.Instance?.Forget(this);

            // the player never heard of a hidden plot, so there is nothing to tell
            if (isHidden)
                return;

            var strVars = new Dictionary<string, object> { { "PARENT_KINGDOM", ParentKingdom.Name }, { "REBELS", knownName } };
            InformationManager.ShowInquiry(
                new InquiryData(
                    _TAbdicateTitle.ToString(),
                    new TextObject("{=GKSaZESx}With the election of a new monarch and their objective complete, the {REBELS} of {PARENT_KINGDOM} disbands.", strVars).ToString(),
                    true,
                    false,
                    GameTexts.FindText("str_ok").ToString(),
                    null,
                    null,
                    null), true);
        }
    }
}