using System;
using System.Collections.Generic;
using GameData;
using HarmonyLib;
using Player;

namespace GTFO.EZ.Patches;

// m_deployPickupInteractionDuration is a plain instance field set up in Setup(), not something
// GameDataTweaks' usual data-block edits reach - it governs how long you hold the interact key to
// both place and retrieve a sentry gun. Zeroing it here removes the charge-up/wait entirely.
[HarmonyPatch(typeof(SentryGunFirstPerson), nameof(SentryGunFirstPerson.Setup))]
internal static class SentryGunFirstPerson_Setup_Patch
{
    // G.EZ-T109: as for revives - a Setup re-run on the same instance that left our value in place
    // isn't scaled again (compounding); a reset value is the new base and is scaled once.
    private static readonly Dictionary<IntPtr, float> Scaled = new();

    [HarmonyPostfix]
    private static void Postfix(SentryGunFirstPerson __instance, ItemDataBlock data)
    {
        if (__instance == null) return;
        var key = __instance.Pointer;
        if (Scaled.TryGetValue(key, out var left) && __instance.m_deployPickupInteractionDuration == left) return;
        if (Scaled.Count > 256) Scaled.Clear();
        __instance.m_deployPickupInteractionDuration *= LevelSettings.Effective(Plugin.SentryDeployPickupInteractionDurationMultiplier);
        Scaled[key] = __instance.m_deployPickupInteractionDuration;
    }
}

// The player's own placement already goes through the normal vanilla flow, but switches weapons
// back to whatever was equipped before pulling out the tool - vanilla leaves you empty-handed in
// the Tool slot afterward, which this treats as a missed step rather than desired behaviour.
[HarmonyPatch(typeof(SentryGunFirstPerson), nameof(SentryGunFirstPerson.PlaceOnGround))]
internal static class SentryGunFirstPerson_PlaceOnGround_Patch
{
    [HarmonyPostfix]
    private static void Postfix(SentryGunFirstPerson __instance, bool __runOriginal)
    {
        // Postfixes run even when a prefix skipped the original: when the Shift+E guard held your
        // own placement back, nothing was placed and you're still aiming the sentry for the bot.
        if (!__runOriginal) return;
        try
        {
            var localBackpack = PlayerBackpackManager.LocalBackpack;
            if (localBackpack == null) return;
            // Pointer, not ==: two Il2Cpp wrappers around the same native object aren't reference-equal.
            if (!localBackpack.TryGetBackpackItem(InventorySlot.GearClass, out var backpackItem) || backpackItem?.Instance?.Pointer != __instance.Pointer) return;

            if (!PlayerManager.TryGetLocalPlayerAgent(out var localAgent) || localAgent?.Inventory == null) return;
            // Only when you were actually holding the sentry - X places it from the backpack while
            // you hold something else, and that weapon must stay in your hands.
            if (localAgent.Inventory.WieldedSlot != InventorySlot.GearClass) return;
            var lastSlot = InventorySlot.None;
            if (!localBackpack.GetLastEquippedGear(ref lastSlot) || lastSlot == InventorySlot.None || lastSlot == InventorySlot.GearClass) return;
            if (!localBackpack.TryGetBackpackItem(lastSlot, out var previousItem) || previousItem?.Instance == null) return;
            var previousEquippable = previousItem.Instance.TryCast<ItemEquippable>();
            if (previousEquippable == null) return;

            localAgent.Inventory.SyncWieldItem(previousEquippable);
        }
        catch (Exception e)
        {
            Plugin.Logger.LogWarning($"Instant Sentry Placement: couldn't switch back to your previous weapon after placing. {e}");
        }
    }
}
