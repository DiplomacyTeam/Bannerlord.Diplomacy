using Diplomacy.CivilWar;

using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Election;
using TaleWorlds.CampaignSystem.Encounters;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Library;

using Xunit;

namespace CivilWar.Tests
{
    public sealed class ClaimantSentenceTests
    {
        private readonly Kingdom _kingdom = new() { Name = new("Vlandia") };
        private readonly Clan _ruler;
        private readonly Clan _claimant;
        private readonly Settlement _dungeon;
        private readonly MobileParty _party;
        private readonly ClaimantSentenceManager _manager = new();

        public ClaimantSentenceTests()
        {
            CampaignTime.NowDays = 1000;
            InformationManager.Inquiries.Clear();
            InformationManager.Messages.Clear();
            Campaign.Current.CurrentMenuContext = null;
            PlayerEncounter.Current = null;

            _ruler = NewClan();
            _claimant = NewClan();
            _kingdom.RulingClan = _ruler;
            _dungeon = new() { IsTown = true, Name = new("Pravend") };
            _dungeon.Party.MapFaction = _kingdom;
            _ruler.Settlements.Add(_dungeon);
            _party = new() { LeaderHero = _claimant.Leader };
            _claimant.Leader.PartyBelongedTo = _party;

            Clan.PlayerClan = NewClan();
            Hero.MainHero = Clan.PlayerClan.Leader;
        }

        private Clan NewClan()
        {
            var clan = new Clan { Kingdom = _kingdom };
            _kingdom.Clans.Add(clan);
            return clan;
        }

        private void MakeClaimantThePlayer()
        {
            Clan.PlayerClan = _claimant;
            Hero.MainHero = _claimant.Leader;
        }

        [Fact]
        public void ClaimantIsTakenToTheRulersDungeon()
        {
            Assert.True(_manager.Sentence(_claimant.Leader));
            _manager.ArrestWanted();

            Assert.Same(_dungeon.Party, _claimant.Leader.PartyBelongedToAsPrisoner);
            Assert.True(_party.IsDisbanding);
            Assert.Equal("Leader has been imprisoned in Pravend for claiming the throne.", Assert.Single(InformationManager.Messages).Information);
        }

        [Fact]
        public void ClaimantIsArrestedOnlyOnce()
        {
            _manager.Sentence(_claimant.Leader);
            _manager.ArrestWanted();
            (_claimant.Leader.IsPrisoner, _claimant.Leader.IsActive) = (false, true);

            _manager.ArrestWanted();

            Assert.False(_claimant.Leader.IsPrisoner);
        }

        [Fact]
        public void RulerWithoutADungeonCannotImprisonAnyone()
        {
            _ruler.Settlements.Clear();

            Assert.False(_manager.Sentence(_claimant.Leader));
            _ruler.Settlements.Add(_dungeon);
            _manager.ArrestWanted();

            Assert.False(_claimant.Leader.IsPrisoner);
        }

        [Fact]
        public void ArrestWaitsUntilTheClaimantCanBeCaught()
        {
            _manager.Sentence(_claimant.Leader);
            AssertOutOfReach(() => _party.MapEvent = new(), () => _party.MapEvent = null);
            AssertOutOfReach(() => _party.IsCurrentlyAtSea = true, () => _party.IsCurrentlyAtSea = false);
            AssertOutOfReach(() => _claimant.Leader.IsActive = false, () => _claimant.Leader.IsActive = true);

            _manager.ArrestWanted();
            Assert.True(_claimant.Leader.IsPrisoner);
        }

        [Fact]
        public void PlayerIsNotArrestedInAMenuOrAnEncounter()
        {
            MakeClaimantThePlayer();
            _manager.Sentence(_claimant.Leader);
            AssertOutOfReach(() => Campaign.Current.CurrentMenuContext = new(), () => Campaign.Current.CurrentMenuContext = null);
            AssertOutOfReach(() => PlayerEncounter.Current = new(), () => PlayerEncounter.Current = null);

            _manager.ArrestWanted();
            Assert.True(_claimant.Leader.IsPrisoner);
        }

        private void AssertOutOfReach(Action hide, Action show)
        {
            hide();
            _manager.ArrestWanted();
            Assert.False(_claimant.Leader.IsPrisoner);
            show();
        }

        [Fact]
        public void TheHuntForTheClaimantEnds()
        {
            _manager.Sentence(_claimant.Leader);
            CampaignTime.NowDays += ClaimantSentenceManager.ArrestWindowInDays;

            _manager.ArrestWanted();

            Assert.False(_claimant.Leader.IsPrisoner);
        }

        [Fact]
        public void ClaimantIsOutOfReachAfterLeavingTheKingdom()
        {
            _manager.Sentence(_claimant.Leader);
            _claimant.Kingdom = null!;
            _manager.Pardon(_claimant.Leader);
            // coming back later doesn't revive the sentence
            _claimant.Kingdom = _kingdom;

            _manager.ArrestWanted();

            Assert.False(_claimant.Leader.IsPrisoner);
        }

        [Fact]
        public void ClaimantIsNotArrestedAfterComingToTheThrone()
        {
            _manager.Sentence(_claimant.Leader);
            _kingdom.RulingClan = _claimant;
            _claimant.Settlements.Add(_dungeon);

            _manager.ArrestWanted();

            Assert.False(_claimant.Leader.IsPrisoner);
        }

        [Fact]
        public void PlayerServesTheWholeSentenceAndKeepsTheirParty()
        {
            MakeClaimantThePlayer();
            _manager.Sentence(_claimant.Leader);
            Assert.False(ClaimantSentenceManager.IsPlayerServingSentence);

            _manager.ArrestWanted();

            Assert.True(ClaimantSentenceManager.IsPlayerServingSentence);
            Assert.False(_party.IsDisbanding);
            Assert.Contains("will spend 7 days in the dungeon of Pravend", Assert.Single(InformationManager.Inquiries).Text);

            CampaignTime.NowDays += ClaimantSentenceManager.PlayerSentenceInDays - 0.5f;
            Assert.True(ClaimantSentenceManager.IsPlayerServingSentence);
            CampaignTime.NowDays += 0.5f;
            Assert.False(ClaimantSentenceManager.IsPlayerServingSentence);
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void NobodyIsJailedInAFiefThatAwaitsItsOwner(bool isVoteCalled)
        {
            _dungeon.Town = new(_dungeon) { IsOwnerUnassigned = !isVoteCalled };
            if (isVoteCalled)
                _kingdom.AddDecision(new SettlementClaimantDecision(_ruler, _dungeon, null!, _claimant));
            Assert.False(_manager.Sentence(_claimant.Leader));

            var castle = new Settlement { Name = new("Castle") };
            _ruler.Settlements.Add(castle);
            Assert.True(_manager.Sentence(_claimant.Leader));
            _manager.ArrestWanted();

            // the town would come first otherwise
            Assert.Same(castle.Party, _claimant.Leader.PartyBelongedToAsPrisoner);
        }

        [Fact]
        public void PlayerIsNoLongerHeldForTheClaimAfterBeingElectedRuler()
        {
            MakeClaimantThePlayer();
            _manager.Sentence(_claimant.Leader);
            _manager.ArrestWanted();
            Assert.True(ClaimantSentenceManager.IsPlayerServingSentence);

            _kingdom.RulingClan = _claimant;

            Assert.False(ClaimantSentenceManager.IsPlayerServingSentence);
        }

        [Fact]
        public void PlayerIsNoLongerHeldForTheClaimWhenTheDungeonChangesHands()
        {
            MakeClaimantThePlayer();
            _manager.Sentence(_claimant.Leader);
            _manager.ArrestWanted();

            _dungeon.Party.MapFaction = new();

            Assert.False(ClaimantSentenceManager.IsPlayerServingSentence);
        }
    }
}