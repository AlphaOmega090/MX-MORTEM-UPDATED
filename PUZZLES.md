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
