using Diplomacy;
using Diplomacy.CivilWar.Actions;
using Diplomacy.CivilWar.Factions;
using Diplomacy.CivilWar.Plots;

using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.CharacterDevelopment;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Core;
using TaleWorlds.Library;

using Xunit;

namespace Recruitment.Tests
{
    public sealed class SecretPlotTests
    {
        private readonly Kingdom _kingdom = new() { Name = new("Vlandia") };
        private readonly Clan _player;
        private readonly Clan _leader;
        private readonly Clan _member;
        private readonly Clan _innocent;
        private readonly RebelFaction _plot;
        private readonly SecretPlotManager _manager = new();

        public SecretPlotTests()
        {
            CampaignTime.NowDays = 100;
            Settings.Instance = new();
            MBRandom.Next = () => 0f;
            InformationManager.Messages.Clear();
            InformationManager.Inquiries.Clear();

            _player = NewClan("Player");
            _player.Settlements.Add(new Settlement { Name = new("Sargot"), IsTown = true });
            _player.Leader.Gold = 1_000_000;
            Clan.PlayerClan = _player;
            Hero.MainHero = _player.Leader;
            _kingdom.RulingClan = _player;

            _leader = NewClan("Dey Meroc");
            _member = NewClan("Dey Tihr");
            _innocent = NewClan("Dey Cortain");
            _plot = NewFaction(_kingdom, _leader, _member);
        }

        private Clan NewClan(string name, Kingdom? kingdom = null)
        {
            var clan = new Clan { Name = new(name), Kingdom = kingdom ?? _kingdom, Influence = 100 };
            clan.Leader.Name = new("Head of " + name);
            clan.Kingdom.Clans.Add(clan);
            return clan;
        }

        private static RebelFaction NewFaction(Kingdom kingdom, Clan sponsor, params Clan[] members)
        {
            var faction = new RebelFaction { Name = new(sponsor.Name + " Conspiracy"), SponsorClan = sponsor, ParentKingdom = kingdom };
            faction.AddClan(sponsor);
            foreach (var member in members)
                faction.AddClan(member);
            kingdom.Factions.Add(faction);
            return faction;
        }

        private void MakeVassal() => _kingdom.RulingClan = NewClan("Dey Molarn");

        private void Know(Clan clan, EvidenceLevel evidence)
        {
            var plot = _manager.GetOrAddPlot(_plot);
            plot.AddEvidence(clan, evidence);
            plot.Discover();
        }

        private static void Roll(params float[] rolls)
        {
            var queue = new Queue<float>(rolls);
            MBRandom.Next = () => queue.Count > 0 ? queue.Dequeue() : 0f;
        }

        private static string AllNews()
            => string.Join("\n", InformationManager.Messages.Select(m => m.Information).Concat(InformationManager.Inquiries.Select(i => i.TitleText + i.Text)));

        #region Secrecy

        [Fact]
        public void PlotIsHiddenUntilTheFirstClue()
        {
            Assert.True(SecretPlotManager.IsHidden(_plot));
            _manager.RevealClue(_plot);
            Assert.False(SecretPlotManager.IsHidden(_plot));
            Assert.True(SecretPlotManager.IsSecret(_plot));
        }

        [Fact]
        public void ClansJoiningASecretPlotAreNotAnnounced()
        {
            JoinFactionAction.Apply(_innocent, _plot);
            Assert.Contains(_innocent, _plot.Clans);
            Assert.Empty(InformationManager.Messages);
        }

        [Fact]
        public void DisablingMakesEveryFactionPublicAgain()
        {
            Settings.Instance.EnableSecretPlots = false;
            Assert.False(SecretPlotManager.IsSecret(_plot));
            Assert.Equal(_plot.Name, SecretPlotManager.GetKnownName(_plot));
            Assert.True(SecretPlotManager.IsDemandKnown(_plot));
            Assert.Equal(_plot.Clans, SecretPlotManager.GetSuspects(_plot));
            Assert.True(SecretPlotManager.CanRebel(_plot));
            Assert.False(SecretPlotManager.CanPlayerAct(_plot));
            Assert.Null(_manager.TryInterceptLetter(_plot));
        }

        [Fact]
        public void DisablingEndsPledgesAndInformants()
        {
            Know(_member, EvidenceLevel.Proven);
            Assert.True(ConfrontPlotterAction.TryTurnInformant(_member, _plot));
            _manager.Withdraw(_leader, _plot, 60);
            Assert.True(SecretPlotManager.IsPledgedLoyal(_leader));
            Settings.Instance.EnableSecretPlots = false;
            Assert.False(SecretPlotManager.IsPledgedLoyal(_leader));
            Assert.False(SecretPlotManager.IsInformant(_member, _plot));
        }

        [Fact]
        public void FactionsFromBeforeSecretPlotsStayPublic()
        {
            _manager.Initialize(_kingdom.Factions);
            Assert.False(SecretPlotManager.IsSecret(_plot));
            Assert.True(SecretPlotManager.CanRebel(_plot));

            var later = NewFaction(_kingdom, _innocent);
            _manager.Initialize(_kingdom.Factions);
            Assert.True(SecretPlotManager.IsHidden(later));
        }

        [Fact]
        public void FactionsSeenWhileDisabledStayPublicWhenEnabledAgain()
        {
            Settings.Instance.EnableSecretPlots = false;
            _manager.ExposeAll(_kingdom.Factions);
            Settings.Instance.EnableSecretPlots = true;
            Assert.False(SecretPlotManager.IsSecret(_plot));
        }

        [Fact]
        public void MembersKnowEverything()
        {
            MakeVassal();
            _plot.AddClan(_player);
            Assert.False(SecretPlotManager.IsSecret(_plot));
        }

        [Fact]
        public void PlayerWhoLeavesRemembersThePlotters()
        {
            MakeVassal();
            _plot.AddClan(_player);
            LeaveFactionAction.Apply(_player, _plot);

            Assert.True(SecretPlotManager.IsSecret(_plot));
            Assert.Equal(new[] { _leader, _member }, SecretPlotManager.GetSuspects(_plot));
            Assert.True(SecretPlotManager.IsLeaderKnown(_plot));
            Assert.True(SecretPlotManager.IsDemandKnown(_plot));

            JoinFactionAction.Apply(_innocent, _plot);
            Assert.DoesNotContain(_innocent, SecretPlotManager.GetSuspects(_plot));
        }

        [Fact]
        public void NameStaysSecretUntilTheLeaderIsProven()
        {
            Know(_member, EvidenceLevel.Proven);
            Know(_leader, EvidenceLevel.Suspected);
            Assert.Equal("Secret Conspiracy", SecretPlotManager.GetKnownName(_plot).ToString());
            Know(_leader, EvidenceLevel.Proven);
            Assert.Equal("Dey Meroc Conspiracy", SecretPlotManager.GetKnownName(_plot).ToString());
        }

        [Fact]
        public void RecruitmentRefusalDoesNotGiveASecretPlotAway()
        {
            var ownFaction = NewFaction(_kingdom, _innocent);
            Assert.False(JoinFactionAction.CanApply(_leader, ownFaction, out var reason));
            Assert.DoesNotContain("Dey Meroc", reason!.ToString());
            _manager.Expose(_plot);
            Assert.False(JoinFactionAction.CanApply(_leader, ownFaction, out reason));
            Assert.Contains("Dey Meroc Conspiracy", reason!.ToString());
        }

        #endregion

        #region Clues

        [Theory]
        [InlineData(1)]
        [InlineData(2)]
        [InlineData(3)]
        [InlineData(4)]
        [InlineData(5)]
        public void FirstClueNamesAPlotterEvenIfEveryRumorIsFalse(int seed)
        {
            Settings.Instance.PlotFalseLeadChance = 1f;
            var random = new Random(seed);
            MBRandom.Next = random.NextSingle;
            var clue = _manager.RevealClue(_plot)!;
            Assert.True(clue.IsFirst);
            Assert.Contains(clue.Clan, _plot.Clans);
            Assert.Single(SecretPlotManager.GetSuspects(_plot));
        }

        [Fact]
        public void LaterRumorsCanNameTheInnocentButNeverThoseWhoCannotPlot()
        {
            MakeVassal();
            NewClan("Mercenaries").IsUnderMercenaryService = true;
            NewClan("Minor").IsMinorFaction = true;
            NewClan("Eliminated").IsEliminated = true;
            Settings.Instance.PlotFalseLeadChance = 1f;
            Know(_member, EvidenceLevel.Proven);

            // the first possible clue is a rumor about the leader
            Roll(0f, 0f, 0.99f);
            var clue = _manager.RevealClue(_plot)!;
            Assert.Equal(PlotClueKind.Suspicion, clue.Kind);
            Assert.Equal(_innocent, clue.Clan);
            Assert.Equal(EvidenceLevel.Suspected, SecretPlotManager.GetEvidence(_innocent, _plot));
        }

        [Fact]
        public void InformantsDoNotPassOnFalseRumors()
        {
            Settings.Instance.PlotFalseLeadChance = 1f;
            Know(_member, EvidenceLevel.Proven);
            Assert.True(ConfrontPlotterAction.TryTurnInformant(_member, _plot));
            var clue = _manager.RevealClue(_plot)!;
            Assert.Equal(PlotClueKind.Suspicion, clue.Kind);
            Assert.Equal(_leader, clue.Clan);
        }

        [Theory]
        [InlineData(1)]
        [InlineData(2)]
        [InlineData(3)]
        [InlineData(4)]
        [InlineData(5)]
        public void LettersEventuallyTellTheWholeTruth(int seed)
        {
            NewClan("Dey Jelind");
            NewClan("Dey Gunric");
            Settings.Instance.PlotFalseLeadChance = 0.5f;
            var random = new Random(seed);
            MBRandom.Next = random.NextSingle;

            var clues = 0;
            while (_manager.RevealClue(_plot) is { } clue)
            {
                Assert.True(clue.Kind != PlotClueKind.Proof || _plot.Clans.Contains(clue.Clan!));
                Assert.True(clue.Kind != PlotClueKind.Cleared || !_plot.Clans.Contains(clue.Clan!));
                Assert.True(++clues < 1000, "The plot never ran out of clues.");
            }

            Assert.True(SecretPlotManager.IsDemandKnown(_plot));
            Assert.Equal(_plot.Clans.ToHashSet(), SecretPlotManager.GetSuspects(_plot).ToHashSet());
            Assert.All(_plot.Clans, c => Assert.Equal(EvidenceLevel.Proven, SecretPlotManager.GetEvidence(c, _plot)));
        }

        [Theory]
        [InlineData(1, true, false, false, 0.08f)]
        [InlineData(5, true, false, false, 0.16f)]
        [InlineData(5, false, false, false, 0.08f)]
        [InlineData(5, true, true, false, 0.48f)]
        [InlineData(5, true, false, true, 0.08f)]
        [InlineData(100, true, true, false, 1f)]
        public void InterceptionChance(int members, bool isRuler, bool hasInformant, bool isAlerted, float expected)
            => Assert.Equal(expected, SecretPlotRules.GetInterceptionChance(0.08f, members, isRuler, hasInformant, isAlerted), 3);

        [Fact]
        public void CluesDoNotNameTheLeaderBeforeTheyAreKnown()
        {
            Know(_member, EvidenceLevel.Suspected);
            SecretPlotMessages.ShowClue(_plot, new PlotClue(PlotClueKind.Suspicion, _member, false));
            SecretPlotMessages.ShowClue(_plot, new PlotClue(PlotClueKind.Proof, _member, false));
            SecretPlotMessages.ShowClue(_plot, new PlotClue(PlotClueKind.Proof, _member, true));
            SecretPlotMessages.ShowClue(_plot, new PlotClue(PlotClueKind.Demand, null, false));
            SecretPlotMessages.ShowClue(_plot, new PlotClue(PlotClueKind.Cleared, _innocent, false));
            Assert.Equal(5, InformationManager.Messages.Count + InformationManager.Inquiries.Count);
            Assert.Contains("Dey Tihr", AllNews());
            Assert.DoesNotContain("Dey Meroc", AllNews());
        }

        #endregion

        #region Warning before a rebellion

        [Fact]
        public void PlotReadyToRiseAlwaysLeaksAClueFirst()
        {
            Settings.Instance.PlotLetterInterceptionChance = 0f;
            Assert.Null(_manager.TryInterceptLetter(_plot));

            _plot.HasCriticalSupport = true;
            Assert.False(SecretPlotManager.CanRebel(_plot));
            Assert.NotNull(_manager.TryInterceptLetter(_plot));
            Assert.False(SecretPlotManager.CanRebel(_plot));
            Assert.Null(_manager.TryInterceptLetter(_plot));

            CampaignTime.NowDays += 9;
            Assert.False(SecretPlotManager.CanRebel(_plot));
            CampaignTime.NowDays += 1;
            Assert.True(SecretPlotManager.CanRebel(_plot));
        }

        [Fact]
        public void PlotsInOtherKingdomsDoNotWaitForThePlayer()
        {
            var abroad = new Kingdom();
            abroad.RulingClan = NewClan("Foreign ruler", abroad);
            var foreignPlot = NewFaction(abroad, NewClan("Foreign clan", abroad));
            Assert.True(SecretPlotManager.IsHidden(foreignPlot));
            Assert.True(SecretPlotManager.CanRebel(foreignPlot));
        }

        #endregion

        #region Confronting plotters

        [Fact]
        public void OnlyTheRulerCanAct()
        {
            Assert.True(SecretPlotManager.CanPlayerAct(_plot));
            MakeVassal();
            Assert.False(SecretPlotManager.CanPlayerAct(_plot));
        }

        [Fact]
        public void ConfrontationReadsTheGuiltyAndTheInnocent()
        {
            Know(_member, EvidenceLevel.Suspected);
            Know(_innocent, EvidenceLevel.Suspected);
            Assert.Equal(ConfrontationResult.Confessed, ConfrontPlotterAction.Confront(_member, _plot));
            Assert.Equal(EvidenceLevel.Proven, SecretPlotManager.GetEvidence(_member, _plot));
            Assert.Equal(ConfrontationResult.Cleared, ConfrontPlotterAction.Confront(_innocent, _plot));
            Assert.Equal(EvidenceLevel.None, SecretPlotManager.GetEvidence(_innocent, _plot));
        }

        [Fact]
        public void DenialLooksTheSameFromTheGuiltyAndTheInnocent()
        {
            foreach (var clan in new[] { _innocent, _member })
            {
                MBRandom.Next = () => 0.99f;
                Know(clan, EvidenceLevel.Suspected);
                Assert.True(ConfrontPlotterAction.CanPress(clan, _plot, out _));
                Assert.Equal(ConfrontationResult.Denied, ConfrontPlotterAction.Confront(clan, _plot));
                Assert.Equal(EvidenceLevel.Suspected, SecretPlotManager.GetEvidence(clan, _plot));
                Assert.Equal(SecretPlotRules.ConfrontationRelation, clan.Leader.RelationWithPlayer);
                Assert.False(ConfrontPlotterAction.CanPress(clan, _plot, out var reason));
                Assert.Contains("7", reason.ToString());
            }
            CampaignTime.NowDays += 7;
            Assert.True(ConfrontPlotterAction.CanPress(_member, _plot, out _));
        }

        [Fact]
        public void OnlyRealPlottersAreAlertedByQuestions()
        {
            MBRandom.Next = () => 0.99f;
            Know(_innocent, EvidenceLevel.Suspected);
            ConfrontPlotterAction.Confront(_innocent, _plot);
            Assert.False(_manager.GetPlot(_plot)!.IsAlerted);
            Know(_member, EvidenceLevel.Suspected);
            ConfrontPlotterAction.Confront(_member, _plot);
            Assert.True(_manager.GetPlot(_plot)!.IsAlerted);
            CampaignTime.NowDays += SecretPlotRules.AlertedDays;
            Assert.False(_manager.GetPlot(_plot)!.IsAlerted);
        }

        [Fact]
        public void CharmAndTheSuspectsHonorHelpToSeeTheTruth()
        {
            var baseChance = ConfrontPlotterAction.GetTruthChance(_member);
            _player.Leader.Charm = 100;
            var withCharm = ConfrontPlotterAction.GetTruthChance(_member);
            _member.Leader.Traits[DefaultTraits.Honor] = 2;
            var withHonor = ConfrontPlotterAction.GetTruthChance(_member);
            Assert.Equal(0.35f, baseChance, 3);
            Assert.Equal(0.5f, withCharm, 3);
            Assert.Equal(0.7f, withHonor, 3);
        }

        [Fact]
        public void BoughtOffPlotterLeavesAndStaysOutOfPlots()
        {
            _member.Support = 200;
            Know(_member, EvidenceLevel.Proven);
            Assert.True(ConfrontPlotterAction.CanBuyOff(_member, _plot, out _));
            ConfrontPlotterAction.BuyOff(_member, _plot);

            Assert.Equal(30_000, _member.Leader.Gold);
            Assert.Equal(970_000, _player.Leader.Gold);
            Assert.DoesNotContain(_member, _plot.Clans);
            Assert.DoesNotContain(_member, SecretPlotManager.GetSuspects(_plot));
            Assert.False(JoinFactionAction.ShouldApply(_member, _plot));
            CampaignTime.NowDays += 60;
            Assert.True(JoinFactionAction.ShouldApply(_member, _plot));
        }

        [Fact]
        public void PlotLeadersCostTwiceAsMuch()
        {
            Assert.Equal(60_000, ConfrontPlotterAction.GetBuyOffCost(_leader, _plot));
            _player.Leader.Gold = 59_999;
            Assert.False(ConfrontPlotterAction.CanBuyOff(_leader, _plot, out var reason));
            Assert.False(reason.IsEmpty());
        }

        [Fact]
        public void PledgeEndsWithTheReign()
        {
            _member.Support = 200;
            _manager.Withdraw(_member, _plot, 60);
            Assert.False(JoinFactionAction.ShouldApply(_member, _plot));
            MakeVassal();
            Assert.True(JoinFactionAction.ShouldApply(_member, _plot));
        }

        [Fact]
        public void BlackmailIsFreeButResentedAndShorter()
        {
            Know(_member, EvidenceLevel.Proven);
            ConfrontPlotterAction.Blackmail(_member, _plot);
            Assert.Equal(1_000_000, _player.Leader.Gold);
            Assert.Equal(100 + SecretPlotRules.BlackmailInfluence, _player.Influence);
            Assert.Equal(SecretPlotRules.BlackmailRelation, _member.Leader.RelationWithPlayer);
            Assert.DoesNotContain(_member, _plot.Clans);
            CampaignTime.NowDays += 29;
            Assert.True(SecretPlotManager.IsPledgedLoyal(_member));
            CampaignTime.NowDays += 1;
            Assert.False(SecretPlotManager.IsPledgedLoyal(_member));
        }

        #endregion

        #region Informants

        [Fact]
        public void InformantStaysInThePlotButNotInTheRebellion()
        {
            Know(_member, EvidenceLevel.Proven);
            Assert.True(ConfrontPlotterAction.CanTurnInformant(_member, _plot, out _));
            Assert.True(ConfrontPlotterAction.TryTurnInformant(_member, _plot));
            Assert.Equal(0, _member.Support);
            Assert.True(JoinFactionAction.ShouldRemain(_member, _plot));

            Assert.Equal(new[] { _member }, SecretPlotManager.WithdrawInformants(_plot));
            Assert.Equal(new[] { _leader }, _plot.Clans);
        }

        [Fact]
        public void InformantIsNoUseToAPlayerWhoLostTheThrone()
        {
            Know(_member, EvidenceLevel.Proven);
            Assert.True(ConfrontPlotterAction.TryTurnInformant(_member, _plot));
            MakeVassal();
            Assert.False(SecretPlotManager.IsInformant(_member, _plot));
            Assert.Empty(SecretPlotManager.WithdrawInformants(_plot));
        }

        [Fact]
        public void PlotLeadersCannotBeTurned()
        {
            Know(_leader, EvidenceLevel.Proven);
            Assert.False(ConfrontPlotterAction.CanTurnInformant(_leader, _plot, out var reason));
            Assert.False(reason.IsEmpty());
        }

        [Fact]
        public void RefusalAlertsThePlottersAndTakesTime()
        {
            MBRandom.Next = () => 0.99f;
            Know(_member, EvidenceLevel.Proven);
            Assert.False(ConfrontPlotterAction.TryTurnInformant(_member, _plot));
            Assert.False(SecretPlotManager.IsInformant(_member, _plot));
            Assert.True(_manager.GetPlot(_plot)!.IsAlerted);
            Assert.False(ConfrontPlotterAction.CanTurnInformant(_member, _plot, out _));
        }

        [Fact]
        public void MembersOfPublicFactionsCanBeTurnedToo()
        {
            _manager.Initialize(_kingdom.Factions);
            Assert.Equal(EvidenceLevel.Proven, SecretPlotManager.GetEvidence(_member, _plot));
            Assert.True(ConfrontPlotterAction.TryTurnInformant(_member, _plot));
            Assert.True(SecretPlotManager.IsInformant(_member, _plot));
        }

        #endregion

        #region Arrests

        [Fact]
        public void ProvenPlotterIsJailedAndLeavesThePlot()
        {
            var party = new MobileParty { LeaderHero = _member.Leader };
            var army = new Army { LeaderParty = party };
            party.Army = army;
            _member.Leader.PartyBelongedTo = party;
            _member.Leader.GovernorOf = new();
            _innocent.Leader.Friends.Add(_member.Leader);
            Know(_member, EvidenceLevel.Proven);
            Assert.True(ArrestPlotterAction.CanApply(_member, out _));

            ArrestPlotterAction.Apply(_member, _plot);

            Assert.True(_member.Leader.IsPrisoner);
            Assert.Same(_player.Settlements[0].Party, _member.Leader.PartyBelongedToAsPrisoner);
            Assert.True(party.IsDisbanding);
            Assert.Null(party.Army);
            Assert.Null(_member.Leader.GovernorOf);
            Assert.Equal(new[] { _leader }, _plot.Clans);
            Assert.True(SecretPlotManager.IsPledgedLoyal(_member));
            Assert.False(_plot.AtWar);
            Assert.Equal(SecretPlotRules.ArrestRelation, _member.Leader.RelationWithPlayer);
            Assert.Equal(SecretPlotRules.ArrestFriendsRelation, _innocent.Leader.RelationWithPlayer);
            Assert.Equal(0, _leader.Leader.RelationWithPlayer);
            Assert.Single(InformationManager.Inquiries);
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void ArrestingTheProvenLeaderEndsThePlot(bool hasOtherMembers)
        {
            if (!hasOtherMembers)
                _plot.RemoveClan(_member);
            Know(_leader, EvidenceLevel.Proven);
            ArrestPlotterAction.Apply(_leader, _plot);
            Assert.Empty(_kingdom.Factions);
            Assert.False(_plot.AtWar);
            Assert.Null(_manager.GetPlot(_plot));
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void ArrestWithoutProofStartsTheRebellionWithSympathizers(bool isGuilty)
        {
            var sympathizer = NewClan("Dey Jelind");
            sympathizer.Support = 75;
            var loyalist = NewClan("Dey Gunric");
            loyalist.Support = 74;
            var pledged = NewClan("Dey Rothad");
            pledged.Support = 200;
            _manager.Withdraw(pledged, _plot, 60);
            var suspect = isGuilty ? _member : _innocent;
            Know(suspect, EvidenceLevel.Suspected);

            ArrestPlotterAction.Apply(suspect, _plot);

            Assert.True(_plot.AtWar);
            Assert.False(suspect.Leader.IsPrisoner);
            Assert.Contains(suspect, _plot.Clans);
            Assert.Contains(sympathizer, _plot.Clans);
            Assert.DoesNotContain(loyalist, _plot.Clans);
            Assert.DoesNotContain(pledged, _plot.Clans);
            Assert.DoesNotContain(_player, _plot.Clans);
            Assert.Equal(SecretPlotRules.FailedArrestRelation, suspect.Leader.RelationWithPlayer);
            Assert.Equal(SecretPlotRules.FailedArrestRealmRelation, loyalist.Leader.RelationWithPlayer);
        }

        [Theory]
        [InlineData("away")]
        [InlineData("battle")]
        [InlineData("siege camp")]
        [InlineData("besieged")]
        [InlineData("no dungeon")]
        public void ArrestIsRefusedWithAReason(string obstacle)
        {
            Assert.True(ArrestPlotterAction.CanApply(_member, out _));
            switch (obstacle)
            {
                case "away": _member.Leader.IsActive = false; break;
                case "battle": _member.Leader.PartyBelongedTo = new() { MapEvent = new() }; break;
                case "siege camp": _member.Leader.PartyBelongedTo = new() { SiegeEvent = new() }; break;
                case "besieged": _member.Leader.CurrentSettlement = new() { IsUnderSiege = true }; break;
                case "no dungeon": _player.Settlements.Clear(); break;
            }
            Assert.False(ArrestPlotterAction.CanApply(_member, out var reason));
            Assert.False(reason.IsEmpty());
        }

        #endregion

        #region Upkeep

        [Fact]
        public void EndedPlotIsForgottenAndReportedByItsKnownName()
        {
            Know(_member, EvidenceLevel.Suspected);
            Assert.Empty(_manager.RemoveEndedPlots());
            _kingdom.Factions.Remove(_plot);
            Assert.Equal("Secret Conspiracy", Assert.Single(_manager.RemoveEndedPlots()).ToString());
            Assert.Null(_manager.GetPlot(_plot));
        }

        [Fact]
        public void HiddenPlotEndsWithoutAWord()
        {
            _manager.GetOrAddPlot(_plot);
            _kingdom.Factions.Remove(_plot);
            Assert.Empty(_manager.RemoveEndedPlots());
            Assert.Null(_manager.GetPlot(_plot));
        }

        [Fact]
        public void PlayerHearsOfProvenPlottersWhoLeaveButNotOfSuspects()
        {
            var third = NewClan("Dey Jelind");
            _plot.AddClan(third);
            Know(_member, EvidenceLevel.Proven);
            Know(third, EvidenceLevel.Suspected);
            _plot.RemoveClan(_member);
            _plot.RemoveClan(third);

            Assert.Equal(EvidenceLevel.None, SecretPlotManager.GetEvidence(_member, _plot));
            Assert.Equal(new[] { _member }, _manager.RemoveFormerMembers());
            Assert.Equal(new[] { third }, SecretPlotManager.GetSuspects(_plot));
        }

        #endregion
    }
}
