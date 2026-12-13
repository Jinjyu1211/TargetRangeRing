using System.Numerics;
using Dalamud.Configuration;

namespace TargetRangeRing;

public enum RenderBackend
{
    ImGui,
    DirectX,
    VFX,
}

public sealed class Config : IPluginConfiguration
{
    public int Version { get; set; } = 19;

    public bool Enabled { get; set; } = true;
    public float Thickness { get; set; } = 1f;
    public float VfxThickness { get; set; } = 0.4f;
    public RenderBackend Backend { get; set; } = RenderBackend.ImGui;

    public Vector4 AutoAttackColor { get; set; } = new(1f, 0.8f, 0f, 0.8f);
    public Vector4 MaxAttackColor { get; set; } = new(0.3f, 0.7f, 0.3f, 0.8f);

    public bool CustomRingEnabled { get; set; }
    public float CustomRingDistance { get; set; } = 8f;
    public Vector4 CustomRingColor { get; set; } = new(0.9f, 0.4f, 0.4f, 0.8f);

    public Dictionary<uint, JobRingSettings> AdditionalJobs { get; set; } = new();

    public bool PlayerRingEnabled { get; set; } = true;
    public float PlayerRingSize { get; set; } = 0.5f;
    public Vector4 PlayerRingColor { get; set; } = new(0.2f, 0.6f, 1f, 0.9f);

    public bool ShowInCombat { get; set; }
    public bool ShowInInstance { get; set; }
    public bool ForceDisplay { get; set; }
    public bool AcrHintsEnabled;
    public int PositionBackend; // 0 follows target rings, 1 ImGui, 2 DX11, 3 VFX
    public bool PositionGuide = true;
    public bool PositionFill = true;
    public bool ReverseFill;
    public bool HideTrueNorth = true;
    public float PositionRange = 3f;
    public Vector4 PositionGood = new(0.15f, 1f, 0.3f, 0.95f);
    public Vector4 PositionBad = new(1f, 0.15f, 0.12f, 0.95f);
    public Vector4 PositionProgress = new(0.2f, 1f, 0.5f, 0.25f);
}

public sealed class JobRingSettings
{
    public List<CustomRingSettings> Rings { get; set; } = new() { new() };
}

public sealed class CustomRingSettings
{
    // Migration marker only: old generated presets are removed when loading.
    public string? PresetId { get; set; }
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public bool Enabled { get; set; } = true;
    // Empty conditions intentionally hide the circle, including migrated circles.
    public List<uint> RequiredBuffIds { get; set; } = new();
    public string Name { get; set; } = "";
    public VisibilityMode Visibility { get; set; }
    public int ShowDelayMs { get; set; }
    public int HideDelayMs { get; set; }
    public bool RequireAllBuffs { get; set; }
    public ShapeKind Shape { get; set; }
    public ShapeOrigin Origin { get; set; } = ShapeOrigin.Player;
    public float AngleDegrees { get; set; } // Fan angles must be explicitly supplied.
    public float Width { get; set; } = 4f;
    public uint ActionId { get; set; }
    public string ActionName { get; set; } = "";
    public float Distance { get; set; } = 25f;
    public Vector4 Color { get; set; } = new(0.9f, 0.4f, 0.4f, 0.8f);
}

public enum ShapeKind { RangeCircle, CircleArea, Fan, Line }
public enum ShapeOrigin { Player, Target }

public enum VisibilityMode { WhenMatched, WhenNotMatched, Always }
