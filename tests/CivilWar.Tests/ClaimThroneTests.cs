using Diplomacy;
using Diplomacy.CivilWar;
using Diplomacy.CivilWar.Actions;
using Diplomacy.CivilWar.Factions;
using Diplomacy.CivilWar.Plots;
using Diplomacy.CivilWar.Scoring;

using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Actions;
using TaleWorlds.CampaignSystem.CharacterDevelopment;
using TaleWorlds.CampaignSystem.Election;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Library;

using Xunit;

[assembly: CollectionBehavior(DisableTestParallelization = true)]

namespace CivilWar.Tests
{
    public sealed class ClaimThroneTests
    {
        private readonly Kingdom _kingdom = new() { Name = new("Vlandia") };
        private readonly Kingdom _rebels = new() { Name = new("Rebels") };
        private readonly Clan _ruler;
        private readonly Clan _loyalist;
        private readonly Clan _claimant;
        private readonly Clan _supporter;
        private readonly RebelFactionManager _manager = new();
        private readonly ClaimantSentenceManager _sentences = new();

        public ClaimThroneTests()
        {
            CampaignTime.NowDays = 1000;
            Settings.Instance = new();
            SecretPlotManager.Hidden.Clear();
            InformationManager.Inquiries.Clear();
            InformationManager.Messages.Clear();

            _ruler = NewClan("Ruler", castles: 2, towns: 1);
            _loyalist = NewClan("Loyalist", castles: 1);
            _claimant = NewClan("Claimant", castles: 2, towns: 1);
            _supporter = NewClan("Supporter", castles: 1);
            _kingdom.RulingClan = _ruler;
            // an outsider, so that no outcome is told from the player's side unless a test asks for it
            Clan.PlayerClan = new() { Name = new("Player"), Kingdom = new() };
            Hero.MainHero = Clan.PlayerClan.Leader;
        }

        private Clan NewClan(string name, int castles = 0, int towns = 0)
        {
            var clan = new Clan { Name = new(name), Kingdom = _kingdom, Influence = 1000, Tier = 5 };
            clan.Leader.Name = new(name + "'s Leader");
            for (var i = 0; i < castles + towns; i++)
                NewFief(clan, isTown: i >= castles, prosperity: 100 * (i + 1));
            _kingdom.Clans.Add(clan);
            return clan;
        }

        private static Town NewFief(Clan owner, bool isTown, float prosperity)
            => new(new() { IsTown = isTown, Name = new($"{owner.Name} {(isTown ? "Town" : "Castle")} {prosperity}") }) { Prosperity = prosperity, OwnerClan = owner };

        private T StartWar<T>(T faction) where T : RebelFaction
        {
            RebelFactionManager.RegisterRebelFaction(faction);
            faction.AddClan(_supporter);
            _rebels.RulingClan = _claimant;
            faction.StartRebellion(_rebels);
            foreach (var clan in faction.Clans)
            {
                _kingdom.Clans.Remove(clan);
                _rebels.Clans.Add(clan);
                clan.Kingdom = _rebels;
            }
            return faction;
        }

        private ClaimThroneFaction StartClaimWar() => StartWar(new ClaimThroneFaction(_claimant));

        private static string LastInquiry => InformationManager.Inquiries.Last().Text;

        private IEnumerable<KingSelectionKingdomDecision> KingElections => _kingdom.UnresolvedDecisions.OfType<KingSelectionKingdomDecision>();
        private SettlementClaimantDecision FiefVote => Assert.Single(_kingdom.UnresolvedDecisions.OfType<SettlementClaimantDecision>());

        [Fact]
        public void VictoryReunitesTheKingdomUnderTheClaimant()
        {
            var faction = StartClaimWar();

            faction.EnforceSuccess();

            Assert.Same(_claimant, _kingdom.RulingClan);
            Assert.Empty(KingElections);
            Assert.All(new[] { _ruler, _loyalist, _claimant, _supporter }, c => Assert.Same(_kingdom, c.Kingdom));
            Assert.True(_rebels.IsEliminated);
            Assert.Empty(RebelFactionManager.GetRebelFaction(_kingdom));
            Assert.Contains(_kingdom, _manager.LastCivilWar.Keys);
            Assert.Single(InformationManager.Inquiries);
            Assert.StartsWith("Vlandia has lost its civil war to the Claimant Rebels. Claimant's Leader has taken the throne from Ruler's Leader.", LastInquiry);
            Assert.DoesNotContain("{", LastInquiry);
        }

        [Fact]
        public void VictoryPaysTheSupportersAndCostsTheOldRuler()
        {
            var faction = StartClaimWar();

            faction.EnforceSuccess();

            Assert.Equal(1000, _claimant.Influence);
            Assert.Equal(1200, _supporter.Influence);
            Assert.Equal(500, _ruler.Influence);
            Assert.Equal(900, _loyalist.Influence);
            // 10 for fighting under the claimant, as in any civil war, and 10 for the crown
            Assert.Equal(20, _claimant.GetRelationWithClan(_supporter));
        }

        [Fact]
        public void ConqueredFiefsReturnToTheirOwnersAfterTheWar()
        {
            var faction = StartClaimWar();
            var conquered = _loyalist.Fiefs[0];
            conquered.OwnerClan = _supporter;

            faction.EnforceSuccess();

            Assert.Same(_loyalist, conquered.OwnerClan);
        }

        [Fact]
        public void DeposedRulerForfeitsTheirLeastValuableFief()
        {
            var fiefs = _ruler.Fiefs;
            fiefs[2].Prosperity = 1; // a town is worth more than any castle
            var faction = StartClaimWar();

            faction.EnforceSuccess();

            Assert.Equal(new[] { fiefs[1], fiefs[2] }, _ruler.Fiefs);
            Assert.Same(_claimant, fiefs[0].OwnerClan);
            Assert.Same(fiefs[0].Settlement, FiefVote.Settlement);
            Assert.Same(_ruler, FiefVote.Excluded);
            Assert.Contains($"Ruler forfeits {fiefs[0].Settlement.Name}.", LastInquiry);
        }

        [Fact]
        public void NobodyForfeitsTheirLastFief()
        {
            foreach (var fief in _ruler.Fiefs.Skip(1).Concat(_claimant.Fiefs.Skip(1)).ToList())
                fief.OwnerClan = null;
            var faction = StartClaimWar();

            faction.EnforceSuccess();

            Assert.Single(_ruler.Fiefs);
            Assert.Empty(_kingdom.UnresolvedDecisions);
            Assert.DoesNotContain("forfeits", LastInquiry);
        }

        [Fact]
        public void PendingElectionCannotTakeTheCrownFromTheClaimant()
        {
            var faction = StartClaimWar();
            _kingdom.AddDecision(new KingSelectionKingdomDecision(_loyalist));

            faction.EnforceSuccess();

            Assert.Same(_claimant, _kingdom.RulingClan);
            Assert.Empty(KingElections);
        }

        [Fact]
        public void TheClaimPassesToTheClaimantsHeir()
        {
            var faction = StartClaimWar();
            _claimant.Leader = new() { Name = new("Heir") };

            faction.EnforceSuccess();

            Assert.Same(_claimant, _kingdom.RulingClan);
            Assert.Contains("Heir has taken the throne", LastInquiry);
        }

        [Fact]
        public void VictoryWithoutTheClaimantLeadsToAnElection()
        {
            var faction = StartClaimWar();
            _claimant.IsEliminated = true;
            faction.RemoveClan(_claimant);
            Assert.Same(_supporter, faction.SponsorClan);

            faction.EnforceSuccess();

            Assert.Same(_ruler, _kingdom.RulingClan);
            Assert.Same(_ruler, Assert.Single(KingElections).Excluded);
            Assert.Empty(_kingdom.UnresolvedDecisions.OfType<SettlementClaimantDecision>());
            Assert.Equal(1500, _supporter.Influence);
            Assert.Contains("there is no claimant left", LastInquiry);
            Assert.DoesNotContain("{", LastInquiry);
        }

        [Fact]
        public void ClaimantWhoGaveUpTheRebelThroneIsNotCrowned()
        {
            var faction = StartClaimWar();
            faction.Abandon();

            faction.EnforceSuccess();

            Assert.Same(_ruler, _kingdom.RulingClan);
            Assert.Same(_ruler, Assert.Single(KingElections).Excluded);
            Assert.Contains("there is no claimant left", LastInquiry);
        }

        [Fact]
        public void GivingUpTheRebelThroneDoesNotSpareTheClaimantFromDefeat()
        {
            var faction = StartClaimWar();
            faction.Abandon();

            faction.EnforceFailure();
            _sentences.ArrestWanted();

            Assert.Equal(500, _claimant.Influence);
            Assert.Equal(2, _claimant.Fiefs.Count);
            Assert.True(_claimant.Leader.IsPrisoner);
        }

        [Fact]
        public void ClaimantWhoLeftTheRebelsIsNotCrowned()
        {
            var faction = StartClaimWar();
            faction.RemoveClan(_claimant);
            ChangeKingdomAction.ApplyByJoinToKingdom(_claimant, _kingdom);

            faction.EnforceSuccess();

            Assert.Same(_ruler, _kingdom.RulingClan);
            Assert.Single(KingElections);
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void ElectionIsHeldInTheParentKingdomAfterTheLeaderMovedAway(bool isClaim)
        {
            RebelFaction faction = isClaim ? StartClaimWar() : StartWar(new AbdicationFaction(_claimant));
            ChangeKingdomAction.ApplyByJoinToKingdom(_claimant, new());

            faction.EnforceSuccess();

            var election = Assert.Single(KingElections);
            Assert.Same(_kingdom, election.Kingdom);
            Assert.Same(_supporter, election.Proposer);
            Assert.Same(_ruler, election.Excluded);
        }

        [Fact]
        public void ElectionIsHeldEvenIfNoRebelIsLeftToAskForIt()
        {
            var faction = StartClaimWar();
            foreach (var clan in faction.Clans.ToList())
                ChangeKingdomAction.ApplyByJoinToKingdom(clan, new());

            faction.EnforceSuccess();

            Assert.Same(_kingdom, Assert.Single(KingElections).Kingdom);
        }

        [Fact]
        public void NewRulerOwesNothingToSupportersWhoMovedAway()
        {
            var faction = StartClaimWar();
            ChangeKingdomAction.ApplyByJoinToKingdom(_supporter, new());

            faction.EnforceSuccess();

            Assert.Same(_claimant, _kingdom.RulingClan);
            // only what fighting side by side is worth in any civil war
            Assert.Equal(10, _claimant.GetRelationWithClan(_supporter));
        }

        [Fact]
        public void DefeatedClaimantIsNotJailedInTheFiefTheyForfeited()
        {
            foreach (var fief in _ruler.Fiefs.ToList())
                fief.OwnerClan = null;
            var faction = StartClaimWar();

            faction.EnforceFailure();
            _sentences.ArrestWanted();

            Assert.Same(_ruler, FiefVote.Settlement.Town!.OwnerClan);
            Assert.False(_claimant.Leader.IsPrisoner);
            Assert.DoesNotContain("imprisoned", LastInquiry);
        }

        [Fact]
        public void DefeatCostsTheClaimantInfluenceAFiefAndTheirFreedom()
        {
            var fiefs = _claimant.Fiefs;
            var faction = StartClaimWar();

            faction.EnforceFailure();

            Assert.Same(_ruler, _kingdom.RulingClan);
            Assert.Same(_kingdom, _claimant.Kingdom);
            Assert.Equal(500, _claimant.Influence);
            Assert.Equal(900, _supporter.Influence);
            Assert.Equal(1500, _ruler.Influence);
            Assert.Equal(1100, _loyalist.Influence);
            Assert.Same(_ruler, fiefs[0].OwnerClan);
            Assert.Same(_claimant, FiefVote.Excluded);
            Assert.Equal("Vlandia has crushed the rebellion ravaging their kingdom. "
                + $"Claimant forfeits {fiefs[0].Settlement.Name}. Claimant's Leader is to be imprisoned for claiming the throne.", LastInquiry);

            // the game frees the prisoners of both sides when peace is made, so the arrest has to wait
            Assert.False(_claimant.Leader.IsPrisoner);
            _sentences.ArrestWanted();
            Assert.True(_claimant.Leader.IsPrisoner);
            Assert.False(_supporter.Leader.IsPrisoner);
        }

        [Fact]
        public void WhoeverReplacesALostClaimantIsNotPunishedForTheClaim()
        {
            NewFief(_supporter, isTown: false, prosperity: 10);
            var faction = StartClaimWar();
            _claimant.IsEliminated = true;
            faction.RemoveClan(_claimant);

            faction.EnforceFailure();
            _sentences.ArrestWanted();

            Assert.Equal(2, _supporter.Fiefs.Count);
            Assert.False(_supporter.Leader.IsPrisoner);
        }

        [Fact]
        public void TheClaimEndsWhenTheClaimantLeavesBeforeTheWar()
        {
            var faction = new ClaimThroneFaction(_claimant);
            RebelFactionManager.RegisterRebelFaction(faction);
            faction.AddClan(_supporter);
            faction.AddClan(_loyalist);

            faction.RemoveClan(_loyalist);
            Assert.Contains(faction, RebelFactionManager.GetRebelFaction(_kingdom));

            faction.RemoveClan(_claimant);
            Assert.Empty(RebelFactionManager.GetRebelFaction(_kingdom));
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void TheClaimIsSettledWhenTheClaimantComesToTheThroneInPeace(bool isHidden)
        {
            var faction = new ClaimThroneFaction(_claimant);
            RebelFactionManager.RegisterRebelFaction(faction);
            if (isHidden)
                SecretPlotManager.Hidden.Add(faction);
            _kingdom.RulingClan = _claimant;

            faction.DisbandBecauseClaimantRules();

            Assert.Empty(RebelFactionManager.GetRebelFaction(_kingdom));
            Assert.Equal(1000, _claimant.Influence);
            if (isHidden)
                Assert.Empty(InformationManager.Inquiries);
            else
                Assert.Equal("Claimant's Leader has come to the throne without a war. With their objective complete, the Claimant Rebels of Vlandia disbands.", LastInquiry);
        }

        [Fact]
        public void PlayerIsToldWhatTheyWon()
        {
            Clan.PlayerClan = _claimant;
            StartClaimWar().EnforceSuccess();

            Assert.EndsWith("As leader of the rebellion, you won the throne.", LastInquiry);
        }

        [Fact]
        public void PlayerIsToldWhatDefendingTheThroneEarned()
        {
            Clan.PlayerClan = _ruler;
            StartClaimWar().EnforceFailure();

            Assert.Contains("As leader of the loyalists, you gained 500 influence.", LastInquiry);
        }

        [Theory]
        [InlineData(4, 200, true)]
        [InlineData(4, 199, false)]
        [InlineData(3, 1000, false)]
        public void ClaimingTheThroneTakesStandingAndTwiceTheInfluence(int tier, float influence, bool canClaim)
        {
            _claimant.Tier = tier;
            _claimant.Influence = influence;

            Assert.Equal(canClaim, CreateFactionAction.CanApply(_claimant, RebelDemandType.ClaimThrone, out _));
            Assert.True(CreateFactionAction.CanApply(_claimant, RebelDemandType.Abdication, out _));
        }

        [Theory]
        [InlineData(RebelDemandType.ClaimThrone, 800)]
        [InlineData(RebelDemandType.Abdication, 900)]
        [InlineData(RebelDemandType.Secession, 900)]
        public void StartingAFactionIsPaidFor(RebelDemandType demand, float influenceLeft)
        {
            var faction = CreateFactionAction.Create(_claimant, demand);
            Assert.Equal(demand, faction.RebelDemandType);

            CreateFactionAction.Apply(faction);

            Assert.Equal(influenceLeft, _claimant.Influence);
            Assert.Same(faction, Assert.Single(RebelFactionManager.GetRebelFaction(_kingdom)));
        }

        [Fact]
        public void ClaimingTheThroneEndsSupportForRivalClaimsOnly()
        {
            var rival = new ClaimThroneFaction(_loyalist);
            var abdication = new AbdicationFaction(_supporter);
            foreach (var other in new RebelFaction[] { rival, abdication })
            {
                RebelFactionManager.RegisterRebelFaction(other);
                other.AddClan(_claimant);
            }

            RebelFactionManager.RegisterRebelFaction(new ClaimThroneFaction(_claimant));

            Assert.DoesNotContain(_claimant, rival.Clans);
            Assert.Contains(_claimant, abdication.Clans);
            Assert.Equal(3, RebelFactionManager.GetRebelFaction(_kingdom).Count());
        }

        [Theory]
        [InlineData(20, RebelDemandType.ClaimThrone)]
        [InlineData(-20, RebelDemandType.Secession)]
        public void PopularLordsClaimTheThroneAndUnpopularOnesSecede(int relation, RebelDemandType preferred)
        {
            foreach (var other in new[] { _loyalist, _supporter })
                ChangeRelationAction.ApplyRelationChangeBetweenHeroes(_claimant.Leader, other.Leader, relation);

            var scores = RebelFactionScoringModel.GetDemandScore(_claimant).ToDictionary(s => s.Key.RebelDemandType, s => s.Value.ResultNumber);

            Assert.Equal(relation, scores[RebelDemandType.ClaimThrone] - scores[RebelDemandType.Secession]);
            Assert.Equal(preferred, scores.Where(s => s.Key != RebelDemandType.Abdication).MaxBy(s => s.Value).Key);
        }

        [Theory]
        [InlineData(200, 2, RebelDemandType.ClaimThrone)]
        [InlineData(199, 2, RebelDemandType.Secession)]
        [InlineData(199, 0, RebelDemandType.Abdication)]
        [InlineData(99, 2, null)]
        public void LordWhoCannotAffordTheClaimSettlesForLess(float influence, int calculating, RebelDemandType? expected)
        {
            MakePopular(_claimant);
            // enough of a grudge to want every demand, and ambition decides between the cheaper ones
            ChangeRelationAction.ApplyRelationChangeBetweenHeroes(_claimant.Leader, _ruler.Leader, -100);
            _claimant.Leader.Traits[DefaultTraits.Calculating] = calculating;
            _claimant.Influence = influence;

            Assert.Equal(expected, CreateFactionAction.Choose(_claimant)?.RebelDemandType);
        }

        [Fact]
        public void ContentLordStartsNothing()
        {
            MakePopular(_claimant);
            ChangeRelationAction.ApplyRelationChangeBetweenHeroes(_claimant.Leader, _ruler.Leader, 100);

            Assert.Null(CreateFactionAction.Choose(_claimant));
        }

        private void MakePopular(Clan clan)
        {
            foreach (var other in new[] { _loyalist, _supporter })
                ChangeRelationAction.ApplyRelationChangeBetweenHeroes(clan.Leader, other.Leader, 20);
        }

        [Fact]
        public void PopularityLeavesOutTheRulerAndIsLimited()
        {
            ChangeRelationAction.ApplyRelationChangeBetweenHeroes(_claimant.Leader, _ruler.Leader, -100);
            foreach (var other in new[] { _loyalist, _supporter })
                ChangeRelationAction.ApplyRelationChangeBetweenHeroes(_claimant.Leader, other.Leader, 100);

            var score = RebelFactionScoringModel.GetDemandScore(_claimant, new ClaimThroneFaction(_claimant));

            Assert.Equal(30, score.Lines["Popularity Among the Clans"]);
        }

        [Fact]
        public void ClansDoNotFightForAClaimantTheyDislike()
        {
            var faction = new ClaimThroneFaction(_claimant);
            var neutral = RebelFactionScoringModel.GetDemandScore(_supporter, faction).ResultNumber;

            ChangeRelationAction.ApplyRelationChangeBetweenHeroes(_claimant.Leader, _supporter.Leader, -40);

            Assert.Equal(neutral - 40, RebelFactionScoringModel.GetDemandScore(_supporter, faction).ResultNumber);
        }

        [Fact]
        public void AbdicationKeepsItsOwnCostsAndPayoffs()
        {
            var won = StartWar(new AbdicationFaction(_claimant));

            won.EnforceSuccess();

            Assert.Same(_ruler, _kingdom.RulingClan);
            Assert.Same(_ruler, Assert.Single(KingElections).Excluded);
            Assert.Equal((1500, 1100, 500, 900), (_claimant.Influence, _supporter.Influence, _ruler.Influence, _loyalist.Influence));
            Assert.Equal(3, _ruler.Fiefs.Count);
        }

        [Fact]
        public void AFailedAbdicationCostsNoFiefAndNoFreedom()
        {
            var lost = StartWar(new AbdicationFaction(_claimant));

            lost.EnforceFailure();
            _sentences.ArrestWanted();

            Assert.Equal((500, 900, 1500, 1100), (_claimant.Influence, _supporter.Influence, _ruler.Influence, _loyalist.Influence));
            Assert.Equal(3, _claimant.Fiefs.Count);
            Assert.False(_claimant.Leader.IsPrisoner);
            Assert.Equal("Vlandia has crushed the rebellion ravaging their kingdom.", LastInquiry);
        }
    }
}