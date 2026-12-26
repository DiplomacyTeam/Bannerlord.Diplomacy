using System.Linq;

using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Actions;
using TaleWorlds.CampaignSystem.Election;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Localization;

namespace Diplomacy.CivilWar.Actions
{
    /// <summary>
    /// Takes a clan's least valuable fief and lets the kingdom vote on who receives it. A clan never forfeits its last
    /// one, so the penalty can't leave it landless.
    /// </summary>
    internal static class ForfeitFiefAction
    {
        /// <returns>The forfeited fief, or null if the clan has none to spare.</returns>
        public static Settlement? Apply(Clan clan)
        {
            if (clan.Kingdom is not { RulingClan: { Leader: not null } rulingClan } kingdom || rulingClan == clan || GetFief(clan) is not { } fief)
                return null;

            // The ruler holds the fief until the vote, so it doesn't stay with the clan if the vote is called off.
            ChangeOwnerOfSettlementAction.ApplyByDefault(rulingClan.Leader, fief);
            if (kingdom.Clans.Any(c => c != clan && c != rulingClan && !c.IsEliminated && !c.IsUnderMercenaryService))
                kingdom.AddDecision(new SettlementClaimantDecision(rulingClan, fief, null!, clan), true);
            return fief;
        }

        private static Settlement? GetFief(Clan clan)
            => clan.Fiefs.Count < 2 ? null : clan.Fiefs.OrderBy(f => f.IsTown).ThenBy(f => f.Prosperity).First().Settlement;

        public static TextObject GetText(Clan clan, Settlement fief)
            => new TextObject("{=CTforfei}{CLAN} forfeits {FIEF}.").SetTextVariable("CLAN", clan.Name).SetTextVariable("FIEF", fief.Name);
    }
}