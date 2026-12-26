using Diplomacy.CivilWar;
using Diplomacy.PatchTools;

using System.Collections.Generic;

using TaleWorlds.CampaignSystem.CampaignBehaviors;

namespace Diplomacy.Patches
{
    internal sealed class PlayerCaptivityPatch : PatchClass<PlayerCaptivityPatch, PlayerCaptivityCampaignBehavior>
    {
        protected override IEnumerable<Patch> Prepare() => new Patch[]
        {
            new Prefix(nameof(KeepSentencedPlayerImprisoned), "CheckCaptivityChange"),
        };

        private static bool KeepSentencedPlayerImprisoned() => !ClaimantSentenceManager.IsPlayerServingSentence;
    }
}