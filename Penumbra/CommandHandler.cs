using Dalamud.Game.Command;
using Dalamud.Game.Text.SeStringHandling;
using Dalamud.Plugin.Services;
using Dalamud.Bindings.ImGui;
using OtterGui.Classes;
using OtterGui.Services;
using Penumbra.Api.Api;
using Penumbra.Api.Enums;
using Penumbra.Collections;
using Penumbra.Collections.Manager;
using Penumbra.GameData.Actors;
using Penumbra.Interop.Services;
using Penumbra.Mods;
using Penumbra.Mods.Manager;
using Penumbra.UI;
using Penumbra.UI.Knowledge;

namespace Penumbra;

public class CommandHandler : IDisposable, IApiService
{
    private const string CommandName = "/penumbra";

    private readonly ICommandManager   _commandManager;
    private readonly RedrawService     _redrawService;
    private readonly IChatGui          _chat;
    private readonly Configuration     _config;
    private readonly ConfigWindow      _configWindow;
    private readonly ActorManager      _actors;
    private readonly ModManager        _modManager;
    private readonly CollectionManager _collectionManager;
    private readonly Penumbra          _penumbra;
    private readonly CollectionEditor  _collectionEditor;
    private readonly KnowledgeWindow   _knowledgeWindow;

    public CommandHandler(IFramework framework, ICommandManager commandManager, IChatGui chat, RedrawService redrawService,
        Configuration config, ConfigWindow configWindow, ModManager modManager, CollectionManager collectionManager, ActorManager actors,
        Penumbra penumbra,
        CollectionEditor collectionEditor, KnowledgeWindow knowledgeWindow)
    {
        _commandManager    = commandManager;
        _redrawService     = redrawService;
        _config            = config;
        _configWindow      = configWindow;
        _modManager        = modManager;
        _collectionManager = collectionManager;
        _actors            = actors;
        _chat              = chat;
        _penumbra          = penumbra;
        _collectionEditor  = collectionEditor;
        _knowledgeWindow   = knowledgeWindow;
        framework.RunOnFrameworkThread(() =>
        {
            if (_commandManager.Commands.ContainsKey(CommandName))
                _commandManager.RemoveHandler(CommandName);
            _commandManager.AddHandler(CommandName, new CommandInfo(OnCommand)
            {
                HelpMessage = Loc.T("Without arguments, toggles the main window. Use /penumbra help to get further command help."),
                ShowInHelp  = true,
            });
            Penumbra.Log.Information($"Registered {CommandName} with Dalamud.");
        });
    }

    public void Dispose()
        => _commandManager.RemoveHandler(CommandName);

    private void OnCommand(string command, string arguments)
    {
        if (arguments.Length == 0)
            arguments = "window";

        var argumentList = arguments.Split(' ', 2);
        arguments = argumentList.Length == 2 ? argumentList[1] : string.Empty;

        _ = argumentList[0].ToLowerInvariant() switch
        {
            "window"        => ToggleWindow(arguments),
            "enable"        => SetPenumbraState(arguments, true),
            "disable"       => SetPenumbraState(arguments, false),
            "toggle"        => SetPenumbraState(arguments, null),
            "reload"        => Reload(arguments),
            "redraw"        => Redraw(arguments),
            "lockui"        => SetUiLockState(arguments),
            "size"          => SetUiMinimumSize(arguments),
            "debug"         => SetDebug(arguments),
            "collection"    => SetCollection(arguments),
            "mod"           => SetMod(arguments),
            "bulktag"       => SetTag(arguments),
            "clearsettings" => ClearSettings(arguments),
            "knowledge"     => HandleKnowledge(arguments),
            _               => PrintHelp(argumentList[0]),
        };
    }

    private bool PrintHelp(string arguments)
    {
        if (!string.Equals(arguments, "help", StringComparison.OrdinalIgnoreCase) && arguments != "?")
            _chat.Print(new SeStringBuilder().AddText(Loc.T("The given argument ")).AddRed(arguments, true)
                .AddText(Loc.T(" is not valid. Valid arguments are:")).BuiltString);
        else
            _chat.Print(Loc.T("Valid arguments for /penumbra are:"));

        _chat.Print(new SeStringBuilder().AddCommand("window",
                Loc.T("Toggle the Penumbra main config window. Can be used with [on|off] to force specific state. Also used when no argument is provided."))
            .BuiltString);
        _chat.Print(new SeStringBuilder()
            .AddCommand("enable", Loc.T("Enable modding and force a redraw of all game objects if it was previously disabled.")).BuiltString);
        _chat.Print(new SeStringBuilder()
            .AddCommand("disable", Loc.T("Disable modding and force a redraw of all game objects if it was previously enabled.")).BuiltString);
        _chat.Print(new SeStringBuilder().AddCommand("toggle", Loc.T("Toggle modding and force a redraw of all game objects."))
            .BuiltString);
        _chat.Print(new SeStringBuilder().AddCommand("reload", Loc.T("Rediscover the mod directory and reload all mods.")).BuiltString);
        _chat.Print(new SeStringBuilder()
            .AddCommand("redraw", Loc.T("Redraw all game objects. Specify a placeholder or a name to redraw specific objects.")).BuiltString);
        _chat.Print(new SeStringBuilder()
            .AddCommand("lockui", Loc.T("Toggle the locked state of the main Penumbra window. Can be used with [on|off] to force specific state."))
            .BuiltString);
        _chat.Print(new SeStringBuilder().AddCommand("size", Loc.T("Reset the minimum config window size to its default values.")).BuiltString);
        _chat.Print(new SeStringBuilder()
            .AddCommand("debug", Loc.T("Toggle debug mode for Penumbra. Can be used with [on|off] to force specific state.")).BuiltString);
        _chat.Print(new SeStringBuilder()
            .AddCommand("collection", Loc.T("Change your active collection setup. Use without further parameters for more detailed help."))
            .BuiltString);
        _chat.Print(new SeStringBuilder()
            .AddCommand("mod", Loc.T("Change a specific mods settings. Use without further parameters for more detailed help.")).BuiltString);
        _chat.Print(new SeStringBuilder()
            .AddCommand("bulktag", Loc.T("Change multiple mods settings based on their tags. Use without further parameters for more detailed help."))
            .BuiltString);
        _chat.Print(new SeStringBuilder()
            .AddCommand("clearsettings",
                Loc.T("Clear all temporary settings applied manually through Penumbra in the current or all collections. Use with 'all' parameter for all."))
            .BuiltString);
        return true;
    }

    private bool ClearSettings(string arguments)
    {
        if (arguments.Trim().ToLowerInvariant() is "all")
            foreach (var collection in _collectionManager.Storage)
                _collectionEditor.ClearTemporarySettings(collection);
        else
            _collectionEditor.ClearTemporarySettings(_collectionManager.Active.Current);

        return true;
    }

    private bool ToggleWindow(string arguments)
    {
        var value = ParseTrueFalseToggle(arguments) ?? !_configWindow.IsOpen;
        if (value == _configWindow.IsOpen)
            return false;

        _configWindow.Toggle();
        return true;
    }

    private bool Reload(string _)
    {
        _modManager.DiscoverMods();
        Print(Loc.F("Reloaded Penumbra mods. You have {0} mods.", _modManager.Count));
        return true;
    }

    private bool Redraw(string arguments)
    {
        if (arguments.Length > 0)
            _redrawService.RedrawObject(arguments, RedrawType.Redraw);
        else
            _redrawService.RedrawAll(RedrawType.Redraw);

        return true;
    }

    private bool SetDebug(string arguments)
    {
        var value = ParseTrueFalseToggle(arguments) ?? !_config.DebugMode;
        if (value == _config.DebugMode)
            return false;

        Print(value ? Loc.T("Debug mode enabled.") : Loc.T("Debug mode disabled."));

        _config.DebugMode = value;
        _config.Save();
        return true;
    }

    private bool SetPenumbraState(string _, bool? newValue)
    {
        var value = newValue ?? !_config.EnableMods;

        if (value == _config.EnableMods)
        {
            Print(value
                ? Loc.T("Your mods are already enabled. To disable your mods, please run the following command instead: /penumbra disable")
                : Loc.T("Your mods are already disabled. To enable your mods, please run the following command instead: /penumbra enable"));
            return false;
        }

        Print(value
            ? Loc.T("Your mods have been enabled.")
            : Loc.T("Your mods have been disabled."));
        return _penumbra.SetEnabled(value);
    }

    private bool SetUiLockState(string arguments)
    {
        var value = ParseTrueFalseToggle(arguments) ?? !_config.Ephemeral.FixMainWindow;
        if (value == _config.Ephemeral.FixMainWindow)
            return false;

        if (value)
        {
            Print(Loc.T("Penumbra UI locked in place."));
            _configWindow.Flags |= ImGuiWindowFlags.NoMove | ImGuiWindowFlags.NoResize;
        }
        else
        {
            Print(Loc.T("Penumbra UI unlocked."));
            _configWindow.Flags &= ~(ImGuiWindowFlags.NoMove | ImGuiWindowFlags.NoResize);
        }

        _config.Ephemeral.FixMainWindow = value;
        _config.Ephemeral.Save();
        return true;
    }

    private bool SetUiMinimumSize(string _)
    {
        if (_config.MinimumSize.X == Configuration.Constants.MinimumSizeX && _config.MinimumSize.Y == Configuration.Constants.MinimumSizeY)
            return false;

        _config.MinimumSize.X = Configuration.Constants.MinimumSizeX;
        _config.MinimumSize.Y = Configuration.Constants.MinimumSizeY;
        _config.Save();
        return true;
    }

    private bool SetCollection(string arguments)
    {
        if (arguments.Length == 0)
        {
            _chat.Print(new SeStringBuilder().AddText(Loc.T("Use with /penumbra collection ")).AddBlue(Loc.T("[Collection Type]"))
                .AddText(" | ").AddYellow(Loc.T("[Collection Name]"))
                .AddText(" | ").AddGreen(Loc.T("<Identifier>")).BuiltString);
            _chat.Print(new SeStringBuilder().AddText(Loc.T("    》 Valid Collection Types are ")).AddBlue("Base").AddText(", ")
                .AddBlue("Ui").AddText(", ")
                .AddBlue("Selected").AddText(", ")
                .AddBlue("Individual").AddText(Loc.T(", and all those selectable in Character Groups.")).BuiltString);
            _chat.Print(new SeStringBuilder().AddText(Loc.T("    》 Valid Collection Names are ")).AddYellow("None")
                .AddText(Loc.T(", all collections you have created by their full names, and ")).AddYellow("Delete")
                .AddText(Loc.T(" to remove assignments (not valid for all types)."))
                .BuiltString);
            _chat.Print(new SeStringBuilder().AddText(Loc.T("    》 If the type is ")).AddBlue("Individual")
                .AddText(Loc.T(" you need to specify an individual with an identifier of the form:")).BuiltString);
            _chat.Print(new SeStringBuilder().AddText("    》》》 ").AddGreen("<me>").AddText(Loc.T(" or ")).AddGreen("<t>")
                .AddText(Loc.T(" or ")).AddGreen("<mo>")
                .AddText(Loc.T(" or ")).AddGreen("<f>")
                .AddText(Loc.T(" as placeholders for your character, your target, your mouseover or your focus, if they exist.")).BuiltString);
            _chat.Print(new SeStringBuilder().AddText("    》》》 ").AddGreen("p").AddText(" | ")
                .AddWhite(Loc.T("[Player Name]@<World Name>"))
                .AddText(Loc.T(", if no @ is provided, Any World is used.")).BuiltString);
            _chat.Print(new SeStringBuilder().AddText("    》》》 ").AddGreen("r").AddText(" | ").AddWhite(Loc.T("[Retainer Name]"))
                .BuiltString);
            _chat.Print(new SeStringBuilder().AddText("    》》》 ").AddGreen("n").AddText(" | ").AddPurple(Loc.T("[NPC Type]"))
                .AddText(" : ")
                .AddRed(Loc.T("[NPC Name]")).AddText(Loc.T(", where NPC Type can be ")).AddInitialPurple("Mount").AddInitialPurple("Companion")
                .AddInitialPurple("Accessory")
                .AddInitialPurple("Event NPC").AddText(Loc.T("or "))
                .AddInitialPurple("Battle NPC", false).AddText(".").BuiltString);
            _chat.Print(new SeStringBuilder().AddText("    》》》 ").AddGreen("o").AddText(" | ").AddPurple(Loc.T("[NPC Type]"))
                .AddText(" : ")
                .AddRed(Loc.T("[NPC Name]")).AddText(" | ").AddWhite(Loc.T("[Player Name]@<World Name>")).AddText(".").BuiltString);
            return true;
        }

        var split    = arguments.Split('|', 3, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var typeName = split[0];

        if (!CollectionTypeExtensions.TryParse(typeName, out var type))
        {
            _chat.Print(new SeStringBuilder().AddText(Loc.T("The argument ")).AddRed(typeName, true)
                .AddText(Loc.T(" is not a valid collection type.")).BuiltString);
            return false;
        }

        if (split.Length == 1)
        {
            _chat.Print(Loc.T("There was no collection name provided."));
            return false;
        }

        if (!GetModCollection(split[1], out var collection))
            return false;

        var identifiers = Array.Empty<ActorIdentifier>();
        if (type is CollectionType.Individual)
        {
            if (split.Length == 2)
            {
                _chat.Print(
                    Loc.T("Setting an individual collection requires a collection name and an identifier, but no identifier was provided."));
                return false;
            }

            try
            {
                if (_redrawService.GetName(split[2].ToLowerInvariant(), out var obj))
                {
                    var identifier = _actors.FromObject(obj, false, true, true);
                    if (!identifier.IsValid)
                    {
                        _chat.Print(new SeStringBuilder().AddText(Loc.T("The placeholder ")).AddGreen(split[2])
                            .AddText(Loc.T(" did not resolve to a game object with a valid identifier.")).BuiltString);
                        return false;
                    }

                    identifiers = new[]
                    {
                        identifier,
                    };
                }
                else
                {
                    identifiers = _actors.FromUserString(split[2], false);
                }
            }
            catch (ActorIdentifierFactory.IdentifierParseError e)
            {
                _chat.Print(new SeStringBuilder().AddText(Loc.T("The argument ")).AddRed(split[2], true)
                    .AddText(Loc.F(" could not be converted to an identifier. {0}", e.Message))
                    .BuiltString);
                return false;
            }
        }

        var anySuccess = false;
        foreach (var identifier in identifiers.Distinct().DefaultIfEmpty(ActorIdentifier.Invalid))
        {
            var oldCollection = _collectionManager.Active.ByType(type, identifier);
            if (collection == oldCollection)
            {
                _chat.Print(collection == null
                    ? Loc.F("The {0} Collection{1} is already unassigned", type.ToName(), (identifier.IsValid ? Loc.F(" for {0}", identifier) : string.Empty))
                    : Loc.F("{0} already is the {1} Collection{2}", collection.Identity.Name, type.ToName(), (identifier.IsValid ? Loc.F(" for {0}.", identifier) : ".")));
                continue;
            }

            var individualIndex = _collectionManager.Active.Individuals.Index(identifier);

            if (oldCollection == null)
            {
                if (type.IsSpecial())
                {
                    _collectionManager.Active.CreateSpecialCollection(type);
                }
                else if (identifier.IsValid)
                {
                    var identifierGroup = _collectionManager.Active.Individuals.GetGroup(identifier);
                    individualIndex = _collectionManager.Active.Individuals.Count;
                    _collectionManager.Active.CreateIndividualCollection(identifierGroup);
                }
            }
            else if (collection == null)
            {
                if (type.IsSpecial())
                {
                    _collectionManager.Active.RemoveSpecialCollection(type);
                }
                else if (individualIndex >= 0)
                {
                    _collectionManager.Active.RemoveIndividualCollection(individualIndex);
                }
                else
                {
                    _chat.Print(
                        Loc.F("Can not remove the {0} Collection assignment {1}", type.ToName(), (identifier.IsValid ? Loc.F(" for {0}.", identifier) : ".")));
                    continue;
                }

                Print(
                    Loc.F("Removed {0} as {1} Collection assignment {2}", oldCollection.Identity.Name, type.ToName(), (identifier.IsValid ? Loc.F(" for {0}.", identifier) : ".")));
                anySuccess = true;
                continue;
            }

            _collectionManager.Active.SetCollection(collection!, type, individualIndex);
            Print(Loc.F("Assigned {0} as {1} Collection{2}", collection!.Identity.Name, type.ToName(), (identifier.IsValid ? Loc.F(" for {0}.", identifier) : ".")));
        }

        return anySuccess;
    }

    private bool SetMod(string arguments)
    {
        if (arguments.Length == 0)
        {
            var seString = new SeStringBuilder()
                .AddText(Loc.T("Use with /penumbra mod ")).AddBlue("[enable|disable|inherit|toggle|").AddGreen("setting").AddBlue("]").AddText("  ")
                .AddYellow(Loc.T("[Collection Name]"))
                .AddText(" | ")
                .AddPurple(Loc.T("[Mod Name or Mod Directory Name]"))
                .AddGreen(Loc.T(" <| [Option Group Name] | [Option1;Option2;...]>"));
            _chat.Print(seString.BuiltString);
            return true;
        }

        var split = arguments.Split(' ', 2, StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        var nameSplit = split.Length != 2
            ? []
            : split[1].Split('|', 2, StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        if (nameSplit.Length != 2)
        {
            _chat.Print(Loc.T("Not enough arguments provided."));
            return false;
        }

        var state = ConvertToSettingState(split[0]);
        if (state == -1)
        {
            _chat.Print(new SeStringBuilder().AddRed(split[0], true).AddText(Loc.T(" is not a valid type of setting.")).BuiltString);
            return false;
        }

        if (!GetModCollection(nameSplit[0], out var collection) || collection == ModCollection.Empty)
            return false;

        var groupName   = string.Empty;
        var optionNames = Array.Empty<string>();
        if (state is 4)
        {
            var split2 = nameSplit[1].Split('|', 3, StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
            if (split2.Length < 2)
            {
                _chat.Print(
                    Loc.T("Not enough arguments for changing settings provided. Please add a group name and a list of setting names - which can be empty for multi options."));
                return false;
            }

            nameSplit[1] = split2[0];
            groupName    = split2[1];
            if (split2.Length == 3)
                optionNames = split2[2].Split(';', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        }

        if (!_modManager.TryGetMod(nameSplit[1], nameSplit[1], out var mod))
        {
            _chat.Print(new SeStringBuilder().AddText(Loc.T("The mod ")).AddRed(nameSplit[1], true).AddText(Loc.T(" does not exist."))
                .BuiltString);
            return false;
        }

        if (state < 4)
        {
            if (HandleModState(state, collection!, mod))
                return true;

            _chat.Print(new SeStringBuilder().AddText(Loc.T("Mod ")).AddPurple(mod.Name, true)
                .AddText(Loc.T("already had the desired state in collection "))
                .AddYellow(collection!.Identity.Name, true).AddText(".").BuiltString);
            return false;
        }

        switch (ModSettingsApi.ConvertModSetting(mod, groupName, optionNames, out var groupIndex, out var setting))
        {
            case PenumbraApiEc.OptionGroupMissing:
                _chat.Print(new SeStringBuilder().AddText(Loc.T("The mod ")).AddRed(nameSplit[1], true).AddText(Loc.T(" has no group "))
                    .AddGreen(groupName, true).AddText(".").BuiltString);
                return false;
            case PenumbraApiEc.OptionMissing:
                _chat.Print(new SeStringBuilder().AddText(Loc.T("Not all set options in the mod ")).AddRed(nameSplit[1], true)
                    .AddText(Loc.T(" could be found in group ")).AddGreen(groupName, true).AddText(".").BuiltString);
                return false;
            case PenumbraApiEc.Success:
                _collectionEditor.SetModSetting(collection!, mod, groupIndex, setting);
                Print(() => new SeStringBuilder().AddText(Loc.T("Changed settings of group ")).AddGreen(groupName, true).AddText(Loc.T(" in mod "))
                    .AddPurple(mod.Name, true).AddText(Loc.T(" in collection "))
                    .AddYellow(collection!.Identity.Name, true).AddText(".").BuiltString);
                return true;
        }

        return false;
    }

    private enum TagType
    {
        Local,
        Mod,
        Both,
    }

    private bool SetTag(string arguments)
    {
        if (arguments.Length == 0)
        {
            var seString = new SeStringBuilder()
                .AddText(Loc.T("Use with /penumbra bulktag ")).AddBlue("[enable|disable|toggle|inherit]").AddText("  ").AddYellow(Loc.T("[Collection Name]"))
                .AddText(" | ")
                .AddPurple(Loc.T("[Tag]"));
            _chat.Print(seString.BuiltString);
            var tagString = new SeStringBuilder()
                .AddText("    》 ")
                .AddPurple(Loc.T("[Tag]"))
                .AddText(Loc.T(" is only Local tags by default, but can be prefixed with '"))
                .AddWhite("b:")
                .AddText(Loc.T("' for both types of tags or '"))
                .AddWhite("m:")
                .AddText(Loc.T("' for only Mod tags."));
            _chat.Print(tagString.BuiltString);
            return true;
        }

        var split = arguments.Split(' ', 2, StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        var nameSplit = split.Length != 2
            ? Array.Empty<string>()
            : split[1].Split('|', 2, StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        if (nameSplit.Length != 2)
        {
            _chat.Print(Loc.T("Not enough arguments provided."));
            return false;
        }

        var state = ConvertToSettingState(split[0]);

        if (state == -1)
        {
            _chat.Print(new SeStringBuilder().AddRed(split[0], true).AddText(Loc.T(" is not a valid type of setting.")).BuiltString);
            return false;
        }

        if (!GetModCollection(nameSplit[0], out var collection) || collection == ModCollection.Empty)
            return false;

        var tagType = nameSplit[1].Length < 3 || nameSplit[1][1] != ':'
            ? TagType.Local
            : nameSplit[1][0] switch
            {
                'b' => TagType.Both,
                'm' => TagType.Mod,
                _   => TagType.Local,
            };
        var tag = tagType is TagType.Local ? nameSplit[1] : nameSplit[1][2..];

        var mods = tagType switch
        {
            TagType.Local => _modManager.Where(m => m.LocalTags.Contains(tag, StringComparer.OrdinalIgnoreCase)).ToList(),
            TagType.Mod   => _modManager.Where(m => m.ModTags.Contains(tag, StringComparer.OrdinalIgnoreCase)).ToList(),
            _             => _modManager.Where(m => m.LocalTags.Concat(m.ModTags).Contains(tag, StringComparer.OrdinalIgnoreCase)).ToList(),
        };

        if (mods.Count == 0)
        {
            _chat.Print(new SeStringBuilder().AddText(Loc.T("The tag ")).AddRed(tag, true).AddText(Loc.T(" does not match any mods."))
                .BuiltString);
            return false;
        }

        var changes = false;
        foreach (var mod in mods)
            changes |= HandleModState(state, collection!, mod);

        if (!changes)
            Print(() => new SeStringBuilder().AddText(Loc.T("No mod states were changed in collection ")).AddYellow(collection!.Identity.Name, true)
                .AddText(".").BuiltString);

        return true;
    }

    private bool GetModCollection(string collectionName, out ModCollection? collection)
    {
        var lowerName = collectionName.ToLowerInvariant();
        if (lowerName == "delete")
        {
            collection = null;
            return true;
        }

        collection = string.Equals(lowerName, ModCollection.Empty.Identity.Name, StringComparison.OrdinalIgnoreCase)
            ? ModCollection.Empty
            : _collectionManager.Storage.ByIdentifier(lowerName, out var c)
                ? c
                : null;
        if (collection != null)
            return true;

        _chat.Print(new SeStringBuilder().AddText(Loc.T("The collection ")).AddRed(collectionName, true).AddText(Loc.T(" does not exist."))
            .BuiltString);
        return false;
    }

    private static bool? ParseTrueFalseToggle(string value)
        => value.ToLowerInvariant() switch
        {
            "0"        => false,
            "false"    => false,
            "off"      => false,
            "disable"  => false,
            "disabled" => false,

            "1"       => true,
            "true"    => true,
            "on"      => true,
            "enable"  => true,
            "enabled" => true,

            _ => null,
        };

    private static int ConvertToSettingState(string text)
        => text.ToLowerInvariant() switch
        {
            "enable"    => 0,
            "enabled"   => 0,
            "disable"   => 1,
            "disabled"  => 1,
            "toggle"    => 2,
            "inherit"   => 3,
            "inherited" => 3,
            "setting"   => 4,
            "settings"  => 4,
            _           => -1,
        };

    private bool HandleModState(int settingState, ModCollection collection, Mod mod)
    {
        var settings = collection.GetOwnSettings(mod.Index);
        switch (settingState)
        {
            case 0:
                if (!_collectionEditor.SetModState(collection, mod, true))
                    return false;

                Print(() => new SeStringBuilder().AddText(Loc.T("Enabled mod ")).AddPurple(mod.Name, true).AddText(Loc.T(" in collection "))
                    .AddYellow(collection.Identity.Name, true)
                    .AddText(".").BuiltString);
                return true;

            case 1:
                if (!_collectionEditor.SetModState(collection, mod, false))
                    return false;

                Print(() => new SeStringBuilder().AddText(Loc.T("Disabled mod ")).AddPurple(mod.Name, true).AddText(Loc.T(" in collection "))
                    .AddYellow(collection.Identity.Name, true)
                    .AddText(".").BuiltString);
                return true;

            case 2:
                var setting = !(settings?.Enabled ?? false);
                if (!_collectionEditor.SetModState(collection, mod, setting))
                    return false;

                Print(() => new SeStringBuilder().AddText(setting ? Loc.T("Enabled mod ") : Loc.T("Disabled mod ")).AddPurple(mod.Name, true)
                    .AddText(Loc.T(" in collection "))
                    .AddYellow(collection.Identity.Name, true)
                    .AddText(".").BuiltString);
                return true;

            case 3:
                if (!_collectionEditor.SetModInheritance(collection, mod, true))
                    return false;

                Print(() => new SeStringBuilder().AddText(Loc.T("Set mod ")).AddPurple(mod.Name, true).AddText(Loc.T(" in collection "))
                    .AddYellow(collection.Identity.Name, true)
                    .AddText(Loc.T(" to inherit.")).BuiltString);
                return true;
        }

        return false;
    }

    private void Print(string text)
    {
        if (_config.PrintSuccessfulCommandsToChat)
            _chat.Print(text);
    }

    private void Print(DefaultInterpolatedStringHandler text)
    {
        if (_config.PrintSuccessfulCommandsToChat)
            _chat.Print(text.ToStringAndClear());
    }

    private void Print(Func<SeString> text)
    {
        if (_config.PrintSuccessfulCommandsToChat)
            _chat.Print(text());
    }

    private bool HandleKnowledge(string arguments)
    {
        _knowledgeWindow.Toggle();
        return true;
    }
}
