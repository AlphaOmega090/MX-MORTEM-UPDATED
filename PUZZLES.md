# Optional cache puzzles (session QF10)

Four optional puzzles were added to `Assets/MXMortem/Resources/mx_chapters.json`. They are
**optional**: each also registers an `"optional": true` step, `Game.StepIndex()` skips those when
choosing the current objective, so the HUD and chapter progression never depend on them. The pause
menu lists them under **OPTIONAL CACHES** with `[x]` / `[ ]`.

All four reuse mechanics that already existed in the game (Simon board, wires panel, keypad), so no
new input mode was introduced. Each has a world clue standing next to it that opens in the normal
note UI, and a reward paid by the new `give` field handled in `Game.SetFlag` → `GiveReward`.

| Part | Puzzle id | Type | Tile | Clue tile | Reward |
|---|---|---|---|---|---|
| 1, Theater (backstage, by the backup generator) | `qf10_lights` | Simon, 3 then 3 rounds | (53, 39) | (54, 39) | battery (100%) |
| 2, Daycare | `qf10_musicbox` | Simon, 3 then 4 rounds | (84, 13) | (85, 13) | squeaky toy (+1) |
| 3, Power Plant | `qf10_fusewires` | Wires, 4×4 panel | (130, 10) | (129, 10) | spare fuse (+1) |
| 4, Greenhouse | `qf10_cachelock` | Keypad, code `1349` | (31, 13) | (30, 13) | VHS tape (+1) |

## 1. Follow-spot board — Theater

* **Where:** backstage, against the wall beside the backup generator (`theater_gen`).
* **Clue text (world note):** "FOLLOW-SPOT BOARD — The cue only runs while the theater generator is
  on. Watch the four lamps, then press them back in the same order. A wrong pad restarts the cue; it
  never locks you out. Finish the cue and the board releases a charged battery."
* **Solution:** turn the generator on, press E at the board, watch the marquee light the four pads,
  then press them back in the same order. Two rounds: 3 pads, then 3 pads.
* **Reward:** `player.battery = 100`.
* **Failure:** a wrong pad restarts the round from the first pad; no lockout, no damage, the board
  stays usable. The puzzle is gated on `theater_gen`; without power the board says so instead of
  starting a sequence.

## 2. Sing-along box — Daycare

* **Where:** the toy shelf in the Daycare, tile (84, 13).
* **Clue text:** "SING-ALONG BOX — The toy keys play the tune it wants back. Press the four keys in
  the order they light. A wrong key ends the tune and it starts again — nothing locks. Finish the
  song and a spare squeaky toy drops out."
* **Solution:** press E, watch the keys, repeat the order. Two rounds: 3 keys, then 4 keys.
* **Reward:** `toys++`.
* **Failure:** a wrong key restarts the tune; no lockout.

## 3. Spare fuse box — Power Plant

* **Where:** Power Plant wall panel at (130, 10), beside the fuse machine.
* **Clue text:** "SPARE FUSE BOX WIRING — Turn each wire tile until the live feed runs from the left
  edge to the right edge. A broken feed is not a failure: turn the tiles again. The box holds a
  spare fuse for the Power room."
* **Solution:** rotate each wire tile until the live feed connects left edge to right edge. The
  panel stores the per-tile solution rotations in `Game.wireSolve`, so the live path is checked
  against the real tile orientations rather than a fixed click count.
* **Reward:** `fuses++`.
* **Failure:** a disconnected feed just does nothing; the panel stays open and tiles keep rotating.

## 4. Cache lock — Greenhouse

* **Where:** Greenhouse cache at (31, 13); the clue note is on the crate beside it.
* **Clue text:** "CACHE LOCK — Four digits. The gold statues in the Hall of MX carry the star numbers.
  This lock wants the four oldest stars by number, lowest first: SNICKEE (1), TICK (3), KABOB (4),
  HUSH (9). Wrong codes only buzz the lock and wake anything nearby. Try again."
* **Solution:** `1349`, then OK.
* **Reward:** `tapes++` (a VHS tape).
* **Failure:** a wrong code buzzes, makes noise that can attract nearby MXs, clears the entry and
  lets you try again; nothing is consumed and the lock never jams.

# Required puzzles (session QF11)

Three **required** puzzles were added to the critical path in parts 2–4. They use the same
interaction primitives as the optional caches above, but each one gates a door or the next chapter,
so none of them is marked `"optional": true`. The pause menu lists them under **OBJECTIVES**, the
world clue is a readable prop, and a wrong input only resets the attempt — no fuse, item or progress
is consumed, so a player can never be locked out.

| Part | Puzzle id | Type | Tile | Gate | World clue |
|---|---|---|---|---|---|
| 2, Pups wing | `pup_fusebox` | Fusebox, 2 fuses | (81, 29) | door `pupfuse` at (83, 28–30) | notice (80, 28) |
| 3, Generator Hall | `genhall_pad` | Keypad, code `6419` | (82, 66) | door `genhall_code` at (84–85, 67) | four tour posters at (76/79/82/85, 62); handover note (80, 65) |
| 4, Hook Yard | `yard_lights` | Four-lamp cue | (105, 34) | door `yard_lights` at (108, 34–35) | stage crew cue sheet (105, 37) |

## 1. Pups feed — Part 2

* **Where:** the feed box beside the Pups door, tile (81, 29). The notice at (80, 28) says two fuses
  are missing and spares are on the crates in the Plaza; the board face prints that text.
* **Solution:** collect two spare fuses, press E at the box with both in the inventory. With zero or
  one fuse the box reports the missing feed and stays closed.
* **Gate:** sets `pupfuse_power`; the three-tile door `pupfuse` opens.
* **Failure:** the box does not consume partial input; the player can walk away, find the second
  fuse and return. No softlock.
* **Proof:** `QF11 PUZZLE ch2 empty-attempt fuses=0 solved=False doorOpen=False`;
  `solved=True doorOpen=True fuses=2`; after a checkpoint restart
  `flag=True door=True open=True`. Images: `puzzle_ch2_box_before.png`,
  `puzzle_ch2_box_solved.png`, `puzzle_ch2_door_open.png`,
  `puzzle_ch2_after_restart.png`.

## 2. Generator Hall poster code — Part 3

* **Where:** keypad at (82, 66), beside the Generator Hall door. Four tour posters line the corridor
  at (76, 62), (79, 62), (82, 62) and (85, 62), each carrying one large painted digit, and a handover
  note at (80, 65) says to read them **west to east**.
* **Solution:** `6419`, then OK. The digits are 6, 4, 1, 9 in that order. The keypad shows the entry
  and `OPEN`; a wrong code shows `ERROR`, clears the entry and lets the player retry.
* **Gate:** sets `genhall_code`; the two-tile Generator Hall door opens.
* **Failure:** no entry limit, no item use, no lockout.
* **Proof:** `QF11 PUZZLE ch3 wrong-code solved=False`; `solved=True doorOpen=True`; after a
  checkpoint restart `flag=True door=True open=True`. Images:
  `puzzle_ch3_posters.png` (wide), `puzzle_ch3_6.png`, `puzzle_ch3_4.png`,
  `puzzle_ch3_1.png`, `puzzle_ch3_9.png` (face-on digits),
  `puzzle_ch3_keypad_solved.png` and `puzzle_ch3_after_restart.png`.

## 3. Hook Yard stage-light cue — Part 4

* **Where:** four-lamp board at (105, 34); the stage crew cue sheet at (105, 37) reads
  **AMBER, RED, BLUE, GREEN**.
* **Solution:** press the lamps in that order — pad indices 1, 0, 3, 2. A wrong lamp resets the
  sequence to zero; the board is always usable.
* **Gate:** sets `yard_lights_done`; the two-tile Hook Yard light-feed door opens. The board screen
  reads `CUE SOLVED` after the solve.
* **Failure:** a wrong colour resets the attempt only. Nothing is consumed and the door cannot
  become permanently stuck.
* **Proof:** `QF11 PUZZLE ch4 wrong-lamp pos=0 solved=False`; `solved=True pos=4 doorOpen=True`;
  after a checkpoint restart `flag=True door=True open=True`. Images:
  `puzzle_ch4_board_before.png`, `puzzle_ch4_clue.png` (readable cue sheet),
  `puzzle_ch4_board_solved.png` (CUE SOLVED), `puzzle_ch4_door_open.png` and
  `puzzle_ch4_after_restart.png`.

## Verification (QF11)

The three required puzzles were solved through the same functions the player's E/keypad/lamp input
calls, in their real chapters, with the HUD and pause objectives visible. The pause captures set the
real prerequisite step flags and let `Objective()` select the current step; the screen also lists
those completed steps. Each capture shows the actual next step for that puzzle
(`pt_00_puzzle_ch2_pause_objectives.png`, `pt_01_puzzle_ch3_pause_objectives.png`,
`pt_02_puzzle_ch4_pause_objectives.png`):

* Part 2: `empty-attempt fuses=0 solved=False doorOpen=False`, then
  `solved=True doorOpen=True fuses=2`, then `after-restart flag=True door=True open=True`.
* Part 3: `wrong-code solved=False entry=''`, then `solved=True doorOpen=True`, then
  `after-restart flag=True door=True open=True`; all four poster digits are readable in the world
  at 6, 4, 1, 9 west→east.
* Part 4: `wrong-lamp pos=0 solved=False`, then `solved=True pos=4 doorOpen=True`, then
  `after-restart flag=True door=True open=True`; the board now displays `CUE SOLVED` (it previously
  displayed `CUE LOCKED` after a successful solve — fixed in `Puzzles3D.cs`).
* The separate optional Theater board was re-solved as `qf10_lights`: `solved=True`, the
  `YOU WIN! :)` board and `Cache: a charged battery...` toast are visible in
  `Omega3D/tour/qf10/pt_01_p1_solved_clear.png`; the four optional QF10 puzzles also re-verified
  `solved=True` and `restart flag=True rebuilt=True`.

## Verification

Played through the in-game tour (`qf10||puzzles`), which teleports in front of each puzzle, opens
the real world clue in the note UI, solves the puzzle through the same functions the player's
clicks call, and reports the flags and inventory before/after:

* `qf10_lights solved=True` (battery already full, so the 100→100 line is the reward being paid at
  cap); screenshots `p1_board.png`, `pt_*_p1_clue.png`, `pt_*_p1_solved.png`.
* `qf10_musicbox solved=True toys=0->1 fuses=0->0 tapes=0->0`; screenshots `p2_board.png`,
  `pt_00_p2_clue.png`, `pt_01_p2_solved.png` (the solved frame is dark because the toy room lights
  are out and the board hides itself once solved; the reward toast is visible).
* `qf10_fusewires solved=True fuses=0->1`; screenshots `p3_board.png`, `pt_02_p3_clue.png`,
  `pt_03_p3_solved.png` (board lit, "The wiring hums. Power is flowing.").
* `qf10_cachelock solved=True tapes=0->1`; screenshots `p4_board.png`, `pt_04_p4_clue.png`,
  `pt_05_p4_solved.png` ("Correct. The pantry code…", tape added).
* After each solve the chapter was restarted and the puzzle rebuilt: `restart flag=True rebuilt=True`
  for all four. Puzzle flags are run-wide by design (`IndexRunWideFlags`), so a finished cache stays
  finished for the rest of the run and does not pay its reward twice.

The editor paused the first long run in the Daycare (the Game view loses focus in this environment);
parts 2–4 were re-run in a fresh session with no code changes, and completed with the log lines
above. Nothing in this table is based on code reading alone: every puzzle was solved through the
same calls the player's clicks use, and its flag and inventory change were logged.
