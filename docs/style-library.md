# Game music style library

Playroma Music includes a purpose-built interactive-music catalog while retaining every earlier pop, jazz, dance, ambient and algorithmic pack. The new packs are ordinary inherited `.style.json` files: they can be edited, hot-reloaded, hybridized, used from the CLI, or combined with reference-MIDI blueprints.

## What was added

- **40 JRPG packs** covering combat, bosses, rewards, towns, travel, field biomes, dungeons and narrative emotions.
- **12 retro-console packs** covering 8-bit, 16-bit, FM, tracker and handheld traditions.
- **20 PC/general game packs** covering industrial FPS, medieval dungeon exploration, CRPG, strategy, horror, stealth, tactics, simulation and adventure.
- **9 reusable abstract foundations** for loop form, JRPG orchestration, combat, locations, emotions, chiptune voice budgets, classic-PC scoring, industrial metal and dungeon synth.
- New scales: Blues, Harmonic Minor, Melodic Minor, Double Harmonic, Whole Tone, Diminished, Hirajoshi, In Sen, Yo and Iwato.

## Quick use

Open **the **Style-Pack Workbench** (`F4`)**, choose a pack from the JRPG, Retro Console or Game family, and select **Apply pack**. The same packs work from the command line:

```bat
dotnet run --project src\PlayromaMusic.Cli -- compose --style jrpg-battle-heroic --seed 1234
dotnet run --project src\PlayromaMusic.Cli -- compose --style game-industrial-fps --seed 1234
dotnet run --project src\PlayromaMusic.Cli -- compose --style game-medieval-dungeon-exploration --seed 1234
```

For a hybrid, combine any two packs in the Style-Pack Workbench—for example `jrpg-airship` with `retro-16bit-shmup`, or `game-medieval-dungeon-exploration` with `ambient-dark`.

## Sound and instrumentation

The packs define form, tempo, meter, scales, harmonic libraries, rhythm vocabularies, melodic constraints, scoring weights, General MIDI fallbacks and orchestration instrument selectors. The exact timbre still depends on the active SoundFont. A high-quality orchestral bank makes the JRPG packs more cinematic; a GM/GS or retro bank emphasizes classic PC and console character. No copyrighted soundtrack data or note sequences are included.

## JRPG scene library (40)

| Style ID | Display name | Tempo / meter | Purpose |
|---|---|---:|---|
| `jrpg-battle-heroic` | Battle — Heroic Encounter | 132–166 BPM, 4/4 | Forward-driving brass and strings, singable victory-minded melody and clear combat loop cadences. |
| `jrpg-battle-desperate` | Battle — Desperate Last Stand | 154–188 BPM, 4/4 | Urgent minor-key battle writing with compressed ostinati, chromatic pressure and little rhythmic rest. |
| `jrpg-battle-strategic` | Battle — Tactical and Strategic | 108–138 BPM, 4/4 | Measured asymmetric-feeling combat motion, articulate counterpoint and controlled tension for planning-heavy encounters. |
| `jrpg-battle-ambush` | Battle — Sudden Ambush | 146–184 BPM, 4/4 | Abrupt attacks, broken rhythmic cells and unstable Phrygian harmony for surprise encounters. |
| `jrpg-boss-ominous` | Boss — Ominous Adversary | 112–148 BPM, 4/4 | Heavy pedal tones, ritual percussion and rising brass statements for a threatening major foe. |
| `jrpg-boss-cataclysm` | Boss — Cataclysmic Transformation | 148–190 BPM, 4/4 | Dense orchestral and synthetic escalation, wide leaps and relentless ostinati for multi-phase monstrosities. |
| `jrpg-boss-final-transcendent` | Boss — Final Transcendent | 126–176 BPM, 4/4 | Grand final confrontation combining choir, orchestra, organ and decisive harmonic-minor cadences. |
| `jrpg-victory-fanfare` | Battle — Victory Fanfare | 116–152 BPM, 4/4 | A compact triumphant brass-and-percussion reward cue with an unmistakable final cadence. |
| `jrpg-defeat-lament` | Battle — Defeat and Loss | 48–72 BPM, 4/4 | A brief minor lament with falling melody, sparse piano and low strings after failure. |
| `jrpg-town-bustling` | Town — Bustling Market | 96–126 BPM, 4/4 | Bouncy woodwinds, pizzicato strings and light percussion for a crowded commercial town. |
| `jrpg-town-pastoral` | Town — Peaceful Pastoral | 72–104 BPM, 4/4 | Warm acoustic guitar, flute and gentle strings for a safe rural settlement. |
| `jrpg-town-night` | Town — Quiet Night | 54–82 BPM, 4/4 | Music box, soft piano and warm pads for lamp-lit streets after dark. |
| `jrpg-village-nostalgic` | Village — Nostalgic Home | 66–94 BPM, 6/8 | Folk-like flute and strings with a tender recurring phrase suggesting memory and belonging. |
| `jrpg-castle-royal` | Castle — Royal Court | 76–108 BPM, 4/4 | Measured strings, horns and harpsichord for halls of ceremony, intrigue and authority. |
| `jrpg-temple-sacred` | Temple — Sacred Sanctuary | 48–78 BPM, 4/4 | Choir, organ, bells and restrained melody for holy or transcendent spaces. |
| `jrpg-tavern` | Town — Tavern and Feast | 104–142 BPM, 4/4 | Lively fiddle, lute-like guitar and hand-percussion bounce for inns and celebrations. |
| `jrpg-shop` | Town — Curious Shop | 112–148 BPM, 4/4 | Compact playful marimba, bass and pizzicato loop for browsing unusual goods. |
| `jrpg-inn` | Town — Restful Inn | 52–76 BPM, 4/4 | Very gentle acoustic and music-box harmony for recovery, menus and rest scenes. |
| `jrpg-overworld-heroic` | Overworld — Heroic Journey | 104–132 BPM, 4/4 | Wide orchestral melody, marching pulse and rising harmony for setting out across the world map. |
| `jrpg-overworld-mysterious` | Overworld — Mysterious Frontier | 76–108 BPM, 4/4 | Modal flute, harp and shifting pads for unexplored continents and uncertain routes. |
| `jrpg-airship` | Travel — Airship Flight | 128–166 BPM, 4/4 | Soaring strings and brass above fast arpeggios for freedom, altitude and rapid travel. |
| `jrpg-sailing` | Travel — Sailing Ship | 82–118 BPM, 6/8 | Rolling compound-meter melody and swaying accompaniment for sea voyages. |
| `jrpg-desert` | Area — Desert Expanse | 84–122 BPM, 4/4 | Dry percussion, double-harmonic colour and plucked strings for heat and ancient roads. |
| `jrpg-forest` | Area — Enchanted Forest | 68–106 BPM, 4/4 | Woodwind calls, harp figures and luminous modal harmony for living forests. |
| `jrpg-plains` | Area — Open Plains | 92–124 BPM, 4/4 | Bright folk-like theme, steady travel rhythm and broad consonant harmony. |
| `jrpg-mountain` | Area — Mountain Ascent | 78–112 BPM, 4/4 | Horn calls, rugged strings and deliberate rising sequences for climbing toward high places. |
| `jrpg-underground` | Area — Underground Caverns | 52–88 BPM, 4/4 | Low drones, echoing flute and sparse mallets for deep caves and subterranean ruins. |
| `jrpg-volcano` | Area — Volcano and Fire | 122–166 BPM, 4/4 | Aggressive low ostinato, brass stabs and chromatic heat for lava-filled regions. |
| `jrpg-ice` | Area — Ice and Snow | 60–96 BPM, 4/4 | Celesta, bells, glassy pads and spacious melody for frozen landscapes. |
| `jrpg-ancient-ruins` | Area — Ancient Ruins | 58–92 BPM, 4/4 | Harp, choir and modal fragments for forgotten civilizations and buried history. |
| `jrpg-mechanical-dungeon` | Dungeon — Mechanical Fortress | 112–152 BPM, 4/4 | Clockwork percussion, synth bass and repeating patterns for factories and machines. |
| `jrpg-occult-dungeon` | Dungeon — Occult Depths | 62–98 BPM, 4/4 | Organ, choir, ritual pulse and unstable minor harmony for forbidden underground spaces. |
| `jrpg-romance` | Emotion — Romance | 56–86 BPM, 6/8 | Tender piano, strings and answering woodwind phrases for affection and intimacy. |
| `jrpg-sorrow` | Emotion — Sorrow and Farewell | 44–72 BPM, 4/4 | Restrained solo melody, descending minor harmony and spacious accompaniment for grief. |
| `jrpg-hope` | Emotion — Hope Returns | 68–98 BPM, 4/4 | A fragile major theme that gradually gains strings, countermelody and luminous harmony. |
| `jrpg-suspense` | Emotion — Suspense and Uncertainty | 58–94 BPM, 4/4 | Quiet pulse, unresolved harmony and sparse timbral changes for tense conversations. |
| `jrpg-revelation` | Emotion — Revelation | 66–102 BPM, 4/4 | Slow-building choir, strings and brass for discovery, truth and narrative transformation. |
| `jrpg-comic-relief` | Emotion — Comic Relief | 108–150 BPM, 4/4 | Playful staccato woodwinds, pizzicato and odd little rhythmic answers. |
| `jrpg-character-theme` | Narrative — Character Theme | 76–118 BPM, 4/4 | A clear adaptable leitmotif with lyrical lead and balanced accompaniment for recurring characters. |
| `jrpg-ending-credits` | Narrative — Ending Credits | 62–98 BPM, 6/8 | Long-form emotional summation with piano, orchestra and callbacks suitable for a finale or credits roll. |

## Classic console and tracker library (12)

| Style ID | Display name | Tempo / meter | Purpose |
|---|---|---:|---|
| `retro-8bit-platform` | 8-bit — Platform Adventure | 132–176 BPM, 4/4 | Fast bright pulse leads, economical bass and sparkling arpeggios for jumping and movement. |
| `retro-8bit-adventure` | 8-bit — Adventure World | 104–146 BPM, 4/4 | Memorable heroic melody and compact looping harmony for classic exploration. |
| `retro-8bit-dungeon` | 8-bit — Dungeon Depths | 78–116 BPM, 4/4 | Sparse minor pulse, low square bass and mysterious arpeggios for enclosed dangerous areas. |
| `retro-8bit-boss` | 8-bit — Boss Battle | 158–196 BPM, 4/4 | Rapid arpeggios, chromatic pressure and dense noise-channel percussion for climactic fights. |
| `retro-16bit-action` | 16-bit — Action Stage | 132–178 BPM, 4/4 | Layered synthetic leads, sampled-style drums and energetic bass for 16-bit action. |
| `retro-16bit-racing` | 16-bit — Racing Circuit | 150–190 BPM, 4/4 | Fast syncopated bass, bright synth lead and relentless pulse for arcade racing. |
| `retro-16bit-shmup` | 16-bit — Shoot ’Em Up | 144–188 BPM, 4/4 | Heroic high-register lead, rapid bass and escalating arpeggios for scrolling shooters. |
| `retro-16bit-puzzle` | 16-bit — Puzzle Room | 96–136 BPM, 4/4 | Playful mallets, clean synthetic bass and repeating clockwork cells for puzzles. |
| `retro-16bit-metroidvania` | 16-bit — Labyrinth Exploration | 72–112 BPM, 4/4 | Dark pads, lonely lead and measured ostinato for interconnected ruins and caverns. |
| `retro-fm-arcade` | FM — Arcade Drive | 128–176 BPM, 4/4 | Metallic FM-like attacks, punchy bass and bright melodic hooks for late-1980s arcade energy. |
| `retro-tracker-demoscene` | Tracker — Demoscene Module | 118–168 BPM, 4/4 | Pattern-forward bass, sampled-style stabs and rapid phrase variation inspired by tracker modules. |
| `retro-handheld-rpg` | Handheld — RPG Journey | 96–138 BPM, 4/4 | Compact charming melody, simple bass and economical arpeggios for portable role-playing adventures. |

## PC and general game-score library (20)

| Style ID | Display name | Tempo / meter | Purpose |
|---|---|---:|---|
| `game-industrial-fps` | PC Action — Industrial Metal | 148–190 BPM, 4/4 | Aggressive General MIDI guitar riffs, pounding drums and synthetic alarms for fast first-person combat. |
| `game-dark-ambient-fps` | PC Action — Dark Ambient Intermission | 52–86 BPM, 4/4 | Low drones, distant industrial effects and sparse motifs for oppressive exploration between fights. |
| `game-medieval-dungeon-exploration` | Fantasy RPG — Vast Dungeon Exploration | 54–92 BPM, 4/4 | Ancient flute, organ, harp and choir for huge procedural medieval dungeons and wilderness interiors. |
| `game-medieval-dungeon-combat` | Fantasy RPG — Dungeon Combat | 112–152 BPM, 4/4 | Dark medieval battle pulse with strings, horns, organ and ritual percussion. |
| `game-isometric-crpg` | CRPG — Isometric Adventure | 72–112 BPM, 4/4 | Measured orchestral and folk colours for dialogue, travel and tactical exploration in a classic computer RPG. |
| `game-rts-base` | Strategy — Base Building | 84–118 BPM, 4/4 | Steady optimistic pulse, layered pads and restrained march for construction and planning. |
| `game-rts-battle` | Strategy — Large Battle | 118–158 BPM, 4/4 | Martial brass, low strings and driving percussion for armies engaging at scale. |
| `game-immersive-sim-suspense` | Immersive Sim — Suspense | 62–98 BPM, 4/4 | Sparse electronic pulse, dark pads and isolated acoustic detail for uncertain systemic exploration. |
| `game-point-click-mystery` | Adventure — Point-and-Click Mystery | 72–106 BPM, 4/4 | Quirky chamber instruments, understated rhythm and clue-like melodic fragments. |
| `game-space-4x` | Strategy — Space 4X | 60–96 BPM, 4/4 | Expansive synthetic choir, slow harmonic motion and precise pulses for galactic planning. |
| `game-cyberpunk-rpg` | RPG — Cyberpunk City | 104–144 BPM, 4/4 | Dark synth bass, neon lead and mechanized groove for futuristic streets and corporations. |
| `game-survival-horror-save-room` | Survival Horror — Safe Room | 44–68 BPM, 4/4 | Intimate piano, soft pad and fragile melody providing temporary safety and reflection. |
| `game-survival-horror-chase` | Survival Horror — Chase | 138–184 BPM, 4/4 | Heartbeat pulse, dissonant ostinato and relentless percussion for pursuit sequences. |
| `game-stealth-infiltration` | Stealth — Infiltration | 74–112 BPM, 4/4 | Muted pulse, low bass and sparse high signals for sneaking through guarded spaces. |
| `game-tactics-battle` | Tactics — Turn-Based Battle | 96–132 BPM, 4/4 | Deliberate martial pulse, clear motif statements and counterpoint for grid-based tactical combat. |
| `game-roguelike-dungeon` | Roguelike — Procedural Dungeon | 82–126 BPM, 4/4 | Compact modal loop with mallets, low drone and unpredictable accents for repeated dungeon runs. |
| `game-cozy-farming` | Cozy — Farming Day | 78–112 BPM, 4/4 | Acoustic guitar, flute and gentle light percussion for daily routines and friendly villages. |
| `game-city-builder` | Simulation — Peaceful City Builder | 82–118 BPM, 4/4 | Layered optimistic motifs, steady pulse and evolving orchestration suitable for long construction sessions. |
| `game-grand-strategy` | Strategy — Grand Historical Map | 68–104 BPM, 4/4 | Broad strings, restrained military rhythm and stately harmonic movement for empire-scale planning. |
| `game-adventure-title` | Game — Grand Adventure Title | 92–128 BPM, 4/4 | Immediate heroic theme, orchestra and fanfare-like cadence for title screens and opening menus. |

## Authoring model

`game-score-foundation` supplies loop-conscious form and a larger reusable gameplay rhythm vocabulary. `jrpg-foundation`, `retro-console-foundation` and `pc-game-foundation` specialize it. Combat, location, emotional-scene, industrial-metal and dungeon-synth foundations then provide narrower inheritance layers. Concrete packs override only the musical features that define their use case, so broad improvements can be made in one foundation without hand-editing dozens of files.

All new packs pass the same semantic validation as the original catalog. See [`style-pack-authoring.md`](style-pack-authoring.md) for JSON fields and merge behavior.
