namespace TargetRangeRing;

internal readonly record struct SkillLink(uint JobId, uint BuffId, uint ActionId, string Name);
internal static class SkillLinks
{
    // Candidate relationships, not automatic presets or one-to-one equivalence.
    public static readonly SkillLink[] All =
    {
        new(24, 3879, 37009, "闪飒"),
        new(28, 3882, 37012, "埋伏之毒"),
        new(33, 3893, 37029, "神谕"),
        new(40, 2606, 24314, "均衡注药III"),
        new(23, 2692, 25784, "爆破箭"),
        new(23, 3862, 36976, "共鸣箭"),
        new(23, 3863, 36977, "光明神的返场余音"),
        new(31, 2688, 36978, "烈焰弹"),
        new(31, 3865, 36981, "掘地飞轮"),
        new(31, 3866, 36982, "全金属爆发"),
        new(38, 2700, 25792, "流星舞"),
        new(38, 3869, 36985, "拂晓舞"),
        new(25, 165, 152, "爆炎"),
        new(25, 3870, 36986, "高闪雷"),
        new(27, 2725, 25837, "螺旋气流"),
        new(27, 2853, 25836, "山崩"),
        new(27, 4403, 25885, "深红强袭"),
        new(35, 3875, 7527, "魔回刺"),
        new(36, 2118, 11407, "终极针"),
        new(42, 3680, 34678, "重锤敲章"),
        new(42, 3679, 34688, "彩虹点滴"),
        new(42, 3681, 34681, "天星棱光"),
        new(38, 1818, 16003, "标准舞步结束"),
        new(38, 1819, 16004, "技巧舞步结束"),
    };
}
