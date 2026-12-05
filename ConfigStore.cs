using System.Text.Json;
using System.Text.Json.Nodes;

namespace TargetRangeRing;

internal static class ConfigStore
{
    private static readonly JsonSerializerOptions Options = new() { IncludeFields = true, WriteIndented = true };

    public static Config Load(string path, string legacyPath)
    {
        if (File.Exists(path)) return Read(path);
        // Old releases mistakenly saved into the host file. Import only an identifiable
        // TargetRangeRing document; never write or delete that file.
        if (File.Exists(legacyPath))
        {
            var root = JsonNode.Parse(File.ReadAllText(legacyPath)) as JsonObject;
            if (root?.ContainsKey("AutoAttackColor") == true && root.ContainsKey("CustomRingDistance"))
                return Read(legacyPath);
        }
        return new Config();
    }

    private static Config Read(string path)
    {
        var config = JsonSerializer.Deserialize<Config>(File.ReadAllText(path), Options)
            ?? throw new InvalidDataException("配置文件内容为空");
        config.AdditionalJobs ??= new();
        foreach (var id in config.AdditionalJobs.Keys.ToArray())
        {
            if (!JobCatalog.CanAdd(id)) { config.AdditionalJobs.Remove(id); continue; }
            var settings = config.AdditionalJobs[id] ?? new JobRingSettings();
            config.AdditionalJobs[id] = settings;
            settings.Rings ??= new();
            var ids = new HashSet<string>();
            settings.Rings.RemoveAll(r => r == null || !string.IsNullOrWhiteSpace(r.PresetId));
            foreach (var ring in settings.Rings)
            {
                ring.RequiredBuffIds = (ring.RequiredBuffIds ?? new()).Where(id => id != 0).Distinct().ToList();
                if (string.IsNullOrWhiteSpace(ring.Id) || !ids.Add(ring.Id))
                {
                    ring.Id = Guid.NewGuid().ToString("N");
                    ids.Add(ring.Id);
                }
            }
        }
        config.Version = 19;
        return config;
    }

    public static void Save(string path, Config config)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var temp = path + ".tmp";
        File.WriteAllText(temp, JsonSerializer.Serialize(config, Options));
        File.Move(temp, path, overwrite: true);
    }
}
