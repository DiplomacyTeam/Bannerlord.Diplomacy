using Diplomacy.CivilWar;

using TaleWorlds.CampaignSystem;

namespace Diplomacy.CampaignBehaviors
{
    internal sealed class ClaimantSentenceBehavior : CampaignBehaviorBase
    {
        private ClaimantSentenceManager _manager = new();

        public override void RegisterEvents()
        {
            CampaignEvents.HourlyTickEvent.AddNonSerializedListener(this, () => _manager.ArrestWanted());
            CampaignEvents.OnClanChangedKingdomEvent.AddNonSerializedListener(this, (clan, _, _, _, _) => _manager.Pardon(clan.Leader));
        }

        public override void SyncData(IDataStore dataStore)
        {
            dataStore.SyncData("_claimantSentenceManager", ref _manager);
            if (dataStore.IsLoading)
            {
                _manager ??= new();
                _manager.Sync();
            }
        }
    }
}