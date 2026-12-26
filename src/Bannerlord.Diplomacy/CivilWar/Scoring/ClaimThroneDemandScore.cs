using Diplomacy.CivilWar.Factions;

using System;
using System.Collections.Generic;
using System.Linq;

using TaleWorlds.CampaignSystem;
using TaleWorlds.Library;
using TaleWorlds.Localization;

namespace Diplomacy.CivilWar.Scoring
{
    /// <summary>
    /// Appeals to the same clans as secession, as both are about who the rebels want to be ruled by. Which of the two
    /// a leader starts depends on the other clans: a popular one can hope to rule them all, and an unpopular one is
    /// better off with a kingdom of their own.
    /// </summary>
    internal sealed class ClaimThroneDemandScore : SecessionDemandScore
    {
        internal const float PopularityScoreMax = 30f;

        private static readonly TextObject _TPopularity = new("{=CTpopula}Popularity Among the Clans");

        protected override List<RebelFaction> GetPossibleFactions(Clan clan)
        {
            return new() { new ClaimThroneFaction(clan) };
        }

        protected override IEnumerable<Tuple<TextObject, float>> GetLeaderOnlyScore(Clan clan, RebelFaction rebelFaction)
        {
            foreach (var score in base.GetLeaderOnlyScore(clan, rebelFaction))
                yield return score;

            yield return new Tuple<TextObject, float>(_TPopularity, GetPopularity(clan));
        }

        private static float GetPopularity(Clan clan)
        {
            var kingdom = clan.Kingdom;
            var relations = kingdom.Clans
                .Where(c => c != clan && c != kingdom.RulingClan && !c.IsEliminated && !c.IsUnderMercenaryService && c.Leader is not null)
                .Select(c => (float) clan.GetRelationWithClan(c)).ToList();
            return relations.Count == 0 ? 0f : MBMath.ClampFloat(relations.Average(), -PopularityScoreMax, PopularityScoreMax);
        }
    }
}