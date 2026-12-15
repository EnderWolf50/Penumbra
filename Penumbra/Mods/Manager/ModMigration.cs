using Dalamud.Interface.ImGuiNotification;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using OtterGui.Classes;
using OtterGui.Extensions;
using Penumbra.Api.Enums;
using Penumbra.Mods.Editor;
using Penumbra.Mods.Groups;
using Penumbra.Mods.Settings;
using Penumbra.Mods.SubMods;
using Penumbra.Services;
using Penumbra.String.Classes;

namespace Penumbra.Mods.Manager;

public static partial class ModMigration
{
    [GeneratedRegex(@"group_\d{3}_", RegexOptions.Compiled | RegexOptions.NonBacktracking | RegexOptions.ExplicitCapture)]
    private static partial Regex GroupRegex();

    [GeneratedRegex("^group_", RegexOptions.Compiled)]
    private static partial Regex GroupStartRegex();

    public static bool Migrate(ModCreator creator, SaveService saveService, Mod mod, JObject json, ref uint fileVersion)
        => MigrateV0ToV1(creator, saveService, mod, json, ref fileVersion)
         || MigrateV1ToV2(saveService, mod, ref fileVersion)
         || MigrateV2ToV3(mod, ref fileVersion)
         || MigrateV4ToV3(creator, saveService, mod, json, ref fileVersion);

    /// <summary> Write the default data and groups a version 4 meta holds inline to the default and group files this version reads. </summary>
    private static bool MigrateV4ToV3(ModCreator creator, SaveService saveService, Mod mod, JObject json, ref uint fileVersion)
    {
        if (fileVersion != 4)
            return false;

        var files = SplitV4Meta(json);
        // meta.json is rewritten last, so a run that stopped before it leaves group files that would load as extra groups.
        foreach (var file in saveService.FileNames.GetOptionGroupFiles(mod).ToArray())
            file.Delete();

        var onlyAscii = creator.Config.ReplaceNonAsciiOnImport;
        WriteIndented(saveService.FileNames.OptionGroupFile(mod.ModPath.FullName, -1, string.Empty, onlyAscii), files.Default);
        foreach (var (group, index) in files.Groups.WithIndex())
        {
            var name = group[nameof(IModGroup.Name)]?.Value<string>() ?? string.Empty;
            WriteIndented(saveService.FileNames.OptionGroupFile(mod.ModPath.FullName, index, name, onlyAscii), group);
        }

        if (files.UnsupportedKeys.Count > 0)
            Penumbra.Messager.NotificationMessage(
                Loc.F(
                    "Mod {0} was made with a newer Penumbra and uses conditional or nested groups ({1}), which this version can not apply. All its groups and options are shown, and every option applies without its conditions.",
                    mod.Name, string.Join(", ", files.UnsupportedKeys)), NotificationType.Warning);

        fileVersion = 3;
        return true;
    }

    private static void WriteIndented(string path, JObject json)
        => File.WriteAllText(path, json.ToString(Formatting.Indented));

    private static bool MigrateV2ToV3(Mod _, ref uint fileVersion)
    {
        if (fileVersion > 2)
            return false;

        // Remove import time.
        fileVersion = 3;
        return true;
    }

    private static bool MigrateV1ToV2(SaveService saveService, Mod mod, ref uint fileVersion)
    {
        if (fileVersion > 1)
            return false;

        if (!saveService.FileNames.GetOptionGroupFiles(mod).All(g => GroupRegex().IsMatch(g.Name)))
            foreach (var (group, index) in saveService.FileNames.GetOptionGroupFiles(mod).WithIndex().ToArray())
            {
                var newName = GroupStartRegex().Replace(group.Name, $"group_{index + 1:D3}_");
                try
                {
                    if (newName != group.Name)
                        group.MoveTo(Path.Combine(group.DirectoryName ?? string.Empty, newName), false);
                }
                catch (Exception e)
                {
                    Penumbra.Log.Error($"Could not rename group file {group.Name} to {newName} during migration:\n{e}");
                }
            }

        fileVersion = 2;

        return true;
    }

    private static bool MigrateV0ToV1(ModCreator creator, SaveService saveService, Mod mod, JObject json, ref uint fileVersion)
    {
        if (fileVersion > 0)
            return false;

        var swaps         = json["FileSwaps"]?.ToObject<Dictionary<Utf8GamePath, FullPath>>() ?? [];
        var groups        = json["Groups"]?.ToObject<Dictionary<string, OptionGroupV0>>() ?? [];
        var priority      = new ModPriority(1);
        var seenMetaFiles = new HashSet<FullPath>();
        foreach (var group in groups.Values)
            ConvertGroup(creator, mod, group, ref priority, seenMetaFiles);

        foreach (var unusedFile in mod.FindUnusedFiles().Where(f => !seenMetaFiles.Contains(f)))
        {
            if (unusedFile.ToGamePath(mod.ModPath, out var gamePath)
             && !mod.Default.Files.TryAdd(gamePath, unusedFile))
                Penumbra.Log.Error($"Could not add {gamePath} because it already points to {mod.Default.Files[gamePath]}.");
        }

        mod.Default.FileSwaps.Clear();
        mod.Default.FileSwaps.EnsureCapacity(swaps.Count);
        foreach (var (gamePath, swapPath) in swaps)
            mod.Default.FileSwaps.Add(gamePath, swapPath);

        creator.IncorporateAllMetaChanges(mod, true, true);
        saveService.SaveAllOptionGroups(mod, false, creator.Config.ReplaceNonAsciiOnImport);

        // Delete meta files.
        foreach (var file in seenMetaFiles.Where(f => f.Exists))
        {
            try
            {
                File.Delete(file.FullName);
            }
            catch (Exception e)
            {
                Penumbra.Log.Warning($"Could not delete meta file {file.FullName} during migration:\n{e}");
            }
        }

        // Delete old meta files.
        var oldMetaFile = Path.Combine(mod.ModPath.FullName, "metadata_manipulations.json");
        if (File.Exists(oldMetaFile))
            try
            {
                File.Delete(oldMetaFile);
            }
            catch (Exception e)
            {
                Penumbra.Log.Warning($"Could not delete old meta file {oldMetaFile} during migration:\n{e}");
            }

        fileVersion = 1;
        saveService.ImmediateSave(new ModSaveGroup(mod.ModPath, mod.Default, creator.Config.ReplaceNonAsciiOnImport));

        return true;
    }

    private static void ConvertGroup(ModCreator creator, Mod mod, OptionGroupV0 group, ref ModPriority priority,
        HashSet<FullPath> seenMetaFiles)
    {
        if (group.Options.Count == 0)
            return;

        switch (group.SelectionType)
        {
            case GroupType.Multi:

                var optionPriority = ModPriority.Default;
                var newMultiGroup = new MultiModGroup(mod)
                {
                    Name        = group.GroupName,
                    Priority    = priority++,
                    Description = string.Empty,
                };
                mod.Groups.Add(newMultiGroup);
                foreach (var option in group.Options)
                    newMultiGroup.OptionData.Add(SubModFromOption(creator, mod, newMultiGroup, option, optionPriority++, seenMetaFiles));

                break;
            case GroupType.Single:
                if (group.Options.Count == 1)
                {
                    AddFilesToSubMod(mod.Default, mod.ModPath, group.Options[0], seenMetaFiles);
                    return;
                }

                var newSingleGroup = new SingleModGroup(mod)
                {
                    Name        = group.GroupName,
                    Priority    = priority++,
                    Description = string.Empty,
                };
                mod.Groups.Add(newSingleGroup);
                foreach (var option in group.Options)
                    newSingleGroup.OptionData.Add(SubModFromOption(creator, mod, newSingleGroup, option, seenMetaFiles));

                break;
        }
    }

    private static void AddFilesToSubMod(IModDataContainer mod, DirectoryInfo basePath, OptionV0 option, HashSet<FullPath> seenMetaFiles)
    {
        foreach (var (relPath, gamePaths) in option.OptionFiles)
        {
            var fullPath = new FullPath(basePath, relPath);
            foreach (var gamePath in gamePaths)
                mod.Files.TryAdd(gamePath, fullPath);

            if (fullPath.Extension is ".meta" or ".rgsp")
                seenMetaFiles.Add(fullPath);
        }
    }

    private static SingleSubMod SubModFromOption(ModCreator creator, Mod mod, SingleModGroup group, OptionV0 option,
        HashSet<FullPath> seenMetaFiles)
    {
        var subMod = new SingleSubMod(group)
        {
            Name        = option.OptionName,
            Description = option.OptionDesc,
        };
        AddFilesToSubMod(subMod, mod.ModPath, option, seenMetaFiles);
        creator.IncorporateMetaChanges(subMod, mod.ModPath, false);
        return subMod;
    }

    private static MultiSubMod SubModFromOption(ModCreator creator, Mod mod, MultiModGroup group, OptionV0 option,
        ModPriority priority, HashSet<FullPath> seenMetaFiles)
    {
        var subMod = new MultiSubMod(group)
        {
            Name        = option.OptionName,
            Description = option.OptionDesc,
            Priority    = priority,
        };
        AddFilesToSubMod(subMod, mod.ModPath, option, seenMetaFiles);
        creator.IncorporateMetaChanges(subMod, mod.ModPath, false);
        return subMod;
    }

    private struct OptionV0
    {
        public string OptionName = string.Empty;
        public string OptionDesc = string.Empty;

        [JsonProperty(ItemConverterType = typeof(SingleOrArrayConverter<Utf8GamePath>))]
        public Dictionary<Utf8RelPath, HashSet<Utf8GamePath>> OptionFiles = new();

        public OptionV0()
        { }
    }

    private struct OptionGroupV0
    {
        public string GroupName = string.Empty;

        [JsonConverter(typeof(Newtonsoft.Json.Converters.StringEnumConverter))]
        public GroupType SelectionType = GroupType.Single;

        public List<OptionV0> Options = [];

        public OptionGroupV0()
        { }
    }

    // Not used anymore, but required for migration.
    private class SingleOrArrayConverter<T> : JsonConverter
    {
        public override bool CanConvert(Type objectType)
            => objectType == typeof(HashSet<T>);

        public override object ReadJson(JsonReader reader, Type objectType, object? existingValue, JsonSerializer serializer)
        {
            var token = JToken.Load(reader);

            if (token.Type == JTokenType.Array)
                return token.ToObject<HashSet<T>>() ?? [];

            var tmp = token.ToObject<T>();
            return tmp != null
                ? new HashSet<T> { tmp }
                : [];
        }

        public override bool CanWrite
            => true;

        public override void WriteJson(JsonWriter writer, object? value, JsonSerializer serializer)
        {
            writer.WriteStartArray();
            if (value != null)
            {
                var v = (HashSet<T>)value;
                foreach (var val in v)
                    serializer.Serialize(writer, val?.ToString());
            }

            writer.WriteEndArray();
        }
    }
}
