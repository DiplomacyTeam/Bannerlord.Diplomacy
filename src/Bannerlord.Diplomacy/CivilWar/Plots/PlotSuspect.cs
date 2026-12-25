using TaleWorlds.CampaignSystem;
using TaleWorlds.SaveSystem;

namespace Diplomacy.CivilWar.Plots
{
    internal sealed class PlotSuspect
    {
        [SaveableField(1)] private readonly Clan _clan;
        [SaveableField(2)] private EvidenceLevel _evidence;
        [SaveableField(3)] private bool _isInformant;
        [SaveableField(4)] private CampaignTime _nextConfrontation;

        public Clan Clan => _clan;
        public EvidenceLevel Evidence => _evidence;
        public bool IsInformant => _isInformant;
        public float DaysUntilNextConfrontation => -_nextConfrontation.ElapsedDaysUntilNow;

        public PlotSuspect(Clan clan, EvidenceLevel evidence)
        {
            _clan = clan;
            _evidence = evidence;
            _nextConfrontation = CampaignTime.Zero;
        }

        /// <summary>Evidence only ever gets stronger. A clan that turns out to be innocent is removed instead.</summary>
        public void Strengthen(EvidenceLevel evidence)
        {
            if (evidence > _evidence)
                _evidence = evidence;
        }

        public void TurnInformant() => _isInformant = true;

        public void DelayConfrontation(float days) => _nextConfrontation = CampaignTime.DaysFromNow(days);
    }
}
