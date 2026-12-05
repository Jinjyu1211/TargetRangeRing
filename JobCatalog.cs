namespace TargetRangeRing;

internal readonly record struct JobEntry(uint Id, string Name, bool DefaultEnabled);

internal static class JobCatalog
{
    // ClassJob 43 = BST (beastmaster), verified against XIVAPI ClassJob on 2026-12-03.
    // Explicit advanced combat jobs exclude base classes, crafters and gatherers.
    public static readonly JobEntry[] Jobs =
    {
        new(19, "骑士", true), new(21, "战士", true), new(32, "暗黑骑士", true), new(37, "绝枪战士", true),
        new(20, "武僧", true), new(22, "龙骑士", true), new(30, "忍者", true), new(34, "武士", true),
        new(39, "钐镰客", true), new(41, "蝰蛇剑士", true), new(43, "御兽师", true),
        new(24, "白魔法师", false), new(28, "学者", false), new(33, "占星术士", false), new(40, "贤者", false),
        new(23, "吟游诗人", false), new(31, "机工士", false), new(38, "舞者", false),
        new(25, "黑魔法师", false), new(27, "召唤师", false), new(35, "赤魔法师", false),
        new(36, "青魔法师", false), new(42, "绘灵法师", false),
    };

    public static bool IsDefault(uint id)
    {
        foreach (var job in Jobs) if (job.Id == id) return job.DefaultEnabled;
        return false;
    }

    public static bool CanAdd(uint id)
    {
        foreach (var job in Jobs) if (job.Id == id) return !job.DefaultEnabled;
        return false;
    }
}
