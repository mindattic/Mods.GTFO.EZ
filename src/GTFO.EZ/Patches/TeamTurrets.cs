using System;
using System.Collections.Generic;
using System.Reflection;
using BepInEx.Unity.IL2CPP;
using GTFO.EZ.Core;
using HarmonyLib;
using MindAttic.GTFO.Shared;
using Player;
using SNetwork;
using UnityEngine;

namespace GTFO.EZ.Patches;

// G.EZ-T120: the shared team turret pool. Every human's slot 4 is every bot's sentry that isn't
// down - one pool the whole team draws on - and then, last, their own. Your own always goes down
// last (user decision), so it stays in your hands, placement ghost and all, while you empty the bot
// queue: the Tool key (4) pressed again with your sentry in hand cycles the available bot turrets,
// with a label naming whose turret is selected and how many bot turrets are left before yours, and E
// places the selected bot's turret at your ghost. Only once no bot turret is left (placed by anyone)
// does your own become the selection, and E then places it like vanilla - after which the existing
// postfix puts slot 4 away and returns your previous weapon. If someone else places the bot turret
// you have selected, the selection moves on to the next available one (or your own if none is left).
//
// No duplicates, ever: nothing here creates a sentry. A turret is only ever placed through its
// owner's own backpack item - yours through vanilla PlaceOnGround, a bot's through that bot's own
// SentryGunFirstPerson via the bot AI's PlaceSentryGunOnGround - and only while that item isn't
// deployed. Bots belong to the host, so every bot placement, a client's included, is decided on the
// host by TeamTurretPool.HostDecide (HostAccepts) against the team's state at that moment, and the bot
// is marked deployed in the same call; a client never places a bot turret itself, it asks and waits.
// Requests are handled one at a time, so of two players asking for the same bot turret the first wins
// and the second is refused. However you cut it, the turrets the team brought in are the only ones placed.
//
// The pool's wire is TeamTurretNet; what a client knows of the host's pool (live / unknown / off), the
// counts and the team-wide notices are TeamTurretCounts (G.EZ-T149, G.EZ-T124).
internal static class TeamTurrets
{
    internal sealed class Entry
    {
        public ulong Bot;         // 0 = your own; otherwise the bot's SNet lookup
        public string Name = "";
        public bool Available;
    }

    // The selection is kept by owner, not position - the list's shape changes as turrets go down.
    private static ulong _selected;
    private static bool _hasSelection;
    private static ulong _justPlaced;          // a bot turret this player just placed/asked for, for the label
    private static bool _toolWieldedLastFrame;
    private static float _lastTeamPlaceAt = -10f;
    private static HostPoolStatus _lastStatus = HostPoolStatus.Unknown;
    private static bool _offShown;

    internal static float LastTeamPlaceAt => _lastTeamPlaceAt;

    internal static string Label(ulong bot) => bot == 0 ? "your turret" : $"{Bots.NameOf(bot)}'s turret";

    // A new level: nothing of the last one's selection carries over (TeamTurretNet resets its side).
    internal static void ResetLevel()
    {
        _selected = 0;
        _hasSelection = false;
        _justPlaced = 0;
        _toolWieldedLastFrame = false;
        _lastTeamPlaceAt = -10f;
        _lastStatus = HostPoolStatus.Unknown;
        _offShown = false;
    }

    // Your own first (entry 0 - available only once no bot's is, never while the host's pool is
    // unknown, and never when you carry no sentry), then the bots: from the backpacks on the host,
    // from the host's broadcast on a client.
    internal static List<Entry> Build()
    {
        var list = new List<Entry> { new Entry { Bot = 0, Name = Label(0) } };
        var status = TeamTurretCounts.Status;

        if (SNet.IsMaster)
        {
            foreach (var b in Bots.Sentries())
                list.Add(new Entry { Bot = b.Lookup, Name = Label(b.Lookup), Available = !b.Deployed && !TeamTurretNet.HostCooling(b.Lookup) });
        }
        else
        {
            foreach (var v in TeamTurretNet.HostView)
                list.Add(new Entry { Bot = v.Bot, Name = Label(v.Bot), Available = TeamTurretPool.ClientBotAvailable(status, v.Deployed, v.Cooling, TeamTurretNet.Pending(v.Bot)) });
        }

        var backpack = PlayerBackpackManager.LocalBackpack;
        var ownUndeployed = BotDeployAtAim.LocalSentry() != null && backpack != null && !backpack.IsDeployed(InventorySlot.GearClass);
        list[0].Available = TeamTurretPool.OwnSelectable(ownUndeployed, AvailableBots(Availability(list)), status);
        return list;
    }

    private static bool[] Availability(List<Entry> entries)
    {
        var a = new bool[entries.Count];
        for (var i = 0; i < a.Length; i++) a[i] = entries[i].Available;
        return a;
    }

    private static int IndexOf(List<Entry> entries, ulong bot)
    {
        for (var i = 0; i < entries.Count; i++) if (entries[i].Bot == bot) return i;
        return TeamTurretPool.None;
    }

    private static int AvailableBots(bool[] available)
    {
        var n = 0;
        for (var i = 1; i < available.Length; i++) if (available[i]) n++;
        return n;
    }

    // Re-resolves the selection against the team's state right now: the selected bot's lookup, or 0
    // for your own (or nothing). E's placement uses this so it never acts on a frame-old selection.
    internal static ulong ResolveNow()
    {
        var entries = Build();
        Select(entries, TeamTurretPool.Resolve(Availability(entries), _hasSelection ? IndexOf(entries, _selected) : TeamTurretPool.None));
        return _hasSelection ? _selected : 0UL;
    }

    // Every frame for the local player in a level (DeployPickupHotkeys' Dam_PlayerDamageLocal.Update postfix).
    internal static void Tick()
    {
        if (!PlayerManager.TryGetLocalPlayerAgent(out var agent) || agent?.Inventory == null) return;
        if (TeamTurretNet.Tick(agent.Pointer, enabled: true)) ResetLevel();

        var wielded = agent.Inventory.WieldedSlot;
        var wieldingOwnSentry = wielded == InventorySlot.GearClass && BotDeployAtAim.LocalSentry() != null;
        var status = TeamTurretCounts.Status;

        var entries = Build();
        var available = Availability(entries);
        var current = _hasSelection ? IndexOf(entries, _selected) : TeamTurretPool.None;
        var resolved = TeamTurretPool.Resolve(available, current);
        if (resolved != current)
        {
            if (wieldingOwnSentry && _hasSelection && current >= 0 && resolved != TeamTurretPool.None)
            {
                var gone = entries[current];
                var mine = gone.Bot != 0 && gone.Bot == _justPlaced;
                MessageHelper.Show(mine
                    ? $"{(SNet.IsMaster ? "Placed" : "Placing")} {gone.Name} - next: {Describe(entries, available, resolved)}"
                    : $"{Capital(gone.Name)} is no longer available - now: {Describe(entries, available, resolved)}",
                    MessageType.Center, 2.5f);
            }
            Select(entries, resolved);
        }

        if (Hotkeys.InPlay && InputMapper.GetButtonDownKeyMouse(InputAction.SelectTool, FocusStateManager.CurrentState)
            && TeamTurretPool.DecideToolKey(AbsurdWeaponsCompat.CyclingOn(), wieldingOwnSentry, _toolWieldedLastFrame) == ToolKeyAction.Cycle)
        {
            Select(entries, TeamTurretPool.Next(available, _hasSelection ? IndexOf(entries, _selected) : TeamTurretPool.None));
            ShowSelection(entries, available, status, pressed: true);
        }
        else if (wieldingOwnSentry && (!_toolWieldedLastFrame || status != _lastStatus)
                 && (status != HostPoolStatus.Live || (_hasSelection && _selected != 0)))
        {
            // Just took slot 4 out (or the host's pool came, went or turned out to be off): say what E
            // will do - the queued bot turret, that the pool is unknown and yours is held, or that the
            // host has no pool and yours places.
            ShowSelection(entries, available, status);
        }
        _toolWieldedLastFrame = wielded == InventorySlot.GearClass;
        _lastStatus = status;
    }

    private static void Select(List<Entry> entries, int index)
    {
        _hasSelection = index >= 0;
        _selected = index >= 0 ? entries[index].Bot : 0UL;
    }

    private static void ShowSelection(List<Entry> entries, bool[] available, HostPoolStatus status, bool pressed = false)
    {
        if (status == HostPoolStatus.Unknown)
        {
            TeamTurretCounts.ShowUnknown();
            return;
        }
        if (status == HostPoolStatus.Off)
        {
            // Once per level (and on a Tool-key press), not every time slot 4 comes out.
            if (!_offShown || pressed) MessageHelper.Show(TeamTurretMessages.HostOff, MessageType.Center, 3f);
            _offShown = true;
            return;
        }
        var index = _hasSelection ? IndexOf(entries, _selected) : TeamTurretPool.None;
        MessageHelper.Show(index < 0 ? "No turrets left to place" : $"Turret: {Describe(entries, available, index)}", MessageType.Center, 3f);
    }

    // "Woods's turret  [1/2] - 2 bot turrets before yours", or "your turret (last one)".
    private static string Describe(List<Entry> entries, bool[] available, int index)
    {
        if (entries[index].Bot == 0) return $"{entries[index].Name} (last one)";
        var bots = AvailableBots(available);
        var position = 0;
        for (var i = 1; i <= index; i++) if (available[i]) position++;
        return $"{entries[index].Name}  [{position}/{bots}] - {bots} bot turret{(bots == 1 ? "" : "s")} before yours";
    }

    internal static string Capital(string s) => s.Length == 0 ? s : char.ToUpperInvariant(s[0]) + s.Substring(1);

    // Places one bot's own turret at a pose. On the host: now, if HostDecide says the bot's sentry is
    // still undeployed. On a client: only a request - the host checks the team's current state and
    // places it or refuses; nothing is put down locally. True when it went down (host) or the request
    // went out (client): the press is spent and the bot is off this player's list until the host says.
    internal static bool PlaceBot(ulong bot, Pose pose, string logTag)
    {
        if (bot == 0) return false;
        bool ok;
        if (SNet.IsMaster)
        {
            var actor = SNet.LocalPlayer != null ? SNet.LocalPlayer.Lookup : 0UL;
            var result = TeamTurretNet.HostPlaceAndAnnounce(actor, bot, pose, logTag, out _);
            ok = result == TurretPlaceResult.Placed;
            if (!ok) TeamTurretCounts.ShowRefused(bot, result);
        }
        else
        {
            ok = TeamTurretNet.RequestPlace(bot, pose);
        }
        if (ok)
        {
            _justPlaced = bot;
            _lastTeamPlaceAt = Time.time;
        }
        return ok;
    }

    // The one place a bot's turret is ever put down, for the host's own presses and every client's
    // request alike. TeamTurretPool.HostDecide is the no-duplicates gate (HostAccepts): the bot must
    // still carry an undeployed sentry at this moment, and it's marked deployed right here, before
    // anything else can ask.
    internal static TurretPlaceResult HostPlaceBot(ulong lookup, Pose pose, string logTag)
    {
        if (!SNet.IsMaster) return TurretPlaceResult.Failed;
        var found = Bots.Find(lookup, out var bot, out var backpack, out var item, out var isSentry);
        var deployed = found && backpack!.IsDeployed(InventorySlot.GearClass);
        var decision = TeamTurretPool.HostDecide(Plugin.BotsDeployOnShiftE.Value, found, isSentry, deployed, TeamTurretNet.HostCooling(lookup));
        if (decision != TurretPlaceResult.Placed)
        {
            Plugin.Logger.LogInfo($"{logTag}: refused {Label(lookup)} ({decision}) - {(!found ? "no such bot" : !isSentry ? "it isn't carrying a sentry" : deployed ? "already deployed" : "sitting out a failed placement or the pool is off")}.");
            return decision;
        }
        // HostAccepts must hold here - checked again so the gate can't be bypassed by HostDecide changing.
        if (!TeamTurretPool.HostAccepts(found, isSentry, deployed)) return TurretPlaceResult.Taken;

        try
        {
            var desc = new PlayerBotActionDeploySentryGun.Descriptor(bot!) { InstallationPose = pose };
            var action = new PlayerBotActionDeploySentryGun(desc) { m_backpackItem = item! };
            action.PlaceSentryGunOnGround();
        }
        catch (Exception e)
        {
            Plugin.Logger.LogWarning($"{logTag}: couldn't place {Label(lookup)}. {e}");
            return TurretPlaceResult.Failed;
        }
        // Placed-but-still-owned, the bookkeeping the bot's own AI does after this call (clearing the
        // slot instead orphaned the turret and gave Z nothing to recall) - and the flag every later
        // request is checked against.
        backpack!.SetDeployed(InventorySlot.GearClass, true);
        Bots.InvalidateSentries();
        Plugin.Logger.LogInfo($"{logTag}: placed {Label(lookup)}.");
        return TurretPlaceResult.Placed;
    }

    // Shift+E: a bot's turret, never your own - the selected bot's, else the first available - at
    // your held sentry's placement ghost.
    internal static void ShiftE()
    {
        if (TeamTurretCounts.PoolUnknown)
        {
            TeamTurretCounts.ShowUnknown();
            return;
        }
        var entries = Build();
        var pick = TeamTurretPool.BotPick(Availability(entries), _hasSelection ? IndexOf(entries, _selected) : TeamTurretPool.None);
        if (pick == TeamTurretPool.None)
        {
            Plugin.Logger.LogInfo("Shift+E: no bot turret left to place.");
            MessageHelper.Show(TeamTurretCounts.Status == HostPoolStatus.Off ?TeamTurretMessages.HostOff : "No bot turrets left to place", MessageType.Center, 2.5f);
            return;
        }

        Pose pose;
        try
        {
            if (!BotDeployAtAim.TryGetAimPose(out pose))
            {
                Plugin.Logger.LogInfo("Shift+E: aim your own equipped sentry at a valid placement spot first - that's the aim this reuses.");
                return;
            }
        }
        catch (Exception e)
        {
            Plugin.Logger.LogWarning($"Shift+E: couldn't read your placement aim. {e}");
            return;
        }
        PlaceBot(entries[pick].Bot, pose, "Shift+E");
    }

    // X: every available bot turret first, then your own - the same own-last order as E.
    internal static void QuickDrop(Pose pose)
    {
        if (TeamTurretCounts.PoolUnknown)
        {
            // Bot turrets may still be queued: your own isn't dropped ahead of them.
            TeamTurretCounts.ShowUnknown();
            return;
        }
        var entries = Build();
        var pick = TeamTurretPool.QuickDropPick(Availability(entries));
        if (pick == TeamTurretPool.None)
        {
            Plugin.Logger.LogInfo("X: nothing left to drop - every turret is already placed.");
            return;
        }
        if (pick != TeamTurretPool.Own)
        {
            PlaceBot(entries[pick].Bot, pose, "X");
            return;
        }
        if (OwnSentryAutoPlace.TryPlaceAt(pose)) Plugin.Logger.LogInfo("X: placed your sentry.");
    }
}

// With sentry placement made instant, the plain E inside Shift+E would also complete the
// vanilla placement of your own held sentry in the same press. Hold that back for your own sentry
// only - a bot's placement and X's own call go through.
//
// G.EZ-T120 (replacing G.EZ-T116's fixed bot order): plain E with your own sentry in hand places
// whichever turret the Tool key has selected from the shared team pool (TeamTurrets). While any bot
// turret is available that's always a bot's - placed at your ghost, through the host, with your own
// kept in hand, ghost and all, for the next press; your own goes down last, and only then does the
// switch-back postfix (SentryInstantPlacementPatch.cs) put slot 4 away and return your previous weapon.
[HarmonyPatch(typeof(SentryGunFirstPerson), nameof(SentryGunFirstPerson.PlaceOnGround))]
internal static class SentryGunFirstPerson_PlaceOnGround_ModifierGuard
{
    // With placement instant, a held E can re-trigger placement on the next frames; the cooldown
    // (TeamSentryRules.TeamPlaceCooldown, from TeamTurrets.LastTeamPlaceAt) keeps one press from
    // dumping every remaining turret (and then your own) on the same spot.
    [HarmonyPrefix]
    private static bool Prefix(SentryGunFirstPerson __instance)
    {
        if (OwnSentryAutoPlace.Placing || !Plugin.BotsDeployOnShiftE.Value) return true;
        var own = BotDeployAtAim.LocalSentry();
        if (own == null || own.Pointer != __instance.Pointer) return true; // a bot's placement - never ours to hold back

        // The press itself counts too: the sentry's own update can place it this frame before the
        // hotkey postfix has stamped ShiftEPressedAt (Unity doesn't order the two components).
        var pressedNow = Input.GetKeyDown(KeyCode.E);
        var shiftE = Hotkeys.ShiftHeld && (pressedNow || Time.time - Hotkeys.ShiftEPressedAt <= Hotkeys.ShiftEPressWindow);

        var selectedBot = 0UL;
        var poolUnknown = false;
        if (!shiftE)
        {
            try
            {
                // G.EZ-T124: no fresh word from the host - bot turrets may still be queued, so your
                // own is held (own-last), not placed as if the pool were empty.
                poolUnknown = TeamTurretCounts.PoolUnknown;
                selectedBot = TeamTurrets.ResolveNow();
            }
            catch (Exception e)
            {
                // Our own failure, not a placement decision: hold your own rather than risk placing it
                // ahead of bot turrets that are still queued.
                Plugin.Logger.LogWarning($"E: couldn't read the team turret pool - placing nothing this press. {e}");
                return false;
            }
        }

        // The decision is GTFO.EZ.Core.TeamSentryRules (unit tested); this only gathers the inputs.
        switch (GTFO.EZ.Core.TeamSentryRules.Decide(shiftE, Time.time - TeamTurrets.LastTeamPlaceAt, selectedBot != 0, poolUnknown))
        {
            case GTFO.EZ.Core.TeamSentryPlacement.HoldOwn:
                if (poolUnknown && pressedNow) TeamTurretCounts.ShowUnknown();
                return false;
            case GTFO.EZ.Core.TeamSentryPlacement.PlaceBotInstead:
                // The bot's turret goes down (host) or is asked for (client); either way your own
                // stays in hand. A refusal just leaves the selection to move on next frame.
                try
                {
                    TeamTurrets.PlaceBot(selectedBot, new Pose(__instance.m_placePos, __instance.m_cameraLookRot), "E");
                }
                catch (Exception e)
                {
                    Plugin.Logger.LogWarning($"E: couldn't place {TeamTurrets.Label(selectedBot)}. {e}");
                }
                return false;
            default:
                return true;
        }
    }
}


// GTFO.EZ.AbsurdWeapons' GearCycler also listens to the Tool key - pressed again with slot 4 in
// hand, it swaps the tool for one of its own - but only while its End toggle has it switched on.
// Then it owns the key and the turret selection stands down, so one press never does both. Its
// state is a private field of another plugin, read by reflection; any failure means "not on".
internal static class AbsurdWeaponsCompat
{
    private const string Guid = "MindAttic.GTFO.EZ.AbsurdWeapons";
    private static bool _unavailable;
    private static FieldInfo? _active;
    private static Type? _type;
    private static object? _instance;

    internal static bool CyclingOn()
    {
        if (_unavailable) return false;
        try
        {
            if (_type == null)
            {
                if (!IL2CPPChainloader.Instance.Plugins.ContainsKey(Guid)) { _unavailable = true; return false; }
                foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
                {
                    _type = assembly.GetType("GTFO.EZ.AbsurdWeapons.GearCycler", false);
                    if (_type != null) break;
                }
                _active = _type?.GetField("active", BindingFlags.Instance | BindingFlags.NonPublic);
                if (_type == null || _active == null)
                {
                    _unavailable = true;
                    Plugin.Logger.LogWarning("Team turrets: GTFO.EZ.AbsurdWeapons is installed but its gear cycling state wasn't found; the Tool key cycles turrets regardless.");
                    return false;
                }
            }

            if (_instance == null)
            {
                foreach (var obj in Resources.FindObjectsOfTypeAll(Il2CppInterop.Runtime.Il2CppType.From(_type)))
                {
                    _instance = Il2CppInterop.Runtime.Runtime.ClassInjectorBase.GetMonoObjectFromIl2CppPointer(obj.Pointer);
                    if (_instance != null) break;
                }
                if (_instance == null) return false;
            }
            return _active!.GetValue(_instance) is true;
        }
        catch (Exception e)
        {
            _unavailable = true;
            Plugin.Logger.LogWarning($"Team turrets: couldn't read GTFO.EZ.AbsurdWeapons' gear cycling state; the Tool key cycles turrets regardless. {e}");
            return false;
        }
    }
}
