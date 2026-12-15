using Newtonsoft.Json.Linq;

namespace Penumbra.Mods.Manager;

public static partial class ModMigration
{
    /// <summary> The contents of default_mod.json and of every group file, in group order, that a version 4 meta.json splits into. </summary>
    /// <param name="UnsupportedKeys"> Keys with which newer Penumbra shows or applies groups and options only under conditions, which this version can not represent. </param>
    internal sealed record V3Files(JObject Default, IReadOnlyList<JObject> Groups, IReadOnlyList<string> UnsupportedKeys);

    private static readonly string[] ConditionalLayoutKeys = ["Condition", "ParentSetting", "Layout"];

    /// <summary> The feature newer Penumbra requires of a mod whose groups or options use the conditional layout keys or an option color, all of which the conversion drops. </summary>
    private const string LayoutFeature = "Layout";

    /// <summary> The required features of a meta this version can load: a version 4 meta loses its Layout requirement along with what needs it. </summary>
    internal static IEnumerable<string> ReadableRequiredFeatures(uint fileVersion, IEnumerable<string> features)
        => fileVersion == 4 ? features.Where(feature => feature != LayoutFeature) : features;

    /// <summary> Split a version 4 meta, which holds its default data and groups inline, into the files version 3 reads them from. </summary>
    /// <remarks> Throws on a malformed meta, before anything is written. </remarks>
    internal static V3Files SplitV4Meta(JObject meta)
    {
        var defaultData = meta["DefaultData"] switch
        {
            null or { Type: JTokenType.Null } => new JObject(),
            JObject data                      => WithoutNullProperties(data),
            var token                         => throw new InvalidDataException($"DefaultData is a {token.Type}, not an object."),
        };

        List<JObject> groups = meta["Groups"] switch
        {
            null or { Type: JTokenType.Null } => [],
            JArray array                      => array.Where(g => g.Type is not JTokenType.Null).Select(ToV3Group).ToList(),
            var token                         => throw new InvalidDataException($"Groups is a {token.Type}, not an array."),
        };

        var unsupportedKeys = ConditionalLayoutKeys
            .Where(key => groups.Any(group => group[key] is not null || ChildObjects(group, "Options").Any(option => option[key] is not null)))
            .ToList();
        return new V3Files(defaultData, groups, unsupportedKeys);
    }

    // Newer Penumbra reads a null property as an absent one, while the version 3 loaders cast Files and FileSwaps to objects and fail on null.
    private static JObject ToV3Group(JToken token)
    {
        if (token is not JObject group)
            throw new InvalidDataException($"A group is a {token.Type}, not an object.");

        var ret = WithoutNullProperties(group);
        foreach (var key in (string[])["Options", "Containers"])
        {
            if (ret[key] is JArray array)
                ret[key] = new JArray(array.Select(element => element is JObject obj ? WithoutNullProperties(obj) : element));
        }

        return ret;
    }

    private static IEnumerable<JObject> ChildObjects(JObject parent, string key)
        => (parent[key] as JArray)?.OfType<JObject>() ?? [];

    private static JObject WithoutNullProperties(JObject source)
        => new(source.Properties().Where(p => p.Value.Type is not JTokenType.Null).Select(p => new JProperty(p.Name, p.Value.DeepClone())));
}
