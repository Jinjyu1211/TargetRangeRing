using System.Numerics;
using Dalamud.Game.ClientState.Conditions;
using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Game.ClientState.Objects.Types;
using ECommons.DalamudServices;
using PromeRotation;
using PromeRotation.Managers;
using PromeRotation.Spatial.Drawing;
using TargetRangeRing;
using PromeRotation.Spatial.Geometry;

const string playerId = "TargetRangeRing_Player";
const string autoId = "TargetRangeRing_Auto";
var manager = Plugin.Instance.DrawManager;
var player = new Player { HitboxRadius = 0.75f };
Svc.Objects.LocalPlayer = player;
var config = new Config();
var drawer = new TargetRingDrawer(config);
int checks = 0;
void Check(bool condition, string message) { if (!condition) throw new Exception(message); checks++; }
{
    using var owner = new TargetRingDrawer(new Config());
    var renderer = new PositionRenderer(owner);
    var f = new GuideFrame(Vector3.Zero, 0, 6, false, Vector4.One, 0.5f, Vector4.One, true);
    Check(renderer.Show(RenderBackend.DirectX, f) && manager.Items.Count == 6 &&
        manager.Items.Values.All(item => item.Renderer == RendererType.DirectX), "DX11 paired guides");
    int registrations = manager.Adds;
    renderer.Show(RenderBackend.DirectX, f);
    Check(manager.Adds == registrations, "Stable DX11 handles");
    for (int i = 1; i <= 300; i++)
        renderer.Show(RenderBackend.DirectX, f with { Progress = i / 300f });
    int fillAdds = manager.Adds - registrations;
    Check(fillAdds == 200, "Two flanks update only at 100 visible fill levels");
    Console.WriteLine($"DX11 simulated 300-frame recast: {fillAdds} fill registrations");
    Span<Vector3> arc = stackalloc Vector3[GuideArc.Steps + 1];
    foreach (float dir in new[] { 0f, 1.2f, -2.8f, MathF.PI })
    {
        GuideArc.Write(arc, dir, 12);
        for (int i = 0; i < arc.Length; i++)
        {
            float angle = dir + (i - 16) * MathF.PI / 64;
            if (Vector3.Distance(arc[i], new Vector3(MathF.Sin(angle), 0, MathF.Cos(angle)) * 12) > 0.00001f)
                throw new Exception("Arc projection changed");
        }
    }
    renderer.Show(RenderBackend.DirectX, f with { Rear = true });
    Check(manager.Items.Count == 3 && manager.Items["TargetRangeRing_Pos_2"].Geometry is FanGeometry rearFan &&
        rearFan.Radius == 3 && rearFan.Rotation == MathF.PI, "DX11 rear replaces flanks and scales fill");
    renderer.Show(RenderBackend.VFX, f);
    Check(manager.Items.Count == 0 && VfxHandle.ActiveCount == 6, "DX11 to VFX cleanup");
    renderer.Show(RenderBackend.VFX, f with { Rear = true, Progress = 0 });
    Check(VfxHandle.ActiveCount == 2, "Remove opposite side and empty fill");
    renderer.Show(RenderBackend.DirectX, f with { Guide = false });
    Check(VfxHandle.ActiveCount == 0 && manager.Items.Count == 2, "Switch back to DX fill only");
    renderer.Clear();
    Check(manager.Items.Count == 0, "Remove persistent hints");
}
{
    var ipc = Svc.PluginInterface;
    using var client = new PositionClient("sam");
    client.Update(7, true);
    Check(ipc.Hints.Current(7, 0).Rear, "Initial rear");
    ipc.Now = 10;
    client.UpdatePlan(7, null, false, 3000);
    var planned = ipc.Hints.Current(7, 2500);
    Check(planned.Owner == "sam" && !planned.Rear, "Prerequisite replaces rear with flank across GCD");
    ipc.Now = 2510;
    client.UpdatePlan(7, true, false);
    Check(ipc.Hints.Current(7, 2510).Rear, "Current positional takes priority");
    ipc.Reject = true;
    client.Update(7, false);
    ipc.Reject = false;
    client.Update(8, false);
    Check(ipc.Hints.Current(8, 2510).Owner == "sam", "New target bypasses failed request cooldown");
    client.Update(0, null);
    Check(ipc.Hints.Current(8, 2510) == default && ipc.Hints.LastEvent == "ACR 主动清理", "Explicit clean");
    client.Update(8, false);
    Check(ipc.Hints.Current(8, 3000).Owner == "sam" && ipc.Hints.Current(8, 3260) == default, "Brief gap tolerated, stale hint expires");
}
{
    var requests = new PositionHints();
    Check(!requests.Set("", 1, true, 300, 0) && !requests.Set("a", 0, true, 300, 0)
        && !requests.Set("a", 1, true, 5001, 0), "Reject invalid positional requests");
    requests.Set("a", 1, true, 300, 0);
    requests.Set("b", 1, false, 100, 0);
    Check(requests.Current(1, 99).Owner == "b" && requests.Current(1, 100).Owner == "a", "Newest live hint wins");
    requests.Set("b", 1, false, 300, 101);
    Check(requests.Clean("b") && requests.Current(1, 110).Rear, "Clean is isolated");
    requests.Set("a", 1, false, 300, 120);
    Check(!requests.Current(1, 125).Rear && requests.Current(1, 125).Owner == "a", "Replace direction");
    Check(requests.Current(2, 130) == default && requests.Current(1, 140) == default, "No hint revival after retarget");
    Check(PositionHints.Matches(-Vector3.UnitZ, 0, true) && !PositionHints.Matches(Vector3.UnitZ, 0, true), "Rear vs front");
    Check(PositionHints.Matches(Vector3.UnitX, 0, false) && PositionHints.Matches(-Vector3.UnitX, 0, false), "Both flanks");
    Check(PositionHints.Matches(-Vector3.UnitX, MathF.PI / 2, true) && !PositionHints.Matches(Vector3.Zero, 0, false), "Rotation and center");
    Check(PositionHints.Progress(2, 0.5f, false) == 0.75f && PositionHints.Progress(2, 0.5f, true) == 0.25f
        && PositionHints.Progress(0, 0, false) == 0, "GCD progress");
}
drawer.Update();
Check(manager.Items.Count == 1 && manager.Items.ContainsKey(playerId), "Player must render without target or melee job");
var initial = manager.Items[playerId];
Check(initial.Style.FillColor == config.PlayerRingColor && initial.Style.StrokeColor == null && initial.Renderer == RendererType.ImGui, "Player must be an ImGui filled circle");
Check(((CircleGeometry)initial.Geometry).Radius == 0.5f, "Default radius");
int adds = manager.Adds;
for (int i = 0; i < 1000; i++) drawer.Update();
Check(manager.Adds == adds, "Stationary player must not be registered each frame");
player.Position = new Vector3(3, 0, 2); drawer.Update();
Check(manager.Items[playerId].Geometry.Position == player.Position && ReferenceEquals(initial.Style, manager.Items[playerId].Style), "Movement must update geometry and reuse style");
config.PlayerRingSize = 1.2f; config.PlayerRingColor = Vector4.One; drawer.Update();
Check(((CircleGeometry)manager.Items[playerId].Geometry).Radius == 1.2f && manager.Items[playerId].Style.FillColor == Vector4.One, "Player size and color changes");
Svc.PlayerState.ClassJob.RowId = 19; Svc.Targets.Target = new Battle(); drawer.Update();
Check(manager.Items.Count == 3 && Math.Abs(((CircleGeometry)manager.Items[autoId].Geometry).Radius - 4.85f) < 0.0001f, "Target uses actual player hitbox");
Svc.Targets.Target = new Battle { GameObjectId = 2 }; drawer.Update();
Check(manager.Items.ContainsKey(playerId), "Target switch must preserve player");
Svc.Targets.Target = null; drawer.Update();
Check(manager.Items.Count == 1 && manager.Items.ContainsKey(playerId), "Target loss must preserve player");
config.ShowInCombat = true; drawer.Update(); Check(manager.Items.Count == 0, "Combat filter");
Svc.Condition[ConditionFlag.InCombat] = true; drawer.Update(); Check(manager.Items.ContainsKey(playerId), "Combat filter satisfied");
config.ShowInInstance = true; drawer.Update(); Check(manager.Items.Count == 0, "Filters combine with AND");
Svc.Condition[ConditionFlag.BoundByDuty] = true; drawer.Update(); Check(manager.Items.ContainsKey(playerId), "Both filters satisfied");
Svc.Condition[ConditionFlag.InCombat] = false; config.ForceDisplay = true; drawer.Update(); Check(manager.Items.ContainsKey(playerId), "Force display bypasses filters");
config.Enabled = false; drawer.Update(); Check(manager.Items.Count == 0, "Force must not bypass master disable");
config.Enabled = true; config.PlayerRingEnabled = false; drawer.Update(); Check(manager.Items.Count == 0, "Player disable");
config.PlayerRingEnabled = true; drawer.Update();
EventManager.End(); drawer.Update(); Check(manager.Items.ContainsKey(playerId), "Restore after battle cleanup");
Svc.ClientState.Change(); drawer.Update(); Check(manager.Items.ContainsKey(playerId), "Restore after territory cleanup");
Svc.Objects.LocalPlayer = null; drawer.Update(); Check(manager.Items.Count == 0, "Logout removes player");
Svc.Objects.LocalPlayer = player; config.PlayerRingSize = float.NaN; drawer.Update(); Check(manager.Items.Count == 0, "Invalid radius removes player");
config.PlayerRingSize = 0.5f; config.Backend = RenderBackend.VFX; drawer.Update();
Check(manager.Items[playerId].Renderer == RendererType.ImGui, "Player remains ImGui with VFX target backend");
drawer.Dispose(); Check(manager.Items.Count == 0, "Dispose removes player");
drawer.Update(); Check(manager.Items.Count == 0, "Disposed drawer stays inactive");
// Default and manually added jobs must remain independent across job switches.
Check(JobCatalog.IsDefault(43), "Beastmaster 43 must be enabled by default");
foreach (uint baseId in new uint[] { 1, 2, 3, 4, 5, 6, 7, 26, 29 })
    Check(!JobCatalog.CanAdd(baseId) && !JobCatalog.IsDefault(baseId), "Base classes must be excluded");
Check(!JobCatalog.CanAdd(8) && !JobCatalog.CanAdd(999), "Gathering/crafting and unknown jobs excluded");
var customConfig = new Config { ForceDisplay = true, PlayerRingEnabled = false, CustomRingEnabled = true };
var whm = new JobRingSettings();
whm.Rings[0].RequiredBuffIds.Add(157);
player.Buffs.Add(157);
whm.Rings.Add(new CustomRingSettings { Distance = 15, Color = new Vector4(1, 0, 0, 1), RequiredBuffIds = new() { 157 } });
customConfig.AdditionalJobs.Add(24, whm);
var extraDrawer = new TargetRingDrawer(customConfig);
Svc.PlayerState.ClassJob.RowId = 24;
Svc.Targets.Target = new Battle();
extraDrawer.Update();
Check(manager.Items.Count == 2 && !manager.Items.ContainsKey(autoId), "Added job has only its own two circles");
var firstExtra = manager.Items[$"TargetRangeRing_Job24_{whm.Rings[0].Id}"];
Check(Math.Abs(((CircleGeometry)firstExtra.Geometry).Radius - (1.75f + 25f * 23f / 22f)) < 0.0001f, "Extra radius uses calibrated distance and actual hitboxes");
adds = manager.Adds; extraDrawer.Update(); Check(adds == manager.Adds, "Extra stationary circles reuse registration");
whm.Rings[0].Distance = 10; extraDrawer.Update();
Check(((CircleGeometry)manager.Items[$"TargetRangeRing_Job24_{whm.Rings[0].Id}"].Geometry).Radius != ((CircleGeometry)firstExtra.Geometry).Radius, "Distance edits update extra circle");
whm.Rings[0].Enabled = false; extraDrawer.Update(); Check(manager.Items.Count == 1, "Disabled extra circle removed");
whm.Rings.RemoveAt(1); extraDrawer.Update(); Check(manager.Items.Count == 0, "Deleted extra circle removed");
whm.Rings[0].Enabled = true; extraDrawer.Update();
Svc.PlayerState.ClassJob.RowId = 43; extraDrawer.Update();
Check(manager.Items.Count == 3 && manager.Items.ContainsKey(autoId), "Job switch to BST cleans extra circles and restores default circles");
Svc.PlayerState.ClassJob.RowId = 24; extraDrawer.Update();
Check(manager.Items.Count == 1 && !manager.Items.ContainsKey(autoId), "Job switch back cleans default circles");
EventManager.End(); extraDrawer.Update(); Check(manager.Items.Count == 1, "Extra circles restored after battle end");
Svc.ClientState.Change(); extraDrawer.Update(); Check(manager.Items.Count == 1, "Extra circles restored after territory change");
customConfig.Backend = RenderBackend.DirectX; extraDrawer.Update();
Check(manager.Items.Values.All(x => x.Renderer == RendererType.DirectX), "Extra circles support DirectX");
customConfig.Backend = RenderBackend.VFX; extraDrawer.Update(); Check(manager.Items.Count == 0, "Switch to VFX removes extra overlay circles");
customConfig.Backend = RenderBackend.ImGui; extraDrawer.Update(); Check(manager.Items.Count == 1, "Switch from VFX restores overlay circles");
customConfig.AdditionalJobs.Remove(24); extraDrawer.Update(); Check(manager.Items.Count == 0, "Removing job cleans its circles");
customConfig.AdditionalJobs[2] = new(); Svc.PlayerState.ClassJob.RowId = 2; extraDrawer.Update();
Check(manager.Items.Count == 0, "Even manually injected base job is blocked");
customConfig.AdditionalJobs[24] = whm; Svc.PlayerState.ClassJob.RowId = 24;
whm.Rings[0].Distance = float.NaN; extraDrawer.Update(); Check(manager.Items.Count == 0, "Invalid extra distance rejected");
whm.Rings[0].Distance = 20; extraDrawer.Update(); Check(manager.Items.Count == 1, "Corrected extra distance restores circle");
extraDrawer.Dispose(); Check(manager.Items.Count == 0, "Extra circles cleaned on dispose");

// Buff conditions are per ring/job, fail closed, and cannot bypass general gates.
player.Buffs.Clear();
var buffConfig = new Config { PlayerRingEnabled = false };
var buffProfile = new JobRingSettings();
var buffRing = buffProfile.Rings[0];
buffConfig.AdditionalJobs[24] = buffProfile;
Svc.PlayerState.ClassJob.RowId = 24;
Svc.Targets.Target = new Battle();
var buffDrawer = new TargetRingDrawer(buffConfig);
buffDrawer.Update();
Check(manager.Items.Count == 0, "Unconfigured circle is hidden by default");
buffRing.RequiredBuffIds.Add(157); buffDrawer.Update();
Check(manager.Items.Count == 0, "Selected but absent buff hides circle");
((Battle)Svc.Targets.Target).Buffs.Add(157); buffDrawer.Update();
Check(manager.Items.Count == 0, "Target status must not satisfy self buff condition");
player.Buffs.Add(157); buffDrawer.Update();
Check(manager.Items.Count == 1, "Self buff appearance shows circle");
adds = manager.Adds;
for (int i = 0; i < 1000; i++) buffDrawer.Update();
Check(manager.Adds == adds, "Stable matched buff does not re-register circle");
buffRing.RequiredBuffIds.Add(1217); buffDrawer.Update();
Check(manager.Items.Count == 1, "Any mode accepts a single matching buff");
buffRing.RequireAllBuffs = true; buffDrawer.Update();
Check(manager.Items.Count == 0, "All mode hides until every buff is present");
player.Buffs.Add(1217); buffDrawer.Update();
Check(manager.Items.Count == 1, "All mode shows with every buff present");
player.Buffs.Remove(157); buffDrawer.Update();
Check(manager.Items.Count == 0, "Expiry of one required buff hides all-mode circle");
buffRing.RequireAllBuffs = false; buffDrawer.Update();
Check(manager.Items.Count == 1, "Switching to any mode evaluates immediately");
buffRing.RequiredBuffIds.Add(1249); player.Buffs.Add(1249); buffDrawer.Update();
Check(manager.Items.Count == 0, "RDM buff cannot be injected into WHM conditions");
buffRing.RequiredBuffIds.Remove(1249);
buffRing.RequiredBuffIds.Add(999999); buffDrawer.Update();
Check(manager.Items.Count == 0, "Unknown buff fails closed even in any mode");
buffRing.RequiredBuffIds.Remove(999999);
buffConfig.ShowInCombat = true; Svc.Condition[ConditionFlag.InCombat] = false; buffDrawer.Update();
Check(manager.Items.Count == 0, "Matching buff cannot override combat gate");
Svc.Condition[ConditionFlag.InCombat] = true;
buffConfig.ShowInInstance = true; Svc.Condition[ConditionFlag.BoundByDuty] = false; buffDrawer.Update();
Check(manager.Items.Count == 0, "Matching buff cannot override duty gate");
Svc.Condition[ConditionFlag.BoundByDuty] = true; buffDrawer.Update();
Check(manager.Items.Count == 1, "Matching buff plus satisfied general gates shows circle");
buffConfig.Enabled = false; buffDrawer.Update(); Check(manager.Items.Count == 0, "Matching buff cannot override master disable");
buffConfig.Enabled = true; buffConfig.ForceDisplay = true; player.Buffs.Clear(); buffDrawer.Update();
Check(manager.Items.Count == 0, "General force-display does not bypass required buffs");
player.Buffs.Add(157); buffConfig.Backend = RenderBackend.DirectX; buffDrawer.Update();
Check(manager.Items.Count == 1 && manager.Items.Values.First().Renderer == RendererType.DirectX, "Buff condition applies to DirectX");
player.Buffs.Clear(); buffDrawer.Update(); Check(manager.Items.Count == 0, "Buff expiry removes DirectX circle");
player.Buffs.Add(157); buffConfig.Backend = RenderBackend.VFX; buffDrawer.Update();
Check(VfxHandle.ActiveCount == 1, "Buff condition creates VFX when matched");
adds = VfxHandle.ActiveCount; buffDrawer.Update(); Check(VfxHandle.ActiveCount == adds, "Matched VFX is reused");
player.Buffs.Clear(); buffDrawer.Update(); Check(VfxHandle.ActiveCount == 0, "Buff expiry disposes VFX immediately");
player.Buffs.Add(157); buffDrawer.Update(); Check(VfxHandle.ActiveCount == 1, "Buff reappearance recreates VFX");
buffRing.RequiredBuffIds.Clear(); buffDrawer.Update(); Check(VfxHandle.ActiveCount == 0, "Removing last condition disposes VFX");
buffRing.RequiredBuffIds.Add(157); buffDrawer.Update();
Svc.Targets.Target = null; buffDrawer.Update(); Check(VfxHandle.ActiveCount == 0, "Target loss cleans conditional VFX");
Svc.Targets.Target = new Battle(); buffDrawer.Update();
buffRing.Enabled = false; buffDrawer.Update(); Check(VfxHandle.ActiveCount == 0, "Ring disable still takes precedence");
buffRing.Enabled = true; buffDrawer.Update(); buffDrawer.Dispose();
Check(VfxHandle.ActiveCount == 0 && manager.Items.Count == 0, "Dispose cleans conditional drawing/VFX");
foreach (var job in JobCatalog.Jobs)
{
    if (!JobCatalog.CanAdd(job.Id)) continue;
    Check(BuffCatalog.ForJob(job.Id).Count > 0, "Every additional job has a curated buff group");
    Check(BuffCatalog.ForJob(job.Id).Select(x => x.Id).Distinct().Count() == BuffCatalog.ForJob(job.Id).Count, "No duplicate IDs in a job group");
}
Check(!BuffCatalog.IsAllowed(35, 2560) && !BuffCatalog.IsAllowed(27, 16517), "Lost action and misidentified action ID excluded");
Check(BuffCatalog.IsAllowed(24, 167) && BuffCatalog.IsAllowed(35, 167), "Role Swiftcast shared only in relevant job groups");
Check(!BuffCatalog.IsAllowed(31, 167), "Caster role buff is not offered to MCH");
BuffCatalog.Localize(id => id == 157 ? null : "Local status " + id);
Check(!BuffCatalog.IsAllowed(24, 157), "Missing client sheet status is unavailable");
Check(BuffCatalog.Label(24, 1217).Contains("Local status"), "Status names use local sheet labels");
BuffCatalog.Localize(id => "Status " + id);

// Skill areas use raw dimensions and support circle/fan/line with explicit origin.
var shapeConfig = new Config { PlayerRingEnabled = false, ForceDisplay = true, Backend = RenderBackend.VFX };
var shapeProfile = new JobRingSettings(); var shapeSettings = shapeProfile.Rings[0];
shapeSettings.RequiredBuffIds.Add(157); shapeSettings.Shape = ShapeKind.Line; shapeSettings.Distance = 25; shapeSettings.Width = 4;
shapeConfig.AdditionalJobs[24] = shapeProfile;
Svc.PlayerState.ClassJob.RowId = 24; player.Position = Vector3.Zero; player.Buffs.Clear(); player.Buffs.Add(157);
var shapeTarget = new Battle { Position = new Vector3(0,0,10), Rotation = 1 }; Svc.Targets.Target = shapeTarget;
var shapeDrawer = new TargetRingDrawer(shapeConfig); shapeDrawer.Update();
var shapeItem = manager.Items.Values.Single();
Check(shapeItem.Geometry is RayRectangleGeometry line && line.Length == 25 && line.Width == 4 && line.Position == player.Position, "Line area uses raw dimensions and player origin");
Check(shapeItem.Renderer == RendererType.ImGui && VfxHandle.ActiveCount == 0, "Non-circular VFX setting falls back to ImGui without native VFX");
adds = manager.Adds; shapeDrawer.Update(); Check(manager.Adds == adds, "Stationary shape reused");
shapeTarget.Position = new Vector3(10,0,0); shapeDrawer.Update();
Check(Math.Abs(((RayRectangleGeometry)manager.Items.Values.Single().Geometry).Rotation - MathF.PI/2) < 0.0001f, "Player-origin shape follows target direction");
shapeSettings.Shape = ShapeKind.Fan; shapeSettings.AngleDegrees = 0; shapeDrawer.Update(); Check(manager.Items.Count == 0, "Unknown fan angle hides geometry");
shapeSettings.AngleDegrees = 90; shapeSettings.Distance = 12; shapeDrawer.Update();
Check(manager.Items.Values.Single().Geometry is FanGeometry fan && fan.Radius == 12 && Math.Abs(fan.AngleRadians - MathF.PI/2) < 0.0001f, "Fan dimensions are raw radius and full angle");
shapeSettings.Origin = ShapeOrigin.Target; shapeDrawer.Update();
Check(manager.Items.Values.Single().Geometry.Position == shapeTarget.Position && ((FanGeometry)manager.Items.Values.Single().Geometry).Rotation == 1, "Target-origin fan uses target rotation");
shapeSettings.Shape = ShapeKind.CircleArea; shapeSettings.Distance = 5; shapeDrawer.Update();
Check(((CircleGeometry)manager.Items.Values.Single().Geometry).Radius == 5, "Area circle does not add hitboxes or calibration");
shapeSettings.Shape = ShapeKind.RangeCircle; shapeDrawer.Update(); Check(VfxHandle.ActiveCount == 1 && manager.Items.Count == 0, "Switching shape back to range restores VFX and removes overlay");
shapeSettings.Shape = ShapeKind.Line; shapeDrawer.Update(); Check(VfxHandle.ActiveCount == 0 && manager.Items.Count == 1, "Switching VFX range to area removes old VFX");
player.Buffs.Clear(); shapeDrawer.Update(); Check(manager.Items.Count == 0, "Buff gate applies to non-circular area");
shapeDrawer.Dispose();
Check(!new OverlayShape(ShapeKind.Line, Vector3.Zero, 0, 25, float.NaN).IsValid, "Invalid area width rejected");
Check(!new OverlayShape(ShapeKind.Fan, Vector3.Zero, 0, 12, Angle: 7).IsValid, "Fan above full circle rejected");

// Buff-to-action candidates do not silently reinterpret typed Action IDs.
var dancerRing = new CustomRingSettings { ActionId = 1818, Distance = 7 };
SkillShapeImport.Apply(dancerRing);
Check(dancerRing.ActionId == 1818 && dancerRing.Distance == 7, "Unknown Action ID remains unchanged without silent status conversion");
dancerRing.ActionId = SkillLinks.All.Single(x => x.JobId == 38 && x.BuffId == 1818).ActionId;
SkillShapeImport.Apply(dancerRing);
Check(dancerRing.ActionId == 16003 && dancerRing.Shape == ShapeKind.CircleArea && dancerRing.Distance == 15, "Explicit Dancer association imports Standard Finish 15y");
Check(SkillLinks.All.Select(x => x.JobId).Distinct().Count() == 12, "All additional jobs have reviewed association candidates");
foreach (var link in SkillLinks.All) Check(BuffCatalog.IsAllowed(link.JobId, link.BuffId), "Skill associations are scoped to job buffs");

var selfConfig = new Config { PlayerRingEnabled = false, ForceDisplay = true };
var selfProfile = new JobRingSettings(); var selfRing = selfProfile.Rings[0];
selfRing.RequiredBuffIds.Add(1818); selfRing.Shape = ShapeKind.CircleArea; selfRing.Origin = ShapeOrigin.Player; selfRing.Distance = 15;
selfConfig.AdditionalJobs[38] = selfProfile; Svc.PlayerState.ClassJob.RowId = 38; Svc.Targets.Target = null;
player.Buffs.Clear(); player.Buffs.Add(1818); var selfDrawer = new TargetRingDrawer(selfConfig); selfDrawer.Update();
Check(manager.Items.Count == 1 && ((CircleGeometry)manager.Items.Values.Single().Geometry).Radius == 15, "Dancer self circle renders with active buff and no target");
adds=manager.Adds;selfDrawer.Update();Check(manager.Adds==adds,"Self circle without target reuses registration");
player.Buffs.Clear(); selfDrawer.Update(); Check(manager.Items.Count == 0, "Self circle hides when buff ends");
player.Buffs.Add(1818); selfConfig.Enabled=false; selfDrawer.Update(); Check(manager.Items.Count == 0,"Self circle still obeys master gate");
selfDrawer.Dispose();

var timing = new VisibilityTiming();
Check(!timing.Update(true,100,200,0),"Show delay begins hidden");
Check(timing.Update(true,100,200,100),"Show after stable matching interval");
Check(timing.Update(false,100,200,110),"Hide delay retains display");
Check(!timing.Update(false,100,200,310),"Hide after stable unmatched interval");
var inverse = new CustomRingSettings { Visibility = VisibilityMode.WhenNotMatched, RequiredBuffIds = new(){1818} };
player.Buffs.Clear();Check(RingVisibility.MeetsBuffConditions(38,inverse,player),"Inverse displays with absent buff");
player.Buffs.Add(1818);Check(!RingVisibility.MeetsBuffConditions(38,inverse,player),"Inverse hides with present buff");
inverse.RequiredBuffIds.Clear();Check(!RingVisibility.MeetsBuffConditions(38,inverse,player),"Empty inverse stays hidden");
inverse.Visibility=VisibilityMode.Always;Check(RingVisibility.MeetsBuffConditions(38,inverse,player),"Always requires no buff");
inverse.Enabled=false;Check(!RingVisibility.MeetsBuffConditions(38,inverse,player),"Always still respects enabled");

// Isolated file storage: preserve host config, migrate only recognizable legacy settings.
var testFolder = Path.Combine(Path.GetTempPath(), "TargetRangeRingChecks_" + Guid.NewGuid().ToString("N"));
Directory.CreateDirectory(testFolder);
try
{
    var ownPath = Path.Combine(testFolder, "TargetRangeRing.config.json");
    var legacyPath = Path.Combine(testFolder, "PromeRotation.json");
    const string hostJson = "{\"EnableAcr\": 2}";
    File.WriteAllText(legacyPath, hostJson);
    Check(ConfigStore.Load(ownPath, legacyPath).AdditionalJobs.Count == 0, "Host config is not imported as ring settings");
    var saved = new Config(); saved.AdditionalJobs[24] = whm;
    saved.AutoAttackColor = new Vector4(0.1f, 0.2f, 0.3f, 0.4f);
    ConfigStore.Save(ownPath, saved);
    var loaded = ConfigStore.Load(ownPath, legacyPath);
    Check(loaded.AutoAttackColor == saved.AutoAttackColor && loaded.AdditionalJobs[24].Rings[0].Distance == 20, "Config vectors and job settings round trip");
    Check(File.ReadAllText(legacyPath) == hostJson, "Host file stays untouched");
    whm.Rings[0].RequiredBuffIds = new() { 157, 1217 };
    whm.Rings[0].RequireAllBuffs = true;
    ConfigStore.Save(ownPath, saved); loaded = ConfigStore.Load(ownPath, legacyPath);
    Check(loaded.AdditionalJobs[24].Rings[0].RequireAllBuffs && loaded.AdditionalJobs[24].Rings[0].RequiredBuffIds.SequenceEqual(new uint[] { 157, 1217 }), "Buff conditions round trip");
    File.WriteAllText(ownPath, "{\"Version\":13,\"AdditionalJobs\":{\"24\":{\"Rings\":[{\"Enabled\":true,\"Distance\":25}]}}}");
    loaded = ConfigStore.Load(ownPath, legacyPath);
    Check(loaded.Version == 19 && loaded.AdditionalJobs[24].Rings[0].RequiredBuffIds.Count == 0, "Migrated circles have no automatic always-visible bypass");
    whm.Rings[0].RequiredBuffIds = new() { 157, 157, 0 };
    ConfigStore.Save(ownPath, saved); loaded = ConfigStore.Load(ownPath, legacyPath);
    Check(loaded.AdditionalJobs[24].Rings[0].RequiredBuffIds.SequenceEqual(new uint[] { 157 }), "Config normalizes duplicate and zero buff IDs");
    File.Delete(ownPath);
    File.WriteAllText(legacyPath, "{\"Version\":12,\"CustomRingDistance\":6,\"AutoAttackColor\":{\"X\":1,\"Y\":0,\"Z\":0,\"W\":1}}");
    loaded = ConfigStore.Load(ownPath, legacyPath);
    Check(loaded.Version == 19 && loaded.CustomRingDistance == 6 && loaded.AutoAttackColor == new Vector4(1,0,0,1), "Legacy ring settings migrate without host writes");
    saved.AdditionalJobs[2] = new();
    whm.Rings.Add(new CustomRingSettings { Id = whm.Rings[0].Id });
    ConfigStore.Save(ownPath, saved); loaded = ConfigStore.Load(ownPath, legacyPath);
    Check(!loaded.AdditionalJobs.ContainsKey(2) && loaded.AdditionalJobs[24].Rings.Select(r => r.Id).Distinct().Count() == loaded.AdditionalJobs[24].Rings.Count, "Loaded settings reject base jobs and repair duplicate IDs");
    saved.AdditionalJobs[24].Rings.Add(new CustomRingSettings { PresetId = "job24-status3879-action37009", Enabled = true });
    ConfigStore.Save(ownPath, saved); loaded = ConfigStore.Load(ownPath, legacyPath);
    Check(loaded.AdditionalJobs[24].Rings.All(r => r.PresetId == null), "Old generated presets are removed during migration");
    Check(loaded.AdditionalJobs[24].Rings.Count == saved.AdditionalJobs[24].Rings.Count - 1, "Manual rings survive preset removal");
    saved.AdditionalJobs[24].Rings[0].Shape = ShapeKind.Fan;
    saved.AdditionalJobs[24].Rings[0].AngleDegrees = 120;
    saved.AdditionalJobs[24].Rings[0].Origin = ShapeOrigin.Target;
    ConfigStore.Save(ownPath, saved); loaded = ConfigStore.Load(ownPath, legacyPath);
    Check(loaded.AdditionalJobs[24].Rings[0].Shape == ShapeKind.Fan && loaded.AdditionalJobs[24].Rings[0].AngleDegrees == 120 && loaded.AdditionalJobs[24].Rings[0].Origin == ShapeOrigin.Target, "Shape settings round trip");
    File.WriteAllText(ownPath, "{\"Version\":17,\"PositionalsEnabled\":true,\"PositionalMode\":4,\"AcrOwner\":\"old\",\"PositionalCorrectColor\":{\"X\":1},\"Thickness\":2}");
    loaded = ConfigStore.Load(ownPath, legacyPath);
    Check(loaded.Version == 19 && loaded.Thickness == 2, "Legacy positional fields ignored while preserving current settings");
    ConfigStore.Save(ownPath, loaded);
    var cleanJson = File.ReadAllText(ownPath);
    Check(!cleanJson.Contains("Positional") && !cleanJson.Contains("AcrOwner"), "Saved config no longer contains positional fields");
    Check(!loaded.AcrHintsEnabled, "Old positional options cannot opt into IPC");
    loaded.AcrHintsEnabled = true;
    loaded.PositionGood = Vector4.One;
    ConfigStore.Save(ownPath, loaded);
    loaded = ConfigStore.Load(ownPath, legacyPath);
    Check(loaded.AcrHintsEnabled && loaded.PositionGood == Vector4.One, "ACR settings round trip");
    File.WriteAllText(ownPath, "broken");
    bool failed = false; try { ConfigStore.Load(ownPath, legacyPath); } catch (System.Text.Json.JsonException) { failed = true; }
    Check(failed && File.ReadAllText(ownPath) == "broken", "Corrupt config is reported and preserved");
}
finally
{
    foreach (var file in Directory.GetFiles(testFolder)) File.Delete(file);
    Directory.Delete(testFolder);
}
Console.WriteLine($"PASS: {checks} drawer and config behavior checks.");
