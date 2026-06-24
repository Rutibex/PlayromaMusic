using PlayromaMusic.Core;
using PlayromaMusic.Core.AdvancedComposition;
using PlayromaMusic.Core.Batch;
using PlayromaMusic.Core.Extensions;
using PlayromaMusic.Core.Model;
using PlayromaMusic.Core.Persistence;
using PlayromaMusic.Core.StructuredComposition;
using PlayromaMusic.Core.StylePacks;
using PlayromaMusic.Core.MusicTheory;
using PlayromaMusic.Core.Validation;
using PlayromaMusic.Generators.Advanced;
using PlayromaMusic.Generators.Batch;
using PlayromaMusic.Generators.Extensions;
using PlayromaMusic.Generators.Neural;
using PlayromaMusic.Generators.Scripting;
using PlayromaMusic.Generators.Structured;
using PlayromaMusic.Generators.StylePacks;
using PlayromaMusic.Midi;

namespace PlayromaMusic.Tests;

public sealed class AdvancedCompositionTests
{
    [Fact]
    public void StructuredProjectBuildsAllAdvancedPlansDeterministically()
    {
        StructuredCompositionService service = new();
        ProjectDocument first = service.CreateProject(606060, "pop-modern");
        ProjectDocument second = service.CreateProject(606060, "pop-modern");

        Assert.True(first.AdvancedComposition.Enabled);
        Assert.NotEmpty(first.AdvancedComposition.TensionCurve);
        Assert.Equal(first.StructuredComposition.FormPlan.Count, first.AdvancedComposition.ArrangementPlan.Count);
        Assert.Equal(first.StructuredComposition.FormPlan.Count, first.AdvancedComposition.MotifOccurrences.Count);
        Assert.Equal(ProjectFingerprint.Compute(first), ProjectFingerprint.Compute(second));
        Assert.True(ProjectValidator.Validate(first).IsValid);
    }

    [Fact]
    public void ConstraintVoicingProducesOrderedBoundedVoicesAndPrefersSmallMotion()
    {
        ConstraintVoicingSolver solver = new();
        ConstraintVoicingSettings settings = new()
        {
            VoiceCount = 4,
            MaximumVoiceLeap = 7,
            MaximumAdjacentSpacing = 15,
            CandidateBudget = 12000
        };
        VoicingSolution first = solver.Solve([48, 52, 55, 59], null, 45, 78, settings);
        VoicingSolution second = solver.Solve([50, 53, 57, 60], first.Pitches, 45, 78, settings);

        Assert.Equal(4, first.Pitches.Count);
        Assert.All(first.Pitches, pitch => Assert.InRange(pitch, 45, 78));
        Assert.True(first.Pitches.Zip(first.Pitches.Skip(1), (a, b) => a < b).All(value => value));
        Assert.True(second.Pitches.Zip(second.Pitches.Skip(1), (a, b) => a < b).All(value => value));
        Assert.True(second.Pitches.Zip(first.Pitches, (a, b) => Math.Abs(a - b)).Average() < 10);
    }

    [Fact]
    public void EvolutionaryArrangementIsDeterministicAndNeverSilencesASection()
    {
        ProjectDocument project = new StructuredCompositionService().CreateProject(7123, "dance-neon-floor");
        EvolutionaryArrangementOptimizer optimizer = new();
        EvolutionaryArrangementSettings settings = new() { PopulationSize = 18, Generations = 12, EliteCount = 3 };
        IReadOnlyList<ArrangementSectionPlan> first = optimizer.Optimize(7123, project.StructuredComposition.FormPlan, project.StructuredComposition.Roles, settings);
        IReadOnlyList<ArrangementSectionPlan> second = optimizer.Optimize(7123, project.StructuredComposition.FormPlan, project.StructuredComposition.Roles, settings);

        Assert.Equal(first.Select(SerializeArrangement), second.Select(SerializeArrangement));
        Assert.All(first, section => Assert.Contains(section.Roles, role => role.Active));
        Assert.Contains(first.Zip(first.Skip(1), (a, b) => ActiveSet(a).SetEquals(ActiveSet(b))).ToArray(), equal => !equal);
    }

    [Fact]
    public void AdaptiveTensionCreatesClimaxAndResolutionWithinBounds()
    {
        ProjectDocument project = new StructuredCompositionService().CreateProject(99, "ambient-drifting-light");
        IReadOnlyList<TensionPoint> curve = project.AdvancedComposition.TensionCurve;
        Assert.NotEmpty(curve);
        Assert.All(curve, point => Assert.InRange(point.Value, 0, 1));
        int climaxBar = curve.OrderByDescending(point => point.Value).First().Bar;
        int totalBars = project.StructuredComposition.FormPlan.Sum(section => section.LengthBars);
        Assert.InRange(climaxBar, totalBars / 3, Math.Max(totalBars / 3, totalBars - 1));
        Assert.True(curve[^1].Value < curve.Max(point => point.Value));
    }

    [Fact]
    public void LongRangeMotifPlanRequiresReturnsAcrossTheWholeForm()
    {
        ProjectDocument project = new StructuredCompositionService().CreateProject(302, "jazz-after-hours");
        LongRangeMotifSettings settings = project.AdvancedComposition.MotifConstraints;
        MotifOccurrencePlan[] required = project.AdvancedComposition.MotifOccurrences.Where(item => item.Required).ToArray();
        Assert.True(required.Length >= settings.MinimumRecurrences);
        Assert.True(project.AdvancedComposition.MotifOccurrences[^1].Required);
        Assert.Contains(project.AdvancedComposition.MotifOccurrences, item => item.OccurrenceIndex > 0);
        int[] requiredIndexes = project.AdvancedComposition.MotifOccurrences
            .Select((item, index) => (item, index))
            .Where(pair => pair.item.Required)
            .Select(pair => pair.index)
            .ToArray();
        Assert.All(requiredIndexes.Zip(requiredIndexes.Skip(1), (a, b) => b - a),
            gap => Assert.InRange(gap, 1, settings.MaximumSectionsBetweenRecurrences));
    }


    [Fact]
    public void LongRangeMotifTargetsClampToShortFormsWithoutInvalidatingTheProject()
    {
        LongRangeMotifPlanner planner = new();
        LongRangeMotifSettings settings = new()
        {
            MinimumRecurrences = 3,
            MaximumSectionsBetweenRecurrences = 3,
            RequireClimacticReturn = true,
            RequireFinalRecall = true
        };
        FormSectionPlan section = new()
        {
            Id = "only-section",
            Symbol = "A",
            Name = "Only section",
            Kind = FormSectionKind.Bridge,
            StartBar = 0,
            LengthBars = 16,
            Energy = 0.7,
            MotifTreatment = MotifTransformationKind.Original
        };
        MotifDefinition motif = new()
        {
            Id = "motif",
            Name = "Motif",
            DegreeOffsets = [0, 2, 4],
            RhythmUnits = [2, 2, 4],
            Accents = [1, 0, 1]
        };

        IReadOnlyList<MotifOccurrencePlan> occurrences = planner.Apply([section], motif, settings);

        Assert.Single(occurrences);
        Assert.True(occurrences[0].Required);

        ProjectDocument project = new StructuredCompositionService().CreateProject(303, "pop-modern");
        project.AdvancedComposition.MotifConstraints.MinimumRecurrences = 64;
        ProjectValidationResult validation = ProjectValidator.Validate(project);
        Assert.True(validation.IsValid);
        Assert.Contains(validation.Warnings, warning => warning.Contains("effective minimum", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void RequiredLongRangeMotifSimilarityActsAsAHardCandidateConstraint()
    {
        PhraseCandidateScorer scorer = new();
        List<NoteEvent> notes =
        [
            new() { Id = "n1", Pitch = 60, StartTick = 0, DurationTicks = 120, Velocity = 80 },
            new() { Id = "n2", Pitch = 62, StartTick = 240, DurationTicks = 120, Velocity = 80 },
            new() { Id = "n3", Pitch = 60, StartTick = 480, DurationTicks = 120, Velocity = 80 },
            new() { Id = "n4", Pitch = 62, StartTick = 720, DurationTicks = 120, Velocity = 80 }
        ];
        HarmonicEventPlan harmony = new() { ScaleDegree = 0, ChordToneCount = 3 };
        PhraseCandidateScore result = scorer.Score(
            1, "section", "lead", 0, 0, notes, [0, 1, 2, 3], PitchClass.C,
            ScaleLibrary.Get(ScaleKind.Major), 48, 84, 960, 240, _ => harmony,
            StyleConstraintProfile.Default, StyleScorerWeights.Default, 0.8);

        Assert.False(result.PassedHardConstraints);
        Assert.Contains(result.Diagnostics, message => message.Contains("long-range motif", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void ExpressionLanguageSupportsVariablesFunctionsAndComparisons()
    {
        MusicalExpressionEngine engine = new();
        double result = engine.Evaluate(
            "if(tension > 0.5, clamp(pitch + octave, 0, 127), pitch)",
            new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase)
            {
                ["tension"] = 0.8,
                ["pitch"] = 60,
                ["octave"] = 12
            });
        Assert.Equal(72, result);
    }

    [Fact]
    public void UserExpressionScriptCanTransformGeneratedNotes()
    {
        StructuredCompositionService service = new();
        ProjectDocument project = service.CreateProject(450, "pop-modern");
        CompositionRoleSettings lead = project.StructuredComposition.Roles.First(role => role.Role == TrackRole.Lead);
        int before = StructuredCompositionService.GetTrack(project, lead.Id)!.Clips.Sum(clip => clip.Notes.Sum(note => note.Velocity));
        project.AdvancedComposition.Scripts.Add(new ExpressionScriptDefinition
        {
            Id = "test-velocity",
            Name = "Test velocity",
            TargetRoleId = lead.Id,
            PitchExpression = "pitch",
            VelocityExpression = "clamp(velocity + 9, 1, 127)",
            DurationExpression = "duration",
            GateExpression = "1"
        });
        service.RegenerateRole(project, lead.Id, forceLocked: true);
        int after = StructuredCompositionService.GetTrack(project, lead.Id)!.Clips.Sum(clip => clip.Notes.Sum(note => note.Velocity));
        Assert.True(after > before);
        Assert.True(ProjectValidator.Validate(project).IsValid);
    }

    [Fact]
    public void ProgrammaticallyRegisteredGeneratorUsesTheSameRoleInterface()
    {
        GeneratorPluginHost.Default.Register(new TestGeneratorPlugin());
        StructuredCompositionService service = new();
        ProjectDocument project = service.CreateProject(5544, "pop-modern");
        CompositionRoleSettings lead = project.StructuredComposition.Roles.First(role => role.Role == TrackRole.Lead);
        lead.GeneratorId = TestGeneratorPlugin.Id;
        service.RegenerateRole(project, lead.Id, forceLocked: true);
        SongTrack track = StructuredCompositionService.GetTrack(project, lead.Id)!;

        Assert.Equal(TestGeneratorPlugin.Id, track.GeneratorId);
        Assert.NotEmpty(track.Clips.SelectMany(clip => clip.Notes));
        Assert.All(track.Clips.SelectMany(clip => clip.Notes), note => Assert.Equal(72, note.Pitch));
    }

    [Fact]
    public void StyleProviderCanAddAStyleWithoutChangingTheCatalogSource()
    {
        GeneratorPluginHost.Default.Register(new TestStyleProvider());
        StylePackCatalog catalog = StylePackCatalog.LoadDefault();
        StructuredStyleDefinition style = catalog.ToStructuredStyle("test-extension-style");
        Assert.Equal("test-extension-style", style.Id);
        Assert.Contains(style.Roles, role => role.GeneratorId == TestGeneratorPlugin.Id);
    }

    [Fact]
    public void NeuralModelIsAdaptedToTheCommonGeneratorContract()
    {
        NeuralGeneratorAdapter adapter = new(new TestNeuralModel(), 0.75, 128);
        GeneratorRequest request = new() { GeneratorId = adapter.Metadata.Id, Role = TrackRole.Lead, RoleId = "lead" };
        Assert.True(adapter.CanGenerate(request));
        ProjectDocument project = new StructuredCompositionService().CreateProject(887, "pop-modern");
        CompositionRoleSettings role = project.StructuredComposition.Roles.First(item => item.Role == TrackRole.Lead);
        GeneratorResult result = adapter.Generate(Context(project, role));
        Assert.Single(result.Notes);
        Assert.Equal(67, result.Notes[0].Pitch);
    }

    [Fact]
    public void MidiExportImportAndStyleAnalysisRoundTripMusicalData()
    {
        string folder = Path.Combine(Path.GetTempPath(), "playroma-stage6-tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        string midi = Path.Combine(folder, "roundtrip.mid");
        try
        {
            ProjectDocument source = new StructuredCompositionService().CreateProject(12345, "jazz-after-hours");
            MidiExportResult exported = new MidiExportService().Export(source, midi);
            ProjectDocument imported = new MidiImportService().Import(midi, 12345);
            var analysis = new MidiStyleAnalysisService().Analyze(imported);

            Assert.True(exported.NoteCount > 0);
            Assert.True(imported.Song.Tracks.Count > 0);
            Assert.Equal(exported.NoteCount, imported.Song.EnumerateNotes().Count());
            Assert.NotEmpty(analysis.StyleScores);
            Assert.False(string.IsNullOrWhiteSpace(analysis.SuggestedStyleId));
            Assert.True(ProjectValidator.Validate(imported).IsValid);
        }
        finally
        {
            if (Directory.Exists(folder)) Directory.Delete(folder, true);
        }
    }

    [Fact]
    public void BatchGenerationReportsReproducibleMetricsAndFingerprints()
    {
        BatchGenerationRequest request = new()
        {
            StartingSeed = 900,
            SeedCount = 3,
            StyleIds = new List<string> { "pop-modern" },
            MaximumDegreeOfParallelism = 1,
            Expectations = new List<BatchStatisticalExpectation>
            {
                new() { StyleId = "pop-modern", Metric = BatchMetric.FailureRate, Minimum = 0, Maximum = 0 },
                new() { StyleId = "pop-modern", Metric = BatchMetric.MeanNotesPerBeat, Minimum = 0.01, Maximum = 32 }
            }
        };
        BatchGenerationService service = new();
        BatchGenerationResult first = service.Run(request);
        BatchGenerationResult second = service.Run(request);

        Assert.Equal(3, first.SuccessCount);
        Assert.Equal(0, first.FailureCount);
        Assert.Equal(first.Samples.Select(item => item.Fingerprint), second.Samples.Select(item => item.Fingerprint));
        Assert.True(first.Styles["pop-modern"].MeanNotesPerBeat > 0);
        Assert.True(first.StatisticalTestsPassed);
        Assert.Equal(2, first.StatisticalTests.Count);
    }

    [Fact]
    public void StageFiveProjectMigratesToCurrentSchemaWithAdvancedAndOrchestrationDefaults()
    {
        ProjectDocument current = new StructuredCompositionService().CreateProject(5150, "pop-modern");
        string json = ProjectSerializer.ToJson(current)
            .Replace($"\"schemaVersion\": {BuildInfo.ProjectSchemaVersion}", "\"schemaVersion\": 5")
            .Replace(current.EngineVersion, "0.5.0-stage5-style-packs");
        Dictionary<string, object?> root = System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, object?>>(json)!;
        root.Remove("advancedComposition");
        root.Remove("orchestration");
        string oldJson = System.Text.Json.JsonSerializer.Serialize(root);

        ProjectDocument migrated = ProjectSerializer.FromJson(oldJson);
        Assert.Equal(BuildInfo.ProjectSchemaVersion, migrated.SchemaVersion);
        Assert.NotNull(migrated.AdvancedComposition);
        Assert.NotNull(migrated.Orchestration);
        Assert.Contains("migrated-stage5", migrated.Tags);
    }

    private static string SerializeArrangement(ArrangementSectionPlan section) =>
        section.SectionId + ":" + string.Join(",", section.Roles.Select(role => $"{role.RoleId}={role.Active}:{role.Intensity}"));

    private static HashSet<string> ActiveSet(ArrangementSectionPlan section) =>
        section.Roles.Where(role => role.Active).Select(role => role.RoleId).ToHashSet(StringComparer.Ordinal);

    private static GeneratorContext Context(ProjectDocument project, CompositionRoleSettings role)
    {
        MeterChange meter = project.Song.MeterMap[0];
        return new GeneratorContext
        {
            Project = project,
            Role = role,
            Sections = project.StructuredComposition.FormPlan,
            Harmony = project.StructuredComposition.HarmonyPlan,
            Motifs = project.StructuredComposition.Motifs,
            Seed = 1,
            TicksPerQuarterNote = project.Song.TicksPerQuarterNote,
            BeatsPerBar = meter.Numerator,
            BeatUnit = meter.Denominator
        };
    }

    public sealed class TestGeneratorPlugin : IMusicGeneratorPlugin
    {
        public const string Id = "tests.constant-lead";
        public PluginMetadata Metadata { get; } = new(Id, "Constant Lead", "1.0", "Tests", "Test generator.");
        public bool CanGenerate(GeneratorRequest request) => request.GeneratorId == Id;
        public GeneratorResult Generate(GeneratorContext context)
        {
            GeneratorResult result = new();
            foreach (FormSectionPlan section in context.Sections)
            {
                result.Notes.Add(new GeneratedNoteData
                {
                    SectionId = section.Id,
                    StartTick = 0,
                    DurationTicks = context.TicksPerQuarterNote,
                    Pitch = 72,
                    Velocity = 90
                });
            }
            return result;
        }
    }

    public sealed class TestStyleProvider : IStylePackSourcePlugin
    {
        public PluginMetadata Metadata { get; } = new("tests.style-provider", "Test Styles", "1.0", "Tests", "Test provider.");
        public IEnumerable<StylePackTextSource> GetStylePacks()
        {
            yield return new StylePackTextSource("""
            {
              "schemaVersion": 1,
              "id": "test-extension-style",
              "name": "Test Extension Style",
              "description": "Style supplied by a test plugin.",
              "version": "1.0",
              "family": "pop",
              "abstract": false,
              "extends": "pop-modern",
              "roles": [
                {
                  "id": "lead",
                  "name": "Plugin lead",
                  "role": "lead",
                  "generatorId": "tests.constant-lead",
                  "rhythmPatternId": "pop-hook"
                }
              ]
            }
            """, "tests/test-extension-style.style.json");
        }
    }

    public sealed class TestNeuralModel : INeuralSequenceModel
    {
        public PluginMetadata Metadata { get; } = new("tests.neural", "Test Neural", "1.0", "Tests", "Fake neural model.");
        public bool Supports(GeneratorRequest request) => request.Role == TrackRole.Lead;
        public GeneratorResult Generate(GeneratorContext context, double temperature, int maximumTokens) => new()
        {
            Notes =
            {
                new GeneratedNoteData
                {
                    SectionId = context.Sections[0].Id,
                    StartTick = 0,
                    DurationTicks = context.TicksPerQuarterNote,
                    Pitch = 67,
                    Velocity = 80
                }
            }
        };
    }
}
