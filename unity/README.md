# The Long Night in Unity

A rebuild of the game for Windows PC in Unity 6 (6000.3 LTS or newer) with the High Definition Render Pipeline. It is built around an RTX 3080 at 1440p and 60 frames a second or better. The browser version in `apps/` and `packages/` stays playable and is the reference for how the game behaves.

## Opening the project

For Windows 10 or 11 with a graphics card like the RTX 3080. You need about 30 GB of free disk space, and no knowledge of Unity.

**1. Install Unity.** It is free for a project of this size.

1. Download the Unity Hub from https://unity.com/download, install it, and sign in. A new account gets a free Personal licence. If the Hub asks for one, choose it.
2. In the Hub, open *Installs > Install Editor* and choose **6000.3** (Unity 6.3 LTS). The project was written against 6000.3.31f1, and any later 6000.3 should do. Other versions may not.
3. Leave the modules as they are. "Windows Build Support" for Mono comes with the editor.
4. Update the driver of the graphics card. DLSS needs a recent one.

**2. Get the files.** Download the repository as a ZIP, or clone it with Git. Unpack it to a short path that no cloud drive watches, such as `C:\LongNight`.

**3. Open it.** In the Hub, choose *Projects > Add > Add project from disk* and pick the folder **`unity`** inside the repository, not the repository itself. Click it to open.

**4. Wait.** The first opening is the slow one. It took about ten minutes on a PC with an i9-12900KF and an RTX 3080. Expect longer on an older one.

- Unity imports the files first. Its window may stand still and say that it does not respond. Leave it alone.
- Then the project builds itself, with a progress bar called *Building The Long Night*. You do not have to press anything.
- It is done when the console (*Window > General > Console*) says **`[Long Night] Everything is built.`**
- A question about another 6000.3 version can be answered with *Continue*. A question about *Safe Mode* means that the code did not compile: choose *Ignore*, and see step 7.
- If a window called *HDRP Wizard* opens, close it. Press nothing in it.

**5. Press Play**, the triangle at the top in the middle. It works in the scene *World*, which is open when the build is done. From anywhere else, choose *Long Night > Play* in the menu bar.

- Before you press Play, the scene shows the houses in a plain afternoon light on a bare ground, and a line at the top says that this only stands in. Trees, weather, people and the real light are made when the game starts.
- In the first minutes many things may be plain blue for a moment, because Unity compiles each shader when it is first seen. Look around, wait, and play again.
- On the title page, choose who you are and then *Walk alone*. W A S D walk, and you look where the mouse points. The left mouse button strikes, I opens your pack, M opens the map, O shows the way out of the city, Escape opens the menu, and F3 shows the pictures per second. In the editor, alone, F2 puts you out on the road and back into the city.
- Set the size of the Game window (the menu that says *Free Aspect*) to *Full HD* or *QHD*. Left alone, the game is drawn as small as the window and stretched, which looks soft and grainy. The editor is slower than the finished game, so judge the speed there.

**6. Make a game that runs without Unity.** Choose *Long Night > Make a Windows Game*. Or close Unity, open PowerShell in the folder `unity`, and run:

    powershell -ExecutionPolicy Bypass -File build.ps1

The first time takes long, because every variant of every shader is compiled. The game is then `Builds\Windows\The Long Night.exe`. The whole folder belongs to it.

**7. When something is red.** Try this first: choose *Long Night > Continue the Build*. It begins again at the step that failed and keeps the rest. If the console says that the game is built "but without" something, it can still be played: plain shapes stand in for what is missing.

If it stays red, send back:

- a picture of the console, with the **first** red line clicked so that its details show
- the file `%LOCALAPPDATA%\Unity\Editor\Editor.log` (paste that into the address bar of the Explorer). Take it before Unity is opened again, because every start begins a new one
- for the finished game, the file `%USERPROFILE%\AppData\LocalLow\The Long Night\The Long Night\Player.log`
- for `build.ps1`, the files in `unity\Logs`
- if it runs but looks wrong, a picture of the screen with F3 on, and what you expected

| What you see | What to do |
|---|---|
| Everything is pink | A shader failed. Send the console. As a test, open `Built/Settings/High`, set *GPU Resident Drawer* to *Disabled*, and play again |
| Buildings or trees are missing | The same test |
| Too dark, too bright, too foggy | Send a picture. The numbers are guesses that nobody has seen: `tools/unity/detail/day.ts` |
| People are capsules | The step for characters failed. The console names the file |
| No sound | Look for a yellow line about the sound library or the mixing desk |
| "The game is still being built" | Wait for the progress bar, then press Play again |

Saves are in `%USERPROFILE%\AppData\LocalLow\The Long Night\The Long Night` (*Long Night > Open the Folder of Saves*). To start all over, delete `Library` and `Assets/LongNight/Built` while Unity is closed. Saves are not touched by that.

**8. What the first real run has to show**, the likeliest trouble first. Each needs eyes, ears or a stopwatch. None could be checked without Unity.

1. The console ends with *Everything is built*, no step is named as missing, and no line says that a shader has errors.
2. Before Play, the scene shows houses in afternoon light on a bare ground, without snow, and the Game window shows them too.
3. Under *Project Settings > Quality* there are four levels, each with its own HDRP asset, and *Graphics > BatchRendererGroup Variants* says *Keep All*.
4. On the title page a person stands in lamplight, and not a capsule. The text is in the old typeface, and buttons answer to mouse and keys.
5. After *Walk alone*: ground, houses, trees and grass are all there, and nothing flickers. Walk behind a house, under trees and into the church: walls, crowns and the roof open.
6. The night is silver, dark and readable, and the day is not white. If not, send a picture; the numbers are in `Assets/LongNight/World/day.json`.
7. Walk past street lamps at night. Their shadows must come softly, stay while you stand, and not be left behind by people, doors or the gate.
8. People: feet stand on the ground, hands close round what they hold, coats do not flap or freeze, and nobody lies in a T. Stay in the square through dusk: doors open, boards close before the windows, cloths cover the stalls.
9. With F3 on, stand still in the middle of the town at night, then in the woods with the lantern lit. Write down both numbers, once with *Upscaling* on *Best quality* and once on *Fastest*. The second must be higher when the card is the limit.
10. A blow, a dodge and a warning on the ground: they answer at once, and sound, blood, sparks and marks come at the right moment. No crackling: the buffer of the sound is short. If it crackles, choose *Project Settings > Audio > DSP Buffer Size > Good Latency*.
11. *Make a Windows Game* finishes, and the finished game shows the same houses and trees as the editor.

## Layout

| Folder | Holds | Rule |
|---|---|---|
| `Assets/LongNight/Rules` | Items, trade, callings, combat, creatures, clock, server | Plain C#. No `UnityEngine`, so it can be tested without Unity |
| `Assets/LongNight/World` | Exported terrain, placements, colliders, lights, spawn data | Made by `tools/unity/`. Never edited by hand |
| `Assets/LongNight/Art` | Characters, motion, meshes, textures | Made by `tools/unity/` |
| `Assets/LongNight/Game` | Player, camera, lighting, interface, sound | Unity code that shows what the rules decide |
| `Assets/LongNight/Editor` | Import settings and the scene builder | Scenes are built by script, so that they can be rebuilt |
| `Tests/Rules` | Tests of the rules, run with `dotnet test` | Compared with recordings of the browser version |

## Rules

1. The server decides, as before. Solo play runs the same server in the process.
2. Metres, +Y up. The browser version is right-handed and Unity is left-handed: **Unity x = -x**, y = y, z = z, and yaw = -yaw. Exporters convert, so nothing inside Unity needs to.
3. Generated files are reproducible: the same command gives the same bytes.
4. No file over 50 MB, and as little binary data in the repository as possible.
5. A step that has not been run in a real Unity editor is reported as not run.

## The game itself

Any scene with a world in it gets the game by itself (`GameRoot.Appear`): camera, interface, sound and characters are made at the start and nothing has to be placed. Without the built world or characters, blocks and capsules stand in and the console says so.

**Opened in Unity 6000.3.31f1, every build step runs there, and it has been walked through in the editor: square, streets, gate and forest, by day and night. Fights, beasts and company have not been played yet.** What was checked outside:

| Part | Checked |
|---|---|
| Prediction, interpolation, joining, death and return, saves | `dotnet test unity/Tests/Play`, against the real server, also over TCP |
| Marks on the ground | Every move of every beast: what is painted is what the server strikes, at thousands of points and moments |
| Keys, sounds, ambience, score | The same tests: no key twice, every sound of the server and every layer has a cue, music changes on the bar |
| Ways | `WayTests`: 160 places inside the walls to the gate, the door step of every shop, every landmark and every stage, step by step against the real solids. No way through the river, from both banks. An answer at 700 places in the wood |
| Maps | `ChartTests` for places, turning, secrets and seams. The page and the small map drawn in a web browser from the game's own pieces and `Night.uss`, and looked at. Not seen in Unity |
| Pack | `PackTests` for shelves, room, belt, words and dots. The page drawn in a web browser with `Night.uss` at three sizes of words. Not seen in Unity, and mouse, keys and gamepad on it are untried |
| Look of marks and effect pictures | Painted with the game's own code and looked at |
| Layout of the interface | Drawn in a web browser from `Night.uss`. UI Toolkit may break lines elsewhere |
| Time from a key to the picture, alone at 60 frames a second | `FeelTests`, with the real session and server: 25 ms, at worst 33. The rest of Unity's own way to the screen is not in it |
| Doors, shutters and covers of stalls | Their shapes, drawn in Blender before the real meshes. Not their motion |
| Loudness of a busy moment | The recordings added up by script at the levels of the game: at most -5 dBTP before the limiter |
| Feel, rumble, DLSS, particles, light of lanterns and fires, the mixing desk | Not seen or heard |

| Folder | Holds |
|---|---|
| `Game/Contracts` | Interfaces between the parts |
| `Game/Session` | No engine: prediction, playback, saves in the user's folder, keys, aiming, surroundings, danger |
| `Game/Play/Flow` | `GameRoot` (title, opening, playing, leaving), `Visit` (one visit to a world), settings, stand-ins |
| `Game/Play/Stage` | Everybody and everything that the server tells of. `TownParts` hangs door leaves, boards and covers before the whole meshes of the town |
| `Game/Play/Effects` | Marks of coming blows, blood, trails, particles, what pain does to the picture |
| `Game/Camera`, `Game/Interface` | The view from above. Pages and signs, made in code and styled in `Resources/LongNight/Interface/Night.uss` |
| `Game/Sound` | `Logic` decides without the engine, the rest plays |
| `Editor/Play` | Build steps 520 to 560: sounds and mixing desk, effect materials, list of small things |

**Characters.** `WorldExtras.FindCharacters` takes an `ICharacterFactory` that stands in the scene, or loads the built characters. A character that is also an `IBodyView` gives way to blows and says where its lantern hangs. `kind` is the name of the entity ("player", "npc", "hound"). `look` is the calling of a player or the number of a townsperson. `act` is the server's name: "light1", "heavy", "dodge", "down", a move such as "hound_pounce", and "dead" for a beast that has just been slain. The player's own body also has "gather", "kneel", "revive" and "cook". The Professor has "cast" (0.9 s), "turn_shadow" and "turn_light" (1.5 s each), and `shadow` says how far she is the shadow of herself. It is empty for standing and walking.

**Sounds.** The story of a calling is told when it is picked on the title page, and people speak their first greeting to it. Files lie in `Art/Sound` as `<cue>_<n>.ogg` or `.wav`, and recorded lines in `Voice`. After adding some, choose `Long Night > Gather Sounds`.

- `tools/unity/cues.txt` and `music.txt` say what each should sound like. `python3 tools/unity/cue-list.py <file>` makes an order from them.
- `Game/Sound/Resources/LongNight/cues.txt` holds level, reach, spread and priority of each cue. Change it here to mix the game.
- `LayerTable`, `Interpreter`, `BeastVoices` and `Footsteps` say which cues are played together for what happens.
- **Loudness.** `Art/Sound/sounds.json` holds what a script measured: a gain for each group and a trim for each file. The step "Sounds and mixing desk" writes them into the library, and level 1 in `cues.txt` means as measured. After adding a line to `Voice`, run `python3 tools/unity/measure-voice.py`. A recording that nobody measured is played at -12 dB.
- **Room for what matters.** Music and ambience go down by 5 dB while somebody speaks or a beast announces a blow (`Desk.cs`). A limiter behind the ears catches peaks over -1.5 dB (`Logic/Limiter.cs`).
- **Memory and delay.** Effects are unpacked and start at once. Ambience, stories and the narration are read from the disk. Music lies packed in memory, because the tiers of a fight have to start on the same sample. The audio buffer is 256 samples.
- The mixing desk is made through classes that Unity does not publish. If a version refuses, the game mixes in code.

**From the hand to the picture.** A press that the next step would act on makes the session take that step in the same frame (`ClientSession.IsUrgent`), and the one after it comes later, so nobody gains steps. `PlayerStep.Accepts` says what a press could begin right now, and any other press waits for up to 0.28 s. The picture runs the time of an act by itself between steps. A blow that lands holds both bodies still for 45 to 135 ms, in place as well, but never the player's next act. Near a beast the body keeps its face to the aim (`Facing`). A world on the same PC draws others 80 ms in the past, a guest 140. Before this, a press was seen after 65 ms, at worst 82.

**Map and way.** M opens the map (left shoulder and Select on a gamepad), and O (left shoulder and A) leads to the north gate, or home to it from outside. A second press goes back to the errand.

| Part | Does |
|---|---|
| `Rules/World/Ways.cs` | Finds a way on foot from anywhere to anywhere: over the open ground of the city, which comes from the real solids, then along the road and off it |
| `Game/Session/Wayfinding` | `Goals`: whom each stage of the expedition leads to, also the first two, which the rules leave without a target. `Guide`: the present goal and the way there, found again when the player strays by 5 m, or when a stretch through the wood that was only a direction comes within reach. `Discovery`: what the company has come near, 74 m to each side. `Study`: the one thread at the back that searches and draws |
| `Game/Interface/Logic/Chart` | `ChartPainter` draws the map with pen and wash from the placements of the world, in pieces of 512 points. `Parchment` makes the sheet. `ChartLens` is the only way between places and points of the screen. `ChartOrders` knows which pieces are out of date, `ChartDots` which dots lie under the window, `ChartNames` which names have room |
| `Game/Interface/Chart` | `ChartView` moves the finished pieces, `MapPage` is the page, `MapViews` the small map and the mark on the ground |
| `Game/Play/Flow/WayKeeper.cs` | Joins them to one visit |

- **Up on the map is up on the screen,** and a needle shows north. The view of the game starts with north at the lower left, so a map with north up would have to be turned in the head at every corner. A button on the page puts north up for those who prefer it.
- Nothing is baked into files. The study needs about a tenth of a second for the ground of the city and one to three seconds for all pieces, measured with .NET 8 and not in Unity. Ways go first.
- In a frame the maps only move elements, which costs no layout and makes no garbage. Dots are laid again as the player passes them, and words only when they would say something else.
- **How far the dark reaches** (`Depth` in the rules) lies over the page in four tones, with a broken line at each border and the names along the lines, also where nothing has been discovered. `ChartDepth` makes it of triangles, laid again when the zoom has changed by a tenth. The small map does not show it.
- What is known is kept in `profile.json` under `map.<world>`, for each world and not for each character. The course of the road beyond that is not shown, not even by the dots.
- *Settings > Play* has *Small map* (no, usual, large) and *Show the way* (no, on the maps, on the ground too). The key for the way out shows that way whatever is set.
- The map does not stop the world, not even alone. The journal does not either.
- To look at the maps without Unity: `dotnet run -c Release -- <folder>` in `unity/Tools/MapPreview` writes every piece as PNG and both maps as web pages.

**Pack.** I opens it (left shoulder and Start on a gamepad), and a word at the top of the journal leads there. It does not stop the world. The sign beside the belt tells the key.

| Part | Does |
|---|---|
| `Game/Interface/Logic/Pack` | No engine. `PackSheet` sorts what is carried onto shelves, `PackWords` says what a thing does with numbers asked of the rules, `PackDeeds` lists what can be done with it and why not, `Arsenal` gives the dots by which two weapons are compared, `BeltPlaces` is the belt as the player has laid it out |
| `Game/Interface/Pack` | `PackPage` with `PackBody` (figure, gauges, worn trophies), `PackSlot` and `PackAbout` (the chosen thing and what can be done with it) |
| `Resources/LongNight/Interface/Figures` | The six callings as pictures of 512 by 1024, rendered from the game's own bodies while they stand at rest |

- E, X on a gamepad, or a double click does the first thing at once. Giving away needs its button. The number keys put what is chosen on that place of the belt.
- The belt is kept in `profile.json` under `belt`, one for all characters. The server knows nothing of it.
- What the server would refuse is dim, and the line below says why. `Rules/Items/Uses.cs` holds the reasons for both. Whether somebody is at rest only the server knows, so changing trophies sounds accepted when it has answered.
- The pointer shows a thing without choosing it, but only when it has really moved. Slots that slide beneath a still mouse change nothing.
- In a `FocusInEvent` the panel still names the element that had the focus before. The page therefore never asks for it there: places on the belt have a handler of their own, and the right side is written a moment later.
- Slots are made once. The page compares one number several times a second and lays itself out only when that has changed.
- **For what is coming:** `PackThing.Gear` holds edge, qualities, name and history of a piece, and the page shows whatever is set. New items after `Relic` land on the shelf *For the smith*. Nothing in the game sets either yet.
- Nothing can be dropped, because the rules know no such thing.
- To look at it without Unity: `dotnet run -c Release -- pack <folder>` in `unity/Tools/MapPreview` writes web pages of an empty, a usual and a full pack, with a real server behind them.

**Company.** "Open your world" listens on TCP port 7777, and the note at the start names the addresses. Over the internet the host has to forward that port or share a VPN.

**Numbers to turn first:** `Hold` in `Feedback.cs` (how long a blow stops both bodies), `OverheadCamera` (distance, lead, shake), `Brightness` in `Glow.cs`, `VeilPainter` (how strongly marks shine).

## The rules assembly

`Assets/LongNight/Rules` holds the whole headless game. It began as a port of `packages/shared` and `packages/game`, and is now the leading version. Start with `Server/GameServer.cs`: make a `WorldMap` and a `GameServer`, call `Connect` with an `IClientLink`, pass messages to the connection it returns, and call `Tick` 30 times a second from one thread. `Network/ServerLoop.cs` does all of that on a thread of its own.

- **Space.** Everything inside keeps the browser version's coordinates. `Maths/UnitySpace.cs` is the only conversion. Files from the exporter are in Unity space already, so do not convert those again.
- **Physics** is behind `IPhysics`. `PlainPhysics` needs no engine. The server and every client must use the same one, or prediction will disagree.
- **Foes.** Strokes, quarrels, marks and auras know what they strike only as an `IFoe`. Harm goes through `GameServer.Land` or `Drain`, and healing somebody through `Cure`. What the next stages find there is in `docs/night/README.md`.
- **Mathematics.** Use `StableMath` for sine, cosine, arctangent, exponential and length. `System.Math` gives other last digits on other systems, and each machine builds the world for itself. A test enforces this.
- **Language.** C# 9 and .NET Standard 2.1. The test project compiles the library with those settings.

Run the tests with .NET 8 or newer:

    dotnet test unity/Tests/Rules

`Tests/Rules/Fixtures` holds recordings of the browser version. After a change there, make them again and commit the result:

    npx tsx tools/unity/record-rules.ts

The day of twelve minutes and the new town made parts of the recordings void. They are not thrown away but played with the old numbers: `Pace.Browser` holds the lengths of time of the browser version, and `Tests/Rules/Support/BrowserTown.cs` its townsfolk. Retired are only the comparison of the default day, of the seconds for which a meal lasts, and of the words on the oil flask.

The recordings were made without beasts, and leave out clues, folklore, death and strokes that are cut short, because all of those were designed anew here. The older recordings of the three first creatures (`answers`, `falling`, `rarities`) are retired for the same reason. The new behaviour has tests of its own in `Tests/Rules/Behaviour`.

| Compared | Tolerance |
|---|---|
| Random numbers, mathematics, tables, prices, terrain, trees, solids, message checks | None |
| Whole nights without beasts, the old town, trade, cooking and expedition: all state every tenth tick | None. Both sides use the same simple physics for these runs |
| Messages and saves of those runs | 1e-9 |
| Movement through the real physics (Rapier) | 0.35 m after 8 s in open country, 0.8 m among walls, 0.1 m in height. Two exceptions: the bridge rail, where Rapier loses a third of its speed, and one fall down a cliff |
| The whole road on foot | 2% in time |
| Rays | 5 mm |

## Beasts, trophies and death

**What a client is told.** Everything below arrives typed in `SnapshotMessage` and `EventsMessage`. Nothing has to be guessed from names.

| To show | Read |
|---|---|
| The mark of a coming blow | `SnapshotMessage.Telegraphs`. Draw `Move.Shape` at `Mark`, from `BeginsAtMs` to `LandsAtMs`. `Move.Veil` says in what: shadow, frost, candles, water, leaves or roots. Until `IsSet` the mark may still turn |
| A wave, a front or falling points | The same telegraph after `LandsAtMs`, for `Move.Lasts` seconds: `Speed` and `Thickness`, or `Mark.Points` one after another every `Shape.Every` seconds |
| The pose of a beast | `EntityState.Animation`. It is the id of a move, with `Move.Pose` and the times of the move, or a state: `walk`, `run`, `stare`, `reel`, `bow`, `turn`, `beckon`, `reveal`. `Manner` is 0 to 2, `Target` is whom it looks at, `Bare` means that its weakness was used |
| Sounds | `SoundEvent`. `Cue` is a name of its own (`hound_snap_tell`, `hound_snap_land`), and `Sound` with `Pitch` is a shared recording that stands in for it. `Sounds.Own` and `Sounds.Shared` list them all |
| What comes before a beast | `OmenEvent` with words and a place, an entity of kind `Sign`, and `World.Hush`, from 0 to 1, for how quiet the animals have fallen |
| The course of a fight | `BeastEvent`: `Meet`, `Turn`, `BreakOff`, `Slain` |
| A trophy | `TrophyEvent`, and name, history, effect and button text in `Trophies.Get`. `SelfState.Worn` and `Rites` are the slots and their waits |
| Health that can be won back, and a wound that is closing | `SelfState.Owed` and `Mending` |
| Lying fallen | `SelfState.TimeLeft` in seconds |
| The aura of a Professor | `EntityState.Aura` and `SelfState.Aura`, null for everybody else. For the player herself `ClientSession.Body.Aura` is ahead of both. It changes at the end of the act `turn_shadow` or `turn_light` (`Healing.TurnTime`) |
| Her spell | The act `cast` (`Healing.CastTime`), and a `CureEvent` for everybody whom a spell or a herb has reached: `By`, `Target` and `Kind` |
| Her strength | `SelfState.Mana` and `MaxMana`, `SpellWait` and `AuraWait` in seconds |
| The hook of a Veteran | For the player himself `ClientSession.Body.HookOut` and `HookHolds`, which are foretold. Of others an entity of the kind `Hook`: `Look` is whose it is, `Target` whom it holds. `SelfState.SpellWait` is its wait |
| A riposte that is open | `ClientSession.Body.Riposte` in seconds |
| Full health and breath | `SelfState.MaxHealth` and `MaxStamina`. They are not 100 for every calling |
| The end | `DeadMessage` with a `DeathReport`. The same connection may then send a new `JoinMessage` without a token |

**The first beast** that a company meets in which nobody has met one before is a warning (`Creatures/Counsel.cs`): 70% of the health, 60% of the harm, longer rests, only its first manner. It goes when somebody is badly hurt or when it has lost 40% of its health, and none of its blows kills. `CounselEvent` brings plain advice: at the first sign what can still be done, at the third what the beast cannot bear, with the line for the journal, and at the meeting how to get away. Words in braces are actions, and the client writes the player's own keys there. `CharacterSave.Encounters` counts meetings.

**Rules worth knowing.** Every blow is decided from the shape that is drawn, and nothing else. A bandage or a meal heals slowly while a beast is near, and the next blow undoes what is still to come. After a parry the one who parried has 1.9 seconds for a riposte. A dodge, or the next stroke, may cut short the recovery of a stroke that has landed. Whoever falls again in the same night has less time and is slower to raise. Every beast lets go of somebody who only runs: after 24 seconds, the Voice after 13.

**The Professor** (`Server/GameServer.Professor.cs`, numbers in `Healing`). `CastMessage(id)` heals a player, her own id herself, `AuraMessage(kind)` changes her aura, and `UseMessage(ItemId.Yarrow)` shares a herb. Healing herbs are things of the kind `Gather` that only she is told of.

- **Send the first two through `ClientSession.Send`.** It begins the act in the predicted body in the same frame, unless `Healer` says that the server will refuse it. `ClientSession.WhyNotCast` and `WhyNotTurn` give the reason in words, or null. `CanCast` makes no words and is the one to ask in every frame.
- **Such a message keeps its place among the commands.** The server acts on it after the command that was sent before it, and `SelfState.Answered` counts those it has dealt with. So prediction runs them again at the right step and never has to be corrected. Any later act that no button asks for should go the same way: `PlayerStep.Begin`.
- **On the screen** (`Visit.Craft.cs`, `Effects/Auras.cs`). Y, or a side button of the mouse, casts on the companion whom she points at (`Targets.ToMend`), the wounded first, and on herself when it is nobody, with Alt held, or with U. P turns her into the shadow and back, and N shares a herb. On a gamepad these are LB with RB, LT, RT and the right stick pressed. Rings on the ground are painted once (`RingPicture`) and use the material of the marks, so nothing has to be built anew for them. Nobody has seen any of it in Unity yet.
- **The shadow of herself.** `CharacterState.shadow` goes from 0 to 1 over the act `turn_shadow` and back over `turn_light` (`Shade`). What the body makes of it is up to the character view.
- **Her sounds** are recipes in `LayerTable`, made of recordings that were there: `cast`, `spell`, `turn_shadow`, `turn_light`.
- **Her lines are recorded**: `story_professor` and the five `say_*_hail_professor`, in `Art/Sound/Voice`. How they were made is in `Art/Sound/CREDITS.md`.

**The Veteran** (`Movement/Grapple.cs`, `Server/GameServer.Veteran.cs`, numbers in `Hooking` and `Fencing`).

- **`HookMessage(yaw)` shoots,** and goes through `ClientSession.Send` like a spell. The hook flies, bites and hauls inside `PlayerStep`, which is given the foes within its reach (`Throng.Quarry`). It catches somebody only when the way from the claws to the skin is open too (`Grapple.IsOpen`), because they reach 0.3 m and a wall can be thinner. Dragging the small ones is the server's alone. Its crowd (`Hooking.Quarry`) has room for a whole swarm, since it looks much further than bodies touch: were it full, server and client could leave out different ones. A beast that stands still is foretold to the bit at any delay.
- **The action travels in four bits, and `Haul` has taken the last value.** The next `ActionId` needs a wider place in `SnapshotWire`.
- **On the screen** (`Visit.Hook.cs`, `Effects/Chains.cs`, `Session/Scene/Hooks.cs`). The key of the Professor's spell shoots. The ring that marks her patient lies under whoever would be caught.
- **His body** is `veteran.fbx`, made by `veteran.py`. It brings its launcher, with a crank that turns under his fist, and the grapnel is a thing of its own (`Gear/grapnel`) that `CharacterView` hangs into the muzzle until it is shot. `Humanoid.Muzzle` and `IHookView.TryMuzzle` say where the chain begins. If the model is missing, `Style.StandInFor` still lends him the hunter's, whose left forearm shrinks to nothing behind the launcher of `veteran_gear.py`. `Chains` draws the hook in flight with `grapnel` and `chain_piece`, which it gets from `IHookView.TryIron`. `Hooks.Lay` puts one piece after the other from the ring of the grapnel back into the barrel, each at its true length, so links come out of the muzzle and never slide through each other. `Hooks.Chain.cs` holds that without the engine. For a borrowed body `Chains` turns a plain grapnel and plain links itself.
- **His gear** is made by `tools/unity/veteran_gear.py`: rapier, sheath, and the launcher for a borrowed body. Beside his own iron arm every weapon at the hip hangs lower and closer, with the hilt before the barrel (`BesideIron`), and the launcher is carried further out (`HangsMore`, `TuckedMore`, `StoopsMore`). These numbers belong together: `VeteranTests` measures hilt and sheath against barrel and drum at every pace and in a stoop.
- **His lines are not recorded yet:** `story_veteran` and the five `say_*_hail_veteran`, in the list of `SoundTests`, and four `taunt_*_veteran_1`.

**Saves.** `FilePersistence` keeps a world in a folder. A dead character is saved as a `CharacterSave` whose `Death` is set. Keep that file: it is what stops the token from opening the character again.

**Balance.** Bots with a reaction time of 280 ms, imperfect timing and mistakes fight each beast. Run this after any change to moves, beasts, weapons, callings or healing:

    dotnet run -c Release --project unity/Tools/Balance -- 60

Add `first`, `warned`, `alone`, `helped` or another set to see only that, and names of beasts or callings.

The aim is about half of careful first attempts won alone, about 70% for four who help one another, and 2 to 5 minutes for a fight that is won. Last measured, with 40 fights for each team, so give or take 8 points where one team stands alone:

| Fights won | Hound | Widow | Warden | Voice | Saint | All | Seconds to win |
|---|---|---|---|---|---|---|---|
| Careful, first attempt, alone | 59% | 50% | 56% | 57% | 58% | 56% | 187 |
| The same, two together | 74% | 50% | 65% | 52% | 59% | 60% | 190 |
| The same, four together | 92% | 62% | 78% | 70% | 60% | 72% | 242 |
| Practised, alone | 84% | 80% | 84% | 61% | 89% | 80% | 204 |
| Careless and without the lore, alone | 0% | 0% | 0% | 0% | 0% | 0% | |

The table above is that of the four callings of before. Since then, each calling alone in 1,000 careful first attempts and 400 practised ones, and companies with and without a Professor in 500 fights:

| Fights won alone | Soldier | Cook | Merchant | Farmer | Professor |
|---|---|---|---|---|---|
| Careful, first attempt | 70% | 59% | 47% | 40% | 23% |
| Practised | 92% | 80% | 74% | 65% | 45% |

The Veteran came later. With 300 fights for each beast he wins 51% of careful first attempts alone and 81% of practised ones: 73 and 93% against the hound, 31 and 76% the Widow, 50 and 89% the Warden, 50 and 59% the Voice, 50 and 87% the Saint. In the place of the soldier a company of four wins 65 of 100 fights and not 73, and in the place of the merchant 72. In whole nights among the packs, alone and careful, he lives as often as the soldier: 100, 78 and 73 of 100 in steps II to IV, against 100, 71 and 72, and 96, 60 and 24 for a cook. For bots his hook is worth little more than it costs. They shoot it at the right moment and do nothing clever with it.

| Careful companies | Won | Falls |
|---|---|---|
| Soldier alone, and with a merchant | 72%, 66% | 0.3, 0.9 |
| Soldier and Professor | 66% | 1.0 |
| The same, if she could not heal | 41% | 1.4 |
| Soldier, merchant, farmer | 72% | 2.4 |
| The same and a cook | 73% | 4.3 |
| The same and a Professor | 74% | 3.9 |
| The same and a Professor who could not heal | 45% | 6.2 |

She wins least of all, and what she cannot do with a blade she makes up for by keeping others up. Her bot casts, shares herbs, and becomes the shadow only to finish a beast that has an eighth of its health left. It almost never beats the Warden alone: none of 300 careful fights, and 13% of the practised ones.

Against the hound alone this table seems to put her second of the five (careful 63%, merchant 58%, practised 89% against 74%). That comes from the bots and not from her. They see to a wound below 55 health. The hound's first pounce leaves her under that, so she reaches for linen at once, while a merchant with 65 left goes on and dies of the next blows with the linen still in the pack. `mindful` plays the same fights with bots who see to it below 70. Then she is last against every beast, in 300 fights for each number:

| Careful / practised, `mindful` | Hound | Widow | Warden | Voice | Saint | All |
|---|---|---|---|---|---|---|
| Soldier | 89 / 99% | 58 / 91% | 73 / 98% | 83 / 87% | 77 / 95% | 76 / 94% |
| Cook | 98 / 99% | 69 / 90% | 63 / 96% | 69 / 77% | 82 / 94% | 76 / 91% |
| Merchant | 98 / 99% | 60 / 84% | 42 / 87% | 65 / 73% | 71 / 88% | 67 / 86% |
| Farmer | 74 / 96% | 28 / 70% | 68 / 95% | 50 / 58% | 57 / 89% | 55 / 82% |
| Professor | 68 / 94% | 24 / 66% | 0 / 8% | 24 / 37% | 14 / 53% | 26 / 52% |

Of careful bots that ran once their bandages were used up, nearly all got away with their lives.

**A newcomer** is a careless bot: slow, badly timed, greedy, without the lore. With 40 fights for each beast and calling:

| Careless, alone | Dies | Gets away | Wins | Seconds |
|---|---|---|---|---|
| Any beast, and never runs (as before) | 100% | 0% | 0% | 125 |
| The first beast of their life | 0% | 100% | 0% | 101 |
| A later beast, and runs at 60 health, as they were told | 1% | 99% | 0% | 43 |
| The same, with what the advice named in the pack | 0% | 100% | 0 to 1% | 54 |

These are bots. No person has played these numbers.

## Playing together

`ServerLoop` with a `Port` opens the game of a host to others over TCP, by default at port 7777. A guest uses `NetClient.ConnectAsync("192.168.1.20")`, and both get an `IServerLink`. `NetHost.LocalAddresses()` lists what the host can tell their friends. A snapshot is packed as the difference to the last one that was really sent (`Network/SnapshotWire.cs`), so packer and unpacker belong to one connection, and whoever comes back begins with a whole one. Everything else is JSON. What happens is told in the tick in which it happens, and not with the next snapshot. Over the internet the host's router has to forward the port. Traffic is not encrypted, so a token could be read by somebody on the same network.

A server without a screen, for a world that stays open:

    dotnet run -c Release --project unity/Tools/Server -- --saves my-world

## Making the art and world files

`tools/unity/export.sh <folder of raw exports>` makes everything in `World` and `Art` again, in about 20 minutes. It needs Node, and Python with `pip install bpy numpy pillow ufbx scipy embreex`. `World/FORMAT.md` describes the files.

| Script | Makes |
|---|---|
| `meshes.ts` | `Art/Meshes`: buildings, props, trees, plants, weapons and sculpted props |
| `world.ts` | `World`: terrain, placements, trees, undergrowth, colliders, lights, stains, places, people |
| `dressing/` | What the plague left: kit, plan, decals, flowers, and `Rules/World/Dressing.Table.cs` |
| `detail/` | What people left behind, and the light of the day: see "The day and the detail" |
| `motion.ts`, then `characters.py` | `Art/Characters`: people, the hound and their motion. The clips as FBX, for an animation program, go to `Reference/Motion`, outside of what Unity imports |
| `professor.py` | The Professor: `professor.fbx`, her entries in `rigs.json` and `avatars.json`, and her three pictures. Run it after `characters.py`. See `docs/ASSET_PIPELINE.md` |
| `fiends.py` | The small demons of the night: `ribling`, `murmur_shroud`, `murmur_drowned` and `crawler`, each with three levels, its entries in `rigs.json` and `avatars.json`, and four pictures. Run it after `characters.py`. See `docs/ASSET_PIPELINE.md` |
| `veteran.py` | The Veteran: `veteran.fbx`, his entries, his three pictures, and `grapnel` and `chain_piece` in `Gear`. Run it after `characters.py`. See `docs/ASSET_PIPELINE.md` |
| `gear.py` | `Art/Characters/Gear`: tools and burdens of the town, scabbards and straps. Run it after `characters.py`, since the straps are fitted to the clothes |
| `textures.ts`, then `materials.ts` | `Art/Textures` and `Art/materials.json` |
| `../../unity/Tools/ClipAudit/audit.py` | Nothing. Measures clipping between all that is drawn and fails above its limits. Run it after every change to placements, meshes or solids |
| `check.py` | Nothing. Reads every file back and fails when something is wrong |
| `preview.py` | Pictures of the exported files, to be looked at after every change |

The raw exports are not in the repository: `<name>.rig.glb`, `anim.<clip>.glb`, `hound.low.glb` and `props/<name>.low.glb`, as for `npm run import-models`. `world.ts` and `materials.ts` work without them. The exporters read private tables out of the source of the browser game, so that it needs no change. They stop with a message when such a table has moved.

## The day, the town and the wild

| Part | Where | For whoever draws it |
|---|---|---|
| Length of the day | `Rules/Config/DayCycle.cs` | `ClientSession.Cycle`. Never write a number of minutes anywhere else |
| What follows from it | `Rules/Time/Pace.cs` | `GameServer.Pace`. Derived from the cycle of the server |
| People | `Rules/Town` | `EntityState.Animation` is "move", "talk" or one of `Pastime`, and `Prop` one of `TownProp`. Both may name something that has no picture yet. A child has `PersonInfo.IsChild` and `Look` 60 to 65 |
| Lamps, doors, shutters, windows, smoke, stalls, shops | `Rules/Town/TownState.cs` | `ClientSession.Town`. The numbers are those of `TownPlan.Of(map)`, whose placements have the same `Id` as `placements.json`. A world view that has a method `SetTown(TownState, TownPlan)` is told of every change |
| Resting | `Rules/Server/GameServer.Rest.cs` | `SelfState.IsResting`. Whoever kneels by a fire after sunset rests until they move, and when everybody does, the hours go by six times as fast |
| The dead cart | `HandCart` | Whoever holds the prop "handcart" pulls it. Call `HandCart.Follow` once a frame |
| Small animals | `Rules/Wild/WildLife.cs` | `Session/Scene/Wilds.cs` keeps it running. Draw every `Animal` that `IsVisible`, and play `Calls` |

- **A timetable** is a list of duties, and a duty a list of stops, each with a place, an act and perhaps a chore such as lighting a lamp. Hours are shares of dawn, day, dusk or night.
- **Doors.** `HouseDoor` works out where the mesh has its door. `tools/unity/doors.py` reads the meshes again, and a test compares them. People vanish 2.4 m behind the threshold, never in the street.
- **Nobody is simulated while nobody can see the town.** When somebody comes within 200 m of the wall, everybody is put where the hour wants them.
- **Cost.** Measured on a shared server CPU: 0.4 ms for a tick in the square by day, and nothing on the road. The town's lamps and doors take about 100 bytes a second. Snapshots take 2 KiB a second for each guest in the square at noon with 28 people. They took 60 while each was sent whole as JSON. Solo play sends nothing.
- **To add somebody,** write them into `Residents.cs`. `TownTests` then watches a whole day for people who touch, clip, jump, vanish or wait for ever.

Lines that townsfolk say are in `Rules/Town/TownTalk.cs`. Their recordings would be named `say_town_{subject}_{number}`. None exist yet, so these lines are silent.

## The project and the world

**The build.** `Long Night > Build Everything` in the menu bar does the same again from the start, and `Long Night > Continue the Build` goes on after an error. The console names the step and what to do. Everything that is made lies in `Assets/LongNight/Built`, which is not in the repository.

**Every build step has run in Unity 6000.3.31f1, and the town and the forest have been looked at there.** What was checked outside, and how:

| Part | Checked |
|---|---|
| C# | Compiles against the managed assemblies and package sources of 6000.3.31f1 |
| Shaders | `Surface` and `Ground` compile with DXC, all raster passes and three of the ray tracing passes. The raster passes also compile with FXC, the compiler that Unity uses for them, in some fifteen sets of keywords: for the GPU Resident Drawer, for instances, for leaves, with each kind of decal and shadow |
| Importers | `dotnet test unity/Tests/World` reads every mesh, tile, tree, plant and placement with the code that Unity runs |
| Dressing | `dotnet test unity/Tests/Rules`: same solids in picture and rules, streets, road, clues and gathering places stay free |
| Look | Drawn in Blender from the same files with `preview.py above`. Fog, puddles, decals on uneven ground, wind, rain and the grade exist only in Unity and have not been seen |

**Build steps.** Any static method with `[BuildStep(order, "title")]` from `LongNight.Editor.Build` takes part. Steps run in slices, so the editor stays alive, and finished ones are kept in `Library/LongNight.build.json`. Raise `Version` when a step makes something new. A step marked `Optional` may fail: the build says so, goes on, and tries it again on `Continue the Build`.

| Folder | Holds |
|---|---|
| `Editor/Project` | The build itself, player settings, one HDRP asset for each quality level |
| `Editor/World` | Importer for `.lnm`, texture rules, materials, prefabs, library and scene of the world |
| `Game/World` | `NightWorld` (the `IWorldView`): land, trees, plants, lamps, sky, mist, rain, cutaway, marks |
| `Shaders` | `NightSurface.hlsl` holds weather, moss, glass and the cutaway. `Generated` is HDRP's Lit shader with calls to it |

**Shaders follow the package.** `Editor/World/HdrpTemplate.cs` copies Lit.shader, LitData.hlsl and LitProperties.hlsl of the installed HDRP and adds a few lines. The step "Shaders" does so again when the package differs, and says so when it no longer fits. To make the copies outside Unity: `LONG_NIGHT_HDRP=<package folder> LONG_NIGHT_WRITE=1 dotnet test unity/Tests/World`.

**Quality levels** (`NightQuality.Set`): Low, Medium, High and Ray traced. High is meant for an RTX 3080 at 1440p: DLSS Quality, shadows of 4096 texels, seven lamps with cached shadows, 1.4 million cells of fog. Where DLSS is missing, HDRP falls back to STP. Ray traced adds reflections and bounced light and needs Direct3D 12.

**Numbers to turn first** if the picture is too dark, too bright or too foggy: `tools/unity/detail/day.ts` (light, exposure, fog and grade for twelve moments of the day), `Brightness` in `LampField.cs`, `Grades` in `MaterialStep.cs`.

**Shadows of lamps are cached.** `LampField` asks HDRP to draw what stands still (`staticShadowCaster`, set in `PrefabStep` and `GroundStreamer`) once, when a lamp comes among the nearest seven. In every frame HDRP copies that and adds what moves. The atlas for it holds 64 squares of 512 texels, and seven lamps need 42. Whatever is moved by a script at run time must not be a static caster, or its shadow stays behind.

**The cutaway** (`NightCutaway` in `NightSurface.hlsl`, sums for whole things in `NightCut.hlsl`) shows the player and leaves nothing hanging in the air.

- **Houses** that stand between the camera and the player sink to his hip along their whole row, within 0.7 seconds, under a lid that shows their walls and a floor of slate (`SunkHouses.cs`). All others stand to the roof, and open only where they hide the street close round him.
- **What stands or hangs by itself**, a lamp, a statue, a chain, washing, a tree in the city, goes as a whole or stays as a whole, and fades within a quarter of a second. Bridges and gates give way piece by piece. Signs, awnings and pipes go with their house. `tools/unity/streets/cut.ts` writes the kind of each thing into its vertices.
- **In a shop** (`NightShopCut`) all above the ceiling of that room goes, the walls towards the camera end at one metre together with what leans on them, and no lid lies over the house. Every other house between the camera and the room sinks (`HidesRoom` in `SunkHouses.cs`), and whole things in the way fade (`NightBeforeRoom`). `Cutaway.KeepDry` keeps rain and snow out of it.
- **In the woods, and at churches and city walls**, a tube opens round the line of sight, as before.

`TownWindows` tells the shader where houses stand, which way they look and which number each has. `python unity/Tools/ClipAudit/audit.py --only cutaway` measures what still hides the player, in the streets, beside bridges and stairs and in the rooms of the shops, how much of those rooms is hidden, and counts pieces that are left in the air. `cut.py` beside it does the sums of the shader again: change both together. The rest is in `docs/streets/stones.md` and `shops.md`.

**The ground** varies over 2 to 17 metres in the shader: dark wet earth, dry humps, pools in the hollows, and two ruts along the road, which `Terrain/way_*.png` places. Two buildings of the browser game stood on a slope. The land under them is levelled in `tools/unity/dressing/level.ts` and `Rules/World/Levelled.cs`, for the played world only.

**Dressing.** `tools/unity/dressing/plan.ts` lays about 800 solid things and 3,000 flat ones over the world of the browser game, which it does not change. After an edit: `npx tsx tools/unity/meshes.ts dressing`, `world.ts`, `dressing/rules.ts`, then both test projects. `new WorldMap()` is the dressed world. `WorldMap.Bare()` is the one that the recordings were made in.

## The streets of the city

Three parts that were made side by side and have notes of their own:

| | What | Notes |
|---|---|---|
| Stones | Bridges, stair towers, piers, bays, gates of iron, the worn paving, the cutaway | `docs/streets/stones.md` |
| Shops | Seven traders with a room each, their goods, doors, customers and hours | `docs/streets/shops.md` |
| Life | A crowd without names, meetings, funeral, penitents and market, animals, sounds of work | `docs/streets/life.md` |

They are laid over the dressed world in this order by one line each in `scene()` of `tools/unity/prototypes.ts`. `tools/unity/export.sh` runs their exports in the right order. `Rules/Town/Crowd/StreetCrowd.cs` is the crowd of the streets, which each client plays by itself from the seed and the clock. `Rules/Movement/Crowd.cs` is something else: the bodies that push one another in a fight. `WholeTownTests` walks through all of it together: every street, every shop at ten hours of the day, two players through a day and a night.

## The day and the detail

**One curve for the light.** `tools/unity/detail/day.ts` describes twelve moments, from first grey over noon, sunset and moonrise to the hour of the wolf: sun, moon, sky, fog, ground mist, exposure, grade, rime, dew, smoke. Each belongs to a phase and a share of it, so the curve fits any length of day. `Game/Day/Curve/DayCurve.cs` runs a smooth line through them, and `Game/World/Atmosphere.cs` turns it into HDRP. After an edit run `day.ts` and `day.py`, then `dotnet test unity/Tests/Day`, which compares the game with the pictures and fails when brightness jumps, swings or steps.

**The exposure is part of the curve** and is never measured from the picture, so nothing can make it pump. The only other change is a third of a stop on the way through a door.

**One light is sun and moon.** HDRP lets a single directional light throw shadows. It changes over in the blue hour, while neither gives any light. It turns in every frame, by at most 0.75 degrees a second.

| Shadows that always move | Choice |
|---|---|
| No steps | At 60 frames a second an edge moves by about a tenth of a pixel in each frame |
| No shimmer | The roll of the light follows the pole of its path, so texels slide along one axis. The soft edge (2.1 to 2.6 degrees) is wider than two texels |
| Cascades | Two, with wide borders. Their length changes only with the zoom, in steps of ten metres |
| Cost | They cannot be cached, so both are drawn in every frame: see the table of the budget below. Crowns of near trees throw the shadow of their next level, and plants that of their lighter mesh |
| If that is too much | Medium quality halves the texels. Then take the second cascade away, or raise the size below which props throw no shadow |

**Windows, lamps and chimneys follow the rules.** `NightWorld.SetTown` takes what the server tells about each house and lamp. Until it speaks, and on the title page, they keep the hours of `day.json`. A picture of the city with one texel for each metre holds the light of every house, so all panes share one material. Behind lit panes the shader draws a shallow room with floor, shelf, table, a flame and sometimes a person. Eighteen doors stand open on modelled rooms.

**The detail** is laid over the dressing by `tools/unity/detail/plan.ts`. `stories.ts` holds 69 scenes made by hand, and `docs/DETAIL_CATALOGUE.md` lists them. The rest follows from rules: who lives behind a door, what gathers round a statue or a gallows, what the road collects. Everything is tested for room, steps before doors stay free, and `Tests/Day` checks that three metres of every street and of the road stay open.

After an edit: `meshes.ts detail`, `materials.ts`, `world.ts`, `detail/life.ts`, `dressing/rules.ts`, `detail/litter.py`. When a mesh of a solid thing is new, also `unity/Tools/ClipAudit/fit.py` before the rules, and `world.ts` after them.

**Small motion costs almost nothing.** `SmallLife.shader` works out smoke, drips, moths, flies, leaves, motes and mist from the clock: one draw call for each kind, no particle system, no garbage. Hanging things swing in the vertex shader (`_Sway` below 0). Crows, rats, bats, deer and frogs come from `WildLife` in the rules, and `Critters` draws them from rigid parts.

**The budget** is 3 million triangles, 1,500 draws and 5 GB of video memory at 1440p. `python tools/unity/detail/budget.py` counts the densest places at the widest zoom and fails above it. The rows of the city hold goods and doors of the shops, and a fixed allowance for people (170,000 triangles, 440,000 in the shadow of the sun, 128 draws) that is reckoned and not counted. The columns "before" are without people. Thousands of triangles in one frame, before and after shadows of lamps were cached and plants and crowns got lighter shadows:

| Place | Drawn | Sun or moon: before | after | Lamps, each frame: before | after | Once, when a lamp comes near | Draws | Layers of leaves |
|---|---|---|---|---|---|---|---|---|
| Saint Veyr's | 523 | 963 | 909 | 8,503 | 0 | 897 | 283 | 0.9 |
| Paupers' field | 396 | 1,034 | 1,321 | 10,010 | 0 | 914 | 269 | 2.3 |
| Burial garden | 1,007 | 1,375 | 1,647 | 8,027 | 0 | 291 | 354 | 2.7 |
| Main street, north | 704 | 1,473 | 1,818 | 6,849 | 0 | 936 | 517 | 0.2 |
| Main street, south | 692 | 1,572 | 1,963 | 6,339 | 0 | 879 | 542 | 0.2 |
| West street | 660 | 1,656 | 2,075 | 6,151 | 0 | 879 | 498 | 0.0 |
| East street | 731 | 1,654 | 2,094 | 5,258 | 0 | 751 | 541 | 0.4 |
| The square | 883 | 2,054 | 2,444 | 4,209 | 0 | 601 | 392 | 0.0 |
| In the tavern | 996 | 1,934 | 2,324 | 4,581 | 0 | 654 | 373 | 0.0 |
| Forest road | 667 | 2,141 | 603 | 2,148 | 0 | 646 | 135 | 9.0 |
| Stones | 741 | 2,427 | 647 | 1,683 | 0 | 102 | 114 | 21.8 |
| Last-Light Shrine | 247 | 516 | 231 | 3,552 | 0 | 54 | 128 | 2.3 |
| Caravan camp | 686 | 1,851 | 533 | 1,673 | 0 | 214 | 169 | 5.8 |
| Ruined chapel | 293 | 1,082 | 429 | 2,431 | 0 | 176 | 106 | 2.2 |
| Toll bridge | 584 | 1,504 | 430 | 0 | 0 | 0 | 95 | 10.8 |

The columns for lamps hold what stands still. What moves is added in every frame, and so is a copy of 42 squares of 512 texels. If all meshes and pictures lay in video memory at once, with targets and shadow maps, they would take about 1.7 GB. All of this is counted from the files.

**Measured** in the editor on an RTX 3080 and an i9-12900KF, level High, without a limit, pictures a second:

| Place | 1920 x 1080, every point drawn | 2560 x 1440, best upscaling |
|---|---|---|
| The square, noon | 137 | 107 |
| Main street, night | 118 | 91 |
| Forest road, night | 131 | 128 |

The processor works for about 6 ms on a frame and the card for about as long. `maxQueuedFrames` has to be 2, or they take turns: with 1 the square ran at 78 instead of 148.

**Pictures.** `python tools/unity/detail/picture.py <folder> <name> x,z [turn] [distance] [minutes ...]` does the sums of the shaders for ground, water, mist and cutaway again, and draws a place at the camera of the game, by default at four times of day. The turn is that of the game, -45 at the beginning. `FIGURES=<file>` adds people as the motion of the game poses them. It keeps the light in `.npz` files, so that `picture.py <folder> again <files>` tries another exposure or fog within seconds.

## People and beasts in motion

Nothing here uses the Animator of Unity. A motion system in plain C# works out every bone, and Unity only draws the result. It was made this way so that it can be run, measured and looked at without the editor.

| Folder in `Assets/LongNight` | Holds |
|---|---|
| `Game/Characters/Motion` | The motion system. No `UnityEngine`. Start with `Human/Humanoid.cs` and `Beasts/Hound.cs` |
| `Game/Characters/Motion/Acts` and `Beasts` | Every blow and every warning, written as key poses |
| `Human/Humanoid.Fence.cs`, `.OneArm.cs`, `.Hook.cs` | Fencing on guard, a body with a launcher for a left forearm, and what it does with the hook |
| `Game/Characters/View` | `CharacterFactory`, `CharacterView`, weapons in the hand |
| `Editor/Characters` | Import rules, materials, weapons, prefabs, and the gallery |

**Who looks like whom** is in `Motion/Cast.cs`: body, two dyes, height and build for the number of each look. The shader finds the two garments by their colour (`NightDye`), so faces and hands keep theirs. The keys are in `CharacterMaterials.cs`.

- **The server's act and time are the truth.** A new act shows at once. Only the gap to the old motion is eased, in place and in speed.
- **Blows** are key poses in the order warning, landing, recovery. `Blow.Weight` puts the hips behind them: back, then ahead and down. The end is held, a little past its last pose first, and the way home falls into the time after the blow. Hips lead, the head and an empty hand come last (`Overlap`). Their lengths come from `Weapons` and `Moves` in the rules, so a changed number there moves the animation with it. Lengths are shares of body height.
- **A rapier is fenced with** (`Acts/RapierBlows.cs`), by whoever holds one. The hand never goes back before a thrust: the arm is stretched, then the front foot goes out, and the back foot stays (`Blow.Stay`) and is only drawn along when its leg is straight. A hand that is to be straight is written further away than the arm reaches. In a fleche the legs run under the blow (`Blow.RunsFrom`). On guard below 2 m/s there is no walk: the feet step in the stance, and the one that is nearer to where he goes sets out first (`FootFrame.Lead`). A parry goes to one side and then to the other. `FencingTests` measures what a master would look at: elbow, knees, lean, what moves first.
- **One arm** (`Style.HasHook`): over everything that is written for two hands, `OneArm` puts the launcher where its weight lets it be: hanging, tucked in on the run, at the hip in a fight, across the knee when he kneels. What others carry in two hands or in the left one goes into the right hand or on the right shoulder. The lamp hangs at the belt. The bone of the left forearm is turned so that the drum lies on top or outside: once in a frame by `Harness`, before the fist looks for the crank. `Seat` only reads afterwards where the arm has ended, and must turn nothing. It takes for granted that the drum looks ahead when the model stands at rest.
- **The hook** needs two things that no act tells: `HookOut` and `HookTaut` of a frame. While it is out he stands behind it, against a taut chain he sits down into it, and when it is home he turns the crank with the fist that holds the blade, until anything else happens. His own launcher lies across the breast for that, and the blade runs beside the barrel (`Lap`, `BladeBy`). When he is hauled there is no gait: both legs hang behind him and clear of the ground (`Trail`). `Press` says how much of a crowd he walks into (`Session/Scene/Jostle.cs`), and he goes in with the left shoulder ahead.
- **Falls** depend on the side and the strength of the blow (`Human/Falls.cs`), and so does the way up. A stagger is a layer over whatever else the body does (`Reel`). `Hurt` may come shortly before the act or shortly after it.
- **The town** is drawn as the rules send it. `Works` in `Human/Burdens.cs` holds a movement for every `Pastime`, and `Burdens` says how each `TownProp` is carried. Their meshes, and the leather in which weapons hang, come from `tools/unity/gear.py`. Children (looks 60 to 65) are grown models at 62 to 75%, with larger heads.
- **The Professor** has her spell, the change of her aura and the stance of the shadow in `Acts/Arts.cs` and `Human/Humanoid.Arts.cs`. The light leaves her hands at `Arts.Leaves` of the spell, and the shadow breaks out of her at `Arts.Breaks` of the change. `CharacterState.shadow` should rise from 0 to 1 over "turn_shadow" and fall again over "turn_light". It bends her, changes her walk, and lets the dark climb from the hem to the hat (`NightShade` in `NightSurface.hlsl`). `View/ShadowCoat.cs` gives her and her things materials of their own for as long as any of it shows. The gallery has a slider for it.
- **Cloth** (`Solve/Cloth.cs`) is pushed out of the legs to the side on which it hangs. For whoever lies that side may be the one below. Between a body and the ground there is often no place that suits both, so cloth on somebody who lies or kneels still is let come to rest within a second (`Hush`). A sheath beside whoever lies turns past the leg (`BesideLegs`).
- **Feet** are held where they land, and follow the ground of `IWorldView.Surface`.
- **`CharacterView.Struck(from, strength)`** makes a body give way to the side from which it was hit. Without it the view guesses from the health that is lost.
- **To look at everything:** build, then choose Long Night > Characters > Gallery and press Play.

**The small demons** come from `tools/unity/fiends.py`. `murmur_shroud` and `murmur_drowned` are people: `Humanoid` moves them, with all clips and falls, and `Style.cs` holds how they walk. `ribling` has the bones of the hound and a jaw, and `Hound.Fit.cs` fits the hound's motion to its longer and lower body. `crawler` has a skeleton and a motion of its own (`Beasts/Crawler.cs`): it drags itself along on its arms, rests, lifts its head (`stare`) and falls (`dead`), and has no blows yet.
- The Ribling is modelled at the size of the hound, 2 m long, so that the hound's strides and key poses fit. A smaller one is made with a scale of the view, as children are.
- Each file holds three meshes on one set of bones, of about 13,500, 5,000 and 1,700 triangles. `PeopleStep` puts them into a `LODGroup`.
- Their eyes, and the cracks of the drowned one, glow through `_EmissiveColorMap`. The hound's eyes are a mesh of their own.
- `hull` in `rigs.json` holds the outermost points of the skin for each bone. The motion asks it how low a body lies.

**Cost.** Everybody is worked out on all cores by `View/MotionCrew.cs`, with ordinary C# in a job of Unity and without Burst. Beyond 32 m from the camera sleeves are no longer kept out of coats, beyond 45 m people are worked out in every second frame, beyond 75 m they lose feet and cloth, and whoever is not seen only changes place.

| Microseconds for one frame, one core of a shared server | Before, Mono | Now, Mono | Now, .NET 8 |
|---|---|---|---|
| Player in a coat, sword | 908 | 140 | 68 |
| Townswoman | 786 | 103 | 52 |
| Townsman | 219 | 70 | 22 |
| The Widow | 1665 | 208 | 113 |
| The Warden | 58 | 52 | 12 |
| Thirty people and the Widow together | 16,400 | 2,850 | 1,230 |

Mono here is 6.8 from Ubuntu, a near relative of the one in Unity. Its operators on `Vector3` and `Quaternion` are slow, so the innermost loops (`Solver.Solve`, `Cloth`, `Turn.Blend`) are written out in single numbers. Shared among eight threads, and with about 1,500 bones to set, the main thread should need 0.8 to 1.2 ms for the last row. **That is an estimate. Nothing has been measured in Unity.**

Tests, with the real skeletons and clips: feet that carry weight stand still, blows land while the server counts them, no blade passes through its owner, nothing jumps, a fencer fences, one arm does the work of two, every act and prop of the rules is drawn, and no garbage is made.

    dotnet test unity/Tests/Motion

Film strips, without Unity. The first command is needed once, and after every change of a model. Each line of input is one row of pictures.

    python tools/unity/strip_mesh.py /tmp/strips
    echo "soldier sword | on alert, wait 1, heavy, wait 1 | 1:2.3:9 | iso 40" | dotnet run -c Release --project unity/Tests/Motion/Strips /tmp/strips /tmp/strips/out.ppm

`chain=5` after the view draws the hook of the Veteran so many metres ahead, with `taut=1` when it pulls. `turn_shadow` in a script turns the Professor dark, `on shadow` keeps her so, and `light=0.4` after the view draws the row at night. `Picture.cs` does the sums of the shader for it.

A recorded clip as it lies in the file: `Strips --clip <motion.bytes> /tmp/strips out.ppm`, with rows like `hunter fall_back | | 0:9:10 | near 30`. `Strips --read <motion.bytes> hunter <clip> 10` prints it in the numbers of a key pose, which is how the weight of the heavy blows was taken over. `TLN_EVERY=1` makes `motion.ts` add every raw clip under `raw_<name>`, to look at before choosing.

How deep anything lies in anything else is measured by `unity/Tools/ClipAudit/People`.

The exporter needs `<name>.rig.glb` of `soldier`, `merchant`, `farmer`, `cook`, `marrow` and `saint` as well, `professor.rig.glb` with `professor.reference.png`, and `veteran.glb`. `tools/unity/cloth.py` says which clothes swing.

**Not run in a real Unity editor:** the import rules, the materials, the prefabs, the gallery and `CharacterView`. They compile against the assemblies of Unity 6000.3.
