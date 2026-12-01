using Dalamud.Bindings.ImGui;
using Dalamud.Game;
using FFXIVClientStructs.FFXIV.Client.System.Resource;
using FFXIVClientStructs.FFXIV.Client.System.Resource.Handle;
using FFXIVClientStructs.Interop;
using FFXIVClientStructs.STD;
using OtterGui;
using OtterGui.Raii;
using OtterGui.Services;
using OtterGui.Widgets;
using Penumbra.Interop.Hooks.ResourceLoading;
using Penumbra.String.Classes;

namespace Penumbra.UI.Tabs;

public class ResourceTab(Configuration config, ResourceManagerService resourceManager, ISigScanner sigScanner)
    : ITab, IUiService
{
    public ReadOnlySpan<byte> Label
        => Loc.U8("Resource Manager###Resource Manager");

    public bool IsVisible
        => config.DebugMode;

    /// <summary> Draw a tab to iterate over the main resource maps and see what resources are currently loaded. </summary>
    public void DrawContent()
    {
        // Filter for resources containing the input string.
        ImGui.SetNextItemWidth(-1);
        ImGui.InputTextWithHint("##resourceFilter", "Filter...", ref _resourceManagerFilter, Utf8GamePath.MaxGamePathLength);

        using var child = ImRaii.Child("##ResourceManagerTab", -Vector2.One);
        if (!child)
            return;

        unsafe
        {
            resourceManager.IterateGraphs(DrawCategoryContainer);
        }

        ImGui.NewLine();
        unsafe
        {
            ImGui.TextUnformatted(
                Loc.F("Static Address: 0x{0:X} (+0x{1:X})", (ulong)resourceManager.ResourceManagerAddress, (ulong)resourceManager.ResourceManagerAddress - (ulong)sigScanner.Module.BaseAddress));
            ImGui.TextUnformatted(Loc.F("Actual Address: 0x{0:X}", (ulong)resourceManager.ResourceManager));
        }
    }

    private float  _hashColumnWidth;
    private float  _pathColumnWidth;
    private float  _refsColumnWidth;
    private string _resourceManagerFilter = string.Empty;

    /// <summary> Draw a single resource map. </summary>
    private unsafe void DrawResourceMap(ResourceCategory category, uint ext, StdMap<uint, Pointer<ResourceHandle>>* map)
    {
        if (map == null)
            return;

        var       label = GetNodeLabel((uint)category, ext, map->Count);
        using var tree  = ImRaii.TreeNode(label);
        if (!tree || map->Count == 0)
            return;

        using var table = ImRaii.Table("##table", 4, ImGuiTableFlags.SizingFixedFit | ImGuiTableFlags.RowBg);
        if (!table)
            return;

        ImGui.TableSetupColumn(Loc.T("Hash"), ImGuiTableColumnFlags.WidthFixed, _hashColumnWidth);
        ImGui.TableSetupColumn(Loc.T("Ptr"),  ImGuiTableColumnFlags.WidthFixed, _hashColumnWidth);
        ImGui.TableSetupColumn(Loc.T("Path"), ImGuiTableColumnFlags.WidthFixed, _pathColumnWidth);
        ImGui.TableSetupColumn(Loc.T("Refs"), ImGuiTableColumnFlags.WidthFixed, _refsColumnWidth);
        ImGui.TableHeadersRow();

        resourceManager.IterateResourceMap(map, (hash, r) =>
        {
            // Filter unwanted names.
            if (_resourceManagerFilter.Length != 0
             && !r->FileName.ToString().Contains(_resourceManagerFilter, StringComparison.OrdinalIgnoreCase))
                return;

            var address = $"0x{(ulong)r:X}";
            ImGuiUtil.DrawTableColumn($"0x{hash:X8}");
            ImGui.TableNextColumn();
            ImGuiUtil.CopyOnClickSelectable(address);

            var resource = (Interop.Structs.ResourceHandle*)r;
            ImGui.TableNextColumn();
            UiHelpers.Text(resource);
            if (ImGui.IsItemClicked())
            {
                var data = resource->CsHandle.GetData();
                if (data != null)
                {
                    var length = (int)resource->CsHandle.GetLength();
                    ImGui.SetClipboardText(string.Join(" ",
                        new ReadOnlySpan<byte>(data, length).ToArray().Select(b => b.ToString("X2"))));
                }
            }

            ImGuiUtil.HoverTooltip(Loc.T("Click to copy byte-wise file data to clipboard, if any."));

            ImGuiUtil.DrawTableColumn(r->RefCount.ToString());
        });
    }

    /// <summary> Draw a full category for the resource manager. </summary>
    private unsafe void DrawCategoryContainer(ResourceCategory category,
        StdMap<uint, Pointer<StdMap<uint, Pointer<ResourceHandle>>>>* map, int idx)
    {
        if (map == null)
            return;

        using var tree = ImRaii.TreeNode(Loc.F("({0:D2}) {1} (Ex {2}) - {3}###{4}_{5}", (uint)category, category, idx, map->Count, (uint)category, idx));
        if (tree)
        {
            SetTableWidths();
            resourceManager.IterateExtMap(map, (ext, m) => DrawResourceMap(category, ext, m));
        }
    }

    /// <summary> Obtain a label for an extension node. </summary>
    private static string GetNodeLabel(uint label, uint type, int count)
    {
        var (lowest, mid1, mid2, highest) = Functions.SplitBytes(type);
        return highest == 0
            ? $"({type:X8}) {(char)mid2}{(char)mid1}{(char)lowest} - {count}###{label}{type}"
            : $"({type:X8}) {(char)highest}{(char)mid2}{(char)mid1}{(char)lowest} - {count}###{label}{type}";
    }

    /// <summary> Set the widths for a resource table. </summary>
    private void SetTableWidths()
    {
        _hashColumnWidth = 100 * UiHelpers.Scale;
        _pathColumnWidth = ImGui.GetWindowContentRegionMax().X - ImGui.GetWindowContentRegionMin().X - 300 * UiHelpers.Scale;
        _refsColumnWidth = 30 * UiHelpers.Scale;
    }
}
