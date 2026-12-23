using HarmonyLib.BUTR.Extensions;

using Microsoft.Extensions.Logging;

using System.Linq;

using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Settlements;

namespace Diplomacy.CampaignBehaviors
{
    /// <summary>
    /// Keeps the mid-settlement of every kingdom and of every kingdom clan set.
    /// </summary>
    /// <remarks>
    /// Vanilla values a fief for a faction through <c>DefaultSettlementValueModel.GeographicalAdvantageForFaction</c>,
    /// which reads the faction's mid-settlement without a null check. For a clan, that value is a cache, recalculated
    /// only when the game loads or the clan gains or loses a fief. A clan without fiefs uses its home settlement instead, so
    /// a clan that had no home at the last recalculation keeps a null mid-settlement. Joining a kingdom gives it a
    /// home but leaves the cache null, and the next settlement claimant vote or corruption fief sale in that
    /// kingdom throws a NullReferenceException.
    /// <para>
    /// A kingdom without fiefs uses <see cref="Kingdom.InitialHomeSettlement"/>, which is set once, from the founding
    /// clan's home, and can be null too. Nothing shows while the kingdom holds a fief. Once it loses the last one, the
    /// next clan that considers defecting to it throws. Civil wars make landless kingdoms common, because a rebel
    /// kingdom is kept alive until its war ends.
    /// </para>
    /// </remarks>
    internal sealed class MidSettlementRepairBehavior : CampaignBehaviorBase
    {
        private delegate void SetInitialHomeSettlementDelegate(Kingdom instance, Settlement value);

        private static readonly SetInitialHomeSettlementDelegate? SetInitialHomeSettlement =
            AccessTools2.GetPropertySetterDelegate<SetInitialHomeSettlementDelegate>(typeof(Kingdom), nameof(Kingdom.InitialHomeSettlement));

        public override void RegisterEvents()
        {
            CampaignEvents.OnNewGameCreatedPartialFollowUpEndEvent.AddNonSerializedListener(this, _ => RepairAll());
            CampaignEvents.OnGameLoadFinishedEvent.AddNonSerializedListener(this, RepairAll);
            // Also raised for the founder of a new kingdom.
            CampaignEvents.OnClanChangedKingdomEvent.AddNonSerializedListener(this, (clan, _, newKingdom, _, _) =>
            {
                if (newKingdom is null)
                    return;

                EnsureMidSettlement(clan);
                EnsureHomeSettlement(newKingdom);
            });
        }

        public override void SyncData(IDataStore dataStore) { }

        private static void RepairAll()
        {
            foreach (var kingdom in Kingdom.All)
            {
                foreach (var clan in kingdom.Clans)
                    EnsureMidSettlement(clan);

                EnsureHomeSettlement(kingdom);
            }
        }

        /// <summary>
        /// Gives <paramref name="kingdom"/> a home settlement if it has none, so that it still has a mid-settlement
        /// after losing its last fief.
        /// </summary>
        private static void EnsureHomeSettlement(Kingdom kingdom)
        {
            if (kingdom.IsEliminated || kingdom.InitialHomeSettlement is not null)
                return;

            // The home only serves as the kingdom's position on the map. If neither the kingdom nor its clans have
            // one, a town of its culture is the closest match.
            var home = kingdom.FactionMidSettlement
                ?? kingdom.Clans.Select(clan => clan.FactionMidSettlement).FirstOrDefault(settlement => settlement is not null)
                ?? Town.AllTowns.OrderByDescending(town => town.Culture == kingdom.Culture).First().Settlement;

            SetInitialHomeSettlement?.Invoke(kingdom, home);
            kingdom.CalculateMidSettlement();
        }

        /// <summary>
        /// Recalculates <paramref name="clan"/>'s mid-settlement if it is missing, finding the clan a home
        /// settlement first when it has none.
        /// </summary>
        /// <returns><see langword="true"/> if fiefs can be valued for <paramref name="clan"/> afterwards.</returns>
        public static bool EnsureMidSettlement(Clan clan)
        {
            if (clan.IsEliminated || clan.FactionMidSettlement is not null)
                return true;

            if (clan.HomeSettlement is null)
                clan.ConsiderAndUpdateHomeSettlement();

            clan.CalculateMidSettlement();

            if (clan.FactionMidSettlement is not null)
                return true;

            LogFactory.Get<MidSettlementRepairBehavior>()
                .LogWarning($"{clan.Name} of {clan.Kingdom?.Name} has no settlement to value fiefs from.");
            return false;
        }
    }
}
