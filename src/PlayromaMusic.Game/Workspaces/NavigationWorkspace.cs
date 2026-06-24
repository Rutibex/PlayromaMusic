using Gum.Forms;
using Gum.Forms.Controls;
using Microsoft.Xna.Framework;
using PlayromaMusic.Core.Model;
using PlayromaMusic.Game.Ui;
using PlayromaMusic.Generators.Presets;
using PlayromaMusic.Generators.Structured;

namespace PlayromaMusic.Game.Workspaces;

internal enum TopWorkspaceMode
{
    Composer,
    Laboratory,
    Studio,
    StylePacks,
    Advanced,
    Orchestration,
    Reference
}

/// <summary>
/// Compact two-row command bar. Choice fields use the reliable in-window menu
/// layer and action buttons use the pixel-perfect custom button renderer so Gum
/// theme minimum sizes cannot make them overlap the workspace.
/// </summary>
internal sealed class NavigationWorkspace
{
    private readonly Action<TopWorkspaceMode> _switchWorkspace;
    private readonly Action _save;
    private readonly Action _load;
    private readonly Action _undo;
    private readonly Action _redo;
    private readonly Action _exportMidi;
    private readonly Action _renderWav;
    private readonly Action _previousSeed;
    private readonly Action _nextSeed;
    private readonly Action _generate;
    private readonly Action<string> _selectStyle;
    private readonly Action<int> _selectRole;
    private readonly Action<string> _selectPreset;
    private readonly Action<int> _selectVoice;
    private readonly Action _regenerateForm;
    private readonly Action _regenerateMotif;
    private readonly Action _regenerateSelectedRole;
    private readonly Action _regenerateComposerUnlocked;
    private readonly Action _toggleRoleLock;
    private readonly Action _regenerateSelectedVoice;
    private readonly Action _regenerateLabUnlocked;
    private readonly Action _toggleVoiceLock;
    private readonly Action _play;
    private readonly Action _pause;
    private readonly Action _stop;
    private readonly Action _audition;

    private readonly ChoiceField _workspaceField;
    private readonly ChoiceField _contextField;
    private readonly ChoiceField _selectionField;
    private readonly ChoiceField _actionField;
    private readonly ChoiceField _projectField;
    private readonly Label _seedLabel = new() { Text = "Seed 0" };

    private Rectangle _previousSeedBounds;
    private Rectangle _nextSeedBounds;
    private Rectangle _generateBounds;

    private IReadOnlyList<StructuredStyleDefinition> Styles => StructuredStyleLibrary.All;
    private IReadOnlyList<LabPresetDefinition> Presets => LabPresetLibrary.All;
    private TopWorkspaceMode _mode;

    public NavigationWorkspace(
        ChoiceMenuController choices,
        Action<TopWorkspaceMode> switchWorkspace,
        Action save,
        Action load,
        Action undo,
        Action redo,
        Action exportMidi,
        Action renderWav,
        Action previousSeed,
        Action nextSeed,
        Action generate,
        Action<string> selectStyle,
        Action<int> selectRole,
        Action<string> selectPreset,
        Action<int> selectVoice,
        Action regenerateForm,
        Action regenerateMotif,
        Action regenerateSelectedRole,
        Action regenerateComposerUnlocked,
        Action toggleRoleLock,
        Action regenerateSelectedVoice,
        Action regenerateLabUnlocked,
        Action toggleVoiceLock,
        Action play,
        Action pause,
        Action stop,
        Action audition)
    {
        _switchWorkspace = switchWorkspace;
        _save = save;
        _load = load;
        _undo = undo;
        _redo = redo;
        _exportMidi = exportMidi;
        _renderWav = renderWav;
        _previousSeed = previousSeed;
        _nextSeed = nextSeed;
        _generate = generate;
        _selectStyle = selectStyle;
        _selectRole = selectRole;
        _selectPreset = selectPreset;
        _selectVoice = selectVoice;
        _regenerateForm = regenerateForm;
        _regenerateMotif = regenerateMotif;
        _regenerateSelectedRole = regenerateSelectedRole;
        _regenerateComposerUnlocked = regenerateComposerUnlocked;
        _toggleRoleLock = toggleRoleLock;
        _regenerateSelectedVoice = regenerateSelectedVoice;
        _regenerateLabUnlocked = regenerateLabUnlocked;
        _toggleVoiceLock = toggleVoiceLock;
        _play = play;
        _pause = pause;
        _stop = stop;
        _audition = audition;

        _workspaceField = choices.Create("top.workspace", index => _switchWorkspace((TopWorkspaceMode)index), 7);
        _contextField = choices.Create("top.context", HandleContextSelection, 12);
        _selectionField = choices.Create("top.selection", HandleSelectionSelection, 10);
        _actionField = choices.Create("top.actions", HandleActionSelection, 10);
        _projectField = choices.Create("top.project", HandleProjectSelection, 10);

        _workspaceField.SetItems(["Workspace: Composer", "Workspace: Laboratory", "Workspace: Studio", "Workspace: Style Packs", "Workspace: Advanced", "Workspace: Orchestration", "Workspace: Reference MIDI"]);
        _workspaceField.SetSelectedIndexSilently(0);
        _seedLabel.AddToRoot();
    }

    public int BodyTop => _mode is TopWorkspaceMode.Studio or TopWorkspaceMode.StylePacks or TopWorkspaceMode.Advanced or TopWorkspaceMode.Orchestration or TopWorkspaceMode.Reference ? 96 : 130;

    public IEnumerable<UiButton> BuildButtons()
    {
        if (_mode is TopWorkspaceMode.Studio or TopWorkspaceMode.StylePacks or TopWorkspaceMode.Advanced or TopWorkspaceMode.Orchestration or TopWorkspaceMode.Reference)
        {
            yield break;
        }

        yield return new UiButton { Label = "Previous", Bounds = _previousSeedBounds, Click = _previousSeed };
        yield return new UiButton { Label = "Next", Bounds = _nextSeedBounds, Click = _nextSeed };
        yield return new UiButton { Label = "Generate", Bounds = _generateBounds, Click = _generate };
    }

    public void Relayout(int width)
    {
        const int rowOneY = 56;
        const int rowTwoY = 94;
        const int fieldHeight = 30;
        const int buttonHeight = 26;
        const int gap = 7;
        int x = 12;

        int workspaceWidth = width >= 1500 ? 180 : 165;
        int contextWidth = width >= 1500 ? 285 : 250;
        int selectionWidth = width >= 1500 ? 235 : 215;
        int actionWidth = width >= 1500 ? 270 : 245;
        int projectWidth = width >= 1500 ? 180 : 165;

        _workspaceField.Bounds = new Rectangle(x, rowOneY, workspaceWidth, fieldHeight);
        x += workspaceWidth + gap;

        if (_mode is TopWorkspaceMode.Studio or TopWorkspaceMode.StylePacks or TopWorkspaceMode.Advanced or TopWorkspaceMode.Orchestration or TopWorkspaceMode.Reference)
        {
            _contextField.Visible = false;
            _selectionField.Visible = false;
            _seedLabel.Visual.Visible = false;

            _actionField.Bounds = new Rectangle(x, rowOneY, 260, fieldHeight);
            x += 267;
            _projectField.Bounds = new Rectangle(x, rowOneY, 180, fieldHeight);
        }
        else
        {
            _contextField.Visible = true;
            _selectionField.Visible = true;
            _seedLabel.Visual.Visible = true;

            _contextField.Bounds = new Rectangle(x, rowOneY, contextWidth, fieldHeight);
            x += contextWidth + gap;
            _selectionField.Bounds = new Rectangle(x, rowOneY, selectionWidth, fieldHeight);
            x += selectionWidth + gap;
            _actionField.Bounds = new Rectangle(x, rowOneY, actionWidth, fieldHeight);
            x += actionWidth + gap;
            _projectField.Bounds = new Rectangle(x, rowOneY, Math.Min(projectWidth, Math.Max(130, width - x - 12)), fieldHeight);

            _previousSeedBounds = new Rectangle(12, rowTwoY, 86, buttonHeight);
            Position(_seedLabel, 108, rowTwoY + 4, 176, 19);
            _nextSeedBounds = new Rectangle(292, rowTwoY, 72, buttonHeight);
            _generateBounds = new Rectangle(372, rowTwoY, 104, buttonHeight);
        }

        _workspaceField.Visible = true;
        _actionField.Visible = true;
        _projectField.Visible = true;
    }

    public void Update(ProjectDocument project, TopWorkspaceMode mode, int selectedRoleIndex, int selectedVoiceIndex)
    {
        _mode = mode;
        _workspaceField.SetSelectedIndexSilently((int)mode);
        _seedLabel.Text = $"Seed {project.MasterSeed}";
        RefreshContext(project);
        RefreshSelection(project, selectedRoleIndex, selectedVoiceIndex);
        RefreshActionMenu();
        RefreshProjectMenu();
    }

    private void RefreshContext(ProjectDocument project)
    {
        if (_mode == TopWorkspaceMode.Composer)
        {
            _contextField.SetItems(Styles.Select(style => $"Style: {style.Name}"));
            _contextField.SetSelectedIndexSilently(IndexOf(Styles, item => item.Id, project.StructuredComposition.ActiveStyleId));
        }
        else if (_mode == TopWorkspaceMode.Laboratory)
        {
            _contextField.SetItems(Presets.Select(preset => $"Preset: {preset.Name}"));
            _contextField.SetSelectedIndexSilently(IndexOf(Presets, item => item.Id, project.GenerationLab.ActivePresetId));
        }
    }

    private void RefreshSelection(ProjectDocument project, int selectedRoleIndex, int selectedVoiceIndex)
    {
        if (_mode == TopWorkspaceMode.Composer)
        {
            _selectionField.SetItems(project.StructuredComposition.Roles.Select(role => $"Role: {role.Name}"));
            if (project.StructuredComposition.Roles.Count > 0)
            {
                _selectionField.SetSelectedIndexSilently(Math.Clamp(selectedRoleIndex, 0, project.StructuredComposition.Roles.Count - 1));
            }
        }
        else if (_mode == TopWorkspaceMode.Laboratory)
        {
            _selectionField.SetItems(project.GenerationLab.Voices.Select(voice => $"Voice: {voice.Name}"));
            if (project.GenerationLab.Voices.Count > 0)
            {
                _selectionField.SetSelectedIndexSilently(Math.Clamp(selectedVoiceIndex, 0, project.GenerationLab.Voices.Count - 1));
            }
        }
    }

    private void RefreshActionMenu()
    {
        string[] desired = _mode switch
        {
            TopWorkspaceMode.Composer =>
            [
                "Composer actions...",
                "Regenerate form and harmony",
                "Generate a new motif",
                "Regenerate selected role",
                "Regenerate all unlocked roles",
                "Toggle selected role lock"
            ],
            TopWorkspaceMode.Laboratory =>
            [
                "Laboratory actions...",
                "Regenerate selected voice",
                "Regenerate all unlocked voices",
                "Toggle selected voice lock"
            ],
            TopWorkspaceMode.Studio =>
            [
                "Transport actions...",
                "Play",
                "Pause",
                "Stop",
                "Audition selected clip",
                "Render WAV"
            ],
            TopWorkspaceMode.StylePacks => ["Style-pack workbench"],
            TopWorkspaceMode.Advanced => ["Advanced composition workbench"],
            TopWorkspaceMode.Orchestration => ["Procedural orchestration workbench"],
            _ => ["Reference analysis workbench"]
        };
        _actionField.SetItems(desired);
        _actionField.SetSelectedIndexSilently(0);
    }

    private void RefreshProjectMenu()
    {
        _projectField.SetItems([
            "Project...",
            "Save project",
            "Load project",
            "Undo",
            "Redo",
            "Export MIDI",
            "Render WAV"
        ]);
        _projectField.SetSelectedIndexSilently(0);
    }

    private void HandleContextSelection(int index)
    {
        if (_mode == TopWorkspaceMode.Composer && index >= 0 && index < Styles.Count)
        {
            _selectStyle(Styles[index].Id);
        }
        else if (_mode == TopWorkspaceMode.Laboratory && index >= 0 && index < Presets.Count)
        {
            _selectPreset(Presets[index].Id);
        }
    }

    private void HandleSelectionSelection(int index)
    {
        if (_mode == TopWorkspaceMode.Composer)
        {
            _selectRole(index);
        }
        else if (_mode == TopWorkspaceMode.Laboratory)
        {
            _selectVoice(index);
        }
    }

    private void HandleActionSelection(int index)
    {
        _actionField.SetSelectedIndexSilently(0);
        if (index <= 0)
        {
            return;
        }

        if (_mode == TopWorkspaceMode.Composer)
        {
            Action[] actions = [_regenerateForm, _regenerateMotif, _regenerateSelectedRole, _regenerateComposerUnlocked, _toggleRoleLock];
            if (index - 1 < actions.Length) actions[index - 1]();
        }
        else if (_mode == TopWorkspaceMode.Laboratory)
        {
            Action[] actions = [_regenerateSelectedVoice, _regenerateLabUnlocked, _toggleVoiceLock];
            if (index - 1 < actions.Length) actions[index - 1]();
        }
        else if (_mode == TopWorkspaceMode.Studio)
        {
            Action[] actions = [_play, _pause, _stop, _audition, _renderWav];
            if (index - 1 < actions.Length) actions[index - 1]();
        }
    }

    private void HandleProjectSelection(int index)
    {
        _projectField.SetSelectedIndexSilently(0);
        if (index <= 0)
        {
            return;
        }
        Action[] actions = [_save, _load, _undo, _redo, _exportMidi, _renderWav];
        if (index - 1 < actions.Length) actions[index - 1]();
    }

    private static int IndexOf<T>(IReadOnlyList<T> items, Func<T, string> idSelector, string id)
    {
        for (int index = 0; index < items.Count; index++)
        {
            if (string.Equals(idSelector(items[index]), id, StringComparison.OrdinalIgnoreCase))
            {
                return index;
            }
        }
        return items.Count > 0 ? 0 : -1;
    }

    private static void Position(FrameworkElement control, float x, float y, float width, float height)
    {
        control.X = x;
        control.Y = y;
        control.Width = width;
        control.Height = height;
    }
}
