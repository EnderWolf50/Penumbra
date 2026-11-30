using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Lumina.Data.Files;
using OtterGui;
using OtterGui.Raii;
using OtterGui.Widgets;
using OtterTex;
using Penumbra.Mods.Editor;
using Penumbra.String.Classes;
using Penumbra.UI;
using Penumbra.UI.Classes;

namespace Penumbra.Import.Textures;

public static class TextureDrawer
{
    public static void Draw(Texture texture, Vector2 size)
    {
        if (texture.TextureWrap != null)
        {
            size = texture.TextureWrap.Size.Contain(size);

            ImGui.Image(texture.TextureWrap.Handle, size);
            DrawData(texture);
        }
        else if (texture.LoadError != null)
        {
            const string link = "https://aka.ms/vcredist";
            ImGui.TextUnformatted(Loc.T("Could not load file:"));

            if (texture.LoadError is DllNotFoundException)
            {
                ImGuiUtil.TextColored(Colors.RegexWarningBorder,
                    Loc.T("A texture handling dependency could not be found. Try installing a current Microsoft VC Redistributable."));
                if (ImGui.Button(Loc.T("Microsoft VC Redistributables")))
                    Dalamud.Utility.Util.OpenLink(link);
                ImGuiUtil.HoverTooltip(Loc.F("Open {0} in your browser.", link));
            }

            ImGuiUtil.TextColored(Colors.RegexWarningBorder, texture.LoadError.ToString());
        }
    }

    public static void PathInputBox(TextureManager textures, Texture current, ref string? tmpPath, string label, string hint, string tooltip,
        string startPath, FileDialogService fileDialog, string defaultModImportPath)
    {
        tmpPath ??= current.Path;
        using var spacing = ImRaii.PushStyle(ImGuiStyleVar.ItemSpacing,
            new Vector2(UiHelpers.ScaleX3, ImGui.GetStyle().ItemSpacing.Y));
        ImGui.SetNextItemWidth(-2 * ImGui.GetFrameHeight() - 7 * UiHelpers.Scale);
        ImGui.InputTextWithHint(label, hint, ref tmpPath, Utf8GamePath.MaxGamePathLength);
        if (ImGui.IsItemDeactivatedAfterEdit())
            current.Load(textures, tmpPath);

        ImGuiUtil.HoverTooltip(tooltip);
        ImGui.SameLine();
        if (ImGuiUtil.DrawDisabledButton(FontAwesomeIcon.Folder.ToIconString(), new Vector2(ImGui.GetFrameHeight()), string.Empty, false,
                true))
        {
            if (defaultModImportPath.Length > 0)
                startPath = defaultModImportPath;

            void UpdatePath(bool success, List<string> paths)
            {
                if (success && paths.Count > 0)
                    current.Load(textures, paths[0]);
            }

            fileDialog.OpenFilePicker("Open Image...", "Textures{.png,.dds,.tex,.tga}", UpdatePath, 1, startPath, false);
        }

        ImGui.SameLine();
        if (ImGuiUtil.DrawDisabledButton(FontAwesomeIcon.Recycle.ToIconString(), new Vector2(ImGui.GetFrameHeight()),
                Loc.T("Reload the currently selected path."), false,
                true))
            current.Reload(textures);
    }

    private static void DrawData(Texture texture)
    {
        using var table = ImRaii.Table("##data", 2, ImGuiTableFlags.SizingFixedFit);
        ImGuiUtil.DrawTableColumn(Loc.T("Width"));
        ImGuiUtil.DrawTableColumn(texture.TextureWrap!.Width.ToString());
        ImGuiUtil.DrawTableColumn(Loc.T("Height"));
        ImGuiUtil.DrawTableColumn(texture.TextureWrap!.Height.ToString());
        ImGuiUtil.DrawTableColumn(Loc.T("File Type"));
        ImGuiUtil.DrawTableColumn(texture.Type.ToString());
        ImGuiUtil.DrawTableColumn(Loc.T("Bitmap Size"));
        ImGuiUtil.DrawTableColumn(Loc.F("{0} ({1} Bytes)", Functions.HumanReadableSize(texture.RgbaPixels.Length), texture.RgbaPixels.Length));
        switch (texture.BaseImage.Image)
        {
            case ScratchImage s:
                ImGuiUtil.DrawTableColumn(Loc.T("Format"));
                ImGuiUtil.DrawTableColumn(s.Meta.Format.ToString());
                ImGuiUtil.DrawTableColumn(Loc.T("Mip Levels"));
                ImGuiUtil.DrawTableColumn(s.Meta.MipLevels.ToString());
                ImGuiUtil.DrawTableColumn(Loc.T("Data Size"));
                ImGuiUtil.DrawTableColumn(Loc.F("{0} ({1} Bytes)", Functions.HumanReadableSize(s.Pixels.Length), s.Pixels.Length));
                ImGuiUtil.DrawTableColumn(Loc.T("Number of Images"));
                ImGuiUtil.DrawTableColumn(s.Images.Length.ToString());
                break;
            case TexFile t:
                ImGuiUtil.DrawTableColumn(Loc.T("Format"));
                ImGuiUtil.DrawTableColumn(t.Header.Format.ToString());
                ImGuiUtil.DrawTableColumn(Loc.T("Mip Levels"));
                ImGuiUtil.DrawTableColumn(t.Header.MipCount.ToString());
                ImGuiUtil.DrawTableColumn(Loc.T("Data Size"));
                ImGuiUtil.DrawTableColumn(Loc.F("{0} ({1} Bytes)", Functions.HumanReadableSize(t.ImageData.Length), t.ImageData.Length));
                break;
        }
    }

    public sealed class PathSelectCombo(TextureManager textures, ModEditor editor, Func<ISet<string>> getPlayerResources)
        : FilterComboCache<(string Path, bool Game, bool IsOnPlayer)>(() => CreateFiles(textures, editor, getPlayerResources),
            MouseWheelType.None, Penumbra.Log)
    {
        private int _skipPrefix = 0;

        protected override string ToString((string Path, bool Game, bool IsOnPlayer) obj)
            => obj.Path;

        protected override bool DrawSelectable(int globalIdx, bool selected)
        {
            var (path, game, isOnPlayer) = Items[globalIdx];
            bool ret;
            using (var color = ImRaii.PushColor(ImGuiCol.Text, ColorId.FolderExpanded.Value(), game))
            {
                color.Push(ImGuiCol.Text, ColorId.HandledConflictMod.Value(), isOnPlayer);
                var equals = string.Equals(CurrentSelection.Path, path, StringComparison.OrdinalIgnoreCase);
                var p      = game ? $"--> {path}" : path[_skipPrefix..];
                ret = ImGui.Selectable(p, selected) && !equals;
            }

            ImGuiUtil.HoverTooltip(game
                ? Loc.T("This is a game path and refers to an unmanipulated file from your game data.")
                : Loc.T("This is a path to a modded file on your file system."));
            return ret;
        }

        private static IReadOnlyList<(string Path, bool Game, bool IsOnPlayer)> CreateFiles(TextureManager textures, ModEditor editor,
            Func<ISet<string>> getPlayerResources)
        {
            var playerResources = getPlayerResources();

            return editor.Files.Tex.SelectMany(f => f.SubModUsage.Select(p => (p.Item2.ToString(), true))
                    .Prepend((f.File.FullName, false)))
                .Where(p => p.Item2 ? textures.GameFileExists(p.Item1) : File.Exists(p.Item1))
                .Select(p => (p.Item1, p.Item2, playerResources.Contains(p.Item1)))
                .ToList();
        }

        public bool Draw(string label, string tooltip, string current, int skipPrefix, out string newPath)
        {
            _skipPrefix = skipPrefix;
            var startPath = current.Length > 0 ? current : Loc.T("Choose a modded texture from this mod here...");
            if (!Draw(label, startPath, tooltip, -0.0001f, ImGui.GetTextLineHeightWithSpacing()))
            {
                newPath = current;
                return false;
            }

            newPath = CurrentSelection.Item1;
            return true;
        }
    }
}
