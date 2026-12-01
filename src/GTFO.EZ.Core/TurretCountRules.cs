namespace GTFO.EZ.Core;

// G.EZ-T149 (G.EZ-T140, G.EZ-T124): accurate turret counts - what a client knows of the host's pool,
// when a recalled bot turret counts as back, and the lines every player's event log shows. Which
// turret goes down is TeamTurretPoolRules (G.EZ-T120).

/// <summary>G.EZ-T124: what a client knows about the host's pool, and when a recalled turret is back in it.</summary>
public static class TurretCountRules
{
    /// <summary>How long a client trusts the host's last pool broadcast (the host repeats it every second).</summary>
    public const float HostStateFreshSeconds = 3f;

    /// <summary>
    /// G.EZ-T124: with no pool broadcast from the host this long into the level (or this long since the
    /// last one), the host is taken not to run the pool (no GTFO.EZ, an older build, or it left) and
    /// you place your own like vanilla rather than hold it forever.
    /// </summary>
    public const float NoHostPoolSeconds = 10f;

    /// <summary>G.EZ-T124: how long after a Z recall the host checks the recalled turrets are really gone.</summary>
    public const float RecallVerifySeconds = 0.5f;

    /// <summary>
    /// G.EZ-T124: what a client knows about the host's pool. Never "0 bot turrets" just because nothing
    /// arrived: no broadcast yet, or a stale one, is <see cref="HostPoolStatus.Unknown"/> (your own is
    /// held, own-last); only an explicit "off" from the host, or nothing at all for
    /// <see cref="NoHostPoolSeconds"/>, is <see cref="HostPoolStatus.Off"/> (place your own).
    /// </summary>
    public static HostPoolStatus ClientPoolStatus(bool everReceived, float secondsSinceLastState, bool hostSaysEnabled, float secondsInLevel)
    {
        if (!everReceived) return secondsInLevel >= NoHostPoolSeconds ? HostPoolStatus.Off : HostPoolStatus.Unknown;
        if (!hostSaysEnabled) return HostPoolStatus.Off;
        if (secondsSinceLastState < HostStateFreshSeconds) return HostPoolStatus.Live;
        return secondsSinceLastState >= NoHostPoolSeconds ? HostPoolStatus.Off : HostPoolStatus.Unknown;
    }

    /// <summary>
    /// G.EZ-T124: after a Z recall, a bot whose backpack still says its sentry is down while no placed
    /// sentry of its is left in the level gets the flag cleared, so the turret is back in the pool.
    /// Never while the turret is still standing - that would let a second one go down.
    /// </summary>
    public static bool ClearDeployedAfterRecall(bool backpackSaysDeployed, bool turretStillInLevel, float secondsSinceRecall) =>
        backpackSaysDeployed && !turretStillInLevel && secondsSinceRecall >= RecallVerifySeconds;
}

/// <summary>G.EZ-T124: what a client knows about the host's team turret pool.</summary>
public enum HostPoolStatus
{
    /// <summary>No fresh broadcast (not yet, or stale): bot turrets may still be queued - hold your own.</summary>
    Unknown,
    /// <summary>A fresh broadcast with the pool on: the bot turrets it lists are the truth.</summary>
    Live,
    /// <summary>The host says its pool is off, or never sent one: no bot queue - your own places like vanilla.</summary>
    Off,
}

/// <summary>G.EZ-T124: the lines every player's event log shows for the team's turrets, so everyone's count agrees.</summary>
public static class TeamTurretMessages
{
    public static string Left(int botTurretsLeft) =>
        botTurretsLeft <= 0 ? "no bot turrets left" : $"{botTurretsLeft} bot turret{(botTurretsLeft == 1 ? "" : "s")} left";

    public static string Placed(string actor, string turret, int botTurretsLeft) =>
        $"{actor} placed {turret} - {Left(botTurretsLeft)}";

    public static string Recalled(string actor, int botTurrets, bool ownToo, int botTurretsLeft, bool actorIsYou = false)
    {
        var whose = actorIsYou ? "your" : "their";
        var what = botTurrets > 0
            ? $"{botTurrets} bot turret{(botTurrets == 1 ? "" : "s")}{(ownToo ? $" and {whose} own" : "")}"
            : $"{whose} own turret";
        return $"{actor} recalled {what} - {Left(botTurretsLeft)}";
    }

    public static string Failed(string turret, float seconds) =>
        $"{turret} couldn't be placed - out of the pool for {seconds:0} s";

    public static string Refused(TurretPlaceResult reason, string turret, float failedSeconds) => reason switch
    {
        TurretPlaceResult.Taken => $"Someone else got {turret} first",
        TurretPlaceResult.Disabled => "The host has the team turret pool switched off",
        _ => Failed(turret, failedSeconds),
    };

    public const string Unknown = "Team turret pool unavailable (host)";
    public const string HostOff = "Host isn't running the team turret pool - placing your own";
}
