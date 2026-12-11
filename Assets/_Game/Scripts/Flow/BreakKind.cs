namespace KngChak.Flow
{
    /// <summary>How the player broke a rock.</summary>
    public enum BreakKind
    {
        /// <summary>A ram on a rock that wasn't primed.</summary>
        Ram,
        /// <summary>A break on a rock the flame primed.</summary>
        PushBreak,
        /// <summary>A break during a slingshot dive. Not raised until #47 and #62.</summary>
        DiveBreak,
        /// <summary>A primed rock broken by a slingshot. Not raised until #47 and #62.</summary>
        Perfect
    }
}