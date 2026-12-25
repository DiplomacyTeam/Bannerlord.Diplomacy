using Diplomacy.CivilWar.Factions;

using System.Collections.Generic;
using System.Linq;

using TaleWorlds.CampaignSystem;
using TaleWorlds.SaveSystem;

namespace Diplomacy.CivilWar.Plots
{
    /// <summary>
    /// What the player knows about a rebel faction that is gathering support in secret. The faction itself stays
    /// the source of truth, so a suspect listed here isn't necessarily one of its members.
    /// </summary>
    internal sealed class SecretPlot
    {
        [SaveableField(1)] private readonly RebelFaction _faction;
        [SaveableField(2)] private List<PlotSuspect> _suspects;
        [SaveableField(3)] private bool _discovered;
        [SaveableField(4)] private CampaignTime _discoveredOn;
        [SaveableField(5)] private bool _demandKnown;
        [SaveableField(6)] private bool _exposed;
        [SaveableField(7)] private CampaignTime _alertedUntil;

        public RebelFaction Faction => _faction;
        public IReadOnlyList<PlotSuspect> Suspects => _suspects;
        public bool Discovered => _discovered;
        public CampaignTime DiscoveredOn => _discoveredOn;
        public bool DemandKnown => _demandKnown;

        /// <summary>Whether nothing about the faction is secret anymore, including clans that join it later.</summary>
        public bool Exposed => _exposed;

        /// <summary>Plotters who know that they are being watched send fewer letters.</summary>
        public bool IsAlerted => _alertedUntil.ElapsedDaysUntilNow < 0f;

        public SecretPlot(RebelFaction faction)
        {
            _faction = faction;
            _suspects = new();
            _discoveredOn = CampaignTime.Zero;
            _alertedUntil = CampaignTime.Zero;
        }

        public void Sync() => _suspects ??= new();

        public PlotSuspect? GetSuspect(Clan clan) => _suspects.FirstOrDefault(s => s.Clan == clan);

        public EvidenceLevel GetEvidence(Clan clan) => GetSuspect(clan)?.Evidence ?? EvidenceLevel.None;

        public bool IsMember(Clan clan) => _faction.Clans.Contains(clan);

        public void Discover()
        {
            if (_discovered)
                return;
            _discovered = true;
            _discoveredOn = CampaignTime.Now;
        }

        public PlotSuspect AddEvidence(Clan clan, EvidenceLevel evidence)
        {
            if (GetSuspect(clan) is not { } suspect)
                _suspects.Add(suspect = new PlotSuspect(clan, evidence));
            suspect.Strengthen(evidence);
            return suspect;
        }

        public void RemoveSuspect(Clan clan) => _suspects.RemoveAll(s => s.Clan == clan);

        public void RemoveEliminatedSuspects() => _suspects.RemoveAll(s => s.Clan.IsEliminated);

        public void RevealDemand() => _demandKnown = true;

        public void Expose() => _exposed = true;

        public void Alert(float days) => _alertedUntil = CampaignTime.DaysFromNow(days);
    }
}
