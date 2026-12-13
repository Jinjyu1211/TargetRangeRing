# TargetRangeRing V1 身位接口

玩家在「ACR 身位」中启用提示，选择有身位要求的敌人，点击背面或侧面预览。预览持续 5 秒，暂时优先于真实请求。通用启用、职业、战斗和副本条件仍然有效。真北期间默认隐藏。外弧和方向点按角度变色，绿色代表方向正确，不保证攻击距离或技能命中。填充表示当前 GCD 进度。

「身位渲染方式」默认跟随目标圈，也可以单独选择 ImGui、DX11 或 VFX。若 DX11 注册失败或 VFX 未就绪，设置页会提示暂用 ImGui。切换渲染方式无需修改 ACR 或 IPC 参数。

## ACR 作者接入

复制 [PositionClient.cs](examples/PositionClient.cs) 到已有的 PR 循环工程，使用宿主提供的 Dalamud 与 ECommons。无需引用 TargetRangeRing 。一个循环保留一个客户端，使用唯一且稳定的名称。示例使用当前目标的完整 GameObjectId。

```csharp
private readonly PositionClient hints = new("MyAuthor.MySam");

// 在循环更新时传入已经选定的技能，不要为绘图再次执行 NextGcd。
private void ShowSelectedAction(uint actionId, ulong targetId, uint plannedFollowUp = 0)
{
    static bool? Rear(uint id) => id switch
    {
        7481 => true,  // 月光，背面
        7482 => false, // 花车，侧面
        _ => null
    };
    hints.UpdatePlan(targetId, Rear(actionId), Rear(plannedFollowUp));
}
```

在框架线程用已缓存的最终 GCD 计划持续调用。例：原计划月光，临时改打士风后接花车时，直接调用 `ShowSelectedAction(7479, targetId, 7482)`，背面立即改为侧面。当前技能有身位时优先当前方向，两项都为空才清除。不要把插入的能力技、暂未计算的决策或候选技能当作一次新计划。每次改判只提交最终结果，不要再由旧分支调用 Clean。

相同提示每 50 ms 刷新一次，默认有效期 750 ms。如果只在 GCD 决策时发送一次，使用 `hints.UpdatePlan(targetId, null, false, 3000)` 等覆盖实际间隔的有效期，并在改判或取消时立即覆盖或清理。客户端不会自动推测未知的后续技能。旧的 Update(targetId, null) 仍表示立即清除。丢失目标、关闭 QT、结束战斗或切区调用 `hints.Update(0, null)`，卸载时调用 `hints.Dispose()`。

更新时需将客户端复制到 ACR 工程重新编译。仅替换插件无法改变旧 ACR 的发送行为。插件设置页的最近事件可区分请求超时、主动清理和目标不匹配。

## Dalamud IPC

全部为函数，使用 GetIpcSubscriber 和 InvokeFunc。最后一个泛型参数为返回值。

| 完整名称 | 参数 | bool 返回值 |
|---|---|---|
| TargetRangeRing.V1.IsReady | 无 | 服务已注册且通用及身位开关已启用 |
| TargetRangeRing.V1.Rear | string owner, ulong targetId, int ttlMs | 已接收背面请求 |
| TargetRangeRing.V1.Flank | 同上 | 已接收左右侧面请求 |
| TargetRangeRing.V1.Clean | string owner | 已移除该调用方的请求 |

owner 为 1–80 个字符，不能全为空白，同时最多 32 个来源。ttlMs 为 50–5000 毫秒。相同 owner 覆盖旧请求，多来源以最近更新且有效的请求为准。绘制时丢弃不匹配当前目标的请求。返回 true 仅表示接收，实际显示还取决于目标、职业、通用条件与真北设置。

接入验证时先检查预览，随后关闭预览并确认设置页显示自己的 owner。测试月光、花车、无身位技能、停止刷新和切换目标。没有预览和外部请求时不显示，不读取其他循环的私有状态。
