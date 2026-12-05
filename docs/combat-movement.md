# Combat movement pass

Rival attacks remain non-injuring. The second preview adds sustained grappling,
separates aggression from incidental bites, and removes the eight-second fight
cutoff. It does not add HP damage, den healing, or new species relationships.

## Grappling preview (CombatMovement2)

- `PetGrapple` adapts `Lizard.CarryObject`'s mouth anchor, stretch and relative
  momentum escape checks, and 2.5% per-physics-tick rival release chance. The
  original rival grab's 50% attempt chance and mass eligibility are retained.
- A desktop mass-weighted constraint moves both participants in world space.
  Original within-pet body connections remain intact; no cross-pet game connection
  is created because its constructor would overwrite the chunks' rotation references.
- Opposed front/middle/rear impulses follow `Lizard.Act`'s body-wiggle pattern.
  The holding pet uses `ShakePrey`; support and foot planting relax during the
  struggle. Frequency, amplitude and damping are desktop tuning, not a full port
  of the game's room physics or mass-conditioned ShakePrey kick.
- One mouth attachment per pair avoids contradictory mutual constraints. The
  captive can counter-bite, breaking the hold; subsequent bites can reverse roles.
  Grips also clear on pointer pickup, den entry, removal, rebuild, or fighting off.
- Combat, motion and contact constraints share a 40 Hz host tick. Pause preserves
  the grip and encounter without advancing them. Rendering retains interpolation.
- **Allow fighting** permits aggression, pursuit, lunges and grabbing. With it off,
  actual mouth contact can still produce an ordinary bite without a chase target,
  lunge or grapple. Occupied mouths and unavailable pets still cannot bite.
- A reachable fight ends through withdrawal or interruption. The 20-second
  unreachable-target watchdog and eight-second post-encounter cooldown remain;
  neither limits the duration of an ongoing close fight. Hits accumulate less
  intimidation, and withdrawal waits until the pet is free and has footing.

The game `Grab`, `CarryObject`, `Violence`, and full `Lizard.Update` methods are
not invoked on desktop stubs. Game grasps require abstract-world ownership and
sprite-container lifecycle that the preview does not have. No pet becomes food,
and no health or death state is changed.

## Jaw readiness follow-up (CombatMovement3)

`PetBite` now follows `Lizard.Update` and `JawReadyForBite`: the delay decreases
only when jaw openness exceeds 0.9; otherwise it increases toward the breed's
configured maximum. An occupied or stunned mouth stays closed and rebuilds the
delay. Ordinary contact attempts and bite homing require an open jaw and zero
remaining delay. Opening is allowed while delay remains, avoiding a deadlock
where a closed mouth waits for a countdown that requires it to open.

Cyan retains its 12-tick delay and 0.46511626 attempt probability; White retains
its own settings. Lunge contact retains its separate path, as in the game's
`Collide` callback. Grapple forces, grip release rules and non-injuring behavior
are unchanged. This is readiness parity, not a complete port of every AI attack
path or jaw animation.

Run `Builds/CombatMovement3/Lizor.exe` for this follow-up. Focused checks cover
occupied-mouth rearming, release/open-jaw waiting, progressive closed-jaw delay,
pause, stun and matching bite cadence at different render frame rates. The
12-second capture still exercised sustained grappling (132 simulation ticks).
The existing snap animation is retained during post-lunge recovery, with a
regression check. Full verification passed in `Builds/Checks/bite-readiness-full.log`;
the final combat checks and capture are recorded in
`Builds/Checks/bite-readiness-final.log`. Interactive desktop feel still needs
playtesting; rendered frames alone cannot establish full Rain World parity.

## Automatic aggression (CombatMovement4)

The old toggle only permitted tension to accumulate inside 160 local units.
Without food competition, that required about 18-71 uninterrupted seconds of
proximity depending on personality. Pets commonly wandered apart before any
pursuit began.

With Allow fighting enabled, an eligible observed pair now enters approach
immediately. Acquisition uses the installed breed's `creatureTemplate.visualRadius`
(Cyan 990, White 1300), converted through each pet's display scale. This is a
desktop distance-based adaptation, not the game's room occlusion/vision-angle
simulation. It is independent of ordinary social curiosity's shorter range.
Personality still affects attack displays and withdrawal; it no longer prevents
an enabled nearby rival from being acquired. Active pairs retain their target
through flight and cannot be displaced by an earlier entry in the pet roster.
The existing bite readiness, grip physics, retreat, cooldown and unavailable-pet
gates remain in place. Disabling fighting still permits incidental contact bites.

Test `Builds/CombatMovement4/Lizor.exe`: start two pets on a reachable surface
within sight range and enable **Allow fighting**. No debug scuffle request or
food is needed, even with roaming disabled. After a retreat/interruption the
existing eight-second encounter cooldown still applies. The automated capture
now exercises this normal toggle path rather than pressing the debug trigger.

Verification: `aggression-preview3.log` records passing combat/UI checks,
automatic acquisition and actual approach at scales 1 and 2 with roaming off,
flight continuity, active-pair preservation, cooldown and out-of-range checks,
the rendered capture and Windows build. Full verification passed in
`aggression-full2.log`; both logs are under `Builds/Checks`. The final test-only
feeding fixture update processes the disabled toggle through the same social
update as the production host. The rendered sample was inspected; interactive
desktop testing remains unverified.

- Approach, threat display, lunge preparation, lunge and recovery are separate.
  Contact alone no longer stops locomotion; the body-contact solver handles overlap.
- Cyan and White use their installed breed's lunge range, speed, preparation,
  crouch movement, probability and separate lunge delay. Bite cooldown does not
  prevent movement or replace lunge cooldown.
- Preparation pulls the body back; threat display braces the head and rear using
  gripping legs. The brace is scaled for desktop support forces, not full game physics.
- A rival hit applies momentum to the contacted chunk and briefly interrupts
  locomotion/foot placement. Stun is 11 simulation ticks, derived from the game's
  zero-damage impact's 30 stun / 0.9 breed resistance / 3 bite resistance for the
  two supported species. No game Violence/Grab call or health change is introduced.

Source reference: installed Rain World Assembly-CSharp SHA256
`B6BE1D4E18CE219D21091B51564CB6A11C1E4106B41DE903EB8E58849CB16FDB`;
`LizardBreeds.BreedTemplate`, `LizardAI.AggressiveBehavior`,
`Lizard.ActAnimation`, `Lizard.AttemptBite`, `Lizard.DamageAttack`.
The desktop adaptation still does not run the complete room-dependent AI or physics.

## Verification

Manual test in `Builds/CombatMovement2/Lizor.exe`:

1. Add at least two pets under **My pets / 我的宠物** and press **Start / 启动**.
2. Put both on the same reachable surface, about one body length apart, and release them.
3. Open the top-right **Settings / 设置**, enable **Allow fighting / 允许打斗**,
   then expand **Fighting test (debug) / 打斗测试（调试）**.
4. Choose the two pets and press **Start a scuffle / 开始打斗测试**.
   The status below the button reports approach, completion or the reason a request was rejected.
5. Grab either pet to interrupt. After an encounter/interruption, allow about eight
   seconds for cooldown before requesting another one.

The manual trigger selects a pair explicitly; it does not bypass pause,
held pets, den routes, unreachable targets or pair cooldown. The section starts
collapsed, and no test request is sent until its button is pressed. The controller
from `windows-development` previously exposed this trigger; the release UI had
removed it while retaining the desktop handler.

Unity 2020.3.45f1 batch entry points:

- `CyanPreview.Editor.CombatMovementChecks.Verify`: phases, separate lunge delay,
  contact continuity, impact/footing recovery, pause, independent pets, unchanged
  health, airborne bites, food competition and scale regression checks.
- `CyanPreview.Editor.PreviewBuild.Verify`: complete project verification.
- `CyanPreview.Editor.CombatMovementChecks.Capture`: twelve seconds of the real
  Cyan/White host/motion/render loop, sampled every 0.25 seconds. Frames run left
  to right, top to bottom in `Builds/Checks/combat-movement.png`.
- `CyanPreview.Editor.CombatMovementChecks.Windows`: review player at
  `Builds/CombatMovement2/Lizor.exe`.

Both verification entry points passed on 2026-12-05. The captured frames were
inspected for posture/contact continuity; they do not establish visual parity
with the original game or replace an interactive desktop playtest.
After restoring the manual controls, UI layout/localization, release-panel,
combat/feeding regressions and the Windows build passed again. Native computer
use was unavailable for a click-through check of the rebuilt panel.

CombatMovement2 verification on 2026-12-05: full `PreviewBuild.Verify` passed
(`Builds/Checks/grapple-full2.log`); focused combat/UI checks, rendered capture
and Windows build passed (`Builds/Checks/grapple-preview.log`). The twelve-second
Cyan/White sample contained 198 attached simulation ticks (4.95 seconds), with
both pets taking the holding role. The frame sheet was visually inspected for
attachment, bending, release and role changes. Native interactive playtesting
remains unverified. Regression checks cover stretch release, footing recovery,
unequal scale, unchanged health/orientation links, pause, pickup, removal,
rebuild, and ordinary contact biting with fighting disabled.
