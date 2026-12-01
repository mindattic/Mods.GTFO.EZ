using System;
using System.Collections.Generic;
using GTFO.API;
using GTFO.EZ.Core;
using MindAttic.GTFO.Shared;
using Player;
using SNetwork;
using UnityEngine;

namespace GTFO.EZ.Patches;

// G.EZ-T149 (G.EZ-T124, G.EZ-T140): the counts are the same on every machine. A client that has no
// fresh word from the host shows "Team turret pool unavailable (host)" and keeps holding its own
// (own-last) instead of counting 0 bot turrets; a host that says its pool is off - or never sends one -
// means your own places like vanilla. Refusals say why (taken / failed / off), and every placement,
// failure and Z recall is announced in every player's event log with how many bot turrets are left -
// a recall only once the recalled turrets are confirmed back in the pool, and a bot placing its own
// turret too. Which turret goes down, and the pool's wire, are TeamTurrets and TeamTurretNet (G.EZ-T120).
internal static class TeamTurretCounts
{
    private const string TeamEvent = "GTFO.EZ.TeamTurrets.Event.v2";
    private const byte EventPlaced = 1;
    private const byte EventRecalled = 2;
    private const byte EventFailed = 3;

    private struct TeamNotice
    {
        public byte Kind;
        public byte Count;
        public byte Left;
        public byte OwnToo;
        public ulong Actor;
        public ulong Bot;
    }

    private sealed class RecallBatch
    {
        public ulong Actor;
        public bool OwnToo;
        public float At;
        public readonly List<ulong> Bots = new();
    }

    // Host side.
    private static readonly List<RecallBatch> _recalls = new();
    private static readonly Dictionary<ulong, bool> _seenDeployed = new();   // each bot's turret as of the last tick

    // Client side: what the host has said about its pool.
    private static bool _haveState;
    private static bool _hostEnabled;
    private static float _lastStateAt = -100f;
    private static float _levelStartAt;

    // The host runs the pool itself; a client goes by what the host has told it.
    internal static HostPoolStatus Status => SNet.IsMaster ? HostPoolStatus.Live : ClientStatus;
    internal static bool PoolUnknown => Status == HostPoolStatus.Unknown;

    // A client's view of the host's pool: unknown until a fresh broadcast, off once the host says so.
    internal static HostPoolStatus ClientStatus => TurretCountRules.ClientPoolStatus(
        _haveState, Time.unscaledTime - _lastStateAt, _hostEnabled, Time.unscaledTime - _levelStartAt);

    internal static bool HaveState => _haveState;

    internal static void ShowUnknown() => MessageHelper.Show(TeamTurretMessages.Unknown, MessageType.Center, 2.5f);

    // A new level (or a new host): the clock "nothing heard yet" runs against starts now.
    internal static void LevelStarted() => _levelStartAt = Time.unscaledTime;

    // A new level: the last one's pending recall checks and seen flags are dropped.
    internal static void ResetLevel()
    {
        _recalls.Clear();
        _seenDeployed.Clear();
    }

    // A client drops what the last host said (new level, new host).
    internal static void ResetHostStatus()
    {
        _haveState = false;
        _hostEnabled = false;
        _lastStateAt = -100f;
    }

    // A pool state from the host was taken (TeamTurretNet has already checked it's newer).
    internal static void StateReceived(bool hostEnabled)
    {
        _haveState = true;
        _lastStateAt = Time.unscaledTime;
        _hostEnabled = hostEnabled;
    }

    // The host answered a request with Disabled: its pool is off.
    internal static void HostSaysDisabled() => _hostEnabled = false;

    // The team event, registered by TeamTurretNet.Register after its own three (same names, same order).
    internal static void Register()
    {
        if (!NetworkAPI.IsEventRegistered(TeamEvent)) RemoteEvents.Register<TeamNotice>(TeamEvent, OnNotice);
    }

    // Bot turrets the whole team can still place, as the host sees them now.
    private static int HostBotsLeft()
    {
        var n = 0;
        foreach (var b in Bots.Sentries()) if (!b.Deployed && !TeamTurretNet.HostCooling(b.Lookup)) n++;
        return n;
    }

    // A bot that puts its own turret down (its AI, not a player's request) changes the count for
    // everyone, so it's told to everyone like any other placement. Pool placements and recalls are
    // announced where they happen; they only move a bot's flag, which is tracked here every tick.
    internal static void AnnounceBotOwnPlacements()
    {
        foreach (var b in Bots.Sentries())
        {
            if (_seenDeployed.TryGetValue(b.Lookup, out var was) && !was && b.Deployed && !TeamTurretNet.HostCooling(b.Lookup))
                Announce(new TeamNotice { Kind = EventPlaced, Actor = b.Lookup, Bot = b.Lookup, Left = (byte)HostBotsLeft() });
            _seenDeployed[b.Lookup] = b.Deployed;
        }
    }

    // After a pool placement: every bot's flag as it is now, so the tick above doesn't announce it twice.
    internal static void SyncSeen()
    {
        foreach (var b in Bots.Sentries()) _seenDeployed[b.Lookup] = b.Deployed;
    }

    // On the host, after one bot placement (anyone's): the line every event log shows, with the count left.
    internal static void AnnouncePlacement(TurretPlaceResult result, ulong actor, ulong bot)
    {
        if (result == TurretPlaceResult.Failed)
            Announce(new TeamNotice { Kind = EventFailed, Actor = actor, Bot = bot, Left = (byte)HostBotsLeft() });
        else if (result == TurretPlaceResult.Placed)
            Announce(new TeamNotice { Kind = EventPlaced, Actor = actor, Bot = bot, Left = (byte)HostBotsLeft() });
    }

    // On the host, after Z (TeamTurretNet.HostRecall): whether each recalled turret really came back
    // into the pool is checked RecallVerifySeconds later (VerifyRecalls), and only then is it
    // announced, so the count everyone sees is the real one.
    internal static void CheckRecallLater(ulong actor, bool ownToo, List<ulong> recalled)
    {
        var batch = new RecallBatch { Actor = actor, OwnToo = ownToo, At = Time.unscaledTime };
        batch.Bots.AddRange(recalled);
        if (batch.Bots.Count > 0 || ownToo) _recalls.Add(batch);
    }

    internal static void VerifyRecalls()
    {
        if (_recalls.Count == 0) return;
        var now = Time.unscaledTime;
        for (var i = _recalls.Count - 1; i >= 0; i--)
        {
            var batch = _recalls[i];
            if (now - batch.At < TurretCountRules.RecallVerifySeconds) continue;
            _recalls.RemoveAt(i);

            var back = 0;
            foreach (var lookup in batch.Bots)
                if (EnsureBackInPool(lookup, now - batch.At)) back++;
            Bots.InvalidateSentries();
            TeamTurretNet.BroadcastNow();
            Announce(new TeamNotice { Kind = EventRecalled, Actor = batch.Actor, Count = (byte)back, OwnToo = (byte)(batch.OwnToo ? 1 : 0), Left = (byte)HostBotsLeft() });
        }
    }

    // G.EZ-T124: whether the bot AI's PickUpItem clears the backpack's deployed flag isn't something
    // the interop stubs show, and the pool counts a bot whose flag is still set as down - so a recalled
    // turret could stay out of the pool for good. Checked a moment after the recall: if no placed
    // sentry of this bot's is left in the level but its backpack still says deployed, the flag is
    // cleared (TurretCountRules.ClearDeployedAfterRecall). Never while its turret is still standing -
    // that would let a second one go down. True when the bot's turret is back in the pool.
    internal static bool EnsureBackInPool(ulong lookup, float secondsSinceRecall)
    {
        try
        {
            if (!Bots.Find(lookup, out _, out var backpack, out _, out var isSentry) || backpack == null || !isSentry) return false;
            var deployed = backpack.IsDeployed(InventorySlot.GearClass);
            if (!deployed) return true;

            var standing = false;
            foreach (var obj in UnityEngine.Object.FindObjectsOfType(Il2CppInterop.Runtime.Il2CppType.Of<SentryGunInstance>()))
            {
                var owner = obj?.TryCast<SentryGunInstance>()?.m_belongsToBackpack;
                if (owner != null && owner.Pointer == backpack.Pointer) { standing = true; break; }
            }

            if (GTFO.EZ.Core.TurretCountRules.ClearDeployedAfterRecall(deployed, standing, secondsSinceRecall))
            {
                backpack.SetDeployed(InventorySlot.GearClass, false);
                Bots.InvalidateSentries();
                Plugin.Logger.LogInfo($"Z: {TeamTurrets.Label(lookup)} was picked up but its backpack still said deployed - cleared, it's back in the pool.");
                return true;
            }
            if (standing) Plugin.Logger.LogWarning($"Z: {TeamTurrets.Label(lookup)} is still standing after the recall - left out of the pool.");
            return false;
        }
        catch (Exception e)
        {
            Plugin.Logger.LogWarning($"Z: couldn't check {TeamTurrets.Label(lookup)} came back. {e}");
            return false;
        }
    }

    // A refusal of this player's own bot placement, centre-screen: why (taken / failed / off).
    internal static void ShowRefused(ulong bot, TurretPlaceResult reason) =>
        MessageHelper.Show(TeamTurretMessages.Refused(reason, TeamTurrets.Label(bot), TeamTurretPool.FailedCooldownSeconds), MessageType.Center, 2.5f);

    private static void Announce(TeamNotice notice)
    {
        try
        {
            NetworkAPI.InvokeEvent(TeamEvent, notice);
        }
        catch (Exception e)
        {
            Plugin.Logger.LogWarning($"Team turrets: couldn't tell the team. {e}");
        }
        ShowNotice(notice);
    }

    private static void ShowNotice(TeamNotice n)
    {
        var you = SNet.LocalPlayer != null && n.Actor == SNet.LocalPlayer.Lookup;
        var actor = you ? "You" : Bots.PlayerName(n.Actor);
        var text = n.Kind switch
        {
            EventPlaced => TeamTurretMessages.Placed(actor, TeamTurrets.Label(n.Bot), n.Left),
            EventRecalled => TeamTurretMessages.Recalled(actor, n.Count, n.OwnToo != 0, n.Left, you),
            EventFailed => TeamTurrets.Capital(TeamTurretMessages.Failed(TeamTurrets.Label(n.Bot), TeamTurretPool.FailedCooldownSeconds)),
            _ => null,
        };
        if (text != null) MessageHelper.Show(text, MessageType.EventLog);
    }

    // On a client: a placement, failure or recall by anyone, from the host.
    private static void OnNotice(ulong sender, TeamNotice notice)
    {
        if (!TeamTurretNet.FromMaster(sender)) return;
        ShowNotice(notice);
    }
}
