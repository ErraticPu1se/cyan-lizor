# Combat movement pass

Rival attacks remain non-injuring. The second preview adds sustained grappling,
separates aggression from incidental bites, and removes the eight-second fight
cutoff. It does not add HP damage, den healing, or new species relationships.

## Fear and panel update (FearAndPanel1, current)

Species avoidance is gradual and uses distance, pursuit, nervousness and bravery.
It persists until 0.75 seconds of safe separation, rather than the ordinary
defeated-rival ten-second timeout. Routes retain safe destinations and sample
surface movement to avoid first approaching the threat. See [Blue species](blue-lizard.md).
The release panel no longer exposes fighting-test controls or sends test requests;
internal combat fixtures remain available. The credit is now Cris, and preset
species filters use a fixed label beside a horizontal scroll area with full names.
Full `PreviewBuild.Verify` and the Windows build passed (`Logs/fear-panel-full.log`,
`Logs/fear-panel-build.log`). Review player: `Builds/FearAndPanel1/Lizor.exe`.
Focused release-panel checks also passed (`Logs/fear-panel-ui.log`). In the
Windows player, the English filter label stayed on one line, dragging the bar
revealed the full Blue button, and selecting it filtered the preset list.
Settings showed the Cris credit and no fighting-test controls. The controlled
predation player check retained Blue's identity and respawned it 10.009 seconds
after hiding; this validates the lifecycle, not the subjective feel of free roaming.

## Fight distance and escape (CombatMovement8)

Automatic ordinary rivalry begins within either pet's individual radius:
`BodyLength * displayScale * (3 + 3 * aggression + bravery)`. Body length is the
initial head/torso chunk-chain length plus end radii, excluding the tail. Neutral
traits give five lengths; extremes give three to seven. This replaces species
sight range as the ordinary fight trigger. Manual tests and food-carrier pursuit
retain their explicit initiation paths, but cannot bypass a pair's cooldown or
separation requirement.

The pressure-based yield decision is unchanged. The loser now aims beyond the
larger starting radius plus one larger-pet body length. The winner stops attacks
and pursuit. Retreat uses surface-valid destinations, tries alternate directions
when its route stalls for a second, and ends on adequate separation or a
ten-second timeout. Destination selection includes extra arrival tolerance so
normal movement stopping distance does not leave the loser just inside the exit
threshold. This uses existing surface routing, not a new global pathfinder.

After an encounter ends, the pair must complete eight seconds of cooldown and
have separated beyond the escape threshold before another encounter can start.
Separation may happen during cooldown. A trapped pair remains protected even
after the timer expires, including against incidental contact bites; unrelated
pairs retain their own state. Pause freezes retreat, cooldown and separation
tracking. Removing/rebuilding pets clears encounters as before.

`LizardSpecies.FearOf(otherSpeciesId)` is consumed independently of the seeded
personality. Positive fear selects avoidance before ordinary attacks, even for
a dominant pet. The larger fear value adds that fraction of a body length to
the escape buffer. Zero fear retains ordinary rivalry. The relationship values
and species-specific bite parameters are owned by the parallel species work.

Verification on 2026-12-09: focused distance/escape checks, the full
`PreviewBuild.Verify` suite, combat/UI checks, rendered capture and Windows
build passed. Logs: `Builds/Checks/fight-distance-focused.log`,
`fight-distance-full.log`, and `fight-distance-preview.log`. The movement
fixture escaped to 245.0 world units against a required 239.5; separate checks
cover 3/5/7-length personality limits, mixed display sizes, radius boundaries,
pause, frame cadence, blocked-route replanning, retreat timeout, eight-second
rest, separation gating, and neutral/positive species fear. Existing tongue,
feeding, grapple and temperament checks passed in the full suite.

Review `Builds/CombatMovement8/Lizor.exe`. The rendered fight/retreat sequence
was visually inspected. A 20-second muted two-pet player smoke test reached
`DESKTOP_OVERLAY_READY pets=2` without exceptions and closed afterward
(`fight-distance-player.log`). Interactive combat feel remains unverified;
species definitions and species-specific blue coverage belong to the parallel
species task.

## Species jaw behavior (CombatMovement7)

Rival approach now uses the installed v1.11.8 game's distance-based jaw opening:
closed at 400 local units, fully open at 115 for both current species. Distance
is measured head-to-head in the attacker's scale. This replaces the desktop's
fixed opening ramp for active rivals; incidental contact bites retain their
separate readiness path. Crouch, lunge, occupied mouth and stun retain priority.

Cyan and White share this jaw rule in the original game. Their bite delays remain
12 and 15 ticks respectively, and their existing breed-specific lunge speed,
range, preparation and cooldown settings remain. The actual `Lizard.Act` lunge
exit sets recovery to 40 ticks; its breed fields of 10/20 are not used there.

Tongue shots remain cancelled during rival fights, as requested. Inspection of
`LizardAI.AggressiveBehavior` and `Lizard.Act` found that fighting may request a
tongue animation, but the firing path cancels outside Hunt (except the game's
special locust-deterrent/safari paths). White's food/cursor tongue remains a
separate desktop interaction. No rival tongue grab was added.

Verification on 2026-12-09: full `PreviewBuild.Verify`, focused combat/UI checks,
rendered capture and Windows build passed (`Builds/Checks/species-combat-full.log`
and `species-combat-preview.log`). New checks cover approach/retreat jaw distance,
12/15-tick readiness, occupied/stunned mouths, invalid inputs, scale conversion,
and cancelling/restarting White's cursor tongue around a rival encounter. The
carrier pursuit fixture now stops outside attack range so a legitimate bite
cannot invalidate its food-following assertions.

Review `Builds/CombatMovement7/Lizor.exe`. The rendered fight sheet was inspected;
a separate 20-second, muted two-pet player smoke test reached
`DESKTOP_OVERLAY_READY pets=2` without exceptions and was closed afterward
(`species-combat-player.log`). Interactive combat feel remains unverified.

## Lively hold with later escapes (CombatMovement6)

Review `Builds/CombatMovement6/Lizor.exe`. This restores the continuous,
phase-offset holder/captive body waves from `fighting refine1`, including the
holder's `ShakePrey` animation throughout the grip. Failed escape attempts no
longer leave the pair still: the captive continues struggling and swinging.

Release handling retains the dedicated, non-injuring escape bite from preview 5:
one jaw-ready opportunity per grab, breed/mass-dependent success, and holder stun
breaking the grip. Its opportunity now varies from 32 to 48 physics ticks
(0.8-1.2 seconds), instead of the original game's 22-tick response. Spontaneous
rival release drops from 2.5% to 1.25% per tick. These are deliberate desktop
pacing choices, not claims of original-game timing. Neither is a fixed hold
duration; stun, excessive stretch/momentum, pickup and other invalidation can
still release immediately, and failed escapes can lead to longer holds.

Ordinary attacks remain suppressed while captive. Health remains unchanged,
and contact biting with fighting disabled is preserved. The attachment solver
and original within-body connections are unchanged.

Verification on 2026-12-05: combat/UI regressions, rendered capture and Windows
build passed (`Builds/Checks/lively-hold-preview.log`). The physical attachment
check now runs for four seconds and verifies movement continues after two
seconds. Escape checks cover later timing, failure without loss of movement,
readiness, mass, pause, stun, spontaneous release and unchanged health. The
12-second host sample recorded 218 grapple ticks (5.45 seconds total), with a
longest continuous hold of 95 ticks (2.375 seconds). Its frame sheet was visually
inspected; these measurements are one deterministic sample, not a guaranteed
duration. Interactive desktop feel remains unverified.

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

## Captive response and independent shaking (CombatMovement5)

Checkpoint `f023c16` (`fighting refine1`) contains the preceding combat work.
This follow-up adapts the pacifying-grab/escape sequence from `Creature.Update`
and `Lizard.Update` without changing health or calling the room-dependent game
methods on desktop objects.

- A captive stops ordinary attacks and prepares its jaw through a dedicated
  40 Hz response. At tick 22 it gets one escape opportunity if its jaw is ready.
  An unsuccessful or unready opportunity is consumed until a new grab starts.
- Cyan's base escape chance is 0.72, White's 0.70. The chance drops with the
  holder/captive mass ratio, including display-scale mass weighting. Desktop
  rivals remain at full health; no injury multiplier or death behavior is added.
- A successful escape applies the existing non-injuring impact to the holder's
  nearest body chunk, releases the grip and readies the captive's ordinary bite
  delay. Any holder combat stun also invalidates its grip. A simultaneous catch
  suppresses the captive's ordinary attack; simultaneous-hit order is randomized
  so roster position does not always grant the first catch opportunity.
- Holder shaking now uses the breed's wiggle speed, mass-conditioned kicks and
  declining wiggle factor from `Lizard.Act`. Its independently chosen animation
  duration uses the breed default of 100-199 ticks at desktop rival intensity 1;
  a mass mismatch can stop shaking earlier. Ending the animation does not release
  the grip. The captive's random struggle impulses stop after its response window.
- The existing world-space attachment solver, stretch/momentum escape thresholds,
  and 2.5% per-tick rival release chance remain. Pausing freezes the response and
  grip. This remains a desktop adaptation rather than the complete original AI.

Review `Builds/CombatMovement5/Lizor.exe`. Focused checks cover one-shot success
and failure, missed readiness, breed/mass chances, pause, ordinary-attack
suppression, holder stun, settled holding, footing recovery and unchanged health.
An active grip also cancels a pending jump charge, preventing charge forces from
continuing during the hold without cancelling existing airborne motion.

Verification on 2026-12-05: full project checks passed (`captive-full.log`).
After the final incidental-bite and jump-charge guards, focused combat/UI checks,
rendered capture and Windows build passed again (`captive-charge-final.log`).
Both logs are in `Builds/Checks`. The final frame sheet was visually inspected;
interactive desktop playtesting remains unverified.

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
