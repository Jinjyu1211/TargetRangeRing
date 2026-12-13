using System.Numerics;
namespace Dalamud.Configuration { public interface IPluginConfiguration { int Version { get; set; } } }
namespace Dalamud.Game.ClientState.Conditions { public enum ConditionFlag { InCombat, BoundByDuty } }
namespace Dalamud.Game.ClientState.Objects.Types {
    public interface IGameObject { Vector3 Position { get; } float Rotation { get; } float HitboxRadius { get; } ulong GameObjectId { get; } uint EntityId { get; } bool IsValid(); }
    public interface IBattleChara : IGameObject { HashSet<uint> Buffs { get; } }
    public class Battle : IBattleChara {
        public HashSet<uint> Buffs { get; } = new();
        public float Rotation { get; set; }
        public Vector3 Position { get; set; } public float HitboxRadius { get; set; } = 1; public ulong GameObjectId { get; set; } = 1;
        public uint EntityId => (uint)GameObjectId;
        public bool IsValid() => true;
    }
}
namespace Dalamud.Game.ClientState.Objects.SubKinds {
    public interface IPlayerCharacter : Dalamud.Game.ClientState.Objects.Types.IBattleChara { }
    public class Player : Dalamud.Game.ClientState.Objects.Types.Battle, IPlayerCharacter { }
}
namespace PromeRotation.Spatial.Geometry {
    public sealed class WorldPolygonGeometry(Vector3[] points) : IGeometryShape { public Vector3 Position => points[0]; }
    public interface IGeometryShape { Vector3 Position { get; } }
    public sealed class CircleGeometry(Vector3 position, float radius) : IGeometryShape { public Vector3 Position { get; } = position; public float Radius { get; } = radius; }
    public sealed class FanGeometry(Vector3 position, float rotation, float radius, float angle) : IGeometryShape {
        public Vector3 Position { get; } = position; public float Rotation { get; } = rotation; public float Radius { get; } = radius; public float AngleRadians { get; } = angle;
    }
    public sealed class RayRectangleGeometry(Vector3 position, float rotation, float width, float length) : IGeometryShape {
        public Vector3 Position { get; } = position; public float Rotation { get; } = rotation; public float Width { get; } = width; public float Length { get; } = length;
    }
}
namespace PromeRotation.Spatial.Drawing {
    public enum RendererType { ImGui, DirectX }
    public sealed record DrawStyle(Vector4? FillColor, Vector4? StrokeColor, float StrokeThickness);
    public readonly record struct DrawHandle(string Id) { public bool IsValid => !string.IsNullOrEmpty(Id); }
    public sealed record Item(PromeRotation.Spatial.Geometry.IGeometryShape Geometry, DrawStyle Style, RendererType Renderer);
    public class DrawManager {
        public Dictionary<string, Item> Items { get; } = new(); public int Adds;
        public DrawHandle Add(string id, PromeRotation.Spatial.Geometry.IGeometryShape geometry, DrawStyle style, RendererType rendererType) {
            Adds++; Items[id] = new(geometry, style, rendererType); return new(id);
        }
        public void Remove(string id) => Items.Remove(id);
    }
}
namespace PromeRotation { public class Plugin { public static Plugin Instance { get; } = new(); public Spatial.Drawing.DrawManager DrawManager { get; } = new(); } }
namespace PromeRotation.Managers {
    public static class EventManager { public static event Action? OnBattleEnded; public static void End() { PromeRotation.Plugin.Instance.DrawManager.Items.Clear(); OnBattleEnded?.Invoke(); } }
}
namespace Lumina.Excel.Sheets { public struct Action { public sbyte Range => 0; public string Name => "测试技能"; public bool IsPvP => false; public byte CastType => 2; public byte EffectRange => 15; public bool TargetArea => false; public bool CanTargetSelf => true; public byte XAxisModifier => 0; } public class ExcelSheet<T> where T:struct { public T? GetRowOrDefault(uint id) => id == 16003 ? new T() : null; } }
namespace ECommons.DalamudServices {
    using Dalamud.Game.ClientState.Objects.Types;
    using Dalamud.Game.ClientState.Objects.SubKinds;
    using Dalamud.Game.ClientState.Conditions;
    public static class Svc {
        public static Dalamud.Plugin.Ipc.TestIpc PluginInterface { get; } = new();
        public static State PlayerState { get; } = new(); public static TargetState Targets { get; } = new();
        public static ObjectState Objects { get; } = new(); public static Conditions Condition { get; } = new();
        public static DataService Data { get; } = new(); public static Client ClientState { get; } = new(); public static Logger Log { get; } = new();
    }
    public class DataService { public Lumina.Excel.Sheets.ExcelSheet<Lumina.Excel.Sheets.Action> GetExcelSheet<T>() where T:struct => new(); }
    public class State { public Job ClassJob { get; } = new(); public bool IsLoaded => true; }
    public class Job { public uint RowId { get; set; } }
    public class TargetState { public IGameObject? Target { get; set; } }
    public class ObjectState { public IPlayerCharacter? LocalPlayer { get; set; } }
    public class Conditions { public bool this[ConditionFlag flag] { get => Values.GetValueOrDefault(flag); set => Values[flag] = value; } private Dictionary<ConditionFlag,bool> Values { get; } = new(); }
    public class Client { public event Action<uint>? TerritoryChanged; public void Change() { PromeRotation.Plugin.Instance.DrawManager.Items.Clear(); TerritoryChanged?.Invoke(1); } }
    public class Logger { public void Info(string message) { } public void Error(string message) { throw new Exception(message); } public void Error(Exception ex, string message) { throw new Exception(message, ex); } }
}
namespace TargetRangeRing {
    // Native VFX is outside these checks; target/player drawing uses the production drawer.
    public class VfxHandle : IDisposable {
        public static int ActiveCount { get; private set; }
        public VfxHandle() { ActiveCount++; }
        public bool Disposed { get; private set; }
        public void Dispose() { if (Disposed) return; Disposed = true; ActiveCount--; }
    }
    public class VfxManager : IDisposable {
        public bool IsReady => true; public bool Initialize() => true;
        public string GetOrRegisterDonut(float inner, float outer) => "donut";
        public string PositionPath(int kind) => $"part{kind}";
        public VfxHandle CreateCircle(string path, Vector3 center, float radius, Vector4 color, bool alpha = false) => new();
        public bool SetColor(VfxHandle handle, Vector4 color, bool alpha = false) => true;
        public bool SetMatrix(VfxHandle handle, Vector3 center, float radius, float rotation = 0) => true;
        public void Dispose() { }
    }
}

namespace PromeRotation.Helpers {
    public static class StatusHelper {
        public static bool HasStatus(Dalamud.Game.ClientState.Objects.Types.IBattleChara battleChara, uint statusId) => battleChara.Buffs.Contains(statusId);
    }
}
