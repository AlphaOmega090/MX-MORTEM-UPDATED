# MX Mortem — bug sweep and known issues (session QF11)

## What counts as MAJOR

A bug is **MAJOR** only if it does one of these:

* throws an exception or a `MissingReferenceException`, or breaks a required system at runtime;
* soft-locks progress (a required door, lift, item, puzzle or ending cannot be completed);
* makes a required puzzle unsolvable or its world clue unreadable;
* hides the only speaker/actor in a cutscene, crops the face out of frame, or leaves a T-pose /
  wrong clip in place of the intended action;
* blocks boot → title → PLAY, OPTIONS/CREDITS → title, or ending → credits → title.

Everything else is **minor**: visual polish, a clipped label, a tutorial prompt that overstays, or
foot-slide during a very fast run.

## Bug sweep by chapter

The sweep combined the in-game evidence routes (`qf11||…`), the real ending autopilot
(`playtest`), and a log pass over the whole run window. The log was sliced from the last
`PLAYTEST opening cutscene skipped` marker so old sessions could not contribute counts.

| Chapter | What was exercised | Result |
|---|---|---|
| Boot / title | boot tape, Life Co. boot screen, title, PLAY, OPTIONS back, CREDITS, glitch, credits → title | `after boot state=title`; `after OPTIONS back state=title paused=False`; `after credits state=title`; screenshots `pt_00…pt_07_menu_*` |
| Part 1 — The Return | opening/return cutscenes, objective HUD, pause objectives, signs, posters, VHS captions, `qf10_lights` optional board | 3/3 HUD states; 0 exceptions; 33 signs flush (`nearestWall=0.09 m`); TV text `inside=True`; `qf10_lights solved=True` |
| Part 2 — Pups / Exceller | fuse box gate, empty/incomplete attempt, door, checkpoint restart, `exceller_down`, `lift_down`, optional music box | `empty-attempt fuses=0 solved=False doorOpen=False`; `solved=True fuses=2`; `after-restart flag=True door=True open=True`; lift camera rebuilt; 0 exceptions |
| Part 3 — Production / Generator Hall | `shutter`, `omega_wakes`, poster keypad, checkpoint restart, `lift_down` transition, 13 death retries | shutter builds in part 3; Omega hanging/landing/roar frames full-body; wrong code → `6419` → door; `after-restart flag=True door=True open=True`; all retry states `play`, `sunk=-0.02`; 0 exceptions |
| Part 4 — Hook Yard / Greenhouse | stage-light cue, wrong-lamp reset, solved door, checkpoint restart, optional cache, full ending to THE END | `wrong-lamp pos=0 solved=False`; `solved=True pos=4 doorOpen=True`; `after-restart flag=True door=True open=True`; ending reached `black` then THE END; 0 exceptions |
| Whole game | `playtest` from chapter 1 through the real ending and credits | reached THE END in 123 s, 70 screenshots, `0 Exception`, `0 MissingReference`, `0 SYNTH FALLBACK` |

### Fight and cutscenes

* Kabob vs Omega: six sampled beats, both fighters on the floor and fully in frame; beat 2 is the
  over-shoulder cut and beat 6 is Omega roaring over the downed Kabob. Log: all 7 clips played.
* Every cutscene has start/middle/end stills in `Omega3D/tour/qf11/cut_<id>_{1,2,3}.png`:
  `opening`, `return`, `lights_out`, `exceller_down`, `lift_down`, `omega_wakes`, `shutter`.
  `omega_wakes` has a fourth true end sample, `cut_omega_wakes_4.png` (the live grounded Omega
  lunging out of the stairwell), because its fourth shot is the one that used to drive the hidden
  hanging body.
* `exceller_down`: face and whole body stay in frame across all three samples.
* `lift_down`: rebuilt from a straight-up shaft shot to a wide shot of the open lift car and grate.
* `shutter`: builds in part 3 from `chase_cfg.final.gates`; Omega is full-frame in shots 1–2.
* `omega_wakes`: hanging (shot 1), landing (shot 2), roar (shot 3) and the end chase (shot 4) read
  correctly. The hanging body kept its ceiling offset after landing, so the roar spawns a fresh
  grounded Omega; the same actor now drives the final lunge. Shot 4 shows the full red body, lit
  face and feet on the stairwell floor.

## MAJOR bugs found and fixed

1. **Stage-light board still said `CUE LOCKED` after a correct solve.** The flag test was inverted
   in `Puzzles3D.cs`, so the required Part 4 puzzle looked unsolved even though the door opened.
   Fixed to `CUE SOLVED`; re-shot `puzzle_ch4_board_solved.png`.
2. **The four poster digits were not readable together in the world.** The required Part 3 clue had
   a blank/side-on proof angle, and its digits were hidden by the hall pillars. The clue props now
   carry their painted digit, and the proof captures all four face-on (`puzzle_ch3_6/4/1/9.png`).
3. **`shutter` could not build in the chapter that owns its gates.** It returned
   `unavailable in part 4`; the fallback now reads `chase_cfg.final.gates` from the current chapter.
4. **`lift_down` was aimed straight up the lift shaft**, producing three near-identical red ceiling
   frames. Rebuilt as a wide shot from the room into the open car.
5. **The `qf10_lights` solved proof was blocked by the generator pillar.** Added a side-step camera;
   `Omega3D/tour/qf10/pt_01_p1_solved_clear.png` shows the `YOU WIN! :)` board and the reward line.
6. **Required clue boards were blank white below the header.** The Part 2 fuse notice and Part 4 stage
   cue sheet printed only their title, so the required instructions were not readable in the world.
   The boards now print the full wrapped clue text on the face, with the stand post behind the board;
   `puzzle_ch2_clue.png` and `puzzle_ch4_clue.png` show the readable instructions.

## Minor issues left

* **Running foot-slide remains on the fastest clips.** Walking and running distance match the
  per-kind stride table within 3% for all 12 humanoid kinds in the final sample; Pup is a
  quadruped with no `MXM2Body`, so it has no stride table and is covered by the 13/13 death-retry
  no-sinking run instead. Average foot speed during a run reaches ~1.7–2.1 m/s (max 3–6 m/s) for
  Teacher, Echo, Tick and Sudden because their run clips are much faster than the locomotion speed.
  No sinking; a visual-only limitation.
* **`lights_out` is intentionally near-black.** The three proof frames are a close smiley, a dark
  auditorium, then the theater; that is the scene’s point, but it will look empty in a thumbnail.
* **`lift_down` has no character in frame.** It is an empty lift car with Allas’s radio line; the
  camera is framed, but there is no actor to show.
* **Shutter dialogue has a second caption behind it.** The yellow world/tape caption
  `Saldgs. Power the shutter first...` sits behind the pink `ALLAS:` subtitle in
  `pt_03_ui_04_changed_fadein.png`. Both are readable and the subtitle is above the OBJECTIVE bar;
  cosmetic only.

## Verification summary

* Build: `dotnet build Assembly-CSharp.csproj …` → `Build succeeded. 0 Error(s)`.
* Menus: `after boot state=title`, `after PLAY state=cinema chapter=0` (the real title PLAY branch),
  `after OPTIONS back state=title paused=False`, `after credits state=title`.
* Deaths: 13/13 `retryState=play`, `sunk=-0.02`, `OK=True`.
* New puzzles: all three fail their wrong/empty attempt, then solve and open; Parts 2, 3 and 4 each
  report `after-restart flag=True door=True open=True`. The pause proof sets the real prerequisite
  flags and reads the normal `Objective()`; it logs the actual required steps
  (`The MX Pups door has no power...`, `The Generator Hall door needs a 4-digit code...`,
  `The Hook Yard door has no light feed...`) and the screen also lists the completed steps.
* Sweep: `QF11 SWEEP DONE`; parts 1–4 report `nulls=0 dupIds=0 enemyNoRenderer=0` and the player on
  the floor (`playerY` equal to `floorY` within 0.08 m at chapter spawn).
* Full playtest: `PLAYTEST DONE deaths-blocked, total screenshots 70`, then
  `reached THE END after the real ending`; 0 exception / 0 MissingReference / 0 SYNTH FALLBACK in
  that run window.
