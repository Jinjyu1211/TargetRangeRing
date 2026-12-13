using System;
using ECommons.DalamudServices;

// Copy into your ACR. Create one client per rotation on the framework thread.
public sealed class PositionClient(string owner) : IDisposable
{
    private const string Prefix = "TargetRangeRing.V1.";
    private readonly Dalamud.Plugin.Ipc.ICallGateSubscriber<string, ulong, int, bool> rear =
        Svc.PluginInterface.GetIpcSubscriber<string, ulong, int, bool>(Prefix + "Rear");
    private readonly Dalamud.Plugin.Ipc.ICallGateSubscriber<string, ulong, int, bool> flank =
        Svc.PluginInterface.GetIpcSubscriber<string, ulong, int, bool>(Prefix + "Flank");
    private readonly Dalamud.Plugin.Ipc.ICallGateSubscriber<string, bool> clean =
        Svc.PluginInterface.GetIpcSubscriber<string, bool>(Prefix + "Clean");
    private long next;
    private ulong target;
    private bool? last;
    private int lastTtl;
    private long retry;
    private ulong failedTarget;
    private bool? failedDirection;

    public void Update(ulong targetId, bool? needsRear)
        => UpdatePlan(targetId, needsRear, null);

    // Send the first positional in the committed GCD plan. A prerequisite can
    // replace an old positional directly, without an intermediate Clean.
    public void UpdatePlan(ulong targetId, bool? currentRear, bool? followUpRear, int ttlMs = 750)
    {
        long now = Environment.TickCount64;
        bool? needsRear = targetId == 0 ? null : currentRear ?? followUpRear;
        ttlMs = Math.Clamp(ttlMs, 150, 5000);
        if (now < retry && targetId == failedTarget && needsRear == failedDirection) return;
        if (last == needsRear && (last == null || (target == targetId && lastTtl == ttlMs && now < next))) return;
        try
        {
            if (needsRear is bool back)
            {
                if (!(back ? rear : flank).InvokeFunc(owner, targetId, ttlMs))
                { Failed(targetId, needsRear, now + 100); return; }
            }
            else clean.InvokeFunc(owner);
            last = needsRear;
            retry = 0;
            lastTtl = ttlMs;
            target = targetId;
            next = now + 50;
        }
        catch (Exception)
        {
            // Optional provider missing or reloading. Never interrupt skill selection.
            Failed(targetId, needsRear, now + 250);
        }
    }

    private void Failed(ulong id, bool? direction, long until)
    {
        next = 0;
        failedTarget = id;
        failedDirection = direction;
        retry = until;
    }

    public void Dispose() => Update(0, null);
}
