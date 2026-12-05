namespace TargetRangeRing;

internal sealed class BuffOption(uint id, string name)
{
    public uint Id { get; } = id;
    public string Label { get; private set; } = $"{name} (ID: {id})";
    public bool Available { get; private set; } = true;

    public void Localize(Func<uint, string?> getName)
    {
        string? localized = getName(Id);
        Available = !string.IsNullOrWhiteSpace(localized);
        Label = Available ? $"{localized} (ID: {Id})" : $"{name} (ID: {Id}，本客户端未收录)";
    }
}

internal static class BuffCatalog
{
    // Curated PvE job/role statuses. Detection uses PR StatusHelper;
    // localized labels and availability come from the installed Status sheet.
    // ID/name verification and exclusions: see BUFF_CONDITIONS.md.
    private static readonly Dictionary<uint, BuffOption[]> ByJob = new()
    {
        [24] = new BuffOption[]
        {
            new(158, "再生"),
            new(150, "医济"),
            new(3880, "医养"),
            new(157, "神速咏唱"),
            new(1217, "无中生有"),
            new(1218, "神祝祷"),
            new(2708, "水流幕"),
            new(3879, "闪飒预备"),
            new(2709, "礼仪之铃"),
            new(3881, "神爱抚预备"),
            new(1872, "节制"),
            new(167, "即刻咏唱"),
            new(160, "沉稳咏唱"),
            new(1204, "醒梦"),
        },
        [28] = new BuffOption[]
        {
            new(297, "鼓舞"),
            new(299, "野战治疗阵"),
            new(791, "转化"),
            new(792, "应急战术"),
            new(1220, "深谋远虑之策"),
            new(1896, "秘策"),
            new(1917, "炽天的幕帘"),
            new(1918, "激励"),
            new(3882, "埋伏之毒预备"),
            new(167, "即刻咏唱"),
            new(160, "沉稳咏唱"),
            new(1204, "醒梦"),
        },
        [33] = new BuffOption[]
        {
            new(835, "吉星相位"),
            new(836, "阳星相位"),
            new(3894, "阳星合相"),
            new(1889, "天星交错"),
            new(1890, "天宫图"),
            new(1891, "阳星天宫图"),
            new(1892, "中间学派"),
            new(3895, "太阳星座预备"),
            new(1921, "中间学派"),
            new(1878, "占卜"),
            new(2054, "王冠之领主（抽卡）"),
            new(2055, "王冠之贵妇（抽卡）"),
            new(1248, "巨星主宰"),
            new(2713, "重抽预备"),
            new(2718, "大宇宙"),
            new(913, "太阳神之衡（抽卡）"),
            new(914, "世界树之干（抽卡）"),
            new(915, "放浪神之箭（抽卡）"),
            new(916, "战争神之枪（抽卡）"),
            new(917, "河流神之瓶（抽卡）"),
            new(918, "建筑神之塔（抽卡）"),
            new(3887, "太阳神之衡"),
            new(3890, "世界树之干"),
            new(3888, "放浪神之箭"),
            new(3889, "战争神之枪"),
            new(3891, "河流神之瓶"),
            new(3892, "建筑神之塔"),
            new(841, "光速"),
            new(845, "星位合图"),
            new(846, "星位合图"),
            new(3893, "神谕预备"),
            new(1224, "地星主宰"),
            new(167, "即刻咏唱"),
            new(160, "沉稳咏唱"),
            new(1204, "醒梦"),
        },
        [40] = new BuffOption[]
        {
            new(2604, "心关"),
            new(2605, "关心"),
            new(2606, "均衡"),
            new(2607, "均衡诊断"),
            new(2609, "均衡预后"),
            new(2612, "输血"),
            new(2613, "泛输血"),
            new(2618, "坚角清汁"),
            new(2611, "活化"),
            new(3365, "整体盾"),
            new(3899, "幸福"),
            new(167, "即刻咏唱"),
            new(160, "沉稳咏唱"),
            new(1204, "醒梦"),
        },
        [23] = new BuffOption[]
        {
            new(125, "猛者强击"),
            new(128, "纷乱箭"),
            new(135, "贤者的叙事谣"),
            new(137, "军神的赞美歌"),
            new(141, "战斗之声"),
            new(1202, "大地神的抒情恋歌"),
            new(2216, "放浪神的小步舞曲"),
            new(1934, "行吟"),
            new(2692, "爆破箭预备"),
            new(2722, "光明神的最终乐章"),
            new(3002, "影噬箭预备"),
            new(3861, "鹰眼"),
            new(3862, "共鸣箭预备"),
            new(3863, "光明神的返场余音预备"),
            new(1199, "速行"),
        },
        [31] = new BuffOption[]
        {
            new(851, "整备"),
            new(1951, "策动"),
            new(1946, "野火"),
            new(2688, "过热"),
            new(1205, "火焰喷射器"),
            new(3864, "超荷预备"),
            new(3865, "掘地飞轮预备"),
            new(3866, "全金属爆发预备"),
            new(1199, "速行"),
        },
        [38] = new BuffOption[]
        {
            new(1814, "逆瀑泻预备"),
            new(1815, "坠喷泉预备"),
            new(1816, "升风车预备"),
            new(1817, "落血雨预备"),
            new(2021, "扇舞·急预备"),
            new(2693, "对称投掷"),
            new(2694, "非对称投掷"),
            new(2698, "提拉纳预备"),
            new(2700, "流星舞预备"),
            new(3017, "对称投掷·百花争艳"),
            new(3018, "非对称投掷·百花争艳"),
            new(1818, "标准舞步"),
            new(1819, "技巧舞步"),
            new(1821, "标准舞步结束"),
            new(1822, "技巧舞步结束"),
            new(1820, "扇舞·急预备"),
            new(2699, "扇舞·终"),
            new(1199, "速行"),
            new(1823, "闭式舞姿"),
            new(1824, "舞伴"),
            new(1826, "防守之桑巴"),
            new(3867, "落幕舞预备"),
            new(3868, "结束动作预备"),
            new(3869, "拂晓舞预备"),
            new(1825, "进攻之探戈"),
        },
        [25] = new BuffOption[]
        {
            new(165, "火苗"),
            new(737, "黑魔纹"),
            new(738, "魔纹环"),
            new(1211, "三连咏唱"),
            new(173, "星极火"),
            new(174, "星极火II"),
            new(175, "星极火III"),
            new(176, "灵极冰"),
            new(177, "灵极冰II"),
            new(178, "灵极冰III"),
            new(3870, "云砧"),
            new(167, "即刻咏唱"),
            new(160, "沉稳咏唱"),
            new(1204, "醒梦"),
        },
        [27] = new BuffOption[]
        {
            new(2701, "毁绝预备"),
            new(2725, "螺旋气流预备"),
            new(2853, "山崩预备"),
            new(2724, "深红旋风预备"),
            new(2703, "灼热之光"),
            new(3873, "灼热之闪预备"),
            new(3874, "日光普照预备"),
            new(4403, "深红强袭预备"),
            new(167, "即刻咏唱"),
            new(160, "沉稳咏唱"),
            new(1204, "醒梦"),
        },
        [35] = new BuffOption[]
        {
            new(167, "即刻咏唱"),
            new(1234, "赤火炎预备"),
            new(1235, "赤飞石预备"),
            new(1249, "连续咏唱"),
            new(1238, "促进"),
            new(1239, "鼓励"),
            new(1297, "鼓励"),
            new(1971, "魔元化"),
            new(2707, "抗死"),
            new(3875, "魔法剑术"),
            new(3876, "荆棘环绕预备"),
            new(3877, "显贵冲击预备"),
            new(3878, "光芒四射预备"),
            new(160, "沉稳咏唱"),
            new(1204, "醒梦"),
        },
        [36] = new BuffOption[]
        {
            new(1718, "狂战士化"),
            new(1716, "蓄力"),
            new(2502, "鬼宿脚"),
            new(2492, "哔哩哔哩"),
            new(2118, "攻击准备"),
            new(2124, "以太复制：防护"),
            new(2125, "以太复制：进攻"),
            new(2498, "斗争本能"),
            new(3640, "断罪飞翔"),
            new(167, "即刻咏唱"),
            new(160, "沉稳咏唱"),
            new(1204, "醒梦"),
        },
        [42] = new BuffOption[]
        {
            new(3674, "减色混合"),
            new(3676, "以太色调II"),
            new(3679, "彩虹点滴效果提高"),
            new(3680, "重锤连击"),
            new(3691, "色调反转"),
            new(3685, "星空构想"),
            new(3686, "坦培拉涂层"),
            new(3688, "绘灵幻景"),
            new(3689, "绘画装置"),
            new(3690, "减色混合预备"),
            new(3681, "天星棱光预备"),
            new(167, "即刻咏唱"),
            new(160, "沉稳咏唱"),
            new(1204, "醒梦"),
        },
    };

    public static IReadOnlyList<BuffOption> ForJob(uint jobId) =>
        ByJob.TryGetValue(jobId, out var options) ? options : Array.Empty<BuffOption>();

    public static bool IsAllowed(uint jobId, uint statusId)
    {
        if (!ByJob.TryGetValue(jobId, out var options)) return false;
        foreach (var option in options)
            if (option.Id == statusId) return option.Available;
        return false;
    }

    public static string Label(uint jobId, uint statusId)
    {
        foreach (var option in ForJob(jobId))
            if (option.Id == statusId) return option.Label;
        return $"未收录的职业 Buff (ID: {statusId})";
    }

    public static void Localize(Func<uint, string?> getName)
    {
        foreach (var options in ByJob.Values)
            foreach (var option in options) option.Localize(getName);
    }
}
