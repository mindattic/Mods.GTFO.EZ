using System.IO;
using System.Runtime.CompilerServices;
using GTFO.EZ.Core;
using NUnit.Framework;

namespace GTFO.EZ.Core.Tests;

// G.EZ-T149 (G.EZ-T124, G.EZ-T140): accurate turret counts - what a client knows of the host's pool,
// the lines every player sees, and a recalled turret coming back. Which turret goes down is
// TeamTurretPoolTests.cs (G.EZ-T120).
[TestFixture]
public class TurretCountTests
{
    // G.EZ-T124 (a): no word from the host is "unknown", never "0 bot turrets".
    [Test]
    public void PoolStatus_NothingYet_IsUnknown_ThenOffAfterTheGrace()
    {
        Assert.That(TurretCountRules.ClientPoolStatus(false, 999f, false, secondsInLevel: 0.5f), Is.EqualTo(HostPoolStatus.Unknown));
        Assert.That(TurretCountRules.ClientPoolStatus(false, 999f, false, TurretCountRules.NoHostPoolSeconds), Is.EqualTo(HostPoolStatus.Off), "a host without the pool (no GTFO.EZ, older build)");
    }

    [Test]
    public void PoolStatus_Fresh_IsLive_Stale_IsUnknown_LongGone_IsOff()
    {
        Assert.That(TurretCountRules.ClientPoolStatus(true, 0.5f, true, 60f), Is.EqualTo(HostPoolStatus.Live));
        Assert.That(TurretCountRules.ClientPoolStatus(true, TurretCountRules.HostStateFreshSeconds, true, 60f), Is.EqualTo(HostPoolStatus.Unknown));
        Assert.That(TurretCountRules.ClientPoolStatus(true, TurretCountRules.NoHostPoolSeconds, true, 60f), Is.EqualTo(HostPoolStatus.Off));
    }

    [Test]
    public void PoolStatus_HostSaysOff_IsOff() =>
        Assert.That(TurretCountRules.ClientPoolStatus(true, 0.1f, false, 1f), Is.EqualTo(HostPoolStatus.Off));

    [Test]
    public void Refused_SaysWhy()
    {
        Assert.That(TeamTurretMessages.Refused(TurretPlaceResult.Taken, "Woods's turret", 5f), Is.EqualTo("Someone else got Woods's turret first"));
        Assert.That(TeamTurretMessages.Refused(TurretPlaceResult.Failed, "Woods's turret", 5f), Is.EqualTo("Woods's turret couldn't be placed - out of the pool for 5 s"));
        Assert.That(TeamTurretMessages.Refused(TurretPlaceResult.Disabled, "Woods's turret", 5f), Does.Contain("switched off"));
    }

    // (d) the team-wide lines.
    [Test]
    public void TeamMessages_SayWhoAndHowManyLeft()
    {
        Assert.That(TeamTurretMessages.Placed("Erin", "Woods's turret", 2), Is.EqualTo("Erin placed Woods's turret - 2 bot turrets left"));
        Assert.That(TeamTurretMessages.Placed("Erin", "Woods's turret", 1), Does.EndWith("1 bot turret left"));
        Assert.That(TeamTurretMessages.Placed("Erin", "Woods's turret", 0), Does.EndWith("no bot turrets left"));
        Assert.That(TeamTurretMessages.Recalled("Ryan", 2, true, 3), Is.EqualTo("Ryan recalled 2 bot turrets and their own - 3 bot turrets left"));
        Assert.That(TeamTurretMessages.Recalled("You", 0, true, 0, actorIsYou: true), Is.EqualTo("You recalled your own turret - no bot turrets left"));
        Assert.That(TeamTurretMessages.Unknown, Is.EqualTo("Team turret pool unavailable (host)"));
    }

    // (e) a recalled bot turret comes back into the pool - but never while it's still standing.
    [Test]
    public void ClearDeployedAfterRecall_OnlyWhenTheTurretIsGone()
    {
        Assert.That(TurretCountRules.ClearDeployedAfterRecall(true, false, TurretCountRules.RecallVerifySeconds), Is.True);
        Assert.That(TurretCountRules.ClearDeployedAfterRecall(true, true, 5f), Is.False, "still standing: clearing would allow a duplicate");
        Assert.That(TurretCountRules.ClearDeployedAfterRecall(true, false, 0.1f), Is.False, "too soon to tell");
        Assert.That(TurretCountRules.ClearDeployedAfterRecall(false, false, 5f), Is.False, "already back");
    }
}

// The shipped plugin source keeps the count checks wired in (the plugin can't load headless).
[TestFixture]
public class TurretCountWiringTests
{
    private static string SrcDir([CallerFilePath] string here = "") =>
        Path.GetFullPath(Path.Combine(Path.GetDirectoryName(here)!, "..", "..", "src", "GTFO.EZ"));

    [Test]
    public void Recall_ChecksTheBotIsBackInThePool() =>
        Assert.That(File.ReadAllText(Path.Combine(SrcDir(), "Patches", "TeamTurretCounts.cs")), Does.Contain("TurretCountRules.ClearDeployedAfterRecall("));
}
