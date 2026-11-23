MX MORTEM - UNITY VERSION (first-person 3D)
===========================================

INSTALL (one time)
1. Unzip this file. You get a folder called "MXMortem".
2. In Unity, look at the Project window (bottom). Drag the whole "MXMortem" folder onto "Assets".
   (Or in Finder: put it inside your project folder, in Assets/.)
3. Wait for Unity to finish importing and compiling (spinner bottom-right).
4. Top menu bar: MX Mortem > Open Game Scene and Play.
   That creates Assets/MXMortem/MXMortem.unity, adds it to the build, and starts the game.
   (The game also starts by itself if you just press Play in any scene.)

If the Console (Window > General > Console) shows red errors, screenshot them and send them to Claude.

CONTROLS
WASD move, mouse look, Shift sprint, Space jump (costs a little stamina; landing makes noise), Ctrl or C sneak / crawl through vents
E use (sockets, panels, keypads, notes, doors, lockers)   Hold E = magnet hands (pull items, hold levers)
F flashlight   Left click = laser cutter (stuns MXs, costs battery)   Q throw a squeaky toy
M MX mask   Hold TAB = camera monitor   Esc pause (mouse sensitivity is in the pause menu)   U mute

WHAT'S NEW (v10)
- No prologue: the story pages tell what happened (the truth, Jones, the fire), then Part 1 starts.
- SECURITY BOTS: blind, hulking machines with sensor horns and a glowing core. They patrol one area
  each and feel vibrations: footsteps close by, sprinting, squeaky floors, thrown toys. Sneak past them.
  When one feels you it screeches and calls ONLY the MXs that belong to (or stand in) its area,
  even waking that MX up in its pod. Listen for the deep heartbeat in their chest.
- MXs and bots can't get into the crawl vents anymore; only you fit.
- Nothing floats: doorways have wall above them (open doors slide up into it), items sit on the floor
  on a glowing ring, signs hang on chains, lamps under the glass domes stand on poles, pod name plates
  are on the pods.
- Poppy Playtime-style walls: a painted color band + trim along every room, mascot posters, safety signs,
  clocks, framed MX portraits, crayon drawings, notice boards, and pipes / fire extinguishers / vent
  grates in the industrial rooms.

WHAT'S NEW (v9)
- The MX Center: all the MXs sleep in glass pods in the middle of the factory under a glass dome
  (stars and moonlight above). They wake up one at a time ("KABOB HAS WOKEN UP") and head to their
  own areas. Walk past a pod without sneaking and that MX wakes up early, and it's angry.
- Production is its own room wrapped around the MX Center: assembly lines with rollers and rails,
  orange robot arms, hydraulic presses, mxm vats, control consoles, a boiler, a generator, ceiling pipes.
- Storage: double-sided bookcases full of books, steel filing cabinets (one drawer always open),
  industrial shelving with boxes and paint cans.
- The Hall of MX is smaller, with the gold statues in a ring in the middle under its own glass dome.
- Story: you are Saldgs. Life Co. never closed after the fire; you still work the night shift.
- Real 3D models: drop prefabs into Resources/Props (see the README there) to replace any prop.

WHAT'S IN IT (v8: the story of "The Truth")
- One run-through, no hours or clock: PROLOGUE "The Truth" (Samuel, the documents, the email,
  Ly's files, Jones, the guards, the lab fire) -> PART 1 The Return -> PART 2 Playtime Wing ->
  PART 3 Production Line (Omega = Jones) -> PART 4 The Last Lesson, where Ly corrupts Allas.
  Purge the mxm tank in the Innovation lab to save her, or run. Two endings.
- Those Nights at Fredbear's mechanics: "! X IS APPROACHING" warning chips at the top of the screen,
  every MX has its own 3D sound (listen for them), and HUSH is a free-roaming stalker who only
  moves while you aren't looking at him.
- Life Co. guards with flashlights in the prologue.
- Poppins font for all text (SIL Open Font License, Resources/Fonts).
- The whole factory from the 2D game built in 3D at runtime, every puzzle, every MX with its area,
  MX Sudden, Exceller's darkness, the Security Office safe room, checkpoints, jumpscares.
- All sounds are generated in code; all models are rounded placeholder shapes.

FILES
Scripts/Game.cs       hours, flags, items, puzzles, doors, events, chases, office, checkpoints
Scripts/GameUI.cs     HUD and puzzle screens
Scripts/Level.cs      builds the 3D factory from Resources/mx_map.json
Scripts/Enemy.cs      MX AI (and Sudden)        Scripts/MXModel.cs  MX placeholder models
Scripts/Player.cs     first-person player + input   Scripts/Pathfinder.cs  grid A*
Scripts/Sfx.cs        generated sounds          Scripts/MXData.cs   JSON loading + helpers
Resources/*.json      map, hours and story text exported from the 2D game

NEXT STEPS (later)
- Swap the placeholder MX models for real ones (Blender -> FBX): MXModel.Build is the one place to change.
- Replace generated sounds with real audio clips.
- Bake lighting / add textures from the Asset Store for the full Poppy Playtime look.
