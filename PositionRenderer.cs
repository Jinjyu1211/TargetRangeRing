using System.Numerics;
using PromeRotation;
using PromeRotation.Spatial.Drawing;
using PromeRotation.Spatial.Geometry;

namespace TargetRangeRing;

// Share the same quarter-circle samples between both projection paths.
internal static class GuideArc
{
    public const int Steps = 32;
    private static readonly Vector3[] unit = Create();
    private static Vector3[] Create()
    {
        var points = new Vector3[Steps + 1];
        for (int i = 0; i <= Steps; i++)
        {
            var (x, z) = MathF.SinCos((i - Steps / 2) * (MathF.PI / (2 * Steps)));
            points[i] = new(x, 0, z);
        }
        return points;
    }

    public static void Write(Span<Vector3> offsets, float direction, float radius)
    {
        var (s, c) = MathF.SinCos(direction);
        var forward = new Vector3(s, 0, c) * radius;
        var right = new Vector3(c, 0, -s) * radius;
        for (int i = 0; i <= Steps; i++)
            offsets[i] = right * unit[i].X + forward * unit[i].Z;
    }
}

internal readonly record struct GuideFrame(Vector3 Center, float Rotation, float Radius, bool Rear,
    Vector4 Color, float Progress, Vector4 Fill, bool Guide)
{
    public float Direction(int side) => Rotation + (Rear ? MathF.PI : side == 0 ? MathF.PI / 2 : -MathF.PI / 2);
}

internal sealed class PositionRenderer(TargetRingDrawer drawer)
{
    private readonly Part[] parts = [new(0), new(1), new(2), new(3), new(4), new(5)];
    private RenderBackend backend;
    private bool active;
    private long retryAt;

    public void Clear()
    {
        if (!active) return;
        foreach (var p in parts) p.Remove();
        active = false;
    }

    public bool Show(RenderBackend mode, GuideFrame frame)
    {
        if (mode != backend) { Clear(); backend = mode; retryAt = 0; }
        if (Environment.TickCount64 < retryAt) return false;
        var vfx = mode == RenderBackend.VFX ? drawer.PositionVfx() : null;
        if (mode == RenderBackend.VFX && vfx == null) return false;
        active = true;
        for (int side = 0; side < 2; side++)
        {
            float angle = frame.Direction(side);
            for (int part = 0; part < 3; part++)
            {
                var item = parts[side * 3 + part];
                if ((side == 1 && frame.Rear) || (part == 2 ? frame.Progress <= 0 : !frame.Guide))
                { item.Remove(); continue; }
                var center = frame.Center;
                float radius = frame.Radius;
                if (part == 1)
                {
                    center += new Vector3(MathF.Sin(angle), 0, MathF.Cos(angle)) * radius;
                    radius = 0.18f;
                }
                if (part == 2)
                {
                    // Bound DX geometry churn during recast without delaying any direction change.
                    radius *= vfx == null ? MathF.Round(frame.Progress * 100) * 0.01f : frame.Progress;
                }
                if (radius < 0.01f) { item.Remove(); continue; }
                if (!item.Show(vfx, center, radius, angle, part == 2 ? frame.Fill : frame.Color))
                { Clear(); retryAt = Environment.TickCount64 + 3000; return false; }
            }
        }
        return true;
    }

    private sealed class Part(int index)
    {
        private readonly string id = $"TargetRangeRing_Pos_{index}";
        private readonly int kind = index % 3;
        private VfxHandle? handle;
        private bool registered;
        private (Vector3 Center, float Radius, float Angle) shape;
        private IGeometryShape? geometry;
        private DrawStyle? style;

        public bool Show(VfxManager? vfx, Vector3 center, float radius, float angle, Vector4 color)
        {
            if (vfx != null)
            {
                if (handle == null && vfx.PositionPath(kind) is { } path)
                    handle = vfx.CreateCircle(path, center, radius, color, true);
                return handle != null && vfx.SetColor(handle, color, true) &&
                    vfx.SetMatrix(handle, center, radius, angle);
            }
            var next = (center, radius, angle);
            bool moved = geometry == null || shape != next;
            bool recolor = style == null || style.FillColor != color;
            if (registered && !moved && !recolor) return true;
            if (moved)
            {
                geometry = kind switch
                {
                    0 => Band(center, radius, angle),
                    1 => new CircleGeometry(center, radius),
                    _ => new FanGeometry(center, angle, radius, MathF.PI / 2)
                };
                shape = next;
            }
            if (recolor) style = new DrawStyle(color, null, 1f);
            if (!Plugin.Instance.DrawManager.Add(id, geometry!, style!, rendererType: RendererType.DirectX).IsValid)
                return false;
            registered = true;
            return true;
        }

        private static WorldPolygonGeometry Band(Vector3 center, float radius, float angle)
        {
            const int steps = GuideArc.Steps;
            Span<Vector3> offsets = stackalloc Vector3[steps + 1];
            GuideArc.Write(offsets, angle, radius);
            var points = new Vector3[2 * (steps + 1)];
            for (int i = 0; i <= steps; i++)
            {
                var delta = offsets[i];
                points[i] = center + delta;
                points[points.Length - 1 - i] = center + delta * 0.955f;
            }
            return new WorldPolygonGeometry(points);
        }

        public void Remove()
        {
            handle?.Dispose();
            handle = null;
            if (registered) Plugin.Instance.DrawManager.Remove(id);
            registered = false;
        }
    }
}
