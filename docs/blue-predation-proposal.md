# Cyan hunting Blue: desktop adaptation

Implemented on the local release branch. Hunting is enabled only while **Allow fighting** is on. Disabling it cancels active carrying/hidden respawns and restores the pets safely, including when paused.

## Original game evidence

Inspected the locally installed supported Rain World assembly with ILSpy on 2026-12-09. Research output remains in ignored `Builds/Research`.

- `StaticWorld.InitStaticWorldRelationships`: Cyan to Blue is `Eats` with intensity **0.15**. Blue to Cyan is `Afraid` with intensity **0.2**. Blue to Blue remains ordinary aggressive rivalry at **0.45**.
- `PreyTracker.TrackedPrey.Attractiveness` starts with relationship intensity and adjusts it for distance, reachability, and confidence in finding the prey. `PreyTracker.Utility` uses intensity raised to 0.75 alongside distance/confidence/reachability. The 0.15 value is a preference strength, not a per-frame 15% attack chance.
- `LizardAI.DetermineBehavior` chooses Hunt when the prey tracker wins the utility comparison. Holding a creature with an Eats relationship selects ReturnPrey at utility 1, unless fleeing takes priority.
- `LizardAI` ReturnPrey behavior targets the den. A ten-second return from the top of the screen is the requested desktop behavior, not a claim about original game respawning.

## Reuse in this repository

The release branch already contains `PetFeeding`, `DenRouteSurfaces`, and the feeding host code. Comparing the feeding entry point against local `windows-development` shows that release deliberately disables `BeginFeeding`; the den state machine itself is present. A wholesale branch merge is unnecessary for this feature.

Keep Blue as a `DesktopPet`, with the same application key, appearance ID, personality and configuration. Do not put Blue into `SharedFood`, which describes the single offered morsel. The species hook `PreyInterestIn(speciesId)` defaults to 0; Cyan-to-Blue returns 0.15, alongside the existing `FearOf` hook.

Implemented sequence:

1. An eligible nearby Cyan can choose a hunt using the low species preference, its existing personality and proximity. Keep the current body-length encounter distance and cooldown protection. Evaluate intent at encounter boundaries; do not roll a 15% chance every physics tick. The desktop choice uses `interest = 0.15 * Lerp(0.5, 1.5, aggression) * Lerp(0.75, 1.25, bravery) * Lerp(0.5, 1, proximity)` against an ordinary-encounter weight of 0.35. This weighted choice happens once per new automatic encounter; manual test scuffles remain ordinary rivalry. These pacing factors are a desktop adaptation, not original game utility constants.
2. Blue retains its seeded personality and fear-based escape behavior. A hunting encounter permits Cyan to pursue while Blue flees. Ordinary rivalry still stops the winner attacking a yielding rival.
3. A successful mouth capture creates one carrier/prey association. Reuse the existing body-to-mouth grip physics and escape opportunities; Blue remains a rendered, moving lizard. One Blue can have only one carrier.
4. Cyan returns to the den using the existing Carrying/Entering/Eating/Emerging route. `PetFeeding.BeginCarrying` starts the den trip without fabricating an offered food item. Each capture owns its own route, separate from normal food. The prey grip must survive den entry, and Blue must share the carrier's extended route bounds in world coordinates. The prey-carrying grip mode permits walking/planting feet and stays valid on the den route. Ordinary rival grips retain their existing behavior.
5. When Blue has been taken fully inside and consumed, detach it and exclude it from rendering, simulation, encounters and pointer hit testing. Start a **10-second** timer at that event. Cyan can finish its normal den return independently.
6. Restore the same Blue at a valid horizontal position near the top, reset transient grip/fight/motion state, and let it fall using existing airborne physics. Preserve its saved identity and preferences. Resume normal behavior after the fall; apply encounter cooldown so it is not immediately caught again. Timing follows simulation pause, so pausing also pauses respawn. The timer is exactly 400 fixed 40 Hz ticks; the existing three-second Eating phase completes before it starts.

Cancellation must restore both pets if the carrier is removed/rebuilt, the display changes, or encounters are disabled. Pet removal must cancel a pending respawn. A captured or hidden pet must not take part in another rivalry or hunt.

## Verification

Check Cyan preference and Blue fear independently of ID personality; distinguish hunt pursuit from ordinary yielding; ensure escape releases carrying state; carry both differently scaled pets through the den without clipping or stale grips; start exactly one respawn timer after consumption; restore the same identity after ten simulated seconds; test pause, removal, rebuilding, and multiple Cyans targeting one Blue. Include mixed three-pet performance regression coverage.

Focused `PredationChecks.Verify` and full `PreviewBuild.Verify` passed. Checks include a real chase/bite capture, an actual scaled-body den trip and return, one-carrier ownership, escape cleanup, exact 399/400-tick respawn boundary, paused timers, hidden pointer exclusion, encounter disabling, removal, and rebuilding. Visual captures in ignored `Logs/predation` cover hunt capture, carrying and falling return. The physical den test suppresses its escape roll to exercise the full path; escape is tested separately.

Windows player: `Builds/Predation1/Lizor.exe`. Build command: Unity 2020.3.45f1 `-batchmode -quit -projectPath <project> -executeMethod CyanPreview.Editor.PredationChecks.Windows -logFile <project>/Logs/predation-build.log`. Full verification log: `Logs/predation-full.log`.

The existing opt-in player harness accepts `LIZOR_DESKTOP_SCENARIO=predation-capture` with a Cyan then Blue desktop roster. It arranges a controlled capture after four seconds, suppresses that grip's escape roll, logs carry/hidden/respawn stages and exits after 35 seconds. Normal launches do not enable this harness. The live test does not establish original-game visual parity or long-duration stability.
Live Windows validation passed: `player.log` recorded Eating, Hidden at 11.594 seconds, and Respawned at 21.609 seconds with an unchanged runtime identity. `player-toggle.log` recorded restoring Blue safely after Allow fighting was disabled while hidden and paused. Reproduce with `./scripts/Test-PredationPlayer.ps1` and `./scripts/Test-PredationPlayer.ps1 -DisableWhileHidden`. The harness changes only its own temporary settings and stops only its own player.