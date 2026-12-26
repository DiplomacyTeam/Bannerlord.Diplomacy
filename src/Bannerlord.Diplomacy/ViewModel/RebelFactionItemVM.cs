using Diplomacy.CivilWar;
using Diplomacy.CivilWar.Actions;
using Diplomacy.CivilWar.Factions;
using Diplomacy.CivilWar.Plots;
using Diplomacy.CivilWar.Scoring;
using Diplomacy.Extensions;

using JetBrains.Annotations;

using System;
using System.Collections.Generic;
using System.Linq;

using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.GameState;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.Localization;

namespace Diplomacy.ViewModel
{
    public sealed class RebelFactionItemVM : TaleWorlds.Library.ViewModel
    {
        private static readonly TextObject _TJoinLabel = new("{=DZ6dpEn3}Join Faction");
        private static readonly TextObject _TLeaveLabel = new("{=uTCw0WiH}Leave Faction");
        private static readonly TextObject _TBOPLabel = new("{=1OUDq7Ul}Balance Of Power");
        private static readonly TextObject _TStartRebellionLabel = new("{=5q7TvMGL}Start Rebellion");
        private static readonly TextObject _TParticipantsText = new("{=VFwDRHc7}Participants");
        private readonly Action _onComplete;
        private readonly Action _refreshParent;
        private string _factionName = null!;
        private int _factionStrength;
        private int _loyalistStrength;
        private MBBindingList<RebelFactionParticipantVM> _participatingClans;
        private bool _shouldAllowJoin;
        private bool _shouldAllowStartRebellion;
        private bool _shouldShowLeave;
        private bool _shouldShowStartRebellion;
        private bool _shouldShowRecruitSupport;
        private bool _shouldShowRename;
        private bool _shouldShowSuspectActions;
        private RebelFactionParticipantVM _sponsorClan = null!;

        public RebelFaction RebelFaction { get; }

        [DataSourceProperty]
        public string JoinLabel { get; set; }

        [DataSourceProperty]
        public string LeaveLabel { get; set; }

        [DataSourceProperty]
        public string BOPLabel { get; }

        [DataSourceProperty]
        public string StartRebellionLabel { get; }
        [DataSourceProperty]
        public string Status { get; }

        [DataSourceProperty]
        public bool ShouldAllowJoin { get => _shouldAllowJoin; set => SetField(ref _shouldAllowJoin, value, nameof(ShouldAllowJoin)); }

        [DataSourceProperty]
        public bool ShouldShowLeave { get => _shouldShowLeave; set => SetField(ref _shouldShowLeave, value, nameof(ShouldShowLeave)); }

        [DataSourceProperty]
        public bool ShouldShowStartRebellion { get => _shouldShowStartRebellion; set => SetField(ref _shouldShowStartRebellion, value, nameof(ShouldShowStartRebellion)); }

        [DataSourceProperty]
        public bool ShouldAllowStartRebellion { get => _shouldAllowStartRebellion; set => SetField(ref _shouldAllowStartRebellion, value, nameof(ShouldAllowStartRebellion)); }

        [DataSourceProperty]
        public bool ShouldShowRecruitSupport { get => _shouldShowRecruitSupport; set => SetField(ref _shouldShowRecruitSupport, value, nameof(ShouldShowRecruitSupport)); }

        [DataSourceProperty]
        public string RecruitSupportLabel => new TextObject("{=FRrecBtn}Recruit Support").ToString();

        [DataSourceProperty]
        public bool ShouldShowRename { get => _shouldShowRename; set => SetField(ref _shouldShowRename, value, nameof(ShouldShowRename)); }

        [DataSourceProperty]
        public string RenameLabel => new TextObject("{=FNrenBtn}Rename Faction").ToString();

        [DataSourceProperty]
        public bool ShouldShowSuspectActions { get => _shouldShowSuspectActions; set => SetField(ref _shouldShowSuspectActions, value, nameof(ShouldShowSuspectActions)); }

        [DataSourceProperty]
        public string SuspectActionsLabel => SuspectInquiry.Title.ToString();

        [DataSourceProperty]
        public string ParticipantsText { get; set; }

        [DataSourceProperty]
        public string LeaderText { get; set; }
        [DataSourceProperty]
        public string FactionText { get; }
        [DataSourceProperty]
        public string KingdomText { get; }

        [DataSourceProperty]
        public string FactionName { get => _factionName; set => SetField(ref _factionName, value, nameof(FactionName)); }

        [DataSourceProperty]
        public int BreakingPointOffset { get; set; }

        [DataSourceProperty]
        public int FactionStrength { get => _factionStrength; set => SetField(ref _factionStrength, value, nameof(FactionStrength)); }

        [DataSourceProperty]
        public int LoyalistStrength { get => _loyalistStrength; set => SetField(ref _loyalistStrength, value, nameof(LoyalistStrength)); }

        [DataSourceProperty]
        public int TotalStrength { get; private set; }

        [DataSourceProperty]
        public bool ShouldShowBalanceOfPower { get; private set; }

        [DataSourceProperty]
        public bool ShouldShowMembership { get; private set; }

        [DataSourceProperty]
        public bool IsLeaderKnown { get; private set; }

        [DataSourceProperty]
        public string Demand { get; set; }

        [DataSourceProperty]
        public string StartDate { get; set; }

        [DataSourceProperty]
        public MBBindingList<RebelFactionParticipantVM> ParticipatingClans { get => _participatingClans; set => SetField(ref _participatingClans, value, nameof(ParticipatingClans)); }

        [DataSourceProperty]
        public RebelFactionParticipantVM SponsorClan { get => _sponsorClan; set => SetField(ref _sponsorClan, value, nameof(SponsorClan)); }

        public RebelFactionItemVM(RebelFaction rebelFaction, Action onComplete, Action refreshParent)
        {
            RebelFaction = rebelFaction;
            _onComplete = onComplete;

            _participatingClans = new MBBindingList<RebelFactionParticipantVM>();
            var isSecret = SecretPlotManager.IsSecret(RebelFaction);
            StartDate = isSecret && SecretPlotManager.Instance!.GetPlot(RebelFaction) is { } plot
                ? new TextObject("{=SPdiscov}First Heard Of: {CAMPAIGN_TIME}").SetTextVariable("CAMPAIGN_TIME", plot.DiscoveredOn.ToString()).ToString()
                : new TextObject("{=Ysrttgis}Start Date: {CAMPAIGN_TIME}").SetTextVariable("CAMPAIGN_TIME", RebelFaction.DateStarted.ToString()).ToString();
            Demand = new TextObject("{=o3w3jNzZ}Demand: {DEMAND_NAME}").SetTextVariable("DEMAND_NAME", SecretPlotManager.IsDemandKnown(RebelFaction)
                    ? RebelFaction.RebelDemandType.GetName()
                    : new TextObject("{=SPunkDem}Unknown").ToString())
                .ToString();
            Status = new TextObject("{=hbPiVQVK}Status: {STATUS}").SetTextVariable("STATUS", RebelFaction.StatusText).ToString();
            JoinLabel = _TJoinLabel.ToString();
            LeaveLabel = _TLeaveLabel.ToString();
            BOPLabel = _TBOPLabel.ToString();
            StartRebellionLabel = _TStartRebellionLabel.ToString();
            ParticipantsText = (isSecret ? new TextObject("{=SPsuspcs}Suspects") : _TParticipantsText).ToString();
            LeaderText = GameTexts.FindText("str_leader").ToString();
            FactionText = GameTexts.FindText("str_faction").ToString();
            KingdomText = GameTexts.FindText("str_kingdom").ToString();
            _refreshParent = refreshParent;
            RefreshValues();
        }

        public override void RefreshValues()
        {
            base.RefreshValues();
            ParticipatingClans.Clear();
            IsLeaderKnown = SecretPlotManager.IsLeaderKnown(RebelFaction);
            // The leader's panel is hidden while they are unknown, but its data source can't be missing.
            SponsorClan = new RebelFactionParticipantVM(RebelFaction.SponsorClan, RebelFaction, _onComplete);
            foreach (var clan in SecretPlotManager.GetSuspects(RebelFaction).Where(c => !IsLeaderKnown || c != RebelFaction.SponsorClan))
                ParticipatingClans.Add(new RebelFactionParticipantVM(clan, RebelFaction, _onComplete));

            ShouldAllowJoin = JoinFactionAction.CanApply(Clan.PlayerClan, RebelFaction, out _);

            ShouldShowLeave = RebelFaction.Clans.Contains(Hero.MainHero.Clan);
            FactionStrength = (int) Math.Round(RebelFaction.FactionStrength);
            LoyalistStrength = (int) Math.Round(RebelFaction.LoyalistStrength);
            TotalStrength = FactionStrength + LoyalistStrength;
            ShouldShowMembership = !RebelFaction.AtWar;
            ShouldShowBalanceOfPower = !RebelFaction.AtWar && !SecretPlotManager.IsSecret(RebelFaction);
            ShouldShowStartRebellion = RebelFaction.SponsorClan == Clan.PlayerClan;
            ShouldAllowStartRebellion = ShouldShowStartRebellion && FactionStrength > LoyalistStrength;
            ShouldShowRecruitSupport = Settings.Instance!.EnablePlayerFactionRecruitment
                                       && RebelFaction.SponsorClan == Clan.PlayerClan && Clan.PlayerClan.Leader == Hero.MainHero
                                       && !RebelFaction.ParentKingdom.GetRebelFactions().Any(f => f.AtWar);
            // Once the rebellion starts, the rebel kingdom has already taken its name from the faction.
            ShouldShowRename = RebelFaction.SponsorClan == Clan.PlayerClan && !RebelFaction.AtWar;
            ShouldShowSuspectActions = SecretPlotManager.CanPlayerAct(RebelFaction) && SecretPlotManager.GetSuspects(RebelFaction).Count > 0;
            FactionName = SecretPlotManager.GetKnownName(RebelFaction).ToString();

            var bopSize = 300;
            var offset = Convert.ToInt32((RebelFaction.RequiredStrengthRatio - 0.5f) * bopSize);
            BreakingPointOffset = offset;
        }

        [UsedImplicitly]
        public void OnJoin()
        {
            RebelFaction.AddClan(Clan.PlayerClan);
            // members know everything about their faction, so the whole entry changes
            _refreshParent();
        }

        [UsedImplicitly]
        public void OnLeave()
        {
            RebelFaction.RemoveClan(Clan.PlayerClan);
            _refreshParent();
        }

        [UsedImplicitly]
        public void OnRecruitSupport()
        {
            RefreshValues();
            if (!ShouldShowRecruitSupport
                || RebelFaction.ParentKingdom != Clan.PlayerClan.Kingdom)
                return;
            var candidates = new List<InquiryElement>();
            var scores = RebelFaction.ParentKingdom.Clans.Where(c => c != Clan.PlayerClan
                         && RecruitFactionSupportAction.CanRecruit(c, RebelFaction, out _))
                .Select(c => (Clan: c, Score: RebelFactionScoringModel.GetDemandScore(c, RebelFaction)))
                .Where(c => RecruitFactionSupportAction.CanSeekSupport(c.Score.ResultNumber, out _))
                .OrderByDescending(c => c.Score.ResultNumber);
            foreach (var candidate in scores)
            {
                var clan = candidate.Clan;
                var score = candidate.Score;
                var relation = clan.Leader.GetRelationWithPlayer();
                var relationEffect = FactionRecruitmentPersuasion.GetRelationshipEffect(relation,
                    Settings.Instance!.EnableFactionRecruitmentRelationshipEffect ? Settings.Instance!.FactionRecruitmentRelationshipEffect : 0);
                var hint = new TextObject("{=FRcanHint}Military strength: {STRENGTH}{newline}Support: {SCORE} / {REQUIRED}{newline}Relation with leader: {RELATION}{newline}Persuasion relationship modifier: up to {RELATION_EFFECT} percentage points{newline}{REASONS}")
                    .SetTextVariable("STRENGTH", (int) clan.CurrentTotalStrength)
                    .SetTextVariable("SCORE", (int) score.ResultNumber)
                    .SetTextVariable("REQUIRED", (int) RebelFactionScoringModel.RequiredScore)
                    .SetTextVariable("RELATION", (int) relation)
                    .SetTextVariable("RELATION_EFFECT", $"{relationEffect * 100f:+0.##;-0.##;0}")
                    .SetTextVariable("REASONS", string.Join(Environment.NewLine, score.GetLines().Select(l => $"{l.Item1}: {l.Item2:+0.##;-0.##;0}")));
                var label = new TextObject("{=FRcanName}{CLAN} - Support: {SCORE} / {REQUIRED}")
                    .SetTextVariable("CLAN", clan.Name).SetTextVariable("SCORE", (int) score.ResultNumber)
                    .SetTextVariable("REQUIRED", (int) RebelFactionScoringModel.RequiredScore);
                candidates.Add(new InquiryElement(clan.Leader, label.ToString(), null, true, hint.ToString()));
            }
            if (candidates.Count == 0)
            {
                InformationManager.ShowInquiry(new InquiryData(RecruitSupportLabel,
                    new TextObject("{=FRnoClans}No clans are available to recruit right now. Improve clan relations, build influence, or wait for recruitment cooldowns to expire.").ToString(), true, false,
                    GameTexts.FindText("str_ok").ToString(), null, null, null), true);
                return;
            }
            MBInformationManager.ShowMultiSelectionInquiry(new MultiSelectionInquiryData(
                RecruitSupportLabel,
                new TextObject("{=FRcanDesc}Choose a clan leader to approach. Speak to them about supporting your faction, in person or through Send Messenger on their encyclopedia page.").ToString(),
                candidates, true, 1, 1, new TextObject("{=FRviewLdr}View Clan Leader").ToString(),
                GameTexts.FindText("str_cancel").ToString(), selected =>
                {
                    if (selected.FirstOrDefault()?.Identifier is Hero hero)
                    {
                        Campaign.Current.EncyclopediaManager.GoToLink(hero.EncyclopediaLink);
                        _onComplete();
                    }
                }, null), true);
        }

        [UsedImplicitly]
        public void OnRename()
        {
            RefreshValues();
            if (!ShouldShowRename)
                return;
            FactionNameInquiry.ShowForFaction(RebelFaction.Name, name =>
            {
                RebelFaction.Rename(name);
                RefreshValues();
            });
        }

        [UsedImplicitly]
        public void OnDealWithSuspects()
        {
            RefreshValues();
            if (!ShouldShowSuspectActions)
                return;
            SuspectInquiry.Show(RebelFaction,
                leader =>
                {
                    Campaign.Current.EncyclopediaManager.GoToLink(leader.EncyclopediaLink);
                    _onComplete();
                },
                clan =>
                {
                    // An arrest can disband an army or start a civil war, which the kingdom screen isn't prepared for.
                    if (Game.Current.GameStateManager.ActiveState is KingdomState) Game.Current.GameStateManager.PopState();
                    ArrestPlotterAction.Apply(clan, RebelFaction);
                    _refreshParent();
                });
        }

        [UsedImplicitly]
        public void OnStartRebellion()
        {
            if (Game.Current.GameStateManager.ActiveState is KingdomState) Game.Current.GameStateManager.PopState();
            StartRebellionAction.Apply(RebelFaction);
            _refreshParent();
        }
    }
}