using Dalamud.Bindings.ImGui;
using OtterGui.Services;
using OtterGui.Text;
using Penumbra.Services;

namespace Penumbra.UI.Classes;

public class MigrationSectionDrawer(MigrationManager migrationManager, Configuration config) : IUiService
{
    private bool    _createBackups = true;
    private Vector2 _buttonSize;

    public void Draw()
    {
        using var header = ImUtf8.CollapsingHeaderId(Loc.T("Migration"));
        if (!header)
            return;

        _buttonSize = UiHelpers.InputTextWidth;
        DrawSettings();
        ImGui.Separator();
        DrawMdlMigration();
        DrawMdlRestore();
        DrawMdlCleanup();
        // TODO enable when this works
        ImGui.Separator();
        //DrawMtrlMigration();
        DrawMtrlRestore();
        DrawMtrlCleanup();
    }

    private void DrawSettings()
    {
        var value = config.MigrateImportedModelsToV6;
        if (ImUtf8.Checkbox(Loc.T("Automatically Migrate V5 Models to V6 on Import"), ref value))
        {
            config.MigrateImportedModelsToV6 = value;
            config.Save();
        }

        ImUtf8.HoverTooltip(Loc.T("This increments the version marker and restructures the bone table to the new version."));

        // TODO enable when this works
        //value = config.MigrateImportedMaterialsToLegacy;
        //if (ImUtf8.Checkbox("Automatically Migrate Materials to Dawntrail on Import"u8, ref value))
        //{
        //    config.MigrateImportedMaterialsToLegacy = value;
        //    config.Save();
        //}
        //
        //ImUtf8.HoverTooltip(
        //    "This currently only increases the color-table size and switches the shader from 'character.shpk' to 'characterlegacy.shpk', if the former is used."u8);

        ImUtf8.Checkbox(Loc.T("Create Backups During Manual Migration"), ref _createBackups);
    }

    private static string MigrationTooltip
        => Loc.T("Cancel the migration. This does not revert already finished migrations.");

    private void DrawMdlMigration()
    {
        if (ImUtf8.ButtonEx(Loc.T("Migrate Model Files From V5 to V6"), "\0"u8, _buttonSize, migrationManager.IsRunning))
            migrationManager.MigrateMdlDirectory(config.ModDirectory, _createBackups);

        ImUtf8.SameLineInner();
        DrawCancelButton(MigrationManager.TaskType.MdlMigration, MigrationTooltip);
        DrawSpinner(migrationManager is { CurrentTask: MigrationManager.TaskType.MdlMigration, IsRunning: true });
        DrawData(migrationManager.MdlMigration, Loc.T("No model files found."), Loc.T("migrated"));
    }

    private void DrawMtrlMigration()
    {
        if (ImUtf8.ButtonEx(Loc.T("Migrate Material Files to Dawntrail"), "\0"u8, _buttonSize, migrationManager.IsRunning))
            migrationManager.MigrateMtrlDirectory(config.ModDirectory, _createBackups);

        ImUtf8.SameLineInner();
        DrawCancelButton(MigrationManager.TaskType.MtrlMigration, MigrationTooltip);
        DrawSpinner(migrationManager is { CurrentTask: MigrationManager.TaskType.MtrlMigration, IsRunning: true });
        DrawData(migrationManager.MtrlMigration, Loc.T("No material files found."), Loc.T("migrated"));
    }


    private static string CleanupTooltip
        => Loc.T("Cancel the cleanup. This is not revertible.");

    private void DrawMdlCleanup()
    {
        if (ImUtf8.ButtonEx(Loc.T("Delete Existing Model Backup Files"), "\0"u8, _buttonSize, migrationManager.IsRunning))
            migrationManager.CleanMdlBackups(config.ModDirectory);

        ImUtf8.SameLineInner();
        DrawCancelButton(MigrationManager.TaskType.MdlCleanup, CleanupTooltip);
        DrawSpinner(migrationManager is { CurrentTask: MigrationManager.TaskType.MdlCleanup, IsRunning: true });
        DrawData(migrationManager.MdlCleanup, Loc.T("No model backup files found."), Loc.T("deleted"));
    }

    private void DrawMtrlCleanup()
    {
        if (ImUtf8.ButtonEx(Loc.T("Delete Existing Material Backup Files"), "\0"u8, _buttonSize, migrationManager.IsRunning))
            migrationManager.CleanMtrlBackups(config.ModDirectory);

        ImUtf8.SameLineInner();
        DrawCancelButton(MigrationManager.TaskType.MtrlCleanup, CleanupTooltip);
        DrawSpinner(migrationManager is { CurrentTask: MigrationManager.TaskType.MtrlCleanup, IsRunning: true });
        DrawData(migrationManager.MtrlCleanup, Loc.T("No material backup files found."), Loc.T("deleted"));
    }

    private static string RestorationTooltip
        => Loc.T("Cancel the restoration. This does not revert already finished restoration.");

    private void DrawMdlRestore()
    {
        if (ImUtf8.ButtonEx(Loc.T("Restore Model Backups"), "\0"u8, _buttonSize, migrationManager.IsRunning))
            migrationManager.RestoreMdlBackups(config.ModDirectory);

        ImUtf8.SameLineInner();
        DrawCancelButton(MigrationManager.TaskType.MdlRestoration, RestorationTooltip);
        DrawSpinner(migrationManager is { CurrentTask: MigrationManager.TaskType.MdlRestoration, IsRunning: true });
        DrawData(migrationManager.MdlRestoration, Loc.T("No model backup files found."), Loc.T("restored"));
    }

    private void DrawMtrlRestore()
    {
        if (ImUtf8.ButtonEx(Loc.T("Restore Material Backups"), "\0"u8, _buttonSize, migrationManager.IsRunning))
            migrationManager.RestoreMtrlBackups(config.ModDirectory);

        ImUtf8.SameLineInner();
        DrawCancelButton(MigrationManager.TaskType.MtrlRestoration, RestorationTooltip);
        DrawSpinner(migrationManager is { CurrentTask: MigrationManager.TaskType.MtrlRestoration, IsRunning: true });
        DrawData(migrationManager.MtrlRestoration, Loc.T("No material backup files found."), Loc.T("restored"));
    }

    private static void DrawSpinner(bool enabled)
    {
        if (!enabled)
            return;

        ImGui.SameLine();
        ImUtf8.Spinner("Spinner"u8, ImGui.GetTextLineHeight() / 2, 2, ImGui.GetColorU32(ImGuiCol.Text));
    }

    private void DrawCancelButton(MigrationManager.TaskType task, string tooltip)
    {
        using var _ = ImUtf8.PushId((int)task);
        if (ImUtf8.ButtonEx(Loc.T("Cancel"), tooltip, disabled: !migrationManager.IsRunning || task != migrationManager.CurrentTask))
            migrationManager.Cancel();
    }

    private static void DrawData(MigrationManager.MigrationData data, string empty, string action)
    {
        if (!data.HasData)
        {
            ImUtf8.IconDummy();
            return;
        }

        var total = data.Total;
        if (total == 0)
            ImUtf8.TextFrameAligned(empty);
        else
            ImUtf8.TextFrameAligned(Loc.F("{0} files {1}, {2} files failed, {3} files found.", data.Changed, action, data.Failed, total));
    }
}
