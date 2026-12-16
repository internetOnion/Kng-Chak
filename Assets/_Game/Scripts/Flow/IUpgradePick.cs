namespace KngChak.Flow
{
    /// <summary>
    /// The upgrade pick between waves, as GameFlow sees it. The card screen (#77) implements it and registers
    /// itself with <see cref="GameFlow.UpgradePick"/>; with nothing registered, waves follow each other without a pick.
    /// GameFlow decides when; the pick decides what is offered, and calls <see cref="GameFlow.CompletePick"/> when done.
    /// </summary>
    public interface IUpgradePick
    {
        /// <summary>True if a pick follows this wave (waves up to the pool's LastPickAfterWave).</summary>
        bool PickAfter(int wave);

        /// <summary>Shows the cards. Returns false, showing nothing, when there is nothing to offer (every card maxed).</summary>
        bool Open(int wave);

        /// <summary>Hides the cards without a pick, e.g. when the run ends while they are up.</summary>
        void Close();

        /// <summary>Planet heal in percent instead of a pick when every card is maxed.</summary>
        int EmptyPoolHeal { get; }
    }
}
