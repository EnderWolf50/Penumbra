using Dalamud.Bindings.ImGui;
using OtterGui;
using OtterGui.Raii;
using Penumbra.Import.Structs;
using Penumbra.UI.Classes;

namespace Penumbra.Import;

public partial class TexToolsImporter
{
    // Progress Data
    private int _currentModPackIdx;
    private int _currentOptionIdx;
    private int _currentFileIdx;

    private int    _currentNumOptions;
    private int    _currentNumFiles;
    private string _currentModName    = string.Empty;
    private string _currentGroupName  = string.Empty;
    private string _currentOptionName = string.Empty;
    private string _currentFileName   = string.Empty;

    public bool DrawProgressInfo(Vector2 size)
    {
        if (_modPackCount == 0)
        {
            ImGuiUtil.Center(Loc.T("Nothing to extract."));
            return true;
        }

        if (_modPackCount == _currentModPackIdx)
        {
            DrawEndState();
            return true;
        }

        ImGui.NewLine();
        var percentage = (float)_currentModPackIdx / _modPackCount;
        ImGui.ProgressBar(percentage, size, Loc.F("Mod {0} / {1}", _currentModPackIdx + 1, _modPackCount));
        ImGui.NewLine();
        ImGui.TextUnformatted(State == ImporterState.DeduplicatingFiles
            ? Loc.F("Deduplicating {0}...", _currentModName)
            : Loc.F("Extracting {0}...", _currentModName));

        if (_currentNumOptions > 1)
        {
            ImGui.NewLine();
            ImGui.NewLine();
            if (_currentOptionIdx >= _currentNumOptions)
                ImGui.ProgressBar(1f, size, Loc.F("Extracted {0} Options", _currentNumOptions));
            else
                ImGui.ProgressBar(_currentOptionIdx / (float)_currentNumOptions, size,
                    Loc.F("Extracting Option {0} / {1}...", _currentOptionIdx + 1, _currentNumOptions));

            ImGui.NewLine();
            if (State != ImporterState.DeduplicatingFiles)
                ImGui.TextUnformatted(
                    Loc.F("Extracting Option {0}{1}...", (_currentGroupName.Length == 0 ? string.Empty : $"{_currentGroupName} - "), _currentOptionName));
        }

        ImGui.NewLine();
        ImGui.NewLine();
        if (_currentFileIdx >= _currentNumFiles)
            ImGui.ProgressBar(1f, size, Loc.F("Extracted {0} Files", _currentNumFiles));
        else
            ImGui.ProgressBar(_currentFileIdx / (float)_currentNumFiles, size, Loc.F("Extracting File {0} / {1}...", _currentFileIdx + 1, _currentNumFiles));

        ImGui.NewLine();
        if (State != ImporterState.DeduplicatingFiles)
            ImGui.TextUnformatted(Loc.F("Extracting File {0}...", _currentFileName));
        return false;
    }


    private void DrawEndState()
    {
        var success = ExtractedMods.Count(t => t.Error == null);

        ImGui.TextUnformatted(Loc.F("Successfully extracted {0} / {1} files.", success, ExtractedMods.Count));
        ImGui.NewLine();
        using var table = ImRaii.Table("##files", 2);
        if (!table)
            return;

        foreach (var (file, dir, ex) in ExtractedMods)
        {
            ImGui.TableNextColumn();
            ImGui.TextUnformatted(file.Name);
            ImGui.TableNextColumn();
            if (ex == null)
            {
                using var color = ImRaii.PushColor(ImGuiCol.Text, ColorId.FolderExpanded.Value());
                ImGui.TextUnformatted(dir?.FullName[(_baseDirectory.FullName.Length + 1)..] ?? Loc.T("Unknown Directory"));
            }
            else
            {
                using var color = ImRaii.PushColor(ImGuiCol.Text, ColorId.ConflictingMod.Value());
                ImGui.TextUnformatted(ex.Message);
                ImGuiUtil.HoverTooltip(ex.ToString());
            }
        }
    }

    public bool DrawCancelButton(Vector2 size)
        => ImGuiUtil.DrawDisabledButton(Loc.T("Cancel"), size, string.Empty, _token.IsCancellationRequested);
}
