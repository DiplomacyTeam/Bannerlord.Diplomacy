using Diplomacy.CivilWar.Actions;
using Diplomacy.CivilWar.Plots;

using JetBrains.Annotations;

using System;
using System.Collections.Generic;
using System.Linq;

using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Actions;
using TaleWorlds.CampaignSystem.CharacterDevelopment;
using TaleWorlds.CampaignSystem.Election;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.Localization;
using TaleWorlds.SaveSystem;

namespace Diplomacy.CivilWar.Factions
{
    public abstract class RebelFaction
    {
        [SaveableProperty(1)]
        public Clan SponsorClan { get; private set; }

        [SaveableField(2)]
        [UsedImplicitly]
        private List<Clan> _participatingClans;

        [SaveableProperty(3)]
        [UsedImplicitly]
        public Kingdom ParentKingdom { get; private set; }

        [SaveableProperty(4)]
        public Kingdom? RebelKingdom { get; private set; }

        [SaveableProperty(5)]
        public bool AtWar { get; set; }

        [SaveableProperty(6)]
        [UsedImplicitly]
        public CampaignTime DateStarted { get; private set; }

        [SaveableProperty(7)]
        public TextObject Name { get; private set; }

        [SaveableProperty(8)]
        [UsedImplicitly]
        public Dictionary<Town, Clan> OriginalFiefOwners { get; private set; }

        public abstract RebelDemandType RebelDemandType { get; }

        public abstract bool ConsolidateOnSuccess { get; }

        public float FactionStrength
        {
            get { return _participatingClans.Select(c => c.CurrentTotalStrength).Sum(); }
        }

        public float LoyalistStrength => ParentKingdom.CurrentTotalStrength - FactionStrength;

        public float RequiredStrengthRatio
        {
            get
            {
                var valor = SponsorClan.Leader.GetTraitLevel(DefaultTraits.Valor) + Math.Abs(DefaultTraits.Valor.MinValue);
                var maxRequiredStrengthRatio = Settings.Instance!.RequiredFactionStrength;
                var minRequiredStrengthRatio = maxRequiredStrengthRatio - 0.15f;
                var ratio = maxRequiredStrengthRatio - (maxRequiredStrengthRatio - minRequiredStrengthRatio) / 4 * valor;
                return MBMath.ClampFloat(ratio, 0f, 1f);
            }
        }

        public float StrengthRatio => FactionStrength / ParentKingdom.CurrentTotalStrength;

        public bool HasCriticalSupport => StrengthRatio >= RequiredStrengthRatio;

        public MBReadOnlyList<Clan> Clans => new(_participatingClans);

        public abstract float LeaderInfluenceOnSuccess { get; }
        public abstract float MemberInfluenceOnSuccess { get; }
        public abstract float LeaderInfluenceOnFailure { get; }
        public abstract float MemberInfluenceOnFailure { get; }

        /// <summary>What the loyalists get for winning, which is as much as the rebels would unless they fight for different things.</summary>
        protected virtual float RulerInfluenceOnVictory => LeaderInfluenceOnSuccess;
        protected virtual float LoyalistInfluenceOnVictory => MemberInfluenceOnSuccess;

        public TextObject DemandDescription
        {
            get
            {
                TextObject desc;
                switch (RebelDemandType)
                {
                    case RebelDemandType.Secession:
                        desc = new TextObject("{=brEXAKDb}The rebels demand that their lands be allowed to secede from the kingdom.");
                        break;
                    case RebelDemandType.Abdication:
                        desc = new TextObject("{=8A6JPMWp}The rebels demand that {LEADER} abdicates their throne.").SetTextVariable("LEADER",
                            ParentKingdom.Leader?.Name ?? TextObject.GetEmpty());
                        break;
                    case RebelDemandType.ClaimThrone:
                        // Doesn't name the claimant, as an intercepted letter can reveal the demand before the leader is known.
                        desc = new TextObject("{=CTdemand}The rebels demand that {LEADER} gives up the throne to their own leader.").SetTextVariable("LEADER",
                            ParentKingdom.Leader?.Name ?? TextObject.GetEmpty());
                        break;
                    default:
                        desc = TextObject.GetEmpty();
                        break;
                }

                return desc;
            }
        }

        public TextObject StatusText =>
            AtWar
                ? new TextObject("{=ChzQncc0}Rebellion")
                : new TextObject("{=WUAv0u4U}Gathering Support");

        protected RebelFaction(Clan sponsorClan)
        {
            _participatingClans = new List<Clan>();
            SponsorClan = sponsorClan;
            _participatingClans.Add(SponsorClan);
            ParentKingdom = sponsorClan.Kingdom;
            DateStarted = CampaignTime.Now;
            Name = FactionNameGenerator.GenerateFactionName(SponsorClan);
            OriginalFiefOwners = new Dictionary<Town, Clan>();
        }

        public void StartRebellion(Kingdom rebelKingdom)
        {
            AtWar = true;
            RebelKingdom = rebelKingdom;
            foreach (var fief in ParentKingdom.Fiefs.Union(rebelKingdom.Fiefs)) OriginalFiefOwners[fief] = fief.OwnerClan;
        }

        public void Rename(TextObject name)
        {
            Name = name;
        }

        public void AddClan(Clan clan)
        {
            if (clan != null && !_participatingClans.Contains(clan))
                _participatingClans.Add(clan);
        }

        public virtual void RemoveClan(Clan clan)
        {
            if (_participatingClans.Contains(clan))
            {
                var remainingClanList = _participatingClans.Where(x => x != clan && !x.IsEliminated).ToList();
                if (remainingClanList.Count <= 0)
                {
                    RebelFactionManager.DestroyRebelFaction(this);
                    return;
                }

                if (clan == Clan.PlayerClan && !AtWar)
                    SecretPlotManager.Instance?.RememberMembers(this);

                if (clan == SponsorClan)
                {
                    SponsorClan = remainingClanList.GetRandomElementInefficiently();
                    Name = FactionNameGenerator.GenerateFactionName(SponsorClan);
                }

                _participatingClans.Remove(clan);
            }
        }

        protected abstract void ApplyDemand();

        /// <summary>Puts the throne of the parent kingdom to a vote that the deposed clan can't win.</summary>
        protected void ElectNewRuler(Clan? deposedClan)
        {
            // The game holds an election in the kingdom of the clan that proposes it, and the rebels' leader may have
            // left for another one during the war.
            var proposer = Clans.Prepend(SponsorClan).FirstOrDefault(c => !c.IsEliminated && c.Kingdom == ParentKingdom) ?? ParentKingdom.RulingClan;
            ParentKingdom.AddDecision(new KingSelectionKingdomDecision(proposer, deposedClan), true);
        }

        public virtual void EnforceFailure()
        {
            ApplyInfluenceAndReputationChanges(false);

            ConsolidateKingdomsAction.Apply(this);
            RebelFactionManager.DestroyRebelFaction(this);

            var outcome = new List<TextObject>
            {
                new TextObject("{=BVNGIAMM}{PARENT_KINGDOM} has crushed the rebellion ravaging their kingdom. {PLAYER_PARTICIPATION}")
                    .SetTextVariable("PARENT_KINGDOM", ParentKingdom.Name)
                    .SetTextVariable("PLAYER_PARTICIPATION", GetPlayerParticipationText(false))
            };
            outcome.AddRange(PunishDefeat());
            ShowInquiry(new TextObject("{=0WVHMfN8}A Rebellion Crumbles"), outcome);
        }

        /// <summary>Applies what a defeat costs beyond influence, once the rebels are back in their kingdom.</summary>
        /// <returns>What happened, to tell the player.</returns>
        protected virtual List<TextObject> PunishDefeat() => new();

        /// <summary>For a faction that got what it wanted without having to win a war for it.</summary>
        protected void DisbandBecauseDemandSatisfied(TextObject title, TextObject text)
        {
            var isHidden = SecretPlotManager.IsHidden(this);
            var knownName = SecretPlotManager.GetKnownName(this);

            ConsolidateKingdomsAction.Apply(this);
            RebelFactionManager.DestroyRebelFaction(this);
            // it got what it wanted, so it isn't reported as a plot that fell apart
            SecretPlotManager.Instance?.Forget(this);

            // the player never heard of a hidden plot, so there is nothing to tell
            if (isHidden)
                return;

            ShowInquiry(title, new[] { text.SetTextVariable("PARENT_KINGDOM", ParentKingdom.Name).SetTextVariable("REBELS", knownName) });
        }

        protected static void ShowInquiry(TextObject title, IEnumerable<TextObject> sentences)
        {
            InformationManager.ShowInquiry(
                new InquiryData(
                    title.ToString(),
                    string.Join(" ", sentences.Select(s => s.ToString().Trim()).Where(s => s.Length > 0)),
                    true,
                    false,
                    GameTexts.FindText("str_ok").ToString(),
                    null,
                    null,
                    null), true);
        }

        private void ApplyInfluenceAndReputationChanges(bool success)
        {
            ApplyInfluenceChanges(success);
            ApplyReputationChanges();
        }

        private void ApplyReputationChanges()
        {
            var loyalistCombinations = from clan in ParentKingdom.Clans
                                       from otherClan in ParentKingdom.Clans
                                       where clan.Id < otherClan.Id
                                       select Tuple.Create(clan, otherClan);

            var rebelCombinations = from clan in Clans
                                    from otherClan in Clans
                                    where clan.Id < otherClan.Id
                                    select Tuple.Create(clan, otherClan);

            var opposingCombinations = from clan in ParentKingdom.Clans
                                       from otherClan in Clans
                                       select Tuple.Create(clan, otherClan);

            foreach (Tuple<Clan, Clan> tuple in loyalistCombinations)
                ChangeRelationAction.ApplyRelationChangeBetweenHeroes(tuple.Item1.Leader, tuple.Item2.Leader,
                    tuple.Item1 == SponsorClan || tuple.Item2 == SponsorClan ? 10 : 5);

            foreach (var tuple in rebelCombinations)
                ChangeRelationAction.ApplyRelationChangeBetweenHeroes(tuple.Item1.Leader, tuple.Item2.Leader,
                    tuple.Item1 == SponsorClan || tuple.Item2 == SponsorClan ? 10 : 5);

            foreach (Tuple<Clan, Clan> tuple in opposingCombinations)
            {
                var hasSponsorClan = tuple.Item1 == SponsorClan || tuple.Item2 == SponsorClan;
                var hasRulerClan = tuple.Item1 == ParentKingdom.RulingClan || tuple.Item2 == ParentKingdom.RulingClan;
                int value;
                if (hasSponsorClan && hasRulerClan)
                    value = -20;
                else if (hasSponsorClan || hasSponsorClan) // TODO: maybe hasSponsorClan || hasRulerClan ?
                    value = -10;
                else
                    value = -5;

                ChangeRelationAction.ApplyRelationChangeBetweenHeroes(tuple.Item1.Leader, tuple.Item2.Leader, value);
            }
        }

        private void ApplyInfluenceChanges(bool success)
        {
            foreach (var clan in ParentKingdom.Clans)
                clan.Influence = clan == ParentKingdom.RulingClan
                    ? MBMath.ClampFloat(clan.Influence + (success ? LeaderInfluenceOnFailure : RulerInfluenceOnVictory), 0f, float.MaxValue)
                    : MBMath.ClampFloat(clan.Influence + (success ? MemberInfluenceOnFailure : LoyalistInfluenceOnVictory), 0f, float.MaxValue);

            foreach (var clan in Clans)
                clan.Influence = clan == SponsorClan
                    ? MBMath.ClampFloat(clan.Influence + (success ? LeaderInfluenceOnSuccess : LeaderInfluenceOnFailure), 0f, float.MaxValue)
                    : MBMath.ClampFloat(clan.Influence + (success ? MemberInfluenceOnSuccess : MemberInfluenceOnFailure), 0f, float.MaxValue);
        }

        public void EnforceSuccess()
        {
            ApplyInfluenceAndReputationChanges(true);
            ApplyDemand();
        }

        protected virtual TextObject LeaderSuccessText
            => new TextObject("{=BPcKHP0D}As leader of the rebellion, you gained {INFLUENCE} influence.").SetTextVariable("INFLUENCE",
                Math.Abs(LeaderInfluenceOnSuccess));

        protected TextObject GetPlayerParticipationText(bool success)
        {
            TextObject text;
            if (SponsorClan == Clan.PlayerClan)
                text = success
                    ? LeaderSuccessText
                    : new TextObject("{=UoMvwnTb}As leader of the rebellion, you lost {INFLUENCE} influence.").SetTextVariable("INFLUENCE",
                        Math.Abs(LeaderInfluenceOnFailure));
            else if (Clans.Contains(Clan.PlayerClan))
                text = success
                    ? new TextObject("{=QiX6m5cp}As a member of the rebellion, you gained {INFLUENCE} influence.").SetTextVariable("INFLUENCE",
                        Math.Abs(MemberInfluenceOnSuccess))
                    : new TextObject("{=yrz8GMUb}As a member of the rebellion, you lost {INFLUENCE} influence.").SetTextVariable("INFLUENCE",
                        Math.Abs(MemberInfluenceOnFailure));
            else if (ParentKingdom.RulingClan == Clan.PlayerClan)
                text = success
                    ? new TextObject("{=SNLviWvc}As leader of the loyalists, you lost {INFLUENCE} influence.").SetTextVariable("INFLUENCE",
                        Math.Abs(LeaderInfluenceOnFailure))
                    : new TextObject("{=2I1X5fAC}As leader of the loyalists, you gained {INFLUENCE} influence.").SetTextVariable("INFLUENCE",
                        Math.Abs(RulerInfluenceOnVictory));
            else if (ParentKingdom.Clans.Contains(Clan.PlayerClan))
                text = success
                    ? new TextObject("{=4FfA8RL4}As a member of the loyalists, you lost {INFLUENCE} influence.").SetTextVariable("INFLUENCE",
                        Math.Abs(MemberInfluenceOnFailure))
                    : new TextObject("{=uUu7DEDU}As a member of the loyalists, you gained {INFLUENCE} influence.").SetTextVariable("INFLUENCE",
                        Math.Abs(LoyalistInfluenceOnVictory));
            else
                text = TextObject.GetEmpty();
            return text;
        }
    }
}