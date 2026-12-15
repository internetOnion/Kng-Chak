namespace KngChak.Data
{
    /// <summary>
    /// A named number that gameplay code reads and upgrades can change, such as flame reach.
    /// Unity saves enums in assets as numbers: only add new entries at the end with the next
    /// number, and never renumber or remove one, or upgrade assets will point at the wrong stat.
    /// </summary>
    public enum StatId
    {
        FlameReach = 0,
        FlameCone = 1,
        PrimeDuration = 2,
        SpearWindow = 3,
        ExtraBoostSegments = 4,
        ShockwaveRadius = 5,
        SlingshotCooldown = 6,
        SlingshotSpeed = 7,
        PerfectHeal = 8,
        ShieldCap = 9,
    }
}
