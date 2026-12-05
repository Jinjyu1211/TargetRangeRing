using System.Numerics;
using PromeRotation;
using PromeRotation.Spatial.Drawing;
using PromeRotation.Spatial.Geometry;

namespace TargetRangeRing;

internal readonly record struct OverlayShape(ShapeKind Kind, Vector3 Center, float Rotation,
    float Length, float Width = 0, float Angle = 0)
{
    public bool IsValid => float.IsFinite(Center.X) && float.IsFinite(Center.Y) && float.IsFinite(Center.Z) &&
        float.IsFinite(Rotation) && float.IsFinite(Length) && Length > 0 && Length <= 250 &&
        (Kind is ShapeKind.CircleArea or ShapeKind.RangeCircle ||
         Kind == ShapeKind.Fan && float.IsFinite(Angle) && Angle > 0 && Angle <= MathF.Tau ||
         Kind == ShapeKind.Line && float.IsFinite(Width) && Width > 0 && Width <= 100);

    public IGeometryShape Create() => Kind switch
    {
        ShapeKind.Fan => new FanGeometry(Center, Rotation, Length, Angle),
        ShapeKind.Line => new RayRectangleGeometry(Center, Rotation, Width, Length),
        _ => new CircleGeometry(Center, Length),
    };
}

internal sealed class CachedOverlay(string id)
{
    private OverlayShape? _last;
    private IGeometryShape? _geometry;
    private DrawStyle? _style;
    private RendererType _renderer;
    private bool _registered;
    public void Invalidate() => _registered = false;
    public void Update(OverlayShape shape, Vector4 color, float thickness, RendererType renderer, bool fill = true)
    {
        if (!shape.IsValid) { Remove(); return; }
        bool geometryChanged = _last != shape;
        bool styleChanged = _style == null || _style.StrokeColor != color || _style.StrokeThickness != thickness ||
            (_style.FillColor != null) != fill;
        if (geometryChanged) { _geometry = shape.Create(); _last = shape; }
        if (styleChanged) _style = new DrawStyle(fill ? new Vector4(color.X, color.Y, color.Z, color.W * 0.12f) : null, color, thickness);
        if (_registered && !geometryChanged && !styleChanged && _renderer == renderer) return;
        _registered = Plugin.Instance.DrawManager.Add(id, _geometry!, _style!, rendererType: renderer).IsValid;
        _renderer = renderer;
    }
    public void Remove()
    {
        if (!_registered) return;
        Plugin.Instance.DrawManager.Remove(id);
        _registered = false;
    }
}

internal static class SkillShapeGeometry
{
    public static OverlayShape Describe(CustomRingSettings settings, Vector3 player, Vector3 target, float targetRotation)
    {
        var origin = settings.Origin == ShapeOrigin.Player ? player : target;
        float angle = settings.Origin == ShapeOrigin.Player
            ? MathF.Atan2(target.X - player.X, target.Z - player.Z) : targetRotation;
        return new(settings.Shape, origin, angle, settings.Distance, settings.Width, settings.AngleDegrees * MathF.PI / 180f);
    }
}
