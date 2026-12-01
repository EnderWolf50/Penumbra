using Dalamud.Bindings.ImGui;
using OtterGui.Text;

namespace Penumbra;

public enum ChangedItemMode
{
    GroupedCollapsed,
    GroupedExpanded,
    Alphabetical,
}

public static class ChangedItemModeExtensions
{
    public static ReadOnlySpan<byte> ToName(this ChangedItemMode mode)
        => mode switch
        {
            ChangedItemMode.GroupedCollapsed => Loc.U8("Grouped (Collapsed)"),
            ChangedItemMode.GroupedExpanded  => Loc.U8("Grouped (Expanded)"),
            ChangedItemMode.Alphabetical     => Loc.U8("Alphabetical"),
            _                                => Loc.U8("Error"),
        };

    public static ReadOnlySpan<byte> ToTooltip(this ChangedItemMode mode)
        => mode switch
        {
            ChangedItemMode.GroupedCollapsed =>
                Loc.U8("Display items as groups by their model and slot. Collapse those groups to a single item by default. Prefers items with more changes affecting them or configured items as the main item."),
            ChangedItemMode.GroupedExpanded =>
                Loc.U8("Display items as groups by their model and slot. Expand those groups showing all items by default. Prefers items with more changes affecting them or configured items as the main item."),
            ChangedItemMode.Alphabetical => Loc.U8("Display all changed items in a single list sorted alphabetically."),
            _                            => ""u8,
        };

    public static bool DrawCombo(ReadOnlySpan<byte> label, ChangedItemMode value, float width, Action<ChangedItemMode> setter)
    {
        ImGui.SetNextItemWidth(width);
        using var combo = ImUtf8.Combo(label, value.ToName());
        if (!combo)
            return false;

        var ret = false;
        foreach (var newValue in Enum.GetValues<ChangedItemMode>())
        {
            var selected = ImUtf8.Selectable(newValue.ToName(), newValue == value);
            if (selected)
            {
                ret = true;
                setter(newValue);
            }

            ImUtf8.HoverTooltip(newValue.ToTooltip());
        }

        return ret;
    }
}
