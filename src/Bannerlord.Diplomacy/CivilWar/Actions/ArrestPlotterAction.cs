using Diplomacy.CivilWar.Factions;
using Diplomacy.CivilWar.Plots;
using Diplomacy.CivilWar.Scoring;

using System.Collections.Generic;
using System.Linq;

using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Actions;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Localization;

namespace Diplomacy.CivilWar.Actions
{
    /// <summary>
    /// With proof, the realm looks away while a plotter is dragged to the dungeon. Without it, everyone wonders who
    /// is next, and the plotters rise before anyone can find out.
    /// </summary>
    internal static class ArrestPlotterAction
    {
        public static bool CanApply(Clan clan, out TextObject reason)
        {
            reason = GetRefusal(clan) ?? TextObject.GetEmpty();
            return reason.IsEmpty();
        }

        private static TextObject? GetRefusal(Clan clan)
        {
            if (clan.Leader is not { IsActive: true } leader)
                return new("{=SParrGon}Nobody knows where the head of this clan is right now.");
            if (leader.PartyBelongedTo is { } party && (party.MapEvent is not null || party.SiegeEvent is not null)
                || leader.CurrentSettlement is { IsUnderSiege: true })
                return new("{=SParrBat}The head of this clan is in the middle of a battle or a siege.");
            if (GetDungeon() is null)
                return new("{=SParrJal}You need a town or castle of your own to hold a prisoner.");
            return null;
        }

        public static Settlement? GetDungeon()
            => Clan.PlayerClan.Settlements.Where(s => s.IsFortification && !s.IsUnderSiege).OrderByDescending(s => s.IsTown).FirstOrDefault();

        public static void Apply(Clan clan, RebelFaction faction)
        {
            if (SecretPlotManager.GetEvidence(clan, faction) == EvidenceLevel.Proven)
                Arrest(clan, faction);
            else
                ProvokeRebellion(clan, faction);
        }

        private static void Arrest(Clan clan, RebelFaction faction)
        {
            var leadsPlot = faction.SponsorClan == clan;
            var dungeon = GetDungeon()!;
            Imprison(clan.Leader, dungeon);
            ChangeRelationAction.ApplyPlayerRelation(clan.Leader, SecretPlotRules.ArrestRelation);
            foreach (var friend in GetOtherClans(clan, faction).Where(c => c.Leader.IsFriend(clan.Leader)))
                ChangeRelationAction.ApplyPlayerRelation(friend.Leader, SecretPlotRules.ArrestFriendsRelation);

            SecretPlotManager.Instance!.Withdraw(clan, faction, Settings.Instance!.PlotterLoyaltyPledgeInDays);
            if (leadsPlot)
            {
                // The clan may have been the last one, in which case the faction is already gone.
                if (RebelFactionManager.GetRebelFaction(faction.ParentKingdom).Contains(faction))
                    RebelFactionManager.DestroyRebelFaction(faction);
                SecretPlotManager.Instance!.Forget(faction);
            }
            SecretPlotMessages.ShowArrest(clan, dungeon, leadsPlot);
        }

        private static void Imprison(Hero hero, Settlement dungeon)
        {
            var party = hero.PartyBelongedTo;
            var losesLeader = party is not null && party.LeaderHero == hero;
            if (losesLeader && party!.Army is { } army)
            {
                if (army.LeaderParty == party)
                    DisbandArmyAction.ApplyByUnknownReason(army);
                else
                    party.Army = null;
            }

            if (hero.GovernorOf is not null)
                ChangeGovernorAction.RemoveGovernorOf(hero);

            TakePrisonerAction.Apply(dungeon.Party, hero);

            // The game leaves the party standing around without a leader otherwise.
            if (losesLeader && party!.IsActive)
                DisbandPartyAction.StartDisband(party);
        }

        private static void ProvokeRebellion(Clan clan, RebelFaction faction)
        {
            // There is nothing left to hide, and the player should see who joins.
            SecretPlotManager.Instance!.Expose(faction);
            SecretPlotMessages.ShowFailedArrest(clan);

            ChangeRelationAction.ApplyPlayerRelation(clan.Leader, SecretPlotRules.FailedArrestRelation);
            foreach (var other in GetOtherClans(clan, faction))
                ChangeRelationAction.ApplyPlayerRelation(other.Leader, SecretPlotRules.FailedArrestRealmRelation);

            // The changed relations already count towards the support of the others.
            var sympathizers = faction.ParentKingdom.Clans.Where(c => !c.IsMinorFaction && c.Leader is not null
                && JoinFactionAction.CanApply(c, faction, out _) && (c == clan || IsSympathizer(c, faction))).ToList();
            foreach (var sympathizer in sympathizers)
                JoinFactionAction.Apply(sympathizer, faction);

            StartRebellionAction.Apply(faction);
        }

        private static bool IsSympathizer(Clan clan, RebelFaction faction)
            => !SecretPlotManager.IsPledgedLoyal(clan)
               && RebelFactionScoringModel.GetDemandScore(clan, faction).ResultNumber >= RebelFactionScoringModel.RequiredScore - SecretPlotRules.SympathyMargin;

        private static List<Clan> GetOtherClans(Clan clan, RebelFaction faction)
            => faction.ParentKingdom.Clans.Where(c => c != clan && c != Clan.PlayerClan && !c.IsEliminated && c.Leader is not null).ToList();
    }
}
