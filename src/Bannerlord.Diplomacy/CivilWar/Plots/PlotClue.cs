using TaleWorlds.CampaignSystem;

namespace Diplomacy.CivilWar.Plots
{
    internal enum PlotClueKind
    {
        Suspicion,
        Proof,
        Demand,
        Cleared
    }

    /// <summary>A single discovery about a secret plot, ready to be told to the player.</summary>
    internal sealed class PlotClue
    {
        public PlotClueKind Kind { get; }

        /// <summary>The clan the clue is about. Null when the clue is about the plot's demand.</summary>
        public Clan? Clan { get; }

        /// <summary>Whether the player hadn't heard of the plot before.</summary>
        public bool IsFirst { get; }

        public PlotClue(PlotClueKind kind, Clan? clan, bool isFirst)
        {
            Kind = kind;
            Clan = clan;
            IsFirst = isFirst;
        }
    }
}
