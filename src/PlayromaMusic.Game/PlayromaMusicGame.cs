using Gum;
using Gum.Forms;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using PlayromaMusic.Audio.Engine;
using PlayromaMusic.Audio.Rendering;
using PlayromaMusic.Audio.Scheduling;
using PlayromaMusic.Audio.SoundFonts;
using PlayromaMusic.Core.AdvancedComposition;
using PlayromaMusic.Core.Audio;
using PlayromaMusic.Core.GenerationLab;
using PlayromaMusic.Core.Model;
using PlayromaMusic.Core.MusicTheory;
using PlayromaMusic.Core.Orchestration;
using PlayromaMusic.Core.Persistence;
using PlayromaMusic.Core.Randomness;
using PlayromaMusic.Core.ReferenceAnalysis;
using PlayromaMusic.Core.StructuredComposition;
using PlayromaMusic.Core.StylePacks;
using PlayromaMusic.Game.Audio;
using PlayromaMusic.Game.Rendering;
using PlayromaMusic.Game.Workspaces;
using PlayromaMusic.Game.Ui;
using PlayromaMusic.Generators.Extensions;
using PlayromaMusic.Generators.Graphs;
using PlayromaMusic.Generators.Lab;
using PlayromaMusic.Generators.Orchestration;
using PlayromaMusic.Generators.Presets;
using PlayromaMusic.Generators.ReferenceAnalysis;
using PlayromaMusic.Generators.Rhythms;
using PlayromaMusic.Generators.Structured;
using PlayromaMusic.Generators.StylePacks;
using PlayromaMusic.Midi;
using PlayromaMusic.Midi.ReferenceAnalysis;

namespace PlayromaMusic.Game;

public sealed class PlayromaMusicGame : Microsoft.Xna.Framework.Game
{
    private enum WorkspaceMode
    {
        Composer,
        Laboratory,
        Studio,
        StylePacks,
        Advanced,
        Orchestration,
        Reference
    }

    private readonly GraphicsDeviceManager _graphics;
    private readonly LabGenerationService _labGenerator = new();
    private readonly StructuredCompositionService _composer = new();
    private readonly MidiExportService _midiExporter = new();
    private readonly ProjectHistory _history = new();
    private SpriteBatch _spriteBatch = null!;
    private Texture2D _pixel = null!;
    private BitmapFont _font = null!;
    private PianoRollRenderer _pianoRoll = null!;
    private AlgorithmVisualizerRenderer _algorithmVisualizer = null!;
    private TransformGraphRenderer _graphRenderer = null!;
    private FormHarmonyRenderer _formHarmony = null!;
    private TimelineRenderer _timeline = null!;
    private MixerRenderer _mixer = null!;
    private RealtimeAudioEngine _audioEngine = null!;
    private MonoGamePcmStreamer _pcmStreamer = null!;
    private SoundFontManager _soundFontManager = null!;
    private IReadOnlyList<SoundFontDescriptor> _soundFonts = Array.Empty<SoundFontDescriptor>();
    private StudioWorkspace _studioWorkspace = null!;
    private GenerationLabWorkspace _labWorkspace = null!;
    private ComposerWorkspace _composerWorkspace = null!;
    private NavigationWorkspace _topWorkspace = null!;
    private StylePackWorkspace _stylePackWorkspace = null!;
    private AdvancedCompositionWorkspace _advancedWorkspace = null!;
    private OrchestrationWorkspace _orchestrationWorkspace = null!;
    private ReferenceMidiWorkspace _referenceWorkspace = null!;
    private readonly CompositionRandomizer _compositionRandomizer = new();
    private readonly ReferenceMidiAnalysisService _referenceAnalyzer = new();
    private readonly ReferenceDescendantGenerator _referenceGenerator = new();
    private IEnumerator<ReferenceDescendantGenerationResult>? _referenceRadio;
    private readonly ChoiceMenuController _choiceMenus = new();
    private ProjectDocument _project = null!;
    private ProjectDocument _composerProject = null!;
    private ProjectDocument _labProject = null!;
    private GraphEvaluationResult? _preview;
    private KeyboardState _previousKeyboard;
    private MouseState _previousMouse;
    private List<UiButton> _buttons = new();
    private WorkspaceMode _mode = WorkspaceMode.Composer;
    private WorkspaceMode _lastMusicalMode = WorkspaceMode.Composer;
    private ulong _seed = 424242;
    private int _selectedRoleIndex;
    private int _selectedVoiceIndex;
    private int _studioSelectedTrackIndex;
    private int _selectedLabParameterIndex;
    private Rectangle _pianoRollBounds;
    private SongTrack? _pianoRollTrack;
    private SongClip? _draggedClip;
    private NoteEvent? _draggedNote;
    private long _dragTickOffset;
    private int _dragPitchOffset;
    private string? _selectedNoteId;
    private Rectangle _studioTimelineBounds;
    private Rectangle _studioMixerBounds;
    private string _status = "READY - CREATE, ORCHESTRATE, ANALYZE, AND EXPORT PROCEDURAL MUSIC";

    private GumService GumUI => GumService.Default;

    public PlayromaMusicGame()
    {
        _graphics = new GraphicsDeviceManager(this)
        {
            PreferredBackBufferWidth = 1600,
            PreferredBackBufferHeight = 960,
            SynchronizeWithVerticalRetrace = true
        };
        Window.AllowUserResizing = true;
        Window.Title = "Playroma Music — Procedural Composition Workstation";
        IsMouseVisible = true;
        IsFixedTimeStep = true;
        TargetElapsedTime = TimeSpan.FromSeconds(1.0 / 60.0);
    }

    protected override void Initialize()
    {
        AppPaths.EnsureCreated();
        StructuredStyleLibrary.ReloadStylePacks(new[] { AppPaths.StylePacks });
        GumUI.Initialize(this);
        _composerProject = _composer.CreateProject(_seed);
        _labProject = _labGenerator.CreateProject(_seed);
        _project = _composerProject;
        base.Initialize();
    }

    protected override void LoadContent()
    {
        _spriteBatch = new SpriteBatch(GraphicsDevice);
        _pixel = new Texture2D(GraphicsDevice, 1, 1);
        _pixel.SetData(new[] { Color.White });
        _font = new BitmapFont(_pixel);
        _pianoRoll = new PianoRollRenderer(_pixel, _font);
        _algorithmVisualizer = new AlgorithmVisualizerRenderer(_pixel, _font);
        _graphRenderer = new TransformGraphRenderer(_pixel, _font);
        _formHarmony = new FormHarmonyRenderer(_pixel, _font);
        _timeline = new TimelineRenderer(_pixel, _font);
        _mixer = new MixerRenderer(_pixel, _font);

        _soundFontManager = new SoundFontManager(SoundFontManager.CreateDefaultSearchPaths(AppContext.BaseDirectory, AppPaths.SoundFonts));
        _soundFonts = _soundFontManager.Scan();
        AdoptDefaultSoundFont(_composerProject);
        AdoptDefaultSoundFont(_labProject);
        _project = _composerProject;
        _audioEngine = new RealtimeAudioEngine(_project.Audio, FindFluidSynthLibrary());
        _audioEngine.ReplaceSong(_project, preservePosition: false);
        _pcmStreamer = new MonoGamePcmStreamer(_audioEngine);
        _studioWorkspace = CreateStudioWorkspace();
        _labWorkspace = CreateLabWorkspace();
        _composerWorkspace = CreateComposerWorkspace();
        _topWorkspace = CreateTopWorkspace();
        _stylePackWorkspace = CreateStylePackWorkspace();
        _advancedWorkspace = CreateAdvancedWorkspace();
        _orchestrationWorkspace = CreateOrchestrationWorkspace();
        _referenceWorkspace = CreateReferenceWorkspace();
        _stylePackWorkspace.SetVisible(false);
        _advancedWorkspace.SetVisible(false);
        _orchestrationWorkspace.SetVisible(false);
        _referenceWorkspace.SetVisible(false);
        _studioWorkspace.SetVisible(false);
        _labWorkspace.SetVisible(false);
        _composerWorkspace.SetVisible(true);
        RebuildButtons();
    }

    protected override void Update(GameTime gameTime)
    {
        KeyboardState keyboard = Keyboard.GetState();
        MouseState mouse = Mouse.GetState();
        bool control = keyboard.IsKeyDown(Keys.LeftControl) || keyboard.IsKeyDown(Keys.RightControl);
        bool shift = keyboard.IsKeyDown(Keys.LeftShift) || keyboard.IsKeyDown(Keys.RightShift);
        _pcmStreamer.Update();

        int viewportWidth = GraphicsDevice.Viewport.Width;
        int viewportHeight = GraphicsDevice.Viewport.Height;
        RefreshWorkspaceUi(viewportWidth, viewportHeight);

        bool menuConsumed = _choiceMenus.HandleInput(
            mouse,
            _previousMouse,
            keyboard,
            _previousKeyboard,
            viewportWidth,
            viewportHeight);

        if (!menuConsumed)
        {
            GumUI.Update(gameTime);

            bool workbenchInputConsumed = _mode switch
            {
                WorkspaceMode.Orchestration => _orchestrationWorkspace.HandleInput(mouse, _previousMouse, keyboard, _previousKeyboard),
                WorkspaceMode.Reference => _referenceWorkspace.HandleInput(mouse, _previousMouse, keyboard, _previousKeyboard),
                _ => false
            };

            if (workbenchInputConsumed)
            {
                RebuildButtons();
            }
            else if (Pressed(keyboard, Keys.Escape))
            {
                Exit();
            }
            else if (Pressed(keyboard, Keys.F1))
            {
                SwitchWorkspace(WorkspaceMode.Composer);
            }
            else if (Pressed(keyboard, Keys.F2))
            {
                SwitchWorkspace(WorkspaceMode.Laboratory);
            }
            else if (Pressed(keyboard, Keys.F3))
            {
                SwitchWorkspace(WorkspaceMode.Studio);
            }
            else if (Pressed(keyboard, Keys.F4))
            {
                SwitchWorkspace(WorkspaceMode.StylePacks);
            }
            else if (Pressed(keyboard, Keys.F5))
            {
                SwitchWorkspace(WorkspaceMode.Advanced);
            }
            else if (Pressed(keyboard, Keys.F6))
            {
                SwitchWorkspace(WorkspaceMode.Orchestration);
            }
            else if (Pressed(keyboard, Keys.F7))
            {
                SwitchWorkspace(WorkspaceMode.Reference);
            }
            else if (Pressed(keyboard, Keys.Space))
            {
                TogglePlayback();
            }
            else if (Pressed(keyboard, Keys.F9))
            {
                RenderWav();
            }
            else if (control && Pressed(keyboard, Keys.S))
            {
                SaveProject();
            }
            else if (control && Pressed(keyboard, Keys.O))
            {
                LoadProject();
            }
            else if (control && Pressed(keyboard, Keys.E))
            {
                ExportMidi();
            }
            else if (control && Pressed(keyboard, Keys.Z))
            {
                Undo();
            }
            else if (control && Pressed(keyboard, Keys.Y))
            {
                Redo();
            }
            else if (_mode is WorkspaceMode.Composer or WorkspaceMode.Laboratory && Pressed(keyboard, Keys.OemOpenBrackets))
            {
                _seed = _seed == 0 ? ulong.MaxValue : _seed - 1;
                GenerateCurrent();
            }
            else if (_mode is WorkspaceMode.Composer or WorkspaceMode.Laboratory && Pressed(keyboard, Keys.OemCloseBrackets))
            {
                _seed = _seed == ulong.MaxValue ? 0 : _seed + 1;
                GenerateCurrent();
            }
            else if (_mode == WorkspaceMode.Composer)
            {
                HandleComposerKeys(keyboard, shift);
            }
            else if (_mode == WorkspaceMode.Laboratory)
            {
                HandleLaboratoryKeys(keyboard, shift);
            }
            else if (_mode == WorkspaceMode.Studio)
            {
                HandleStudioKeys(keyboard);
            }

            if (!workbenchInputConsumed)
            {
                RebuildButtons();
                HandleMouseInput(mouse);
            }
        }

        RefreshWorkspaceUi(viewportWidth, viewportHeight);
        _previousKeyboard = keyboard;
        _previousMouse = mouse;
        base.Update(gameTime);
    }

    private void RefreshWorkspaceUi(int viewportWidth, int viewportHeight)
    {
        _topWorkspace.Update(_project, ToTopWorkspaceMode(_mode), _selectedRoleIndex, _selectedVoiceIndex);
        _topWorkspace.Relayout(viewportWidth);

        if (_mode == WorkspaceMode.Composer)
        {
            _composerWorkspace.Relayout(viewportWidth, viewportHeight);
            _composerWorkspace.Update(_project, _selectedRoleIndex);
        }
        else if (_mode == WorkspaceMode.Laboratory)
        {
            _labWorkspace.Relayout(viewportWidth, viewportHeight);
            _labWorkspace.Update(_project, _selectedVoiceIndex, _selectedLabParameterIndex);
        }
        else if (_mode == WorkspaceMode.Studio)
        {
            _studioWorkspace.Relayout(viewportWidth, viewportHeight);
            _studioWorkspace.Update(
                _project,
                _studioSelectedTrackIndex,
                _soundFonts,
                _audioEngine.GetDiagnostics(),
                _pcmStreamer.PendingBufferCount,
                _status);
        }
        else if (_mode == WorkspaceMode.StylePacks)
        {
            _stylePackWorkspace.Relayout(viewportWidth, viewportHeight, _topWorkspace.BodyTop);
            _stylePackWorkspace.Update();
        }
        else if (_mode == WorkspaceMode.Advanced)
        {
            _advancedWorkspace.Relayout(viewportWidth, viewportHeight, _topWorkspace.BodyTop);
            _advancedWorkspace.Update(_project);
        }
        else if (_mode == WorkspaceMode.Orchestration)
        {
            _orchestrationWorkspace.Relayout(viewportWidth, viewportHeight, _topWorkspace.BodyTop);
            _orchestrationWorkspace.Update(_project);
        }
        else
        {
            _referenceWorkspace.Relayout(viewportWidth, viewportHeight, _topWorkspace.BodyTop);
            _referenceWorkspace.Update(_project);
        }
    }

    protected override void Draw(GameTime gameTime)
    {
        GraphicsDevice.Clear(new Color(10, 12, 18));
        int width = GraphicsDevice.Viewport.Width;
        int height = GraphicsDevice.Viewport.Height;
        RebuildButtons();

        _spriteBatch.Begin(
            samplerState: SamplerState.PointClamp,
            blendState: Microsoft.Xna.Framework.Graphics.BlendState.AlphaBlend);
        DrawRect(new Rectangle(0, 0, width, 48), new Color(23, 29, 42));
        _font.DrawString(_spriteBatch, "PLAYROMA MUSIC", new Vector2(16, 14), new Color(230, 237, 248), 3);
        string modeTitle = _mode switch
        {
            WorkspaceMode.Composer => "COMPOSER",
            WorkspaceMode.Laboratory => "GENERATION LAB",
            WorkspaceMode.Studio => "STUDIO",
            WorkspaceMode.StylePacks => "STYLE PACKS",
            WorkspaceMode.Advanced => "ADVANCED COMPOSITION",
            WorkspaceMode.Orchestration => "ORCHESTRATION",
            _ => "REFERENCE MIDI"
        };
        _font.DrawString(_spriteBatch, modeTitle, new Vector2(Math.Max(0, width - 218), 18), new Color(110, 205, 255), 2);

        int bodyTop = _topWorkspace.BodyTop;
        int bodyBottom = height - 36;
        Rectangle left = new(12, bodyTop, 300, Math.Max(220, bodyBottom - bodyTop));
        Rectangle right = new(Math.Max(900, width - 362), bodyTop, 350, Math.Max(220, bodyBottom - bodyTop));
        Rectangle center = new(324, bodyTop, Math.Max(300, right.X - 336), Math.Max(220, bodyBottom - bodyTop));

        if (_mode == WorkspaceMode.Composer)
        {
            DrawComposer(left, center, right);
        }
        else if (_mode == WorkspaceMode.Laboratory)
        {
            DrawLaboratory(left, center, right);
        }
        else if (_mode == WorkspaceMode.Studio)
        {
            DrawStudio(width, height);
        }
        else if (_mode == WorkspaceMode.StylePacks)
        {
            Rectangle workbenchBounds = new(12, bodyTop, width - 24, Math.Max(260, bodyBottom - bodyTop));
            _stylePackWorkspace.Draw(_spriteBatch, _pixel, _font, workbenchBounds);
            _pianoRollBounds = Rectangle.Empty;
        }
        else if (_mode == WorkspaceMode.Advanced)
        {
            Rectangle workbenchBounds = new(12, bodyTop, width - 24, Math.Max(260, bodyBottom - bodyTop));
            _advancedWorkspace.Draw(_spriteBatch, _pixel, _font, workbenchBounds);
            _pianoRollBounds = Rectangle.Empty;
        }
        else if (_mode == WorkspaceMode.Orchestration)
        {
            Rectangle workbenchBounds = new(12, bodyTop, width - 24, Math.Max(260, bodyBottom - bodyTop));
            _orchestrationWorkspace.Draw(_spriteBatch, _pixel, _font, workbenchBounds);
            _pianoRollBounds = Rectangle.Empty;
        }
        else
        {
            Rectangle workbenchBounds = new(12, bodyTop, width - 24, Math.Max(260, bodyBottom - bodyTop));
            _referenceWorkspace.Draw(_spriteBatch, _pixel, _font, workbenchBounds);
            _pianoRollBounds = Rectangle.Empty;
        }

        DrawToolbar();
        DrawRect(new Rectangle(0, height - 32, width, 32), new Color(23, 29, 42));
        _font.DrawString(_spriteBatch, Truncate(_status, 125), new Vector2(12, height - 23), new Color(187, 199, 219), 1, 125);
        string hint = _mode switch
        {
            WorkspaceMode.Composer => "CLICK INSPECTOR TO EDIT  PIANO: LEFT ADD/DRAG  RIGHT DELETE  WHEEL VELOCITY",
            WorkspaceMode.Laboratory => "MENUS: WHEEL/ARROWS/PAGE/DRAG BAR  PIANO: LEFT ADD/DRAG  RIGHT DELETE",
            WorkspaceMode.Studio => "CLICK A CLIP TO AUDITION  CLICK A MIXER STRIP TO SELECT  SPACE PLAY  A AUDITION  M MUTE  S SOLO",
            WorkspaceMode.StylePacks => "F4 STYLE PACKS  SELECT A JSON PACK, INSPECT IT, APPLY IT OR BUILD A HYBRID",
            WorkspaceMode.Advanced => "F5 ADVANCED  RE-RUN GLOBAL SEARCH, INSPECT TENSION/ARRANGEMENT/MOTIFS, RELOAD EXTENSIONS",
            WorkspaceMode.Orchestration => "F6 ORCHESTRATION  WHEEL/SCROLL BARS/PAGE KEYS MOVE PANELS  NEW UNIVERSE, LOCAL DICE, SF2 CATALOG",
            _ => "F7 REFERENCE MIDI  WHEEL/SCROLL BARS/PAGE KEYS MOVE PANELS  ANALYZE, EDIT BLUEPRINT, GENERATE DESCENDANTS"
        };
        _font.DrawString(_spriteBatch, hint, new Vector2(Math.Max(520, width - 820), height - 23), new Color(111, 126, 151), 1, 115);
        _spriteBatch.End();
        GumUI.Draw();
        _spriteBatch.Begin(
            samplerState: SamplerState.PointClamp,
            blendState: Microsoft.Xna.Framework.Graphics.BlendState.AlphaBlend);
        MouseState menuMouse = Mouse.GetState();
        _choiceMenus.Draw(
            _spriteBatch,
            _pixel,
            _font,
            width,
            height,
            new Point(menuMouse.X, menuMouse.Y));
        _spriteBatch.End();

        base.Draw(gameTime);
    }

    private void DrawStudio(int width, int height)
    {
        int inspectorLeft = _studioWorkspace.InspectorLeft(width);
        int top = _studioWorkspace.ContentTop;
        int availableHeight = Math.Max(330, height - top - 44);
        int timelineHeight = Math.Max(205, (int)(availableHeight * 0.58));
        _studioTimelineBounds = new Rectangle(12, top, Math.Max(500, inspectorLeft - 28), timelineHeight);
        _studioMixerBounds = new Rectangle(12, _studioTimelineBounds.Bottom + 8, _studioTimelineBounds.Width, Math.Max(118, availableHeight - timelineHeight - 8));

        DrawRect(new Rectangle(inspectorLeft - 8, 94, Math.Max(328, width - inspectorLeft + 2), Math.Max(200, height - 130)), new Color(18, 22, 30));
        DrawBorder(new Rectangle(inspectorLeft - 8, 94, Math.Max(328, width - inspectorLeft + 2), Math.Max(200, height - 130)), new Color(61, 72, 91));
        _font.DrawString(_spriteBatch, "REAL-TIME STUDIO", new Vector2(18, top - 17), new Color(110, 205, 255), 1);
        _font.DrawString(_spriteBatch, Truncate(_project.Title, 72), new Vector2(150, top - 17), new Color(218, 226, 239), 1, 72);

        AudioEngineDiagnostics diagnostics = _audioEngine.GetDiagnostics();
        TempoTimeline tempo = new(_project.Song, _project.Audio.SampleRate);
        long playheadTick = tempo.SampleToTick(diagnostics.PositionSamples);
        _studioSelectedTrackIndex = Math.Clamp(_studioSelectedTrackIndex, 0, Math.Max(0, _project.Song.Tracks.Count - 1));
        _timeline.Draw(_spriteBatch, _studioTimelineBounds, _project, _studioSelectedTrackIndex, playheadTick);
        _mixer.Draw(_spriteBatch, _studioMixerBounds, _project, _studioSelectedTrackIndex, diagnostics.PeakLevel);
        _pianoRollBounds = Rectangle.Empty;
        _pianoRollTrack = null;
    }

    private void HandleComposerKeys(KeyboardState keyboard, bool shift)
    {
        if (Pressed(keyboard, Keys.G))
        {
            GenerateCurrent();
        }
        else if (Pressed(keyboard, Keys.R))
        {
            if (shift) RegenerateComposerUnlocked(); else RegenerateSelectedRole();
        }
        else if (Pressed(keyboard, Keys.L))
        {
            ToggleRoleLock();
        }
        else if (Pressed(keyboard, Keys.P))
        {
            CycleStyle();
        }
        else if (Pressed(keyboard, Keys.F))
        {
            RegenerateForm();
        }
        else if (Pressed(keyboard, Keys.M))
        {
            RegenerateMotif();
        }
        else if (Pressed(keyboard, Keys.T))
        {
            CycleRoleRhythm();
        }
        else if (Pressed(keyboard, Keys.D))
        {
            CycleRoleDensity();
        }
        else if (Pressed(keyboard, Keys.C))
        {
            CycleCandidateCount();
        }
    }

    private void HandleLaboratoryKeys(KeyboardState keyboard, bool shift)
    {
        if (Pressed(keyboard, Keys.G))
        {
            GenerateCurrent();
        }
        else if (Pressed(keyboard, Keys.R))
        {
            if (shift) RegenerateLabUnlocked(); else RegenerateSelectedVoice();
        }
        else if (Pressed(keyboard, Keys.L))
        {
            ToggleVoiceLock();
        }
        else if (Pressed(keyboard, Keys.P))
        {
            CycleLabPreset();
        }
        else if (Pressed(keyboard, Keys.A))
        {
            CycleAlgorithm();
        }
        else if (Pressed(keyboard, Keys.M))
        {
            CycleParameterPreset();
        }
        else if (Pressed(keyboard, Keys.T))
        {
            CyclePitchTransform();
        }
        else if (Pressed(keyboard, Keys.C))
        {
            ToggleControlMapping();
        }
    }

    private void HandleStudioKeys(KeyboardState keyboard)
    {
        if (Pressed(keyboard, Keys.Left))
        {
            SelectStudioTrack(_studioSelectedTrackIndex - 1);
        }
        else if (Pressed(keyboard, Keys.Right))
        {
            SelectStudioTrack(_studioSelectedTrackIndex + 1);
        }
        else if (Pressed(keyboard, Keys.A))
        {
            AuditionSelectedClip();
        }
        else if (Pressed(keyboard, Keys.M))
        {
            SongTrack? track = SelectedStudioTrack;
            if (track is not null) SetSelectedTrackMute(!track.Muted);
        }
        else if (Pressed(keyboard, Keys.S))
        {
            SongTrack? track = SelectedStudioTrack;
            if (track is not null) SetSelectedTrackSolo(!track.Solo);
        }
        else if (Pressed(keyboard, Keys.Up))
        {
            SongTrack? track = SelectedStudioTrack;
            if (track is not null) SetSelectedTrackVolume(track.Volume + 0.05);
        }
        else if (Pressed(keyboard, Keys.Down))
        {
            SongTrack? track = SelectedStudioTrack;
            if (track is not null) SetSelectedTrackVolume(track.Volume - 0.05);
        }
    }

    private void HandleMouseInput(MouseState mouse)
    {
        Point point = new(mouse.X, mouse.Y);
        bool leftPressed = mouse.LeftButton == ButtonState.Pressed && _previousMouse.LeftButton == ButtonState.Released;
        bool leftReleased = mouse.LeftButton == ButtonState.Released && _previousMouse.LeftButton == ButtonState.Pressed;
        bool rightPressed = mouse.RightButton == ButtonState.Pressed && _previousMouse.RightButton == ButtonState.Released;

        if (leftPressed)
        {
            UiButton? button = _buttons.FirstOrDefault(item => item.Bounds.Contains(point) && item.IsEnabled);
            if (button is not null)
            {
                button.Click();
                return;
            }

            if (_mode == WorkspaceMode.Studio)
            {
                HandleStudioClick(point);
            }
            else if (_mode is WorkspaceMode.Composer or WorkspaceMode.Laboratory && !SelectItemAt(point))
            {
                BeginPianoEdit(point);
            }
        }

        if (_mode is WorkspaceMode.Composer or WorkspaceMode.Laboratory)
        {
            if (mouse.LeftButton == ButtonState.Pressed && _draggedNote is not null && _draggedClip is not null)
            {
                UpdatePianoDrag(point);
            }

            if (leftReleased && _draggedNote is not null && _draggedClip is not null)
            {
                FinishPianoEdit();
            }

            if (rightPressed)
            {
                DeletePianoNote(point);
            }

            int wheelDelta = mouse.ScrollWheelValue - _previousMouse.ScrollWheelValue;
            if (wheelDelta != 0 && _pianoRollBounds.Contains(point))
            {
                AdjustSelectedNote(wheelDelta);
            }
        }
    }

    private void HandleStudioClick(Point point)
    {
        if (_project.Song.Tracks.Count == 0)
        {
            return;
        }

        if (_studioTimelineBounds.Contains(point))
        {
            const int labelWidth = 150;
            const int headerHeight = 50;
            Rectangle content = new(
                _studioTimelineBounds.X + labelWidth,
                _studioTimelineBounds.Y + headerHeight,
                _studioTimelineBounds.Width - labelWidth - 8,
                _studioTimelineBounds.Height - headerHeight - 8);
            if (point.X >= content.X && point.Y < content.Y)
            {
                SeekNormalized(Math.Clamp((point.X - content.X) / (double)Math.Max(1, content.Width), 0.0, 1.0));
                return;
            }

            if (point.Y >= content.Y)
            {
                int rowHeight = Math.Max(30, content.Height / Math.Max(1, _project.Song.Tracks.Count));
                int index = Math.Clamp((point.Y - content.Y) / Math.Max(1, rowHeight), 0, _project.Song.Tracks.Count - 1);
                SelectStudioTrack(index);

                if (point.X >= content.X)
                {
                    long length = Math.Max(1, _project.Song.LengthTicks);
                    long tick = (long)Math.Round(Math.Clamp((point.X - content.X) / (double)Math.Max(1, content.Width), 0.0, 1.0) * length);
                    SongTrack track = _project.Song.Tracks[index];
                    SongClip? clip = track.Clips.FirstOrDefault(item => tick >= item.StartTick && tick < item.EndTick);
                    if (clip is not null)
                    {
                        RefreshRealtimeAudio(preservePosition: false, auditionTick: clip.StartTick);
                        _status = $"AUDITIONING {track.Name.ToUpperInvariant()} / {clip.Name.ToUpperInvariant()}";
                    }
                }
            }
            return;
        }

        if (_studioMixerBounds.Contains(point))
        {
            int trackCount = Math.Max(1, _project.Song.Tracks.Count);
            int stripWidth = Math.Clamp((_studioMixerBounds.Width - 24) / (trackCount + 1), 74, 130);
            int stripStart = _studioMixerBounds.X + 12;
            if (point.X < stripStart)
            {
                return;
            }
            int index = (point.X - stripStart) / Math.Max(1, stripWidth);
            if (index >= 0 && index < _project.Song.Tracks.Count)
            {
                SelectStudioTrack(index);
            }
        }
    }

    private void BeginPianoEdit(Point point)
    {
        SongTrack? track = _pianoRollTrack;
        if (track is null || !_pianoRollBounds.Contains(point))
        {
            return;
        }

        if (PianoRollInteraction.TryHitNote(_pianoRollBounds, _project, track, point, out PianoRollNoteHit hit))
        {
            _history.Capture(_project, "Move piano-roll note");
            _selectedNoteId = hit.Note.Id;
            _draggedClip = hit.Clip;
            _draggedNote = hit.Note;
            if (PianoRollInteraction.TryMapPoint(_pianoRollBounds, _project, track, point, out long mappedTick, out int mappedPitch))
            {
                _dragTickOffset = hit.Clip.StartTick + hit.Note.StartTick - mappedTick;
                _dragPitchOffset = hit.Note.Pitch - mappedPitch;
            }
            _status = $"SELECTED NOTE {hit.Note.Pitch} VELOCITY {hit.Note.Velocity}; DRAG TO MOVE";
            return;
        }

        if (!PianoRollInteraction.TryMapPoint(_pianoRollBounds, _project, track, point, out long absoluteTick, out int pitch))
        {
            return;
        }

        SongClip? clip = PianoRollInteraction.FindClipAtTick(track, absoluteTick);
        if (clip is null)
        {
            return;
        }

        _history.Capture(_project, "Add piano-roll note");
        long snap = Math.Max(1, _project.Song.TicksPerQuarterNote / 2L);
        NoteEvent note = new()
        {
            Id = "manual-" + Guid.NewGuid().ToString("N"),
            Pitch = pitch,
            StartTick = Math.Clamp(absoluteTick - clip.StartTick, 0, Math.Max(0, clip.LengthTicks - 1)),
            DurationTicks = Math.Min(snap, Math.Max(1, clip.LengthTicks - Math.Max(0, absoluteTick - clip.StartTick))),
            Velocity = 88
        };
        clip.Notes.Add(note);
        clip.Notes = clip.Notes.OrderBy(item => item.StartTick).ThenBy(item => item.Pitch).ToList();
        _selectedNoteId = note.Id;
        _draggedClip = clip;
        _draggedNote = note;
        _dragTickOffset = 0;
        _dragPitchOffset = 0;
        _status = $"ADDED NOTE {pitch}; DRAG TO POSITION, RIGHT-CLICK TO DELETE";
    }

    private void UpdatePianoDrag(Point point)
    {
        SongTrack? track = _pianoRollTrack;
        if (track is null || _draggedClip is null || _draggedNote is null)
        {
            return;
        }

        if (!PianoRollInteraction.TryMapPoint(_pianoRollBounds, _project, track, point, out long mappedTick, out int mappedPitch))
        {
            return;
        }

        long absoluteTick = Math.Clamp(
            mappedTick + _dragTickOffset,
            _draggedClip.StartTick,
            Math.Max(_draggedClip.StartTick, _draggedClip.EndTick - Math.Max(1, _draggedNote.DurationTicks)));
        _draggedNote.StartTick = absoluteTick - _draggedClip.StartTick;
        _draggedNote.Pitch = Math.Clamp(mappedPitch + _dragPitchOffset, 0, 127);
        _status = $"EDITING NOTE {_draggedNote.Pitch} AT TICK {absoluteTick}";
    }

    private void FinishPianoEdit()
    {
        if (_draggedClip is null || _draggedNote is null || _pianoRollTrack is null)
        {
            _draggedClip = null;
            _draggedNote = null;
            return;
        }

        long auditionTick = _draggedClip.StartTick + _draggedNote.StartTick;
        _draggedClip.Notes = _draggedClip.Notes.OrderBy(item => item.StartTick).ThenBy(item => item.Pitch).ToList();
        RefreshRealtimeAudio(preservePosition: false, auditionTick: auditionTick);
        _status = $"NOTE EDIT APPLIED AND AUDITIONED: PITCH {_draggedNote.Pitch}, VELOCITY {_draggedNote.Velocity}";
        _draggedClip = null;
        _draggedNote = null;
    }

    private void DeletePianoNote(Point point)
    {
        SongTrack? track = _pianoRollTrack;
        if (track is null || !PianoRollInteraction.TryHitNote(_pianoRollBounds, _project, track, point, out PianoRollNoteHit hit))
        {
            return;
        }

        _history.Capture(_project, "Delete piano-roll note");
        long auditionTick = hit.Clip.StartTick + hit.Note.StartTick;
        hit.Clip.Notes.Remove(hit.Note);
        if (string.Equals(_selectedNoteId, hit.Note.Id, StringComparison.Ordinal))
        {
            _selectedNoteId = null;
        }
        RefreshRealtimeAudio(preservePosition: false, auditionTick: auditionTick);
        _status = "DELETED NOTE AND REFRESHED LIVE PLAYBACK";
    }

    private void AdjustSelectedNote(int wheelDelta)
    {
        if (_pianoRollTrack is null || string.IsNullOrWhiteSpace(_selectedNoteId))
        {
            return;
        }

        foreach (SongClip clip in _pianoRollTrack.Clips)
        {
            NoteEvent? note = clip.Notes.FirstOrDefault(item => string.Equals(item.Id, _selectedNoteId, StringComparison.Ordinal));
            if (note is null)
            {
                continue;
            }

            _history.Capture(_project, "Change note velocity");
            note.Velocity = Math.Clamp(note.Velocity + (wheelDelta > 0 ? 5 : -5), 1, 127);
            RefreshRealtimeAudio(preservePosition: false, auditionTick: clip.StartTick + note.StartTick);
            _status = $"NOTE VELOCITY {note.Velocity}";
            return;
        }
    }

    private void DrawComposer(Rectangle left, Rectangle center, Rectangle right)
    {
        DrawComposerProjectPanel(left);
        CompositionRoleSettings role = SelectedRole;
        SongTrack? track = StructuredCompositionService.GetTrack(_project, role.Id);
        int formHeight = Math.Clamp(center.Height / 3, 190, 270);
        _formHarmony.Draw(_spriteBatch, new Rectangle(center.X, center.Y, center.Width, formHeight), _project);
        _pianoRollBounds = new Rectangle(center.X, center.Y + formHeight + 8, center.Width, center.Height - formHeight - 8);
        _pianoRollTrack = track;
        if (track is not null)
        {
            _pianoRoll.Draw(_spriteBatch, _pianoRollBounds, _project, track, _selectedNoteId);
        }
        else
        {
            DrawUnavailablePianoRoll(_pianoRollBounds, "ROLE DISABLED - CLICK ENABLE TO RESTORE ITS GENERATED TRACK");
        }
        DrawComposerInspector(right, role, track);
    }

    private void DrawLaboratory(Rectangle left, Rectangle center, Rectangle right)
    {
        DrawLabProjectPanel(left);
        AlgorithmVoiceDefinition voice = SelectedVoice;
        SongTrack? track = LabGenerationService.GetTrack(_project, voice.Id);
        int visualHeight = Math.Clamp(center.Height / 3, 190, 270);
        if (_preview is not null)
        {
            _algorithmVisualizer.Draw(_spriteBatch, new Rectangle(center.X, center.Y, center.Width, visualHeight), _preview);
        }
        _pianoRollBounds = new Rectangle(center.X, center.Y + visualHeight + 8, center.Width, center.Height - visualHeight - 8);
        _pianoRollTrack = track;
        if (track is not null)
        {
            _pianoRoll.Draw(_spriteBatch, _pianoRollBounds, _project, track, _selectedNoteId);
        }
        else
        {
            DrawUnavailablePianoRoll(_pianoRollBounds, "VOICE DISABLED - CLICK ENABLE TO RESTORE ITS GENERATED TRACK");
        }
        DrawLabInspector(right, voice, track);
    }

    private CompositionRoleSettings SelectedRole
    {
        get
        {
            _selectedRoleIndex = Math.Clamp(_selectedRoleIndex, 0, _project.StructuredComposition.Roles.Count - 1);
            return _project.StructuredComposition.Roles[_selectedRoleIndex];
        }
    }

    private SongTrack SelectedComposerTrack =>
        StructuredCompositionService.GetTrack(_project, SelectedRole.Id) ?? _project.Song.Tracks.First();

    private AlgorithmVoiceDefinition SelectedVoice
    {
        get
        {
            _selectedVoiceIndex = Math.Clamp(_selectedVoiceIndex, 0, _project.GenerationLab.Voices.Count - 1);
            return _project.GenerationLab.Voices[_selectedVoiceIndex];
        }
    }

    private SongTrack SelectedLabTrack =>
        LabGenerationService.GetTrack(_project, SelectedVoice.Id) ?? _project.Song.Tracks.First();

    private void DrawToolbar()
    {
        foreach (UiButton button in _buttons)
        {
            bool hover = button.Bounds.Contains(new Point(Mouse.GetState().X, Mouse.GetState().Y));
            Color fill = !button.IsEnabled ? new Color(39, 43, 52) : hover ? new Color(64, 101, 135) : new Color(45, 57, 76);
            DrawRect(button.Bounds, fill);
            DrawBorder(button.Bounds, button.IsEnabled ? new Color(88, 111, 145) : new Color(58, 61, 68));
            Point size = _font.Measure(button.Label, 1);
            Vector2 position = new(button.Bounds.X + ((button.Bounds.Width - size.X) / 2), button.Bounds.Y + ((button.Bounds.Height - size.Y) / 2));
            _font.DrawString(_spriteBatch, button.Label, position, button.IsEnabled ? new Color(223, 230, 240) : new Color(98, 103, 112), 1);
        }
    }

    private void DrawComposerProjectPanel(Rectangle bounds)
    {
        Panel(bounds, "STRUCTURED COMPOSER");
        int x = bounds.X + 12;
        int y = bounds.Y + 40;
        Line(Truncate(_project.Title, 35), new Color(232, 236, 244));
        Line($"STYLE: {_project.StructuredComposition.ActiveStyleId}", new Color(173, 184, 203));
        Line($"SEED: {_project.MasterSeed}", new Color(173, 184, 203));
        Line($"KEY: {_project.Song.KeyRoot.ToDisplayName()} {_project.Song.Scale}", new Color(173, 184, 203));
        Line($"TEMPO: {_project.Song.TempoMap[0].BeatsPerMinute:0}  FORM: {_project.StructuredComposition.FormPlan.Count} SECTIONS", new Color(173, 184, 203));
        y += 8;
        _font.DrawString(_spriteBatch, "ROLES", new Vector2(x, y), new Color(110, 205, 255), 1);
        y += 20;
        for (int index = 0; index < _project.StructuredComposition.Roles.Count; index++)
        {
            CompositionRoleSettings role = _project.StructuredComposition.Roles[index];
            Rectangle row = new(bounds.X + 8, y - 5, bounds.Width - 16, 43);
            DrawRect(row, index == _selectedRoleIndex ? new Color(45, 63, 85) : new Color(27, 32, 43));
            DrawBorder(row, index == _selectedRoleIndex ? new Color(110, 205, 255) : new Color(57, 67, 86));
            _font.DrawString(_spriteBatch, $"{(role.Locked ? "[L]" : "[ ]")} {role.Name}", new Vector2(x, y + 1), new Color(225, 231, 241), 1);
            _font.DrawString(_spriteBatch, $"{role.Role}  {role.RhythmPatternId}  D{role.Density}  R{role.Revision}", new Vector2(x, y + 17), new Color(145, 157, 180), 1, 42);
            y += 48;
        }
        y += 6;
        _font.DrawString(_spriteBatch, "FORM", new Vector2(x, y), new Color(110, 205, 255), 1);
        y += 18;
        foreach (FormSectionPlan section in _project.StructuredComposition.FormPlan.Take(12))
        {
            _font.DrawString(_spriteBatch, $"{section.Symbol,-3} B{section.StartBar + 1,-3} {section.MotifTreatment}", new Vector2(x, y), new Color(150, 163, 185), 1, 44);
            y += 13;
        }

        void Line(string text, Color color)
        {
            _font.DrawString(_spriteBatch, text, new Vector2(x, y), color, 1, 44);
            y += 15;
        }
    }

    private void DrawLabProjectPanel(Rectangle bounds)
    {
        Panel(bounds, "GENERATION LAB");
        int x = bounds.X + 12;
        int y = bounds.Y + 40;
        _font.DrawString(_spriteBatch, Truncate(_project.Title, 35), new Vector2(x, y), new Color(232, 236, 244), 1);
        y += 17;
        _font.DrawString(_spriteBatch, $"PRESET: {_project.GenerationLab.ActivePresetId}", new Vector2(x, y), new Color(173, 184, 203), 1, 42);
        y += 15;
        _font.DrawString(_spriteBatch, $"SEED: {_project.MasterSeed}", new Vector2(x, y), new Color(173, 184, 203), 1);
        y += 25;
        _font.DrawString(_spriteBatch, "VOICES", new Vector2(x, y), new Color(110, 205, 255), 1);
        y += 20;
        for (int index = 0; index < _project.GenerationLab.Voices.Count; index++)
        {
            AlgorithmVoiceDefinition voice = _project.GenerationLab.Voices[index];
            Rectangle row = new(bounds.X + 8, y - 5, bounds.Width - 16, 50);
            DrawRect(row, index == _selectedVoiceIndex ? new Color(45, 63, 85) : new Color(27, 32, 43));
            DrawBorder(row, index == _selectedVoiceIndex ? new Color(110, 205, 255) : new Color(57, 67, 86));
            _font.DrawString(_spriteBatch, $"{(voice.Locked ? "[L]" : "[ ]")} {voice.Name}", new Vector2(x, y + 1), new Color(225, 231, 241), 1);
            _font.DrawString(_spriteBatch, $"{voice.Algorithm}  {voice.ParameterPresetId}  R{voice.Revision}", new Vector2(x, y + 18), new Color(145, 157, 180), 1, 42);
            y += 55;
        }
    }

    private void DrawComposerInspector(Rectangle bounds, CompositionRoleSettings role, SongTrack? track)
    {
        Panel(bounds, "COMPOSER EDITOR");
        DrawRect(
            new Rectangle(bounds.X + 8, bounds.Y + 214, bounds.Width - 16, bounds.Height - 222),
            new Color(17, 21, 29));
        DrawBorder(
            new Rectangle(bounds.X + 8, bounds.Y + 214, bounds.Width - 16, bounds.Height - 222),
            new Color(48, 61, 80));
    }

    private void DrawLabInspector(Rectangle bounds, AlgorithmVoiceDefinition voice, SongTrack? track)
    {
        Panel(bounds, "LAB EDITOR");
        if (_labWorkspace.IsGraphPage)
        {
            int graphTop = Math.Max(bounds.Y + 214, _labWorkspace.GraphTop);
            Rectangle graphBounds = new(
                bounds.X + 8,
                graphTop,
                bounds.Width - 16,
                Math.Max(180, bounds.Bottom - graphTop - 44));
            _graphRenderer.Draw(_spriteBatch, graphBounds, voice.Graph);
            _font.DrawString(
                _spriteBatch,
                "Choose another inspector page above to edit the source, mappings, instrument or controller.",
                new Vector2(bounds.X + 12, bounds.Bottom - 28),
                new Color(151, 166, 190),
                1,
                48);
        }
        else
        {
            DrawRect(
                new Rectangle(bounds.X + 8, bounds.Y + 214, bounds.Width - 16, bounds.Height - 222),
                new Color(17, 21, 29));
            DrawBorder(
                new Rectangle(bounds.X + 8, bounds.Y + 214, bounds.Width - 16, bounds.Height - 222),
                new Color(48, 61, 80));
        }
    }

    private void DrawUnavailablePianoRoll(Rectangle bounds, string message)
    {
        DrawRect(bounds, new Color(17, 21, 29));
        DrawBorder(bounds, new Color(61, 72, 91));
        _font.DrawString(_spriteBatch, "PIANO ROLL", new Vector2(bounds.X + 12, bounds.Y + 12), new Color(110, 205, 255), 1);
        _font.DrawString(_spriteBatch, message, new Vector2(bounds.X + 12, bounds.Y + 38), new Color(255, 199, 95), 1, 72);
    }

    private void Panel(Rectangle bounds, string title)
    {
        DrawRect(bounds, new Color(20, 24, 33));
        DrawBorder(bounds, new Color(72, 82, 103));
        _font.DrawString(_spriteBatch, title, new Vector2(bounds.X + 12, bounds.Y + 12), new Color(110, 205, 255), 2);
    }

    private void RebuildButtons()
    {
        List<UiButton> buttons = new();
        buttons.AddRange(_topWorkspace.BuildButtons());
        if (_mode == WorkspaceMode.Composer)
        {
            buttons.AddRange(_composerWorkspace.BuildButtons());
        }
        else if (_mode == WorkspaceMode.Laboratory)
        {
            buttons.AddRange(_labWorkspace.BuildButtons());
        }
        else if (_mode == WorkspaceMode.Studio)
        {
            buttons.AddRange(_studioWorkspace.BuildButtons());
        }
        else if (_mode == WorkspaceMode.StylePacks)
        {
            buttons.AddRange(_stylePackWorkspace.BuildButtons());
        }
        else if (_mode == WorkspaceMode.Advanced)
        {
            buttons.AddRange(_advancedWorkspace.BuildButtons());
        }
        else if (_mode == WorkspaceMode.Orchestration)
        {
            buttons.AddRange(_orchestrationWorkspace.BuildButtons());
        }
        else
        {
            buttons.AddRange(_referenceWorkspace.BuildButtons());
        }
        _buttons = buttons;
    }

    private bool SelectItemAt(Point point)
    {
        int panelTop = _topWorkspace.BodyTop;
        if (point.X < 12 || point.X > 312 || point.Y < panelTop)
        {
            return false;
        }

        if (_mode == WorkspaceMode.Composer)
        {
            int y = panelTop + 40 + (5 * 15) + 8 + 20 - 5;
            for (int index = 0; index < _project.StructuredComposition.Roles.Count; index++)
            {
                if (new Rectangle(20, y, 284, 43).Contains(point))
                {
                    _selectedRoleIndex = index;
                    _selectedNoteId = null;
                    _status = $"SELECTED {_project.StructuredComposition.Roles[index].Name.ToUpperInvariant()}; USE THE CLICKABLE INSPECTOR TO EDIT IT";
                    return true;
                }
                y += 48;
            }
        }
        else if (_mode == WorkspaceMode.Laboratory)
        {
            int y = panelTop + 40 + 17 + 15 + 25 + 20 - 5;
            for (int index = 0; index < _project.GenerationLab.Voices.Count; index++)
            {
                if (new Rectangle(20, y, 284, 50).Contains(point))
                {
                    _selectedVoiceIndex = index;
                    _selectedLabParameterIndex = 0;
                    _selectedNoteId = null;
                    RefreshLabPreview();
                    _status = $"SELECTED {_project.GenerationLab.Voices[index].Name.ToUpperInvariant()}; EDIT ALGORITHM, MAPPERS AND PARAMETERS AT RIGHT";
                    return true;
                }
                y += 55;
            }
        }

        return false;
    }

    private void SwitchWorkspace(WorkspaceMode mode)
    {
        if (_mode == mode)
        {
            return;
        }

        _choiceMenus.Close();

        if (_mode == WorkspaceMode.Composer)
        {
            _composerProject = _project;
            _lastMusicalMode = WorkspaceMode.Composer;
        }
        else if (_mode == WorkspaceMode.Laboratory)
        {
            _labProject = _project;
            _lastMusicalMode = WorkspaceMode.Laboratory;
        }

        _mode = mode;
        if (mode == WorkspaceMode.Composer)
        {
            _project = _composerProject;
            _lastMusicalMode = WorkspaceMode.Composer;
        }
        else if (mode == WorkspaceMode.Laboratory)
        {
            _project = _labProject;
            _lastMusicalMode = WorkspaceMode.Laboratory;
            RefreshLabPreview();
        }
        else if (mode == WorkspaceMode.Studio)
        {
            _project = _lastMusicalMode == WorkspaceMode.Laboratory ? _labProject : _composerProject;
        }
        else
        {
            _project = _composerProject;
        }

        _seed = _project.MasterSeed;
        _studioSelectedTrackIndex = Math.Clamp(_studioSelectedTrackIndex, 0, Math.Max(0, _project.Song.Tracks.Count - 1));
        _studioWorkspace.SetVisible(mode == WorkspaceMode.Studio);
        _labWorkspace.SetVisible(mode == WorkspaceMode.Laboratory);
        _composerWorkspace.SetVisible(mode == WorkspaceMode.Composer);
        _stylePackWorkspace.SetVisible(mode == WorkspaceMode.StylePacks);
        _advancedWorkspace.SetVisible(mode == WorkspaceMode.Advanced);
        _orchestrationWorkspace.SetVisible(mode == WorkspaceMode.Orchestration);
        _referenceWorkspace.SetVisible(mode == WorkspaceMode.Reference);
        if (mode is not WorkspaceMode.StylePacks and not WorkspaceMode.Advanced and not WorkspaceMode.Orchestration and not WorkspaceMode.Reference)
        {
            RefreshRealtimeAudio(preservePosition: false);
        }
        _status = mode switch
        {
            WorkspaceMode.Composer => "STRUCTURED TONAL COMPOSER",
            WorkspaceMode.Laboratory => "FRACTMUS-STYLE GENERATION LABORATORY",
            WorkspaceMode.Studio => "REAL-TIME SYNTHESIS, TIMELINE, MIXER AND INSPECTOR",
            WorkspaceMode.StylePacks => "STYLE-PACK VALIDATION, INHERITANCE AND HYBRID COMPOSITION WORKBENCH",
            WorkspaceMode.Advanced => "ADVANCED COMPOSITION, EXTENSION API AND GLOBAL CONSTRAINT WORKBENCH",
            WorkspaceMode.Orchestration => "PROCEDURAL ORCHESTRATION, SOUNDFONT EXPLORATION AND TOTAL RANDOMIZATION WORKBENCH",
            _ => "REFERENCE MIDI ANALYSIS, EDITABLE MUSICAL BLUEPRINTS AND GENERATIVE DESCENDANTS"
        };
    }

    private void PreviousSeed()
    {
        _seed = _seed == 0 ? ulong.MaxValue : _seed - 1;
        GenerateCurrent();
    }

    private void NextSeed()
    {
        _seed = _seed == ulong.MaxValue ? 0 : _seed + 1;
        GenerateCurrent();
    }

    private void GenerateCurrent()
    {
        _history.Capture(_project, "Generate song");
        AudioProjectSettings audioSettings = CloneAudioSettings(_project.Audio);
        if (_mode == WorkspaceMode.Composer)
        {
            string style = _project.StructuredComposition.ActiveStyleId;
            _project = _project.StructuredComposition.HybridStyle.Enabled
                ? _composer.CreateHybridProject(_seed, _project.StructuredComposition.HybridStyle)
                : _composer.CreateProject(_seed, style);
            _project.Audio = CloneAudioSettings(audioSettings);
            _composerProject = _project;
            _selectedRoleIndex = Math.Clamp(_selectedRoleIndex, 0, _project.StructuredComposition.Roles.Count - 1);
            _status = _project.StructuredComposition.HybridStyle.Enabled
                ? $"GENERATED HYBRID SONG / SEED {_seed} / {string.Join(" + ", _project.StructuredComposition.ResolvedStylePackIds).ToUpperInvariant()}"
                : $"GENERATED STRUCTURED SONG / SEED {_seed} / {style.ToUpperInvariant()}";
        }
        else
        {
            string preset = _project.GenerationLab.ActivePresetId;
            _project = _labGenerator.CreateProject(_seed, preset);
            _project.Audio = CloneAudioSettings(audioSettings);
            _labProject = _project;
            _selectedVoiceIndex = Math.Clamp(_selectedVoiceIndex, 0, _project.GenerationLab.Voices.Count - 1);
            RefreshLabPreview();
            _status = $"GENERATED LAB SONG / SEED {_seed} / {preset.ToUpperInvariant()}";
        }

        RefreshRealtimeAudio(preservePosition: false, auditionTick: _project.Audio.AutoAuditionAfterEdit ? 0 : null);
    }

    private void CycleStyle()
    {
        _history.Capture(_project, "Change structured style");
        StructuredStyleDefinition next = StructuredStyleLibrary.GetNext(_project.StructuredComposition.ActiveStyleId);
        AudioProjectSettings audioSettings = CloneAudioSettings(_project.Audio);
        _project = _composer.ApplyStyle(_project, next.Id);
        _project.Audio = CloneAudioSettings(audioSettings);
        _composerProject = _project;
        _selectedRoleIndex = 0;
        _status = $"APPLIED STYLE {next.Name.ToUpperInvariant()}";
        AuditionCurrentSelection();
    }

    private void RegenerateForm()
    {
        _history.Capture(_project, "Regenerate form and harmony");
        _composer.RegenerateStructure(_project);
        _composerProject = _project;
        _status = $"REGENERATED FORM / HARMONY REVISION {_project.StructuredComposition.GenerationRevision}";
        AuditionCurrentSelection();
    }

    private void RegenerateMotif()
    {
        _history.Capture(_project, "Regenerate motif");
        _composer.RegenerateMotif(_project);
        _status = $"NEW MOTIF REVISION {_project.StructuredComposition.Motifs[0].Revision}";
        AuditionCurrentSelection();
    }

    private void RegenerateSelectedRole()
    {
        CompositionRoleSettings role = SelectedRole;
        if (role.Locked)
        {
            _status = "ROLE IS LOCKED";
            return;
        }
        _history.Capture(_project, "Regenerate selected role");
        _composer.RegenerateRole(_project, role.Id);
        _status = $"REGENERATED {role.Name.ToUpperInvariant()} REVISION {role.Revision}";
        AuditionTrack(SelectedComposerTrack);
    }

    private void RegenerateComposerUnlocked()
    {
        _history.Capture(_project, "Regenerate unlocked roles");
        int count = _project.StructuredComposition.Roles.Count(role => role.Enabled && !role.Locked);
        _composer.RegenerateUnlocked(_project);
        _status = $"REGENERATED {count} OPEN ROLES; LOCKED ROLES PRESERVED";
        AuditionCurrentSelection();
    }

    private void ToggleRoleLock()
    {
        _history.Capture(_project, "Toggle role lock");
        SelectedRole.Locked = !SelectedRole.Locked;
        _status = $"{SelectedRole.Name.ToUpperInvariant()} IS NOW {(SelectedRole.Locked ? "LOCKED" : "OPEN")}";
    }

    private void CycleRoleRhythm()
    {
        _history.Capture(_project, "Change role rhythm");
        CompositionRoleSettings role = SelectedRole;
        string[] ids = RhythmPatternLibrary.Ids.OrderBy(id => id, StringComparer.Ordinal).ToArray();
        int index = Array.FindIndex(ids, id => string.Equals(id, role.RhythmPatternId, StringComparison.OrdinalIgnoreCase));
        role.RhythmPatternId = ids[(Math.Max(0, index) + 1) % ids.Length];
        _composer.RegenerateRole(_project, role.Id, forceLocked: true);
        _status = $"{role.Name.ToUpperInvariant()} RHYTHM: {role.RhythmPatternId.ToUpperInvariant()}";
        AuditionTrack(SelectedComposerTrack);
    }

    private void CycleRoleDensity()
    {
        _history.Capture(_project, "Change role density");
        CompositionRoleSettings role = SelectedRole;
        role.Density = role.Density >= 100 ? 30 : Math.Min(100, role.Density + 10);
        _composer.RegenerateRole(_project, role.Id, forceLocked: true);
        _status = $"{role.Name.ToUpperInvariant()} DENSITY: {role.Density}%";
        AuditionTrack(SelectedComposerTrack);
    }

    private void CycleCandidateCount()
    {
        _history.Capture(_project, "Change candidate count");
        StructuredCompositionDocument composition = _project.StructuredComposition;
        composition.CandidateCount = composition.CandidateCount >= 24 ? 6 : composition.CandidateCount + 2;
        CompositionRoleSettings melody = composition.Roles.First(role => role.Role == TrackRole.Lead);
        _composer.RegenerateRole(_project, melody.Id, forceLocked: true);
        _status = $"MELODY CANDIDATES PER PHRASE: {composition.CandidateCount}";
        AuditionTrack(StructuredCompositionService.GetTrack(_project, melody.Id) ?? SelectedComposerTrack);
    }

    private void ToggleRoleEnabled()
    {
        CompositionRoleSettings role = SelectedRole;
        if (role.Enabled && _project.StructuredComposition.Roles.Count(item => item.Enabled) <= 1)
        {
            _status = "AT LEAST ONE COMPOSER ROLE MUST REMAIN ENABLED";
            return;
        }

        _history.Capture(_project, "Toggle role enabled");
        role.Enabled = !role.Enabled;
        _composer.RegenerateRole(_project, role.Id, forceLocked: true);
        _composerProject = _project;
        _selectedNoteId = null;
        RefreshRealtimeAudio(preservePosition: false, auditionTick: role.Enabled ? 0 : null);
        _status = $"{role.Name.ToUpperInvariant()} {(role.Enabled ? "ENABLED" : "DISABLED")}";
    }

    private void ChangeRoleProgram(int delta)
    {
        CompositionRoleSettings role = SelectedRole;
        _history.Capture(_project, "Change role MIDI program");
        role.GeneralMidiProgram = Math.Clamp(role.GeneralMidiProgram + delta, 0, 127);
        RegenerateAndAuditionRole(role, $"PROGRAM {role.GeneralMidiProgram}");
    }

    private void ChangeRoleChannel(int delta)
    {
        CompositionRoleSettings role = SelectedRole;
        _history.Capture(_project, "Change role MIDI channel");
        role.MidiChannel = Math.Clamp(role.MidiChannel + delta, 0, 15);
        RegenerateAndAuditionRole(role, $"CHANNEL {role.MidiChannel + 1}");
    }

    private void ShiftRoleRange(int semitones)
    {
        CompositionRoleSettings role = SelectedRole;
        int nextMinimum = Math.Clamp(role.MinimumPitch + semitones, 0, 126);
        int nextMaximum = Math.Clamp(role.MaximumPitch + semitones, nextMinimum + 1, 127);
        if (nextMaximum - nextMinimum != role.MaximumPitch - role.MinimumPitch)
        {
            nextMinimum = Math.Max(0, nextMaximum - (role.MaximumPitch - role.MinimumPitch));
        }

        _history.Capture(_project, "Shift role pitch range");
        role.MinimumPitch = nextMinimum;
        role.MaximumPitch = nextMaximum;
        RegenerateAndAuditionRole(role, $"RANGE {role.MinimumPitch}-{role.MaximumPitch}");
    }

    private void CycleRoleRhythmBackward()
    {
        _history.Capture(_project, "Change role rhythm backward");
        CompositionRoleSettings role = SelectedRole;
        string[] ids = RhythmPatternLibrary.Ids.OrderBy(id => id, StringComparer.Ordinal).ToArray();
        int index = Array.FindIndex(ids, id => string.Equals(id, role.RhythmPatternId, StringComparison.OrdinalIgnoreCase));
        role.RhythmPatternId = ids[(Math.Max(0, index) - 1 + ids.Length) % ids.Length];
        RegenerateAndAuditionRole(role, $"RHYTHM {role.RhythmPatternId.ToUpperInvariant()}");
    }

    private void ChangeRoleDensity(int delta)
    {
        CompositionRoleSettings role = SelectedRole;
        _history.Capture(_project, "Change role density precisely");
        role.Density = Math.Clamp(role.Density + delta, 5, 100);
        RegenerateAndAuditionRole(role, $"DENSITY {role.Density}%");
    }

    private void ChangeCandidateCount(int delta)
    {
        _history.Capture(_project, "Change phrase candidate count");
        StructuredCompositionDocument composition = _project.StructuredComposition;
        composition.CandidateCount = Math.Clamp(composition.CandidateCount + delta, 2, 32);
        CompositionRoleSettings melody = composition.Roles.FirstOrDefault(item => item.Role == TrackRole.Lead) ?? SelectedRole;
        _composer.RegenerateRole(_project, melody.Id, forceLocked: true);
        _composerProject = _project;
        AuditionTrack(StructuredCompositionService.GetTrack(_project, melody.Id) ?? SelectedComposerTrack);
        _status = $"CANDIDATES PER PHRASE {composition.CandidateCount}";
    }

    private void ChangeBarsPerPhrase(int delta)
    {
        _history.Capture(_project, "Change bars per phrase");
        StructuredCompositionDocument composition = _project.StructuredComposition;
        composition.BarsPerPhrase = Math.Clamp(composition.BarsPerPhrase + delta, 1, 8);
        foreach (CompositionRoleSettings role in composition.Roles.Where(item => item.Enabled))
        {
            _composer.RegenerateRole(_project, role.Id, forceLocked: true);
        }
        _composerProject = _project;
        AuditionCurrentSelection();
        _status = $"PHRASE LENGTH {composition.BarsPerPhrase} BARS";
    }

    private void RegenerateAndAuditionRole(CompositionRoleSettings role, string description)
    {
        _composer.RegenerateRole(_project, role.Id, forceLocked: true);
        _composerProject = _project;
        SongTrack? track = StructuredCompositionService.GetTrack(_project, role.Id);
        if (track is not null)
        {
            AuditionTrack(track);
        }
        else
        {
            RefreshRealtimeAudio(preservePosition: false);
        }
        _status = $"{role.Name.ToUpperInvariant()} {description}";
    }

    private void CycleLabPreset()
    {
        LabPresetDefinition next = LabPresetLibrary.GetNext(_project.GenerationLab.ActivePresetId);
        ProjectDocument original = _project;
        try
        {
            AudioProjectSettings audioSettings = CloneAudioSettings(_project.Audio);
            ProjectDocument replacement = _labGenerator.ApplyPreset(_project, next.Id);
            replacement.Audio = CloneAudioSettings(audioSettings);
            _history.Capture(original, "Change laboratory preset");
            _project = replacement;
            _labProject = replacement;
            _selectedVoiceIndex = 0;
            _selectedLabParameterIndex = 0;
            RefreshLabPreview();
            _status = $"APPLIED PRESET {next.Name.ToUpperInvariant()}";
            AuditionCurrentSelection();
        }
        catch (Exception ex)
        {
            _status = "PRESET CHANGE REJECTED: " + Truncate(ex.Message, 86);
        }
    }

    private void RegenerateSelectedVoice()
    {
        AlgorithmVoiceDefinition voice = SelectedVoice;
        if (voice.Locked)
        {
            _status = "VOICE IS LOCKED";
            return;
        }

        CommitLabRegeneration(
            "Regenerate selected voice",
            candidate => _labGenerator.RegenerateVoice(candidate, voice.Id),
            candidate =>
            {
                AlgorithmVoiceDefinition regenerated = LabGenerationService.GetVoice(candidate, voice.Id);
                return $"REGENERATED {regenerated.Name.ToUpperInvariant()} REVISION {regenerated.Revision}";
            },
            voice.Id);
    }

    private void RegenerateLabUnlocked()
    {
        int count = _project.GenerationLab.Voices.Count(voice => voice.Enabled && !voice.Locked);
        CommitLabRegeneration(
            "Regenerate unlocked voices",
            candidate => _labGenerator.RegenerateUnlocked(candidate),
            _ => $"REGENERATED {count} OPEN VOICES; LOCKED VOICES PRESERVED",
            SelectedVoice.Id);
    }

    private void ToggleVoiceLock()
    {
        string voiceId = SelectedVoice.Id;
        ProjectDocument candidate = ProjectSerializer.Clone(_project);
        AlgorithmVoiceDefinition candidateVoice = LabGenerationService.GetVoice(candidate, voiceId);
        candidateVoice.Locked = !candidateVoice.Locked;
        _history.Capture(_project, "Toggle voice lock");
        _project = candidate;
        _labProject = candidate;
        _status = $"{candidateVoice.Name.ToUpperInvariant()} IS NOW {(candidateVoice.Locked ? "LOCKED" : "OPEN")}";
    }

    private void CycleAlgorithm()
    {
        AlgorithmKind[] algorithms = Enum.GetValues<AlgorithmKind>();
        int index = Array.IndexOf(algorithms, SelectedVoice.Algorithm);
        SetLabAlgorithm(algorithms[(index + 1) % algorithms.Length]);
    }

    private void CycleParameterPreset()
    {
        AlgorithmParameterPreset preset = AlgorithmParameterPresetLibrary.GetNext(
            SelectedVoice.Algorithm,
            SelectedVoice.ParameterPresetId);
        SetLabParameterPreset(preset.Id);
    }

    private void CyclePitchTransform()
    {
        ValueTransformKind current = GetCurrentPitchTransform(SelectedVoice);
        ValueTransformKind[] transforms = Enum.GetValues<ValueTransformKind>();
        int index = Array.IndexOf(transforms, current);
        SetPitchTransformExact(transforms[(index + 1) % transforms.Length]);
    }

    private void ToggleControlMapping() => SetVoiceControlEnabled(!SelectedVoice.ControlChangeMapping.Enabled);

    private void ToggleVoiceEnabled()
    {
        AlgorithmVoiceDefinition voice = SelectedVoice;
        if (voice.Enabled && _project.GenerationLab.Voices.Count(item => item.Enabled) <= 1)
        {
            _status = "AT LEAST ONE LAB VOICE MUST REMAIN ENABLED";
            return;
        }

        CommitLabVoiceEdit(
            "Toggle voice enabled",
            candidateVoice => candidateVoice.Enabled = !candidateVoice.Enabled,
            candidateVoice => $"{candidateVoice.Name.ToUpperInvariant()} {(candidateVoice.Enabled ? "ENABLED" : "DISABLED")}",
            audition: voice.Enabled is false);
    }

    private void CycleAlgorithmBackward()
    {
        AlgorithmKind[] algorithms = Enum.GetValues<AlgorithmKind>();
        int index = Array.IndexOf(algorithms, SelectedVoice.Algorithm);
        SetLabAlgorithm(algorithms[(index - 1 + algorithms.Length) % algorithms.Length]);
    }

    private void CycleParameterPresetBackward()
    {
        AlgorithmParameterPreset preset = AlgorithmParameterPresetLibrary.GetNext(
            SelectedVoice.Algorithm,
            SelectedVoice.ParameterPresetId,
            -1);
        SetLabParameterPreset(preset.Id);
    }

    private void SelectPreviousLabParameter()
    {
        int count = SelectedVoice.AlgorithmParameters.Count;
        if (count == 0)
        {
            return;
        }

        _selectedLabParameterIndex = (_selectedLabParameterIndex - 1 + count) % count;
        _status = "SELECTED ALGORITHM PARAMETER " + GetSelectedLabParameterKey().ToUpperInvariant();
    }

    private void SelectNextLabParameter()
    {
        int count = SelectedVoice.AlgorithmParameters.Count;
        if (count == 0)
        {
            return;
        }

        _selectedLabParameterIndex = (_selectedLabParameterIndex + 1) % count;
        _status = "SELECTED ALGORITHM PARAMETER " + GetSelectedLabParameterKey().ToUpperInvariant();
    }

    private void SelectLabParameter(string key)
    {
        string[] keys = SelectedVoice.AlgorithmParameters.Keys
            .OrderBy(item => item, StringComparer.OrdinalIgnoreCase)
            .ToArray();
        int index = Array.FindIndex(keys, item => string.Equals(item, key, StringComparison.OrdinalIgnoreCase));
        if (index >= 0)
        {
            _selectedLabParameterIndex = index;
            _status = "SELECTED ALGORITHM PARAMETER " + key.ToUpperInvariant();
        }
    }

    private string GetSelectedLabParameterKey()
    {
        string[] keys = SelectedVoice.AlgorithmParameters.Keys
            .OrderBy(key => key, StringComparer.OrdinalIgnoreCase)
            .ToArray();
        if (keys.Length == 0)
        {
            return string.Empty;
        }

        _selectedLabParameterIndex = Math.Clamp(_selectedLabParameterIndex, 0, keys.Length - 1);
        return keys[_selectedLabParameterIndex];
    }

    private void ChangeSelectedLabParameter(int direction)
    {
        string key = GetSelectedLabParameterKey();
        if (string.IsNullOrWhiteSpace(key))
        {
            return;
        }

        CommitLabVoiceEdit(
            "Edit algorithm parameter",
            voice =>
            {
                double current = voice.AlgorithmParameters[key];
                double step = ParameterStep(key, current);
                voice.AlgorithmParameters[key] = ClampAlgorithmParameter(key, current + (step * Math.Sign(direction)));
                voice.ParameterPresetId = "custom";
            },
            voice => $"{voice.Name.ToUpperInvariant()} {key.ToUpperInvariant()} {voice.AlgorithmParameters[key]:0.#####}");
    }

    private void RestoreSelectedParameterPreset()
    {
        AlgorithmParameterPreset preset;
        try
        {
            preset = AlgorithmParameterPresetLibrary.Get(SelectedVoice.ParameterPresetId);
        }
        catch (KeyNotFoundException)
        {
            preset = AlgorithmParameterPresetLibrary.GetDefault(SelectedVoice.Algorithm);
        }

        SetLabParameterPreset(preset.Id);
    }

    private static double ParameterStep(string key, double current)
    {
        string normalized = key.ToLowerInvariant();
        if (normalized.Contains("burnin")) return 16;
        if (normalized.Contains("width")) return 4;
        if (normalized.Contains("rule") || normalized.Contains("rows") || normalized.Contains("skip") || normalized.Contains("offset")) return 1;
        if (normalized.Contains("iterations")) return 1;
        if (normalized is "start" && Math.Abs(current) >= 10) return 1;
        if (Math.Abs(current) >= 20) return 1;
        if (Math.Abs(current) >= 2) return 0.1;
        if (Math.Abs(current) >= 0.2) return 0.01;
        return 0.001;
    }

    private static double ClampAlgorithmParameter(string key, double value)
    {
        string normalized = key.ToLowerInvariant();
        if (normalized.Contains("rule")) return Math.Clamp(Math.Round(value), 0, 255);
        if (normalized.Contains("width")) return Math.Clamp(Math.Round(value), 8, 256);
        if (normalized.Contains("burnin")) return Math.Clamp(Math.Round(value), 0, 10000);
        if (normalized.Contains("iterations")) return Math.Clamp(Math.Round(value), 1, 64);
        if (normalized.Contains("rows")) return Math.Clamp(Math.Round(value), 2, 24);
        if (normalized.Contains("density") || normalized.Contains("blend") || normalized.Contains("pull")) return Math.Clamp(value, 0, 1);
        if (normalized == "dt") return Math.Clamp(value, 0.0001, 0.1);
        if (normalized == "r") return Math.Clamp(value, 0, 4);
        if (normalized == "stepsize") return Math.Clamp(value, 0.001, 1);
        return Math.Clamp(value, -100000, 100000);
    }

    private void CyclePitchTransformBackward()
    {
        ValueTransformKind current = GetCurrentPitchTransform(SelectedVoice);
        ValueTransformKind[] transforms = Enum.GetValues<ValueTransformKind>();
        int index = Array.IndexOf(transforms, current);
        SetPitchTransformExact(transforms[(index - 1 + transforms.Length) % transforms.Length]);
    }

    private void ShiftVoiceRange(int semitones)
    {
        int width = SelectedVoice.PitchMapping.MaximumMidiPitch - SelectedVoice.PitchMapping.MinimumMidiPitch;
        CommitLabVoiceEdit(
            "Shift voice pitch range",
            voice =>
            {
                int minimum = Math.Clamp(voice.PitchMapping.MinimumMidiPitch + semitones, 0, 126);
                int maximum = Math.Clamp(minimum + width, minimum + 1, 127);
                minimum = Math.Max(0, maximum - width);
                voice.PitchMapping.MinimumMidiPitch = minimum;
                voice.PitchMapping.MaximumMidiPitch = maximum;
            },
            voice => $"{voice.Name.ToUpperInvariant()} RANGE {voice.PitchMapping.MinimumMidiPitch}-{voice.PitchMapping.MaximumMidiPitch}");
    }

    private void ChangeVoiceStepsPerBeat(int delta) =>
        SetVoiceStepsPerBeatExact(SelectedVoice.RhythmMapping.StepsPerBeat + delta);

    private void ChangeVoiceGate(double delta) =>
        SetVoiceGateExact(SelectedVoice.RhythmMapping.GateThreshold + delta);

    private void ChangeVoiceSwing(double delta) =>
        SetVoiceSwingExact(SelectedVoice.RhythmMapping.Swing + delta);

    private void ChangeVoiceProgram(int delta) =>
        SetVoiceProgramExact(SelectedVoice.GeneralMidiProgram + delta);

    private void ChangeVoiceController(int delta) =>
        SetVoiceControllerExact(SelectedVoice.ControlChangeMapping.ControllerNumber + delta);

    private void SetLabAlgorithm(AlgorithmKind algorithm)
    {
        _selectedLabParameterIndex = 0;
        CommitLabVoiceEdit(
            "Change voice algorithm",
            voice =>
            {
                voice.Algorithm = algorithm;
                AlgorithmParameterPreset preset = AlgorithmParameterPresetLibrary.GetDefault(algorithm);
                voice.ParameterPresetId = preset.Id;
                voice.AlgorithmParameters = AlgorithmParameterPresetLibrary.CloneParameters(preset);
            },
            voice => $"{voice.Name.ToUpperInvariant()} ALGORITHM {voice.Algorithm.ToString().ToUpperInvariant()}");
    }

    private void SetLabParameterPreset(string presetId)
    {
        AlgorithmParameterPreset preset = AlgorithmParameterPresetLibrary.Get(presetId);
        _selectedLabParameterIndex = 0;
        CommitLabVoiceEdit(
            "Change algorithm parameter preset",
            voice =>
            {
                voice.Algorithm = preset.Algorithm;
                voice.ParameterPresetId = preset.Id;
                voice.AlgorithmParameters = AlgorithmParameterPresetLibrary.CloneParameters(preset);
            },
            voice => $"{voice.Name.ToUpperInvariant()} PRESET {preset.Name.ToUpperInvariant()}");
    }

    private void SetPitchTransformExact(ValueTransformKind transform) =>
        CommitLabVoiceEdit(
            "Change pitch transform",
            voice => GraphPresetFactory.SetPitchShaper(voice.Graph, transform),
            voice => $"{voice.Name.ToUpperInvariant()} PITCH TRANSFORM {transform.ToString().ToUpperInvariant()}");

    private void SetVoiceMinimumPitchExact(int pitch) =>
        CommitLabVoiceEdit(
            "Change minimum pitch",
            voice => voice.PitchMapping.MinimumMidiPitch = Math.Clamp(pitch, 0, voice.PitchMapping.MaximumMidiPitch - 1),
            voice => $"{voice.Name.ToUpperInvariant()} LOWEST PITCH {voice.PitchMapping.MinimumMidiPitch}");

    private void SetVoiceMaximumPitchExact(int pitch) =>
        CommitLabVoiceEdit(
            "Change maximum pitch",
            voice => voice.PitchMapping.MaximumMidiPitch = Math.Clamp(pitch, voice.PitchMapping.MinimumMidiPitch + 1, 127),
            voice => $"{voice.Name.ToUpperInvariant()} HIGHEST PITCH {voice.PitchMapping.MaximumMidiPitch}");

    private void SetVoiceStepsPerBeatExact(int steps) =>
        CommitLabVoiceEdit(
            "Change voice steps per beat",
            voice => voice.RhythmMapping.StepsPerBeat = Math.Clamp(steps, 1, 32),
            voice => $"{voice.Name.ToUpperInvariant()} GRID {voice.RhythmMapping.StepsPerBeat} STEPS PER BEAT");

    private void SetVoiceGateExact(double gate) =>
        CommitLabVoiceEdit(
            "Change voice gate threshold",
            voice => voice.RhythmMapping.GateThreshold = Math.Clamp(gate, 0, 1),
            voice => $"{voice.Name.ToUpperInvariant()} GATE {voice.RhythmMapping.GateThreshold:0.00}");

    private void SetVoiceSwingExact(double swing) =>
        CommitLabVoiceEdit(
            "Change voice swing",
            voice => voice.RhythmMapping.Swing = Math.Clamp(swing, 0, 0.95),
            voice => $"{voice.Name.ToUpperInvariant()} SWING {voice.RhythmMapping.Swing:0.00}");

    private void SetVoiceProgramExact(int program) =>
        CommitLabVoiceEdit(
            "Change voice MIDI program",
            voice => voice.GeneralMidiProgram = Math.Clamp(program, 0, 127),
            voice => $"{voice.Name.ToUpperInvariant()} PROGRAM {voice.GeneralMidiProgram + 1}");

    private void SetVoiceChannelExact(int channel) =>
        CommitLabVoiceEdit(
            "Change voice MIDI channel",
            voice => voice.MidiChannel = Math.Clamp(channel, 0, 15),
            voice => $"{voice.Name.ToUpperInvariant()} CHANNEL {voice.MidiChannel + 1}");

    private void SetVoiceControlEnabled(bool enabled) =>
        CommitLabVoiceEdit(
            "Toggle control mapping",
            voice => voice.ControlChangeMapping.Enabled = enabled,
            voice => $"{voice.Name.ToUpperInvariant()} CONTROL MAPPING {(voice.ControlChangeMapping.Enabled ? "ENABLED" : "DISABLED")}");

    private void SetVoiceControllerExact(int controller) =>
        CommitLabVoiceEdit(
            "Change voice MIDI controller",
            voice =>
            {
                voice.ControlChangeMapping.ControllerNumber = Math.Clamp(controller, 0, 127);
                voice.ControlChangeMapping.Enabled = true;
            },
            voice => $"{voice.Name.ToUpperInvariant()} CONTROLLER {voice.ControlChangeMapping.ControllerNumber}");

    private static ValueTransformKind GetCurrentPitchTransform(AlgorithmVoiceDefinition voice) =>
        voice.Graph.Nodes.FirstOrDefault(node =>
            string.Equals(node.Id, "pitch-shaper", StringComparison.OrdinalIgnoreCase))?.Kind
        ?? ValueTransformKind.Normalize;

    private void CommitLabVoiceEdit(
        string historyLabel,
        Action<AlgorithmVoiceDefinition> edit,
        Func<AlgorithmVoiceDefinition, string> status,
        bool audition = true)
    {
        string voiceId = SelectedVoice.Id;
        ProjectDocument candidate;
        AlgorithmVoiceDefinition candidateVoice;
        try
        {
            candidate = ProjectSerializer.Clone(_project);
            candidateVoice = LabGenerationService.GetVoice(candidate, voiceId);
            edit(candidateVoice);
            LabGenerationService.NormalizeVoiceSettings(candidateVoice);
            _labGenerator.RegenerateVoice(candidate, voiceId, forceLocked: true);
        }
        catch (Exception ex)
        {
            _status = "EDIT REJECTED; ORIGINAL MUSIC PRESERVED: " + Truncate(ex.Message, 72);
            return;
        }

        _history.Capture(_project, historyLabel);
        _project = candidate;
        _labProject = candidate;
        _selectedNoteId = null;
        RefreshLabPreview();

        SongTrack? track = LabGenerationService.GetTrack(candidate, voiceId);
        if (audition && track is not null)
        {
            AuditionTrack(track);
        }
        else
        {
            RefreshRealtimeAudio(preservePosition: false);
        }
        _status = status(candidateVoice);
    }

    private void CommitLabRegeneration(
        string historyLabel,
        Action<ProjectDocument> regenerate,
        Func<ProjectDocument, string> status,
        string auditionVoiceId)
    {
        ProjectDocument candidate;
        try
        {
            candidate = ProjectSerializer.Clone(_project);
            regenerate(candidate);
        }
        catch (Exception ex)
        {
            _status = "REGENERATION REJECTED; ORIGINAL MUSIC PRESERVED: " + Truncate(ex.Message, 68);
            return;
        }

        _history.Capture(_project, historyLabel);
        _project = candidate;
        _labProject = candidate;
        _selectedNoteId = null;
        RefreshLabPreview();
        SongTrack? track = LabGenerationService.GetTrack(candidate, auditionVoiceId);
        if (track is not null)
        {
            AuditionTrack(track);
        }
        else
        {
            RefreshRealtimeAudio(preservePosition: false);
        }
        _status = status(candidate);
    }

    private static TopWorkspaceMode ToTopWorkspaceMode(WorkspaceMode mode) => mode switch
    {
        WorkspaceMode.Composer => TopWorkspaceMode.Composer,
        WorkspaceMode.Laboratory => TopWorkspaceMode.Laboratory,
        WorkspaceMode.Studio => TopWorkspaceMode.Studio,
        WorkspaceMode.StylePacks => TopWorkspaceMode.StylePacks,
        WorkspaceMode.Advanced => TopWorkspaceMode.Advanced,
        WorkspaceMode.Orchestration => TopWorkspaceMode.Orchestration,
        _ => TopWorkspaceMode.Reference
    };

    private void SwitchFromTopWorkspace(TopWorkspaceMode mode) => SwitchWorkspace(mode switch
    {
        TopWorkspaceMode.Composer => WorkspaceMode.Composer,
        TopWorkspaceMode.Laboratory => WorkspaceMode.Laboratory,
        TopWorkspaceMode.Studio => WorkspaceMode.Studio,
        TopWorkspaceMode.StylePacks => WorkspaceMode.StylePacks,
        TopWorkspaceMode.Advanced => WorkspaceMode.Advanced,
        TopWorkspaceMode.Orchestration => WorkspaceMode.Orchestration,
        _ => WorkspaceMode.Reference
    });

    private void SelectComposerRole(int index)
    {
        if (_project.StructuredComposition.Roles.Count == 0) return;
        _selectedRoleIndex = Math.Clamp(index, 0, _project.StructuredComposition.Roles.Count - 1);
        _selectedNoteId = null;
        _status = $"SELECTED ROLE {SelectedRole.Name.ToUpperInvariant()}";
    }

    private void SelectLabVoice(int index)
    {
        if (_project.GenerationLab.Voices.Count == 0) return;
        _selectedVoiceIndex = Math.Clamp(index, 0, _project.GenerationLab.Voices.Count - 1);
        _selectedLabParameterIndex = 0;
        _selectedNoteId = null;
        RefreshLabPreview();
        _status = $"SELECTED VOICE {SelectedVoice.Name.ToUpperInvariant()}";
    }

    private void ApplyStructuredStyleExact(string styleId)
    {
        if (string.Equals(_project.StructuredComposition.ActiveStyleId, styleId, StringComparison.OrdinalIgnoreCase)) return;
        _history.Capture(_project, "Select structured style");
        StructuredStyleDefinition style = StructuredStyleLibrary.Get(styleId);
        AudioProjectSettings audioSettings = CloneAudioSettings(_project.Audio);
        _project = _composer.ApplyStyle(_project, style.Id);
        _project.Audio = CloneAudioSettings(audioSettings);
        _composerProject = _project;
        _selectedRoleIndex = 0;
        _selectedNoteId = null;
        _status = $"APPLIED STYLE {style.Name.ToUpperInvariant()}";
        AuditionCurrentSelection();
    }

    private void ApplyLabPresetExact(string presetId)
    {
        if (string.Equals(_project.GenerationLab.ActivePresetId, presetId, StringComparison.OrdinalIgnoreCase)) return;
        ProjectDocument original = _project;
        try
        {
            LabPresetDefinition preset = LabPresetLibrary.Get(presetId);
            AudioProjectSettings audioSettings = CloneAudioSettings(_project.Audio);
            ProjectDocument replacement = _labGenerator.ApplyPreset(_project, preset.Id);
            replacement.Audio = CloneAudioSettings(audioSettings);
            _history.Capture(original, "Select laboratory preset");
            _project = replacement;
            _labProject = replacement;
            _selectedVoiceIndex = 0;
            _selectedLabParameterIndex = 0;
            _selectedNoteId = null;
            RefreshLabPreview();
            _status = $"APPLIED PRESET {preset.Name.ToUpperInvariant()}";
            AuditionCurrentSelection();
        }
        catch (Exception ex)
        {
            _status = "PRESET CHANGE REJECTED: " + Truncate(ex.Message, 86);
        }
    }

    private void SetRoleProgramExact(int program)
    {
        CompositionRoleSettings role = SelectedRole;
        int value = Math.Clamp(program, 0, 127);
        if (role.GeneralMidiProgram == value) return;
        _history.Capture(_project, "Select role MIDI program");
        role.GeneralMidiProgram = value;
        RegenerateAndAuditionRole(role, $"PROGRAM {value + 1}");
    }

    private void SetRoleChannelExact(int channel)
    {
        CompositionRoleSettings role = SelectedRole;
        int value = Math.Clamp(channel, 0, 15);
        if (role.MidiChannel == value) return;
        _history.Capture(_project, "Select role MIDI channel");
        role.MidiChannel = value;
        RegenerateAndAuditionRole(role, $"CHANNEL {value + 1}");
    }

    private void SetRoleMinimumPitchExact(int pitch)
    {
        CompositionRoleSettings role = SelectedRole;
        int value = Math.Clamp(pitch, 0, Math.Max(0, role.MaximumPitch - 1));
        if (role.MinimumPitch == value) return;
        _history.Capture(_project, "Select role minimum pitch");
        role.MinimumPitch = value;
        RegenerateAndAuditionRole(role, $"RANGE {role.MinimumPitch}-{role.MaximumPitch}");
    }

    private void SetRoleMaximumPitchExact(int pitch)
    {
        CompositionRoleSettings role = SelectedRole;
        int value = Math.Clamp(pitch, Math.Min(127, role.MinimumPitch + 1), 127);
        if (role.MaximumPitch == value) return;
        _history.Capture(_project, "Select role maximum pitch");
        role.MaximumPitch = value;
        RegenerateAndAuditionRole(role, $"RANGE {role.MinimumPitch}-{role.MaximumPitch}");
    }

    private void SetRoleRhythmExact(string rhythmId)
    {
        CompositionRoleSettings role = SelectedRole;
        if (string.Equals(role.RhythmPatternId, rhythmId, StringComparison.OrdinalIgnoreCase)) return;
        _history.Capture(_project, "Select role rhythm");
        role.RhythmPatternId = rhythmId;
        RegenerateAndAuditionRole(role, $"RHYTHM {rhythmId.ToUpperInvariant()}");
    }

    private void SetRoleDensityExact(int density)
    {
        CompositionRoleSettings role = SelectedRole;
        int value = Math.Clamp(density, 5, 100);
        if (role.Density == value) return;
        _history.Capture(_project, "Select role density");
        role.Density = value;
        RegenerateAndAuditionRole(role, $"DENSITY {value}%");
    }

    private void SetCandidateCountExact(int count)
    {
        int value = Math.Clamp(count, 2, 32);
        if (_project.StructuredComposition.CandidateCount == value) return;
        _history.Capture(_project, "Select phrase candidate count");
        _project.StructuredComposition.CandidateCount = value;
        CompositionRoleSettings melody = _project.StructuredComposition.Roles.FirstOrDefault(item => item.Role == TrackRole.Lead) ?? SelectedRole;
        _composer.RegenerateRole(_project, melody.Id, forceLocked: true);
        _composerProject = _project;
        AuditionTrack(StructuredCompositionService.GetTrack(_project, melody.Id) ?? SelectedComposerTrack);
        _status = $"CANDIDATES PER PHRASE {value}";
    }

    private void SetPhraseBarsExact(int bars)
    {
        int value = Math.Clamp(bars, 1, 8);
        if (_project.StructuredComposition.BarsPerPhrase == value) return;
        _history.Capture(_project, "Select bars per phrase");
        _project.StructuredComposition.BarsPerPhrase = value;
        foreach (CompositionRoleSettings role in _project.StructuredComposition.Roles.Where(item => item.Enabled))
        {
            _composer.RegenerateRole(_project, role.Id, forceLocked: true);
        }
        _composerProject = _project;
        AuditionCurrentSelection();
        _status = $"PHRASE LENGTH {value} BARS";
    }

    private StylePackWorkspace CreateStylePackWorkspace() => new(
        _choiceMenus,
        ApplyStylePackFromWorkbench,
        ApplyHybridStyleFromWorkbench,
        ReloadStylePacksFromWorkbench);

    private AdvancedCompositionWorkspace CreateAdvancedWorkspace() => new(
        _choiceMenus,
        OptimizeAdvancedFromWorkbench,
        ReloadExtensionsFromWorkbench,
        MutateAdvancedSettings);

    private OrchestrationWorkspace CreateOrchestrationWorkspace() => new(
        _choiceMenus,
        NewUniverseFromWorkbench,
        RandomizeDomainFromWorkbench,
        ReorchestrateFromWorkbench,
        RescanOrchestrationCatalog,
        ProfileOrchestrationCatalog,
        SetOrchestrationMode,
        SetExplorationMode,
        SetSurprise,
        ToggleRandomizationDomainLock,
        TogglePresetFavorite,
        TogglePresetExcluded,
        AuditionPreset,
        CyclePresetFamily,
        TogglePresetTag);

    private ReferenceMidiWorkspace CreateReferenceWorkspace() => new(
        _choiceMenus,
        ListReferenceMidiFiles,
        ListReferenceBlueprintFiles,
        AnalyzeReferenceMidiFromWorkbench,
        LoadReferenceBlueprintFromWorkbench,
        GenerateReferenceDescendantFromWorkbench,
        SetReferenceGenerationMode,
        SetReferenceInstrumentationPolicy,
        SaveReferenceBlueprintFromWorkbench,
        GenerateNextReferenceRadioSong,
        AnalyzeReferenceCorpusFromWorkbench,
        ExportReferenceCorpusStyleFromWorkbench,
        CycleReferenceTrackRole,
        ToggleReferenceTrackIgnored,
        ResizeReferenceSection,
        SplitReferenceSection,
        MergeReferenceSection,
        SetReferencePreservation,
        SetReferenceOriginality,
        StructuredStyleLibrary.All.Select(item => item.Id).ToArray());

    private static IReadOnlyList<string> ListReferenceMidiFiles() => Directory.Exists(AppPaths.ReferenceMidi)
        ? Directory.EnumerateFiles(AppPaths.ReferenceMidi, "*.mid", SearchOption.AllDirectories)
            .Concat(Directory.EnumerateFiles(AppPaths.ReferenceMidi, "*.midi", SearchOption.AllDirectories))
            .OrderBy(path => path, StringComparer.OrdinalIgnoreCase).ToArray()
        : Array.Empty<string>();

    private static IReadOnlyList<string> ListReferenceBlueprintFiles() => Directory.Exists(AppPaths.Blueprints)
        ? Directory.EnumerateFiles(AppPaths.Blueprints, "*.reference.json", SearchOption.AllDirectories)
            .OrderBy(path => path, StringComparer.OrdinalIgnoreCase).ToArray()
        : Array.Empty<string>();

    private void AnalyzeReferenceMidiFromWorkbench(string path)
    {
        try
        {
            ReferenceCompositionBlueprint blueprint = _referenceAnalyzer.Analyze(path);
            _history.Capture(_composerProject, "Analyze reference MIDI");
            AttachReferenceBlueprint(blueprint);
            string saved = Path.Combine(AppPaths.Blueprints, SanitizeFileName(Path.GetFileNameWithoutExtension(path)) + ".reference.json");
            ReferenceBlueprintSerializer.Save(blueprint, saved);
            _referenceRadio?.Dispose();
            _referenceRadio = null;
            _status = $"ANALYZED {Path.GetFileName(path).ToUpperInvariant()}: {blueprint.Form.Sections.Count} SECTIONS, {blueprint.Harmony.Events.Count} HARMONY EVENTS, {blueprint.Motifs.Motifs.Count} MOTIFS, CONFIDENCE {blueprint.Confidence.Overall:P0}";
        }
        catch (Exception exception)
        {
            _status = "REFERENCE ANALYSIS FAILED: " + exception.Message;
        }
    }

    private void LoadReferenceBlueprintFromWorkbench(string path)
    {
        try
        {
            ReferenceCompositionBlueprint blueprint = ReferenceBlueprintSerializer.Load(path);
            _history.Capture(_composerProject, "Load reference blueprint");
            AttachReferenceBlueprint(blueprint);
            _referenceRadio?.Dispose();
            _referenceRadio = null;
            _status = $"LOADED REFERENCE BLUEPRINT {blueprint.Name.ToUpperInvariant()}";
        }
        catch (Exception exception)
        {
            _status = "BLUEPRINT LOAD FAILED: " + exception.Message;
        }
    }

    private void AttachReferenceBlueprint(ReferenceCompositionBlueprint blueprint)
    {
        _composerProject.ReferenceAnalysis.Enabled = true;
        _composerProject.ReferenceAnalysis.AnalysisRevision++;
        _composerProject.ReferenceAnalysis.ActiveBlueprintId = blueprint.Id;
        _composerProject.ReferenceAnalysis.ActiveBlueprint = ReferenceBlueprintSerializer.Clone(blueprint);
        _composerProject.ReferenceAnalysis.SavedBlueprints.RemoveAll(item => item.Id.Equals(blueprint.Id, StringComparison.Ordinal));
        _composerProject.ReferenceAnalysis.SavedBlueprints.Add(ReferenceBlueprintSerializer.Clone(blueprint));
        _composerProject.ReferenceAnalysis.Diagnostics = blueprint.Observations.ToList();
        _project = _composerProject;
    }

    private void SetReferenceGenerationMode(ReferenceGenerationMode mode)
    {
        ReferenceCompositionBlueprint blueprint = _composerProject.ReferenceAnalysis.ActiveBlueprint;
        if (string.IsNullOrWhiteSpace(blueprint.Id)) return;
        if (blueprint.Generation.Mode == mode) return;
        _history.Capture(_composerProject, "Change reference generation mode");
        blueprint.Generation.Mode = mode;
        _composerProject.ReferenceAnalysis.AnalysisRevision++;
        _referenceRadio?.Dispose();
        _referenceRadio = null;
        ReferenceInstrumentationPolicy effective = blueprint.Generation.ResolveInstrumentationPolicy(mode);
        _status = $"REFERENCE MODE: {mode.ToString().ToUpperInvariant()} — INSTRUMENTS: {effective.ToString().ToUpperInvariant()}";
    }

    private void SetReferenceInstrumentationPolicy(ReferenceInstrumentationPolicy policy)
    {
        ReferenceCompositionBlueprint blueprint = _composerProject.ReferenceAnalysis.ActiveBlueprint;
        if (string.IsNullOrWhiteSpace(blueprint.Id)) return;
        if (blueprint.Generation.InstrumentationPolicy == policy) return;
        _history.Capture(_composerProject, "Change reference instrumentation policy");
        blueprint.Generation.InstrumentationPolicy = policy;
        blueprint.Generation.ReplaceInstrumentation = policy is ReferenceInstrumentationPolicy.ModeDefault or ReferenceInstrumentationPolicy.PreferSourceFamilies or ReferenceInstrumentationPolicy.Reorchestrate;
        blueprint.Generation.UseReferenceInstrumentsAsPreferences = policy == ReferenceInstrumentationPolicy.PreferSourceFamilies;
        _composerProject.ReferenceAnalysis.AnalysisRevision++;
        _referenceRadio?.Dispose();
        _referenceRadio = null;
        ReferenceInstrumentationPolicy effective = blueprint.Generation.ResolveInstrumentationPolicy(blueprint.Generation.Mode);
        _status = $"REFERENCE INSTRUMENTS: {effective.ToString().ToUpperInvariant()}";
    }

    private void GenerateReferenceDescendantFromWorkbench(ReferenceGenerationMode mode, string styleId)
    {
        ReferenceCompositionBlueprint blueprint = _composerProject.ReferenceAnalysis.ActiveBlueprint;
        if (string.IsNullOrWhiteSpace(blueprint.Id))
        {
            _status = "ANALYZE OR LOAD A REFERENCE BLUEPRINT FIRST";
            return;
        }
        try
        {
            _history.Capture(_composerProject, "Generate reference descendant");
            AudioProjectSettings audio = CloneAudioSettings(_composerProject.Audio);
            ulong seed = SeedDerivation.Derive(_seed, "stage8-reference", blueprint.Id, mode.ToString(), _composerProject.ReferenceAnalysis.DescendantRevision.ToString());
            ReferenceDescendantGenerationResult generated = _referenceGenerator.Generate(blueprint, new ReferenceDescendantRequest
            {
                Seed = seed,
                BlueprintId = blueprint.Id,
                ModeOverride = mode,
                TargetStyleId = styleId,
                CandidateCount = blueprint.Generation.CandidateCount
            }, CompositionRandomizer.CloneCatalog(_composerProject.Orchestration.Catalog));
            generated.Project.Audio = audio;
            _composerProject = generated.Project;
            _project = _composerProject;
            _seed = _project.MasterSeed;
            _selectedRoleIndex = 0;
            _referenceRadio?.Dispose();
            _referenceRadio = null;
            RefreshRealtimeAudio(preservePosition: false);
            _status = $"GENERATED {mode.ToString().ToUpperInvariant()} DESCENDANT: QUALITY {generated.Evaluation.QualityScore:P0}, NOVELTY {generated.Evaluation.NoveltyScore:P0}, ORIGINALITY {(generated.Evaluation.PassedOriginality ? "PASS" : "REPAIRED/BEST AVAILABLE")}";
        }
        catch (Exception exception)
        {
            _status = "DESCENDANT GENERATION FAILED: " + exception.Message;
        }
    }

    private void SaveReferenceBlueprintFromWorkbench()
    {
        ReferenceCompositionBlueprint blueprint = _composerProject.ReferenceAnalysis.ActiveBlueprint;
        if (string.IsNullOrWhiteSpace(blueprint.Id))
        {
            _status = "NO ACTIVE REFERENCE BLUEPRINT TO SAVE";
            return;
        }
        try
        {
            string path = Path.Combine(AppPaths.Blueprints, SanitizeFileName(blueprint.Name) + ".reference.json");
            ReferenceBlueprintSerializer.Save(blueprint, path);
            _status = "SAVED REFERENCE BLUEPRINT: " + path;
        }
        catch (Exception exception)
        {
            _status = "BLUEPRINT SAVE FAILED: " + exception.Message;
        }
    }

    private void GenerateNextReferenceRadioSong()
    {
        ReferenceCompositionBlueprint blueprint = _composerProject.ReferenceAnalysis.ActiveBlueprint;
        if (string.IsNullOrWhiteSpace(blueprint.Id))
        {
            _status = "ANALYZE OR LOAD A REFERENCE BLUEPRINT FIRST";
            return;
        }
        try
        {
            _referenceRadio ??= _referenceGenerator.GenerateInfiniteRadio(
                ReferenceBlueprintSerializer.Clone(blueprint),
                SeedDerivation.Derive(_seed, "stage8-radio", blueprint.Id),
                CompositionRandomizer.CloneCatalog(_composerProject.Orchestration.Catalog)).GetEnumerator();
            if (!_referenceRadio.MoveNext()) throw new InvalidOperationException("The reference radio generator ended unexpectedly.");
            ReferenceDescendantGenerationResult generated = _referenceRadio.Current;
            AudioProjectSettings audio = CloneAudioSettings(_composerProject.Audio);
            _history.Capture(_composerProject, "Generate next reference radio song");
            generated.Project.Audio = audio;
            _composerProject = generated.Project;
            _project = _composerProject;
            _seed = _project.MasterSeed;
            RefreshRealtimeAudio(preservePosition: false);
            _status = $"INFINITE RADIO: {generated.Project.Title.ToUpperInvariant()} — QUALITY {generated.Evaluation.QualityScore:P0}, NOVELTY {generated.Evaluation.NoveltyScore:P0}";
        }
        catch (Exception exception)
        {
            _status = "REFERENCE RADIO FAILED: " + exception.Message;
            _referenceRadio?.Dispose();
            _referenceRadio = null;
        }
    }


    private void AnalyzeReferenceCorpusFromWorkbench()
    {
        try
        {
            IReadOnlyList<string> paths = ListReferenceMidiFiles();
            if (paths.Count == 0)
            {
                _status = "ADD MIDI FILES TO THE REFERENCEMIDI FOLDER FIRST";
                return;
            }
            _history.Capture(_composerProject, "Analyze reference MIDI corpus");
            ReferenceCorpusAnalysisResult result = new ReferenceCorpusAnalysisService().Analyze(new ReferenceCorpusAnalysisRequest
            {
                Name = "Personal Reference Corpus",
                MidiPaths = paths.ToList(),
                ClusterCount = Math.Clamp((int)Math.Round(Math.Sqrt(paths.Count)), 1, Math.Min(8, paths.Count)),
                IgnoreLowConfidenceBlueprints = false
            });
            new ReferenceCorpusAnalysisService().Attach(_composerProject, result);
            if (string.IsNullOrWhiteSpace(_composerProject.ReferenceAnalysis.ActiveBlueprintId) && result.Blueprints.Count > 0)
            {
                ReferenceCompositionBlueprint active = result.Blueprints.OrderByDescending(item => item.Confidence.Overall).First();
                _composerProject.ReferenceAnalysis.ActiveBlueprintId = active.Id;
                _composerProject.ReferenceAnalysis.ActiveBlueprint = ReferenceBlueprintSerializer.Clone(active);
            }
            foreach (ReferenceCompositionBlueprint blueprint in result.Blueprints)
                ReferenceBlueprintSerializer.Save(blueprint, Path.Combine(AppPaths.Blueprints, SanitizeFileName(blueprint.Name) + ".reference.json"));
            string corpusPath = Path.Combine(AppPaths.Corpora, "personal-reference-corpus.json");
            File.WriteAllText(corpusPath, System.Text.Json.JsonSerializer.Serialize(result.Corpus, new System.Text.Json.JsonSerializerOptions { WriteIndented = true }));
            _project = _composerProject;
            _referenceRadio?.Dispose();
            _referenceRadio = null;
            _status = $"ANALYZED CORPUS: {result.Blueprints.Count} REFERENCES, {result.Corpus.Clusters.Count} CLUSTERS, CONFIDENCE {result.Corpus.MeanConfidence:P0}";
        }
        catch (Exception exception)
        {
            _status = "CORPUS ANALYSIS FAILED: " + exception.Message;
        }
    }

    private void ExportReferenceCorpusStyleFromWorkbench()
    {
        try
        {
            ReferenceCorpusProfile corpus = _composerProject.ReferenceAnalysis.Corpus;
            if (corpus.BlueprintIds.Count == 0) throw new InvalidOperationException("Analyze a reference corpus first.");
            HashSet<string> ids = corpus.BlueprintIds.ToHashSet(StringComparer.Ordinal);
            List<ReferenceCompositionBlueprint> blueprints = _composerProject.ReferenceAnalysis.SavedBlueprints
                .Where(item => ids.Contains(item.Id)).ToList();
            if (blueprints.Count == 0) throw new InvalidOperationException("The corpus blueprints are not present in this project.");
            string styleId = SanitizeFileName(corpus.Name).ToLowerInvariant().Replace(' ', '-') + "-analyzed";
            string json = ReferenceCorpusStyleExporter.ExportStylePackJson(corpus, blueprints, styleId);
            string path = Path.Combine(AppPaths.StylePacks, styleId + ".style.json");
            File.WriteAllText(path, json);
            _status = "EXPORTED CORPUS STYLE PACK: " + path + " — RELOAD IT IN F4 STYLE PACKS";
        }
        catch (Exception exception)
        {
            _status = "CORPUS STYLE EXPORT FAILED: " + exception.Message;
        }
    }

    private void CycleReferenceTrackRole(string trackId, int direction)
    {
        MutateReferenceBlueprint("Change inferred reference role", blueprint =>
        {
            ReferenceTrackProfile track = blueprint.Instrumentation.Tracks.First(item => item.TrackId == trackId);
            TrackRole[] roles = Enum.GetValues<TrackRole>();
            int index = Array.IndexOf(roles, track.InferredRole);
            ReferenceBlueprintEditor.SetTrackRole(blueprint, trackId, roles[Mod(index + direction, roles.Length)]);
        });
    }

    private void ToggleReferenceTrackIgnored(string trackId) => MutateReferenceBlueprint("Toggle reference track", blueprint =>
    {
        ReferenceTrackProfile track = blueprint.Instrumentation.Tracks.First(item => item.TrackId == trackId);
        ReferenceBlueprintEditor.SetTrackIgnored(blueprint, trackId, !track.Ignored);
    });

    private void ResizeReferenceSection(string sectionId, int delta) => MutateReferenceBlueprint("Resize reference section", blueprint =>
    {
        ReferenceSectionProfile section = blueprint.Form.Sections.First(item => item.Id == sectionId);
        ReferenceBlueprintEditor.ResizeSection(blueprint, sectionId, Math.Clamp(section.LengthBars + delta, 1, 64));
    });

    private void SplitReferenceSection(string sectionId) => MutateReferenceBlueprint("Split reference section", blueprint =>
    {
        ReferenceSectionProfile section = blueprint.Form.Sections.First(item => item.Id == sectionId);
        if (section.LengthBars < 2) throw new InvalidOperationException("A one-bar section cannot be split.");
        ReferenceBlueprintEditor.SplitSection(blueprint, sectionId, Math.Max(1, section.LengthBars / 2));
    });

    private void MergeReferenceSection(string sectionId) => MutateReferenceBlueprint("Merge reference sections", blueprint =>
        ReferenceBlueprintEditor.MergeSectionWithNext(blueprint, sectionId));

    private void SetReferencePreservation(ReferenceBlueprintDimension dimension, double amount) => MutateReferenceBlueprint("Set reference preservation", blueprint =>
        ReferenceBlueprintEditor.SetPreservation(blueprint, dimension, amount));

    private void SetReferenceOriginality(ReferenceOriginalityPolicy policy) => MutateReferenceBlueprint("Set reference originality", blueprint =>
        blueprint.Generation.OriginalityPolicy = policy);

    private void MutateReferenceBlueprint(string historyLabel, Action<ReferenceCompositionBlueprint> mutation)
    {
        ReferenceCompositionBlueprint blueprint = _composerProject.ReferenceAnalysis.ActiveBlueprint;
        if (string.IsNullOrWhiteSpace(blueprint.Id))
        {
            _status = "ANALYZE OR LOAD A REFERENCE BLUEPRINT FIRST";
            return;
        }
        try
        {
            _history.Capture(_composerProject, historyLabel);
            mutation(blueprint);
            ReferenceBlueprintEditor.Normalize(blueprint);
            _composerProject.ReferenceAnalysis.AnalysisRevision++;
            _composerProject.ReferenceAnalysis.ActiveBlueprintId = blueprint.Id;
            _composerProject.ReferenceAnalysis.SavedBlueprints.RemoveAll(item => item.Id.Equals(blueprint.Id, StringComparison.Ordinal));
            _composerProject.ReferenceAnalysis.SavedBlueprints.Add(ReferenceBlueprintSerializer.Clone(blueprint));
            _project = _composerProject;
            _referenceRadio?.Dispose();
            _referenceRadio = null;
            _status = historyLabel.ToUpperInvariant();
        }
        catch (Exception exception)
        {
            _status = historyLabel.ToUpperInvariant() + " FAILED: " + exception.Message;
        }
    }

    private static int Mod(int value, int modulus) => (value % modulus + modulus) % modulus;

    private static string SanitizeFileName(string value)
    {
        char[] invalid = Path.GetInvalidFileNameChars();
        string result = new(value.Select(character => invalid.Contains(character) ? '-' : character).ToArray());
        return string.IsNullOrWhiteSpace(result) ? "reference-blueprint" : result.Trim();
    }

    private void NewUniverseFromWorkbench()
    {
        try
        {
            _history.Capture(_composerProject, "Create randomized universe");
            AudioProjectSettings audio = CloneAudioSettings(_composerProject.Audio);
            TotalRandomizationSettings settings = _composerProject.Orchestration.Randomization;
            IReadOnlyList<RandomizationDomain> lockedDomains = settings.Locks.GetLockedDomains();
            ProjectDocument generated;
            if (lockedDomains.Count == 0)
            {
                InstrumentCatalogDocument catalog = CompositionRandomizer.CloneCatalog(_composerProject.Orchestration.Catalog);
                generated = _compositionRandomizer.CreateNewUniverse(settings, catalog);
                generated.Audio = audio;
                _composerProject = generated;
            }
            else
            {
                _compositionRandomizer.RandomizeDomain(_composerProject, RandomizationDomain.Everything);
                _composerProject.Audio = audio;
                generated = _composerProject;
            }
            _project = generated;
            _seed = generated.MasterSeed;
            _selectedRoleIndex = 0;
            _studioSelectedTrackIndex = 0;
            RefreshRealtimeAudio(preservePosition: false, auditionTick: 0);
            _status = lockedDomains.Count == 0
                ? $"NEW UNIVERSE {generated.MasterSeed}: {generated.Title.ToUpperInvariant()} / {generated.Orchestration.Genome.EnsembleArchetypeId.ToUpperInvariant()}"
                : $"LOCK-PRESERVING UNIVERSE VARIATION / KEPT {string.Join(", ", lockedDomains).ToUpperInvariant()}";
        }
        catch (Exception exception)
        {
            _status = "NEW UNIVERSE FAILED: " + Truncate(exception.Message, 92);
        }
    }

    private void RandomizeDomainFromWorkbench(RandomizationDomain domain)
    {
        try
        {
            _history.Capture(_composerProject, "Randomize " + domain);
            _compositionRandomizer.RandomizeDomain(_composerProject, domain);
            _project = _composerProject;
            _seed = _project.MasterSeed;
            RefreshRealtimeAudio(preservePosition: false, auditionTick: _project.Audio.AutoAuditionAfterEdit ? 0 : null);
            _status = $"RANDOMIZED {domain.ToString().ToUpperInvariant()} / {_project.Orchestration.LastCoverage.UsedPresetCount} UNIQUE PRESETS";
        }
        catch (Exception exception)
        {
            _status = $"{domain.ToString().ToUpperInvariant()} RANDOMIZATION FAILED: " + Truncate(exception.Message, 82);
        }
    }

    private void ReorchestrateFromWorkbench()
    {
        try
        {
            _history.Capture(_composerProject, "Rebuild procedural orchestration");
            _composer.RegenerateAdvanced(_composerProject);
            _project = _composerProject;
            RefreshRealtimeAudio(preservePosition: false, auditionTick: _project.Audio.AutoAuditionAfterEdit ? 0 : null);
            _status = $"ORCHESTRATION SEARCH COMPLETE: {_project.Orchestration.LastCoverage.UsedPresetCount} UNIQUE PRESETS / {_project.Orchestration.SectionPlans.Sum(item => item.Assignments.Count)} ASSIGNMENTS";
        }
        catch (Exception exception)
        {
            _status = "ORCHESTRATION SEARCH FAILED: " + Truncate(exception.Message, 90);
        }
    }

    private void RescanOrchestrationCatalog()
    {
        try
        {
            string path = _composerProject.Audio.SoundFontPath;
            if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
            {
                _composerProject.Orchestration.Catalog = PresetCatalogFactory.CreateGeneralMidiFallback();
                _status = "NO SOUNDFONT FILE IS ACTIVE; RESTORED COMPLETE GENERAL MIDI CATALOG";
            }
            else
            {
                InstrumentCatalogDocument scanned = _soundFontManager.ReadPresetCatalog(path);
                MergePresetPreferences(_composerProject.Orchestration.Catalog, scanned);
                _composerProject.Orchestration.Catalog = scanned;
                _status = $"SCANNED {scanned.Presets.Count} PRESETS FROM {Path.GetFileName(path).ToUpperInvariant()}";
            }
            _composer.RegenerateAdvanced(_composerProject);
            _project = _composerProject;
            RefreshRealtimeAudio(preservePosition: false);
        }
        catch (Exception exception)
        {
            _status = "SOUNDFONT PRESET SCAN FAILED: " + Truncate(exception.Message, 90);
        }
    }

    private void ProfileOrchestrationCatalog()
    {
        try
        {
            string path = _composerProject.Audio.SoundFontPath;
            if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
            {
                _status = "A REAL SF2/SF3 FILE IS REQUIRED FOR AUDIO PROFILING";
                return;
            }
            _status = "PROFILING UP TO 32 SOUNDFONT PRESETS...";
            InstrumentCatalogDocument profiled = new PresetAudioProfiler().Profile(
                path,
                CompositionRandomizer.CloneCatalog(_composerProject.Orchestration.Catalog),
                32);
            MergePresetPreferences(_composerProject.Orchestration.Catalog, profiled);
            _composerProject.Orchestration.Catalog = profiled;
            _composer.RegenerateAdvanced(_composerProject);
            _project = _composerProject;
            RefreshRealtimeAudio(preservePosition: false);
            _status = $"PROFILED {profiled.Presets.Count(item => item.WasAudioProfiled)} PRESETS; ORCHESTRATION REBUILT";
        }
        catch (Exception exception)
        {
            _status = "PRESET PROFILING FAILED: " + Truncate(exception.Message, 88);
        }
    }

    private void SetOrchestrationMode(OrchestrationRandomizationMode mode)
    {
        if (_composerProject.Orchestration.Randomization.Mode == mode) return;
        _history.Capture(_composerProject, "Change orchestration randomization mode");
        _composerProject.Orchestration.Randomization.Mode = mode;
        ReorchestrateWithoutHistory();
        _status = $"ORCHESTRATION MODE {mode.ToString().ToUpperInvariant()}";
    }

    private void SetExplorationMode(PresetExplorationMode mode)
    {
        if (_composerProject.Orchestration.Randomization.Exploration == mode) return;
        _history.Capture(_composerProject, "Change preset exploration mode");
        _composerProject.Orchestration.Randomization.Exploration = mode;
        _composerProject.Orchestration.Randomization.FavorCompleteSoundFontCoverage = mode == PresetExplorationMode.SoundFontExpedition;
        ReorchestrateWithoutHistory();
        _status = $"PRESET EXPLORATION {mode.ToString().ToUpperInvariant()}";
    }

    private void SetSurprise(int surprise)
    {
        int value = Math.Clamp(surprise, 0, 100);
        if (_composerProject.Orchestration.Randomization.Surprise == value) return;
        _history.Capture(_composerProject, "Change orchestration surprise");
        _composerProject.Orchestration.Randomization.Surprise = value;
        _composerProject.Orchestration.Randomization.SurpriseBudget = Math.Clamp(10 + value, 10, 110);
        ReorchestrateWithoutHistory();
        _status = $"SURPRISE {value}% / BUDGET {_composerProject.Orchestration.Randomization.SurpriseBudget}";
    }

    private void ToggleRandomizationDomainLock(RandomizationDomain domain)
    {
        if (domain == RandomizationDomain.Everything) return;
        RandomizationLockSettings locks = _composerProject.Orchestration.Randomization.Locks;
        bool next = !locks.IsLocked(domain);
        _history.Capture(_composerProject, $"{(next ? "Lock" : "Unlock")} {domain} randomization");
        locks.SetLocked(domain, next);
        _status = $"{domain.ToString().ToUpperInvariant()} RANDOMIZATION {(next ? "LOCKED" : "UNLOCKED")}";
    }

    private void TogglePresetFavorite(string key)
    {
        InstrumentPresetDescriptor? preset = FindPreset(key);
        if (preset is null) return;
        _history.Capture(_composerProject, "Toggle preset favorite");
        preset.IsFavorite = !preset.IsFavorite;
        _status = $"{preset.Name.ToUpperInvariant()} {(preset.IsFavorite ? "FAVORITED" : "REMOVED FROM FAVORITES")}";
    }

    private void TogglePresetExcluded(string key)
    {
        InstrumentPresetDescriptor? preset = FindPreset(key);
        if (preset is null) return;
        if (!preset.IsExcluded && _composerProject.Orchestration.Catalog.EnabledPresetCount <= 1)
        {
            _status = "THE FINAL ENABLED PRESET CANNOT BE EXCLUDED";
            return;
        }
        _history.Capture(_composerProject, "Toggle preset exclusion");
        preset.IsExcluded = !preset.IsExcluded;
        ReorchestrateWithoutHistory();
        _status = $"{preset.Name.ToUpperInvariant()} {(preset.IsExcluded ? "EXCLUDED" : "ENABLED")}";
    }

    private void AuditionPreset(string key, PresetAuditionPhraseKind phrase)
    {
        InstrumentPresetDescriptor? preset = FindPreset(key);
        if (preset is null) return;
        try
        {
            ProjectDocument preview = ProjectSerializer.Clone(_composerProject);
            SongTrack track = new()
            {
                Id = SeedDerivation.StableId("preset-audition-track", preview.MasterSeed, preset.Key, phrase.ToString()),
                Name = $"{preset.Name} {phrase}",
                Role = preset.IsDrumKit ? TrackRole.Drums : TrackRole.Lead,
                MidiChannel = preset.IsDrumKit ? 9 : 0,
                GeneralMidiProgram = preset.Program,
                MidiBank = preset.Bank,
                PresetKey = preset.Key,
                SoundFontId = preset.SoundFontId,
                IsPercussion = preset.IsDrumKit,
                Clips = new List<SongClip>
                {
                    PresetAuditionPhraseFactory.Create(preview.MasterSeed, preset, phrase, preview.Song.TicksPerQuarterNote)
                }
            };
            preview.Song.Tracks = new List<SongTrack> { track };
            preview.Song.Sections.Clear();
            PresetUsageRecord? usage = _composerProject.Orchestration.UsageHistory.FirstOrDefault(item =>
                item.PresetKey.Equals(key, StringComparison.OrdinalIgnoreCase));
            if (usage is null)
            {
                usage = new PresetUsageRecord { PresetKey = key };
                _composerProject.Orchestration.UsageHistory.Add(usage);
            }
            usage.AuditionCount++;
            _audioEngine.ReplaceSong(preview, preservePosition: false, auditionFromTick: 0);
            _audioEngine.Play();
            _pcmStreamer.ResetQueuedAudio(resume: true);
            _status = $"AUDITIONING {phrase.ToString().ToUpperInvariant()} / B{preset.Bank} P{preset.Program + 1} {preset.Name.ToUpperInvariant()}";
        }
        catch (Exception exception)
        {
            _status = "PRESET AUDITION FAILED: " + Truncate(exception.Message, 90);
        }
    }

    private void CyclePresetFamily(string key, int delta)
    {
        InstrumentPresetDescriptor? preset = FindPreset(key);
        if (preset is null) return;
        _history.Capture(_composerProject, "Edit preset family");
        InstrumentFamily[] values = Enum.GetValues<InstrumentFamily>();
        int index = Array.IndexOf(values, preset.Family);
        index = (index + delta) % values.Length;
        if (index < 0) index += values.Length;
        preset.Family = values[index];
        ReorchestrateWithoutHistory();
        _status = $"{preset.Name.ToUpperInvariant()} CLASSIFIED AS {preset.Family.ToString().ToUpperInvariant()}";
    }

    private void TogglePresetTag(string key, string tag)
    {
        InstrumentPresetDescriptor? preset = FindPreset(key);
        if (preset is null || string.IsNullOrWhiteSpace(tag)) return;
        _history.Capture(_composerProject, "Edit preset tags");
        int existing = preset.Tags.FindIndex(item => item.Equals(tag, StringComparison.OrdinalIgnoreCase));
        if (existing >= 0) preset.Tags.RemoveAt(existing);
        else preset.Tags.Add(tag.Trim().ToLowerInvariant());
        preset.Tags = preset.Tags.Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(item => item, StringComparer.OrdinalIgnoreCase).ToList();
        ReorchestrateWithoutHistory();
        _status = $"{preset.Name.ToUpperInvariant()} TAGS: {string.Join(", ", preset.Tags.Take(8))}";
    }

    private void ReorchestrateWithoutHistory()
    {
        _composer.RegenerateAdvanced(_composerProject);
        _project = _composerProject;
        RefreshRealtimeAudio(preservePosition: false, auditionTick: _project.Audio.AutoAuditionAfterEdit ? 0 : null);
    }

    private InstrumentPresetDescriptor? FindPreset(string key) => _composerProject.Orchestration.Catalog.Presets
        .FirstOrDefault(item => item.Key.Equals(key, StringComparison.OrdinalIgnoreCase));

    private static void MergePresetPreferences(InstrumentCatalogDocument previous, InstrumentCatalogDocument next)
    {
        Dictionary<(int Bank, int Program, string Name), InstrumentPresetDescriptor> old = previous.Presets
            .GroupBy(item => (item.Bank, item.Program, item.Name.ToUpperInvariant()))
            .ToDictionary(group => group.Key, group => group.First());
        foreach (InstrumentPresetDescriptor preset in next.Presets)
        {
            if (old.TryGetValue((preset.Bank, preset.Program, preset.Name.ToUpperInvariant()), out InstrumentPresetDescriptor? existing))
            {
                preset.IsFavorite = existing.IsFavorite;
                preset.IsExcluded = existing.IsExcluded;
                preset.IsEnabled = existing.IsEnabled;
                preset.Family = existing.Family;
                preset.Tags = existing.Tags.ToList();
                preset.SuggestedLowNote = existing.SuggestedLowNote;
                preset.SuggestedHighNote = existing.SuggestedHighNote;
                if (existing.WasAudioProfiled)
                {
                    preset.Timbre = existing.Timbre.Clone();
                    preset.WasAudioProfiled = true;
                }
            }
        }
    }

    private void OptimizeAdvancedFromWorkbench() => RunAdvancedSearch(captureHistory: true);

    private void RunAdvancedSearch(bool captureHistory)
    {
        try
        {
            if (captureHistory) _history.Capture(_composerProject, "Run advanced composition search");
            _composer.RegenerateAdvanced(_composerProject);
            _project = _composerProject;
            _status = $"ADVANCED SEARCH COMPLETE: {_project.AdvancedComposition.ArrangementPlan.Count} SECTIONS, {_project.AdvancedComposition.MotifOccurrences.Count} MOTIF OCCURRENCES";
            RefreshRealtimeAudio(preservePosition: false, auditionTick: _project.Audio.AutoAuditionAfterEdit ? 0 : null);
        }
        catch (Exception exception)
        {
            _status = "ADVANCED SEARCH FAILED: " + Truncate(exception.Message, 90);
        }
    }

    private void ReloadExtensionsFromWorkbench()
    {
        GeneratorPluginHost.Default.Reload(_composerProject.AdvancedComposition.Extensions.PluginSearchPaths);
        StructuredStyleLibrary.ReloadStylePacks(new[] { AppPaths.StylePacks });
        _status = $"EXTENSIONS RELOADED: {GeneratorPluginHost.Default.Generators.Count} GENERATORS, {GeneratorPluginHost.Default.Diagnostics.Count} DIAGNOSTICS";
    }

    private void MutateAdvancedSettings(string label, Action<AdvancedCompositionDocument> mutation)
    {
        _history.Capture(_composerProject, label);
        mutation(_composerProject.AdvancedComposition);
        RunAdvancedSearch(captureHistory: false);
    }

    private void ApplyStylePackFromWorkbench(string styleId)
    {
        _history.Capture(_composerProject, "Apply JSON style pack");
        AudioProjectSettings audioSettings = CloneAudioSettings(_composerProject.Audio);
        _composerProject = _composer.ApplyStyle(_composerProject, styleId);
        _composerProject.Audio = audioSettings;
        _project = _composerProject;
        _selectedRoleIndex = 0;
        _status = $"APPLIED STYLE PACK {styleId.ToUpperInvariant()}";
        RefreshRealtimeAudio(preservePosition: false, auditionTick: _project.Audio.AutoAuditionAfterEdit ? 0 : null);
    }

    private void ApplyHybridStyleFromWorkbench(StyleBlendSettings settings)
    {
        try
        {
            _history.Capture(_composerProject, "Apply hybrid style");
            AudioProjectSettings audioSettings = CloneAudioSettings(_composerProject.Audio);
            _composerProject = _composer.ApplyHybrid(_composerProject, settings);
            _composerProject.Audio = audioSettings;
            _project = _composerProject;
            _selectedRoleIndex = 0;
            _status = $"APPLIED HYBRID {settings.PrimaryPackId.ToUpperInvariant()} / {settings.SecondaryPackId.ToUpperInvariant()} {settings.SecondaryWeight}%";
            RefreshRealtimeAudio(preservePosition: false, auditionTick: _project.Audio.AutoAuditionAfterEdit ? 0 : null);
        }
        catch (Exception exception)
        {
            _status = "HYBRID REJECTED: " + Truncate(exception.Message, 92);
        }
    }

    private void ReloadStylePacksFromWorkbench()
    {
        StructuredStyleLibrary.ReloadStylePacks(new[] { AppPaths.StylePacks });
        _stylePackWorkspace.Update();
        StylePackValidationSummary validation = StructuredStyleLibrary.StylePacks.Validation;
        _status = validation.IsValid
            ? $"STYLE PACKS RELOADED: {validation.ConcretePackCount} READY, {validation.WarningCount} WARNINGS"
            : $"STYLE PACK RELOAD FOUND {validation.ErrorCount} ERRORS AND {validation.WarningCount} WARNINGS";
    }

    private NavigationWorkspace CreateTopWorkspace() => new(
        _choiceMenus,
        SwitchFromTopWorkspace,
        SaveProject,
        LoadProject,
        Undo,
        Redo,
        ExportMidi,
        RenderWav,
        PreviousSeed,
        NextSeed,
        GenerateCurrent,
        ApplyStructuredStyleExact,
        SelectComposerRole,
        ApplyLabPresetExact,
        SelectLabVoice,
        RegenerateForm,
        RegenerateMotif,
        RegenerateSelectedRole,
        RegenerateComposerUnlocked,
        ToggleRoleLock,
        RegenerateSelectedVoice,
        RegenerateLabUnlocked,
        ToggleVoiceLock,
        PlayAudio,
        PauseAudio,
        StopAudio,
        AuditionSelectedClip);

    private ComposerWorkspace CreateComposerWorkspace() => new(
        _choiceMenus,
        ToggleRoleEnabled,
        ToggleRoleLock,
        RegenerateSelectedRole,
        AuditionSelectedComposerRole,
        SetRoleProgramExact,
        SetRoleChannelExact,
        SetRoleMinimumPitchExact,
        SetRoleMaximumPitchExact,
        SetRoleRhythmExact,
        SetRoleDensityExact,
        SetCandidateCountExact,
        SetPhraseBarsExact,
        RegenerateMotif,
        RegenerateForm);

    private StudioWorkspace CreateStudioWorkspace() => new(
        _choiceMenus,
        PlayAudio,
        PauseAudio,
        StopAudio,
        AuditionSelectedClip,
        RenderWav,
        RescanSoundFonts,
        SelectStudioTrack,
        SelectBackend,
        SelectSoundFont,
        SetMasterVolume,
        SeekNormalized,
        SetLoop,
        SetAutoAudition,
        SetSelectedTrackMute,
        SetSelectedTrackSolo,
        SetSelectedTrackVolume,
        SetSelectedTrackPan);

    private GenerationLabWorkspace CreateLabWorkspace() => new(
        _choiceMenus,
        ToggleVoiceEnabled,
        ToggleVoiceLock,
        RegenerateSelectedVoice,
        AuditionSelectedLabVoice,
        SetLabAlgorithm,
        SetLabParameterPreset,
        SelectLabParameter,
        ChangeSelectedLabParameter,
        RestoreSelectedParameterPreset,
        SetPitchTransformExact,
        SetVoiceMinimumPitchExact,
        SetVoiceMaximumPitchExact,
        SetVoiceStepsPerBeatExact,
        SetVoiceGateExact,
        SetVoiceSwingExact,
        SetVoiceProgramExact,
        SetVoiceChannelExact,
        SetVoiceControlEnabled,
        SetVoiceControllerExact);

    private SongTrack? SelectedStudioTrack => _project.Song.Tracks.Count == 0
        ? null
        : _project.Song.Tracks[Math.Clamp(_studioSelectedTrackIndex, 0, _project.Song.Tracks.Count - 1)];

    private void PlayAudio()
    {
        _pcmStreamer.Play();
        _status = string.IsNullOrWhiteSpace(_project.Audio.SoundFontPath)
            ? "PLAYING THROUGH SILENT DIAGNOSTIC BACKEND - ADD AN SF2 OR SF3 SOUNDFONT"
            : "PLAYING IN REAL TIME";
    }

    private void PauseAudio()
    {
        _pcmStreamer.Pause();
        _status = "PLAYBACK PAUSED";
    }

    private void StopAudio()
    {
        _pcmStreamer.Stop();
        _status = "PLAYBACK STOPPED";
    }

    private void TogglePlayback()
    {
        if (_audioEngine.GetDiagnostics().TransportState == AudioTransportState.Playing)
        {
            PauseAudio();
        }
        else
        {
            PlayAudio();
        }
    }

    private void AuditionSelectedComposerRole()
    {
        SongTrack? track = StructuredCompositionService.GetTrack(_project, SelectedRole.Id);
        if (track is null)
        {
            _status = "THIS ROLE IS DISABLED; CLICK ENABLE BEFORE AUDITIONING IT";
            return;
        }
        AuditionTrack(track);
    }

    private void AuditionSelectedLabVoice()
    {
        SongTrack? track = LabGenerationService.GetTrack(_project, SelectedVoice.Id);
        if (track is null)
        {
            _status = "THIS VOICE IS DISABLED; CLICK ENABLE BEFORE AUDITIONING IT";
            return;
        }
        AuditionTrack(track);
    }

    private void AuditionSelectedClip()
    {
        SongTrack? track = SelectedStudioTrack;
        if (track is null || track.Clips.Count == 0)
        {
            _status = "THE SELECTED TRACK HAS NO CLIP TO AUDITION";
            return;
        }

        TempoTimeline tempo = new(_project.Song, _project.Audio.SampleRate);
        long currentTick = tempo.SampleToTick(_audioEngine.GetDiagnostics().PositionSamples);
        SongClip clip = track.Clips.FirstOrDefault(item => item.StartTick <= currentTick && item.EndTick > currentTick)
            ?? track.Clips.FirstOrDefault(item => item.StartTick > currentTick)
            ?? track.Clips[0];
        RefreshRealtimeAudio(preservePosition: false, auditionTick: clip.StartTick);
        _status = $"AUDITIONING {track.Name.ToUpperInvariant()} / {clip.Name.ToUpperInvariant()} WITHOUT RESTARTING THE APPLICATION";
    }

    private void AuditionCurrentSelection()
    {
        SongTrack? track = _mode == WorkspaceMode.Laboratory
            ? LabGenerationService.GetTrack(_project, SelectedVoice.Id)
            : StructuredCompositionService.GetTrack(_project, SelectedRole.Id);
        if (track is null)
        {
            RefreshRealtimeAudio(preservePosition: true);
            return;
        }

        AuditionTrack(track);
    }

    private void AuditionTrack(SongTrack track)
    {
        long? tick = _project.Audio.AutoAuditionAfterEdit
            ? track.Clips.OrderBy(clip => clip.StartTick).FirstOrDefault()?.StartTick
            : null;
        RefreshRealtimeAudio(preservePosition: !tick.HasValue, auditionTick: tick);
    }

    private void RefreshRealtimeAudio(bool preservePosition = true, long? auditionTick = null)
    {
        bool shouldResume = auditionTick.HasValue ||
                            _audioEngine.GetDiagnostics().TransportState == AudioTransportState.Playing;
        if (_audioEngine.SampleRate != _project.Audio.SampleRate)
        {
            _pcmStreamer.Dispose();
            _audioEngine.Dispose();
            _audioEngine = new RealtimeAudioEngine(_project.Audio, FindFluidSynthLibrary());
            _pcmStreamer = new MonoGamePcmStreamer(_audioEngine);
        }

        _audioEngine.ReplaceSong(_project, preservePosition, auditionTick);
        if (shouldResume)
        {
            _audioEngine.Play();
        }
        _pcmStreamer.ResetQueuedAudio(resume: shouldResume);
    }

    private void ConfigureAudioBackend()
    {
        if (_audioEngine.SampleRate != _project.Audio.SampleRate)
        {
            _pcmStreamer.Dispose();
            _audioEngine.Dispose();
            _audioEngine = new RealtimeAudioEngine(_project.Audio, FindFluidSynthLibrary());
            _pcmStreamer = new MonoGamePcmStreamer(_audioEngine);
        }
        else
        {
            _audioEngine.RecreateBackend(_project.Audio, FindFluidSynthLibrary());
        }

        _audioEngine.ReplaceSong(_project, preservePosition: false);
        _pcmStreamer.ResetQueuedAudio(resume: false);
    }

    private void SelectStudioTrack(int index)
    {
        _studioSelectedTrackIndex = Math.Clamp(index, 0, Math.Max(0, _project.Song.Tracks.Count - 1));
        SongTrack? track = SelectedStudioTrack;
        if (track is not null)
        {
            _status = $"MIXER SELECTED {track.Name.ToUpperInvariant()}";
        }
    }

    private void SelectBackend(SynthBackendPreference backend)
    {
        _project.Audio.PreferredBackend = backend;
        PropagateAudioSettings();
        ConfigureAudioBackend();
        _status = $"SYNTH BACKEND PREFERENCE: {backend.ToString().ToUpperInvariant()}";
    }

    private void SelectSoundFont(string path)
    {
        if (!File.Exists(path) || !SoundFontManager.HasSoundFontHeader(path))
        {
            _status = "THE SELECTED FILE IS NOT A VALID RIFF SOUNDFONT";
            return;
        }

        _project.Audio.SoundFontPath = Path.GetFullPath(path);
        PropagateAudioSettings();
        TryAdoptSoundFontCatalog(_composerProject, regenerate: true);
        ConfigureAudioBackend();
        _status = $"LOADED SOUNDFONT {Path.GetFileName(path).ToUpperInvariant()} / {_composerProject.Orchestration.Catalog.Presets.Count} PRESETS";
    }

    private void RescanSoundFonts()
    {
        _soundFonts = _soundFontManager.Scan();
        _status = $"FOUND {_soundFonts.Count} SOUNDFONT FILES IN THE APPLICATION AND USER SOUNDFONT FOLDERS";
    }

    private void SetMasterVolume(double value)
    {
        _project.Audio.MasterVolume = Math.Clamp(value, 0.0, 1.5);
        PropagateAudioSettings();
        _audioEngine.SetMasterVolume(_project.Audio.MasterVolume);
    }

    private void SeekNormalized(double normalized)
    {
        AudioEngineDiagnostics diagnostics = _audioEngine.GetDiagnostics();
        long sample = (long)Math.Round(Math.Clamp(normalized, 0.0, 1.0) * diagnostics.LengthSamples);
        bool resume = diagnostics.TransportState == AudioTransportState.Playing;
        _audioEngine.SeekSamples(sample);
        _pcmStreamer.ResetQueuedAudio(resume);
        _status = $"SEEK {TimeSpan.FromSeconds(sample / (double)Math.Max(1, _project.Audio.SampleRate)):mm\\:ss}";
    }

    private void SetAutoAudition(bool enabled)
    {
        _project.Audio.AutoAuditionAfterEdit = enabled;
        PropagateAudioSettings();
        _status = enabled ? "AUTO AUDITION AFTER EDIT ENABLED" : "AUTO AUDITION AFTER EDIT DISABLED";
    }

    private void SetLoop(bool enabled)
    {
        _project.Audio.LoopEnabled = enabled;
        PropagateAudioSettings();
        _audioEngine.SetLoop(enabled);
        _status = enabled ? "LOOP ENABLED" : "LOOP DISABLED";
    }

    private void SetSelectedTrackMute(bool muted)
    {
        SongTrack? track = SelectedStudioTrack;
        if (track is null) return;
        track.Muted = muted;
        _audioEngine.SetTrackMix(track);
    }

    private void SetSelectedTrackSolo(bool solo)
    {
        SongTrack? track = SelectedStudioTrack;
        if (track is null) return;
        track.Solo = solo;
        _audioEngine.SetTrackMix(track);
    }

    private void SetSelectedTrackVolume(double volume)
    {
        SongTrack? track = SelectedStudioTrack;
        if (track is null) return;
        track.Volume = Math.Clamp(volume, 0.0, 1.5);
        _audioEngine.SetTrackMix(track);
    }

    private void SetSelectedTrackPan(double pan)
    {
        SongTrack? track = SelectedStudioTrack;
        if (track is null) return;
        track.Pan = Math.Clamp(pan, -1.0, 1.0);
        _audioEngine.SetTrackMix(track);
    }

    private void RenderWav()
    {
        try
        {
            string safeTitle = string.Concat(_project.Title.Select(character => Path.GetInvalidFileNameChars().Contains(character) ? '_' : character));
            string path = Path.Combine(AppPaths.Exports, $"{safeTitle}-{_project.MasterSeed}.wav");
            _status = "RENDERING WAV OFFLINE...";
            OfflineRenderResult result = OfflineWavRenderer.Render(_project, path, FindFluidSynthLibrary());
            _status = $"WAV RENDERED WITH {result.BackendName.ToUpperInvariant()} / {result.AudioDuration:mm\\:ss} / PEAK {result.PeakLevel:0.000} / {result.OutputPath.ToUpperInvariant()}";
        }
        catch (Exception exception)
        {
            _status = "WAV RENDER FAILED: " + exception.Message.ToUpperInvariant();
        }
    }

    private void AdoptDefaultSoundFont(ProjectDocument project)
    {
        if (string.IsNullOrWhiteSpace(project.Audio.SoundFontPath) || !File.Exists(project.Audio.SoundFontPath))
        {
            SoundFontDescriptor? defaultFont = _soundFonts.FirstOrDefault(item => item.HeaderValid);
            if (defaultFont is not null)
            {
                project.Audio.SoundFontPath = defaultFont.FullPath;
            }
        }
        TryAdoptSoundFontCatalog(project, regenerate: project.StructuredComposition.Enabled);
    }

    private void TryAdoptSoundFontCatalog(ProjectDocument project, bool regenerate)
    {
        string path = project.Audio.SoundFontPath;
        if (!project.StructuredComposition.Enabled || string.IsNullOrWhiteSpace(path) || !File.Exists(path)) return;
        try
        {
            string fullPath = Path.GetFullPath(path);
            if (project.Orchestration.Catalog.Presets.Count > 0 &&
                project.Orchestration.Catalog.SourcePath.Equals(fullPath, StringComparison.OrdinalIgnoreCase))
            {
                return;
            }
            InstrumentCatalogDocument scanned = _soundFontManager.ReadPresetCatalog(fullPath);
            MergePresetPreferences(project.Orchestration.Catalog, scanned);
            project.Orchestration.Catalog = scanned;
            if (regenerate) _composer.RegenerateAdvanced(project);
        }
        catch (Exception exception)
        {
            project.Orchestration.Diagnostics.Add("SoundFont catalog scan failed: " + exception.Message);
        }
    }

    private void PropagateAudioSettings()
    {
        AudioProjectSettings settings = CloneAudioSettings(_project.Audio);
        _composerProject.Audio = CloneAudioSettings(settings);
        _labProject.Audio = CloneAudioSettings(settings);
    }

    private static AudioProjectSettings CloneAudioSettings(AudioProjectSettings settings) => new()
    {
        PreferredBackend = settings.PreferredBackend,
        SoundFontPath = settings.SoundFontPath,
        SampleRate = settings.SampleRate,
        BufferFrames = settings.BufferFrames,
        QueuedBufferTarget = settings.QueuedBufferTarget,
        MasterVolume = settings.MasterVolume,
        LoopEnabled = settings.LoopEnabled,
        RenderTailSeconds = settings.RenderTailSeconds,
        AutoAuditionAfterEdit = settings.AutoAuditionAfterEdit
    };

    private static string? FindFluidSynthLibrary()
    {
        string[] names = OperatingSystem.IsWindows()
            ? ["libfluidsynth-3.dll", "fluidsynth.dll", "libfluidsynth.dll"]
            : OperatingSystem.IsMacOS()
                ? ["libfluidsynth.3.dylib", "libfluidsynth.dylib"]
                : ["libfluidsynth.so.3", "libfluidsynth.so"];
        foreach (string directory in new[] { AppPaths.Native, Path.Combine(AppContext.BaseDirectory, "Native"), AppContext.BaseDirectory })
        {
            foreach (string name in names)
            {
                string candidate = Path.Combine(directory, name);
                if (File.Exists(candidate))
                {
                    return candidate;
                }
            }
        }

        return null;
    }

    private void SaveProject()
    {
        try
        {
            ProjectSerializer.Save(_project, AppPaths.DefaultProject);
            _status = "SAVED " + AppPaths.DefaultProject.ToUpperInvariant();
        }
        catch (Exception exception)
        {
            _status = "SAVE FAILED: " + exception.Message.ToUpperInvariant();
        }
    }

    private void LoadProject()
    {
        try
        {
            bool wasStudio = _mode == WorkspaceMode.Studio;
            if (!File.Exists(AppPaths.DefaultProject))
            {
                _status = "NO SAVED PROJECT AT DEFAULT PATH";
                return;
            }

            _history.Capture(_project, "Load project");
            ProjectDocument loaded = ProjectSerializer.Load(AppPaths.DefaultProject);
            if (loaded.StructuredComposition.Enabled && loaded.StructuredComposition.Roles.Count > 0)
            {
                _mode = WorkspaceMode.Composer;
                _composerProject = loaded;
            }
            else if (loaded.GenerationLab.Enabled && loaded.GenerationLab.Voices.Count > 0)
            {
                _mode = WorkspaceMode.Laboratory;
                _labProject = loaded;
            }
            else
            {
                loaded = _composer.CreateProject(loaded.MasterSeed);
                _mode = WorkspaceMode.Composer;
                _composerProject = loaded;
                _status = "LOADED LEGACY PROJECT AND UPGRADED IT TO THE CURRENT COMPOSER";
            }

            _project = loaded;
            AdoptDefaultSoundFont(_project);
            _lastMusicalMode = _mode;
            if (wasStudio)
            {
                _mode = WorkspaceMode.Studio;
            }
            _studioWorkspace.SetVisible(_mode == WorkspaceMode.Studio);
            _labWorkspace.SetVisible(_mode == WorkspaceMode.Laboratory);
            _composerWorkspace.SetVisible(_mode == WorkspaceMode.Composer);
            _stylePackWorkspace.SetVisible(_mode == WorkspaceMode.StylePacks);
            _advancedWorkspace.SetVisible(_mode == WorkspaceMode.Advanced);
            _orchestrationWorkspace.SetVisible(_mode == WorkspaceMode.Orchestration);
            _referenceWorkspace.SetVisible(_mode == WorkspaceMode.Reference);
            _seed = loaded.MasterSeed;
            _selectedRoleIndex = 0;
            _selectedVoiceIndex = 0;
            if (_mode == WorkspaceMode.Laboratory) RefreshLabPreview();
            ConfigureAudioBackend();
            if (!_status.StartsWith("LOADED LEGACY", StringComparison.Ordinal))
            {
                _status = "LOADED " + AppPaths.DefaultProject.ToUpperInvariant();
            }
        }
        catch (Exception exception)
        {
            _status = "LOAD FAILED: " + exception.Message.ToUpperInvariant();
        }
    }

    private void ExportMidi()
    {
        try
        {
            string safeTitle = string.Concat(_project.Title.Select(character => Path.GetInvalidFileNameChars().Contains(character) ? '_' : character));
            string path = Path.Combine(AppPaths.Exports, $"{safeTitle}-{_project.MasterSeed}.mid");
            MidiExportResult result = _midiExporter.Export(_project, path);
            _status = $"EXPORTED {result.TrackChunkCount} TRACKS / {result.NoteCount} NOTES / {result.ControlChangeCount} CC TO {result.FilePath.ToUpperInvariant()}";
        }
        catch (Exception exception)
        {
            _status = "MIDI EXPORT FAILED: " + exception.Message.ToUpperInvariant();
        }
    }

    private void Undo()
    {
        if (!_history.CanUndo) return;
        _project = _history.Undo(_project);
        AdoptCurrentProject();
        _status = "UNDO";
    }

    private void Redo()
    {
        if (!_history.CanRedo) return;
        _project = _history.Redo(_project);
        AdoptCurrentProject();
        _status = "REDO";
    }

    private void AdoptCurrentProject()
    {
        bool stayInStudio = _mode == WorkspaceMode.Studio;
        _seed = _project.MasterSeed;
        AdoptDefaultSoundFont(_project);
        if (_project.StructuredComposition.Enabled)
        {
            _lastMusicalMode = WorkspaceMode.Composer;
            _composerProject = _project;
            _selectedRoleIndex = Math.Clamp(_selectedRoleIndex, 0, _project.StructuredComposition.Roles.Count - 1);
        }
        else
        {
            _lastMusicalMode = WorkspaceMode.Laboratory;
            _labProject = _project;
            _selectedVoiceIndex = Math.Clamp(_selectedVoiceIndex, 0, _project.GenerationLab.Voices.Count - 1);
            RefreshLabPreview();
        }

        _mode = stayInStudio ? WorkspaceMode.Studio : _lastMusicalMode;
        _studioWorkspace.SetVisible(_mode == WorkspaceMode.Studio);
        _labWorkspace.SetVisible(_mode == WorkspaceMode.Laboratory);
        _composerWorkspace.SetVisible(_mode == WorkspaceMode.Composer);
        _stylePackWorkspace.SetVisible(_mode == WorkspaceMode.StylePacks);
            _advancedWorkspace.SetVisible(_mode == WorkspaceMode.Advanced);
            _orchestrationWorkspace.SetVisible(_mode == WorkspaceMode.Orchestration);
            _referenceWorkspace.SetVisible(_mode == WorkspaceMode.Reference);
        RefreshRealtimeAudio(preservePosition: false);
    }

    private void RefreshLabPreview()
    {
        _preview = _project.GenerationLab.Enabled && _project.GenerationLab.Voices.Count > 0
            ? _labGenerator.PreviewVoice(_project, SelectedVoice.Id)
            : null;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _pcmStreamer?.Dispose();
            _audioEngine?.Dispose();
            _spriteBatch?.Dispose();
            _pixel?.Dispose();
        }

        base.Dispose(disposing);
    }

    private bool Pressed(KeyboardState current, Keys key) =>
        current.IsKeyDown(key) && !_previousKeyboard.IsKeyDown(key);

    private void DrawRect(Rectangle rectangle, Color color) => _spriteBatch.Draw(_pixel, rectangle, color);

    private void DrawBorder(Rectangle rectangle, Color color)
    {
        DrawRect(new Rectangle(rectangle.X, rectangle.Y, rectangle.Width, 1), color);
        DrawRect(new Rectangle(rectangle.X, rectangle.Bottom - 1, rectangle.Width, 1), color);
        DrawRect(new Rectangle(rectangle.X, rectangle.Y, 1, rectangle.Height), color);
        DrawRect(new Rectangle(rectangle.Right - 1, rectangle.Y, 1, rectangle.Height), color);
    }

    private static string Truncate(string value, int maximum) =>
        value.Length <= maximum ? value : value[..Math.Max(0, maximum - 3)] + "...";
}
