using System.Linq;

using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Actions;
using TaleWorlds.CampaignSystem.Election;
using TaleWorlds.CampaignSystem.Settlements;

namespace Diplomacy.CivilWar.Actions
{
    /// <summary>Puts a lord in a dungeon of their own kingdom, without a battle.</summary>
    internal static class ImprisonLordAction
    {
        public static bool IsFighting(Hero hero)
            => (hero.PartyBelongedTo is { } party && (party.MapEvent is not null || party.SiegeEvent is not null))
               || hero.CurrentSettlement is { IsUnderSiege: true };

        public static Settlement? GetDungeon(Clan jailer)
            => jailer.Settlements.Where(s => s.IsFortification && !s.IsUnderSiege && !IsAwaitingOwner(s, jailer.Kingdom))
                .OrderByDescending(s => s.IsTown).FirstOrDefault();

        /// <summary>
        /// The ruler holds a fief until the kingdom has voted on it. The game frees its prisoners when it changes hands.
        /// </summary>
        private static bool IsAwaitingOwner(Settlement settlement, Kingdom? kingdom)
            => settlement.Town is { IsOwnerUnassigned: true }
               || (kingdom?.UnresolvedDecisions.OfType<SettlementClaimantDecision>().Any(d => d.Settlement == settlement) ?? false);

        public static void Apply(Hero hero, Settlement dungeon)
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

            // The game leaves the party standing around without a leader otherwise. The player's party waits for them.
            if (losesLeader && party!.IsActive && hero != Hero.MainHero)
                DisbandPartyAction.StartDisband(party);
        }
    }
}