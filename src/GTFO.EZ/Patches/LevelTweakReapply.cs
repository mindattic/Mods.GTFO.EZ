using System;
using System.Collections.Generic;
using GameData;
using HarmonyLib;
using Player;

namespace GTFO.EZ.Patches;

/// <summary>
/// G.EZ-T125, G.EZ-T144: the host-sync side of the game-data tweaks (G.EZ-T182 moved it out of
/// GameDataTweaks, which keeps only the tuning). The first real tweak pass snapshots the vanilla
/// game-data and level fields; when the level settings change (a client joining a host with other
/// values, or leaving), <see cref="ReapplyLevelTweaks"/> puts them back and runs the tuning again with
/// the values wanted now, never over already-scaled values. The player block (the G.EZ-T109 witness)
/// is remembered again, so a later GameDataInit re-run is still recognized.
/// </summary>
internal static class LevelTweakReapply
{
    private static LevelBlockSnapshot? levelSnapshot;

    // G.EZ-T144: the same for the player, weapon, melee and fog datablocks (the game-data buffs).
    private static DataBlockSnapshot? buffSnapshot;

    internal static bool LevelSnapshotTaken => levelSnapshot != null;

    // The LevelSettings signature the level datablocks were last tweaked with.
    internal static ulong AppliedLevelSignature { get; private set; }

    internal static void CaptureGameData() => buffSnapshot = DataBlockSnapshot.Capture();

    internal static void CaptureLevel() => levelSnapshot = LevelBlockSnapshot.Capture();

    // The level categories, run with the signature of the settings they were run with recorded.
    internal static void ApplyLevelTweaks()
    {
        var signature = LevelSettings.EffectiveSignature();
        GameDataInit_Initialize_Patch.RunLevelCategories();
        AppliedLevelSignature = signature;
    }

    // Everything downstream of these blocks runs again too: GTFO.EZ.AbsurdItems' kit loot refills the
    // consumable tables (and sizes them from the expedition balance budget), then the all-disabled
    // tables are emptied - the same order as at GameDataInit.
    internal static void ReapplyLevelTweaks(string what)
    {
        if (levelSnapshot == null) return;
        try
        {
            levelSnapshot.Restore();
            buffSnapshot?.Restore();
        }
        catch (Exception e)
        {
            Plugin.Logger.LogError($"GTFO.EZ couldn't restore the vanilla datablocks - keeping the level tweaks as they are: {e}");
            AppliedLevelSignature = LevelSettings.EffectiveSignature(); // don't retry every second
            return;
        }
        GameDataInit_Initialize_Patch.RunBuffCategories();
        GameDataInit_Initialize_Patch.RunTweakCategory("re-apply guard", GameDataInit_Initialize_Patch.RememberApplied);
        ApplyLevelTweaks();
        GameDataInit_Initialize_Patch.RunTweakCategory("GTFO.EZ.AbsurdItems kit loot", RerunAbsurdItemsKitLoot);
        GameDataInit_EmptyDisabledLoot_Patch.Postfix();
        Plugin.Logger.LogInfo($"GTFO.EZ: level tweaks re-applied with {what}.");
    }

    private const string AbsurdItemsGuid = "MindAttic.GTFO.EZ.AbsurdItems";

    // AbsurdItems' kit-loot postfix (ConsumablesAreKits.Apply), found among GameDataInit.Initialize's
    // patches by owner and type - nothing to do when AbsurdItems isn't installed or has no such patch.
    private static void RerunAbsurdItemsKitLoot()
    {
        var info = Harmony.GetPatchInfo(AccessTools.Method(typeof(GameDataInit), nameof(GameDataInit.Initialize)));
        if (info == null) return;
        var ran = false;
        foreach (var patch in info.Postfixes)
        {
            if (patch.owner != AbsurdItemsGuid || patch.PatchMethod.DeclaringType?.Name != "ConsumablesAreKits") continue;
            if (patch.PatchMethod.GetParameters().Length != 0) continue;
            patch.PatchMethod.Invoke(null, null);
            ran = true;
        }
        if (!ran && MindAttic.GTFO.Shared.SharedOwner.IsActive(AbsurdItemsGuid))
            Plugin.Logger.LogWarning("GTFO.EZ couldn't find GTFO.EZ.AbsurdItems' kit loot to run again - this game's consumable tables may not match the host's.");
    }
}
// G.EZ-T144: the vanilla numbers of the datablocks the game-data buffs scale (the player block, every
// weapon and melee archetype, fog settings), captured right before the buffs run so they can be put
// back and applied again with the host's values. Every float, int, bool and stamina-cost property is
// kept, found by reflection, so a field the buffs start touching later is covered without a list.
internal sealed class DataBlockSnapshot
{
    private readonly List<Action> restore = new();

    internal static DataBlockSnapshot Capture()
    {
        var s = new DataBlockSnapshot();
        foreach (var block in GameDataBlockBase<PlayerDataBlock>.GetAllBlocks()) s.Keep(block);
        foreach (var block in GameDataBlockBase<ArchetypeDataBlock>.GetAllBlocks()) s.Keep(block);
        foreach (var block in GameDataBlockBase<MeleeArchetypeDataBlock>.GetAllBlocks()) s.Keep(block);
        foreach (var block in GameDataBlockBase<FogSettingsDataBlock>.GetAllBlocks()) s.Keep(block);
        Plugin.Logger.LogInfo($"GTFO.EZ: {s.restore.Count} vanilla game-data values kept for the host/client settings sync.");
        return s;
    }

    internal void Restore()
    {
        foreach (var action in restore) action();
    }

    private void Keep(object? block)
    {
        if (block == null) return;
        foreach (var property in block.GetType().GetProperties())
        {
            var type = property.PropertyType;
            if (!(type == typeof(float) || type == typeof(int) || type == typeof(bool) || type == typeof(PlayerStamina.ActionCost))) continue;
            if (!property.CanRead || !property.CanWrite || property.GetIndexParameters().Length != 0) continue;
            var value = property.GetValue(block);
            restore.Add(() => property.SetValue(block, value));
        }
    }
}

// G.EZ-T125: the vanilla values of every level datablock field the expedition balance, artifact and
// loot tweaks touch, captured right before they run, so they can be put back and the tweaks run again
// with other values (the host's) without compounding. Fields are named with nameof and read/written
// through the interop properties; lists (pack sizes, consumable tables) are copied element by element.
internal sealed class LevelBlockSnapshot
{
    private readonly List<Action> restore = new();

    internal static LevelBlockSnapshot Capture()
    {
        var s = new LevelBlockSnapshot();

        foreach (var block in GameDataBlockBase<ExpeditionBalanceDataBlock>.GetAllBlocks())
        {
            if (block == null) continue;
            s.Props(block,
                nameof(ExpeditionBalanceDataBlock.HealthPerZone), nameof(ExpeditionBalanceDataBlock.DisinfectionPerZone),
                nameof(ExpeditionBalanceDataBlock.WeaponAmmoPerZone), nameof(ExpeditionBalanceDataBlock.ToolAmmoPerZone),
                nameof(ExpeditionBalanceDataBlock.CommodityValuePerZone), nameof(ExpeditionBalanceDataBlock.ChanceToPutCommodityInResourceContainer),
                nameof(ExpeditionBalanceDataBlock.ChanceToPutArtifactInResourceContainer), nameof(ExpeditionBalanceDataBlock.ChanceToSpawnCommodityLargePack),
                nameof(ExpeditionBalanceDataBlock.ChanceToSpawnCommodityMediumPack), nameof(ExpeditionBalanceDataBlock.ChanceToReUseResourceContainer),
                nameof(ExpeditionBalanceDataBlock.MaxPacksPerResourceContainer), nameof(ExpeditionBalanceDataBlock.EmptyWeakResourceContainersPerZone),
                nameof(ExpeditionBalanceDataBlock.EmptySecureResourceContainersPerZone), nameof(ExpeditionBalanceDataBlock.LootPerZone),
                nameof(ExpeditionBalanceDataBlock.AirPerZone), nameof(ExpeditionBalanceDataBlock.AirPerZoneInNoAir),
                nameof(ExpeditionBalanceDataBlock.TerminalsPerZone), nameof(ExpeditionBalanceDataBlock.WeakResourceContainerWithPackChanceForLocked),
                nameof(ExpeditionBalanceDataBlock.EnemyPatrolGroupsPerZone), nameof(ExpeditionBalanceDataBlock.StaticEnemiesMaxPerZone),
                nameof(ExpeditionBalanceDataBlock.StaticEnemiesMaxSmallArea), nameof(ExpeditionBalanceDataBlock.StaticEnemiesMaxMediumArea),
                nameof(ExpeditionBalanceDataBlock.StaticEnemiesMaxLargeArea), nameof(ExpeditionBalanceDataBlock.StaticEnemiesMaxHugeArea),
                nameof(ExpeditionBalanceDataBlock.EnemyPopulationPerZone), nameof(ExpeditionBalanceDataBlock.VoxelCoverageAreaMultiplier),
                nameof(ExpeditionBalanceDataBlock.VoxelCoverageAreaScoringRandomMultiplier), nameof(ExpeditionBalanceDataBlock.ArtifactsPerSegment),
                nameof(ExpeditionBalanceDataBlock.ArtifactsPerLayer), nameof(ExpeditionBalanceDataBlock.WeakDoor4x4Health),
                nameof(ExpeditionBalanceDataBlock.WeakDoor8x4Health), nameof(ExpeditionBalanceDataBlock.WeakDoorChanceLockWeightNoLock),
                nameof(ExpeditionBalanceDataBlock.WeakDoorChanceLockWeightMeleeLock), nameof(ExpeditionBalanceDataBlock.WeakDoorChanceLockWeightHackableLock),
                nameof(ExpeditionBalanceDataBlock.WeakDoorUnlockedChanceForOpen), nameof(ExpeditionBalanceDataBlock.WeakDoorOpenChanceForWallRemoverUsed),
                nameof(ExpeditionBalanceDataBlock.WeakDoorLockHealth), nameof(ExpeditionBalanceDataBlock.GlueVolumeToDoorHealthConversion),
                nameof(ExpeditionBalanceDataBlock.GlueVolumeForDoorGlueMaxState));

            var sizes = block.ResourcePackSizes;
            if (sizes != null)
            {
                var values = new float[sizes.Count];
                for (var i = 0; i < values.Length; i++) values[i] = sizes[i];
                s.restore.Add(() =>
                {
                    for (var i = 0; i < values.Length && i < sizes.Count; i++) sizes[i] = values[i];
                });
            }

            foreach (var data in new[] { block.TentacleTraps, block.ParasiteNests })
            {
                if (data == null) continue;
                s.Props(data, nameof(StaticEnemyData.Health), nameof(StaticEnemyData.AttackDamage), nameof(StaticEnemyData.MaxPerZone),
                    nameof(StaticEnemyData.MaxSmallArea), nameof(StaticEnemyData.MaxMediumArea), nameof(StaticEnemyData.MaxLargeArea),
                    nameof(StaticEnemyData.MaxHugeArea));
            }
        }

        foreach (var block in GameDataBlockBase<ArtifactDistributionDataBlock>.GetAllBlocks())
            if (block != null)
                s.Props(block, nameof(ArtifactDistributionDataBlock.BasicWeight), nameof(ArtifactDistributionDataBlock.SpecializedWeight),
                    nameof(ArtifactDistributionDataBlock.AdvancedWeight));

        foreach (var rundown in GameDataBlockBase<RundownDataBlock>.GetAllBlocks())
        {
            if (rundown == null) continue;
            foreach (var tier in new[] { rundown.TierA, rundown.TierB, rundown.TierC, rundown.TierD, rundown.TierE })
            {
                if (tier == null) continue;
                foreach (var expedition in tier)
                {
                    if (expedition == null) continue;
                    foreach (var layer in new[] { expedition.MainLayerData, expedition.SecondaryLayerData, expedition.ThirdLayerData })
                    {
                        var artifacts = layer?.ArtifactData;
                        if (artifacts == null) continue;
                        s.Props(artifacts, nameof(artifacts.ArtifactAmountMulti));
                        if (artifacts.ArtifactZoneDistributions == null) continue;
                        foreach (var zone in artifacts.ArtifactZoneDistributions)
                            if (zone != null)
                                s.Props(zone, nameof(zone.BasicArtifactWeight), nameof(zone.SpecializedArtifactWeight), nameof(zone.AdvancedArtifactWeight));
                    }
                }
            }
        }

        foreach (var block in GameDataBlockBase<ConsumableDistributionDataBlock>.GetAllBlocks())
        {
            if (block == null) continue;
            s.Props(block, nameof(ConsumableDistributionDataBlock.SpawnsPerZone), nameof(ConsumableDistributionDataBlock.ChanceToSpawnInResourceContainer));
            var spawnData = block.SpawnData;
            if (spawnData == null) continue;
            var entries = new List<(uint Id, float Weight)>();
            foreach (var entry in spawnData) entries.Add((entry.ItemID, entry.Weight));
            s.restore.Add(() =>
            {
                block.SpawnData.Clear();
                foreach (var (id, weight) in entries) block.SpawnData.Add(new ConsumableSpawnData { ItemID = id, Weight = weight });
            });
        }

        foreach (var block in GameDataBlockBase<BigPickupDistributionDataBlock>.GetAllBlocks())
            if (block != null)
                s.Props(block, nameof(BigPickupDistributionDataBlock.SpawnsPerZone));

        Plugin.Logger.LogInfo($"GTFO.EZ: {s.restore.Count} vanilla level values kept for the host/client level settings sync.");
        return s;
    }

    internal void Restore()
    {
        foreach (var action in restore) action();
    }

    private void Props(object target, params string[] names)
    {
        var type = target.GetType();
        foreach (var name in names)
        {
            var property = type.GetProperty(name) ?? throw new MissingMemberException(type.Name, name);
            var value = property.GetValue(target);
            restore.Add(() => property.SetValue(target, value));
        }
    }
}
