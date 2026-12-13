using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Game.ClientState.Objects.Types;
using ECommons.DalamudServices;
using PromeRotation.Helpers;
using PromeRotation.Managers;

namespace TargetRangeRing;

internal sealed class PositionService : IDisposable
{
    private readonly Config c;
    private readonly PositionHints hints = new();
    private readonly Stack<Action> cleanup = new();
    private const string Prefix = "TargetRangeRing.V1.";
    private readonly object gate = new();
    private volatile bool ready;
    private uint job;
    private string status = "等待 ACR 提示";
    private long retry;
    private Hint preview;

    private readonly PositionRenderer renderer;
    private GuideFrame? immediate;
    private bool persistent;
    private static readonly string[] Modes = ["跟随目标圈", "ImGui", "DX11", "VFX"];
    private RenderBackend Mode => c.PositionBackend switch
    {
        1 => RenderBackend.ImGui, 2 => RenderBackend.DirectX, 3 => RenderBackend.VFX, _ => c.Backend
    };

    public PositionService(Config config, TargetRingDrawer drawer)
    {
        c = config;
        renderer = new(drawer);
        var pi = Svc.PluginInterface;
        try
        {
            var rear = pi.GetIpcProvider<string, ulong, int, bool>(Prefix + "Rear");
            rear.RegisterFunc((owner, target, ttl) => Submit(owner, target, ttl, true));
            cleanup.Push(rear.UnregisterFunc);
            var flank = pi.GetIpcProvider<string, ulong, int, bool>(Prefix + "Flank");
            flank.RegisterFunc((owner, target, ttl) => Submit(owner, target, ttl, false));
            cleanup.Push(flank.UnregisterFunc);
            var clean = pi.GetIpcProvider<string, bool>(Prefix + "Clean");
            clean.RegisterFunc(owner => { lock (gate) return hints.Clean(owner); });
            cleanup.Push(clean.UnregisterFunc);
            var check = pi.GetIpcProvider<bool>(Prefix + "IsReady");
            check.RegisterFunc(() => ready && c.Enabled && c.AcrHintsEnabled);
            cleanup.Push(check.UnregisterFunc);
            pi.UiBuilder.Draw += Draw;
            cleanup.Push(() => pi.UiBuilder.Draw -= Draw);
            Svc.ClientState.TerritoryChanged += Zone;
            cleanup.Push(() => Svc.ClientState.TerritoryChanged -= Zone);
            EventManager.OnBattleEnded += Reset;
            cleanup.Push(() => EventManager.OnBattleEnded -= Reset);
            ready = true;
        }
        catch { Dispose(); throw; }
    }

    private bool Submit(string owner, ulong target, int ttl, bool rear)
    {
        lock (gate) return ready && c.Enabled && c.AcrHintsEnabled &&
            hints.Set(owner, target, rear, ttl, Environment.TickCount64);
    }

    private void Zone(uint _) => Reset();
    private void Reset()
    {
        lock (gate) { hints.Clear(); preview = default; }
        immediate = null;
        renderer.Clear();
    }

    public void Dispose()
    {
        ready = false;
        Reset();
        while (cleanup.TryPop(out var remove))
            try { remove(); } catch (Exception ex) { Svc.Log.Error(ex, "[TargetRangeRing] 身位接口清理失败"); }
    }

    public bool Settings()
    {
        bool changed = ImGui.Checkbox("启用 ACR 身位提示", ref c.AcrHintsEnabled);
        ImGui.TextDisabled("由接入的 ACR 指定方向，遵循通用显示条件。");
        if (!c.AcrHintsEnabled) { Reset(); return changed; }
        changed |= ImGui.Combo("身位渲染方式", ref c.PositionBackend, Modes, Modes.Length);
        ImGui.Separator();
        ImGui.TextUnformatted(status);
        lock (gate)
        {
            if (hints.LastTime != 0)
                ImGui.TextUnformatted($"最近事件 · {hints.LastOwner} {hints.LastEvent}（{Environment.TickCount64 - hints.LastTime} ms 前）");
        }
        if (ImGui.Button("预览背面 5 秒")) Preview(true);
        ImGui.SameLine();
        if (ImGui.Button("预览侧面 5 秒")) Preview(false);
        ImGui.SameLine();
        if (ImGui.Button("结束预览")) preview = default;
        ImGui.Separator();
        changed |= ImGui.Checkbox("真北期间隐藏", ref c.HideTrueNorth);
        changed |= ImGui.SliderFloat("判定圈外延距离（米）", ref c.PositionRange, 0.5f, 10);
        changed |= ImGui.Checkbox("显示外弧与方向点", ref c.PositionGuide);
        if (c.PositionGuide)
        {
            changed |= ImGui.ColorEdit4("站位正确", ref c.PositionGood);
            changed |= ImGui.ColorEdit4("站位错误", ref c.PositionBad);
        }
        changed |= ImGui.Checkbox("显示 GCD 填充", ref c.PositionFill);
        if (c.PositionFill)
        {
            changed |= ImGui.Checkbox("反向缩小", ref c.ReverseFill);
            changed |= ImGui.ColorEdit4("填充颜色", ref c.PositionProgress);
        }
        if (!c.PositionGuide && !c.PositionFill) ImGui.TextDisabled("已关闭全部身位图形");
        return changed;
    }

    private void Preview(bool rear)
    {
        if (Svc.Targets.Target is { } target)
            preview = new("预览", target.GameObjectId, rear, Environment.TickCount64 + 5000, 1);
    }

    private void Draw()
    {
        if (immediate is not { } f || !ready) return;
        uint color = ImGui.ColorConvertFloat4ToU32(f.Color);
        Vector2 origin = default;
        bool fill = f.Progress > 0 && Svc.GameGui.WorldToScreen(f.Center, out origin);
        if (!fill && !f.Guide) return;
        Arc(f, 0, color, fill, origin);
        if (!f.Rear) Arc(f, 1, color, fill, origin);
    }

    public void Update()
    {
        immediate = null;
        if (!c.AcrHintsEnabled && !persistent) return;
        persistent = false;
        long now = Environment.TickCount64;
        if (!ready || now < retry) return;
        try { Render(now); }
        catch (Exception ex)
        {
            retry = now + 3000;
            status = "绘制失败，请检查日志";
            Svc.Log.Error(ex, "[TargetRangeRing] 身位绘制失败");
        }
        finally { if (!persistent) renderer.Clear(); }
    }

    private Hint previous;
    private string label = "";
    private void Render(long now)
    {
        lock (gate)
        {
            if (!hints.Any && preview.Until == 0)
            {
                job = 0;
                status = "等待 ACR 提示";
                return;
            }
        }
        if (!c.Enabled || !c.AcrHintsEnabled || !TargetRingDrawer.ShouldDisplay(c))
        { Reset(); status = "通用显示条件未满足或未启用"; return; }
        if (Svc.Objects.LocalPlayer is not { } player || player.IsDead ||
            Svc.Targets.Target is not IBattleNpc t || !t.IsValid() || t.IsDead || !t.IsTargetable)
        { Reset(); status = "请选择存活的敌方目标"; return; }
        uint current = player.ClassJob.RowId;
        if (job != 0 && job != current) Reset();
        job = current;
        if (!JobCatalog.IsDefault(current) && !(JobCatalog.CanAdd(current) && c.AdditionalJobs.ContainsKey(current)))
        { Reset(); status = "当前职业未启用"; return; }
        Hint hint;
        lock (gate)
        {
            hint = hints.Current(t.GameObjectId, now);
            if (preview.Until > now && preview.Target == t.GameObjectId) hint = preview;
            else preview = default;
        }
        if (hint.Order == 0) { status = "等待 ACR 提示"; return; }
        if (!TargetHelper.HasPositionalRequirement(t)) { status = "目标无身位要求"; return; }
        if (c.HideTrueNorth)
            foreach (var s in player.StatusList)
                if (s.StatusId == 1250) { status = "真北期间隐藏"; return; }
        if (previous.Owner != hint.Owner || previous.Rear != hint.Rear)
        {
            label = $"{hint.Owner} · {(hint.Rear ? "背面" : "侧面")}";
            previous = hint;
        }
        status = label;
        var center = t.Position;
        float rotation = t.Rotation;
        float radius = t.HitboxRadius + player.HitboxRadius + Math.Clamp(c.PositionRange, 0.5f, 10);
        if (!float.IsFinite(rotation) || !(radius > 0 && radius < 250)) return;
        bool correct = PositionHints.Matches(player.Position - center, rotation, hint.Rear);
        if (!float.IsFinite(center.X) || !float.IsFinite(center.Y) || !float.IsFinite(center.Z)) return;
        float progress = c.PositionFill ? PositionHints.Progress(ActionHelper.GetGcdTotal(), ActionHelper.GetGcdRemain(), c.ReverseFill) : 0;
        var frame = new GuideFrame(center, rotation, radius, hint.Rear, correct ? c.PositionGood : c.PositionBad,
            progress, c.PositionProgress, c.PositionGuide);
        if (Mode != RenderBackend.ImGui)
        {
            if (renderer.Show(Mode, frame)) { persistent = true; return; }
            status = Mode == RenderBackend.VFX ? "VFX 未就绪，暂用 ImGui" : "DX11 未就绪，暂用 ImGui";
        }
        immediate = frame;
    }

    // Project directly into the current frame. No persistent draw handles or per-frame geometry objects.
    private static void Arc(in GuideFrame f, int side, uint color, bool showFill, Vector2 origin)
    {
        var draw = ImGui.GetBackgroundDrawList();
        uint fill = showFill ? ImGui.ColorConvertFloat4ToU32(f.Fill) : 0;
        Span<Vector3> offsets = stackalloc Vector3[GuideArc.Steps + 1];
        GuideArc.Write(offsets, f.Direction(side), f.Radius);
        Vector2 last = default, lastFill = default;
        bool visible = false, filled = false;
        for (int i = 0; i <= GuideArc.Steps; i++)
        {
            var offset = offsets[i];
            if (showFill)
            {
                bool ok = Svc.GameGui.WorldToScreen(f.Center + offset * f.Progress, out Vector2 p);
                if (ok && filled) draw.AddTriangleFilled(origin, lastFill, p, fill);
                lastFill = p;
                filled = ok;
            }
            if (!f.Guide) continue;
            Vector2 point = lastFill;
            bool onScreen = showFill && f.Progress == 1 ? filled :
                Svc.GameGui.WorldToScreen(f.Center + offset, out point);
            if (onScreen && visible) draw.AddLine(last, point, color, 3f);
            if (onScreen && i == GuideArc.Steps / 2) draw.AddCircleFilled(point, 5f, color, 16);
            visible = onScreen;
            last = point;
        }
    }
}
