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
| Boot / title | boot tape, Life Co. boot screen, title, PLAY, OPTIONS back, CREDITS, glitch, credits → title | `after boot state=title`; `after OPTIONS back state=title paused=False`; `after credits state=title`; screenshots `pt_00…pt_06_menu_*` |
| Part 1 — The Return | opening/return cutscenes, objective HUD, pause objectives, signs, posters, VHS captions, `qf10_lights` optional board | 3/3 HUD states; 0 exceptions; 33 signs flush (`nearestWall=0.09 m`); TV text `inside=True`; `qf10_lights solved=True` |
| Part 2 — Pups / Exceller | fuse box gate, empty/incomplete attempt, door, checkpoint restart, `exceller_down`, `lift_down`, optional music box | puzzle logs all pass; Excellor fully framed; lift camera rebuilt; 0 exceptions |
| Part 3 — Production / Generator Hall | `shutter`, `omega_wakes`, poster keypad, shutter gate fallback, `lift_down` transition, 13 death retries | shutter builds in part 3; Omega hanging/landing frames good; wrong code → `6419` → door; all retry states `play`, `sunk=-0.02`; 0 exceptions |
| Part 4 — Hook Yard / Greenhouse | stage-light cue, wrong-lamp reset, solved door, optional cache, full ending to THE END | `wrong-lamp pos=0 solved=False`; `solved=True pos=4 doorOpen=True`; ending reached `black` then THE END; 0 exceptions |
| Whole game | `playtest` from chapter 1 through the real ending and credits | reached THE END in 133 s, 70 screenshots, `0 Exception`, `0 MissingReference`, `0 SYNTH FALLBACK` |

### Fight and cutscenes

* Kabob vs Omega: six sampled beats, both fighters on the floor and fully in frame; beat 2 is the
  over-shoulder cut and beat 6 is Omega roaring over the downed Kabob. Log: all 7 clips played.
* Every cutscene has start/middle/end stills in `Omega3D/tour/qf11/cut_<id>_{1,2,3}.png`:
  `opening`, `return`, `lights_out`, `exceller_down`, `lift_down`, `omega_wakes`, `shutter`.
* `exceller_down`: face and whole body stay in frame across all three samples.
* `lift_down`: rebuilt from a straight-up shaft shot to a wide shot of the open lift car and grate.
* `shutter`: builds in part 3 from `chase_cfg.final.gates`; Omega is full-frame in shots 1–2.
* `omega_wakes`: hanging (shot 1) and landing (shot 2) read correctly. Shot 3 is the one remaining
  visual limitation; see below.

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

## Minor issues left

* **Omega’s roar end frame is small and partly behind the service-door frame.** He is visible and
  uncropped, but not a strong close-up; the corridor geometry blocks closer angles. This does not
  affect progression. Proof: `cut_omega_wakes_3.png`.
* **Tutorial toast can outlast 8 s on an idle player.** The bottom controls strip fades by 8 s
  (`controlsHintOn=False` at 15 s), but the separate onboarding toast advances on actions or a 6 s
  timer, so `W A S D to walk` can still be on screen at 15 s if the player never moves. No gameplay
  effect. Proof: `pt_02_ui_03_15s_clear.png`.
* **Running foot-slide remains on the fastest clips.** Walking and running distance match the
  per-kind stride table within 3% for all 13 kinds in the final sample, but average foot speed
  during a run reaches ~1.7–2.1 m/s (max 3–6 m/s) for Teacher, Echo, Tick and Sudden because their
  run clips are much faster than the locomotion speed. No sinking; a visual-only limitation.
* **`lights_out` is intentionally near-black.** The three proof frames are a close smiley, a dark
  auditorium, then the theater; that is the scene’s point, but it will look empty in a thumbnail.
* **`lift_down` has no character in frame.** It is an empty lift car with Allas’s radio line; the
  camera is framed, but there is no actor to show.

## Verification summary

* Build: `dotnet build Assembly-CSharp.csproj …` → `Build succeeded. 0 Error(s)`.
* Menus: `after boot state=title`, `after OPTIONS back state=title paused=False`,
  `after credits state=title`.
* Deaths: 13/13 `retryState=play`, `sunk=-0.02`, `OK=True`.
* New puzzles: all three fail their wrong/empty attempt, then solve and open; Part 2 survives a
  checkpoint restart.
* Full playtest: `PLAYTEST DONE deaths-blocked, total screenshots 70`, then
  `reached THE END after the real ending`; 0 exception / 0 MissingReference / 0 SYNTH FALLBACK in
  that run window.
