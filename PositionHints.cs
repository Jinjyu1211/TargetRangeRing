using System.Numerics;

namespace TargetRangeRing;

internal readonly record struct Hint(string Owner, ulong Target, bool Rear, long Until, long Order);

internal sealed class PositionHints
{
    private readonly Dictionary<string, Hint> active = new(StringComparer.Ordinal);
    private long order;
    public bool Any => active.Count != 0;
    public string LastEvent { get; private set; } = "未收到请求";
    public string LastOwner { get; private set; } = "";
    public long LastTime { get; private set; }

    private void Record(string owner, string reason, long now)
    {
        LastOwner = owner;
        LastEvent = reason;
        LastTime = now;
    }

    public bool Set(string owner, ulong target, bool rear, int ms, long now)
    {
        if (string.IsNullOrWhiteSpace(owner) || owner.Length > 80 || target is 0 or 0xE0000000 ||
            ms is < 50 or > 5000) return false;
        if (active.Count >= 32 && !active.ContainsKey(owner))
        {
            foreach (var h in active.Values)
                if (h.Until <= now) active.Remove(h.Owner);
            if (active.Count >= 32) return false;
        }
        active[owner] = new(owner, target, rear, now + ms, ++order);
        Record(owner, rear ? "收到背面" : "收到侧面", now);
        return true;
    }

    public Hint Current(ulong target, long now)
    {
        Hint result = default;
        foreach (var h in active.Values)
            if (h.Target != target || h.Until <= now)
            {
                active.Remove(h.Owner);
                Record(h.Owner, h.Target != target ? "目标 ID 不匹配" : "提示超时，未续期", now);
            }
            else if (h.Order > result.Order) result = h;
        return result;
    }

    public void Clear()
    {
        if (active.Count > 0) Record("", "状态切换，已重置", Environment.TickCount64);
        active.Clear();
    }
    public bool Clean(string owner)
    {
        if (owner == null || !active.Remove(owner)) return false;
        Record(owner, "ACR 主动清理", Environment.TickCount64);
        return true;
    }

    public static bool Matches(Vector3 delta, float rotation, bool rear)
    {
        float length = MathF.Sqrt(delta.X * delta.X + delta.Z * delta.Z);
        if (!(length > 0.001f)) return false;
        float dot = (delta.X * MathF.Sin(rotation) + delta.Z * MathF.Cos(rotation)) / length;
        return rear ? dot < -0.70710678f : MathF.Abs(dot) <= 0.70710678f;
    }

    public static float Progress(float total, float remaining, bool reverse)
    {
        if (!float.IsFinite(total) || !float.IsFinite(remaining) || total <= 0) return 0;
        float left = Math.Clamp(remaining / total, 0, 1);
        return reverse ? left : 1 - left;
    }
}
