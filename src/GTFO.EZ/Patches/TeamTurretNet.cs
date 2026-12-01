using System;
using System.Collections.Generic;
using GTFO.API;
using GTFO.EZ.Core;
using MindAttic.GTFO.Shared;
using Player;
using SNetwork;
using UnityEngine;

namespace GTFO.EZ.Patches;

// G.EZ-T120: the team turret pool's wire. Bots belong to the host: a client asks the host to place a
// bot's turret, and learns which bot turrets are down from the host's broadcast (sent on every change
// and once a second, numbered). G.EZ-T124: pool states carry a sequence number (a late one can't undo
// a placement), a request stays pending until the host answers that request id, and a successful
// answer marks the bot down right away; the event names carry a version so a GTFO.EZ build from before
// the change (different packet shapes) is simply "host doesn't run the pool" rather than a misread
// packet. What a client makes of the host's word (live / unknown / off), and the team-wide notices,
// are TeamTurretCounts (G.EZ-T149).
internal static class TeamTurretNet
{
    private const string StateEvent = "GTFO.EZ.TeamTurrets.State.v2";
    private const string RequestEvent = "GTFO.EZ.TeamTurrets.Request.v2";
    private const string ResultEvent = "GTFO.EZ.TeamTurrets.Result.v2";
    private const byte KindPlace = 1;
    private const byte KindRecallBots = 2;
    private const byte FlagEnabled = 1;
    private const int MaxBots = 4;
    private const float HeartbeatSeconds = 1f;

    private struct PoolState
    {
        public uint Seq;
        public byte Flags;
        public byte Count;
        public byte DeployedMask;
        public byte CoolingMask;
        public ulong Bot0, Bot1, Bot2, Bot3;
    }

    private struct Request
    {
        public byte Kind;
        public byte OwnToo;
        public uint Id;
        public ulong Bot;
        public float Px, Py, Pz, Rx, Ry, Rz, Rw;
    }

    private struct Result
    {
        public ulong Requester;
        public ulong Bot;
        public uint RequestId;
        public uint StateSeq;
        public byte Reason;
    }

    internal sealed class ViewEntry
    {
        public ulong Bot;
        public bool Deployed;
        public bool Cooling;
    }

    private static bool _registered;

    // Host side.
    private static uint _hostSeq;                 // never reset: a client compares against it across levels
    private static float _nextHeartbeat;
    private static PoolState _lastSent;
    private static readonly Dictionary<ulong, float> _failedUntil = new();

    // Client side.
    private static readonly List<ViewEntry> _hostView = new();
    private static bool _haveSeq;
    private static uint _lastSeq;
    private static ulong _stateMaster;
    private static uint _nextRequestId;
    private static readonly Dictionary<ulong, (uint Id, float SentAt)> _pending = new();

    // Level tracking.
    private static IntPtr _levelKey = IntPtr.Zero;
    private static bool _leftLevel = true;

    internal static IReadOnlyList<ViewEntry> HostView => _hostView;
    internal static bool Pending(ulong bot) => _pending.ContainsKey(bot);
    internal static bool HostCooling(ulong bot) => _failedUntil.TryGetValue(bot, out var until) && Time.unscaledTime < until;

    // Every frame for the local player. True when a new level (or a new host) started and the last
    // one's state was dropped - the caller resets its own selection then.
    internal static bool Tick(IntPtr localAgent, bool enabled)
    {
        Register();
        var reset = TrackLevel(localAgent);

        if (SNet.IsMaster)
        {
            if (enabled)
            {
                TeamTurretCounts.VerifyRecalls();
                TeamTurretCounts.AnnounceBotOwnPlacements();
            }
            var state = Snapshot(enabled);
            if (Time.unscaledTime >= _nextHeartbeat || !Same(state, _lastSent)) Send(state);
            return reset;
        }

        // A client: a different host than the one the view came from means that view is meaningless.
        var master = SNet.Master;
        if (TeamTurretCounts.HaveState && master != null && master.Lookup != _stateMaster)
        {
            ResetClient();
            TeamTurretCounts.LevelStarted();
            reset = true;
        }
        ExpirePending();
        return reset;
    }

    // The pool switched off on this machine: the host still says so (so clients place their own
    // instead of waiting), and still answers requests (with Disabled).
    internal static void TickDisabled()
    {
        if (!PlayerManager.TryGetLocalPlayerAgent(out var agent) || agent == null) return;
        Tick(agent.Pointer, enabled: false);
    }

    private static bool TrackLevel(IntPtr localAgent)
    {
        var inLevel = GameStateManager.CurrentStateName == eGameStateName.InLevel;
        if (!inLevel)
        {
            _leftLevel = true;
            return false;
        }
        if (!_leftLevel && localAgent == _levelKey) return false;

        _leftLevel = false;
        _levelKey = localAgent;
        TeamTurretCounts.LevelStarted();
        ResetClient();
        _failedUntil.Clear();
        TeamTurretCounts.ResetLevel();
        _nextHeartbeat = 0f;
        return true;
    }

    private static void ResetClient()
    {
        _hostView.Clear();
        TeamTurretCounts.ResetHostStatus();
        _haveSeq = false;
        _lastSeq = 0;
        _stateMaster = 0;
        _pending.Clear();
    }

    private static void ExpirePending()
    {
        if (_pending.Count == 0) return;
        List<ulong>? expired = null;
        foreach (var kv in _pending)
            if (TeamTurretPool.RequestTimedOut(Time.unscaledTime - kv.Value.SentAt)) (expired ??= new()).Add(kv.Key);
        if (expired == null) return;
        foreach (var bot in expired)
        {
            _pending.Remove(bot);
            Plugin.Logger.LogInfo($"Team turrets: no answer from the host about {TeamTurrets.Label(bot)}.");
            MessageHelper.Show($"No answer from the host about {TeamTurrets.Label(bot)}", MessageType.Center, 2.5f);
        }
    }

    internal static void BroadcastNow()
    {
        if (SNet.IsMaster) Send(Snapshot(Plugin.BotsDeployOnShiftE.Value));
    }

    private static uint Send(PoolState state)
    {
        state.Seq = ++_hostSeq;
        try
        {
            NetworkAPI.InvokeEvent(StateEvent, state);
        }
        catch (Exception e)
        {
            Plugin.Logger.LogWarning($"Team turrets: couldn't send the pool state. {e}");
        }
        _lastSent = state;
        _nextHeartbeat = Time.unscaledTime + HeartbeatSeconds;
        return state.Seq;
    }

    private static PoolState Snapshot(bool enabled)
    {
        var state = new PoolState { Flags = enabled ? FlagEnabled : (byte)0 };
        if (!enabled) return state;
        foreach (var b in Bots.Sentries())
        {
            if (state.Count >= MaxBots) break;
            switch (state.Count)
            {
                case 0: state.Bot0 = b.Lookup; break;
                case 1: state.Bot1 = b.Lookup; break;
                case 2: state.Bot2 = b.Lookup; break;
                default: state.Bot3 = b.Lookup; break;
            }
            if (b.Deployed) state.DeployedMask |= (byte)(1 << state.Count);
            if (HostCooling(b.Lookup)) state.CoolingMask |= (byte)(1 << state.Count);
            state.Count++;
        }
        return state;
    }

    // Seq left out: it's new on every send.
    private static bool Same(PoolState a, PoolState b) =>
        a.Flags == b.Flags && a.Count == b.Count && a.DeployedMask == b.DeployedMask && a.CoolingMask == b.CoolingMask
        && a.Bot0 == b.Bot0 && a.Bot1 == b.Bot1 && a.Bot2 == b.Bot2 && a.Bot3 == b.Bot3;

    // On the host: one bot placement for anyone (the host's own press, or a client's request), then
    // the new state to everyone and the line every event log shows. Returns the reason for the requester.
    // The new state goes out before the announcement and before the requester's answer, which names
    // its sequence number (stateSeq) so the requester can drop anything older that arrives late.
    internal static TurretPlaceResult HostPlaceAndAnnounce(ulong actor, ulong bot, Pose pose, string logTag, out uint stateSeq)
    {
        var result = TeamTurrets.HostPlaceBot(bot, pose, logTag);
        if (result == TurretPlaceResult.Failed) _failedUntil[bot] = Time.unscaledTime + TeamTurretPool.FailedCooldownSeconds;
        stateSeq = Send(Snapshot(Plugin.BotsDeployOnShiftE.Value));
        TeamTurretCounts.SyncSeen();
        TeamTurretCounts.AnnouncePlacement(result, actor, bot);
        return result;
    }

    // On the host: Z, the host's own or a client's. The bots' turrets go back now; whether each really
    // came back into the pool is checked a moment later by TeamTurretCounts, and only then announced.
    internal static void HostRecall(ulong actor, bool ownToo)
    {
        if (!SNet.IsMaster) return;
        var recalled = PickupAllBotTools.Activate();
        Bots.InvalidateSentries();
        BroadcastNow();
        TeamTurretCounts.CheckRecallLater(actor, ownToo, recalled);
    }

    internal static bool RequestPlace(ulong bot, Pose pose)
    {
        var master = SNet.Master;
        if (master == null) return false;
        Register();
        var id = ++_nextRequestId;
        try
        {
            NetworkAPI.InvokeEvent(RequestEvent, new Request
            {
                Kind = KindPlace, Id = id, Bot = bot,
                Px = pose.position.x, Py = pose.position.y, Pz = pose.position.z,
                Rx = pose.rotation.x, Ry = pose.rotation.y, Rz = pose.rotation.z, Rw = pose.rotation.w,
            }, master);
        }
        catch (Exception e)
        {
            Plugin.Logger.LogWarning($"Team turrets: couldn't ask the host to place {TeamTurrets.Label(bot)}. {e}");
            return false;
        }
        _pending[bot] = (id, Time.unscaledTime);
        return true;
    }

    // A client's Z: the host recalls the bots (they're its) and tells everyone; true when it was asked.
    internal static bool RequestRecallBots(bool ownToo)
    {
        var master = SNet.Master;
        if (master == null || TeamTurretCounts.ClientStatus != HostPoolStatus.Live) return false;
        Register();
        try
        {
            NetworkAPI.InvokeEvent(RequestEvent, new Request { Kind = KindRecallBots, OwnToo = (byte)(ownToo ? 1 : 0), Id = ++_nextRequestId }, master);
            return true;
        }
        catch (Exception e)
        {
            Plugin.Logger.LogWarning($"Team turrets: couldn't ask the host to recall the bots' turrets. {e}");
            return false;
        }
    }

    private static void Register()
    {
        if (_registered) return;
        _registered = true;
        if (!NetworkAPI.IsEventRegistered(StateEvent)) RemoteEvents.Register<PoolState>(StateEvent, OnState);
        if (!NetworkAPI.IsEventRegistered(RequestEvent)) RemoteEvents.Register<Request>(RequestEvent, OnRequest);
        if (!NetworkAPI.IsEventRegistered(ResultEvent)) RemoteEvents.Register<Result>(ResultEvent, OnResult);
        TeamTurretCounts.Register();
    }

    internal static bool FromMaster(ulong sender)
    {
        if (SNet.IsMaster) return false;
        var master = SNet.Master;
        return master != null && master.Lookup == sender;
    }

    // On a client: the host's bot turrets, if this state is newer than the last one taken.
    private static void OnState(ulong sender, PoolState state)
    {
        if (!FromMaster(sender)) return;
        if (TeamTurretCounts.HaveState && sender != _stateMaster) ResetClient();
        if (!TeamTurretPool.IsNewerState(_haveSeq, _lastSeq, state.Seq)) return;

        _haveSeq = true;
        _lastSeq = state.Seq;
        _stateMaster = sender;
        TeamTurretCounts.StateReceived(hostEnabled: (state.Flags & FlagEnabled) != 0);

        _hostView.Clear();
        for (var i = 0; i < Math.Min((int)state.Count, MaxBots); i++)
        {
            var bot = i switch { 0 => state.Bot0, 1 => state.Bot1, 2 => state.Bot2, _ => state.Bot3 };
            var deployed = (state.DeployedMask & (1 << i)) != 0;
            _hostView.Add(new ViewEntry { Bot = bot, Deployed = deployed, Cooling = (state.CoolingMask & (1 << i)) != 0 });
            if (deployed) _pending.Remove(bot);
        }
    }

    // On the host: a client wants a bot's turret placed (or every bot's recalled).
    private static void OnRequest(ulong sender, Request request)
    {
        if (!SNet.IsMaster) return;
        if (!Plugin.BotsDeployOnShiftE.Value)
        {
            if (request.Kind == KindPlace) Reply(sender, request, TurretPlaceResult.Disabled, _hostSeq);
            return;
        }

        if (request.Kind == KindRecallBots)
        {
            HostRecall(sender, request.OwnToo != 0);
            return;
        }
        if (request.Kind != KindPlace) return;

        var position = new Vector3(request.Px, request.Py, request.Pz);
        var rotation = new Quaternion(request.Rx, request.Ry, request.Rz, request.Rw);
        var tag = $"Request from {Bots.PlayerName(sender)}";
        TurretPlaceResult result;
        uint seq;
        if (Finite(position) && Finite(rotation))
        {
            result = HostPlaceAndAnnounce(sender, request.Bot, new Pose(position, Normalized(rotation)), tag, out seq);
        }
        else
        {
            // A garbled spot: Failed like any other, so the requester's message (sits out) is true.
            Plugin.Logger.LogInfo($"{tag}: refused {TeamTurrets.Label(request.Bot)} - not a valid spot.");
            result = TurretPlaceResult.Failed;
            _failedUntil[request.Bot] = Time.unscaledTime + TeamTurretPool.FailedCooldownSeconds;
            seq = Send(Snapshot(true));
            TeamTurretCounts.AnnouncePlacement(TurretPlaceResult.Failed, sender, request.Bot);
        }
        Reply(sender, request, result, seq);
    }

    private static void Reply(ulong requester, Request request, TurretPlaceResult reason, uint stateSeq)
    {
        try
        {
            NetworkAPI.InvokeEvent(ResultEvent, new Result { Requester = requester, Bot = request.Bot, RequestId = request.Id, StateSeq = stateSeq, Reason = (byte)reason });
        }
        catch (Exception e)
        {
            Plugin.Logger.LogWarning($"Team turrets: couldn't answer a placement request. {e}");
        }
    }

    // On a client: the host's answer to our own request.
    private static void OnResult(ulong sender, Result result)
    {
        if (!FromMaster(sender)) return;
        if (SNet.LocalPlayer == null || result.Requester != SNet.LocalPlayer.Lookup) return;

        // Only this request's answer settles its pending entry - not an older request's, not a timer.
        if (_pending.TryGetValue(result.Bot, out var p) && p.Id == result.RequestId) _pending.Remove(result.Bot);

        // States older than the one that reflects this answer are dropped from now on.
        var floor = result.StateSeq - 1;
        if (TeamTurretPool.IsNewerState(_haveSeq, _lastSeq, floor))
        {
            _haveSeq = true;
            _lastSeq = floor;
        }

        var reason = (TurretPlaceResult)result.Reason;
        if (reason == TurretPlaceResult.Placed || reason == TurretPlaceResult.Taken)
        {
            // Down either way: mark it now rather than wait for the state packet.
            foreach (var v in _hostView) if (v.Bot == result.Bot) v.Deployed = true;
        }
        else if (reason == TurretPlaceResult.Failed)
        {
            foreach (var v in _hostView) if (v.Bot == result.Bot) v.Cooling = true;
        }
        else if (reason == TurretPlaceResult.Disabled)
        {
            TeamTurretCounts.HostSaysDisabled();
        }
        // A Failed is in everyone's event log too; the requester also gets the reason centre-screen.
        if (reason != TurretPlaceResult.Placed) TeamTurretCounts.ShowRefused(result.Bot, reason);
    }

    private static bool Finite(Vector3 v) => float.IsFinite(v.x) && float.IsFinite(v.y) && float.IsFinite(v.z);
    private static bool Finite(Quaternion q) => float.IsFinite(q.x) && float.IsFinite(q.y) && float.IsFinite(q.z) && float.IsFinite(q.w);

    private static Quaternion Normalized(Quaternion q)
    {
        var m = Mathf.Sqrt(q.x * q.x + q.y * q.y + q.z * q.z + q.w * q.w);
        return m < 1e-4f ? Quaternion.identity : new Quaternion(q.x / m, q.y / m, q.z / m, q.w / m);
    }
}
