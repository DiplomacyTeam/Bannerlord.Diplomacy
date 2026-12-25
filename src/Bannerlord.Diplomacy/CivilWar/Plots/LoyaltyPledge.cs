using TaleWorlds.CampaignSystem;
using TaleWorlds.SaveSystem;

namespace Diplomacy.CivilWar.Plots
{
    /// <summary>
    /// A former plotter's promise not to plot again. It is made to a ruler rather than to the kingdom, so it ends
    /// when the throne changes hands or the clan leaves.
    /// </summary>
    internal sealed class LoyaltyPledge
    {
        [SaveableField(1)] private readonly Clan _clan;
        [SaveableField(2)] private readonly Clan? _ruler;
        [SaveableField(3)] private readonly CampaignTime _until;

        public Clan Clan => _clan;

        public bool IsActive => _until.ElapsedDaysUntilNow < 0f && _ruler is not null && _clan.Kingdom?.RulingClan == _ruler;

        public LoyaltyPledge(Clan clan, float days)
        {
            _clan = clan;
            _ruler = clan.Kingdom?.RulingClan;
            _until = CampaignTime.DaysFromNow(days);
        }
    }
}
