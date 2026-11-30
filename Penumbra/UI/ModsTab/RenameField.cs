namespace Penumbra.UI.ModsTab;

public enum RenameField
{
    None,
    RenameSearchPath,
    RenameData,
    BothSearchPathPrio,
    BothDataPrio,
}

public static class RenameFieldExtensions
{
    public static (string Name, string Desc) GetData(this RenameField value)
        => value switch
        {
            RenameField.None             => (Loc.T("None"), Loc.T("Show no rename fields in the context menu for mods.")),
            RenameField.RenameSearchPath => (Loc.T("Search Path"), Loc.T("Show only the search path / move field in the context menu for mods.")),
            RenameField.RenameData       => (Loc.T("Mod Name"), Loc.T("Show only the mod name field in the context menu for mods.")),
            RenameField.BothSearchPathPrio => (Loc.T("Both (Focus Search Path)"),
                Loc.T("Show both rename fields in the context menu for mods, but put the keyboard cursor on the search path field.")),
            RenameField.BothDataPrio => (Loc.T("Both (Focus Mod Name)"),
                Loc.T("Show both rename fields in the context menu for mods, but put the keyboard cursor on the mod name field")),
            _ => (string.Empty, string.Empty),
        };
}
