using Dalamud.Interface;
using Dalamud.Interface.Components;
using Dalamud.Interface.ImGuiNotification;
using Dalamud.Bindings.ImGui;
using OtterGui;
using OtterGui.Raii;
using OtterGui.Widgets;
using OtterGui.Classes;
using OtterGui.Services;
using OtterGui.Text;
using Penumbra.Mods;
using Penumbra.Mods.Editor;
using Penumbra.Mods.Manager;
using Penumbra.Services;
using Penumbra.Mods.Settings;
using Penumbra.UI.ModsTab.Groups;

namespace Penumbra.UI.ModsTab;

public class ModPanelEditTab(
    ModManager modManager,
    ModFileSystemSelector selector,
    ModFileSystem fileSystem,
    Services.MessageService messager,
    FilenameService filenames,
    ModExportManager modExportManager,
    Configuration config,
    PredefinedTagManager predefinedTagManager,
    ModGroupEditDrawer groupEditDrawer,
    DescriptionEditPopup descriptionPopup,
    AddGroupDrawer addGroupDrawer)
    : ITab, IUiService
{
    private readonly TagButtons _modTags = new();

    private ModFileSystem.Leaf _leaf = null!;
    private Mod                _mod  = null!;

    public ReadOnlySpan<byte> Label
        => Loc.U8Label("Edit Mod");

    public void DrawContent()
    {
        using var child = ImRaii.Child("##editChild", -Vector2.One);
        if (!child)
            return;

        _leaf = selector.SelectedLeaf!;
        _mod  = selector.Selected!;

        EditButtons();
        EditRegularMeta();
        UiHelpers.DefaultLineSpace();
        EditLocalData();
        UiHelpers.DefaultLineSpace();

        if (Input.Text(Loc.T("Mod Path"), Input.Path, Input.None, _leaf.FullName(), out var newPath, 256, UiHelpers.InputTextWidth.X))
            try
            {
                fileSystem.RenameAndMove(_leaf, newPath);
            }
            catch (Exception e)
            {
                messager.NotificationMessage(e.Message, NotificationType.Warning, false);
            }

        UiHelpers.DefaultLineSpace();

        FeatureChecker.DrawFeatureFlagInput(modManager.DataEditor, _mod, UiHelpers.InputTextWidth.X);

        UiHelpers.DefaultLineSpace();
        var sharedTagsEnabled     = predefinedTagManager.Enabled;
        var sharedTagButtonOffset = sharedTagsEnabled ? ImGui.GetFrameHeight() + ImGui.GetStyle().FramePadding.X : 0;
        var tagIdx = _modTags.Draw(Loc.T("Mod Tags: "), Loc.T("Edit tags by clicking them, or add new tags. Empty tags are removed."), _mod.ModTags,
            out var editedTag, rightEndOffset: sharedTagButtonOffset);
        if (tagIdx >= 0)
            modManager.DataEditor.ChangeModTag(_mod, tagIdx, editedTag);

        if (sharedTagsEnabled)
            predefinedTagManager.DrawAddFromSharedTagsAndUpdateTags(selector.Selected!.LocalTags, selector.Selected!.ModTags, false,
                selector.Selected!);


        UiHelpers.DefaultLineSpace();
        addGroupDrawer.Draw(_mod, UiHelpers.InputTextWidth.X);
        UiHelpers.DefaultLineSpace();

        groupEditDrawer.Draw(_mod);
        descriptionPopup.Draw();
    }

    public void Reset()
    {
        MoveDirectory.Reset();
        Input.Reset();
    }

    /// <summary> The general edit row for non-detailed mod edits. </summary>
    private void EditButtons()
    {
        var buttonSize   = new Vector2(150 * UiHelpers.Scale, 0);
        var folderExists = Directory.Exists(_mod.ModPath.FullName);
        var tt = folderExists
            ? Loc.F("Open \"{0}\" in the file explorer of your choice.", _mod.ModPath.FullName)
            : Loc.F("Mod directory \"{0}\" does not exist.", _mod.ModPath.FullName);
        if (ImGuiUtil.DrawDisabledButton(Loc.T("Open Mod Directory"), buttonSize, tt, !folderExists))
            Process.Start(new ProcessStartInfo(_mod.ModPath.FullName) { UseShellExecute = true });

        ImGui.SameLine();
        if (ImGuiUtil.DrawDisabledButton(Loc.T("Reload Mod"), buttonSize, Loc.T("Reload the current mod from its files.\n")
              + Loc.T("If the mod directory or meta file do not exist anymore or if the new mod name is empty, the mod is deleted instead."),
                false))
            modManager.ReloadMod(_mod);

        BackupButtons(buttonSize);
        MoveDirectory.Draw(modManager, _mod, buttonSize);

        UiHelpers.DefaultLineSpace();
    }

    private void BackupButtons(Vector2 buttonSize)
    {
        var backup = new ModBackup(modExportManager, _mod);
        var tt = ModBackup.CreatingBackup
            ? Loc.T("Already exporting a mod.")
            : backup.Exists
                ? Loc.F("Overwrite current exported mod \"{0}\" with current mod.", backup.Name)
                : Loc.F("Create exported archive of current mod at \"{0}\".", backup.Name);
        if (ImUtf8.ButtonEx(Loc.T("Export Mod"), tt, buttonSize, ModBackup.CreatingBackup))
            backup.CreateAsync();

        if (ImGui.IsItemClicked(ImGuiMouseButton.Right))
            ImUtf8.OpenPopup("context"u8);

        ImGui.SameLine();
        tt = backup.Exists
            ? Loc.F("Delete existing mod export \"{0}\" (hold {1} while clicking).", backup.Name, config.DeleteModModifier)
            : Loc.F("Exported mod \"{0}\" does not exist.", backup.Name);
        if (ImUtf8.ButtonEx(Loc.T("Delete Export"), tt, buttonSize, !backup.Exists || !config.DeleteModModifier.IsActive()))
            backup.Delete();

        tt = backup.Exists
            ? Loc.F("Restore mod from exported file \"{0}\" (hold {1} while clicking).", backup.Name, config.DeleteModModifier)
            : Loc.F("Exported mod \"{0}\" does not exist.", backup.Name);
        ImGui.SameLine();
        if (ImUtf8.ButtonEx(Loc.T("Restore From Export"), tt, buttonSize, !backup.Exists || !config.DeleteModModifier.IsActive()))
            backup.Restore(modManager);
        if (backup.Exists)
        {
            ImGui.SameLine();
            using (ImRaii.PushFont(UiBuilder.IconFont))
            {
                ImUtf8.Text(FontAwesomeIcon.CheckCircle.ToIconString());
            }

            ImUtf8.HoverTooltip(Loc.F("Export exists in \"{0}\".", backup.Name));
        }

        using var context = ImUtf8.Popup("context"u8);
        if (!context)
            return;

        if (ImUtf8.Selectable(Loc.T("Open Backup Directory")))
            Process.Start(new ProcessStartInfo(modExportManager.ExportDirectory.FullName) { UseShellExecute = true });
    }

    /// <summary> Anything about editing the regular meta information about the mod. </summary>
    private void EditRegularMeta()
    {
        if (Input.Text(Loc.T("Name"), Input.Name, Input.None, _mod.Name, out var newName, 256, UiHelpers.InputTextWidth.X))
            modManager.DataEditor.ChangeModName(_mod, newName);

        if (Input.Text(Loc.T("Author"), Input.Author, Input.None, _mod.Author, out var newAuthor, 256, UiHelpers.InputTextWidth.X))
            modManager.DataEditor.ChangeModAuthor(_mod, newAuthor);

        if (Input.Text(Loc.T("Version"), Input.Version, Input.None, _mod.Version, out var newVersion, 32,
                UiHelpers.InputTextWidth.X))
            modManager.DataEditor.ChangeModVersion(_mod, newVersion);

        if (Input.Text(Loc.T("Website"), Input.Website, Input.None, _mod.Website, out var newWebsite, 256,
                UiHelpers.InputTextWidth.X))
            modManager.DataEditor.ChangeModWebsite(_mod, newWebsite);

        using var style = ImRaii.PushStyle(ImGuiStyleVar.ItemSpacing, new Vector2(UiHelpers.ScaleX3));

        var reducedSize = new Vector2(UiHelpers.InputTextMinusButton3, 0);
        if (ImGui.Button(Loc.T("Edit Description"), reducedSize))
            descriptionPopup.Open(_mod);


        ImGui.SameLine();
        var fileExists = File.Exists(filenames.ModMetaPath(_mod));
        var tt = fileExists
            ? Loc.T("Open the metadata json file in the text editor of your choice.")
            : Loc.T("The metadata json file does not exist.");
        if (ImGuiUtil.DrawDisabledButton($"{FontAwesomeIcon.FileExport.ToIconString()}##metaFile", UiHelpers.IconButtonSize, tt,
                !fileExists, true))
            Process.Start(new ProcessStartInfo(filenames.ModMetaPath(_mod)) { UseShellExecute = true });

        DrawOpenDefaultMod();
    }

    private void EditLocalData()
    {
        DrawImportDate();
        DrawOpenLocalData();
    }

    private void DrawImportDate()
    {
        ImUtf8.TextFramed($"{DateTimeOffset.FromUnixTimeMilliseconds(_mod.ImportDate).ToLocalTime():yyyy/MM/dd HH:mm}",
            ImGui.GetColorU32(ImGuiCol.FrameBg, 0.5f), new Vector2(UiHelpers.InputTextMinusButton3, 0));
        ImGui.SameLine(0, 3 * ImUtf8.GlobalScale);

        var canRefresh = config.DeleteModModifier.IsActive();
        var tt = canRefresh
            ? Loc.T("Reset the import date to the current date and time.")
            : Loc.F("Reset the import date to the current date and time.\nHold {0} while clicking to refresh.", config.DeleteModModifier);

        if (ImUtf8.IconButton(FontAwesomeIcon.Sync, tt, disabled: !canRefresh))
            modManager.DataEditor.ResetModImportDate(_mod);
        ImUtf8.SameLineInner();
        ImUtf8.Text(Loc.T("Import Date"));
    }

    private void DrawOpenLocalData()
    {
        var file       = filenames.LocalDataFile(_mod);
        var fileExists = File.Exists(file);
        var tt = fileExists
            ? Loc.T("Open the local mod data file in the text editor of your choice.")
            : Loc.T("The local mod data file does not exist.");
        if (ImUtf8.ButtonEx(Loc.T("Open Local Data"), tt, UiHelpers.InputTextWidth, !fileExists))
            Process.Start(new ProcessStartInfo(file) { UseShellExecute = true });
    }

    private void DrawOpenDefaultMod()
    {
        var file       = filenames.OptionGroupFile(_mod, -1, false);
        var fileExists = File.Exists(file);
        var tt = fileExists
            ? Loc.T("Open the default mod data file in the text editor of your choice.")
            : Loc.T("The default mod data file does not exist.");
        if (ImGuiUtil.DrawDisabledButton(Loc.T("Open Default Data"), UiHelpers.InputTextWidth, tt, !fileExists))
            Process.Start(new ProcessStartInfo(file) { UseShellExecute = true });
    }


    /// <summary> A text input for the new directory name and a button to apply the move. </summary>
    private static class MoveDirectory
    {
        private static string?           _currentModDirectory;
        private static NewDirectoryState _state = NewDirectoryState.Identical;

        public static void Reset()
        {
            _currentModDirectory = null;
            _state               = NewDirectoryState.Identical;
        }

        public static void Draw(ModManager modManager, Mod mod, Vector2 buttonSize)
        {
            ImGui.SetNextItemWidth(buttonSize.X * 2 + ImGui.GetStyle().ItemSpacing.X);
            var tmp = _currentModDirectory ?? mod.ModPath.Name;
            if (ImGui.InputText("##newModMove", ref tmp, 64))
            {
                _currentModDirectory = tmp;
                _state               = modManager.NewDirectoryValid(mod.ModPath.Name, _currentModDirectory, out _);
            }

            var (disabled, tt) = _state switch
            {
                NewDirectoryState.Identical      => (true, Loc.T("Current directory name is identical to new one.")),
                NewDirectoryState.Empty          => (true, Loc.T("Please enter a new directory name first.")),
                NewDirectoryState.NonExisting    => (false, Loc.F("Move mod from {0} to {1}.", mod.ModPath.Name, _currentModDirectory)),
                NewDirectoryState.ExistsEmpty    => (false, Loc.F("Move mod from {0} to {1}.", mod.ModPath.Name, _currentModDirectory)),
                NewDirectoryState.ExistsNonEmpty => (true, Loc.F("{0} already exists and is not empty.", _currentModDirectory)),
                NewDirectoryState.ExistsAsFile   => (true, Loc.F("{0} exists as a file.", _currentModDirectory)),
                NewDirectoryState.ContainsInvalidSymbols => (true,
                    Loc.F("{0} contains invalid symbols for FFXIV.", _currentModDirectory)),
                _ => (true, Loc.T("Unknown error.")),
            };
            ImGui.SameLine();
            if (ImGuiUtil.DrawDisabledButton(Loc.T("Rename Mod Directory"), buttonSize, tt, disabled) && _currentModDirectory != null)
            {
                modManager.MoveModDirectory(mod, _currentModDirectory);
                Reset();
            }

            ImGui.SameLine();
            ImGuiComponents.HelpMarker(
                Loc.T("The mod directory name is used to correspond stored settings and sort orders, otherwise it has no influence on anything that is displayed.\n")
              + Loc.T("This can currently not be used on pre-existing folders and does not support merges or overwriting."));
        }
    }

    /// <summary> Handles input text and integers in separate fields without buffers for every single one. </summary>
    private static class Input
    {
        // Special field indices to reuse the same string buffer.
        public const int None        = -1;
        public const int Name        = -2;
        public const int Author      = -3;
        public const int Version     = -4;
        public const int Website     = -5;
        public const int Path        = -6;
        public const int Description = -7;

        // Temporary strings
        private static string?      _currentEdit;
        private static ModPriority? _currentGroupPriority;
        private static int          _currentField = None;
        private static int          _optionIndex  = None;

        public static void Reset()
        {
            _currentEdit          = null;
            _currentGroupPriority = null;
            _currentField         = None;
            _optionIndex          = None;
        }

        public static bool Text(string label, int field, int option, string oldValue, out string value, uint maxLength, float width)
        {
            var tmp = field == _currentField && option == _optionIndex ? _currentEdit ?? oldValue : oldValue;
            ImGui.SetNextItemWidth(width);

            if (ImGui.InputText(label, ref tmp))
            {
                _currentEdit  = tmp;
                _optionIndex  = option;
                _currentField = field;
            }

            if (ImGui.IsItemDeactivatedAfterEdit() && _currentEdit != null)
            {
                var ret = _currentEdit != oldValue;
                value = _currentEdit;
                Reset();
                return ret;
            }

            value = string.Empty;
            return false;
        }

        public static bool Priority(string label, int field, int option, ModPriority oldValue, out ModPriority value, float width)
        {
            var tmp = (field == _currentField && option == _optionIndex ? _currentGroupPriority ?? oldValue : oldValue).Value;
            ImGui.SetNextItemWidth(width);
            if (ImGui.InputInt(label, ref tmp, 0, 0))
            {
                _currentGroupPriority = new ModPriority(tmp);
                _optionIndex          = option;
                _currentField         = field;
            }

            if (ImGui.IsItemDeactivatedAfterEdit() && _currentGroupPriority != null)
            {
                var ret = _currentGroupPriority != oldValue;
                value = _currentGroupPriority.Value;
                Reset();
                return ret;
            }

            value = ModPriority.Default;
            return false;
        }
    }
}
