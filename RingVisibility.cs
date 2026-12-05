using Dalamud.Game.ClientState.Objects.Types;
using PromeRotation.Helpers;

namespace TargetRangeRing;

internal static class RingVisibility
{
    // Invalid or cross-job IDs fail closed even if another selected buff matches.
    // Conditions never override the master/combat/duty gates in TargetRingDrawer.
    public static bool MeetsBuffConditions(uint jobId, CustomRingSettings ring, IBattleChara? player)
    {
        if (!ring.Enabled || player == null || !player.IsValid()) return false;
        if (ring.Visibility == VisibilityMode.Always) return true;
        if (ring.RequiredBuffIds.Count == 0) return false;
        bool any = false;
        bool all = true;
        foreach (uint id in ring.RequiredBuffIds)
        {
            if (!BuffCatalog.IsAllowed(jobId, id)) return false;
            bool present = StatusHelper.HasStatus(player, id);
            any |= present;
            all &= present;
        }
        bool matched = ring.RequireAllBuffs ? all : any;
        return ring.Visibility == VisibilityMode.WhenNotMatched ? !matched : matched;
    }
}

internal sealed class VisibilityTiming
{
    private bool _visible;
    private bool _desired;
    private long _changedAt;
    public bool Update(bool desired, int showDelay, int hideDelay, long now)
    {
        if (desired != _desired) { _desired = desired; _changedAt = now; }
        int delay = Math.Clamp(desired ? showDelay : hideDelay, 0, 60000);
        if (_visible != desired && now - _changedAt >= delay) _visible = desired;
        return _visible;
    }
}
