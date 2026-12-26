using TaleWorlds.Localization;

namespace Diplomacy.CivilWar.Factions
{
    public enum RebelDemandType
    {
        Secession,
        Abdication,
        ClaimThrone
    }

    public static class RebelDemandStringHelper
    {
        public static string GetName(this RebelDemandType rebelDemandType)
        {
            string name;
            switch (rebelDemandType)
            {
                case RebelDemandType.Secession:
                    name = new TextObject("{=ZAfNviVS}Secession").ToString();
                    break;
                case RebelDemandType.Abdication:
                    name = new TextObject("{=wUspUo1y}Abdication").ToString();
                    break;
                case RebelDemandType.ClaimThrone:
                    name = new TextObject("{=CTdemNam}Claim the Throne").ToString();
                    break;
                default:
                    name = TextObject.GetEmpty().ToString();
                    break;
            }

            return name;
        }

        public static string GetHint(this RebelDemandType rebelDemandType)
        {
            string hint;
            switch (rebelDemandType)
            {
                case RebelDemandType.Secession:
                    hint = new TextObject(
                            "{=LF19GulH}Withdraw from the kingdom. Members of this faction will form a new kingdom. Only Tier 4 or higher clans may start a secession faction.")
                        .ToString();
                    break;
                case RebelDemandType.Abdication:
                    hint = new TextObject(
                        "{=GK1seKeJ}Force the leader of the kingdom to step down. An election will decide the new leader of the kingdom.").ToString();
                    break;
                case RebelDemandType.ClaimThrone:
                    hint = new TextObject(
                        "{=CTdemHnt}Put the leader of this faction on the throne, without an election. A defeated claimant is imprisoned, and the losing side's leader forfeits a fief unless it is their last. Only Tier 4 or higher clans may claim the throne.").ToString();
                    break;
                default:
                    hint = TextObject.GetEmpty().ToString();
                    break;
            }

            return hint;
        }
    }
}