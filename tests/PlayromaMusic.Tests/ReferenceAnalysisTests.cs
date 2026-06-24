using System.Text.Json;
using PlayromaMusic.Core;
using PlayromaMusic.Core.Model;
using PlayromaMusic.Core.Persistence;
using PlayromaMusic.Core.ReferenceAnalysis;
using PlayromaMusic.Core.StructuredComposition;
using PlayromaMusic.Core.Validation;
using PlayromaMusic.Generators.ReferenceAnalysis;
using PlayromaMusic.Generators.Structured;
using PlayromaMusic.Generators.StylePacks;
using PlayromaMusic.Midi;
using PlayromaMusic.Midi.ReferenceAnalysis;

namespace PlayromaMusic.Tests;

public sealed class ReferenceAnalysisTests
{
    [Fact]
    public void GeneratedMidiCanBeAnalyzedIntoACompleteBlueprint()
    {
        using TemporaryMidi reference = CreateReferenceMidi(808001, "pop-modern");
        ReferenceCompositionBlueprint blueprint = new ReferenceMidiAnalysisService().Analyze(reference.MidiPath);

        Assert.False(string.IsNullOrWhiteSpace(blueprint.Id));
        Assert.True(blueprint.Form.TotalBars > 0);
        Assert.NotEmpty(blueprint.Form.Sections);
        Assert.NotEmpty(blueprint.Instrumentation.Tracks);
        Assert.NotEmpty(blueprint.Harmony.Events);
        Assert.NotEmpty(blueprint.Rhythm.RoleGrooves);
        Assert.NotEmpty(blueprint.Tension.Points);
        Assert.InRange(blueprint.Confidence.Overall, 0, 1);
        Assert.NotEmpty(blueprint.OriginalitySignature.ExactNoteTokens);
    }

    [Fact]
    public void BlueprintSerializationRoundTripsWithoutLosingAnalysis()
    {
        using TemporaryMidi reference = CreateReferenceMidi(808002, "jazz-after-hours");
        ReferenceCompositionBlueprint source = new ReferenceMidiAnalysisService().Analyze(reference.MidiPath);
        string json = ReferenceBlueprintSerializer.ToJson(source);
        ReferenceCompositionBlueprint restored = ReferenceBlueprintSerializer.FromJson(json);

        Assert.Equal(source.Id, restored.Id);
        Assert.Equal(source.Form.Sections.Count, restored.Form.Sections.Count);
        Assert.Equal(source.Harmony.Events.Count, restored.Harmony.Events.Count);
        Assert.Equal(source.Generation.Preservation.Count, restored.Generation.Preservation.Count);
        Assert.Equal(source.OriginalitySignature.IntervalNGrams, restored.OriginalitySignature.IntervalNGrams);
    }

    [Fact]
    public void BlueprintEditorCanCorrectRolesAndIgnoreTracks()
    {
        using TemporaryMidi reference = CreateReferenceMidi(808003, "dance-neon-floor");
        ReferenceCompositionBlueprint blueprint = new ReferenceMidiAnalysisService().Analyze(reference.MidiPath);
        ReferenceTrackProfile track = blueprint.Instrumentation.Tracks.First();

        ReferenceBlueprintEditor.SetTrackRole(blueprint, track.TrackId, TrackRole.CounterMelody);
        ReferenceBlueprintEditor.SetTrackIgnored(blueprint, track.TrackId, true);

        Assert.Equal(TrackRole.CounterMelody, track.InferredRole);
        Assert.True(track.UserOverrodeRole);
        Assert.True(track.Ignored);
        Assert.Equal(1, track.RoleConfidence);
    }

    [Fact]
    public void BlueprintEditorCanSplitResizeAndMergeSections()
    {
        using TemporaryMidi reference = CreateReferenceMidi(808004, "ambient-drifting-light");
        ReferenceCompositionBlueprint blueprint = new ReferenceMidiAnalysisService().Analyze(reference.MidiPath);
        ReferenceSectionProfile section = blueprint.Form.Sections.First(item => item.LengthBars >= 2);
        int originalCount = blueprint.Form.Sections.Count;
        int originalBars = blueprint.Form.TotalBars;

        ReferenceBlueprintEditor.SplitSection(blueprint, section.Id, Math.Max(1, section.LengthBars / 2));
        Assert.Equal(originalCount + 1, blueprint.Form.Sections.Count);
        Assert.Equal(originalBars, blueprint.Form.TotalBars);
        ReferenceBlueprintEditor.MergeSectionWithNext(blueprint, section.Id);
        Assert.Equal(originalCount, blueprint.Form.Sections.Count);
        ReferenceBlueprintEditor.ResizeSection(blueprint, section.Id, section.LengthBars + 1);
        Assert.Equal(originalBars + 1, blueprint.Form.TotalBars);
    }

    [Fact]
    public void DescendantGenerationIsDeterministicForASeedAndBlueprint()
    {
        using TemporaryMidi reference = CreateReferenceMidi(808005, "pop-modern");
        ReferenceCompositionBlueprint blueprint = new ReferenceMidiAnalysisService().Analyze(reference.MidiPath);
        ReferenceDescendantRequest request = new() { Seed = 123456, ModeOverride = ReferenceGenerationMode.InspiredBy, CandidateCount = 2 };
        ReferenceDescendantGenerator generator = new();

        ReferenceDescendantGenerationResult first = generator.Generate(blueprint, request);
        ReferenceDescendantGenerationResult second = generator.Generate(blueprint, request);

        Assert.Equal(ProjectFingerprint.Compute(first.Project), ProjectFingerprint.Compute(second.Project));
        Assert.Equal(first.Evaluation.QualityScore, second.Evaluation.QualityScore, 10);
        Assert.True(ProjectValidator.Validate(first.Project).IsValid);
        Assert.Equal(blueprint.Id, first.Project.ReferenceAnalysis.ActiveBlueprintId);
    }

    [Fact]
    public void MidiExportUsesPlayableSongWhenReferenceEvaluationMetadataIsInvalid()
    {
        using TemporaryMidi reference = CreateReferenceMidi(808020, "pop-modern");
        ReferenceCompositionBlueprint blueprint = new ReferenceMidiAnalysisService().Analyze(reference.MidiPath);
        ProjectDocument project = new ReferenceDescendantGenerator().Generate(blueprint, new ReferenceDescendantRequest
        {
            Seed = 808021,
            ModeOverride = ReferenceGenerationMode.CloseVariation,
            CandidateCount = 1
        }).Project;
        project.ReferenceAnalysis.RecentDescendants[0].QualityScore = double.NaN;
        Assert.False(ProjectValidator.Validate(project).IsValid);

        string directory = Path.Combine(Path.GetTempPath(), "PlayromaMusic.Stage8.ExportTests", Guid.NewGuid().ToString("N"));
        string midiPath = Path.Combine(directory, "playable-descendant.mid");
        try
        {
            MidiExportResult result = new MidiExportService().Export(project, midiPath);
            MidiInspectionSummary summary = MidiInspectionService.Inspect(midiPath);
            int playableNotes = project.Song.Tracks.Where(track => !track.Muted).Sum(track => track.NoteCount);

            Assert.True(File.Exists(result.FilePath));
            Assert.Equal(playableNotes, summary.NoteCount);
            Assert.True(summary.TrackChunkCount > 1);
        }
        finally
        {
            try { Directory.Delete(directory, recursive: true); }
            catch { }
        }
    }

    [Fact]
    public void SingleSectionReferenceGeneratesEvenWhenLongRangeTargetIsThree()
    {
        using TemporaryMidi reference = CreateReferenceMidi(808022, "ambient-drifting-light");
        ReferenceCompositionBlueprint blueprint = new ReferenceMidiAnalysisService().Analyze(reference.MidiPath);
        ReferenceSectionProfile only = blueprint.Form.Sections[0];
        only.StartBar = 0;
        only.LengthBars = Math.Max(1, blueprint.Form.TotalBars);
        only.Kind = FormSectionKind.Bridge;
        blueprint.Form.Sections = [only];
        blueprint.Form.Families =
        [
            new ReferenceSectionFamily
            {
                Id = only.FamilyId,
                Label = only.Label,
                SectionIds = [only.Id],
                InternalSimilarity = 1
            }
        ];
        blueprint.Generation.Preservation[ReferenceBlueprintDimension.Form] = 1;
        blueprint.Generation.Preservation[ReferenceBlueprintDimension.SectionLengths] = 1;
        blueprint.Generation.CandidateCount = 1;

        ProjectDocument descendant = new ReferenceDescendantGenerator().Generate(blueprint, new ReferenceDescendantRequest
        {
            Seed = 808022,
            ModeOverride = ReferenceGenerationMode.CloseVariation,
            CandidateCount = 1
        }).Project;

        ProjectValidationResult validation = ProjectValidator.Validate(descendant);
        Assert.True(validation.IsValid);
        Assert.Single(descendant.StructuredComposition.FormPlan);
        Assert.Single(descendant.AdvancedComposition.MotifOccurrences);
        Assert.True(descendant.AdvancedComposition.MotifOccurrences[0].Required);
        Assert.Contains(validation.Warnings, warning => warning.Contains("effective minimum", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void DifferentDescendantModesProduceDifferentFingerprints()
    {
        using TemporaryMidi reference = CreateReferenceMidi(808006, "jazz-after-hours");
        ReferenceCompositionBlueprint blueprint = new ReferenceMidiAnalysisService().Analyze(reference.MidiPath);
        ReferenceDescendantGenerator generator = new();
        ProjectDocument close = generator.Generate(blueprint, new ReferenceDescendantRequest { Seed = 9, ModeOverride = ReferenceGenerationMode.CloseVariation, CandidateCount = 1 }).Project;
        ProjectDocument radical = generator.Generate(blueprint, new ReferenceDescendantRequest { Seed = 9, ModeOverride = ReferenceGenerationMode.RadicalDescendant, CandidateCount = 1 }).Project;

        Assert.NotEqual(ProjectFingerprint.Compute(close), ProjectFingerprint.Compute(radical));
        Assert.Equal(ReferenceGenerationMode.CloseVariation, close.ReferenceAnalysis.RecentDescendants.First().Mode);
        Assert.Equal(ReferenceGenerationMode.RadicalDescendant, radical.ReferenceAnalysis.RecentDescendants.First().Mode);
    }

    [Fact]
    public void ModeDefaultUsesFaithfulProgramsForCommonReferenceModes()
    {
        ReferenceGenerationPolicy policy = new();

        Assert.Equal(ReferenceInstrumentationPolicy.PreserveSourcePrograms,
            policy.ResolveInstrumentationPolicy(ReferenceGenerationMode.CloseVariation));
        Assert.Equal(ReferenceInstrumentationPolicy.PreserveSourcePrograms,
            policy.ResolveInstrumentationPolicy(ReferenceGenerationMode.InspiredBy));
        Assert.Equal(ReferenceInstrumentationPolicy.PreserveSourcePrograms,
            policy.ResolveInstrumentationPolicy(ReferenceGenerationMode.StructuralRemix));
        Assert.Equal(ReferenceInstrumentationPolicy.Reorchestrate,
            policy.ResolveInstrumentationPolicy(ReferenceGenerationMode.GenreTranslation));
    }

    [Fact]
    public void FaithfulDescendantPreservesDetectedSourcePrograms()
    {
        using TemporaryMidi reference = CreateReferenceMidi(808020, "pop-modern");
        ReferenceCompositionBlueprint blueprint = new ReferenceMidiAnalysisService().Analyze(reference.MidiPath);
        blueprint.Generation.InstrumentationPolicy = ReferenceInstrumentationPolicy.PreserveSourcePrograms;

        ProjectDocument descendant = new ReferenceDescendantGenerator().Generate(blueprint, new ReferenceDescendantRequest
        {
            Seed = 808020,
            ModeOverride = ReferenceGenerationMode.CloseVariation,
            CandidateCount = 1
        }).Project;

        ReferenceTrackProfile[] sourceTracks = blueprint.Instrumentation.Tracks
            .Where(item => !item.Ignored && item.NoteCount > 0)
            .GroupBy(item => item.InferredRole)
            .Select(group => group.OrderByDescending(item => item.RoleConfidence * Math.Log2(item.NoteCount + 2)).First())
            .ToArray();
        Assert.NotEmpty(sourceTracks);
        foreach (ReferenceTrackProfile source in sourceTracks)
        {
            Assert.Contains(descendant.Song.Tracks, track =>
                track.Role == source.InferredRole &&
                track.MidiBank == source.Bank &&
                track.GeneralMidiProgram == source.Program);
        }
    }

    [Fact]
    public void PowerChordReferencesGenerateValidStructuredHarmony()
    {
        using TemporaryMidi reference = CreateReferenceMidi(808021, "arena-rock");
        ReferenceCompositionBlueprint blueprint = new ReferenceMidiAnalysisService().Analyze(reference.MidiPath);
        Assert.NotEmpty(blueprint.Harmony.Events);
        foreach (ReferenceHarmonicEvent harmony in blueprint.Harmony.Events)
            harmony.Quality = ReferenceChordQuality.Power;

        ProjectDocument descendant = new ReferenceDescendantGenerator().Generate(blueprint, new ReferenceDescendantRequest
        {
            Seed = 808021,
            ModeOverride = ReferenceGenerationMode.CloseVariation,
            CandidateCount = 1
        }).Project;

        Assert.True(ProjectValidator.Validate(descendant).IsValid);
        Assert.All(descendant.StructuredComposition.HarmonyPlan, harmony => Assert.InRange(harmony.ChordToneCount, 3, 4));
    }

    [Fact]
    public void SimilarityEvaluatorProducesBoundedFidelityAndOriginalityMetrics()
    {
        using TemporaryMidi reference = CreateReferenceMidi(808007, "algorithmic-recursive-machines");
        ReferenceCompositionBlueprint blueprint = new ReferenceMidiAnalysisService().Analyze(reference.MidiPath);
        ReferenceDescendantGenerationResult generated = new ReferenceDescendantGenerator().Generate(blueprint, new ReferenceDescendantRequest
        {
            Seed = 777,
            ModeOverride = ReferenceGenerationMode.StructuralRemix,
            CandidateCount = 2
        });
        ReferenceDescendantEvaluation evaluation = generated.Evaluation;

        double[] metrics = [evaluation.StructuralMatch, evaluation.HarmonicMatch, evaluation.GrooveMatch, evaluation.ArrangementMatch,
            evaluation.TensionMatch, evaluation.ExactNoteOverlap, evaluation.IntervalNGramOverlap, evaluation.RhythmNGramOverlap,
            evaluation.MotifContourSimilarity, evaluation.ChordProgressionOverlap, evaluation.NoveltyScore, evaluation.QualityScore];
        Assert.All(metrics, value => Assert.InRange(value, 0, 1));
        Assert.False(string.IsNullOrWhiteSpace(evaluation.ProjectFingerprint));
    }

    [Fact]
    public void InfiniteRadioProducesReproducibleButDistinctEpisodes()
    {
        using TemporaryMidi reference = CreateReferenceMidi(808008, "ambient-drifting-light");
        ReferenceCompositionBlueprint blueprint = new ReferenceMidiAnalysisService().Analyze(reference.MidiPath);
        ReferenceDescendantGenerator generator = new();
        string[] first = generator.GenerateInfiniteRadio(blueprint, 5150).Take(3).Select(item => ProjectFingerprint.Compute(item.Project)).ToArray();
        string[] second = generator.GenerateInfiniteRadio(blueprint, 5150).Take(3).Select(item => ProjectFingerprint.Compute(item.Project)).ToArray();

        Assert.Equal(first, second);
        Assert.Equal(3, first.Distinct(StringComparer.Ordinal).Count());
    }

    [Fact]
    public void CorpusAnalysisFindsSharedStatisticsAndClusters()
    {
        using TemporaryMidi first = CreateReferenceMidi(808009, "pop-modern");
        using TemporaryMidi second = CreateReferenceMidi(808010, "jazz-after-hours");
        ReferenceCorpusAnalysisResult result = new ReferenceCorpusAnalysisService().Analyze(new ReferenceCorpusAnalysisRequest
        {
            Name = "Two Reference Corpus",
            MidiPaths = [first.MidiPath, second.MidiPath],
            ClusterCount = 2,
            IgnoreLowConfidenceBlueprints = false
        });

        Assert.Equal(2, result.Blueprints.Count);
        Assert.Equal(2, result.Corpus.BlueprintIds.Count);
        Assert.InRange(result.Corpus.Clusters.Count, 1, 2);
        Assert.True(result.Corpus.MeanTempo > 0);
        Assert.NotEmpty(result.Corpus.RoleWeights);
    }

    [Fact]
    public void CorpusCanExportAnInstallableStylePack()
    {
        using TemporaryMidi first = CreateReferenceMidi(808011, "pop-modern");
        using TemporaryMidi second = CreateReferenceMidi(808012, "dance-neon-floor");
        ReferenceMidiAnalysisService analyzer = new();
        List<ReferenceCompositionBlueprint> blueprints = [analyzer.Analyze(first.MidiPath), analyzer.Analyze(second.MidiPath)];
        ReferenceCorpusProfile corpus = new ReferenceCorpusAnalysisService().AnalyzeBlueprints("Personal Style", blueprints, 2);
        string json = ReferenceCorpusStyleExporter.ExportStylePackJson(corpus, blueprints, "personal-reference-style");
        using JsonDocument document = JsonDocument.Parse(json);

        Assert.Equal("personal-reference-style", document.RootElement.GetProperty("id").GetString());
        Assert.True(document.RootElement.GetProperty("forms").GetProperty("productions").GetArrayLength() > 0);
        Assert.True(document.RootElement.GetProperty("roles").GetArrayLength() > 0);
    }

    [Fact]
    public void ReferenceAnalysisParticipatesInProjectFingerprintAndSchemaEightPersistence()
    {
        using TemporaryMidi reference = CreateReferenceMidi(808013, "pop-modern");
        ProjectDocument project = new StructuredCompositionService().CreateProject(808013, "pop-modern");
        string before = ProjectFingerprint.Compute(project);
        new ReferenceMidiAnalysisService().AnalyzeAndAttach(project, reference.MidiPath);
        string after = ProjectFingerprint.Compute(project);
        string path = Path.Combine(reference.DirectoryPath, "schema8.playroma.json");
        ProjectSerializer.Save(project, path);
        ProjectDocument restored = ProjectSerializer.Load(path);

        Assert.NotEqual(before, after);
        Assert.Equal(BuildInfo.ProjectSchemaVersion, restored.SchemaVersion);
        Assert.Equal(8, restored.SchemaVersion);
        Assert.Equal(project.ReferenceAnalysis.ActiveBlueprintId, restored.ReferenceAnalysis.ActiveBlueprintId);
    }

    [Fact]
    public void BatchGenerationIsDeterministicAndReportsStatisticalMetrics()
    {
        using TemporaryMidi reference = CreateReferenceMidi(808014, "pop-modern");
        ReferenceCompositionBlueprint blueprint = new ReferenceMidiAnalysisService().Analyze(reference.MidiPath);
        ReferenceBatchRequest request = new()
        {
            RootSeed = 1234,
            Count = 3,
            DegreeOfParallelism = 2,
            CandidatesPerSong = 1,
            Modes = [ReferenceGenerationMode.InspiredBy, ReferenceGenerationMode.StructuralRemix],
            Expectations = new ReferenceBatchExpectations
            {
                MaximumFailureRate = 1,
                MinimumMeanStructuralMatch = 0,
                MinimumMeanGrooveMatch = 0,
                MinimumMeanArrangementMatch = 0,
                MinimumMeanNovelty = 0,
                MaximumMeanExactNoteOverlap = 1,
                MaximumMeanIntervalNGramOverlap = 1,
                MinimumOriginalityPassRate = 0
            }
        };
        ReferenceBatchGenerationService service = new();
        ReferenceBatchReport first = service.Run(blueprint, request);
        ReferenceBatchReport second = service.Run(blueprint, request);

        Assert.Equal(3, first.RequestedCount);
        Assert.Equal(3, first.Samples.Count);
        Assert.True(first.PassedExpectations);
        Assert.Equal(first.Samples.Select(item => item.Seed), second.Samples.Select(item => item.Seed));
        Assert.Equal(first.MeanQuality, second.MeanQuality, 10);
    }

    [Fact]
    public void ValidatorRejectsInvalidReferencePreservationAndOverlaps()
    {
        ProjectDocument project = new StructuredCompositionService().CreateProject(808015, "pop-modern");
        project.ReferenceAnalysis.Enabled = true;
        project.ReferenceAnalysis.ActiveBlueprintId = "bad";
        project.ReferenceAnalysis.ActiveBlueprint = new ReferenceCompositionBlueprint
        {
            Id = "bad",
            Form = new ReferenceFormProfile
            {
                TotalBars = 4,
                Sections =
                [
                    new ReferenceSectionProfile { Id = "a", StartBar = 0, LengthBars = 4 },
                    new ReferenceSectionProfile { Id = "b", StartBar = 2, LengthBars = 4 }
                ]
            }
        };
        project.ReferenceAnalysis.ActiveBlueprint.Generation.Preservation[ReferenceBlueprintDimension.Form] = 2;

        ProjectValidationResult report = ProjectValidator.Validate(project);

        Assert.False(report.IsValid);
        Assert.Contains(report.Errors, item => item.Contains("reference", StringComparison.OrdinalIgnoreCase));
    }


    [Fact]
    public void AnalysisUsesTheSourceMeterForHarmonicDurations()
    {
        string directory = Path.Combine(Path.GetTempPath(), "PlayromaMusic.Stage8.Tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try
        {
            ProjectDocument project = new StructuredCompositionService().CreateProject(808016, "jazz-after-hours");
            project.Song.MeterMap = [new MeterChange { Tick = 0, Numerator = 3, Denominator = 4 }];
            string midiPath = Path.Combine(directory, "three-four.mid");
            new MidiExportService().Export(project, midiPath);
            ReferenceCompositionBlueprint blueprint = new ReferenceMidiAnalysisService().Analyze(midiPath);

            Assert.Equal(3, blueprint.Source.MeterNumerator);
            Assert.All(blueprint.Harmony.Events, item => Assert.Equal(0, (int)Math.Round(item.LengthBeats) % 3));
        }
        finally
        {
            try { Directory.Delete(directory, recursive: true); }
            catch { }
        }
    }

    [Fact]
    public void DescendantGenerationCanPreserveMultiBarHarmonicRhythm()
    {
        using TemporaryMidi reference = CreateReferenceMidi(808017, "ambient-drifting-light");
        ReferenceCompositionBlueprint blueprint = new ReferenceMidiAnalysisService().Analyze(reference.MidiPath);
        foreach (ReferenceHarmonicEvent harmony in blueprint.Harmony.Events) harmony.LengthBeats = blueprint.Source.MeterNumerator * 3;
        blueprint.Generation.Preservation[ReferenceBlueprintDimension.HarmonicRhythm] = 1;

        ProjectDocument descendant = new ReferenceDescendantGenerator().Generate(blueprint, new ReferenceDescendantRequest
        {
            Seed = 808017,
            ModeOverride = ReferenceGenerationMode.CloseVariation,
            CandidateCount = 1
        }).Project;

        Assert.Contains(descendant.StructuredComposition.HarmonyPlan, item => item.LengthBars >= 2);
    }

    [Fact]
    public void ExportedCorpusStyleCanBeLoadedByTheNormalStyleCatalog()
    {
        using TemporaryMidi first = CreateReferenceMidi(808018, "pop-modern");
        using TemporaryMidi second = CreateReferenceMidi(808019, "dance-neon-floor");
        ReferenceMidiAnalysisService analyzer = new();
        List<ReferenceCompositionBlueprint> blueprints = [analyzer.Analyze(first.MidiPath), analyzer.Analyze(second.MidiPath)];
        ReferenceCorpusProfile corpus = new ReferenceCorpusAnalysisService().AnalyzeBlueprints("Loadable Personal Style", blueprints, 2);
        string directory = Path.Combine(Path.GetTempPath(), "PlayromaMusic.Stage8.StyleTests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try
        {
            string path = Path.Combine(directory, "loadable-personal-style.style.json");
            File.WriteAllText(path, ReferenceCorpusStyleExporter.ExportStylePackJson(corpus, blueprints, "loadable-personal-style"));
            StylePackCatalog catalog = StylePackCatalog.LoadDefault([directory]);

            Assert.True(catalog.TryGet("loadable-personal-style", out _));
            Assert.DoesNotContain(catalog.Validation.Diagnostics, diagnostic =>
                diagnostic.PackId.Equals("loadable-personal-style", StringComparison.OrdinalIgnoreCase) &&
                diagnostic.Severity == PlayromaMusic.Core.StylePacks.StyleDiagnosticSeverity.Error);
        }
        finally
        {
            try { Directory.Delete(directory, recursive: true); }
            catch { }
        }
    }

    private static TemporaryMidi CreateReferenceMidi(ulong seed, string style)
    {
        string directory = Path.Combine(Path.GetTempPath(), "PlayromaMusic.Stage8.Tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        ProjectDocument project = new StructuredCompositionService().CreateProject(seed, style);
        string midiPath = Path.Combine(directory, "reference.mid");
        new MidiExportService().Export(project, midiPath);
        return new TemporaryMidi(directory, midiPath);
    }

    private sealed class TemporaryMidi(string directoryPath, string midiPath) : IDisposable
    {
        public string DirectoryPath { get; } = directoryPath;
        public string MidiPath { get; } = midiPath;

        public void Dispose()
        {
            try { Directory.Delete(DirectoryPath, recursive: true); }
            catch { }
        }
    }
}
