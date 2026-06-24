# Playroma Music 0.1.0

Playroma Music is the first public module in the Playroma procedural-creation system. This source release turns the former development workstation into a publication-ready MIT-licensed repository.

## Included

- A renamed `PlayromaMusic.sln` with seven consistently named projects and namespaces.
- Desktop, CLI, core model, generators, MIDI, audio, and xUnit test projects targeting .NET 8.
- 102 concrete style packs, including extensive JRPG, classic-console, and PC-game scoring libraries.
- Scrollable Orchestration controls and report pages with wheel, buttons, draggable thumbs, Page Up/Down, Home, and End.
- `.playroma.json` project files and `Documents/PlayromaMusic` application data paths, with non-destructive migration from compatible development builds.
- GitHub CI, Dependabot, issue forms, pull-request template, contribution policy, security policy, support guide, changelog, roadmap, and authoring documentation.
- MIT License, with separate notices for third-party dependencies and optional runtimes.

## Validation performed for this archive

The repository source verifier passed with 7 projects, 110 C# files, 116 style documents, and 102 concrete playable styles. JSON parsing, style inheritance references, project paths, renamed namespaces, public files, branding markers, and the Orchestration scrolling integration were checked. GitHub YAML, local Markdown links, shell-script syntax, and ZIP integrity were also checked.

The build environment used to prepare this archive does not include the .NET 8 SDK, so compilation, xUnit execution, and an interactive audio/UI smoke test were not performed here. Run the commands in `docs/releasing.md` before publishing a binary release.
