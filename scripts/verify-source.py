#!/usr/bin/env python3
"""Fast dependency-free checks for repository structure, JSON content, branding, and UI regressions."""
from pathlib import Path
import json, re, sys

ROOT = Path(__file__).resolve().parents[1]
errors: list[str] = []
required = [
    'PlayromaMusic.sln', 'LICENSE', 'README.md', 'CONTRIBUTING.md',
    'src/PlayromaMusic.Core/PlayromaMusic.Core.csproj',
    'src/PlayromaMusic.Game/PlayromaMusic.Game.csproj',
    'src/PlayromaMusic.Cli/PlayromaMusic.Cli.csproj',
    'tests/PlayromaMusic.Tests/PlayromaMusic.Tests.csproj',
]
for item in required:
    if not (ROOT/item).exists(): errors.append(f'Missing required file: {item}')

solution=(ROOT/'PlayromaMusic.sln').read_text(encoding='utf-8')
for project in ['Core','Generators','Midi','Audio','Game','Cli','Tests']:
    if f'PlayromaMusic.{project}' not in solution: errors.append(f'Solution is missing PlayromaMusic.{project}')

# Every style document must parse and every inheritance target must exist.
style_files=sorted((ROOT/'StylePacks').glob('*.style.json'))
ids: dict[str, Path] = {}
docs=[]
for path in style_files:
    try: doc=json.loads(path.read_text(encoding='utf-8'))
    except Exception as exc:
        errors.append(f'Invalid JSON {path.name}: {exc}')
        continue
    docs.append((path,doc))
    sid=doc.get('id')
    if not sid: errors.append(f'Missing id: {path.name}')
    elif sid in ids: errors.append(f'Duplicate style id {sid}: {ids[sid].name}, {path.name}')
    else: ids[sid]=path
for path,doc in docs:
    parent=doc.get('extends')
    if parent and parent not in ids: errors.append(f'{path.name} extends missing style {parent}')
concrete=sum(1 for _,d in docs if not d.get('abstract',False))
if concrete < 100: errors.append(f'Expected at least 100 concrete style packs; found {concrete}')

# Namespace/project rename must be complete outside explicit migration compatibility text.
for path in list((ROOT/'src').rglob('*.cs'))+list((ROOT/'tests').rglob('*.cs')):
    text=path.read_text(encoding='utf-8')
    if 'namespace ProceduralMidiStudio' in text or 'using ProceduralMidiStudio' in text:
        errors.append(f'Old namespace remains in {path.relative_to(ROOT)}')

# Regression markers for Orchestration scrolling and main input routing.
workspace=(ROOT/'src/PlayromaMusic.Game/Workspaces/OrchestrationWorkspace.cs').read_text(encoding='utf-8')
for marker in ['HandleInput(', '_controlScrollOffset', '_contentScrollBar', 'DrawScrollBar(', 'Keys.PageDown', 'ScrollableFields()']:
    if marker not in workspace: errors.append(f'Orchestration scrolling marker missing: {marker}')
game=(ROOT/'src/PlayromaMusic.Game/PlayromaMusicGame.cs').read_text(encoding='utf-8')
if 'WorkspaceMode.Orchestration => _orchestrationWorkspace.HandleInput' not in game:
    errors.append('Main game does not route input to the Orchestration workspace.')
if 'Window.Title = "Playroma Music' not in game: errors.append('Playroma Music window title is missing.')

# A focused raw-brace check catches accidental truncation in the modified workspace.
if workspace.count("{") != workspace.count("}"):
    errors.append("Unbalanced braces in OrchestrationWorkspace.cs")

if errors:
    print('SOURCE VERIFICATION FAILED')
    for error in errors: print(' -',error)
    sys.exit(1)
print('SOURCE VERIFICATION PASSED')
print(f'Projects: 7 | C# files: {len(list((ROOT/"src").rglob("*.cs")))} | Style documents: {len(style_files)} | Concrete styles: {concrete}')
