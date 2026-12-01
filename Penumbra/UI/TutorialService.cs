using OtterGui.Services;
using OtterGui.Widgets;
using Penumbra.Collections;
using Penumbra.Collections.Manager;
using Penumbra.UI.Classes;

namespace Penumbra.UI;

/// <summary> List of currently available tutorials. </summary>
public enum BasicTutorialSteps
{
    GeneralTooltips,
    ModDirectory,
    EnableMods,
    Deprecated1,
    GeneralSettings,
    Collections,
    EditingCollections,
    CurrentCollection,
    SimpleAssignments,
    IndividualAssignments,
    GroupAssignments,
    CollectionDetails,
    Incognito,
    Deprecated2,
    Mods,
    ModImport,
    AdvancedHelp,
    ModFilters,
    CollectionSelectors,
    Redrawing,
    EnablingMods,
    Priority,
    ModOptions,
    Fin,
    Deprecated3,
    Faq1,
    Faq2,
    Favorites,
    Tags,
}

/// <summary> Service for the in-game tutorial. </summary>
public class TutorialService : IUiService
{
    public static readonly string SelectedCollection  = Loc.T("Selected Collection");
    public static readonly string DefaultCollection   = Loc.T("Base Collection");
    public static readonly string InterfaceCollection = Loc.T("Interface Collection");
    public static readonly string AssignedCollections = Loc.T("Assigned Collections");

    public static readonly string SupportedRedrawModifiers = Loc.T("    - nothing, to redraw all characters\n")
      + Loc.T("    - 'self' or '<me>': your own character\n")
      + Loc.T("    - 'target' or '<t>': your target\n")
      + Loc.T("    - 'focus' or '<f>: your focus target\n")
      + Loc.T("    - 'mouseover' or '<mo>': the actor you are currently hovering over\n")
      + Loc.T("    - 'furniture': most indoor furniture, does not currently work outdoors\n")
      + Loc.T("    - any specific actor name to redraw all actors of that exactly matching name.");

    private readonly EphemeralConfig _config;
    private readonly Tutorial        _tutorial;

    public TutorialService(EphemeralConfig config)
    {
        _config = config;
        _tutorial = new Tutorial()
            {
                BorderColor    = Colors.TutorialBorder,
                HighlightColor = Colors.TutorialMarker,
                PopupLabel     = Loc.T("Settings Tutorial"),
            }
            .Register(Loc.T("General Tooltips"), Loc.T("This symbol gives you further information about whatever setting it appears next to.\n\n")
              + Loc.T("Hover over them when you are unsure what something does or how to do something."))
            .Register(Loc.T("Initial Setup, Step 1: Mod Directory"),
                Loc.T("The first step is to set up your mod directory, which is where your mods are extracted to.\n\n")
              + Loc.T("The mod directory should be a short path - like 'C:\\FFXIVMods' - on your fastest available drive. Faster drives improve performance.\n\n")
              + Loc.T("The folder should be an empty folder no other applications write to."))
            .Register(Loc.T("Initial Setup, Step 2: Enable Mods"), Loc.T("Do not forget to enable your mods in case they are not."))
            .Deprecated()
            .Register(Loc.T("General Settings"), Loc.T("Look through all of these settings before starting, they might help you a lot!\n\n")
              + Loc.T("If you do not know what some of these do yet, return to this later!"))
            .Register(Loc.T("Initial Setup, Step 3: Collections"), Loc.T("Collections are lists of settings for your installed mods.\n\n")
              + Loc.T("This is our next stop!\n\n")
              + Loc.T("Go here after setting up your root folder to continue the tutorial!"))
            .Register(Loc.T("Initial Setup, Step 4: Managing Collections"),
                Loc.T("On the left, we have the collection selector. Here, we can create new collections - either empty ones or by duplicating existing ones - and delete any collections not needed anymore.\n")
              + Loc.F("There will always be one collection called {0} that can not be deleted.", ModCollectionIdentity.DefaultCollectionName))
            .Register(Loc.F("Initial Setup, Step 5: {0}", SelectedCollection),
                Loc.F("The {0} is the one we highlighted in the selector. It is the collection we are currently looking at and editing.\nAny changes we make in our mod settings later in the next tab will edit this collection.\n", SelectedCollection)
              + Loc.F("We should already have the collection named {0} selected, and for our simple setup, we do not need to do anything here.\n\n", ModCollectionIdentity.DefaultCollectionName))
            .Register(Loc.T("Initial Setup, Step 6: Simple Assignments"),
                Loc.T("Aside from being a collection of settings, we can also assign collections to different functions. This is used to make different mods apply to different characters.\n")
              + Loc.T("The Simple Assignments panel shows you the possible assignments that are enough for most people along with descriptions.\n")
              + Loc.F("If you are just starting, you can see that the {0} is currently assigned to {1} and {2}.\n", ModCollectionIdentity.DefaultCollectionName, Loc.T(CollectionType.Default.ToName()), Loc.T(CollectionType.Interface.ToName()))
              + Loc.T("You can also assign 'Use No Mods' instead of a collection by clicking on the function buttons."))
            .Register(Loc.T("Individual Assignments"),
                Loc.T("In the Individual Assignments panel, you can manually create assignments for very specific characters or monsters, not just yourself or ones you can currently target."))
            .Register(Loc.T("Group Assignments"),
                Loc.T("In the Group Assignments panel, you can create Assignments for more specific groups of characters based on race or age."))
            .Register(Loc.T("Collection Details"),
                Loc.T("In the Collection Details panel, you can see a detailed overview over the usage of the currently selected collection, as well as remove outdated mod settings and setup inheritance.\n")
              + Loc.T("Inheritance can be used to make one collection take the settings of another as long as it does not setup the mod in question itself."))
            .Register(Loc.T("Incognito Mode"),
                Loc.T("This button can toggle Incognito Mode, which shortens all collection names to two letters and a number,\n")
              + Loc.T("and all displayed individual character names to their initials and world, in case you want to share screenshots.\n")
              + Loc.T("It is strongly recommended to not show your characters name in public screenshots when using Penumbra."))
            .Deprecated()
            .Register(Loc.T("Initial Setup, Step 7: Mods"), Loc.T("Our last stop is the Mods tab, where you can import and setup your mods.\n\n")
              + Loc.F("Please go there after verifying that your {0} and {1} are setup to your liking.", SelectedCollection, DefaultCollection))
            .Register(Loc.T("Initial Setup, Step 8: Mod Import"),
                Loc.T("Click this button to open a file selector with which to select TTMP mod files. You can select multiple at once.\n\n")
              + Loc.T("It is not recommended to import huge mod packs of all your TexTools mods, but rather import the mods themselves, otherwise you lose out on a lot of Penumbra features!\n\n")
              + Loc.T("A feature to import raw texture mods for Tattoos etc. is available under Advanced Editing, but is currently a work in progress."))
            .Register(Loc.T("Advanced Help"), Loc.T("Click this button to get detailed information on what you can do in the mod selector.\n\n")
              + Loc.T("Import and select a mod now to continue."))
            .Register(Loc.T("Mod Filters"), Loc.T("You can filter the available mods by name, author, changed items or various attributes here."))
            .Register(Loc.T("Collection Selectors"), Loc.F("This row provides shortcuts to set your {0}.\n\n", SelectedCollection)
              + Loc.F("The first button sets it to your {0} (if any).\n\n", DefaultCollection)
              + Loc.T("The second button sets it to the collection the settings of the currently selected mod are inherited from (if any).\n\n")
              + Loc.T("The third is a regular collection selector to let you choose among all your collections."))
            .Register(Loc.T("Redrawing"),
                Loc.T("Whenever you change your mod configuration, changes do not immediately take effect. You will need to force the game to reload the relevant files (or if this is not possible, restart the game).\n\n")
              + Loc.T("For this, Penumbra has these buttons as well as the '/penumbra redraw' command, which redraws all actors at once. You can also use several modifiers described in the help marker instead.\n\n")
              + Loc.T("Feel free to use these slash commands (e.g. '/penumbra redraw self') as a macro, too."))
            .Register(Loc.T("Initial Setup, Step 9: Enabling Mods"),
                Loc.T("Enable a mod here. Disabled mods will not apply to anything in the current collection.\n\n")
              + Loc.T("Mods can be enabled or disabled in a collection, or they can be unconfigured, in which case they will use Inheritance."))
            .Register(Loc.T("Initial Setup, Step 10: Priority"),
                Loc.T("If two enabled mods in one collection change the same files, there is a conflict.\n\n")
              + Loc.T("Conflicts can be solved by setting a priority. The mod with the higher number will be used for all the conflicting files.\n\n")
              + Loc.T("Conflicts are not a problem, as long as they are correctly resolved with priorities. Negative priorities are possible."))
            .Register(Loc.T("Mod Options"), Loc.T("Many mods have options themselves. You can also choose those here.\n\n")
              + Loc.T("Pulldown-options are mutually exclusive, whereas checkmark options can all be enabled separately."))
            .Register(Loc.T("Initial Setup - Fin"), Loc.T("Now you should have all information to get Penumbra running and working!\n\n")
              + Loc.T("If there are further questions or you need more help for the advanced features, take a look at the guide linked in the settings page."))
            .Deprecated()
            .Register(Loc.T("FAQ 1"),
                Loc.T("It is advised to not use TexTools and Penumbra at the same time. Penumbra may refuse to work if TexTools broke your game indices."))
            .Register(Loc.T("FAQ 2"), Loc.T("Penumbra can change the skin material a mod uses. This is under advanced editing."))
            .Register(Loc.T("Favorites"),
                Loc.T("You can now toggle mods as favorites using this button. You can filter for favorited mods in the mod selector. Favorites are stored locally, not within the mod, but independently of collections."))
            .Register(Loc.T("Tags"),
                Loc.T("Mods can now have two types of tags:\n\n- Local Tags are those that you can set for yourself. They are stored locally and are not saved in any way in the mod directory itself.\n- Mod Tags are stored in the mod metadata, are set by the mod creator and are exported together with the mod, they can only be edited in the Edit Mod tab.\n\nIf a mod has a tag in its Mod Tags, this overwrites any identical Local Tags.\n\nYou can filter for tags in the mod selector via 't:text'."))
            .EnsureSize(Enum.GetValues<BasicTutorialSteps>().Length);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void OpenTutorial(BasicTutorialSteps step)
        => _tutorial.Open((int)step, _config.TutorialStep, v =>
        {
            _config.TutorialStep = v;
            _config.Save();
        });

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void SkipTutorial(BasicTutorialSteps step)
        => _tutorial.Skip((int)step, _config.TutorialStep, v =>
        {
            _config.TutorialStep = v;
            _config.Save();
        });

    /// <summary> Update the current tutorial step if tutorials have changed since last update. </summary>
    public void UpdateTutorialStep()
    {
        var tutorial = _tutorial.CurrentEnabledId(_config.TutorialStep);
        if (tutorial != _config.TutorialStep)
        {
            _config.TutorialStep = tutorial;
            _config.Save();
        }
    }
}
