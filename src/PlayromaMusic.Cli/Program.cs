using System.Text.Json;
using System.Text.Json.Serialization;
using PlayromaMusic.Audio.Rendering;
using PlayromaMusic.Audio.SoundFonts;
using PlayromaMusic.Core.AdvancedComposition;
using PlayromaMusic.Core.Analysis;
using PlayromaMusic.Core.Audio;
using PlayromaMusic.Core.Batch;
using PlayromaMusic.Core.GenerationLab;
using PlayromaMusic.Core.Model;
using PlayromaMusic.Core.MusicTheory;
using PlayromaMusic.Core.Orchestration;
using PlayromaMusic.Core.Persistence;
using PlayromaMusic.Core.ReferenceAnalysis;
using PlayromaMusic.Core.StructuredComposition;
using PlayromaMusic.Core.StylePacks;
using PlayromaMusic.Generators.Algorithms;
using PlayromaMusic.Generators.Batch;
using PlayromaMusic.Generators.Extensions;
using PlayromaMusic.Generators.Graphs;
using PlayromaMusic.Generators.Lab;
using PlayromaMusic.Generators.Orchestration;
using PlayromaMusic.Generators.Presets;
using PlayromaMusic.Generators.ReferenceAnalysis;
using PlayromaMusic.Generators.Structured;
using PlayromaMusic.Generators.StylePacks;
using PlayromaMusic.Midi;
using PlayromaMusic.Midi.ReferenceAnalysis;

namespace PlayromaMusic.Cli;

internal static class Program
{
    private static int Main(string[] args)
    {
        try
        {
            if (args.Length == 0 || args[0] is "help" or "--help" or "-h")
            {
                PrintHelp();
                return 0;
            }

            return args[0].ToLowerInvariant() switch
            {
                "compose" or "generate" => Compose(args.Skip(1).ToArray()),
                "inspect-structure" => InspectStructure(args.Skip(1).ToArray()),
                "lab-generate" => LabGenerate(args.Skip(1).ToArray()),
                "verify" => Verify(args.Skip(1).ToArray()),
                "list-styles" => ListStyles(),
                "list-style-packs" => ListStylePacks(),
                "validate-style-packs" => ValidateStylePacks(),
                "hybrid-compose" => HybridCompose(args.Skip(1).ToArray()),
                "list-presets" => ListPresets(),
                "list-algorithms" => ListAlgorithms(),
                "preview" => Preview(args.Skip(1).ToArray()),
                "render-wav" => RenderWav(args.Skip(1).ToArray()),
                "list-soundfonts" => ListSoundFonts(args.Skip(1).ToArray()),
                "import-midi" => ImportMidi(args.Skip(1).ToArray()),
                "analyze-midi" => AnalyzeMidi(args.Skip(1).ToArray()),
                "batch" => BatchGenerate(args.Skip(1).ToArray()),
                "list-plugins" => ListPlugins(args.Skip(1).ToArray()),
                "script-compose" => ScriptCompose(args.Skip(1).ToArray()),
                "new-universe" => NewUniverse(args.Skip(1).ToArray()),
                "randomize-project" => RandomizeProject(args.Skip(1).ToArray()),
                "inspect-orchestration" => InspectOrchestration(args.Skip(1).ToArray()),
                "list-soundfont-presets" => ListSoundFontPresets(args.Skip(1).ToArray()),
                "profile-soundfont" => ProfileSoundFont(args.Skip(1).ToArray()),
                "list-ensembles" => ListEnsembles(),
                "list-traits" => ListTraits(),
                "soundfont-expedition" => SoundFontExpedition(args.Skip(1).ToArray()),
                "edit-preset" => EditPreset(args.Skip(1).ToArray()),
                "apply-preset-overrides" => ApplyPresetOverrides(args.Skip(1).ToArray()),
                "export-preset-overrides" => ExportPresetOverrides(args.Skip(1).ToArray()),
                "set-randomization-locks" => SetRandomizationLocks(args.Skip(1).ToArray()),
                "analyze-reference" => AnalyzeReference(args.Skip(1).ToArray()),
                "inspect-blueprint" => InspectBlueprint(args.Skip(1).ToArray()),
                "generate-descendant" => GenerateDescendant(args.Skip(1).ToArray()),
                "infinite-radio" => InfiniteRadio(args.Skip(1).ToArray()),
                "analyze-corpus" => AnalyzeCorpus(args.Skip(1).ToArray()),
                "export-corpus-style" => ExportCorpusStyle(args.Skip(1).ToArray()),
                "reference-batch" => ReferenceBatch(args.Skip(1).ToArray()),
                _ => UnknownCommand(args[0])
            };
        }
        catch (Exception exception)
        {
            Console.Error.WriteLine("ERROR: " + exception.Message);
            return 1;
        }
    }

    private static int Compose(string[] args)
    {
        Dictionary<string, string> options = ParseOptions(args);
        ulong seed = ParseSeed(options);
        string style = options.GetValueOrDefault("style", StructuredCompositionService.DefaultStyleId);
        string projectPath = options.GetValueOrDefault("project", Path.Combine("artifacts", $"{style}-{seed}.playroma.json"));
        string midiPath = options.GetValueOrDefault("midi", Path.Combine("artifacts", $"{style}-{seed}.mid"));

        ProjectDocument project = new StructuredCompositionService().CreateProject(seed, style);
        ProjectSerializer.Save(project, projectPath);
        MidiExportResult export = new MidiExportService().Export(project, midiPath);

        Console.WriteLine($"Generated: {project.Title}");
        Console.WriteLine($"Style: {project.StructuredComposition.ActiveStyleId}");
        Console.WriteLine($"Form: {string.Join(" ", project.StructuredComposition.FormPlan.Select(section => section.Symbol))}");
        Console.WriteLine($"Seed: {project.MasterSeed}");
        Console.WriteLine($"Key: {project.Song.KeyRoot.ToDisplayName()} {project.Song.Scale}");
        Console.WriteLine($"Sections: {project.StructuredComposition.FormPlan.Count}");
        Console.WriteLine($"Harmony events: {project.StructuredComposition.HarmonyPlan.Count}");
        Console.WriteLine($"Candidates scored: {project.StructuredComposition.CandidateScores.Count}");
        Console.WriteLine($"Notes: {export.NoteCount}");
        Console.WriteLine($"Fingerprint: {export.ProjectFingerprint}");
        Console.WriteLine($"Project: {Path.GetFullPath(projectPath)}");
        Console.WriteLine($"MIDI: {export.FilePath}");
        return 0;
    }

    private static int LabGenerate(string[] args)
    {
        Dictionary<string, string> options = ParseOptions(args);
        ulong seed = ParseSeed(options);
        string preset = options.GetValueOrDefault("preset", LabGenerationService.DefaultPresetId);
        string projectPath = options.GetValueOrDefault("project", Path.Combine("artifacts", $"lab-{preset}-{seed}.playroma.json"));
        string midiPath = options.GetValueOrDefault("midi", Path.Combine("artifacts", $"lab-{preset}-{seed}.mid"));

        ProjectDocument project = new LabGenerationService().CreateProject(seed, preset);
        ProjectSerializer.Save(project, projectPath);
        MidiExportResult export = new MidiExportService().Export(project, midiPath);
        Console.WriteLine($"Generated lab project: {project.Title}");
        Console.WriteLine($"Preset: {project.GenerationLab.ActivePresetId}");
        Console.WriteLine($"Voices: {project.GenerationLab.Voices.Count}");
        Console.WriteLine($"Notes: {export.NoteCount}");
        Console.WriteLine($"Control changes: {export.ControlChangeCount}");
        Console.WriteLine($"MIDI: {export.FilePath}");
        return 0;
    }

    private static int InspectStructure(string[] args)
    {
        Dictionary<string, string> options = ParseOptions(args);
        if (!options.TryGetValue("project", out string? path))
        {
            throw new ArgumentException("inspect-structure requires --project <path>.");
        }

        ProjectDocument project = ProjectSerializer.Load(path);
        if (!project.StructuredComposition.Enabled)
        {
            throw new InvalidOperationException("The project is not a structured composition.");
        }

        StructuredCompositionDocument composition = project.StructuredComposition;
        Console.WriteLine(project.Title);
        Console.WriteLine($"Style: {composition.ActiveStyleId}");
        Console.WriteLine($"Form grammar: {composition.FormGrammarId}");
        Console.WriteLine($"Harmony grammar: {composition.HarmonicGrammarId}");
        Console.WriteLine();
        Console.WriteLine("FORM");
        foreach (FormSectionPlan section in composition.FormPlan)
        {
            Console.WriteLine($"  {section.Symbol,-4} bars {section.StartBar + 1,3}-{section.StartBar + section.LengthBars,3}  {section.Kind,-10} {section.MotifTreatment,-12} energy {section.Energy:0.00}");
        }
        Console.WriteLine();
        Console.WriteLine("HARMONY");
        foreach (HarmonicEventPlan harmony in composition.HarmonyPlan)
        {
            Console.WriteLine($"  bar {harmony.StartBar + 1,3}: degree {harmony.ScaleDegree + 1} {harmony.Function,-11} inv {harmony.Inversion} cadence {harmony.Cadence,-10} tension {harmony.Tension:0.00}");
        }
        Console.WriteLine();
        MotifDefinition motif = composition.Motifs[0];
        Console.WriteLine($"MOTIF: degrees [{string.Join(", ", motif.DegreeOffsets)}] rhythm [{string.Join(", ", motif.RhythmUnits)}]");
        Console.WriteLine($"CANDIDATES: {composition.CandidateScores.Count}; selected {composition.CandidateScores.Count(score => score.Selected)}");
        return 0;
    }

    private static int Verify(string[] args)
    {
        Dictionary<string, string> options = ParseOptions(args);
        if (!options.TryGetValue("midi", out string? midiPath))
        {
            throw new ArgumentException("verify requires --midi <path>.");
        }

        MidiInspectionSummary summary = MidiInspectionService.Inspect(midiPath);
        Console.WriteLine($"File: {summary.FilePath}");
        Console.WriteLine($"Track chunks: {summary.TrackChunkCount}");
        Console.WriteLine($"Notes: {summary.NoteCount}");
        Console.WriteLine($"Control changes: {summary.ControlChangeCount}");
        Console.WriteLine($"PPQ: {summary.TicksPerQuarterNote}");
        Console.WriteLine($"Duration ticks: {summary.DurationTicks}");
        Console.WriteLine($"Multi-track: {summary.IsMultiTrack}");
        return summary.IsMultiTrack && summary.TrackChunkCount >= 2 && summary.NoteCount > 0 ? 0 : 2;
    }

    private static string DisplayStyleFamily(StyleFamily family) => family switch
    {
        StyleFamily.Jrpg => "JRPG",
        StyleFamily.RetroConsole => "Retro Console",
        _ => family.ToString()
    };

    private static int ListStyles()
    {
        foreach (StructuredStyleDefinition style in StructuredStyleLibrary.All)
        {
            Console.WriteLine($"{style.Id,-22} {style.Name} ({style.BeatsPerBar}/{style.BeatUnit}, {style.MinimumTempo}-{style.MaximumTempo} BPM)");
            Console.WriteLine("  " + style.Description);
        }
        return 0;
    }


    private static int ListStylePacks()
    {
        StylePackCatalog catalog = StructuredStyleLibrary.StylePacks;
        foreach (StylePackDefinition pack in catalog.AllPacks)
        {
            Console.WriteLine($"{pack.Id,-42} {DisplayStyleFamily(pack.Family),-14} {(pack.IsAbstract ? "abstract" : "ready"),-8} {pack.Name}");
            Console.WriteLine($"  {pack.MinimumTempo}-{pack.MaximumTempo} BPM  {pack.BeatsPerBar}/{pack.BeatUnit}  forms {pack.FormProductions.Count}  rhythms {pack.RhythmVocabulary.Count}  roles {pack.Roles.Count}");
            Console.WriteLine($"  chain: {string.Join(" -> ", pack.ResolutionChain)}");
            Console.WriteLine("  source: " + pack.Source);
        }
        return 0;
    }

    private static int ValidateStylePacks()
    {
        StylePackValidationSummary validation = StructuredStyleLibrary.StylePacks.Validation;
        Console.WriteLine($"Sources: {validation.SourceDocumentCount}");
        Console.WriteLine($"Resolved: {validation.ResolvedPackCount}");
        Console.WriteLine($"Concrete: {validation.ConcretePackCount}");
        Console.WriteLine($"Errors: {validation.ErrorCount}; warnings: {validation.WarningCount}");
        foreach (StylePackDiagnostic diagnostic in validation.Diagnostics)
        {
            Console.WriteLine($"{diagnostic.Severity,-11} {diagnostic.PackId,-32} {diagnostic.Message}");
            if (diagnostic.Severity != StyleDiagnosticSeverity.Information)
            {
                Console.WriteLine("  " + diagnostic.Source);
            }
        }
        return validation.IsValid ? 0 : 3;
    }

    private static int HybridCompose(string[] args)
    {
        Dictionary<string, string> options = ParseOptions(args);
        ulong seed = ParseSeed(options);
        string primary = options.GetValueOrDefault("primary", "pop-modern");
        string secondary = options.GetValueOrDefault("secondary", "jazz-after-hours");
        int weight = int.TryParse(options.GetValueOrDefault("weight", "35"), out int parsedWeight)
            ? Math.Clamp(parsedWeight, 0, 100)
            : 35;
        StyleBlendSettings settings = new()
        {
            Enabled = true,
            PrimaryPackId = primary,
            SecondaryPackId = secondary,
            SecondaryWeight = weight,
            BlendForms = !options.ContainsKey("no-forms"),
            BlendHarmony = !options.ContainsKey("no-harmony"),
            BlendRhythms = !options.ContainsKey("no-rhythms"),
            BlendInstruments = !options.ContainsKey("no-instruments"),
            BlendScoring = !options.ContainsKey("no-scoring")
        };
        string projectPath = options.GetValueOrDefault("project", Path.Combine("artifacts", $"hybrid-{primary}-{secondary}-{weight}-{seed}.playroma.json"));
        string midiPath = options.GetValueOrDefault("midi", Path.Combine("artifacts", $"hybrid-{primary}-{secondary}-{weight}-{seed}.mid"));
        ProjectDocument project = new StructuredCompositionService().CreateHybridProject(seed, settings);
        ProjectSerializer.Save(project, projectPath);
        MidiExportResult export = new MidiExportService().Export(project, midiPath);
        Console.WriteLine($"Generated hybrid: {project.Title}");
        Console.WriteLine($"Blend: {primary} {100 - weight}% / {secondary} {weight}%");
        Console.WriteLine($"Resolved packs: {string.Join(", ", project.StructuredComposition.ResolvedStylePackIds)}");
        Console.WriteLine($"Notes: {export.NoteCount}");
        Console.WriteLine($"Project: {Path.GetFullPath(projectPath)}");
        Console.WriteLine($"MIDI: {export.FilePath}");
        return 0;
    }

    private static int ListPresets()
    {
        foreach (LabPresetDefinition preset in LabPresetLibrary.All)
        {
            Console.WriteLine($"{preset.Id,-28} {preset.Name} ({preset.Voices.Count} voices)");
            Console.WriteLine("  " + preset.Description);
        }
        return 0;
    }

    private static int ListAlgorithms()
    {
        foreach (AlgorithmKind algorithm in Enum.GetValues<AlgorithmKind>())
        {
            string presetNames = string.Join(", ", AlgorithmParameterPresetLibrary.GetFor(algorithm).Select(preset => preset.Name));
            Console.WriteLine($"{algorithm}: {presetNames}");
        }
        return 0;
    }

    private static int Preview(string[] args)
    {
        Dictionary<string, string> options = ParseOptions(args);
        AlgorithmKind algorithm = Enum.TryParse(options.GetValueOrDefault("algorithm", "Lorenz"), true, out AlgorithmKind parsed)
            ? parsed
            : throw new ArgumentException("Unknown algorithm.");
        ulong seed = ParseSeed(options);
        int samples = int.TryParse(options.GetValueOrDefault("samples", "32"), out int parsedSamples) ? Math.Clamp(parsedSamples, 4, 8192) : 32;
        AlgorithmParameterPreset preset = AlgorithmParameterPresetLibrary.GetFor(algorithm).First();
        AlgorithmSeries source = new AlgorithmSourceFactory().Generate(algorithm, seed, samples, preset.Parameters);
        GraphEvaluationResult result = new ValueGraphEvaluator().Evaluate(source, GraphPresetFactory.CreateDefault());
        double[] pitch = ValueGraphEvaluator.Normalize01(result.PitchValues);

        Console.WriteLine("index,primary,secondary,pitch");
        for (int index = 0; index < samples; index++)
        {
            Console.WriteLine($"{index},{source.Primary[index]:0.########},{source.Secondary[index]:0.########},{pitch[index]:0.########}");
        }
        return 0;
    }

    private static int RenderWav(string[] args)
    {
        Dictionary<string, string> options = ParseOptions(args);
        if (!options.TryGetValue("project", out string? projectPath))
        {
            throw new ArgumentException("render-wav requires --project <file.playroma.json>.");
        }

        ProjectDocument project = ProjectSerializer.Load(projectPath);
        if (options.TryGetValue("soundfont", out string? soundFont))
        {
            project.Audio.SoundFontPath = Path.GetFullPath(soundFont);
        }
        if (options.TryGetValue("backend", out string? backend) &&
            Enum.TryParse(backend, ignoreCase: true, out SynthBackendPreference preference))
        {
            project.Audio.PreferredBackend = preference;
        }

        string wavPath = options.GetValueOrDefault(
            "wav",
            Path.ChangeExtension(Path.GetFullPath(projectPath), ".wav"));
        OfflineRenderResult result = OfflineWavRenderer.Render(project, wavPath);
        Console.WriteLine($"WAV: {result.OutputPath}");
        Console.WriteLine($"Backend: {result.BackendName}");
        Console.WriteLine($"SoundFont: {result.SoundFontPath}");
        Console.WriteLine($"Duration: {result.AudioDuration}");
        Console.WriteLine($"Render time: {result.RenderTime}");
        Console.WriteLine($"Peak: {result.PeakLevel:0.0000}");
        return 0;
    }

    private static int ListSoundFonts(string[] args)
    {
        Dictionary<string, string> options = ParseOptions(args);
        List<string> paths = new();
        if (options.TryGetValue("path", out string? path))
        {
            paths.Add(path);
        }
        else
        {
            paths.Add(Path.Combine(AppContext.BaseDirectory, "SoundFonts"));
            paths.Add(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "PlayromaMusic", "SoundFonts"));
        }

        SoundFontManager manager = new(paths);
        IReadOnlyList<SoundFontDescriptor> fonts = manager.Scan();
        foreach (SoundFontDescriptor font in fonts)
        {
            Console.WriteLine($"{(font.HeaderValid ? "OK" : "INVALID"),-7} {font.DisplayName}");
            Console.WriteLine("  " + font.FullPath);
        }

        Console.WriteLine($"Found {fonts.Count} SoundFont file(s).");
        return 0;
    }

    private static int ImportMidi(string[] args)
    {
        Dictionary<string, string> options = ParseOptions(args);
        if (!options.TryGetValue("midi", out string? midiPath))
        {
            throw new ArgumentException("import-midi requires --midi <file.mid>.");
        }
        string projectPath = options.GetValueOrDefault("project", Path.Combine("artifacts", Path.GetFileNameWithoutExtension(midiPath) + ".imported.playroma.json"));
        ProjectDocument project = new MidiImportService().Import(midiPath, options.ContainsKey("seed") ? ParseSeed(options) : null);
        ProjectSerializer.Save(project, projectPath);
        MidiStyleAnalysisReport analysis = new MidiStyleAnalysisService().Analyze(project);
        Console.WriteLine($"Imported {project.Song.Tracks.Count} musical tracks and {project.Song.EnumerateNotes().Count()} notes.");
        Console.WriteLine($"Suggested starting style: {analysis.SuggestedStyleId}");
        Console.WriteLine($"Project: {Path.GetFullPath(projectPath)}");
        return 0;
    }

    private static int AnalyzeMidi(string[] args)
    {
        Dictionary<string, string> options = ParseOptions(args);
        if (!options.TryGetValue("midi", out string? midiPath))
        {
            throw new ArgumentException("analyze-midi requires --midi <file.mid>.");
        }
        MidiStyleAnalysisReport report = new MidiStyleAnalysisService().Analyze(midiPath);
        Console.WriteLine($"Tracks: {report.TrackCount}; notes: {report.NoteCount}");
        Console.WriteLine($"Tempo: {report.EstimatedTempo:0.#} BPM; meter: {report.MeterNumerator}/{report.MeterDenominator}");
        Console.WriteLine($"Density: {report.NotesPerBeat:0.000}; polyphony: {report.Polyphony:0.000}; syncopation: {report.Syncopation:P1}");
        Console.WriteLine($"Pitch range: {report.MinimumPitch}-{report.MaximumPitch}; entropy: {report.PitchClassEntropy:0.000}; repetition: {report.Repetition:P1}");
        Console.WriteLine("Style scores:");
        foreach ((string style, double score) in report.StyleScores.OrderByDescending(pair => pair.Value)) Console.WriteLine($"  {style,-38} {score:0.000}");
        Console.WriteLine($"Suggested starting style: {report.SuggestedStyleId}");
        foreach (string observation in report.Observations) Console.WriteLine("  " + observation);
        if (options.TryGetValue("json", out string? jsonPath))
        {
            string full = Path.GetFullPath(jsonPath);
            Directory.CreateDirectory(Path.GetDirectoryName(full) ?? ".");
            File.WriteAllText(full, JsonSerializer.Serialize(report, new JsonSerializerOptions { WriteIndented = true }));
            Console.WriteLine("Report: " + full);
        }
        return 0;
    }

    private static int BatchGenerate(string[] args)
    {
        Dictionary<string, string> options = ParseOptions(args);
        int count = int.TryParse(options.GetValueOrDefault("count", "100"), out int parsedCount) ? Math.Clamp(parsedCount, 1, 100000) : 100;
        int parallel = int.TryParse(options.GetValueOrDefault("parallel", "1"), out int parsedParallel) ? Math.Clamp(parsedParallel, 1, Environment.ProcessorCount) : 1;
        List<string> styles = options.TryGetValue("styles", out string? styleList)
            ? styleList.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList()
            : new List<string>();
        BatchGenerationRequest request = new()
        {
            StartingSeed = ParseSeed(options),
            SeedCount = count,
            StyleIds = styles,
            MaximumDegreeOfParallelism = parallel,
            KeepFailures = true
        };
        if (options.TryGetValue("expectations", out string? expectationsPath))
        {
            JsonSerializerOptions expectationOptions = new() { PropertyNameCaseInsensitive = true };
            expectationOptions.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.CamelCase));
            request.Expectations = JsonSerializer.Deserialize<List<BatchStatisticalExpectation>>(
                File.ReadAllText(expectationsPath), expectationOptions)
                ?? throw new InvalidDataException("The statistical expectations file did not contain an array.");
        }
        BatchGenerationResult result = new BatchGenerationService().Run(request);
        Console.WriteLine($"Attempts: {result.AttemptCount}; success: {result.SuccessCount}; failure: {result.FailureCount}; duration: {result.Duration}");
        foreach (BatchStyleSummary style in result.Styles.Values.OrderBy(item => item.StyleId, StringComparer.OrdinalIgnoreCase))
        {
            Console.WriteLine($"{style.StyleId,-38} n={style.SampleCount,5} fail={style.FailureCount,4} density={style.MeanNotesPerBeat:0.000}±{style.StandardDeviationNotesPerBeat:0.000} pitch={style.MeanPitch:0.0} range={style.MeanPitchRange:0.0} motif={style.MeanMotifRecurrence:0.00} arrangement={style.MeanArrangementContrast:0.00} presets={style.MeanUniquePresetsPerSong:0.0}/song coverage={style.PresetCoverageRatio:P1} timbre={style.MeanTimbralDiversity:0.00}");
        }
        foreach (BatchStatisticalTestResult test in result.StatisticalTests)
        {
            Console.WriteLine($"  {(test.Passed ? "PASS" : "FAIL"),-4} {test.StyleId} {test.Message}");
        }
        string reportPath = options.GetValueOrDefault("report", Path.Combine("artifacts", $"batch-{request.StartingSeed}-{count}.json"));
        string fullPath = Path.GetFullPath(reportPath);
        Directory.CreateDirectory(Path.GetDirectoryName(fullPath) ?? ".");
        File.WriteAllText(fullPath, JsonSerializer.Serialize(result, new JsonSerializerOptions { WriteIndented = true }));
        Console.WriteLine("Report: " + fullPath);
        return result.FailureCount == 0 && result.StatisticalTestsPassed ? 0 : 4;
    }

    private static int ListPlugins(string[] args)
    {
        Dictionary<string, string> options = ParseOptions(args);
        IEnumerable<string>? paths = options.TryGetValue("path", out string? path) ? new[] { path } : null;
        GeneratorPluginHost.Default.Reload(paths);
        Console.WriteLine("Generator plugins:");
        foreach (var generator in GeneratorPluginHost.Default.Generators.OrderBy(item => item.Metadata.Id, StringComparer.OrdinalIgnoreCase))
        {
            Console.WriteLine($"  {generator.Metadata.Id,-32} {generator.Metadata.Name} v{generator.Metadata.Version} by {generator.Metadata.Author}");
        }
        Console.WriteLine("Diagnostics:");
        foreach (var diagnostic in GeneratorPluginHost.Default.Diagnostics) Console.WriteLine($"  {diagnostic.Severity,-11} {diagnostic.PluginId}: {diagnostic.Message}");
        return GeneratorPluginHost.Default.Diagnostics.Any(item => item.Severity.Equals("Error", StringComparison.OrdinalIgnoreCase)) ? 3 : 0;
    }

    private static int ScriptCompose(string[] args)
    {
        Dictionary<string, string> options = ParseOptions(args);
        if (!options.TryGetValue("script", out string? scriptPath)) throw new ArgumentException("script-compose requires --script <expression-script.json>.");
        ulong seed = ParseSeed(options);
        string style = options.GetValueOrDefault("style", StructuredCompositionService.DefaultStyleId);
        ExpressionScriptDefinition script = JsonSerializer.Deserialize<ExpressionScriptDefinition>(File.ReadAllText(scriptPath), new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
            ?? throw new InvalidDataException("Script JSON did not contain an expression script.");
        ProjectDocument project = new StructuredCompositionService().CreateProject(seed, style);
        project.AdvancedComposition.Scripts.Add(script);
        new StructuredCompositionService().RegenerateUnlocked(project);
        string projectPath = options.GetValueOrDefault("project", Path.Combine("artifacts", $"script-{style}-{seed}.playroma.json"));
        string midiPath = options.GetValueOrDefault("midi", Path.Combine("artifacts", $"script-{style}-{seed}.mid"));
        ProjectSerializer.Save(project, projectPath);
        MidiExportResult export = new MidiExportService().Export(project, midiPath);
        Console.WriteLine($"Applied script '{script.Name}' to {style}; notes: {export.NoteCount}");
        Console.WriteLine("Project: " + Path.GetFullPath(projectPath));
        Console.WriteLine("MIDI: " + export.FilePath);
        return 0;
    }

    private static int NewUniverse(string[] args)
    {
        Dictionary<string, string> options = ParseOptions(args);
        TotalRandomizationSettings settings = ParseRandomizationSettings(options);
        InstrumentCatalogDocument catalog = ReadCatalogOption(options);
        ulong? seed = options.ContainsKey("seed") ? ParseSeed(options) : null;
        ProjectDocument project = new CompositionRandomizer().CreateNewUniverse(settings, catalog, seed);
        string projectPath = options.GetValueOrDefault("project", Path.Combine("artifacts", $"universe-{project.MasterSeed}.playroma.json"));
        string midiPath = options.GetValueOrDefault("midi", Path.Combine("artifacts", $"universe-{project.MasterSeed}.mid"));
        ProjectSerializer.Save(project, projectPath);
        MidiExportResult export = new MidiExportService().Export(project, midiPath);
        Console.WriteLine($"Universe: {project.Title}");
        Console.WriteLine($"Seed: {project.MasterSeed}; entropy: {project.Orchestration.Genome.EntropySeedHex}");
        Console.WriteLine($"Mode: {settings.Mode}; exploration: {settings.Exploration}; surprise: {settings.Surprise}%");
        Console.WriteLine($"Styles: {string.Join(", ", project.Orchestration.Genome.SourceStyleIds)}");
        Console.WriteLine($"Dimensions: {project.Orchestration.Genome.StructuralFamily} / {project.Orchestration.Genome.HarmonicLanguage} / {project.Orchestration.Genome.RhythmicLanguage} / {project.Orchestration.Genome.OrchestrationLanguage}");
        Console.WriteLine($"Ensemble: {project.Orchestration.Genome.EnsembleArchetypeId}; traits: {string.Join(", ", project.Orchestration.Genome.TraitIds)}");
        Console.WriteLine($"Catalog: {project.Orchestration.Catalog.SoundFontName} ({project.Orchestration.Catalog.Presets.Count} presets)");
        Console.WriteLine($"Current orchestration: {project.Orchestration.LastCoverage.UsedPresetCount} unique presets; mean suitability {project.Orchestration.LastCoverage.MeanRoleSuitability:0.00}");
        Console.WriteLine($"Notes: {export.NoteCount}");
        Console.WriteLine("Project: " + Path.GetFullPath(projectPath));
        Console.WriteLine("MIDI: " + export.FilePath);
        return 0;
    }

    private static int RandomizeProject(string[] args)
    {
        Dictionary<string, string> options = ParseOptions(args);
        if (!options.TryGetValue("project", out string? sourcePath)) throw new ArgumentException("randomize-project requires --project <file.playroma.json>.");
        if (!Enum.TryParse(options.GetValueOrDefault("domain", "Everything"), true, out RandomizationDomain domain)) throw new ArgumentException("Unknown randomization domain.");
        ProjectDocument project = ProjectSerializer.Load(sourcePath);
        ApplyLockOptions(project.Orchestration.Randomization.Locks, options);
        new CompositionRandomizer().RandomizeDomain(project, domain);
        string output = options.GetValueOrDefault("out", sourcePath);
        ProjectSerializer.Save(project, output);
        if (options.TryGetValue("midi", out string? midi)) new MidiExportService().Export(project, midi);
        Console.WriteLine($"Randomized {domain}: {project.Title}");
        Console.WriteLine($"Seed: {project.MasterSeed}; fingerprint: {ProjectFingerprint.Compute(project)}");
        Console.WriteLine($"Unique presets: {project.Orchestration.LastCoverage.UsedPresetCount}");
        Console.WriteLine("Project: " + Path.GetFullPath(output));
        return 0;
    }

    private static int InspectOrchestration(string[] args)
    {
        Dictionary<string, string> options = ParseOptions(args);
        if (!options.TryGetValue("project", out string? path)) throw new ArgumentException("inspect-orchestration requires --project <file.playroma.json>.");
        ProjectDocument project = ProjectSerializer.Load(path);
        ProceduralOrchestrationDocument orchestration = project.Orchestration;
        Console.WriteLine(project.Title);
        Console.WriteLine($"Catalog: {orchestration.Catalog.SoundFontName}; {orchestration.Catalog.Presets.Count} presets; {orchestration.Catalog.EnabledPresetCount} enabled");
        Console.WriteLine($"Mode: {orchestration.Randomization.Mode}; exploration: {orchestration.Randomization.Exploration}; surprise: {orchestration.Randomization.Surprise}%");
        Console.WriteLine($"Genome: {orchestration.Genome.Id}; ensemble: {orchestration.Genome.EnsembleArchetypeId}");
        Console.WriteLine($"Traits: {string.Join(", ", orchestration.Genome.TraitIds)}");
        foreach (SectionOrchestrationPlan section in orchestration.SectionPlans)
        {
            Console.WriteLine($"{section.SectionId,-18} energy={section.TargetEnergy:0.00} score={section.EnsembleScore:0.0}");
            foreach (InstrumentAssignmentPlan assignment in section.Assignments.Where(item => item.Active))
                Console.WriteLine($"  {assignment.RoleId,-14} L{assignment.LayerIndex} ch={assignment.MidiChannel + 1,2} bank={assignment.Bank,4} program={assignment.Program + 1,3} {assignment.PresetName} [{assignment.Strategy}] suitability={assignment.SuitabilityScore:0.0}");
        }
        InstrumentCoverageStatistics stats = orchestration.LastCoverage;
        Console.WriteLine($"Coverage: {stats.UsedPresetCount}/{stats.AvailablePresetCount} ({stats.CoverageRatio:P1}); diversity={stats.MeanTimbralDiversity:0.00}; collisions={stats.RegisterCollisionRate:P1}");
        return 0;
    }

    private static int ListSoundFontPresets(string[] args)
    {
        Dictionary<string, string> options = ParseOptions(args);
        if (!options.TryGetValue("soundfont", out string? path)) throw new ArgumentException("list-soundfont-presets requires --soundfont <bank.sf2>.");
        InstrumentCatalogDocument catalog = new SoundFontPresetCatalogReader().Read(path);
        Console.WriteLine($"{catalog.SoundFontName}: {catalog.Presets.Count} presets; ID {catalog.SoundFontId}");
        foreach (InstrumentPresetDescriptor preset in catalog.Presets.OrderBy(item => item.Bank).ThenBy(item => item.Program).ThenBy(item => item.Name))
            Console.WriteLine($"B{preset.Bank,4} P{preset.Program + 1,3} {(preset.IsDrumKit ? "KIT" : preset.Family.ToString()),-22} {preset.Name,-36} [{string.Join(",", preset.Tags)}]");
        foreach (string diagnostic in catalog.Diagnostics) Console.WriteLine("  " + diagnostic);
        return 0;
    }

    private static int ProfileSoundFont(string[] args)
    {
        Dictionary<string, string> options = ParseOptions(args);
        if (!options.TryGetValue("soundfont", out string? path)) throw new ArgumentException("profile-soundfont requires --soundfont <bank.sf2>.");
        int maximum = int.TryParse(options.GetValueOrDefault("max", "32"), out int parsed) ? Math.Clamp(parsed, 1, 4096) : 32;
        InstrumentCatalogDocument catalog = new SoundFontPresetCatalogReader().Read(path);
        catalog = new PresetAudioProfiler().Profile(path, catalog, maximum);
        string output = options.GetValueOrDefault("json", Path.Combine("artifacts", Path.GetFileNameWithoutExtension(path) + ".preset-catalog.json"));
        string full = Path.GetFullPath(output);
        Directory.CreateDirectory(Path.GetDirectoryName(full) ?? ".");
        JsonSerializerOptions jsonOptions = new() { WriteIndented = true };
        jsonOptions.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.CamelCase));
        File.WriteAllText(full, JsonSerializer.Serialize(catalog, jsonOptions));
        Console.WriteLine($"Profiled {catalog.Presets.Count(item => item.WasAudioProfiled)} of {catalog.Presets.Count} presets.");
        foreach (InstrumentPresetDescriptor preset in catalog.Presets.Where(item => item.WasAudioProfiled).Take(maximum))
            Console.WriteLine($"B{preset.Bank} P{preset.Program + 1} {preset.Name,-32} attack={preset.Timbre.Attack:0.00} sustain={preset.Timbre.Sustain:0.00} bright={preset.Timbre.Brightness:0.00} percussion={preset.Timbre.Percussiveness:0.00}");
        Console.WriteLine("Catalog: " + full);
        return 0;
    }

    private static int ListEnsembles()
    {
        foreach (EnsembleArchetypeDefinition ensemble in EnsembleArchetypeLibrary.All)
        {
            Console.WriteLine($"{ensemble.Id,-28} {ensemble.Name} ({ensemble.MinimumRoles}-{ensemble.MaximumRoles} roles)");
            Console.WriteLine("  " + ensemble.Description);
            foreach (EnsembleSlotDefinition slot in ensemble.Slots) Console.WriteLine($"    {slot.Role,-14} {(slot.Required ? "required" : "optional"),-8} layers {slot.MinimumLayers}-{slot.MaximumLayers}: {string.Join(", ", slot.Selector.Families)}");
        }
        return 0;
    }

    private static int ListTraits()
    {
        foreach (IGrouping<string, StyleTraitDefinition> group in StyleTraitLibrary.All.GroupBy(item => item.Category).OrderBy(item => item.Key))
        {
            Console.WriteLine(group.Key.ToUpperInvariant());
            foreach (StyleTraitDefinition trait in group.OrderBy(item => item.Name))
            {
                Console.WriteLine($"  {trait.Id,-30} cost={trait.SurpriseCost,2} {trait.Name}");
                Console.WriteLine("    " + trait.Description);
            }
        }
        return 0;
    }

    private static int SoundFontExpedition(string[] args)
    {
        Dictionary<string, string> options = ParseOptions(args);
        if (!options.TryGetValue("soundfont", out string? path)) throw new ArgumentException("soundfont-expedition requires --soundfont <bank.sf2>.");
        int count = int.TryParse(options.GetValueOrDefault("count", "32"), out int parsed) ? Math.Clamp(parsed, 1, 10000) : 32;
        ulong seed = ParseSeed(options);
        string outputDirectory = Path.GetFullPath(options.GetValueOrDefault("out", Path.Combine("artifacts", $"expedition-{seed}")));
        bool saveSongs = options.ContainsKey("save-songs");
        Directory.CreateDirectory(outputDirectory);
        InstrumentCatalogDocument catalog = new SoundFontPresetCatalogReader().Read(path);
        TotalRandomizationSettings settings = ParseRandomizationSettings(options);
        settings.Exploration = PresetExplorationMode.SoundFontExpedition;
        settings.FavorCompleteSoundFontCoverage = true;
        settings.Mode = options.TryGetValue("mode", out _) ? settings.Mode : OrchestrationRandomizationMode.Adventurous;
        Dictionary<string, PresetUsageRecord> usage = new(StringComparer.OrdinalIgnoreCase);
        Dictionary<string, int> selectedCounts = new(StringComparer.OrdinalIgnoreCase);
        CompositionRandomizer randomizer = new();
        StructuredCompositionService composer = new();
        for (int index = 0; index < count; index++)
        {
            ProjectDocument project = randomizer.CreateNewUniverse(settings, catalog, seed + (ulong)index);
            project.Orchestration.UsageHistory = usage.Values.Select(CloneUsage).ToList();
            composer.RegenerateAdvanced(project);
            foreach (PresetUsageRecord record in project.Orchestration.UsageHistory) usage[record.PresetKey] = CloneUsage(record);
            foreach (string key in project.Orchestration.SectionPlans.SelectMany(item => item.Assignments).Where(item => item.Active).Select(item => item.PresetKey).Distinct(StringComparer.OrdinalIgnoreCase))
                selectedCounts[key] = selectedCounts.GetValueOrDefault(key) + 1;
            if (saveSongs)
            {
                string prefix = Path.Combine(outputDirectory, $"{index + 1:000}-{project.MasterSeed}");
                ProjectSerializer.Save(project, prefix + ".playroma.json");
                new MidiExportService().Export(project, prefix + ".mid");
            }
            if ((index + 1) % Math.Max(1, count / 10) == 0 || index + 1 == count)
                Console.WriteLine($"{index + 1}/{count}: {selectedCounts.Count}/{catalog.EnabledPresetCount} presets covered ({selectedCounts.Count / (double)Math.Max(1, catalog.EnabledPresetCount):P1})");
        }
        InstrumentCoverageStatistics report = new()
        {
            AvailablePresetCount = catalog.EnabledPresetCount,
            UsedPresetCount = selectedCounts.Count,
            CoverageRatio = selectedCounts.Count / (double)Math.Max(1, catalog.EnabledPresetCount),
            NeverUsedPresetKeys = catalog.Presets.Where(item => item.IsEnabled && !item.IsExcluded && !selectedCounts.ContainsKey(item.Key)).Select(item => item.Key).ToList()
        };
        string reportPath = Path.Combine(outputDirectory, "expedition-report.json");
        File.WriteAllText(reportPath, JsonSerializer.Serialize(new { SoundFont = catalog.SoundFontName, SongCount = count, Coverage = report, PresetUsage = selectedCounts }, new JsonSerializerOptions { WriteIndented = true }));
        Console.WriteLine($"Expedition complete: {report.UsedPresetCount}/{report.AvailablePresetCount} presets ({report.CoverageRatio:P1}).");
        Console.WriteLine("Report: " + reportPath);
        return 0;
    }


    private static int EditPreset(string[] args)
    {
        Dictionary<string, string> options = ParseOptions(args);
        if (!options.TryGetValue("project", out string? projectPath)) throw new ArgumentException("edit-preset requires --project <file.playroma.json>.");
        if (!options.TryGetValue("key", out string? key)) throw new ArgumentException("edit-preset requires --key <preset-key>.");
        ProjectDocument project = ProjectSerializer.Load(projectPath);
        PresetOverrideDefinition definition = new()
        {
            PresetKey = key,
            AddTags = SplitList(options.GetValueOrDefault("add-tags", string.Empty)),
            RemoveTags = SplitList(options.GetValueOrDefault("remove-tags", string.Empty)),
            SuggestedLowNote = int.TryParse(options.GetValueOrDefault("low", string.Empty), out int low) ? low : null,
            SuggestedHighNote = int.TryParse(options.GetValueOrDefault("high", string.Empty), out int high) ? high : null,
            IsEnabled = ParseOptionalBoolean(options, "enabled"),
            IsFavorite = ParseOptionalBoolean(options, "favorite"),
            IsExcluded = ParseOptionalBoolean(options, "excluded")
        };
        if (options.TryGetValue("family", out string? familyText))
        {
            if (!Enum.TryParse(familyText, true, out InstrumentFamily family)) throw new ArgumentException($"Unknown instrument family: {familyText}.");
            definition.Family = family;
        }
        InstrumentPresetDescriptor preset = PresetCatalogEditor.Apply(project.Orchestration.Catalog, definition);
        new StructuredCompositionService().RegenerateAdvanced(project);
        string output = options.GetValueOrDefault("out", projectPath);
        ProjectSerializer.Save(project, output);
        Console.WriteLine($"Updated {preset.Key}: {preset.Name}");
        Console.WriteLine($"Family: {preset.Family}; range: {preset.SuggestedLowNote}-{preset.SuggestedHighNote}; tags: {string.Join(", ", preset.Tags)}");
        Console.WriteLine("Project: " + Path.GetFullPath(output));
        return 0;
    }

    private static int ApplyPresetOverrides(string[] args)
    {
        Dictionary<string, string> options = ParseOptions(args);
        if (!options.TryGetValue("project", out string? projectPath)) throw new ArgumentException("apply-preset-overrides requires --project <file.playroma.json>.");
        if (!options.TryGetValue("overrides", out string? overridePath)) throw new ArgumentException("apply-preset-overrides requires --overrides <file.json>.");
        ProjectDocument project = ProjectSerializer.Load(projectPath);
        List<PresetOverrideDefinition> definitions = JsonSerializer.Deserialize<List<PresetOverrideDefinition>>(
            File.ReadAllText(overridePath), CreateOrchestrationJsonOptions())
            ?? throw new InvalidDataException("The override file did not contain an array of preset overrides.");
        InstrumentCatalogDocument candidate = CompositionRandomizer.CloneCatalog(project.Orchestration.Catalog);
        int applied = PresetCatalogEditor.ApplyRange(candidate, definitions);
        if (candidate.EnabledPresetCount <= 0) throw new InvalidDataException("Preset overrides excluded or disabled every preset.");
        project.Orchestration.Catalog = candidate;
        bool reorchestrate = ParseOptionalBoolean(options, "reorchestrate") ?? true;
        if (reorchestrate) new StructuredCompositionService().RegenerateAdvanced(project);
        string output = options.GetValueOrDefault("out", projectPath);
        ProjectSerializer.Save(project, output);
        Console.WriteLine($"Applied {applied} preset overrides from {Path.GetFullPath(overridePath)}.");
        Console.WriteLine($"Enabled presets: {candidate.EnabledPresetCount}/{candidate.Presets.Count}; reorchestrated: {reorchestrate}.");
        Console.WriteLine("Project: " + Path.GetFullPath(output));
        return 0;
    }

    private static int ExportPresetOverrides(string[] args)
    {
        Dictionary<string, string> options = ParseOptions(args);
        if (!options.TryGetValue("project", out string? projectPath)) throw new ArgumentException("export-preset-overrides requires --project <file.playroma.json>.");
        ProjectDocument project = ProjectSerializer.Load(projectPath);
        bool onlyMarked = ParseOptionalBoolean(options, "only-marked") ?? false;
        IEnumerable<InstrumentPresetDescriptor> selected = project.Orchestration.Catalog.Presets;
        if (onlyMarked)
            selected = selected.Where(item => item.IsFavorite || item.IsExcluded || !item.IsEnabled || item.WasAudioProfiled);
        List<PresetOverrideDefinition> definitions = selected
            .OrderBy(item => item.Bank)
            .ThenBy(item => item.Program)
            .ThenBy(item => item.Name, StringComparer.OrdinalIgnoreCase)
            .Select(item => new PresetOverrideDefinition
            {
                PresetKey = item.Key,
                Family = item.Family,
                AddTags = item.Tags.ToList(),
                SuggestedLowNote = item.SuggestedLowNote,
                SuggestedHighNote = item.SuggestedHighNote,
                IsEnabled = item.IsEnabled,
                IsFavorite = item.IsFavorite,
                IsExcluded = item.IsExcluded,
                Timbre = item.WasAudioProfiled ? item.Timbre.Clone() : null
            })
            .ToList();
        string output = options.GetValueOrDefault("json", Path.Combine("artifacts", "preset-overrides.json"));
        string full = Path.GetFullPath(output);
        Directory.CreateDirectory(Path.GetDirectoryName(full) ?? ".");
        File.WriteAllText(full, JsonSerializer.Serialize(definitions, CreateOrchestrationJsonOptions(writeIndented: true)));
        Console.WriteLine($"Exported {definitions.Count} preset overrides from {project.Orchestration.Catalog.SoundFontName}.");
        Console.WriteLine("Overrides: " + full);
        return 0;
    }

    private static int SetRandomizationLocks(string[] args)
    {
        Dictionary<string, string> options = ParseOptions(args);
        if (!options.TryGetValue("project", out string? projectPath)) throw new ArgumentException("set-randomization-locks requires --project <file.playroma.json>.");
        ProjectDocument project = ProjectSerializer.Load(projectPath);
        ApplyLockOptions(project.Orchestration.Randomization.Locks, options);
        string output = options.GetValueOrDefault("out", projectPath);
        ProjectSerializer.Save(project, output);
        IReadOnlyList<RandomizationDomain> locked = project.Orchestration.Randomization.Locks.GetLockedDomains();
        Console.WriteLine("Locked domains: " + (locked.Count == 0 ? "none" : string.Join(", ", locked)));
        Console.WriteLine("Project: " + Path.GetFullPath(output));
        return 0;
    }

    private static int AnalyzeReference(string[] args)
    {
        Dictionary<string, string> options = ParseOptions(args);
        if (!options.TryGetValue("midi", out string? midiPath)) throw new ArgumentException("analyze-reference requires --midi <path>.");
        ReferenceMidiAnalysisService analyzer = new();
        ReferenceCompositionBlueprint blueprint = analyzer.Analyze(midiPath);
        string blueprintPath = options.GetValueOrDefault("blueprint", Path.Combine("artifacts", Path.GetFileNameWithoutExtension(midiPath) + ".reference.json"));
        ReferenceBlueprintSerializer.Save(blueprint, blueprintPath);
        if (options.TryGetValue("project", out string? projectPath))
        {
            ProjectDocument imported = new MidiImportService().Import(midiPath, ParseSeed(options));
            imported.ReferenceAnalysis.Enabled = true;
            imported.ReferenceAnalysis.ActiveBlueprintId = blueprint.Id;
            imported.ReferenceAnalysis.ActiveBlueprint = ReferenceBlueprintSerializer.Clone(blueprint);
            imported.ReferenceAnalysis.SavedBlueprints = [ReferenceBlueprintSerializer.Clone(blueprint)];
            ProjectSerializer.Save(imported, projectPath);
            Console.WriteLine("Project: " + Path.GetFullPath(projectPath));
        }
        PrintBlueprintSummary(blueprint);
        Console.WriteLine("Blueprint: " + Path.GetFullPath(blueprintPath));
        return 0;
    }

    private static int InspectBlueprint(string[] args)
    {
        Dictionary<string, string> options = ParseOptions(args);
        if (!options.TryGetValue("blueprint", out string? path)) throw new ArgumentException("inspect-blueprint requires --blueprint <path>.");
        PrintBlueprintSummary(ReferenceBlueprintSerializer.Load(path));
        return 0;
    }

    private static int GenerateDescendant(string[] args)
    {
        Dictionary<string, string> options = ParseOptions(args);
        ReferenceCompositionBlueprint blueprint = ReadBlueprintOption(options);
        ReferenceGenerationMode mode = ParseReferenceMode(options.GetValueOrDefault("mode", blueprint.Generation.Mode.ToString()));
        if (options.TryGetValue("instruments", out string? instrumentationText))
        {
            blueprint.Generation.InstrumentationPolicy = Enum.TryParse(instrumentationText, true, out ReferenceInstrumentationPolicy instrumentation)
                ? instrumentation
                : throw new ArgumentException($"Unknown reference instrumentation policy '{instrumentationText}'.");
        }
        string style = options.GetValueOrDefault("style", blueprint.Generation.TargetStyleId);
        ulong seed = ParseSeed(options);
        int candidates = int.TryParse(options.GetValueOrDefault("candidates", blueprint.Generation.CandidateCount.ToString()), out int parsed) ? Math.Clamp(parsed, 1, 64) : blueprint.Generation.CandidateCount;
        ReferenceDescendantGenerationResult generated = new ReferenceDescendantGenerator().Generate(blueprint, new ReferenceDescendantRequest
        {
            Seed = seed,
            BlueprintId = blueprint.Id,
            ModeOverride = mode,
            TargetStyleId = style,
            CandidateCount = candidates
        }, ReadCatalogOption(options));
        string stem = $"reference-{mode.ToString().ToLowerInvariant()}-{seed}";
        string projectPath = options.GetValueOrDefault("out-project", Path.Combine("artifacts", stem + ".playroma.json"));
        string midiPath = options.GetValueOrDefault("out-midi", Path.Combine("artifacts", stem + ".mid"));
        ProjectSerializer.Save(generated.Project, projectPath);
        MidiExportResult export = new MidiExportService().Export(generated.Project, midiPath);
        PrintDescendantSummary(generated.Evaluation);
        Console.WriteLine($"Candidates: {generated.Candidates.Count}");
        Console.WriteLine($"Notes: {export.NoteCount}");
        Console.WriteLine("Project: " + Path.GetFullPath(projectPath));
        Console.WriteLine("MIDI: " + export.FilePath);
        if (!generated.Evaluation.PassedOriginality)
            Console.WriteLine("WARNING: The best candidate did not satisfy every configured originality threshold; the files were still generated for inspection.");
        return 0;
    }

    private static int InfiniteRadio(string[] args)
    {
        Dictionary<string, string> options = ParseOptions(args);
        ReferenceCompositionBlueprint blueprint = ReadBlueprintOption(options);
        ulong seed = ParseSeed(options);
        int count = int.TryParse(options.GetValueOrDefault("count", "5"), out int parsed) ? Math.Clamp(parsed, 1, 1000) : 5;
        string outFolder = options.GetValueOrDefault("out", Path.Combine("artifacts", "reference-radio"));
        Directory.CreateDirectory(outFolder);
        InstrumentCatalogDocument catalog = ReadCatalogOption(options);
        int index = 0;
        foreach (ReferenceDescendantGenerationResult generated in new ReferenceDescendantGenerator().GenerateInfiniteRadio(blueprint, seed, catalog).Take(count))
        {
            string stem = $"radio-{index + 1:000}-{generated.Evaluation.Seed}";
            string projectPath = Path.Combine(outFolder, stem + ".playroma.json");
            string midiPath = Path.Combine(outFolder, stem + ".mid");
            ProjectSerializer.Save(generated.Project, projectPath);
            new MidiExportService().Export(generated.Project, midiPath);
            Console.WriteLine($"{index + 1,3}: quality {generated.Evaluation.QualityScore:P0}, novelty {generated.Evaluation.NoveltyScore:P0}, original {generated.Evaluation.PassedOriginality}, {Path.GetFileName(midiPath)}");
            index++;
        }
        Console.WriteLine("Station output: " + Path.GetFullPath(outFolder));
        return 0;
    }

    private static int AnalyzeCorpus(string[] args)
    {
        Dictionary<string, string> options = ParseOptions(args);
        List<string> paths = ResolveMidiPaths(options);
        ReferenceCorpusAnalysisResult result = new ReferenceCorpusAnalysisService().Analyze(new ReferenceCorpusAnalysisRequest
        {
            Name = options.GetValueOrDefault("name", "Reference Corpus"),
            MidiPaths = paths,
            ClusterCount = int.TryParse(options.GetValueOrDefault("clusters", "3"), out int clusters) ? Math.Clamp(clusters, 1, Math.Max(1, paths.Count)) : 3,
            IgnoreLowConfidenceBlueprints = !options.ContainsKey("include-low-confidence"),
            MinimumConfidence = double.TryParse(options.GetValueOrDefault("minimum-confidence", "0.35"), out double minimum) ? Math.Clamp(minimum, 0, 1) : 0.35
        });
        string outFolder = options.GetValueOrDefault("out", Path.Combine("artifacts", "reference-corpus"));
        Directory.CreateDirectory(outFolder);
        foreach (ReferenceCompositionBlueprint blueprint in result.Blueprints)
            ReferenceBlueprintSerializer.Save(blueprint, Path.Combine(outFolder, blueprint.Id + ".reference.json"));
        string corpusPath = Path.Combine(outFolder, "corpus.json");
        File.WriteAllText(corpusPath, JsonSerializer.Serialize(result.Corpus, CreateOrchestrationJsonOptions(writeIndented: true)));
        string resultPath = Path.Combine(outFolder, "analysis-result.json");
        File.WriteAllText(resultPath, JsonSerializer.Serialize(result, CreateOrchestrationJsonOptions(writeIndented: true)));
        Console.WriteLine($"Blueprints: {result.Blueprints.Count}");
        Console.WriteLine($"Clusters: {result.Corpus.Clusters.Count}");
        Console.WriteLine($"Mean tempo: {result.Corpus.MeanTempo:0.0}");
        Console.WriteLine($"Mean confidence: {result.Corpus.MeanConfidence:P0}");
        foreach (ReferenceCorpusStyleCluster cluster in result.Corpus.Clusters)
            Console.WriteLine($"  {cluster.Name}: {cluster.BlueprintIds.Count} references, cohesion {cluster.Cohesion:P0}, suggested {cluster.SuggestedStyleId}");
        foreach (string diagnostic in result.Diagnostics) Console.WriteLine("  " + diagnostic);
        Console.WriteLine("Corpus: " + Path.GetFullPath(corpusPath));
        return 0;
    }

    private static int ExportCorpusStyle(string[] args)
    {
        Dictionary<string, string> options = ParseOptions(args);
        List<string> blueprintPaths = ResolveBlueprintPaths(options);
        if (blueprintPaths.Count == 0) throw new ArgumentException("export-corpus-style requires --blueprints file1,file2 or --folder <folder>.");
        List<ReferenceCompositionBlueprint> blueprints = blueprintPaths.Select(ReferenceBlueprintSerializer.Load).ToList();
        string name = options.GetValueOrDefault("name", "Analyzed Reference Style");
        ReferenceCorpusProfile corpus = new ReferenceCorpusAnalysisService().AnalyzeBlueprints(name, blueprints,
            int.TryParse(options.GetValueOrDefault("clusters", "3"), out int clusters) ? Math.Clamp(clusters, 1, blueprints.Count) : Math.Min(3, blueprints.Count));
        string styleId = options.GetValueOrDefault("style-id", corpus.Id + "-style");
        string json = ReferenceCorpusStyleExporter.ExportStylePackJson(corpus, blueprints, styleId);
        string path = options.GetValueOrDefault("json", Path.Combine("StylePacks", styleId + ".style.json"));
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path)) ?? ".");
        File.WriteAllText(path, json);
        Console.WriteLine($"Exported personal style '{styleId}' from {blueprints.Count} analyzed references.");
        Console.WriteLine("Style pack: " + Path.GetFullPath(path));
        return 0;
    }

    private static int ReferenceBatch(string[] args)
    {
        Dictionary<string, string> options = ParseOptions(args);
        ReferenceCompositionBlueprint blueprint = ReadBlueprintOption(options);
        ReferenceBatchRequest request = new()
        {
            RootSeed = ParseSeed(options),
            Count = int.TryParse(options.GetValueOrDefault("count", "100"), out int count) ? Math.Clamp(count, 1, 100_000) : 100,
            DegreeOfParallelism = int.TryParse(options.GetValueOrDefault("parallel", Math.Max(1, Environment.ProcessorCount - 1).ToString()), out int parallel) ? Math.Clamp(parallel, 1, 64) : 1,
            CandidatesPerSong = int.TryParse(options.GetValueOrDefault("candidates", "4"), out int candidates) ? Math.Clamp(candidates, 1, 16) : 4,
            Modes = SplitList(options.GetValueOrDefault("modes", "InspiredBy")).Select(ParseReferenceMode).ToList()
        };
        if (options.TryGetValue("expectations", out string? expectationsPath))
        {
            request.Expectations = JsonSerializer.Deserialize<ReferenceBatchExpectations>(File.ReadAllText(expectationsPath), CreateOrchestrationJsonOptions())
                ?? throw new InvalidDataException("The expectations document was empty.");
        }
        ReferenceBatchReport report = new ReferenceBatchGenerationService().Run(blueprint, request, ReadCatalogOption(options));
        string path = options.GetValueOrDefault("report", Path.Combine("artifacts", "reference-batch.json"));
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path)) ?? ".");
        File.WriteAllText(path, JsonSerializer.Serialize(report, CreateOrchestrationJsonOptions(writeIndented: true)));
        Console.WriteLine($"Generated: {report.SuccessCount}/{report.RequestedCount}; failures {report.FailureRate:P2}");
        Console.WriteLine($"Structure {report.MeanStructuralMatch:P0}; groove {report.MeanGrooveMatch:P0}; arrangement {report.MeanArrangementMatch:P0}");
        Console.WriteLine($"Novelty {report.MeanNovelty:P0}; quality {report.MeanQuality:P0}; originality pass {report.OriginalityPassRate:P0}");
        foreach (string failure in report.FailedExpectations) Console.WriteLine("FAILED: " + failure);
        Console.WriteLine("Report: " + Path.GetFullPath(path));
        return report.PassedExpectations ? 0 : 4;
    }

    private static ReferenceCompositionBlueprint ReadBlueprintOption(IReadOnlyDictionary<string, string> options)
    {
        if (options.TryGetValue("blueprint", out string? blueprintPath)) return ReferenceBlueprintSerializer.Load(blueprintPath);
        if (options.TryGetValue("midi", out string? midiPath)) return new ReferenceMidiAnalysisService().Analyze(midiPath);
        if (options.TryGetValue("project", out string? projectPath))
        {
            ProjectDocument project = ProjectSerializer.Load(projectPath);
            if (project.ReferenceAnalysis.ActiveBlueprint.Id.Length == 0) return new ReferenceMidiAnalysisService().Analyze(project, projectPath);
            return ReferenceBlueprintSerializer.Clone(project.ReferenceAnalysis.ActiveBlueprint);
        }
        throw new ArgumentException("Specify --blueprint <path>, --midi <path>, or --project <path>.");
    }

    private static List<string> ResolveMidiPaths(IReadOnlyDictionary<string, string> options)
    {
        List<string> paths = new();
        if (options.TryGetValue("midis", out string? list)) paths.AddRange(SplitList(list));
        if (options.TryGetValue("midi", out string? one)) paths.Add(one);
        if (options.TryGetValue("folder", out string? folder)) paths.AddRange(Directory.EnumerateFiles(folder, "*.mid", SearchOption.AllDirectories).Concat(Directory.EnumerateFiles(folder, "*.midi", SearchOption.AllDirectories)));
        paths = paths.Select(Path.GetFullPath).Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(item => item, StringComparer.OrdinalIgnoreCase).ToList();
        if (paths.Count == 0) throw new ArgumentException("No MIDI files were supplied. Use --midi, --midis, or --folder.");
        return paths;
    }

    private static List<string> ResolveBlueprintPaths(IReadOnlyDictionary<string, string> options)
    {
        List<string> paths = new();
        if (options.TryGetValue("blueprints", out string? list)) paths.AddRange(SplitList(list));
        if (options.TryGetValue("blueprint", out string? one)) paths.Add(one);
        if (options.TryGetValue("folder", out string? folder)) paths.AddRange(Directory.EnumerateFiles(folder, "*.reference.json", SearchOption.AllDirectories));
        return paths.Select(Path.GetFullPath).Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(item => item, StringComparer.OrdinalIgnoreCase).ToList();
    }

    private static ReferenceGenerationMode ParseReferenceMode(string text) => Enum.TryParse(text, true, out ReferenceGenerationMode mode)
        ? mode
        : throw new ArgumentException($"Unknown reference generation mode '{text}'.");

    private static void PrintBlueprintSummary(ReferenceCompositionBlueprint blueprint)
    {
        Console.WriteLine(blueprint.Name);
        Console.WriteLine($"Blueprint: {blueprint.Id}");
        Console.WriteLine($"Source: {blueprint.Source.FileName}; {blueprint.Source.TrackCount} tracks, {blueprint.Source.NoteCount} notes, {blueprint.Form.TotalBars} bars");
        Console.WriteLine($"Tempo/meter: {blueprint.Source.PrimaryTempo:0.0} BPM, {blueprint.Source.MeterNumerator}/{blueprint.Source.MeterDenominator}");
        Console.WriteLine($"Key: {blueprint.Harmony.GlobalKeyRoot.ToDisplayName()} {blueprint.Harmony.GlobalScale}; harmony {blueprint.Harmony.Events.Count} events");
        Console.WriteLine($"Form: {string.Join(" ", blueprint.Form.Sections.Select(item => item.Label))}");
        Console.WriteLine($"Roles: {string.Join(", ", blueprint.Instrumentation.Tracks.Where(item => !item.Ignored).Select(item => $"{item.InferredRole} {item.RoleConfidence:P0}"))}");
        Console.WriteLine($"Motifs: {blueprint.Motifs.Motifs.Count}; grooves: {blueprint.Rhythm.RoleGrooves.Count}; confidence {blueprint.Confidence.Overall:P0}");
        Console.WriteLine($"Style hints: {string.Join(", ", blueprint.StyleHints)}");
    }

    private static void PrintDescendantSummary(ReferenceDescendantEvaluation evaluation)
    {
        Console.WriteLine($"Mode: {evaluation.Mode}; seed {evaluation.Seed}");
        Console.WriteLine($"Quality: {evaluation.QualityScore:P1}; novelty: {evaluation.NoveltyScore:P1}; originality: {evaluation.PassedOriginality}");
        Console.WriteLine($"Fidelity — structure {evaluation.StructuralMatch:P0}, harmony {evaluation.HarmonicMatch:P0}, groove {evaluation.GrooveMatch:P0}, arrangement {evaluation.ArrangementMatch:P0}, tension {evaluation.TensionMatch:P0}");
        Console.WriteLine($"Overlap — exact {evaluation.ExactNoteOverlap:P1}, intervals {evaluation.IntervalNGramOverlap:P1}, rhythm {evaluation.RhythmNGramOverlap:P1}, contour {evaluation.MotifContourSimilarity:P1}, chords {evaluation.ChordProgressionOverlap:P1}");
        foreach (string diagnostic in evaluation.Diagnostics) Console.WriteLine("  " + diagnostic);
    }

    private static void ApplyLockOptions(RandomizationLockSettings locks, IReadOnlyDictionary<string, string> options)
    {
        if (options.TryGetValue("lock", out string? lockText))
            foreach (RandomizationDomain domain in ParseLockDomains(lockText)) locks.SetLocked(domain, true);
        if (options.TryGetValue("unlock", out string? unlockText))
            foreach (RandomizationDomain domain in ParseLockDomains(unlockText)) locks.SetLocked(domain, false);
    }

    private static IReadOnlyList<RandomizationDomain> ParseLockDomains(string text)
    {
        List<string> tokens = SplitList(text);
        if (tokens.Count == 0) return Array.Empty<RandomizationDomain>();
        if (tokens.Any(item => item.Equals("all", StringComparison.OrdinalIgnoreCase) || item.Equals("everything", StringComparison.OrdinalIgnoreCase)))
            return Enum.GetValues<RandomizationDomain>().Where(item => item is not RandomizationDomain.Everything).ToArray();
        List<RandomizationDomain> domains = new();
        foreach (string token in tokens)
        {
            if (!Enum.TryParse(token, true, out RandomizationDomain domain) || domain == RandomizationDomain.Everything)
                throw new ArgumentException($"Unknown lock domain: {token}.");
            if (!domains.Contains(domain)) domains.Add(domain);
        }
        return domains;
    }

    private static JsonSerializerOptions CreateOrchestrationJsonOptions(bool writeIndented = false)
    {
        JsonSerializerOptions options = new() { PropertyNameCaseInsensitive = true, WriteIndented = writeIndented };
        options.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.CamelCase));
        return options;
    }

    private static bool? ParseOptionalBoolean(IReadOnlyDictionary<string, string> options, string key)
    {
        if (!options.TryGetValue(key, out string? text)) return null;
        if (bool.TryParse(text, out bool value)) return value;
        if (text is "1" or "yes" or "on") return true;
        if (text is "0" or "no" or "off") return false;
        throw new ArgumentException($"--{key} must be true or false.");
    }

    private static List<string> SplitList(string value) => value
        .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
        .Where(item => !string.IsNullOrWhiteSpace(item))
        .Distinct(StringComparer.OrdinalIgnoreCase)
        .ToList();

    private static PresetUsageRecord CloneUsage(PresetUsageRecord source) => new()
    {
        PresetKey = source.PresetKey,
        UseCount = source.UseCount,
        AuditionCount = source.AuditionCount,
        PrimaryRoleCount = source.PrimaryRoleCount,
        LastUsedSequence = source.LastUsedSequence
    };

    private static TotalRandomizationSettings ParseRandomizationSettings(IReadOnlyDictionary<string, string> options)
    {
        OrchestrationRandomizationMode mode = Enum.TryParse(options.GetValueOrDefault("mode", "Adventurous"), true, out OrchestrationRandomizationMode parsedMode)
            ? parsedMode : OrchestrationRandomizationMode.Adventurous;
        PresetExplorationMode exploration = Enum.TryParse(options.GetValueOrDefault("exploration", "Balanced"), true, out PresetExplorationMode parsedExploration)
            ? parsedExploration : PresetExplorationMode.Balanced;
        int surprise = int.TryParse(options.GetValueOrDefault("surprise", "45"), out int parsedSurprise) ? Math.Clamp(parsedSurprise, 0, 100) : 45;
        TotalRandomizationSettings settings = new()
        {
            Mode = mode,
            Exploration = exploration,
            Surprise = surprise,
            SurpriseBudget = int.TryParse(options.GetValueOrDefault("budget", (10 + surprise).ToString()), out int budget) ? Math.Clamp(budget, 0, 200) : 40,
            UseCryptographicSeedForNewUniverses = !options.ContainsKey("pseudo-random"),
            AllowStyleHybridization = !options.ContainsKey("no-hybrid"),
            MaximumStyleSources = int.TryParse(options.GetValueOrDefault("style-sources", "3"), out int sources) ? Math.Clamp(sources, 1, 3) : 3,
            MinimumEnsembleSize = int.TryParse(options.GetValueOrDefault("min-ensemble", "3"), out int minimum) ? Math.Clamp(minimum, 1, 16) : 3,
            MaximumEnsembleSize = int.TryParse(options.GetValueOrDefault("max-ensemble", "8"), out int maximum) ? Math.Clamp(maximum, 1, 16) : 8,
            PermitLayering = !options.ContainsKey("no-layers"),
            PermitSectionInstrumentChanges = !options.ContainsKey("fixed-instruments"),
            FavorCompleteSoundFontCoverage = exploration == PresetExplorationMode.SoundFontExpedition
        };
        ApplyLockOptions(settings.Locks, options);
        return settings;
    }

    private static InstrumentCatalogDocument ReadCatalogOption(IReadOnlyDictionary<string, string> options)
    {
        if (options.TryGetValue("soundfont", out string? path)) return new SoundFontPresetCatalogReader().Read(path);
        return PresetCatalogFactory.CreateGeneralMidiFallback();
    }

    private static ulong ParseSeed(IReadOnlyDictionary<string, string> options) =>
        options.TryGetValue("seed", out string? seedText) && ulong.TryParse(seedText, out ulong parsed)
            ? parsed
            : 424242UL;

    private static Dictionary<string, string> ParseOptions(string[] args)
    {
        Dictionary<string, string> values = new(StringComparer.OrdinalIgnoreCase);
        for (int index = 0; index < args.Length; index++)
        {
            string token = args[index];
            if (!token.StartsWith("--", StringComparison.Ordinal))
            {
                continue;
            }

            string name = token[2..];
            if (index + 1 >= args.Length || args[index + 1].StartsWith("--", StringComparison.Ordinal))
            {
                values[name] = "true";
                continue;
            }
            values[name] = args[++index];
        }
        return values;
    }

    private static int UnknownCommand(string command)
    {
        Console.Error.WriteLine($"Unknown command: {command}");
        PrintHelp();
        return 2;
    }

    private static void PrintHelp()
    {
        Console.WriteLine("Playroma Music CLI");
        Console.WriteLine();
        Console.WriteLine("compose [--seed N] [--style ID] [--project file.playroma.json] [--midi file.mid]");
        Console.WriteLine("inspect-structure --project file.playroma.json");
        Console.WriteLine("lab-generate [--seed N] [--preset ID] [--project file.playroma.json] [--midi file.mid]");
        Console.WriteLine("verify --midi file.mid");
        Console.WriteLine("list-styles");
        Console.WriteLine("list-style-packs");
        Console.WriteLine("validate-style-packs");
        Console.WriteLine("hybrid-compose [--seed N] [--primary ID] [--secondary ID] [--weight 0-100] [--out-project file] [--out-midi file]");
        Console.WriteLine("list-presets");
        Console.WriteLine("list-algorithms");
        Console.WriteLine("preview [--algorithm Lorenz] [--seed N] [--samples N]");
        Console.WriteLine("render-wav --project file.playroma.json [--soundfont bank.sf2] [--backend Auto|FluidSynth|MeltySynth] [--wav file.wav]");
        Console.WriteLine("list-soundfonts [--path folder]");
        Console.WriteLine("import-midi --midi file.mid [--project file.playroma.json] [--seed N]");
        Console.WriteLine("analyze-midi --midi file.mid [--json report.json]");
        Console.WriteLine("batch [--seed N] [--count N] [--styles id,id] [--parallel N] [--expectations tests.json] [--report report.json]");
        Console.WriteLine("list-plugins [--path folder]");
        Console.WriteLine("script-compose --script expression-script.json [--seed N] [--style ID] [--out-project file] [--out-midi file]");
        Console.WriteLine("new-universe [--seed N] [--soundfont bank.sf2] [--mode Coherent|Adventurous|Experimental|Chaos|CuratedSurprise] [--exploration Familiar|Balanced|Underused|NeverUsed|SoundFontExpedition] [--surprise 0-100] [--lock Style,Form,...] [--pseudo-random] [--out-project file] [--out-midi file]");
        Console.WriteLine("randomize-project --project file.playroma.json --domain Everything|Style|Form|Harmony|Rhythm|Ensemble|Instruments|Algorithms|Arrangement|Performance [--lock list] [--unlock list] [--out file] [--midi file]");
        Console.WriteLine("inspect-orchestration --project file.playroma.json");
        Console.WriteLine("list-soundfont-presets --soundfont bank.sf2");
        Console.WriteLine("profile-soundfont --soundfont bank.sf2 [--max N] [--json catalog.json]");
        Console.WriteLine("list-ensembles");
        Console.WriteLine("list-traits");
        Console.WriteLine("soundfont-expedition --soundfont bank.sf2 [--seed N] [--count N] [--out folder] [--save-songs]");
        Console.WriteLine("edit-preset --project file.playroma.json --key preset-key [--family Family] [--add-tags a,b] [--remove-tags a,b] [--low N] [--high N] [--favorite true|false] [--excluded true|false] [--out file]");
        Console.WriteLine("apply-preset-overrides --project file.playroma.json --overrides overrides.json [--reorchestrate true|false] [--out file]");
        Console.WriteLine("export-preset-overrides --project file.playroma.json [--only-marked true|false] [--json overrides.json]");
        Console.WriteLine("set-randomization-locks --project file.playroma.json [--lock Style,Form,...|all] [--unlock Style,Form,...|all] [--out file]");
        Console.WriteLine("analyze-reference --midi file.mid [--blueprint file.reference.json] [--project imported.playroma.json]");
        Console.WriteLine("inspect-blueprint --blueprint file.reference.json");
        Console.WriteLine("generate-descendant --blueprint file.reference.json|--midi file.mid [--mode CloseVariation|InspiredBy|StructuralRemix|GenreTranslation|RadicalDescendant|InfiniteRadio] [--instruments ModeDefault|PreserveSourcePrograms|PreferSourceFamilies|Reorchestrate] [--style ID] [--seed N] [--candidates N] [--out-project file] [--out-midi file]");
        Console.WriteLine("infinite-radio --blueprint file.reference.json|--midi file.mid [--seed N] [--count N] [--out folder]");
        Console.WriteLine("analyze-corpus --folder midi-folder|--midis a.mid,b.mid [--name text] [--clusters N] [--out folder]");
        Console.WriteLine("export-corpus-style --folder blueprint-folder|--blueprints a.reference.json,b.reference.json [--name text] [--style-id ID] [--json style.json]");
        Console.WriteLine("reference-batch --blueprint file.reference.json|--midi file.mid [--seed N] [--count N] [--modes InspiredBy,StructuralRemix] [--parallel N] [--expectations file.json] [--report file.json]");
    }
}
