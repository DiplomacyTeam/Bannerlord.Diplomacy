// Only the rules, records, membership checks and costs of factions, plots and claims to the throne are production code.
// These minimal campaign objects allow testing them without running Bannerlord's native engine.
namespace TaleWorlds.CampaignSystem
{
    public sealed class Hero
    {
        public static Hero MainHero { get; set; } = null!;
        public static Hero? OneToOneConversationHero { get; set; }
        public float RelationWithPlayer { get; set; }
        public float GetRelationWithPlayer() => RelationWithPlayer;
        public bool IsActive { get; set; } = true;
        public bool IsAlive { get; set; } = true;
        public bool IsPrisoner { get; set; }
        public Clan Clan { get; set; } = null!;
        public Kingdom? MapFaction => Clan?.Kingdom;
        public Dictionary<Hero, int> Relations { get; } = new();
        public TaleWorlds.Localization.TextObject Name { get; set; } = new("Leader");
        public int Gold { get; set; }
        public int Charm { get; set; }
        public Dictionary<CharacterDevelopment.TraitObject, int> Traits { get; } = new();
        public List<Hero> Friends { get; } = new();
        public Party.MobileParty? PartyBelongedTo { get; set; }
        public Party.PartyBase? PartyBelongedToAsPrisoner { get; set; }
        public Settlements.Settlement? CurrentSettlement { get; set; }
        public Settlements.Town? GovernorOf { get; set; }
        public int GetSkillValue(TaleWorlds.Core.SkillObject skill) => Charm;
        public int GetTraitLevel(CharacterDevelopment.TraitObject trait) => Traits.GetValueOrDefault(trait);
        public bool IsFriend(Hero other) => Friends.Contains(other);
    }

    public sealed class Clan
    {
        private static int _lastId;
        private Hero _leader = null!;
        public Clan() => Leader = new();
        public static Clan PlayerClan { get; set; } = null!;
        public static List<Clan> All { get; } = new();
        public int Id { get; } = ++_lastId;
        public TaleWorlds.Localization.TextObject Name { get; set; } = new("Clan");
        public Hero Leader
        {
            get => _leader;
            set
            {
                _leader = value;
                if (value is not null)
                    value.Clan = this;
            }
        }
        public Kingdom MapFaction => Kingdom;
        public float CurrentTotalStrength { get; set; } = 100;
        public List<Settlements.Town> Fiefs => Settlements.Where(s => s.Town is not null).Select(s => s.Town!).ToList();
        public int GetRelationWithClan(Clan other) => Leader.Relations.GetValueOrDefault(other.Leader);
        public Kingdom Kingdom { get; set; } = null!;
        public bool IsEliminated { get; set; }
        public bool IsUnderMercenaryService { get; set; }
        public bool IsMinorFaction { get; set; }
        public float Influence { get; set; }
        public float Support { get; set; }
        public int Tier { get; set; } = 3;
        public List<Settlements.Settlement> Settlements { get; } = new();
    }

    public sealed class Kingdom
    {
        public Clan RulingClan { get; set; } = null!;
        public bool IsEliminated { get; set; }
        public bool Rebel { get; set; }
        public TaleWorlds.Localization.TextObject Name { get; set; } = new("Kingdom");
        public Hero? Leader => RulingClan?.Leader;
        public List<Clan> Clans { get; } = new();
        public List<Diplomacy.CivilWar.Factions.RebelFaction> Factions { get; } = new();
        public float CurrentTotalStrength => Clans.Sum(c => c.CurrentTotalStrength);
        public List<Settlements.Town> Fiefs => Clans.SelectMany(c => c.Fiefs).ToList();
        public List<Election.KingdomDecision> UnresolvedDecisions { get; } = new();
        public void AddDecision(Election.KingdomDecision decision, bool ignoreInfluenceCost = false) => UnresolvedDecisions.Add(decision);
        public void RemoveDecision(Election.KingdomDecision decision) => UnresolvedDecisions.Remove(decision);
    }

    public sealed class Campaign
    {
        public static Campaign Current { get; } = new();
        public object? CurrentMenuContext { get; set; }
    }

    public readonly struct CampaignTime
    {
        public static float NowDays { get; set; }
        private readonly float _days;
        private CampaignTime(float days) => _days = days;
        public float ElapsedDaysUntilNow => NowDays - _days;
        public bool IsFuture => _days > NowDays;
        public static CampaignTime Zero => new(0);
        public static CampaignTime Now => new(NowDays);
        public static CampaignTime DaysFromNow(float days) => new(NowDays + days);
    }

    public sealed class CharacterObject { }
}

namespace TaleWorlds.CampaignSystem.Election
{
    using Settlements;

    // The game runs a decision in the kingdom its proposer belongs to, whichever kingdom it was added to.
    public abstract class KingdomDecision
    {
        public Clan Proposer { get; }
        public Kingdom Kingdom { get; }
        protected KingdomDecision(Clan proposerClan) => (Proposer, Kingdom) = (proposerClan, proposerClan.Kingdom);
    }

    public sealed class KingSelectionKingdomDecision : KingdomDecision
    {
        public Clan? Excluded { get; }
        public KingSelectionKingdomDecision(Clan proposerClan, Clan? clanToExclude = null) : base(proposerClan) => Excluded = clanToExclude;
    }

    public sealed class SettlementClaimantDecision : KingdomDecision
    {
        public Settlement Settlement { get; }
        public Clan Excluded { get; }
        public SettlementClaimantDecision(Clan proposerClan, Settlement settlement, Hero capturerHero, Clan clanToExclude) : base(proposerClan)
            => (Settlement, Excluded) = (settlement, clanToExclude);
    }
}

namespace TaleWorlds.CampaignSystem.Encounters
{
    public sealed class PlayerEncounter
    {
        public static PlayerEncounter? Current { get; set; }
    }
}
