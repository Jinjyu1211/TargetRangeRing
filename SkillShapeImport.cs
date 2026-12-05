using ECommons.DalamudServices;

namespace TargetRangeRing;

internal static class SkillShapeImport
{
    public static string Apply(CustomRingSettings settings)
    {
        uint requestedId = settings.ActionId;
        // An Action ID and Status ID can collide. Only explicit buff selection may
        // resolve candidates; typed IDs always mean Action rows.
        uint actionId = requestedId;
        var row = Svc.Data.GetExcelSheet<Lumina.Excel.Sheets.Action>().GetRowOrDefault(actionId);
        if (row == null || string.IsNullOrWhiteSpace(row.Value.Name.ToString())) return "技能 ID 未找到，未修改范围。";
        var action = row.Value;
        if (action.IsPvP) return "暂不导入 PvP 技能。";
        ShapeKind kind;
        switch (action.CastType)
        {
            case 1:
                if (action.Range <= 0)
                    return $"{action.Name} 为单体技能，但客户端射程为 {action.Range}，无法可靠导入，请手动填写距离。";
                settings.Shape = ShapeKind.RangeCircle;
                settings.Distance = action.Range;
                settings.ActionName = action.Name.ToString();
                return "已读取单体技能施放距离；此圈不是伤害范围，仍沿用距离参考圈校准。";
            case 2: kind = ShapeKind.CircleArea; break;
            case 3: kind = ShapeKind.Fan; break;
            case 4: kind = ShapeKind.Line; break;
            default: return $"{action.Name} 的类型 {action.CastType} 不在已支持的圆形/扇形/直线范围中，未修改。";
        }
        if (action.EffectRange <= 0 || kind == ShapeKind.Line && action.XAxisModifier <= 0)
            return "客户端没有有效的长度/宽度，未修改范围。";
        settings.Shape = kind;
        settings.Distance = action.EffectRange;
        settings.ActionName = action.Name.ToString();
        settings.Origin = kind == ShapeKind.CircleArea && !action.CanTargetSelf ? ShapeOrigin.Target : ShapeOrigin.Player;
        if (kind == ShapeKind.Line) settings.Width = action.XAxisModifier;
        if (kind == ShapeKind.Fan)
        {
            settings.AngleDegrees = 0; // Never invent a fan angle from range or XAxisModifier.
            return "已读取扇形长度；客户端 Action 表不提供可靠角度，请确认角度后填写，否则不绘制。";
        }
        return (action.TargetArea
            ? "已读取圆形尺寸；本功能不读取地面选点，当前位置仅作参考，请手动确认起点。"
            : "已读取客户端图形尺寸，请确认范围起点；这不是技能可用性或命中判定。");
    }
}
