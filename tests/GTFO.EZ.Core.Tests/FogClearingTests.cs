using System.IO;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using NUnit.Framework;

namespace GTFO.EZ.Core.Tests;

// G.EZ-T115: fog clearing ships off (levels dark again), and installs still on the old default are
// moved off once by the v6 migration. The plugin can't be loaded outside the game, so these read
// Plugin.cs directly. The migration is a row of the table Plugin hands to Shared's ConfigDefaults
// (G.EZ-T180).
[TestFixture]
public class FogClearingTests
{
    private static string Src(string relative, [CallerFilePath] string here = "") =>
        File.ReadAllText(Path.GetFullPath(Path.Combine(Path.GetDirectoryName(here)!, "..", "..", "src", "GTFO.EZ", relative)));

    [Test]
    public void FogClearing_DefaultsOff() =>
        Assert.That(Regex.IsMatch(Src("Plugin.cs"), @"""Fog Clearing Enabled"",\s*false"), Is.True);

    [Test]
    public void FogClearing_HasItsV6Migration() =>
        Assert.That(Regex.IsMatch(Src("Plugin.cs"), @"At\(\s*6\s*,\s*FogClearEnabled\s*,\s*true\s*\)"), Is.True);
}