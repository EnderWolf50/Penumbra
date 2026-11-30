using Dalamud.Interface;
using Dalamud.Interface.ImGuiNotification;
using Dalamud.Bindings.ImGui;
using OtterGui.Raii;
using OtterGui;
using OtterGui.Classes;
using Penumbra.GameData;
using Penumbra.GameData.Files;
using Penumbra.GameData.Interop;
using Penumbra.String;
using static Penumbra.GameData.Files.ShpkFile;
using OtterGui.Widgets;
using OtterGui.Text;
using Penumbra.GameData.Structs;
using OtterGui.Extensions;

namespace Penumbra.UI.AdvancedWindow;

public partial class ModEditWindow
{
    private static readonly CiByteString DisassemblyLabel = CiByteString.FromSpanUnsafe("##disassembly"u8, true, true, true);

    private readonly FileEditor<ShpkTab> _shaderPackageTab;

    private static bool DrawShaderPackagePanel(ShpkTab file, bool disabled)
    {
        DrawShaderPackageSummary(file);

        ImGui.Dummy(new Vector2(ImGui.GetTextLineHeight() / 2));
        DrawShaderPackageFilterSection(file);

        var ret = false;
        ImGui.Dummy(new Vector2(ImGui.GetTextLineHeight() / 2));
        ret |= DrawShaderPackageShaderArray(file, Loc.T("Vertex Shader"), file.Shpk.VertexShaders, disabled);

        ImGui.Dummy(new Vector2(ImGui.GetTextLineHeight() / 2));
        ret |= DrawShaderPackageShaderArray(file, Loc.T("Pixel Shader"), file.Shpk.PixelShaders, disabled);

        ImGui.Dummy(new Vector2(ImGui.GetTextLineHeight() / 2));
        ret |= DrawShaderPackageMaterialParamLayout(file, disabled);

        ImGui.Dummy(new Vector2(ImGui.GetTextLineHeight() / 2));
        ret |= DrawShaderPackageResources(file, disabled);

        ImGui.Dummy(new Vector2(ImGui.GetTextLineHeight() / 2));
        DrawShaderPackageSelection(file);

        ImGui.Dummy(new Vector2(ImGui.GetTextLineHeight() / 2));
        DrawOtherShaderPackageDetails(file);

        ret |= file.Shpk.IsChanged();

        return !disabled && ret;
    }

    private static void DrawShaderPackageSummary(ShpkTab tab)
    {
        if (tab.Shpk.IsLegacy)
            ImUtf8.Text(Loc.T("This legacy shader package will not work in the current version of the game. Do not attempt to load it."),
                ImGuiUtil.HalfBlendText(0x80u)); // Half red
        ImUtf8.Text(tab.Header);
        if (!tab.Shpk.Disassembled)
            ImUtf8.Text(Loc.T("Your system doesn't support disassembling shaders. Some functionality will be missing."),
                ImGuiUtil.HalfBlendText(0x80u)); // Half red
    }

    private static void DrawShaderExportButton(ShpkTab tab, string objectName, Shader shader, int idx)
    {
        if (!ImUtf8.Button(Loc.F("Export Shader Program Blob ({0} bytes)", shader.Blob.Length)))
            return;

        var defaultName = objectName[0] switch
        {
            'V' => $"vs{idx}",
            'P' => $"ps{idx}",
            _   => throw new NotImplementedException(),
        };

        var blob = shader.Blob;
        tab.FileDialog.OpenSavePicker($"Export {objectName} #{idx} Program Blob to...", tab.Extension, defaultName, tab.Extension,
            (success, name) =>
            {
                if (!success)
                    return;

                try
                {
                    File.WriteAllBytes(name, blob);
                }
                catch (Exception e)
                {
                    Penumbra.Messager.NotificationMessage(e, Loc.F("Could not export {0}{1} to {2}.", defaultName, tab.Extension, name),
                        NotificationType.Error, false);
                    return;
                }

                Penumbra.Messager.NotificationMessage(
                    Loc.F("Shader Program Blob {0}{1} exported successfully to {2}.", defaultName, tab.Extension, Path.GetFileName(name)),
                    NotificationType.Success, false);
            }, null, false);
    }

    private static void DrawShaderImportButton(ShpkTab tab, string objectName, Shader[] shaders, int idx)
    {
        if (!ImUtf8.Button(Loc.T("Replace Shader Program Blob")))
            return;

        tab.FileDialog.OpenFilePicker($"Replace {objectName} #{idx} Program Blob...", "Shader Program Blobs{.o,.cso,.dxbc,.dxil}",
            (success, name) =>
            {
                if (!success)
                    return;

                try
                {
                    shaders[idx].Blob = File.ReadAllBytes(name[0]);
                }
                catch (Exception e)
                {
                    Penumbra.Messager.NotificationMessage(e, Loc.F("Could not import {0}.", name), NotificationType.Error, false);
                    return;
                }

                try
                {
                    shaders[idx].UpdateResources(tab.Shpk);
                    tab.Shpk.UpdateResources();
                    tab.UpdateFilteredUsed();
                }
                catch (Exception e)
                {
                    tab.Shpk.SetInvalid();
                    Penumbra.Messager.NotificationMessage(e, Loc.F("Failed to update resources after importing {0}.", name), NotificationType.Error,
                        false);
                    return;
                }

                tab.Shpk.SetChanged();
            }, 1, null, false);
    }

    private static unsafe void DrawRawDisassembly(Shader shader)
    {
        using var tree = ImUtf8.TreeNode(Loc.T("Raw Program Disassembly"));
        if (!tree)
            return;

        using var font = ImRaii.PushFont(UiBuilder.MonoFont);
        var       size = new Vector2(ImGui.GetContentRegionAvail().X, ImGui.GetTextLineHeight() * 20);
        ImGuiNative.InputTextMultiline(DisassemblyLabel.Path, shader.Disassembly!.RawDisassembly.Path,
            (uint)shader.Disassembly!.RawDisassembly.Length + 1, size,
            ImGuiInputTextFlags.ReadOnly, null, null);
    }

    private static void DrawShaderUsage(ShpkTab tab, Shader shader)
    {
        using (var node = ImUtf8.TreeNode(Loc.T("Used with Shader Keys")))
        {
            if (node)
            {
                foreach (var (key, keyIdx) in shader.SystemValues!.WithIndex())
                {
                    ImUtf8.TreeNode(
                        Loc.F("Used with System Key {0} \u2208 {{ {1} }}", tab.TryResolveName(tab.Shpk.SystemKeys[keyIdx].Id), tab.NameSetToString(key)),
                        ImGuiTreeNodeFlags.Leaf | ImGuiTreeNodeFlags.Bullet).Dispose();
                }

                foreach (var (key, keyIdx) in shader.SceneValues!.WithIndex())
                {
                    ImUtf8.TreeNode(
                        Loc.F("Used with Scene Key {0} \u2208 {{ {1} }}", tab.TryResolveName(tab.Shpk.SceneKeys[keyIdx].Id), tab.NameSetToString(key)),
                        ImGuiTreeNodeFlags.Leaf | ImGuiTreeNodeFlags.Bullet).Dispose();
                }

                foreach (var (key, keyIdx) in shader.MaterialValues!.WithIndex())
                {
                    ImUtf8.TreeNode(
                        Loc.F("Used with Material Key {0} \u2208 {{ {1} }}", tab.TryResolveName(tab.Shpk.MaterialKeys[keyIdx].Id), tab.NameSetToString(key)),
                        ImGuiTreeNodeFlags.Leaf | ImGuiTreeNodeFlags.Bullet).Dispose();
                }

                foreach (var (key, keyIdx) in shader.SubViewValues!.WithIndex())
                {
                    ImUtf8.TreeNode(Loc.F("Used with Sub-View Key #{0} \u2208 {{ {1} }}", keyIdx, tab.NameSetToString(key)),
                        ImGuiTreeNodeFlags.Leaf | ImGuiTreeNodeFlags.Bullet).Dispose();
                }
            }
        }

        ImUtf8.TreeNode(Loc.F("Used in Passes: {0}", tab.NameSetToString(shader.Passes)), ImGuiTreeNodeFlags.Leaf | ImGuiTreeNodeFlags.Bullet).Dispose();
    }

    private static void DrawShaderPackageFilterSection(ShpkTab tab)
    {
        if (!ImUtf8.CollapsingHeader(tab.FilterPopCount == tab.FilterMaximumPopCount ? Loc.T("Filters###Filters") : Loc.T("Filters (ACTIVE)###Filters")))
            return;

        foreach (var (key, keyIdx) in tab.Shpk.SystemKeys.WithIndex())
            DrawShaderPackageFilterSet(tab, Loc.F("System Key {0}", tab.TryResolveName(key.Id)), ref tab.FilterSystemValues[keyIdx]);

        foreach (var (key, keyIdx) in tab.Shpk.SceneKeys.WithIndex())
            DrawShaderPackageFilterSet(tab, Loc.F("Scene Key {0}", tab.TryResolveName(key.Id)), ref tab.FilterSceneValues[keyIdx]);

        foreach (var (key, keyIdx) in tab.Shpk.MaterialKeys.WithIndex())
            DrawShaderPackageFilterSet(tab, Loc.F("Material Key {0}", tab.TryResolveName(key.Id)), ref tab.FilterMaterialValues[keyIdx]);

        foreach (var (_, keyIdx) in tab.Shpk.SubViewKeys.WithIndex())
            DrawShaderPackageFilterSet(tab, Loc.F("Sub-View Key #{0}", keyIdx), ref tab.FilterSubViewValues[keyIdx]);

        DrawShaderPackageFilterSet(tab, Loc.T("Passes"), ref tab.FilterPasses);
    }

    private static void DrawShaderPackageFilterSet(ShpkTab tab, string label, ref SharedSet<uint, uint> values)
    {
        if (values.PossibleValues == null)
        {
            ImUtf8.TreeNode(label, ImGuiTreeNodeFlags.Leaf | ImGuiTreeNodeFlags.Bullet).Dispose();
            return;
        }

        using var node = ImUtf8.TreeNode(label);
        if (!node)
            return;

        foreach (var value in values.PossibleValues)
        {
            var contains = values.Contains(value);
            if (!ImUtf8.Checkbox($"{tab.TryResolveName(value)}", ref contains))
                continue;

            if (contains)
            {
                if (values.AddExisting(value))
                {
                    ++tab.FilterPopCount;
                    tab.UpdateFilteredUsed();
                }
            }
            else
            {
                if (values.Remove(value))
                {
                    --tab.FilterPopCount;
                    tab.UpdateFilteredUsed();
                }
            }
        }
    }

    private static bool DrawShaderPackageShaderArray(ShpkTab tab, string objectName, Shader[] shaders, bool disabled)
    {
        if (shaders.Length == 0 || !ImUtf8.CollapsingHeader($"{objectName}s"))
            return false;

        var ret = false;
        for (var idx = 0; idx < shaders.Length; ++idx)
        {
            var shader = shaders[idx];
            if (!tab.IsFilterMatch(shader))
                continue;

            using var t = ImUtf8.TreeNode($"{objectName} #{idx}");
            if (!t)
                continue;

            DrawShaderExportButton(tab, objectName, shader, idx);
            if (!disabled && tab.Shpk.Disassembled)
            {
                ImGui.SameLine();
                DrawShaderImportButton(tab, objectName, shaders, idx);
            }

            ret |= DrawShaderPackageResourceArray(Loc.T("Constant Buffers"), Loc.T("slot"), true,  shader.Constants, false, true);
            ret |= DrawShaderPackageResourceArray(Loc.T("Samplers"),         Loc.T("slot"), false, shader.Samplers,  false, true);
            if (!tab.Shpk.IsLegacy)
                ret |= DrawShaderPackageResourceArray(Loc.T("Textures"), Loc.T("slot"), false, shader.Textures, false, true);
            ret |= DrawShaderPackageResourceArray(Loc.T("Unordered Access Views"), Loc.T("slot"), true, shader.Uavs, false, true);

            if (shader.DeclaredInputs != 0)
                ImUtf8.TreeNode(Loc.F("Declared Inputs: {0}", shader.DeclaredInputs), ImGuiTreeNodeFlags.Leaf | ImGuiTreeNodeFlags.Bullet).Dispose();
            if (shader.UsedInputs != 0)
                ImUtf8.TreeNode(Loc.F("Used Inputs: {0}", shader.UsedInputs), ImGuiTreeNodeFlags.Leaf | ImGuiTreeNodeFlags.Bullet).Dispose();

            if (shader.AdditionalHeader.Length > 8)
            {
                using var t2 = ImUtf8.TreeNode(Loc.F("Additional Header (Size: {0})###AdditionalHeader", shader.AdditionalHeader.Length));
                if (t2)
                    Widget.DrawHexViewer(shader.AdditionalHeader);
            }

            if (tab.Shpk.Disassembled)
                DrawRawDisassembly(shader);

            DrawShaderUsage(tab, shader);
        }

        return ret;
    }

    private static bool DrawShaderPackageResource(string slotLabel, bool withSize, ref Resource resource, bool hasFilter, bool disabled)
    {
        var ret = false;
        if (!disabled)
        {
            ImGui.SetNextItemWidth(UiHelpers.Scale * 150.0f);
            if (ImGuiUtil.InputUInt16($"{char.ToUpper(slotLabel[0])}{slotLabel[1..].ToLower()}", ref resource.Slot, ImGuiInputTextFlags.None))
                ret = true;
        }

        if (resource.Used == null)
            return ret;

        var usedString = UsedComponentString(withSize, false, resource);
        if (usedString.Length > 0)
        {
            ImUtf8.TreeNode(hasFilter ? Loc.F("Globally Used: {0}", usedString) : Loc.F("Used: {0}", usedString),
                ImGuiTreeNodeFlags.Leaf | ImGuiTreeNodeFlags.Bullet).Dispose();
            if (hasFilter)
            {
                var filteredUsedString = UsedComponentString(withSize, true, resource);
                if (filteredUsedString.Length > 0)
                    ImUtf8.TreeNode(Loc.F("Used within Filters: {0}", filteredUsedString), ImGuiTreeNodeFlags.Leaf | ImGuiTreeNodeFlags.Bullet)
                        .Dispose();
                else
                    ImUtf8.TreeNode(Loc.T("Unused within Filters"), ImGuiTreeNodeFlags.Leaf | ImGuiTreeNodeFlags.Bullet).Dispose();
            }
        }
        else
        {
            ImUtf8.TreeNode(hasFilter ? Loc.T("Globally Unused") : Loc.T("Unused"), ImGuiTreeNodeFlags.Leaf | ImGuiTreeNodeFlags.Bullet).Dispose();
        }

        return ret;
    }

    private static bool DrawShaderPackageResourceArray(string arrayName, string slotLabel, bool withSize, Resource[] resources, bool hasFilter,
        bool disabled)
    {
        if (resources.Length == 0)
            return false;

        using var t = ImRaii.TreeNode(arrayName);
        if (!t)
            return false;

        var ret = false;
        for (var idx = 0; idx < resources.Length; ++idx)
        {
            ref var buf = ref resources[idx];
            var name = Loc.F("#{0}: {1} (ID: 0x{2:X8}), {3}: {4}", idx, buf.Name, buf.Id, slotLabel, buf.Slot)
              + (withSize ? Loc.F(", size: {0} registers###{1}: {2} (ID: 0x{3:X8})", buf.Size, idx, buf.Name, buf.Id) : string.Empty);
            using var font = ImRaii.PushFont(UiBuilder.MonoFont);
            using var t2   = ImUtf8.TreeNode(name, !disabled || buf.Used != null ? 0 : ImGuiTreeNodeFlags.Leaf | ImGuiTreeNodeFlags.Bullet);
            font.Pop();
            if (t2)
                ret |= DrawShaderPackageResource(slotLabel, withSize, ref buf, hasFilter, disabled);
        }

        return ret;
    }

    private static bool DrawMaterialParamLayoutHeader(string label)
    {
        using var font = ImRaii.PushFont(UiBuilder.MonoFont);
        var pos = ImGui.GetCursorScreenPos()
          + new Vector2(ImGui.CalcTextSize(label).X + 3 * ImGui.GetStyle().ItemInnerSpacing.X + ImGui.GetFrameHeight(),
                ImGui.GetStyle().FramePadding.Y);

        var ret = ImUtf8.CollapsingHeader(label);
        ImGui.GetWindowDrawList()
            .AddText(UiBuilder.DefaultFont, UiBuilder.DefaultFont.FontSize, pos, ImGui.GetColorU32(ImGuiCol.Text), Loc.T("Layout"));
        return ret;
    }

    private static bool DrawMaterialParamLayoutBufferSize(ShpkFile file, Resource? materialParams)
    {
        var isSizeWellDefined = (file.MaterialParamsSize & 0xF) == 0
         && (!materialParams.HasValue || file.MaterialParamsSize == materialParams.Value.Size << 4);
        if (isSizeWellDefined)
            return true;

        ImUtf8.Text(materialParams.HasValue
            ? Loc.F("Buffer size mismatch: {0} bytes ≠ {1} registers ({2} bytes)", file.MaterialParamsSize, materialParams.Value.Size, materialParams.Value.Size << 4)
            : Loc.F("Buffer size mismatch: {0} bytes, not a multiple of 16", file.MaterialParamsSize));
        return false;
    }

    private static bool DrawShaderPackageMaterialMatrix(ShpkTab tab, bool disabled)
    {
        ImUtf8.Text(tab.Shpk.Disassembled
            ? Loc.T("Parameter positions (continuations are grayed out, globally unused values are red, unused values within filters are yellow):")
            : Loc.T("Parameter positions (continuations are grayed out):"));

        using var table = ImRaii.Table("##MaterialParamLayout", 5,
            ImGuiTableFlags.SizingFixedFit | ImGuiTableFlags.RowBg);
        if (!table)
            return false;

        ImGui.TableSetupColumn(string.Empty, ImGuiTableColumnFlags.WidthFixed, 40 * UiHelpers.Scale);
        ImGui.TableSetupColumn("x",          ImGuiTableColumnFlags.WidthFixed, 250 * UiHelpers.Scale);
        ImGui.TableSetupColumn("y",          ImGuiTableColumnFlags.WidthFixed, 250 * UiHelpers.Scale);
        ImGui.TableSetupColumn("z",          ImGuiTableColumnFlags.WidthFixed, 250 * UiHelpers.Scale);
        ImGui.TableSetupColumn("w",          ImGuiTableColumnFlags.WidthFixed, 250 * UiHelpers.Scale);
        ImGui.TableHeadersRow();

        var textColorStart = ImGui.GetColorU32(ImGuiCol.Text);

        var ret = false;
        for (var i = 0; i < tab.Matrix.GetLength(0); ++i)
        {
            ImGui.TableNextColumn();
            ImGui.TableHeader($"  [{i}]");
            for (var j = 0; j < 4; ++j)
            {
                var (name, tooltip, idx, colorType) = tab.Matrix[i, j];
                var color = textColorStart;
                if (!colorType.HasFlag(ShpkTab.ColorType.Used))
                    color = ImGuiUtil.HalfBlend(color, 0x80u); // Half red
                else if (!colorType.HasFlag(ShpkTab.ColorType.FilteredUsed))
                    color = ImGuiUtil.HalfBlend(color, 0x8080u); // Half yellow
                if (colorType.HasFlag(ShpkTab.ColorType.Continuation))
                    color = ImGuiUtil.HalfTransparent(color); // Half opacity
                using var _         = ImRaii.PushId(i * 4 + j);
                var       deletable = !disabled && idx >= 0;
                using (ImRaii.PushFont(UiBuilder.MonoFont, tooltip.Length > 0))
                {
                    using (ImRaii.PushColor(ImGuiCol.Text, color))
                    {
                        ImGui.TableNextColumn();
                        ImUtf8.Selectable(name);
                        if (deletable && ImGui.IsItemClicked(ImGuiMouseButton.Right) && ImGui.GetIO().KeyCtrl)
                        {
                            tab.Shpk.MaterialParams = tab.Shpk.MaterialParams.RemoveItems(idx);
                            ret                     = true;
                            tab.Update();
                        }
                    }

                    ImUtf8.HoverTooltip(tooltip);
                }

                if (deletable)
                    ImUtf8.HoverTooltip(Loc.T("\nControl + Right-Click to remove."));
            }
        }

        return ret;
    }

    private static void DrawShaderPackageMaterialDevkitExport(ShpkTab tab)
    {
        if (!ImUtf8.Button("Export globally unused parameters as material dev-kit file"u8))
            return;

        tab.FileDialog.OpenSavePicker("Export material dev-kit file", ".json", $"{Path.GetFileNameWithoutExtension(tab.FilePath)}.json",
            ".json", DoSave, null, false);
        return;

        void DoSave(bool success, string path)
        {
            if (!success)
                return;

            try
            {
                File.WriteAllText(path, tab.ExportDevkit().ToString());
            }
            catch (Exception e)
            {
                Penumbra.Messager.NotificationMessage(e, Loc.F("Could not export dev-kit for {0} to {1}.", Path.GetFileName(tab.FilePath), path),
                    NotificationType.Error, false);
                return;
            }

            Penumbra.Messager.NotificationMessage(
                Loc.F("Material dev-kit file for {0} exported successfully to {1}.", Path.GetFileName(tab.FilePath), Path.GetFileName(path)),
                NotificationType.Success, false);
        }
    }

    private static void DrawShaderPackageMisalignedParameters(ShpkTab tab)
    {
        using var t = ImUtf8.TreeNode(Loc.T("Misaligned / Overflowing Parameters"));
        if (!t)
            return;

        using var _ = ImRaii.PushFont(UiBuilder.MonoFont);
        foreach (var name in tab.MalformedParameters)
            ImUtf8.TreeNode(name, ImGuiTreeNodeFlags.Leaf | ImGuiTreeNodeFlags.Bullet).Dispose();
    }

    private static void DrawShaderPackageStartCombo(ShpkTab tab)
    {
        using var s = ImRaii.PushStyle(ImGuiStyleVar.ItemSpacing, ImGui.GetStyle().ItemInnerSpacing);
        using (ImRaii.PushFont(UiBuilder.MonoFont))
        {
            ImGui.SetNextItemWidth(UiHelpers.Scale * 400);
            using var c = ImUtf8.Combo("##Start", tab.Orphans[tab.NewMaterialParamStart].Name);
            if (c)
                foreach (var (start, idx) in tab.Orphans.WithIndex())
                {
                    if (ImGui.Selectable(start.Name, idx == tab.NewMaterialParamStart))
                        tab.UpdateOrphanStart(idx);
                }
        }

        ImGui.SameLine();
        ImUtf8.Text(Loc.T("Start"));
    }

    private static void DrawShaderPackageEndCombo(ShpkTab tab)
    {
        using var s = ImRaii.PushStyle(ImGuiStyleVar.ItemSpacing, ImGui.GetStyle().ItemInnerSpacing);
        using (var _ = ImRaii.PushFont(UiBuilder.MonoFont))
        {
            ImGui.SetNextItemWidth(UiHelpers.Scale * 400);
            using var c = ImUtf8.Combo("##End", tab.Orphans[tab.NewMaterialParamEnd].Name);
            if (c)
            {
                var current = tab.Orphans[tab.NewMaterialParamStart].Index;
                for (var i = tab.NewMaterialParamStart; i < tab.Orphans.Count; ++i)
                {
                    var next = tab.Orphans[i];
                    if (current++ != next.Index)
                        break;

                    if (ImGui.Selectable(next.Name, i == tab.NewMaterialParamEnd))
                        tab.NewMaterialParamEnd = i;
                }
            }
        }

        ImGui.SameLine();
        ImUtf8.Text(Loc.T("End"));
    }

    private static bool DrawShaderPackageNewParameter(ShpkTab tab)
    {
        if (tab.Orphans.Count == 0)
            return false;

        DrawShaderPackageStartCombo(tab);
        DrawShaderPackageEndCombo(tab);

        ImGui.SetNextItemWidth(UiHelpers.Scale * 400);
        var newName = tab.NewMaterialParamName.Value!;
        if (ImUtf8.InputText(Loc.T("Name"), ref newName))
            tab.NewMaterialParamName = newName;

        var tooltip = tab.UsedIds.Contains(tab.NewMaterialParamName.Crc32)
            ? Loc.T("The ID is already in use. Please choose a different name.")
            : string.Empty;
        if (!ImUtf8.ButtonEx(Loc.F("Add {0} (0x{1:X8})", tab.NewMaterialParamName, tab.NewMaterialParamName.Crc32), tooltip,
                new Vector2(400 * UiHelpers.Scale, ImGui.GetFrameHeight()), tooltip.Length > 0))
            return false;

        tab.Shpk.MaterialParams = tab.Shpk.MaterialParams.AddItem(new MaterialParam
        {
            Id         = tab.NewMaterialParamName.Crc32,
            ByteOffset = (ushort)(tab.Orphans[tab.NewMaterialParamStart].Index << 2),
            ByteSize   = (ushort)((tab.NewMaterialParamEnd - tab.NewMaterialParamStart + 1) << 2),
        });
        tab.AddNameToCache(tab.NewMaterialParamName);
        tab.Update();
        return true;
    }

    private static bool DrawShaderPackageMaterialParamLayout(ShpkTab tab, bool disabled)
    {
        var ret = false;

        var materialParams = tab.Shpk.GetConstantById(MaterialParamsConstantId);
        if (!DrawMaterialParamLayoutHeader(materialParams?.Name ?? Loc.T("Material Parameter")))
            return false;

        var sizeWellDefined = DrawMaterialParamLayoutBufferSize(tab.Shpk, materialParams);

        ret |= DrawShaderPackageMaterialMatrix(tab, disabled);

        if (tab.MalformedParameters.Count > 0)
            DrawShaderPackageMisalignedParameters(tab);
        else if (!disabled && sizeWellDefined)
            ret |= DrawShaderPackageNewParameter(tab);

        if (tab.Shpk.Disassembled)
            DrawShaderPackageMaterialDevkitExport(tab);

        return ret;
    }

    private static bool DrawShaderPackageResources(ShpkTab tab, bool disabled)
    {
        var ret = false;

        if (!ImUtf8.CollapsingHeader(Loc.T("Shader Resources")))
            return false;

        var hasFilters = tab.FilterPopCount != tab.FilterMaximumPopCount;
        ret |= DrawShaderPackageResourceArray(Loc.T("Constant Buffers"), Loc.T("type"), true,  tab.Shpk.Constants, hasFilters, disabled);
        ret |= DrawShaderPackageResourceArray(Loc.T("Samplers"),         Loc.T("type"), false, tab.Shpk.Samplers,  hasFilters, disabled);
        if (!tab.Shpk.IsLegacy)
            ret |= DrawShaderPackageResourceArray(Loc.T("Textures"), Loc.T("type"), false, tab.Shpk.Textures, hasFilters, disabled);
        ret |= DrawShaderPackageResourceArray(Loc.T("Unordered Access Views"), Loc.T("type"), false, tab.Shpk.Uavs, hasFilters, disabled);

        return ret;
    }

    private static void DrawKeyArray(ShpkTab tab, string arrayName, bool withId, IReadOnlyCollection<Key> keys)
    {
        if (keys.Count == 0)
            return;

        using var t = ImUtf8.TreeNode(arrayName);
        if (!t)
            return;

        using var font = ImRaii.PushFont(UiBuilder.MonoFont);
        foreach (var (key, idx) in keys.WithIndex())
        {
            using var t2 = ImUtf8.TreeNode(withId ? $"#{idx}: {tab.TryResolveName(key.Id)} (0x{key.Id:X8})" : $"#{idx}");
            if (t2)
            {
                ImUtf8.TreeNode(Loc.F("Default Value: {0} (0x{1:X8})", tab.TryResolveName(key.DefaultValue), key.DefaultValue),
                    ImGuiTreeNodeFlags.Leaf | ImGuiTreeNodeFlags.Bullet).Dispose();
                ImUtf8.TreeNode(Loc.F("Known Values: {0}", tab.NameSetToString(key.Values, true)), ImGuiTreeNodeFlags.Leaf | ImGuiTreeNodeFlags.Bullet)
                    .Dispose();
            }
        }
    }

    private static void DrawShaderPackageNodes(ShpkTab tab)
    {
        if (tab.Shpk.Nodes.Length <= 0)
            return;

        using var t = ImUtf8.TreeNode(Loc.F("Nodes ({0})###Nodes", tab.Shpk.Nodes.Length));
        if (!t)
            return;

        using var font = ImRaii.PushFont(UiBuilder.MonoFont);

        foreach (var (node, idx) in tab.Shpk.Nodes.WithIndex())
        {
            if (!tab.IsFilterMatch(node))
                continue;

            using var t2 = ImUtf8.TreeNode(Loc.F("#{0:D4}: Selector: 0x{1:X8}", idx, node.Selector));
            if (!t2)
                continue;

            foreach (var (key, keyIdx) in node.SystemKeys.WithIndex())
            {
                ImUtf8.TreeNode(
                    Loc.F("System Key {0} = {1} / \u2208 {{ {2} }}", tab.TryResolveName(tab.Shpk.SystemKeys[keyIdx].Id), tab.TryResolveName(key), tab.NameSetToString(node.SystemValues![keyIdx])),
                    ImGuiTreeNodeFlags.Leaf | ImGuiTreeNodeFlags.Bullet).Dispose();
            }

            foreach (var (key, keyIdx) in node.SceneKeys.WithIndex())
            {
                ImUtf8.TreeNode(
                    Loc.F("Scene Key {0} = {1} / \u2208 {{ {2} }}", tab.TryResolveName(tab.Shpk.SceneKeys[keyIdx].Id), tab.TryResolveName(key), tab.NameSetToString(node.SceneValues![keyIdx])),
                    ImGuiTreeNodeFlags.Leaf | ImGuiTreeNodeFlags.Bullet).Dispose();
            }

            foreach (var (key, keyIdx) in node.MaterialKeys.WithIndex())
            {
                ImUtf8.TreeNode(
                    Loc.F("Material Key {0} = {1} / \u2208 {{ {2} }}", tab.TryResolveName(tab.Shpk.MaterialKeys[keyIdx].Id), tab.TryResolveName(key), tab.NameSetToString(node.MaterialValues![keyIdx])),
                    ImGuiTreeNodeFlags.Leaf | ImGuiTreeNodeFlags.Bullet).Dispose();
            }

            foreach (var (key, keyIdx) in node.SubViewKeys.WithIndex())
            {
                ImUtf8.TreeNode(
                    Loc.F("Sub-View Key #{0} = {1} / \u2208 {{ {2} }}", keyIdx, tab.TryResolveName(key), tab.NameSetToString(node.SubViewValues![keyIdx])),
                    ImGuiTreeNodeFlags.Leaf | ImGuiTreeNodeFlags.Bullet).Dispose();
            }

            ImUtf8.TreeNode(Loc.F("Pass Indices: {0}", string.Join(' ', node.PassIndices.Select(c => $"{c:X2}"))),
                ImGuiTreeNodeFlags.Leaf | ImGuiTreeNodeFlags.Bullet).Dispose();
            foreach (var (pass, passIdx) in node.Passes.WithIndex())
            {
                ImUtf8.TreeNode(
                        Loc.F("Pass #{0}: ID: {1}, Vertex Shader #{2}, Pixel Shader #{3}", passIdx, tab.TryResolveName(pass.Id), pass.VertexShader, pass.PixelShader),
                        ImGuiTreeNodeFlags.Leaf | ImGuiTreeNodeFlags.Bullet)
                    .Dispose();
            }
        }
    }

    private static void DrawShaderPackageSelection(ShpkTab tab)
    {
        if (!ImUtf8.CollapsingHeader(Loc.T("Shader Selection")))
            return;

        DrawKeyArray(tab, Loc.T("System Keys"),   true,  tab.Shpk.SystemKeys);
        DrawKeyArray(tab, Loc.T("Scene Keys"),    true,  tab.Shpk.SceneKeys);
        DrawKeyArray(tab, Loc.T("Material Keys"), true,  tab.Shpk.MaterialKeys);
        DrawKeyArray(tab, Loc.T("Sub-View Keys"), false, tab.Shpk.SubViewKeys);

        DrawShaderPackageNodes(tab);
        using var t = ImUtf8.TreeNode(Loc.F("Node Selectors ({0})###NodeSelectors", tab.Shpk.NodeSelectors.Count));
        if (t)
        {
            using var font = ImRaii.PushFont(UiBuilder.MonoFont);
            foreach (var selector in tab.Shpk.NodeSelectors)
            {
                ImUtf8.TreeNode(Loc.F("#{0:D4}: Selector: 0x{1:X8}", selector.Value, selector.Key), ImGuiTreeNodeFlags.Leaf | ImGuiTreeNodeFlags.Bullet)
                    .Dispose();
            }
        }
    }

    private static void DrawOtherShaderPackageDetails(ShpkTab tab)
    {
        if (!ImUtf8.CollapsingHeader(Loc.T("Further Content")))
            return;

        ImUtf8.TreeNode(Loc.F("Version: 0x{0:X8}", tab.Shpk.Version), ImGuiTreeNodeFlags.Leaf | ImGuiTreeNodeFlags.Bullet).Dispose();

        if (tab.Shpk.AdditionalData.Length > 0)
        {
            using var t = ImUtf8.TreeNode(Loc.F("Additional Data (Size: {0})###AdditionalData", tab.Shpk.AdditionalData.Length));
            if (t)
                Widget.DrawHexViewer(tab.Shpk.AdditionalData);
        }
    }

    private static string UsedComponentString(bool withSize, bool filtered, in Resource resource)
    {
        var used            = filtered ? resource.FilteredUsed : resource.Used;
        var usedDynamically = filtered ? resource.FilteredUsedDynamically : resource.UsedDynamically;
        var sb              = new StringBuilder(256);
        if (withSize)
        {
            foreach (var (components, i) in (used ?? Array.Empty<DisassembledShader.VectorComponents>()).WithIndex())
            {
                switch (components)
                {
                    case 0: break;
                    case DisassembledShader.VectorComponents.All:
                        sb.Append($"[{i}], ");
                        break;
                    default:
                        sb.Append($"[{i}].");
                        foreach (var c in components.ToString().Where(char.IsUpper))
                            sb.Append(char.ToLower(c));

                        sb.Append(", ");
                        break;
                }
            }

            switch (usedDynamically ?? 0)
            {
                case 0: break;
                case DisassembledShader.VectorComponents.All:
                    sb.Append("[*], ");
                    break;
                default:
                    sb.Append("[*].");
                    foreach (var c in usedDynamically!.Value.ToString().Where(char.IsUpper))
                        sb.Append(char.ToLower(c));

                    sb.Append(", ");
                    break;
            }
        }
        else
        {
            var components = (used is { Length: > 0 } ? used[0] : 0) | (usedDynamically ?? 0);
            if ((components & DisassembledShader.VectorComponents.X) != 0)
                sb.Append(Loc.T("Red, "));

            if ((components & DisassembledShader.VectorComponents.Y) != 0)
                sb.Append(Loc.T("Green, "));

            if ((components & DisassembledShader.VectorComponents.Z) != 0)
                sb.Append(Loc.T("Blue, "));

            if ((components & DisassembledShader.VectorComponents.W) != 0)
                sb.Append(Loc.T("Alpha, "));
        }

        return sb.Length == 0 ? string.Empty : sb.ToString(0, sb.Length - 2);
    }
}
