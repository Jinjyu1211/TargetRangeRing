# TargetRangeRing 0.6.4

PromeRotation 子插件：目标范围圈、玩家判定点、按职业自定义圆形/扇形/直线范围及 Buff 显示条件。

- 默认支持坦克、六个近战输出职业与御兽师，可手动追加其他进阶战斗职业。
- 每个追加职业可配置多个判定圈，独立设置形状、颜色、Buff、正向/反向显示和延迟。
- 自定义职业设置通过职业选择、判定圈列表、显示规则与形状外观页签编辑。
- 没有自动技能预设或目标身位功能。

## 构建与检查

需要 .NET 10 SDK，以及本机安装的 Dalamud API 15 和 PromeRotation 1.5.11.1。项目引用路径默认使用 XIVLauncherCN 的 AppData 目录。

```powershell
dotnet run --project tests/DrawerChecks.csproj -c Release
dotnet build TargetRangeRing.csproj -c Release -p:OutputPath=bin/Release/
```

请显式指定输出路径，项目默认输出会指向本机已安装的插件目录。发布安装包根目录仅包含 TargetRangeRing.dll。

## 使用与边界

配置保存在 PR 配置目录中的 TargetRangeRing.config.json，旧版可识别配置会读取迁移，不写 PR 主配置。

Buff ID 与 Action ID 不同；选择 Buff 后可使用关联技能辅助导入尺寸，不创建自动预设。扇形缺失角度时不显示，需确认后手动填写；未知射程不猜测。技能范围使用原始尺寸，距离参考圈保留命中框补偿和距离校准。技能范围选择 VFX 时回退 ImGui；原距离圈保留 VFX。

175 项隔离行为检查通过，Release 编译 0 警告、0 错误。未完成所有图形的游戏内视觉验收，编译和模拟测试不能证明原生 VFX 兼容性或服务器命中范围一致。

- [显示规则与 UI](VISIBILITY_AND_UI.md)
- [技能范围及关联说明](SKILL_SHAPES.md)
- [Buff 目录和查询范围](BUFF_CONDITIONS.md)
- [性能说明与历史变更](PERFORMANCE.md)

历史文档中的已移除功能不代表当前版本，以上说明及源码为准。
