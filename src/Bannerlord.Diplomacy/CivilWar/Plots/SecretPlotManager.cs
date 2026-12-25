using Diplomacy.CivilWar.Actions;
using Diplomacy.CivilWar.Factions;

using System.Collections.Generic;
using System.Linq;

using TaleWorlds.CampaignSystem;
using TaleWorlds.Core;
using TaleWorlds.Localization;
using TaleWorlds.SaveSystem;

namespace Diplomacy.CivilWar.Plots
{
    /// <summary>
    /// Keeps rebel factions secret from the player until their letters are intercepted. Everything here is
    /// ignored while secret plots are disabled, which makes every faction public.
    /// </summary>
    internal sealed class SecretPlotManager
    {
        [SaveableField(1)] private List<SecretPlot> _plots = new();
        [SaveableField(2)] private List<LoyaltyPledge> _pledges = new();
        [SaveableField(3)] private bool _initialized;

        public static SecretPlotManager? Instance { get; private set; }

        public static bool IsEnabled => Settings.Instance!.EnableSecretPlots;

        public SecretPlotManager() => Instance = this;

        public void Sync()
        {
            Instance = this;
            _plots ??= new();
            _pledges ??= new();
            _plots.ForEach(p => p.Sync());
        }

        /// <summary>
        /// Factions that formed before this campaign had secret plots were never a secret, so they stay public.
        /// The game doesn't load a behavior at all from a save made without it, so this can't be left to loading.
        /// </summary>
        public void Initialize(IEnumerable<RebelFaction> existingFactions)
        {
            if (_initialized)
                return;
            ExposeAll(existingFactions);
            _initialized = true;
        }

        public void ExposeAll(IEnumerable<RebelFaction> factions)
        {
            foreach (var faction in factions.Where(f => !f.AtWar))
                Expose(faction);
        }

        #region What the player knows

        /// <summary>Whether the player knows at most a part of the faction.</summary>
        public static bool IsSecret(RebelFaction faction)
            => Instance is { } manager && IsEnabled && !faction.AtWar && !faction.Clans.Contains(Clan.PlayerClan)
               && !(manager.GetPlot(faction)?.Exposed ?? false);

        /// <summary>Whether the player doesn't even know that the faction exists.</summary>
        public static bool IsHidden(RebelFaction faction)
            => IsSecret(faction) && !(Instance!.GetPlot(faction)?.Discovered ?? false);

        /// <summary>What the player can show against a clan. Nobody has to prove what everyone knows.</summary>
        public static EvidenceLevel GetEvidence(Clan clan, RebelFaction faction)
        {
            var isMember = faction.Clans.Contains(clan);
            if (!IsSecret(faction))
                return isMember ? EvidenceLevel.Proven : EvidenceLevel.None;

            var evidence = Instance!.GetPlot(faction)?.GetEvidence(clan) ?? EvidenceLevel.None;
            // A plotter can leave on their own, and the player only hears of it with the next daily update.
            return evidence == EvidenceLevel.Proven && !isMember ? EvidenceLevel.None : evidence;
        }

        /// <summary>The clans the player has something on, whether or not they are guilty.</summary>
        public static List<Clan> GetSuspects(RebelFaction faction)
            => IsSecret(faction)
                ? Instance!.GetPlot(faction)?.Suspects.Select(s => s.Clan).Where(c => GetEvidence(c, faction) != EvidenceLevel.None).ToList() ?? new()
                : faction.Clans.ToList();

        /// <summary>
        /// A faction is named after the clan that leads it, so a secret one goes by another name until its leader
        /// is known.
        /// </summary>
        public static TextObject GetKnownName(RebelFaction faction)
            => IsLeaderKnown(faction) ? faction.Name : new TextObject("{=SPunkNam}Secret Conspiracy");

        public static bool IsLeaderKnown(RebelFaction faction)
            => !IsSecret(faction) || GetEvidence(faction.SponsorClan, faction) == EvidenceLevel.Proven;

        public static bool IsDemandKnown(RebelFaction faction)
            => !IsSecret(faction) || (Instance!.GetPlot(faction)?.DemandKnown ?? false);

        public SecretPlot? GetPlot(RebelFaction faction) => _plots.FirstOrDefault(p => p.Faction == faction);

        public void Expose(RebelFaction faction) => GetOrAddPlot(faction).Expose();

        /// <summary>For a player who leaves a faction, as they don't forget who else was in it.</summary>
        public void RememberMembers(RebelFaction faction)
        {
            var plot = GetOrAddPlot(faction);
            foreach (var clan in faction.Clans.Where(c => c != Clan.PlayerClan))
                plot.AddEvidence(clan, EvidenceLevel.Proven);
            LearnOfDemand(faction);
            // what was public doesn't become a secret when secret plots are enabled later
            if (!IsEnabled)
                plot.Expose();
        }

        /// <summary>For plots whose end the player already knows about.</summary>
        public void Forget(RebelFaction faction) => _plots.RemoveAll(p => p.Faction == faction);

        public void LearnOfDemand(RebelFaction faction)
        {
            var plot = GetOrAddPlot(faction);
            plot.RevealDemand();
            plot.Discover();
        }

        public SecretPlot GetOrAddPlot(RebelFaction faction)
        {
            if (GetPlot(faction) is { } existing)
                return existing;
            var plot = new SecretPlot(faction);
            _plots.Add(plot);
            return plot;
        }

        #endregion

        #region Clues

        /// <summary>The player's daily chance to learn something about a plot in their kingdom.</summary>
        public PlotClue? TryInterceptLetter(RebelFaction faction)
        {
            if (!IsSecret(faction))
                return null;

            // A plot that is ready to rise is never missed, as its rebellion waits for the player to learn of it.
            var isOverdue = IsHidden(faction) && faction.HasCriticalSupport;
            var chance = SecretPlotRules.GetInterceptionChance(Settings.Instance!.PlotLetterInterceptionChance, faction.Clans.Count,
                CanPlayerAct(faction), HasInformant(faction), GetPlot(faction)?.IsAlerted ?? false);
            return isOverdue || MBRandom.RandomFloat < chance ? RevealClue(faction) : null;
        }

        /// <summary>Lets the player learn one more thing about the plot. Null when there is nothing left to learn.</summary>
        public PlotClue? RevealClue(RebelFaction faction)
        {
            var plot = GetOrAddPlot(faction);
            if (PickClue(GetPossibleClues(plot)) is not { } picked)
                return null;

            var clue = new PlotClue(picked.Kind, GetClueTarget(plot, picked.Kind, picked.Clan), isFirst: !plot.Discovered);
            switch (clue.Kind)
            {
                case PlotClueKind.Suspicion:
                    plot.AddEvidence(clue.Clan!, EvidenceLevel.Suspected);
                    break;
                case PlotClueKind.Proof:
                    plot.AddEvidence(clue.Clan!, EvidenceLevel.Proven);
                    break;
                case PlotClueKind.Demand:
                    plot.RevealDemand();
                    break;
                case PlotClueKind.Cleared:
                    plot.RemoveSuspect(clue.Clan!);
                    break;
            }
            plot.Discover();
            return clue;
        }

        /// <summary>The leader is the most careful of the plotters, so clues about the others are more common.</summary>
        private static List<(PlotClueKind Kind, Clan? Clan, float Weight)> GetPossibleClues(SecretPlot plot)
        {
            var clues = new List<(PlotClueKind Kind, Clan? Clan, float Weight)>();
            foreach (var clan in plot.Faction.Clans.Where(c => !c.IsEliminated))
            {
                var caution = clan == plot.Faction.SponsorClan ? 0.5f : 1f;
                switch (plot.GetEvidence(clan))
                {
                    case EvidenceLevel.None:
                        clues.Add((PlotClueKind.Suspicion, clan, 2f * caution));
                        clues.Add((PlotClueKind.Proof, clan, 0.75f * caution));
                        break;
                    case EvidenceLevel.Suspected:
                        clues.Add((PlotClueKind.Proof, clan, 3f * caution));
                        break;
                }
            }

            // The first clue names someone, as a plot without a suspect gives the player nothing to act on.
            if (!plot.Discovered)
                return clues;

            if (!plot.DemandKnown)
                clues.Add((PlotClueKind.Demand, null, 2f));
            foreach (var suspect in plot.Suspects.Where(s => s.Evidence == EvidenceLevel.Suspected && !plot.IsMember(s.Clan)))
                clues.Add((PlotClueKind.Cleared, suspect.Clan, 1.5f));
            return clues;
        }

        private static (PlotClueKind Kind, Clan? Clan)? PickClue(List<(PlotClueKind Kind, Clan? Clan, float Weight)> clues)
        {
            if (clues.Count == 0)
                return null;

            var roll = MBRandom.RandomFloat * clues.Sum(c => c.Weight);
            foreach (var (kind, clan, weight) in clues)
            {
                roll -= weight;
                if (roll < 0f)
                    return (kind, clan);
            }
            var last = clues[clues.Count - 1];
            return (last.Kind, last.Clan);
        }

        /// <summary>
        /// Rumors sometimes name the wrong clan. The first clue is always true, so that acting on it is never a
        /// trap, and an informant knows better than to pass on rumors.
        /// </summary>
        private static Clan? GetClueTarget(SecretPlot plot, PlotClueKind kind, Clan? clan)
        {
            if (kind != PlotClueKind.Suspicion || !plot.Discovered || HasInformant(plot.Faction)
                || MBRandom.RandomFloat >= Settings.Instance!.PlotFalseLeadChance)
                return clan;

            var innocents = GetInnocentClans(plot).ToList();
            return innocents.Count > 0 ? innocents[MBRandom.RandomInt(innocents.Count)] : clan;
        }

        private static IEnumerable<Clan> GetInnocentClans(SecretPlot plot)
        {
            var kingdom = plot.Faction.ParentKingdom;
            return kingdom.Clans.Where(c => c != Clan.PlayerClan && c != kingdom.RulingClan && !c.IsEliminated && !c.IsMinorFaction
                && !c.IsUnderMercenaryService && !plot.IsMember(c) && plot.GetEvidence(c) == EvidenceLevel.None);
        }

        #endregion

        #region Effects on the plotters

        /// <summary>Only a ruler can call plotters to account, and only before they rise.</summary>
        public static bool CanPlayerAct(RebelFaction faction)
            => IsEnabled && Instance is not null && !faction.AtWar && Clan.PlayerClan == faction.ParentKingdom.RulingClan;

        /// <summary>
        /// A rebellion in the player's kingdom waits until the player has had some time to act on the first clue.
        /// </summary>
        public static bool CanRebel(RebelFaction faction)
            => !IsSecret(faction) || faction.ParentKingdom != Clan.PlayerClan.Kingdom
               || (Instance!.GetPlot(faction) is { Discovered: true } plot
                   && plot.DiscoveredOn.ElapsedDaysUntilNow >= Settings.Instance!.MinimumPlotWarningInDays);

        /// <summary>Takes a plotter out of the plot, on their word that they won't join another.</summary>
        public void Withdraw(Clan clan, RebelFaction faction, float pledgeDays)
        {
            LeaveFactionAction.Apply(clan, faction);
            GetPlot(faction)?.RemoveSuspect(clan);
            _pledges.RemoveAll(p => p.Clan == clan);
            _pledges.Add(new LoyaltyPledge(clan, pledgeDays));
        }

        public static bool IsPledgedLoyal(Clan clan)
            => IsEnabled && (Instance?._pledges.Any(p => p.Clan == clan && p.IsActive) ?? false);

        /// <summary>Informants serve the ruler who turned them, so they are of no use to a player who lost the throne.</summary>
        public static bool IsInformant(Clan clan, RebelFaction faction)
            => CanPlayerAct(faction) && faction.Clans.Contains(clan) && (Instance!.GetPlot(faction)?.GetSuspect(clan)?.IsInformant ?? false);

        public static bool HasInformant(RebelFaction faction) => faction.Clans.Any(c => IsInformant(c, faction));

        /// <summary>Informants stay with their ruler when the plot turns into a rebellion.</summary>
        /// <returns>The clans that left the faction.</returns>
        public static List<Clan> WithdrawInformants(RebelFaction faction)
        {
            var informants = faction.Clans.Where(c => IsInformant(c, faction)).ToList();
            foreach (var clan in informants)
                LeaveFactionAction.Apply(clan, faction);
            return informants;
        }

        #endregion

        #region Upkeep

        /// <returns>The names of the plots in the player's kingdom that the player knew of and that came to nothing.</returns>
        public List<TextObject> RemoveEndedPlots()
        {
            _pledges.RemoveAll(p => !p.IsActive);

            var ended = _plots.Where(p => p.Faction.AtWar || !RebelFactionManager.GetRebelFaction(p.Faction.ParentKingdom).Contains(p.Faction)).ToList();
            var names = ended.Where(p => p.Discovered && !p.Faction.AtWar && p.Faction.ParentKingdom == Clan.PlayerClan.Kingdom)
                .Select(p => GetKnownName(p.Faction)).ToList();
            _plots.RemoveAll(ended.Contains);
            return names;
        }

        /// <summary>
        /// Drops the evidence against proven plotters who left on their own. A clan that was only suspected stays a
        /// suspect, as the player has no way to tell.
        /// </summary>
        /// <returns>The clans that left a plot in the player's kingdom.</returns>
        public List<Clan> RemoveFormerMembers()
        {
            var former = new List<Clan>();
            foreach (var plot in _plots)
            {
                plot.RemoveEliminatedSuspects();
                foreach (var clan in plot.Suspects.Where(s => s.Evidence == EvidenceLevel.Proven && !plot.IsMember(s.Clan)).Select(s => s.Clan).ToList())
                {
                    plot.RemoveSuspect(clan);
                    if (plot.Faction.ParentKingdom == Clan.PlayerClan.Kingdom)
                        former.Add(clan);
                }
            }
            return former;
        }

        #endregion
    }
}
