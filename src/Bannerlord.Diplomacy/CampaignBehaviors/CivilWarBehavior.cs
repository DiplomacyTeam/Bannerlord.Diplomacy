using Diplomacy.CivilWar;
using Diplomacy.CivilWar.Actions;
using Diplomacy.CivilWar.Factions;
using Diplomacy.CivilWar.Plots;
using Diplomacy.CivilWar.Scoring;
using Diplomacy.DiplomaticAction.WarPeace;
using Diplomacy.Extensions;
using Diplomacy.WarExhaustion;

using System;
using System.Collections.Generic;
using System.Linq;

using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Actions;
using TaleWorlds.CampaignSystem.BarterSystem.Barterables;
using TaleWorlds.CampaignSystem.Election;
using TaleWorlds.Core;

namespace Diplomacy.CampaignBehaviors
{
    internal sealed class CivilWarBehavior : CampaignBehaviorBase
    {
        private RebelFactionManager _rebelFactionManager;

        public override void RegisterEvents()
        {
            CampaignEvents.DailyTickClanEvent.AddNonSerializedListener(this, DailyTickClan);
            CampaignEvents.OnClanChangedKingdomEvent.AddNonSerializedListener(this, (x, y, z, _, _) => RemoveClanFromRebelFaction(x, y, z));
            CampaignEvents.MakePeace.AddNonSerializedListener(this, ResolveCivilWar);
            CampaignEvents.KingdomDecisionConcluded.AddNonSerializedListener(this, NewKing);
            CampaignEvents.DailyTickEvent.AddNonSerializedListener(this, DailyTick);
            CampaignEvents.OnClanDestroyedEvent.AddNonSerializedListener(this, OnClanDesroyed);
            CampaignEvents.KingdomDestroyedEvent.AddNonSerializedListener(this, OnKingdomDestroyed);
            CampaignEvents.CanKingdomBeDiscontinuedEvent.AddNonSerializedListener(this, KeepRebelKingdomAtWar);
            CampaignEvents.RulingClanChanged.AddNonSerializedListener(this, (kingdom, _) => RemoveRulerFromFactions(kingdom));

            CampaignEvents.OnGameLoadFinishedEvent.AddNonSerializedListener(this, OnGameLoadFinished);
        }

        /// <summary>
        /// The game destroys an AI kingdom as soon as it has no settlements: when a clan leaves it, when its last
        /// fief is taken, and on every load. A rebel kingdom whose clans hold no fiefs would vanish the moment the
        /// rebellion starts, and one that loses its last fief would vanish without its clans rejoining the parent
        /// or the original fief owners getting their fiefs back. Keep it while the civil war is on and it still
        /// has clans, so the war ends through peace and the faction resolves as usual.
        /// </summary>
        private static void KeepRebelKingdomAtWar(Kingdom kingdom, ref bool canBeDiscontinued)
        {
            if (canBeDiscontinued
                && RebelFactionManager.GetRebelFactionForRebelKingdom(kingdom) is { AtWar: true }
                && kingdom.Clans.Any(clan => !clan.IsEliminated))
            {
                canBeDiscontinued = false;
            }
        }

        public CivilWarBehavior()
        {
            _rebelFactionManager = new RebelFactionManager();
        }

        private void DailyTick()
        {
            ResolveOrphanedRebelFactions();

            var expiredFactions = RebelFactionManager.AllRebelFactions.Values.SelectMany(x => x).Where(x => x.DateStarted.ElapsedDaysUntilNow > Settings.Instance!.MaximumFactionDurationInDays).Distinct().ToList();
            foreach (var rebelFaction in expiredFactions)
            {
                if (rebelFaction.AtWar)
                    continue;
                RebelFactionManager.DestroyRebelFaction(rebelFaction);
            }

            // if war exhaustion is disabled, stop civil wars when the last rebel settlement is taken
            if (!Settings.Instance!.EnableWarExhaustion)
            {
                foreach (var kingdom in KingdomExtensions.AllActiveKingdoms.Where(x => (x.IsRebelKingdom() || x.HasRebellion()) && x.Fiefs.IsEmpty()).ToList())
                {
                    var rebelFaction = RebelFactionManager.GetRebelFactionForRebelKingdom(kingdom) ?? kingdom.GetRebelFactions().FirstOrDefault();
                    if (rebelFaction is null)
                    {
                        continue;
                    }

                    var otherKingdom = kingdom.IsRebelKingdom() ? rebelFaction.ParentKingdom : rebelFaction.RebelKingdom!;
                    KingdomPeaceAction.ApplyPeace(kingdom, otherKingdom);
                }
            }
        }

        /// <summary>
        /// The throne can change hands without a vote: the game crowns a clan directly when a ruler dies without
        /// an heir or abdicates, and so does KingdomRulerRepairBehavior. A ruler never reconsiders its faction
        /// membership, so without this it would stay in the faction, and a rebellion would take the parent
        /// kingdom's ruling clan into the rebel kingdom.
        /// </summary>
        private static void RemoveRulerFromFactions(Kingdom kingdom)
        {
            if (kingdom.RulingClan is not { } rulingClan)
                return;

            foreach (var rebelFaction in RebelFactionManager.GetRebelFaction(kingdom).Where(x => x.Clans.Contains(rulingClan)).ToList())
            {
                LeaveFactionAction.Apply(rulingClan, rebelFaction);
            }
        }

        private void NewKing(KingdomDecision decision, DecisionOutcome chosenOutcome, bool arg3)
        {
            if (decision is not KingSelectionKingdomDecision)
            {
                return;
            }

            var kingdom = decision.Kingdom;
            var newKing = kingdom.Leader;

            foreach (var rebelFaction in RebelFactionManager.GetRebelFaction(kingdom).ToList())
            {
                if (rebelFaction is AbdicationFaction abdicationFaction)
                {
                    abdicationFaction.DestroyFactionBecauseDemandSatisfied();
                }
                rebelFaction.RemoveClan(newKing.Clan);
            }
        }

        private void ResolveCivilWar(IFaction factionMakingPeace, IFaction otherFaction, MakePeaceAction.MakePeaceDetail makePeaceDetail)
        {
            // The war exhaustion record must still exist when the loser is decided. Event listeners run newest
            // first, and this behavior is added after WarExhaustionBehavior, so this runs before it clears the record.
            if (factionMakingPeace is Kingdom kingdomMakingPeace && otherFaction is Kingdom otherKingdom)
            {
                var kingdomMakingPeaceIsRebel = kingdomMakingPeace.IsRebelKingdomOf(otherKingdom);
                if (kingdomMakingPeaceIsRebel || otherKingdom.IsRebelKingdomOf(kingdomMakingPeace))
                {
                    var rebelKingdom = kingdomMakingPeaceIsRebel ? kingdomMakingPeace : otherKingdom;
                    var parentKingdom = kingdomMakingPeaceIsRebel ? otherKingdom : kingdomMakingPeace;
                    var rebelFaction = RebelFactionManager.GetRebelFaction(parentKingdom).First(x => x.RebelKingdom == rebelKingdom);
                    var loserKingdom = RebelFactionManager.GetCivilWarLoser(kingdomMakingPeace, otherKingdom);
                    ResolveLoss(loserKingdom, rebelKingdom, rebelFaction);
                }
            }

            static void ResolveLoss(IFaction loser, Kingdom rebelKingdom, RebelFaction rebelFaction)
            {
                if (loser == rebelKingdom)
                    rebelFaction.EnforceFailure();
                else
                    rebelFaction.EnforceSuccess();
            }
        }

        private void RemoveClanFromRebelFaction(Clan clan, Kingdom oldKingdom, Kingdom newKingdom)
        {
            var rebelFactions = RebelFactionManager.GetRebelFaction(oldKingdom).ToList();
            foreach (var rf in rebelFactions)
            {
                if (newKingdom != null)
                {
                    if (rf!.RebelKingdom == newKingdom || (rf.RebelKingdom is null && rf.SponsorClan == clan && newKingdom.Clans.Count == 1))
                        return;
                }
                rf.RemoveClan(clan);
            }
        }

        private void DailyTickClan(Clan clan)
        {
            // don't consider civil war if not in a kingdom or this clan is the kingdom leader
            if (!clan.MapFaction.IsKingdomFaction || clan.Leader is null || clan.MapFaction.Leader == clan.Leader || clan.IsMinorFaction || clan.IsUnderMercenaryService || clan.Leader.IsHumanPlayerCharacter || clan.Kingdom.IsRebelKingdom() || clan.IsEliminated)
                return;

            var kingdom = (clan.MapFaction as Kingdom)!;
            var rebelFactions = RebelFactionManager.GetRebelFaction(kingdom)!;

            // active rebellion
            if (rebelFactions.Any(x => x.AtWar))
            {
                return;
            }

            var ownFaction = clan.GetSponsoredRebelFaction();
            var rand = MBRandom.RandomFloat;

            if (ownFaction is null)
            {
                // consider leaving existing rebel factions
                ConsiderLeavingRebelFaction(clan);

                // considering joining existing rebel factions
                if (rand < Settings.Instance!.DailyChanceToJoinRebelFaction)
                {
                    ConsiderJoiningRebelFaction(clan);
                }

                // consider creating a rebel faction
                if (clan.GetRebelFactions().IsEmpty() && rand < Settings.Instance!.DailyChanceToStartRebelFaction)
                {
                    ConsiderCreatingRebelFaction(kingdom, clan);
                }
            }
            else
            {
                // if rebel faction has enough support, start rebellion
                if (!ownFaction.AtWar && ownFaction.HasCriticalSupport && rand < Settings.Instance!.DailyChanceToStartCivilWar
                    && SecretPlotManager.CanRebel(ownFaction))
                {
                    StartRebellionAction.Apply(ownFaction);
                    // need to return as starting a rebellion eliminates all other factions and we don't want to continue calculating
                }
            }
        }

        private void ConsiderLeavingRebelFaction(Clan clan)
        {
            foreach (var faction in RebelFactionManager.GetRebelFaction(clan.Kingdom).Where(x => x.Clans.Contains(clan) && clan != x.SponsorClan).ToList())
            {
                if (!JoinFactionAction.ShouldRemain(clan, faction))
                {
                    LeaveFactionAction.Apply(clan, faction);
                }
            }
        }

        private void ConsiderJoiningRebelFaction(Clan clan)
        {
            var scores = new List<Tuple<RebelFaction, ExplainedNumber>>();
            foreach (var faction in RebelFactionManager.GetRebelFaction(clan.Kingdom).Where(x => !x.Clans.Contains(clan)).ToList())
            {
                scores.Add(new(faction, RebelFactionScoringModel.GetDemandScore(clan, faction)));
            }

            var bestFactionToJoin = scores.OrderByDescending(x => x.Item2.ResultNumber).FirstOrDefault()?.Item1;
            if (bestFactionToJoin != null)
            {
                var shouldJoinFaction = JoinFactionAction.ShouldApply(clan, bestFactionToJoin);

                // score + random chance
                if (shouldJoinFaction)
                {
                    JoinFactionAction.Apply(clan, bestFactionToJoin);
                }
            }
        }

        private void ConsiderCreatingRebelFaction(Kingdom kingdom, Clan clan)
        {
            // don't add new rebel faction if one exists
            if (kingdom.IsRebelKingdom() || !CreateFactionAction.CanApply(clan, default, out _))
                return;

            var rebelFactionScore = RebelFactionScoringModel.GetDemandScore(clan).OrderByDescending(x => x.Value.ResultNumber).First();

            var shouldStartFaction = CreateFactionAction.ShouldApply(rebelFactionScore.Key);
            // score + random chance
            if (shouldStartFaction)
            {
                CreateFactionAction.Apply(rebelFactionScore.Key);
            }
        }

        private void OnClanDesroyed(Clan destroyedClan)
        {
            // Factions are registered under the parent kingdom, but during a civil war their clans are in the
            // rebel kingdom, so look the clan up in every faction rather than by its kingdom.
            foreach (var faction in RebelFactionManager.AllRebelFactions.Values.SelectMany(x => x).Where(x => x.Clans.Contains(destroyedClan)).Distinct().ToList())
            {
                LeaveFactionAction.Apply(destroyedClan, faction);
            }
        }

        private void OnKingdomDestroyed(Kingdom destroyedKingdom)
        {
            foreach (var faction in RebelFactionManager.GetRebelFaction(destroyedKingdom).ToList())
            {
                ResolveOrphanedRebelFaction(faction, parentIsGone: true);
            }

            // A destroyed rebel kingdom leaves its faction registered under the parent, which would keep
            // the parent flagged as having an active rebellion for the rest of the campaign.
            foreach (var faction in RebelFactionManager.AllRebelFactions.Values.SelectMany(x => x)
                         .Where(x => x.RebelKingdom == destroyedKingdom).Distinct().ToList())
            {
                RebelFactionManager.DestroyRebelFaction(faction, rebelKingdomSurvived: false);
            }
        }

        /// <summary>
        /// Civil wars are normally resolved by <see cref="ResolveCivilWar"/>, which only runs when peace is
        /// made. If one side is wiped out instead, no peace is ever declared, so the faction stays registered
        /// and its kingdom stays flagged as a rebel kingdom - which hides it from the diplomacy tab and blocks
        /// war declarations and hostile actions against it for the rest of the campaign.
        /// </summary>
        private static void ResolveOrphanedRebelFactions()
        {
            var orphanedFactions = RebelFactionManager.AllRebelFactions.Values.SelectMany(x => x)
                .Where(x => x.ParentKingdom.IsEliminated || (x.AtWar && x.RebelKingdom is { IsEliminated: true }))
                .Distinct()
                .ToList();

            foreach (var rebelFaction in orphanedFactions)
            {
                ResolveOrphanedRebelFaction(rebelFaction, rebelFaction.ParentKingdom.IsEliminated);
            }
        }

        private static void ResolveOrphanedRebelFaction(RebelFaction rebelFaction, bool parentIsGone)
        {
            var rebelKingdomSurvived = rebelFaction.RebelKingdom is { IsEliminated: false };

            // The rebels outlived the kingdom they broke away from, so their demand is already satisfied.
            // Only secession can be enforced at this point: every other demand acts on the parent kingdom,
            // which no longer exists.
            if (parentIsGone && rebelKingdomSurvived && rebelFaction.AtWar && rebelFaction is SecessionFaction)
            {
                rebelFaction.EnforceSuccess();
                return;
            }

            RebelFactionManager.DestroyRebelFaction(rebelFaction, rebelKingdomSurvived);
        }

        private void OnGameLoadFinished() => _rebelFactionManager.OnAfterSaveLoaded();

        public override void SyncData(IDataStore dataStore)
        {
            dataStore.SyncData("_rebelFactionManager", ref _rebelFactionManager);

            if (dataStore.IsLoading)
            {
                _rebelFactionManager ??= new();
                _rebelFactionManager.Sync();
            }
        }
    }
}