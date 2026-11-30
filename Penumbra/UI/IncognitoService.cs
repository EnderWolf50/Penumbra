using Dalamud.Interface;
using Dalamud.Bindings.ImGui;
using Penumbra.UI.Classes;
using OtterGui.Raii;
using OtterGui.Services;
using OtterGui.Text;

namespace Penumbra.UI;

public class IncognitoService(TutorialService tutorial, Configuration config) : IService
{
    public bool IncognitoMode
        => config.Ephemeral.IncognitoMode;

    public void DrawToggle(float width)
    {
        var hold  = config.IncognitoModifier.IsActive();
        var color = ColorId.FolderExpanded.Value();
        using (ImRaii.PushFrameBorder(ImUtf8.GlobalScale, color))
        {
            var tt   = IncognitoMode ? Loc.T("Toggle incognito mode off.") : Loc.T("Toggle incognito mode on.");
            var icon = IncognitoMode ? FontAwesomeIcon.EyeSlash : FontAwesomeIcon.Eye;
            if (ImUtf8.IconButton(icon, tt, new Vector2(width, ImUtf8.FrameHeight), false, color) && hold)
            {
                config.Ephemeral.IncognitoMode = !IncognitoMode;
                config.Ephemeral.Save();
            }

            if (!hold)
                ImUtf8.HoverTooltip(ImGuiHoveredFlags.AllowWhenDisabled, Loc.F("\nHold {0} while clicking to toggle.", config.IncognitoModifier));
        }

        tutorial.OpenTutorial(BasicTutorialSteps.Incognito);
    }
}
