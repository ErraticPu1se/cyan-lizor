# Blue lizard

Blue is selectable as `blue` alongside cyan and white. Its appearance uses the installed Rain World v1.11.8 LizardGraphics constructor, shared atlas, and ID-seeded AbstractCreature.Personality. Each runtime pet retains independent simulation state even when appearance IDs match.

## Inspected game values

Source: the supported local Assembly-CSharp.dll (SHA-256 B6BE1D4E18CE219D21091B51564CB6A11C1E4106B41DE903EB8E58849CB16FDB), specifically LizardBreeds.BreedTemplate, Lizard constructor/update, LizardAI, StaticWorld relationships, LizardTongue, AbstractCreature.Personality, and LizardVoice. Local decompilation stays in ignored Builds/Research; no game source or assets are packaged.

| Property | Blue value | Desktop use |
|---|---|---|
| Walls, ceilings, poles | All allowed | Enabled; background climbing obeys the user's climbing mode |
| Cyan propulsion / camouflage | Neither | Disabled |
| Base speed | 3.2 | Drive scaled by existing cyan host/game ratio 2.4 / 4.85; this is not literal game movement speed |
| Body mass / size factor | 1.4 / 0.9 | Three chunks of mass 1.4/3, radius 7.2, connection spacing 16.15 |
| Head size / tail segments | 0.9 / 4 | Original graphics generation |
| Jaw angle / separation | 105 degrees / 20 | Original graphics generation |
| Bite delay | 14 ticks (0.35 s at 40 Hz) | Counts down only while the jaw is open; closed mouths rebuild the delay |
| Bite forward / attempt radius / homing | 20 / 90 / 1.4 | Used by shared contact/bite controller |
| Bite chance / escape bite chance | 0.4 / 0.5 | Used by shared bite/grapple controllers |
| Lunge range / speed | 80 / 2.5 | Used by shared combat movement |
| Preparation / lunge / propulsion | 35 / 20 / 8 ticks | 0.875 / 0.5 / 0.2 seconds |
| Lunge chance / delay / double-delay chance | 0.01 / 310 ticks / 0.8 | Existing desktop random-stream adaptation |
| Post-lunge recovery | 20 ticks | 0.5 seconds |
| Visual radius | 950 | Retained species reference value; current fight/escape distances use body length, personality and fear |
| Tongue attack / physical / total range | 140 / 190 / 209 | Short-range food/cursor tongue; 10-tick warm-up, 26 launch speed, five visual segments |
| Fear of cyan / white | 0.2 / 0.1 | FearOf feeds encounter avoidance, retreat/separation handling, and a small escape-distance margin |
| Blue-versus-blue relationship | Aggressive rival, intensity 0.45 | Ordinary desktop rivalry, not a fear relationship |
| Bite dominance / aggression curve | 0.1 / 0.875 | Research values; existing desktop fighting is not the complete game relationship utility model |
| Damage / damage chance / toughness / stun toughness | 0.7 / 0.2 / 0.5 / 0.5 | Research only; desktop encounters remain nonlethal |
| Ordinary voice | LizardVoiceBlueA | Loaded from user's installed game |

Personality has six independently stored traits: energy, bravery, sympathy, dominance, nervousness, and aggression. The original constructor derives these from the appearance seed and correlates nervousness with energy/inverse bravery, aggression with energy/bravery/inverse sympathy, and dominance with energy/bravery/aggression. Blue does not replace these values with a generic timid personality. Species fear is a separate relationship.

## Adaptation boundaries

Normal vocal calls use the local `LizardVoiceBlueA` clip; happy responses use `LizardLoveVoiceGenA/B`. The occasional 30-60-second call timer now counts calm roaming and settling as well as idle, preventing active pets from accumulating almost no eligible time. The shared ten-second vocal cooldown, mute, pause and separate affection cooldown remain in effect. `BlueSpeciesChecks.VerifyVoice` checks non-silent clip data, normal sample/roaming clip selection, mute, pause, cooldown and happy-call separation.

Species fear now builds gradually from distance, relationship intensity, and the lizard's existing nervousness; existing bravery controls the threshold for fleeing. Passive distant Cyan produces caution, while actual pursuit raises fear faster. White's weaker relationship can remain caution instead of always forcing flight. These are desktop tuning rules, not the original game's complete utility model.

Species avoidance has no fixed ten-second cutoff. Blue must remain beyond the pair's escape distance for 0.75 simulated seconds before ending flight. Retreat speed follows fear level. Escape targets persist while safe, with replanning for blockage, arrival, or unsafe movement; candidate surface routes are sampled to reject paths that first move substantially closer to the threat. Ordinary defeated-rival retreat retains its ten-second limit. `FearResponseChecks` covers these distinctions, pause, boundary routing, and target stability.

Cyan now has a weak prey preference of 0.15 toward Blue when Allow fighting is enabled. A captured Blue can be carried into the den, then returns by falling from the top ten simulated seconds after consumption. Its identity and personality are retained. See [the predation integration](blue-predation-proposal.md) for pacing, cancellation, and validation.

The host supplies desktop surfaces, food, input, and nonlethal encounters; it does not run Rain World's entire room AI. Blue's in-game high-ground path/idle preferences, full predator/prey graph, water movement, taming, damage, and terrain-attached tongue are not simulated. Food/cursor tongue motion uses the existing small-object desktop path with blue-specific tuning. Lunge cancellation/direction selection and personality effects retain the host's existing semantics.

Verification entry points: `CyanPreview.Editor.BlueSpeciesChecks.Verify`, full `CyanPreview.Editor.PreviewBuild.Verify`, and `CyanPreview.Editor.BlueSpeciesChecks.Windows` (builds to ignored `Builds/BlueSpecies1`). Checks cover duplicate/interleaved IDs, original personality parity, RNG isolation, geometry, crawling/no propulsion, jaw/lunge timing, short tongue retrieval/rendering, audio, presets, and mixed-species rebuilding.

## Verification on 2026-12-09

- Focused checks passed (`Builds/Checks/blue-species-verify.log`).
- Full PreviewBuild.Verify passed, including cyan/white, tongue, movement, rendering, and the concurrent fight-distance checks (`Builds/Checks/blue-species-full.log`).
- Additional host integration checks passed for blue avoiding both cyan and white without changing its personality, and disabling encounters cleared avoidance (`Builds/Checks/blue-species-build.log`).
- Windows player built successfully to `Builds/BlueSpecies1`; no packaged public release was produced.
- Player UI showed the localized blue species option and rendered its preview. The active player subsequently showed cyan and blue running together; the live blue appearance ID was 123456 at 1.5 scale.
- Full in-game screenshot parity and long-duration simulation were not checked. Calling the original graphics constructor alone is not a claim of visual parity.
