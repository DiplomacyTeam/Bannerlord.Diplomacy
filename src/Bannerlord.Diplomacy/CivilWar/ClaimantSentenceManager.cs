using Diplomacy.CivilWar.Actions;

using System.Collections.Generic;
using System.Linq;

using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Encounters;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.Localization;
using TaleWorlds.SaveSystem;

namespace Diplomacy.CivilWar
{
    /// <summary>
    /// Imprisons claimants who lost their war for the throne. The game frees the prisoners of both sides when peace is
    /// made, and a claimant may be out of reach at that moment, so the arrest follows once they can be caught.
    /// </summary>
    internal sealed class ClaimantSentenceManager
    {
        internal const float ArrestWindowInDays = 10f;
        internal const float PlayerSentenceInDays = 7f;

        /// <summary>The claimants to arrest, and when the hunt for them ends.</summary>
        [SaveableField(1)] private Dictionary<Hero, CampaignTime> _wanted = new();
        [SaveableField(2)] private CampaignTime _playerReleasedOn = CampaignTime.Zero;

        public static ClaimantSentenceManager? Instance { get; private set; }

        public ClaimantSentenceManager() => Instance = this;

        public void Sync()
        {
            Instance = this;
            _wanted ??= new();
        }

        /// <summary>
        /// The game lets the player go as soon as their captors aren't at war with them, which a ruler never is with
        /// a vassal. It takes over again once the sentence is served, if the dungeon changes hands, or if the player
        /// is elected ruler in the meantime.
        /// </summary>
        public static bool IsPlayerServingSentence
            => Instance is { } manager && manager._playerReleasedOn.IsFuture && Hero.MainHero.IsPrisoner
               && Clan.PlayerClan.Kingdom?.RulingClan != Clan.PlayerClan
               && Hero.MainHero.PartyBelongedToAsPrisoner is { IsSettlement: true } captor && captor.MapFaction == Clan.PlayerClan.MapFaction;

        /// <returns>Whether there is a dungeon to put the claimant in.</returns>
        public bool Sentence(Hero claimant)
        {
            if (GetDungeon(claimant) is null)
                return false;
            _wanted[claimant] = CampaignTime.DaysFromNow(ArrestWindowInDays);
            return true;
        }

        /// <summary>A claimant who leaves the kingdom is out of its ruler's hands.</summary>
        public void Pardon(Hero? claimant)
        {
            if (claimant is not null)
                _wanted.Remove(claimant);
        }

        public void ArrestWanted()
        {
            foreach (var claimant in _wanted.Keys.ToList())
            {
                if (!IsStillWanted(claimant))
                {
                    _wanted.Remove(claimant);
                    continue;
                }
                if (!CanBeCaught(claimant) || GetDungeon(claimant) is not { } dungeon)
                    continue;

                _wanted.Remove(claimant);
                Arrest(claimant, dungeon);
            }
        }

        private bool IsStillWanted(Hero claimant)
            => claimant.IsAlive && _wanted[claimant].IsFuture
               && claimant.Clan?.Kingdom is { IsEliminated: false } kingdom && kingdom.RulingClan != claimant.Clan;

        private static bool CanBeCaught(Hero claimant)
            => claimant.IsActive && !ImprisonLordAction.IsFighting(claimant) && claimant.PartyBelongedTo is not { IsCurrentlyAtSea: true }
               // The captivity menu can't open while the player is in another one, or in the middle of an encounter.
               && (claimant != Hero.MainHero || (PlayerEncounter.Current is null && Campaign.Current.CurrentMenuContext is null));

        private static Settlement? GetDungeon(Hero claimant)
            => claimant.Clan?.Kingdom?.RulingClan is { } rulingClan && rulingClan != claimant.Clan ? ImprisonLordAction.GetDungeon(rulingClan) : null;

        private void Arrest(Hero claimant, Settlement dungeon)
        {
            var kingdom = claimant.Clan.Kingdom;
            ImprisonLordAction.Apply(claimant, dungeon);

            if (claimant == Hero.MainHero)
            {
                _playerReleasedOn = CampaignTime.DaysFromNow(PlayerSentenceInDays);
                InformationManager.ShowInquiry(new InquiryData(
                    new TextObject("{=CTjailTt}Imprisoned").ToString(),
                    new TextObject("{=CTjailTx}{RULER} has not forgotten your claim to the throne. You are seized on the road and will spend {DAYS} days in the dungeon of {DUNGEON}.")
                        .SetTextVariable("RULER", kingdom.Leader?.Name ?? kingdom.Name)
                        .SetTextVariable("DAYS", (int) PlayerSentenceInDays)
                        .SetTextVariable("DUNGEON", dungeon.Name).ToString(),
                    true, false, GameTexts.FindText("str_ok").ToString(), null, null, null), true);
            }
            else if (kingdom == Clan.PlayerClan.Kingdom)
            {
                InformationManager.DisplayMessage(new InformationMessage(
                    new TextObject("{=CTjailLg}{CLAIMANT} has been imprisoned in {DUNGEON} for claiming the throne.")
                        .SetTextVariable("CLAIMANT", claimant.Name)
                        .SetTextVariable("DUNGEON", dungeon.Name).ToString()));
            }
        }
    }
}