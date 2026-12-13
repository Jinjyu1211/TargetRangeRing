using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Plugin.Services;
using ECommons.DalamudServices;
using PromeRotation.Plugins;
using PromeRotation.Spatial.Drawing;

namespace TargetRangeRing;

[PromePlugin(
    id: "target.range.ring",
    name: "TargetRangeRing",
    author: "Jinyu",
    description: "在当前目标脚下绘制自动攻击圈、最大攻击圈与自定义距离圈，并显示本地玩家判定点与 ACR 目标身位提示",
    version: "0.6.5")]
public sealed class TargetRangeRingPlugin : IPromePlugin, IDisposable
{
    private static readonly string[] BackendLabels = { "ImGui", "DirectX", "VFX" };
    private static readonly RenderBackend[] BackendValues = { RenderBackend.ImGui, RenderBackend.DirectX, RenderBackend.VFX };
    private TargetRingDrawer? _drawer;
    private PositionService? _positions;
    private Config? _config;
    private bool _disposed;
    private string _configPath = "";
    private bool _configLoadFailed;
    private string _buffSearch = "";

    public void Initialize()
    {
        var directory = Svc.PluginInterface.ConfigDirectory.FullName;
        _configPath = System.IO.Path.Combine(directory, "TargetRangeRing.config.json");
        try
        {
            _config = ConfigStore.Load(_configPath, System.IO.Path.ChangeExtension(directory, ".json"));
        }
        catch (Exception ex)
        {
            _configLoadFailed = true;
            _config = new Config();
            Svc.Log.Error(ex, "[TargetRangeRing] 配置读取失败，暂用默认值；为保护原文件，暂停保存");
        }
        try
        {
            var statuses = Svc.Data.GetExcelSheet<Lumina.Excel.Sheets.Status>();
            BuffCatalog.Localize(id => statuses.GetRowOrDefault(id)?.Name.ToString());
        }
        catch (Exception ex)
        {
            Svc.Log.Error(ex, "[TargetRangeRing] Buff 名称读取失败，使用已核验的内置名称");
        }
        _drawer = new TargetRingDrawer(_config);
        try { _positions = new PositionService(_config, _drawer); }
        catch (Exception ex) { Svc.Log.Error(ex, "[TargetRangeRing] 身位 IPC 注册失败"); }
        Svc.Framework.Update += OnUpdate;
        Svc.Log.Information("[TargetRangeRing] 初始化成功");
    }

    public void DrawConfigUI()
    {
        if (_config is not { } config) return;

        ImGui.TextUnformatted("目标攻击范围圈");
        ImGui.TextDisabled("自动攻击 3 米，最大攻击 6 米，自定义判定圈可调");
        ImGui.Separator();

        if (!ImGui.BeginTabBar("TargetRangeRingTabs")) return;

        if (ImGui.BeginTabItem("通用"))
        {
            DrawGeneralTab(config);
            ImGui.EndTabItem();
        }
        if (ImGui.BeginTabItem("目标圈"))
        {
            DrawTargetTabs(config);
            ImGui.EndTabItem();
        }
        if (ImGui.BeginTabItem("玩家判定圈"))
        {
            DrawPlayerTab(config);
            ImGui.EndTabItem();
        }

        if (ImGui.BeginTabItem("ACR 身位"))
        {
            if (_positions == null) ImGui.TextDisabled("接口注册失败，请检查日志");
            else if (_positions.Settings()) SaveConfig();
            ImGui.EndTabItem();
        }
        ImGui.EndTabBar();
    }

    private void DrawGeneralTab(Config config)
    {
        ImGui.TextWrapped("默认支持所有近战职业，其他职业需要手动追加");
        ImGui.TextDisabled("近战默认包含御兽师，同时保留坦克职业支持");
        if (_configLoadFailed) ImGui.TextWrapped("配置读取失败：当前使用默认值，暂停保存，请检查配置文件。");
        var enabled = config.Enabled;
        if (ImGui.Checkbox("启用", ref enabled))
        {
            config.Enabled = enabled;
            SaveConfig();
        }

        if (ImGui.BeginCombo("追加职业", "选择非近战职业"))
        {
            foreach (var job in JobCatalog.Jobs)
            {
                if (job.DefaultEnabled || config.AdditionalJobs.ContainsKey(job.Id)) continue;
                if (ImGui.Selectable(job.Name))
                {
                    var settings = new JobRingSettings();
                    settings.Rings.Clear();
                    config.AdditionalJobs.Add(job.Id, settings);
                    SaveConfig();
                }
            }
            ImGui.EndCombo();
        }
        foreach (var job in JobCatalog.Jobs)
        {
            if (!config.AdditionalJobs.ContainsKey(job.Id)) continue;
            ImGui.TextUnformatted(job.Name);
            ImGui.SameLine();
            if (ImGui.SmallButton($"移除##job{job.Id}"))
            {
                config.AdditionalJobs.Remove(job.Id);
                SaveConfig();
            }
        }

        ImGui.Spacing();
        ImGui.TextUnformatted("显示控制");
        var inCombat = config.ShowInCombat;
        if (ImGui.Checkbox("仅战斗中显示", ref inCombat))
        {
            config.ShowInCombat = inCombat;
            SaveConfig();
        }
        var inInstance = config.ShowInInstance;
        if (ImGui.Checkbox("仅副本中显示", ref inInstance))
        {
            config.ShowInInstance = inInstance;
            SaveConfig();
        }
        var force = config.ForceDisplay;
        if (ImGui.Checkbox("强制显示（测试）", ref force))
        {
            config.ForceDisplay = force;
            SaveConfig();
        }
        ImGui.TextDisabled("同时勾选时，需同时满足战斗和副本条件；强制显示忽略这两项条件");
    }

    private void DrawTargetTabs(Config config)
    {
        ImGui.TextUnformatted("自动攻击圈");
        var autoColor = config.AutoAttackColor;
        if (ImGui.ColorEdit4("颜色##auto", ref autoColor))
        {
            config.AutoAttackColor = autoColor;
            SaveConfig();
        }

        ImGui.Spacing();
        ImGui.TextUnformatted("最大攻击圈");
        var maxColor = config.MaxAttackColor;
        if (ImGui.ColorEdit4("颜色##max", ref maxColor))
        {
            config.MaxAttackColor = maxColor;
            SaveConfig();
        }

        ImGui.Spacing();
        if (ImGui.CollapsingHeader("自定义攻击判定圈"))
        {
            var customEnabled = config.CustomRingEnabled;
            if (ImGui.Checkbox("启用##custom", ref customEnabled))
            {
                config.CustomRingEnabled = customEnabled;
                SaveConfig();
            }

            var customDistance = config.CustomRingDistance;
            if (ImGui.SliderFloat("距离(米)", ref customDistance, 0f, 30f))
            {
                config.CustomRingDistance = customDistance;
                SaveConfig();
            }

            var customColor = config.CustomRingColor;
            if (ImGui.ColorEdit4("颜色##custom", ref customColor))
            {
                config.CustomRingColor = customColor;
                SaveConfig();
            }

        }

        if (ImGui.CollapsingHeader("绘图设置"))
        {
            var thickness = config.Thickness;
            if (ImGui.SliderFloat("圈线粗细", ref thickness, 0.1f, 10f))
            {
                config.Thickness = thickness;
                SaveConfig();
            }

            var vfxThickness = config.VfxThickness;
            if (ImGui.SliderFloat("VFX 圆环粗细(米)", ref vfxThickness, 0.05f, 3f))
            {
                config.VfxThickness = vfxThickness;
                SaveConfig();
            }

            var backendIndex = Array.IndexOf(BackendValues, config.Backend);
            if (backendIndex < 0) backendIndex = 0;
            if (ImGui.Combo("渲染方式", ref backendIndex, BackendLabels, BackendLabels.Length))
            {
                config.Backend = BackendValues[backendIndex];
                SaveConfig();
            }
        }
        DrawAdditionalJobSettings(config);
    }

    private uint _selectedJob;
    private string? _selectedRing;
    private static readonly string[] VisibilityLabels = { "条件满足时显示", "条件满足时隐藏（反向）", "始终显示" };

    private void DrawAdditionalJobSettings(Config config)
    {
        if (!ImGui.CollapsingHeader("自定义职业设置")) return;
        if (config.AdditionalJobs.Count == 0) { ImGui.TextDisabled("请先在通用中追加职业"); return; }
        if (!config.AdditionalJobs.ContainsKey(_selectedJob))
            foreach (var job in JobCatalog.Jobs) if (config.AdditionalJobs.ContainsKey(job.Id)) { _selectedJob = job.Id; break; }
        string jobName = "选择职业";
        foreach (var job in JobCatalog.Jobs) if (job.Id == _selectedJob) jobName = job.Name;
        if (ImGui.BeginCombo("编辑职业", jobName))
        {
            try
            {
                foreach (var job in JobCatalog.Jobs)
                    if (config.AdditionalJobs.ContainsKey(job.Id) && ImGui.Selectable(job.Name, job.Id == _selectedJob))
                    { _selectedJob = job.Id; _selectedRing = null; _shapeImportMessage = ""; }
            }
            finally { ImGui.EndCombo(); }
        }
        var settings = config.AdditionalJobs[_selectedJob];
        bool columns = ImGui.GetContentRegionAvail().X >= 600;
        bool table = ImGui.BeginTable("RingEditor", columns ? 2 : 1, ImGuiTableFlags.BordersInnerV | ImGuiTableFlags.SizingStretchProp);
        if (!table) return;
        try
        {
            ImGui.TableNextColumn();
            ImGui.TextUnformatted("判定圈列表");
            if (ImGui.Button("+ 新建判定圈"))
            {
                var item = new CustomRingSettings(); settings.Rings.Add(item); _selectedRing = item.Id; SaveConfig();
            }
            CustomRingSettings? selected = null;
            for (int i = 0; i < settings.Rings.Count; i++)
            {
                var item = settings.Rings[i];
                if (_selectedRing == null) _selectedRing = item.Id;
                string title = string.IsNullOrWhiteSpace(item.Name) ? $"判定圈 {i + 1}" : item.Name;
                if (ImGui.Selectable($"{(item.Enabled ? "●" : "○")} {title}##{item.Id}", item.Id == _selectedRing))
                { _selectedRing = item.Id; _shapeImportMessage = ""; }
                if (item.Id == _selectedRing) selected = item;
            }
            if (columns) ImGui.TableNextColumn(); else { ImGui.Separator(); }
            if (selected == null) { ImGui.TextDisabled("新建或选择一个判定圈"); return; }
            ImGui.PushID(selected.Id);
            try
            {
                var name = selected.Name;
                if (ImGui.InputText("名称", ref name, 96)) { selected.Name = name; SaveConfig(); }
                bool enabled = selected.Enabled;
                if (ImGui.Checkbox("启用当前判定圈", ref enabled)) { selected.Enabled = enabled; SaveConfig(); }
                if (ImGui.BeginTabBar("RingSections"))
                {
                    try
                    {
                        if (ImGui.BeginTabItem("显示规则")) { try { DrawBuffConditions(_selectedJob, selected); } finally { ImGui.EndTabItem(); } }
                        if (ImGui.BeginTabItem("形状与外观"))
                        {
                            try
                            {
                                DrawShapeSettings(_selectedJob, selected);
                                float distance = selected.Distance;
                                if (ImGui.SliderFloat("半径 / 长度(米)", ref distance, 0f, 50f)) { selected.Distance = distance; SaveConfig(); }
                                var color = selected.Color;
                                if (ImGui.ColorEdit4("颜色", ref color)) { selected.Color = color; SaveConfig(); }
                            }
                            finally { ImGui.EndTabItem(); }
                        }
                    }
                    finally { ImGui.EndTabBar(); }
                }
                ImGui.Separator();
                if (ImGui.SmallButton("删除当前判定圈")) { settings.Rings.Remove(selected); _selectedRing = null; SaveConfig(); }
            }
            finally { ImGui.PopID(); }
        }
        finally { ImGui.EndTable(); }
    }

    private static readonly string[] ShapeLabels = { "距离参考圈", "圆形技能范围", "扇形技能范围", "直线技能范围" };
    private static readonly string[] OriginLabels = { "玩家", "目标" };

    private void DrawShapeSettings(uint jobId, CustomRingSettings ring)
    {
        int shape = (int)ring.Shape;
        if (ImGui.Combo("图形", ref shape, ShapeLabels, ShapeLabels.Length)) { ring.Shape = (ShapeKind)shape; SaveConfig(); }
        if (ring.Shape != ShapeKind.RangeCircle)
        {
            int origin = (int)ring.Origin;
            if (ImGui.Combo("范围起点", ref origin, OriginLabels, OriginLabels.Length)) { ring.Origin = (ShapeOrigin)origin; SaveConfig(); }
            ImGui.TextDisabled("范围使用原始米数，起点与尺寸均可手动调整");
            if (ring.Shape == ShapeKind.Fan)
            {
                float angle = ring.AngleDegrees;
                if (ImGui.SliderFloat("扇形角度", ref angle, 0f, 360f)) { ring.AngleDegrees = angle; SaveConfig(); }
                if (angle <= 0) ImGui.TextWrapped("尚未确认扇形角度，暂不显示。请按该技能的实际角度填写。");
            }
            if (ring.Shape == ShapeKind.Line)
            {
                float width = ring.Width;
                if (ImGui.SliderFloat("直线宽度(米)", ref width, 0.1f, 30f)) { ring.Width = width; SaveConfig(); }
            }
            ImGui.TextDisabled("技能范围使用 ImGui 或 DirectX；选择 VFX 时回退 ImGui");
        }
        if (!ImGui.CollapsingHeader("从游戏技能导入（可选）")) return;
        ImGui.TextDisabled("仅用于辅助填入尺寸，不决定显示时机");
        if (ImGui.BeginCombo("关联技能", "选择已核实的技能"))
        {
            try
            {
                foreach (var link in SkillLinks.All)
                {
                    if (link.JobId != jobId || !ring.RequiredBuffIds.Contains(link.BuffId)) continue;
                    if (ImGui.Selectable($"{link.Name}（技能 {link.ActionId} / Buff {link.BuffId}）"))
                    {
                        ring.ActionId = link.ActionId;
                        try { _shapeImportMessage = SkillShapeImport.Apply(ring); SaveConfig(); }
                        catch (Exception ex) { _shapeImportMessage = "读取失败，请检查日志"; Svc.Log.Error(ex, "[TargetRangeRing] 技能范围导入失败"); }
                    }
                }
            }
            finally { ImGui.EndCombo(); }
        }
        int actionId = (int)ring.ActionId;
        if (ImGui.InputInt("技能 ID", ref actionId)) { ring.ActionId = (uint)Math.Max(0, actionId); SaveConfig(); }
        if (ImGui.Button("读取技能范围数据"))
        {
            try { _shapeImportMessage = SkillShapeImport.Apply(ring); SaveConfig(); }
            catch (Exception ex)
            {
                _shapeImportMessage = "技能数据读取失败，请检查日志。";
                Svc.Log.Error(ex, "[TargetRangeRing] 读取技能范围失败");
            }
        }
        if (!string.IsNullOrEmpty(ring.ActionName)) ImGui.TextUnformatted(ring.ActionName);
        if (!string.IsNullOrEmpty(_shapeImportMessage)) ImGui.TextWrapped(_shapeImportMessage);
    }
    private string _shapeImportMessage = "";

    private void DrawBuffConditions(uint jobId, CustomRingSettings ring)
    {
        int mode = (int)ring.Visibility;
        if (ImGui.Combo("显示方式", ref mode, VisibilityLabels, VisibilityLabels.Length)) { ring.Visibility = (VisibilityMode)mode; SaveConfig(); }
        ImGui.TextDisabled("所有模式均遵守通用开关及战斗 / 副本条件");
        int show = ring.ShowDelayMs, hide = ring.HideDelayMs;
        if (ImGui.SliderInt("显示延迟(ms)", ref show, 0, 10000)) { ring.ShowDelayMs = show; SaveConfig(); }
        if (ImGui.SliderInt("隐藏延迟(ms)", ref hide, 0, 10000)) { ring.HideDelayMs = hide; SaveConfig(); }
        if (ring.Visibility == VisibilityMode.Always) return;
        ImGui.Separator();
        ImGui.TextUnformatted("自身 Buff 条件");
        bool requireAll = ring.RequireAllBuffs;
        if (ImGui.Checkbox("满足全部所选 Buff（否则任一即可）", ref requireAll))
        {
            ring.RequireAllBuffs = requireAll;
            SaveConfig();
        }
        if (ImGui.BeginCombo("追加 Buff", "选择本职业 / 职能 Buff"))
        {
            try
            {
                ImGui.InputText("搜索名称或 ID", ref _buffSearch, 128);
                foreach (var option in BuffCatalog.ForJob(jobId))
                {
                    if (!option.Available || ring.RequiredBuffIds.Contains(option.Id)) continue;
                    if (!string.IsNullOrWhiteSpace(_buffSearch) &&
                        !option.Label.Contains(_buffSearch, StringComparison.OrdinalIgnoreCase)) continue;
                    if (ImGui.Selectable(option.Label))
                    {
                        ring.RequiredBuffIds.Add(option.Id);
                        SaveConfig();
                    }
                }
            }
            finally { ImGui.EndCombo(); }
        }
        if (ring.RequiredBuffIds.Count == 0) ImGui.TextDisabled("未配置 Buff：正向和反向模式均不显示");
        for (int i = 0; i < ring.RequiredBuffIds.Count; i++)
        {
            uint id = ring.RequiredBuffIds[i];
            ImGui.TextUnformatted(BuffCatalog.Label(jobId, id));
            ImGui.SameLine();
            if (ImGui.SmallButton($"移除##buff{id}"))
            {
                ring.RequiredBuffIds.RemoveAt(i--);
                SaveConfig();
            }
        }
    }

    private void DrawPlayerTab(Config config)
    {
        var playerEnabled = config.PlayerRingEnabled;
        if (ImGui.Checkbox("启用##player", ref playerEnabled))
        {
            config.PlayerRingEnabled = playerEnabled;
            SaveConfig();
        }

        var playerSize = config.PlayerRingSize;
        if (ImGui.SliderFloat("半径(米)", ref playerSize, 0.1f, 5f))
        {
            config.PlayerRingSize = playerSize;
            SaveConfig();
        }

        var playerColor = config.PlayerRingColor;
        if (ImGui.ColorEdit4("颜色##player", ref playerColor))
        {
            config.PlayerRingColor = playerColor;
            SaveConfig();
        }
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;

        Svc.Framework.Update -= OnUpdate;
        _positions?.Dispose();
        _positions = null;
        _drawer?.Dispose();
        _drawer = null;

        Svc.Log.Information("[TargetRangeRing] 已卸载");
    }

    private void OnUpdate(IFramework framework)
    {
        _drawer?.Update();
        _positions?.Update();
    }

    private void SaveConfig()
    {
        try
        {
            if (_configLoadFailed || _config == null) return;
            ConfigStore.Save(_configPath, _config);
        }
        catch (Exception ex)
        {
            Svc.Log.Error(ex, "[TargetRangeRing] 保存配置失败");
        }
    }
}
