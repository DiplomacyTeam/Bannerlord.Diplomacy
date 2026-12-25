namespace TaleWorlds.CampaignSystem.Actions
{
    using Party;

    public static class ChangeRelationAction
    {
        public static void ApplyPlayerRelation(Hero gainedRelationWith, int relation, bool affectRelatives = true, bool showQuickNotification = true)
            => gainedRelationWith.RelationWithPlayer += relation;
    }

    public static class GiveGoldAction
    {
        public static void ApplyBetweenCharacters(Hero giver, Hero recipient, int amount, bool disableNotification = false)
        {
            giver.Gold -= amount;
            recipient.Gold += amount;
        }
    }

    public static class ChangeClanInfluenceAction
    {
        public static void Apply(Clan clan, float amount) => clan.Influence += amount;
    }

    public static class TakePrisonerAction
    {
        // The game leaves the party behind without a leader, which is what the arrest has to clean up.
        public static void Apply(PartyBase capturerParty, Hero prisonerCharacter)
        {
            if (prisonerCharacter.PartyBelongedTo?.LeaderHero == prisonerCharacter)
                prisonerCharacter.PartyBelongedTo.LeaderHero = null;
            prisonerCharacter.PartyBelongedTo = null;
            prisonerCharacter.PartyBelongedToAsPrisoner = capturerParty;
            prisonerCharacter.IsPrisoner = true;
            prisonerCharacter.IsActive = false;
        }
    }

    public static class DisbandPartyAction
    {
        public static void StartDisband(MobileParty disbandParty) => disbandParty.IsDisbanding = true;
    }

    public static class DisbandArmyAction
    {
        public static void ApplyByUnknownReason(Army army) => army.LeaderParty.Army = null;
    }

    public static class ChangeGovernorAction
    {
        public static void RemoveGovernorOf(Hero governor) => governor.GovernorOf = null;
    }
}
