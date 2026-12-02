# REQUIRED_ANIMATIONS

Kill cutscene clips are named FBX files under `Assets/MXMortem/Resources/Omega/Anims/Kill/<who>/`. Missing clips must not be replaced by procedural arm waving/flailing. The sequencer holds/falls back to camera/audio/VFX and uses `Attack` only as a last-resort named fallback if present.

## Authored to match requested sequences (first-pass)

- `snicker`: `MX_Kill_snicker_roar`, `MX_Kill_snicker_punch`, `MX_Kill_snicker_smash`
  - Sequence: roar -> punch repeatedly -> smash camera/head -> black -> death screen.
- `kabob`: `MX_Kill_kabob_grab`, `MX_Kill_kabob_bite`
  - Sequence: grab body with arms -> bite player head/POV -> black -> death screen. Echo mirrors this.
- `omega`: `MX_Kill_omega_neckgrab`, `MX_Kill_omega_laserface`, `MX_Kill_omega_drop`, `MX_Kill_omega_leggrab`, `MX_Kill_omega_stomp_leg`, `MX_Kill_omega_catch_punch`, `MX_Kill_omega_twist_arm`, `MX_Kill_omega_neckbreak`
  - Sequence: neck grab -> laser activates on Omega face -> POV falls/crawls -> dragged back -> leg stomp -> catch 3rd right hook -> twist right arm -> grab head/neck break -> black -> death screen.
- `teacher`: `MX_Kill_teacher_pushdown`, `MX_Kill_teacher_stab_body`, `MX_Kill_teacher_glare`, `MX_Kill_teacher_stab_face`
  - Sequence: force push to ground/back -> stab center body with ruler/hand -> player kick causes slow death-glare sideeye -> rip out and stab face -> black -> death screen.
- `x`: `MX_Kill_x_charge`, `MX_Kill_x_grab_neck`, `MX_Kill_x_glitch`
  - Sequence: charge -> grab neck -> glitch screen/loss of conscience -> black -> death screen.
- `aagar`: `MX_Kill_aagar_leap`, `MX_Kill_aagar_pin`, `MX_Kill_aagar_bite`
  - Sequence: leap/pin to ground -> try bite face, player pushes mouth away/fails -> arm ripped/bite head POV -> black -> death screen.
- `exceller`: `MX_Kill_exceller_impale`, `MX_Kill_exceller_bite`
  - Sequence: impale through chest (front/behind orientation handled by camera/config later if needed) -> player looks up -> bites head off -> black -> death screen.
- `sudden`: `MX_Kill_sudden_lift`, `MX_Kill_sudden_squeeze`, `MX_Kill_sudden_throw`, `MX_Kill_sudden_stomp`
  - Sequence: lift/huggy squeeze until bones break -> throw to ground -> stomp head/POV -> black -> death screen.
- `hush`: `MX_Kill_hush_grab`, `MX_Kill_hush_punt`, `MX_Kill_hush_watch`
  - Sequence: grab -> punt hard -> player bleeds/internal bleeding on ground while Hush watches -> death screen.
- `echo`: `MX_Kill_echo_grab`, `MX_Kill_echo_bite`
  - Same as Kabob.
- `tick`: `MX_Kill_tick_grab`, `MX_Kill_tick_bite`
  - First-pass grab/bite ending in death screen.

## Not authored / intentionally excluded

- `allas`: no jumpscare (per user).
- `pup`: existing Pups jumpscare untouched; no kill-cutscene conversion.

## Needs visual tuning

- These are first-pass keyframed beats. Camera/attach/impact timing and specific body-part readability (player body, arm rip, neck break, crawling POV, orientation-aware Exceller impale) need visual review and likely additional rig/prop work.
