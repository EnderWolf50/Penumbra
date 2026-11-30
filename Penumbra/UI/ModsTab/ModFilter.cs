namespace Penumbra.UI.ModsTab;

[Flags]
public enum ModFilter
{
    Enabled                = 1 << 0,
    Disabled               = 1 << 1,
    Favorite               = 1 << 2,
    NotFavorite            = 1 << 3,
    NoConflict             = 1 << 4,
    SolvedConflict         = 1 << 5,
    UnsolvedConflict       = 1 << 6,
    HasNoMetaManipulations = 1 << 7,
    HasMetaManipulations   = 1 << 8,
    HasNoFileSwaps         = 1 << 9,
    HasFileSwaps           = 1 << 10,
    HasConfig              = 1 << 11,
    HasNoConfig            = 1 << 12,
    HasNoFiles             = 1 << 13,
    HasFiles               = 1 << 14,
    IsNew                  = 1 << 15,
    NotNew                 = 1 << 16,
    Inherited              = 1 << 17,
    Uninherited            = 1 << 18,
    Temporary              = 1 << 19,
    NotTemporary           = 1 << 20,
    Undefined              = 1 << 21,
};

public static class ModFilterExtensions
{
    public const ModFilter UnfilteredStateMods = (ModFilter)((1 << 22) - 1);

    public static IReadOnlyList<(ModFilter On, ModFilter Off, string Name)> TriStatePairs =
    [
        (ModFilter.Enabled, ModFilter.Disabled, Loc.T("Enabled")),
        (ModFilter.IsNew, ModFilter.NotNew, Loc.T("Newly Imported")),
        (ModFilter.Favorite, ModFilter.NotFavorite, Loc.T("Favorite")),
        (ModFilter.HasConfig, ModFilter.HasNoConfig, Loc.T("Has Options")),
        (ModFilter.HasFiles, ModFilter.HasNoFiles, Loc.T("Has Redirections")),
        (ModFilter.HasMetaManipulations, ModFilter.HasNoMetaManipulations, Loc.T("Has Meta Manipulations")),
        (ModFilter.HasFileSwaps, ModFilter.HasNoFileSwaps, Loc.T("Has File Swaps")),
        (ModFilter.Temporary, ModFilter.NotTemporary, Loc.T("Temporary")),
    ];

    public static IReadOnlyList<IReadOnlyList<(ModFilter Filter, string Name)>> Groups =
    [
        [
            (ModFilter.NoConflict, Loc.T("Has No Conflicts")),
            (ModFilter.SolvedConflict, Loc.T("Has Solved Conflicts")),
            (ModFilter.UnsolvedConflict, Loc.T("Has Unsolved Conflicts")),
        ],
        [
            (ModFilter.Undefined, Loc.T("Not Configured")),
            (ModFilter.Inherited, Loc.T("Inherited Configuration")),
            (ModFilter.Uninherited, Loc.T("Own Configuration")),
        ],
    ];
}
