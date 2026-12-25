namespace Diplomacy.CivilWar.Actions
{
    // Creating the rebel kingdom needs the game, so the rebellion only withdraws the informants and starts the war.
    internal static class StartRebellionAction
    {
        public static void Apply(Factions.RebelFaction faction)
        {
            Plots.SecretPlotManager.WithdrawInformants(faction);
            faction.AtWar = true;
        }
    }
}
