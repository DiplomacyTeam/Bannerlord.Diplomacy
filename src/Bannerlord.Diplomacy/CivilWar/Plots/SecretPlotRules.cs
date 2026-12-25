using System;

using TaleWorlds.Library;

namespace Diplomacy.CivilWar.Plots
{
    /// <summary>The odds, prices and consequences of the secret plot mechanics.</summary>
    internal static class SecretPlotRules
    {
        public const float InformantDailyExposureChance = 0.01f;
        public const float InformantInterceptionFactor = 3f;
        public const float VassalInterceptionFactor = 0.5f;
        public const float AlertedInterceptionFactor = 0.5f;
        public const float AlertedDays = 15f;
        public const float ConfrontationCooldownDays = 7f;

        /// <summary>How far below the required support a clan can be and still rise when the ruler oversteps.</summary>
        public const float SympathyMargin = 25f;

        public const int BlackmailInfluence = 50;

        public const int ConfrontationRelation = -5;
        public const int BuyOffRelation = 10;
        public const int BlackmailRelation = -20;
        public const int RefusedInformantRelation = -5;
        public const int ExposedInformantRelation = -10;
        public const int ArrestRelation = -40;
        public const int ArrestFriendsRelation = -10;
        public const int FailedArrestRelation = -30;
        public const int FailedArrestRealmRelation = -5;

        /// <summary>Every plotter is one more person writing letters, so a plot gets harder to hide as it grows.</summary>
        public static float GetInterceptionChance(float baseChance, int members, bool isRuler, bool hasInformant, bool isAlerted)
        {
            var chance = baseChance * (1f + 0.25f * Math.Max(0, members - 1));
            if (!isRuler)
                chance *= VassalInterceptionFactor;
            if (hasInformant)
                chance *= InformantInterceptionFactor;
            if (isAlerted)
                chance *= AlertedInterceptionFactor;
            return MBMath.ClampFloat(chance, 0f, 1f);
        }

        /// <summary>The chance to see through a suspect. Honorable lords make poor liars.</summary>
        public static float GetTruthChance(int charm, int honor)
            => MBMath.ClampFloat(0.35f + charm * 0.0015f + honor * 0.1f, 0.05f, 0.95f);

        /// <summary>The chance that a caught plotter agrees to betray the others.</summary>
        public static float GetInformantChance(int calculating, int honor, float relation)
            => MBMath.ClampFloat(0.5f + calculating * 0.15f - honor * 0.15f + relation / 200f, 0.05f, 0.95f);

        public static int GetBuyOffCost(int costPerTier, int clanTier, bool leadsPlot)
            => costPerTier * Math.Max(1, clanTier) * (leadsPlot ? 2 : 1);
    }
}
