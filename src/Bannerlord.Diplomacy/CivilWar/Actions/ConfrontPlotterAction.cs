using Diplomacy.CivilWar.Factions;
using Diplomacy.CivilWar.Plots;

using System;

using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Actions;
using TaleWorlds.CampaignSystem.CharacterDevelopment;
using TaleWorlds.Core;
using TaleWorlds.Localization;

namespace Diplomacy.CivilWar.Actions
{
    internal enum ConfrontationResult
    {
        Confessed,
        Cleared,
        Denied
    }

    /// <summary>What a ruler can do about a suspected or proven plotter without resorting to force.</summary>
    internal static class ConfrontPlotterAction
    {
        /// <summary>Questioning a suspect and recruiting an informant share a cooldown, as both can fail.</summary>
        public static bool CanPress(Clan clan, RebelFaction faction, out TextObject reason)
        {
            reason = TextObject.GetEmpty();
            var days = SecretPlotManager.Instance?.GetPlot(faction)?.GetSuspect(clan)?.DaysUntilNextConfrontation ?? 0f;
            if (days <= 0f)
                return true;
            reason = new TextObject("{=SPcooldn}You have already pressed them on this. Give it {DAYS} more days.")
                .SetTextVariable("DAYS", (int) Math.Ceiling(days));
            return false;
        }

        public static float GetTruthChance(Clan clan)
            => SecretPlotRules.GetTruthChance(Hero.MainHero.GetSkillValue(DefaultSkills.Charm), clan.Leader.GetTraitLevel(DefaultTraits.Honor));

        public static ConfrontationResult Confront(Clan clan, RebelFaction faction)
        {
            var plot = SecretPlotManager.Instance!.GetOrAddPlot(faction);
            if (MBRandom.RandomFloat < GetTruthChance(clan))
            {
                if (plot.IsMember(clan))
                {
                    plot.AddEvidence(clan, EvidenceLevel.Proven);
                    return ConfrontationResult.Confessed;
                }
                plot.RemoveSuspect(clan);
                return ConfrontationResult.Cleared;
            }

            // Guilty and innocent clans take it the same way, so the outcome tells the player nothing.
            plot.GetSuspect(clan)?.DelayConfrontation(SecretPlotRules.ConfrontationCooldownDays);
            if (plot.IsMember(clan))
                plot.Alert(SecretPlotRules.AlertedDays);
            ChangeRelationAction.ApplyPlayerRelation(clan.Leader, SecretPlotRules.ConfrontationRelation);
            return ConfrontationResult.Denied;
        }

        public static int GetBuyOffCost(Clan clan, RebelFaction faction)
            => SecretPlotRules.GetBuyOffCost(Settings.Instance!.PlotterBuyOffCost, clan.Tier, faction.SponsorClan == clan);

        public static bool CanBuyOff(Clan clan, RebelFaction faction, out TextObject reason)
        {
            reason = TextObject.GetEmpty();
            if (Hero.MainHero.Gold >= GetBuyOffCost(clan, faction))
                return true;
            reason = new TextObject(StringConstants.NotEnoughGold);
            return false;
        }

        public static void BuyOff(Clan clan, RebelFaction faction)
        {
            GiveGoldAction.ApplyBetweenCharacters(Hero.MainHero, clan.Leader, GetBuyOffCost(clan, faction));
            ChangeRelationAction.ApplyPlayerRelation(clan.Leader, SecretPlotRules.BuyOffRelation);
            SecretPlotManager.Instance!.Withdraw(clan, faction, Settings.Instance!.PlotterLoyaltyPledgeInDays);
        }

        /// <summary>Costs nothing but goodwill, and fear doesn't last as long as gratitude.</summary>
        public static void Blackmail(Clan clan, RebelFaction faction)
        {
            ChangeClanInfluenceAction.Apply(Clan.PlayerClan, SecretPlotRules.BlackmailInfluence);
            ChangeRelationAction.ApplyPlayerRelation(clan.Leader, SecretPlotRules.BlackmailRelation);
            SecretPlotManager.Instance!.Withdraw(clan, faction, Settings.Instance!.PlotterLoyaltyPledgeInDays / 2f);
        }

        public static float GetInformantChance(Clan clan)
            => SecretPlotRules.GetInformantChance(clan.Leader.GetTraitLevel(DefaultTraits.Calculating),
                clan.Leader.GetTraitLevel(DefaultTraits.Honor), clan.Leader.GetRelationWithPlayer());

        public static bool CanTurnInformant(Clan clan, RebelFaction faction, out TextObject reason)
        {
            if (faction.SponsorClan == clan)
            {
                reason = new TextObject("{=SPinfLed}They lead the plot, and will not betray it from within.");
                return false;
            }
            if (faction.Clans.Count < 2)
            {
                reason = new TextObject("{=SPinfOne}There is nobody left to inform on.");
                return false;
            }
            return CanPress(clan, faction, out reason);
        }

        public static bool TryTurnInformant(Clan clan, RebelFaction faction)
        {
            var plot = SecretPlotManager.Instance!.GetOrAddPlot(faction);
            // Members of a public faction have no evidence on record yet.
            var suspect = plot.AddEvidence(clan, EvidenceLevel.Proven);
            if (MBRandom.RandomFloat < GetInformantChance(clan))
            {
                suspect.TurnInformant();
                return true;
            }

            suspect.DelayConfrontation(SecretPlotRules.ConfrontationCooldownDays);
            plot.Alert(SecretPlotRules.AlertedDays);
            ChangeRelationAction.ApplyPlayerRelation(clan.Leader, SecretPlotRules.RefusedInformantRelation);
            return false;
        }
    }
}
