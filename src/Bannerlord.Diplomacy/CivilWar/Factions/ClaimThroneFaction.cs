using Diplomacy.CivilWar.Actions;

using JetBrains.Annotations;

using System.Collections.Generic;
using System.Linq;

using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Actions;
using TaleWorlds.CampaignSystem.Election;
using TaleWorlds.Localization;
using TaleWorlds.SaveSystem;

namespace Diplomacy.CivilWar.Factions
{
    /// <summary>
    /// Fights to put the clan that leads it on the throne. The crown is the leader's whole reward, so the supporters
    /// are paid better than in other factions, and a claimant who fails has more to lose than influence.
    /// </summary>
    internal sealed class ClaimThroneFaction : RebelFaction
    {
        internal const int SupporterRelationOnSuccess = 10;

        private static readonly TextObject _TClaimTitle = new("{=CTwonTtl}A Claimant Takes the Throne");

        [SaveableProperty(1)]
        [UsedImplicitly]
        public Clan Claimant { get; private set; }

        [SaveableProperty(2)]
        [UsedImplicitly]
        public bool IsAbandoned { get; private set; }

        public ClaimThroneFaction(Clan sponsorClan) : base(sponsorClan) => Claimant = sponsorClan;

        /// <summary>
        /// If the claimant's clan is wiped out during the war, the others fight on under a new leader. Nobody
        /// rose up to crown that one, so the throne is put to a vote, as after an abdication. The same goes for
        /// a claimant who no longer wants the crown, but they still answer for the war if it is lost.
        /// </summary>
        private bool CanCrownClaimant => HasClaimant && !IsAbandoned;

        private bool HasClaimant
            => Claimant == SponsorClan && Claimant is { IsEliminated: false, Leader: not null }
               && (Claimant.Kingdom == ParentKingdom || Claimant.Kingdom == RebelKingdom);

        public override RebelDemandType RebelDemandType => RebelDemandType.ClaimThrone;

        public override float LeaderInfluenceOnSuccess => CanCrownClaimant ? 0f : 500f;

        public override float MemberInfluenceOnSuccess => 200f;

        public override float LeaderInfluenceOnFailure => -500f;

        public override float MemberInfluenceOnFailure => -100f;

        // The loyalists defend a throne that is already theirs, so they get what they get in any other civil war.
        protected override float RulerInfluenceOnVictory => 500f;

        protected override float LoyalistInfluenceOnVictory => 100f;

        public override bool ConsolidateOnSuccess => true;

        protected override TextObject LeaderSuccessText
            => CanCrownClaimant ? new TextObject("{=CTledWon}As leader of the rebellion, you won the throne.") : base.LeaderSuccessText;

        /// <summary>A claim is worth nothing without its claimant, so before the war it ends when they leave.</summary>
        public override void RemoveClan(Clan clan)
        {
            if (clan == SponsorClan && !AtWar)
                RebelFactionManager.DestroyRebelFaction(this);
            else
                base.RemoveClan(clan);
        }

        /// <summary>For a claimant who gives up the rebel throne, and their claim with it.</summary>
        public void Abandon() => IsAbandoned = true;

        /// <summary>For a claimant who comes to the throne in peace.</summary>
        public void DisbandBecauseClaimantRules()
            => DisbandBecauseDemandSatisfied(_TClaimTitle,
                new TextObject("{=CTpeaced}{CLAIMANT} has come to the throne without a war. With their objective complete, the {REBELS} of {PARENT_KINGDOM} disbands.")
                    .SetTextVariable("CLAIMANT", Claimant.Leader?.Name ?? Claimant.Name));

        protected override void ApplyDemand()
        {
            var deposedClan = ParentKingdom.RulingClan;
            var deposedRuler = ParentKingdom.Leader?.Name ?? TextObject.GetEmpty();
            var outcome = new List<TextObject>();
            var playerParticipation = GetPlayerParticipationText(true);

            ConsolidateKingdomsAction.Apply(this);
            RebelFactionManager.DestroyRebelFaction(this);

            if (CanCrownClaimant)
            {
                CrownClaimant();
                outcome.Add(new TextObject("{=CTwonTxt}{PARENT_KINGDOM} has lost its civil war to the {REBELS}. {CLAIMANT} has taken the throne from {LEADER}.")
                    .SetTextVariable("CLAIMANT", Claimant.Leader.Name));
                if (deposedClan is not null && ForfeitFiefAction.Apply(deposedClan) is { } fief)
                    outcome.Add(ForfeitFiefAction.GetText(deposedClan, fief));
            }
            else
            {
                ElectNewRuler(deposedClan);
                outcome.Add(new TextObject("{=CTvoteTx}{PARENT_KINGDOM} has lost its civil war to the {REBELS}. {LEADER} will give up the throne, but there is no claimant left to take it. An election will decide the new ruler."));
            }

            outcome[0].SetTextVariable("PARENT_KINGDOM", ParentKingdom.Name).SetTextVariable("REBELS", Name).SetTextVariable("LEADER", deposedRuler);
            outcome.Add(playerParticipation);
            ShowInquiry(_TClaimTitle, outcome);
        }

        private void CrownClaimant()
        {
            // A ruler who died during the war may have left an election behind, which could take the crown away again.
            foreach (var election in ParentKingdom.UnresolvedDecisions.OfType<KingSelectionKingdomDecision>().ToList())
                ParentKingdom.RemoveDecision(election);

            ChangeRulingClanAction.Apply(ParentKingdom, Claimant);

            foreach (var supporter in Clans.Where(c => c != Claimant && c.Kingdom == ParentKingdom && !c.IsEliminated && c.Leader is not null))
                ChangeRelationAction.ApplyRelationChangeBetweenHeroes(Claimant.Leader, supporter.Leader, SupporterRelationOnSuccess);
        }

        protected override List<TextObject> PunishDefeat()
        {
            var penalties = new List<TextObject>();
            if (!HasClaimant)
                return penalties;

            if (ForfeitFiefAction.Apply(Claimant) is { } fief)
                penalties.Add(ForfeitFiefAction.GetText(Claimant, fief));
            if (ClaimantSentenceManager.Instance?.Sentence(Claimant.Leader) ?? false)
                penalties.Add(new TextObject("{=CTsenten}{CLAIMANT} is to be imprisoned for claiming the throne.")
                    .SetTextVariable("CLAIMANT", Claimant.Leader.Name));
            return penalties;
        }
    }
}