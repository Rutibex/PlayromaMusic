using PlayromaMusic.Core;
using PlayromaMusic.Core.Batch;
using PlayromaMusic.Core.Model;
using PlayromaMusic.Core.Orchestration;
using PlayromaMusic.Core.Persistence;
using PlayromaMusic.Core.Randomness;
using PlayromaMusic.Core.Validation;
using PlayromaMusic.Generators.Batch;
using PlayromaMusic.Generators.Orchestration;
using PlayromaMusic.Generators.Structured;
using PlayromaMusic.Midi;

namespace PlayromaMusic.Tests;

public sealed class OrchestrationTests
{
    [Fact]
    public void GeneralMidiFallbackExposesEveryProgramAndNineDrumKits()
    {
        InstrumentCatalogDocument catalog = PresetCatalogFactory.CreateGeneralMidiFallback();

        Assert.Equal(137, catalog.Presets.Count);
        Assert.Equal(128, catalog.Presets.Count(item => !item.IsDrumKit));
        Assert.Equal(9, catalog.Presets.Count(item => item.IsDrumKit));
        Assert.Equal(137, catalog.Presets.Select(item => item.Key).Distinct(StringComparer.OrdinalIgnoreCase).Count());
        Assert.All(Enumerable.Range(0, 128), program => Assert.Contains(catalog.Presets, item => !item.IsDrumKit && item.Program == program));
    }

    [Fact]
    public void GeneralMidiClassificationProducesRoleUsefulMetadata()
    {
        InstrumentCatalogDocument catalog = PresetCatalogFactory.CreateGeneralMidiFallback();
        InstrumentPresetDescriptor fingerBass = catalog.Presets.Single(item => item.Program == 33 && !item.IsDrumKit);
        InstrumentPresetDescriptor warmPad = catalog.Presets.Single(item => item.Program == 89 && !item.IsDrumKit);

        Assert.Equal(InstrumentFamily.Bass, fingerBass.Family);
        Assert.Contains("low", fingerBass.Tags);
        Assert.Equal(InstrumentFamily.SynthPad, warmPad.Family);
        Assert.Contains("sustaining", warmPad.Tags);
        Assert.InRange(warmPad.Timbre.Sustain, 0.5, 1.0);
    }

    [Fact]
    public void CustomSoundFontNamesOverrideMisleadingProgramFamiliesAndDetectKits()
    {
        InstrumentPresetDescriptor pad = PresetCatalogFactory.Classify("custom", "Custom", 0, 0, "Nebula Warm Pad", false);
        InstrumentPresetDescriptor kit = PresetCatalogFactory.Classify("custom", "Custom", 0, 0, "TR-909 Drum Kit", false);

        Assert.Equal(InstrumentFamily.SynthPad, pad.Family);
        Assert.Contains("warm", pad.Tags);
        Assert.True(kit.IsDrumKit);
        Assert.Equal(InstrumentFamily.Drums, kit.Family);
    }

    [Fact]
    public void RandomizationLocksCanBeSetEnumeratedAndClearedByDomain()
    {
        RandomizationLockSettings locks = new();
        locks.SetLocked(RandomizationDomain.Form, true);
        locks.SetLocked(RandomizationDomain.Instruments, true);

        Assert.True(locks.IsLocked(RandomizationDomain.Form));
        Assert.True(locks.IsLocked(RandomizationDomain.Instruments));
        Assert.Equal(new[] { RandomizationDomain.Form, RandomizationDomain.Instruments }, locks.GetLockedDomains().ToArray());

        locks.SetLocked(RandomizationDomain.Form, false);
        Assert.False(locks.IsLocked(RandomizationDomain.Form));
        Assert.Single(locks.GetLockedDomains());
        Assert.Throws<ArgumentOutOfRangeException>(() => locks.SetLocked(RandomizationDomain.Everything, true));
    }

    [Fact]
    public void CryptographicSeedProvidesAReproducibleSeedAndEntropyToken()
    {
        EntropySeed entropy = CryptographicSeedGenerator.Create();

        Assert.NotEqual(0UL, entropy.Seed);
        Assert.True(entropy.Hex.Length >= 32);
        Assert.True(entropy.Hex.All(Uri.IsHexDigit));
    }

    [Fact]
    public void StructuredGenerationPlansACompleteDeterministicOrchestration()
    {
        StructuredCompositionService service = new();
        ProjectDocument first = service.CreateProject(700700, "pop-modern");
        ProjectDocument second = service.CreateProject(700700, "pop-modern");

        Assert.Equal(first.StructuredComposition.FormPlan.Count, first.Orchestration.SectionPlans.Count);
        Assert.All(first.Orchestration.SectionPlans, section => Assert.NotEmpty(section.Assignments));
        Assert.All(first.Orchestration.SectionPlans.SelectMany(item => item.Assignments), assignment =>
            Assert.Contains(first.Orchestration.Catalog.Presets, preset => preset.Key == assignment.PresetKey));
        Assert.Equal(ProjectFingerprint.Compute(first), ProjectFingerprint.Compute(second));
        Assert.True(ProjectValidator.Validate(first).IsValid);
    }

    [Fact]
    public void OrchestrationUsesProgramChangesAndCanChangeAcrossSections()
    {
        ProjectDocument project = new StructuredCompositionService().CreateProject(81234, "dance-neon-floor");
        ProgramChangeEvent[] changes = project.Song.Tracks.SelectMany(track => track.Clips).SelectMany(clip => clip.ProgramChanges).ToArray();

        Assert.NotEmpty(changes);
        Assert.All(changes, change => Assert.InRange(change.Program, 0, 127));
        Assert.Contains(project.Song.Tracks, track => !string.IsNullOrWhiteSpace(track.PresetKey));
        Assert.True(project.Orchestration.LastCoverage.UsedPresetCount > 0);
    }

    [Fact]
    public void CompositionRandomizerIsDeterministicWhenAnExplicitEntropySeedIsProvided()
    {
        CompositionRandomizer randomizer = new();
        TotalRandomizationSettings settings = new()
        {
            Mode = OrchestrationRandomizationMode.Experimental,
            Exploration = PresetExplorationMode.Underused,
            Surprise = 72,
            SurpriseBudget = 54,
            MaximumStyleSources = 3
        };

        ProjectDocument first = randomizer.CreateNewUniverse(settings, deterministicSeed: 0x123456789ABCDEF0UL);
        ProjectDocument second = randomizer.CreateNewUniverse(settings, deterministicSeed: 0x123456789ABCDEF0UL);

        Assert.Equal(ProjectFingerprint.Compute(first), ProjectFingerprint.Compute(second));
        Assert.NotEmpty(first.Orchestration.Genome.SourceStyleIds);
        Assert.False(string.IsNullOrWhiteSpace(first.Orchestration.Genome.EnsembleArchetypeId));
        Assert.Contains("total-randomizer", first.Tags);
    }

    [Fact]
    public void LocalRandomizerHonorsDomainLocks()
    {
        CompositionRandomizer randomizer = new();
        ProjectDocument project = randomizer.CreateNewUniverse(deterministicSeed: 42);
        string structuralFamily = project.Orchestration.Genome.StructuralFamily;
        string fingerprint = ProjectFingerprint.Compute(project);
        project.Orchestration.Randomization.Locks.Form = true;

        randomizer.RandomizeDomain(project, RandomizationDomain.Form);

        Assert.Equal(structuralFamily, project.Orchestration.Genome.StructuralFamily);
        Assert.Equal(fingerprint, ProjectFingerprint.Compute(project));
    }

    [Fact]
    public void PresetCatalogOverridesCanRetagFavoriteExcludeAndCorrectRanges()
    {
        InstrumentCatalogDocument catalog = PresetCatalogFactory.CreateGeneralMidiFallback();
        InstrumentPresetDescriptor target = catalog.Presets.First(item => !item.IsDrumKit);
        PresetCatalogEditor.Apply(catalog, new PresetOverrideDefinition
        {
            PresetKey = target.Key,
            Family = InstrumentFamily.SynthEffects,
            AddTags = new List<string> { "custom-colour", "bright" },
            RemoveTags = new List<string> { "clear" },
            SuggestedLowNote = 100,
            SuggestedHighNote = 40,
            IsFavorite = true,
            IsExcluded = true,
            Timbre = new TimbreProfile { Attack = 2, Sustain = -1, Brightness = 0.8, Density = 0.7, Percussiveness = 0.6, PitchStability = 0.5, Confidence = 4 }
        });

        Assert.Equal(InstrumentFamily.SynthEffects, target.Family);
        Assert.Contains("custom-colour", target.Tags);
        Assert.DoesNotContain("clear", target.Tags);
        Assert.Equal(40, target.SuggestedLowNote);
        Assert.Equal(100, target.SuggestedHighNote);
        Assert.True(target.IsFavorite);
        Assert.True(target.IsExcluded);
        Assert.True(target.WasAudioProfiled);
        Assert.InRange(target.Timbre.Attack, 0, 1);
        Assert.InRange(target.Timbre.Sustain, 0, 1);
    }

    [Theory]
    [InlineData(PresetAuditionPhraseKind.ChromaticRange)]
    [InlineData(PresetAuditionPhraseKind.Chords)]
    [InlineData(PresetAuditionPhraseKind.BassLine)]
    [InlineData(PresetAuditionPhraseKind.LeadMelody)]
    [InlineData(PresetAuditionPhraseKind.StaccatoPulse)]
    [InlineData(PresetAuditionPhraseKind.SustainedPad)]
    public void AuditionPhraseFactoryBuildsBoundedMusicalTestMaterial(PresetAuditionPhraseKind phrase)
    {
        InstrumentPresetDescriptor preset = PresetCatalogFactory.CreateGeneralMidiFallback().Presets[0];
        SongClip clip = PresetAuditionPhraseFactory.Create(7, preset, phrase);

        Assert.Single(clip.ProgramChanges);
        Assert.NotEmpty(clip.Notes);
        Assert.All(clip.Notes, note =>
        {
            Assert.InRange(note.Pitch, 0, 127);
            Assert.InRange(note.Velocity, 1, 127);
            Assert.True(note.DurationTicks > 0);
            Assert.InRange(note.EndTick, 1, clip.LengthTicks);
        });
    }

    [Fact]
    public void DrumAuditionUsesThePercussionMap()
    {
        InstrumentPresetDescriptor kit = PresetCatalogFactory.CreateGeneralMidiFallback().Presets.First(item => item.IsDrumKit);
        SongClip clip = PresetAuditionPhraseFactory.Create(8, kit, PresetAuditionPhraseKind.DrumPattern);

        Assert.NotEmpty(clip.Notes);
        Assert.Contains(clip.Notes, note => note.Pitch == 36);
        Assert.Contains(clip.Notes, note => note.Pitch == 38);
        Assert.Contains(clip.Notes, note => note.Pitch == 42);
    }

    [Fact]
    public void StyleTraitsAreNumerousAndCompatibilityFilteringRejectsConflicts()
    {
        Assert.True(StyleTraitLibrary.All.Count >= 40);
        StyleTraitDefinition first = StyleTraitLibrary.All.First();
        IReadOnlyList<StyleTraitDefinition> candidates = StyleTraitLibrary.Compatible(new[] { first.Id }, PlayromaMusic.Core.StylePacks.StyleFamily.Hybrid, 100);

        Assert.DoesNotContain(candidates, item => item.Id == first.Id);
        Assert.DoesNotContain(candidates, item => first.Conflicts.Contains(item.Id, StringComparer.OrdinalIgnoreCase));
    }

    [Fact]
    public void EnsembleLibraryProvidesManyRoleBasedArchetypes()
    {
        Assert.True(EnsembleArchetypeLibrary.All.Count >= 12);
        Assert.All(EnsembleArchetypeLibrary.All, archetype =>
        {
            Assert.False(string.IsNullOrWhiteSpace(archetype.Id));
            Assert.NotEmpty(archetype.Slots);
            Assert.Contains(archetype.Slots, slot => slot.Required);
            Assert.All(archetype.Slots, slot => Assert.NotEmpty(slot.Selector.Families));
        });
    }

    [Fact]
    public void SubstitutionDistanceSeparatesNearAndRadicalInstrumentChanges()
    {
        InstrumentCatalogDocument catalog = PresetCatalogFactory.CreateGeneralMidiFallback();
        InstrumentPresetDescriptor piano = catalog.Presets.Single(item => item.Program == 0 && !item.IsDrumKit);
        InstrumentPresetDescriptor electricPiano = catalog.Presets.Single(item => item.Program == 4 && !item.IsDrumKit);
        InstrumentPresetDescriptor helicopter = catalog.Presets.Single(item => item.Program == 125 && !item.IsDrumKit);

        double nearby = InstrumentSubstitutionGraph.Distance(piano, electricPiano);
        double radical = InstrumentSubstitutionGraph.Distance(piano, helicopter);

        Assert.True(nearby < radical);
        Assert.True(InstrumentSubstitutionGraph.MaximumDistanceForSurprise(90) > InstrumentSubstitutionGraph.MaximumDistanceForSurprise(10));
    }

    [Fact]
    public void CoverageAnalyzerReportsCatalogUsageDiversityAndNeverUsedPresets()
    {
        ProjectDocument project = new StructuredCompositionService().CreateProject(7001, "ambient-drifting-light");
        InstrumentCoverageStatistics metrics = InstrumentCoverageAnalyzer.Analyze(project.Orchestration.Catalog, project.Orchestration.SectionPlans, project.Orchestration.UsageHistory);

        Assert.Equal(project.Orchestration.Catalog.EnabledPresetCount, metrics.AvailablePresetCount);
        Assert.True(metrics.UsedPresetCount > 0);
        Assert.InRange(metrics.CoverageRatio, 0, 1);
        Assert.InRange(metrics.DuplicatePresetRate, 0, 1);
        Assert.True(metrics.NeverUsedPresetKeys.Count < metrics.AvailablePresetCount);
    }

    [Fact]
    public void ExpandedStyleCatalogContainsAtLeastThirtyConcreteStylesWithInstrumentSelectors()
    {
        var styles = StructuredStyleLibrary.StylePacks.ConcretePacks;
        Assert.True(styles.Count >= 30);
        Assert.All(styles, pack => Assert.NotEmpty(pack.Roles));
        Assert.All(styles.SelectMany(pack => pack.Roles), role => Assert.NotNull(role.InstrumentSelector));
    }

    [Fact]
    public void RepresentativeFamiliesGenerateValidAndDistinctOrchestrations()
    {
        string[] styles = { "pop-modern", "jazz-after-hours", "dance-neon-floor", "ambient-drifting-light", "algorithmic-recursive-machines" };
        StructuredCompositionService service = new();
        ProjectDocument[] projects = styles.Select((style, index) => service.CreateProject((ulong)(9100 + index), style)).ToArray();

        Assert.All(projects, project => Assert.True(ProjectValidator.Validate(project).IsValid));
        Assert.True(projects.Select(project => project.Orchestration.Genome.EnsembleArchetypeId).Distinct().Count() >= 3);
        Assert.True(projects.SelectMany(project => project.Orchestration.SectionPlans.SelectMany(section => section.Assignments).Select(item => item.PresetKey)).Distinct().Count() > 8);
    }

    [Fact]
    public void SchemaSixProjectMigratesToStageSevenOrchestrationDefaults()
    {
        ProjectDocument current = new StructuredCompositionService().CreateProject(6117, "pop-modern");
        string json = ProjectSerializer.ToJson(current)
            .Replace($"\"schemaVersion\": {BuildInfo.ProjectSchemaVersion}", "\"schemaVersion\": 6")
            .Replace(current.EngineVersion, "0.6.1-stage6-build-fixed");
        Dictionary<string, object?> root = System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, object?>>(json)!;
        root.Remove("orchestration");

        ProjectDocument migrated = ProjectSerializer.FromJson(System.Text.Json.JsonSerializer.Serialize(root));

        Assert.Equal(BuildInfo.ProjectSchemaVersion, migrated.SchemaVersion);
        Assert.NotNull(migrated.Orchestration);
        Assert.Contains("migrated-stage6", migrated.Tags);
    }

    [Fact]
    public void AdvancedRegenerationSynchronizesEditedFormSectionsAndClipBoundaries()
    {
        StructuredCompositionService service = new();
        ProjectDocument project = service.CreateProject(7117, "ambient-drifting-light");
        int startBar = 0;
        foreach (var section in project.StructuredComposition.FormPlan)
        {
            section.LengthBars += 1;
            section.StartBar = startBar;
            startBar += section.LengthBars;
        }

        service.RegenerateAdvanced(project);

        Assert.Equal(project.StructuredComposition.FormPlan.Count, project.Song.Sections.Count);
        foreach (var pair in project.StructuredComposition.FormPlan.Zip(project.Song.Sections))
        {
            Assert.Equal(pair.First.Id, pair.Second.Id);
            Assert.Equal(pair.First.Energy, pair.Second.Energy);
        }
        Assert.All(project.Song.Tracks, track =>
        {
            Assert.Equal(project.Song.Sections.Count, track.Clips.Count);
            foreach (var pair in project.Song.Sections.Zip(track.Clips))
            {
                Assert.Equal(pair.First.StartTick, pair.Second.StartTick);
                Assert.Equal(pair.First.LengthTicks, pair.Second.LengthTicks);
            }
        });
    }

    [Fact]
    public void MidiRoundTripPreservesBankAndProgramChanges()
    {
        string folder = Path.Combine(Path.GetTempPath(), "playroma-orchestration-tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        string midi = Path.Combine(folder, "program-changes.mid");
        try
        {
            ProjectDocument source = new StructuredCompositionService().CreateProject(1455, "synth-pop");
            Assert.NotEmpty(source.Song.Tracks.SelectMany(track => track.Clips).SelectMany(clip => clip.ProgramChanges));
            new MidiExportService().Export(source, midi);
            ProjectDocument imported = new MidiImportService().Import(midi, 1455);

            Assert.NotEmpty(imported.Song.Tracks.SelectMany(track => track.Clips).SelectMany(clip => clip.ProgramChanges));
            Assert.Contains(imported.Song.Tracks, track => track.GeneralMidiProgram != 0 || track.MidiBank != 0);
            Assert.True(ProjectValidator.Validate(imported).IsValid);
        }
        finally
        {
            if (Directory.Exists(folder)) Directory.Delete(folder, true);
        }
    }

    [Fact]
    public void BatchGenerationReportsStageSevenPresetAndOrchestrationMetrics()
    {
        BatchGenerationRequest request = new()
        {
            StartingSeed = 7700,
            SeedCount = 2,
            StyleIds = new List<string> { "pop-modern" },
            MaximumDegreeOfParallelism = 1,
            Expectations = new List<BatchStatisticalExpectation>
            {
                new() { StyleId = "pop-modern", Metric = BatchMetric.PresetCoverageRatio, Minimum = 0.001, Maximum = 1 },
                new() { StyleId = "pop-modern", Metric = BatchMetric.MeanUniquePresetsPerSong, Minimum = 1, Maximum = 64 },
                new() { StyleId = "pop-modern", Metric = BatchMetric.MeanRegisterCollisionRate, Minimum = 0, Maximum = 1 }
            }
        };

        BatchGenerationResult result = new BatchGenerationService().Run(request);
        BatchStyleSummary summary = result.Styles["pop-modern"];

        Assert.Equal(2, result.SuccessCount);
        Assert.True(summary.PresetCoverageRatio > 0);
        Assert.True(summary.MeanUniquePresetsPerSong >= 1);
        Assert.InRange(summary.MeanRegisterCollisionRate, 0, 1);
        Assert.True(result.StatisticalTestsPassed);
    }
}
