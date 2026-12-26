namespace Diplomacy.CivilWar.Plots
{
    /// <summary>What the player can show for believing that a clan is part of a secret plot.</summary>
    public enum EvidenceLevel
    {
        None,

        /// <summary>Hearsay. It can point at an innocent clan.</summary>
        Suspected,

        /// <summary>A letter or a confession. It is never wrong.</summary>
        Proven
    }
}
