# Multi-lizard performance pass - 2026-12-09

This pass preserves the current Blue-species and nonlethal combat work on `release` (base commit `5daff90f367204c09d24d4365e57a14b6c768f83`, plus the existing uncommitted integration). It changes two measured paths: reusable mesh vertex/color/index buffers and cached renderers; one front-to-back desktop-window scan per update, transformed separately for each pet's scale. The original per-frame native filters, simulation cadence, encounter rules, and full-union overlay remain in use.

## Measurement contract

Before optimizing, the missing Windows and Frame scopes were repaired and Social/Contacts scopes added. Logs distinguish `CallMs`, total `FrameMs`, and call counts; an unobserved stage reports `NA`. Frame timing wraps `DesktopApp.Update` and is elapsed update time, including native waits, not total process CPU or GPU time. Scopes nest and must not be summed.

The bounded search comprised the two requested changes, applied together; no standalone variant claims are made. The fresh baseline already contains Blue and the combat changes. The earlier CombatMovement7 observation is not used as the baseline.

- Editor hot-path harness: Cyan, Cyan+White, and Cyan+White+Blue; appearance IDs 9320/9321/9322; scale 1.5; nearby/separated, idle/manual-rival fixtures. Each operation has 100 warmup iterations and three repeats of 300 frames. It measures mesh refresh and host window refresh separately. The baseline was repeated after correcting capture framing; the candidate was repeated independently.
- Live Windows harness: one control and eight two-/three-pet cases, 35 seconds each, with the first two five-second profile windows discarded. Roaming and sound are disabled; manual rival cases enable existing fighting. The controller is hidden or visible as specified, verified through `IsWindowVisible`. Native window enumeration finds the controller even after it is hidden. No other Lizor/Unity process runs during sampling. Only benchmark-owned processes are stopped afterward.
- Near spacing is 110 screen pixels, far spacing 550; the live harness moves pets once at four seconds and then allows normal simulation. The sampling script records child/controller process CPU deltas, working sets, and private commit as ancillary data.
- Unity 2020.3.45f1 Mono does not expose `GC.GetAllocatedBytesForCurrentThread`. Editor CSV heap deltas are retained-heap observations, **not allocated bytes**, especially across collections. Collection counts and confirmed buffer identity reuse are the allocation-pressure evidence. This is not a zero-allocation claim.

## Results

Matched live idle cases (frame-weighted averages after warmup):

| Pets / placement / panel | Capture pixels (both) | Update before → after (ms) | Update reduction | Window scan before → after (ms) | Mesh before → after (ms) | GC collections/frame reduction |
|---|---:|---:|---:|---:|---:|---:|
| 2-near-idle-hidden | 98304 | 6.344 → 5.304 | 16.4% | 1.424 → 0.691 | 1.522 → 1.234 | 32.4% |
| 2-far-idle-hidden | 294912 | 7.803 → 6.474 | 17.0% | 1.439 → 0.674 | 1.497 → 1.200 | 32.7% |
| 3-near-idle-hidden | 131072 | 8.171 → 6.644 | 18.7% | 1.918 → 0.700 | 2.239 → 1.866 | 32.9% |
| 3-far-idle-hidden | 393216 | 10.147 → 8.416 | 17.1% | 1.964 → 0.686 | 2.205 → 1.848 | 33.1% |
| 2-near-idle-visible | 98304 | 6.170 → 5.332 | 13.6% | 1.481 → 0.692 | 1.467 → 1.280 | 33.5% |
| 3-far-idle-visible | 393216 | 10.056 → 8.361 | 16.9% | 1.981 → 0.689 | 2.205 → 1.840 | 33.2% |

Desktop update time fell about 13–19% across these two-/three-pet idle cases, with identical capture areas. The frame rate stayed approximately 60 FPS because the app is capped at 60. This is reduced update work and GC pressure, not an FPS increase or a whole-machine CPU/GPU claim.

The one-pet control improved from 4.741 to 4.097 ms/update (13.6%). Manual-rival update observations were 6.484 versus 5.617 ms for two pets and 8.660 versus 6.899 ms for three. The two-pet rival capture area changed from 98,304 to 131,072 pixels; the three-pet area was approximately 133,555 versus 133,525. Combat movement is not deterministic across launches. These observations are excluded from matched overall-gain claims because the capture workload and combat timelines are not held identical. Raw values and all call/frame timing scopes are in `Logs/performance/live-summary.json`.

Editor mean milliseconds per synthetic frame across the four fixtures for each pet count:

| Pets / operation | Fresh baseline | Candidate | Candidate repeat |
|---|---:|---:|---:|
| 1 / mesh | 0.770 | 0.515 | 0.541 |
| 2 / mesh | 1.340 | 0.863 | 0.893 |
| 3 / mesh | 2.180 | 1.337 | 1.972 |
| 1 / windows | 0.483 | 0.303 | 0.287 |
| 2 / windows | 1.010 | 0.282 | 0.315 |
| 3 / windows | 1.656 | 0.316 | 0.363 |

The three-pet Editor repeat showed substantial timing variance; the first run's 39% mesh reduction is not presented as a stable overall application gain. Mesh-operation collections per 300 frames fell from 10/17/26 (one/two/three pets) to approximately 5/8/12 in both candidate runs. Exact workload timings and collection counts are retained in each CSV.

## Correctness and visual evidence

`PreviewBuild.Verify` passed, including Blue generation/personality/movement/bite/tongue/mixed-fear checks, FightDistance checks, and the new mesh-buffer/window-snapshot suites. Dynamic tests regenerate the same bridge with four cosmetic seeds for every species, reorder/hide/reveal sprites, modify triangle contents in place, update UVs, change alpha, confirm source custom colors stay unchanged, and confirm stable managed buffer identities. Window tests cover scale conversion, front-to-back order, scratch-list ownership, movement, resizing, and removed attachment support.

All twelve same-state comparisons have **identical mesh fingerprints and PNG bytes** against the frozen pre-optimization renderer in the Editor-only `BaselineSpriteMeshView` fixture. These include mixed species near/far and rival-jaw states. The fixture deliberately retains the original renderer as an independent oracle.

Cross-process multi-pet simulation captures are not pixel-identical: motion uses each pet's unique runtime ID as its behavior seed. Fixed appearance IDs do not fix that motion seed. Therefore cross-run image differences were investigated rather than accepted as a renderer change; the same-state oracle removes that confound. Live fighting/yielding also remains nondeterministic. Initial visible-panel samples were discarded and repeated after correcting hidden-window handle discovery. Initial far captures were corrected to settle graphics and frame actual bounds before the retained visual baseline.

Existing Editor fixtures call `DesktopPet.Dispose`, which logs the pre-existing edit-mode `Destroy` warning; benchmark roots are subsequently destroyed immediately. All required success markers and successful batch exit codes were checked.

## Reproduction and artifacts

From the project root, run one Unity invocation at a time; do not overlap Editor benchmarking and live measurements:

```powershell
$project = 'C:\Users\13945\stuff\code\RainworldMod\LizorRelease'
$unity = 'C:\Program Files\Unity\Hub\Editor\2020.3.45f1\Editor\Unity.exe'
$env:LIZOR_BENCHMARK_LABEL = 'optimized'
Start-Process $unity -WindowStyle Hidden -Wait -ArgumentList "-batchmode -quit -projectPath $project -executeMethod CyanPreview.Editor.RenderingPerformanceChecks.Verify -logFile Logs/performance-checks.log"
Start-Process $unity -WindowStyle Hidden -Wait -ArgumentList "-batchmode -quit -projectPath $project -executeMethod CyanPreview.Editor.RenderingPerformanceChecks.Benchmark -logFile Logs/performance-optimized.log"
Start-Process $unity -WindowStyle Hidden -Wait -ArgumentList "-batchmode -quit -projectPath $project -executeMethod CyanPreview.Editor.PreviewBuild.Verify -logFile Logs/performance-full-verify.log"
Start-Process $unity -WindowStyle Hidden -Wait -ArgumentList "-batchmode -quit -projectPath $project -executeMethod CyanPreview.Editor.RenderingPerformanceChecks.Windows -logFile Logs/performance-optimized-build.log"
powershell -ExecutionPolicy Bypass -File scripts/Measure-DesktopPerformance.ps1 -Label optimized
powershell -ExecutionPolicy Bypass -File scripts/Summarize-DesktopPerformance.ps1
```

The original baseline binary is retained; building current source with a `baseline` label would overwrite that evidence with optimized code. Use the existing baseline binary when repeating live measurements. `-ScenarioFilter` can repeat selected live cases while retaining other process samples. Run repeated Editor measurements with a new label such as `optimized-repeat`.

- Baseline player: `Builds/Performance-baseline/Lizor.exe`.
- Verified candidate player: `Builds/Performance-optimized/Lizor.exe`.
- Baseline/candidate Editor CSVs and captures: `Logs/performance/baseline`, `optimized`, and `optimized-repeat` (the last contains paired `_legacy.png` oracle captures).
- Live logs and process samples: `Logs/performance/live-baseline` and `live-optimized`.
- Exact visual-parity table and runtime assembly hashes: `Logs/performance/same-state-visual-comparison.csv` and `artifact-hashes.json`.
- Verification/build logs: `Logs/performance-checks.log`, `performance-full-verify.log`, `performance-optimized-build.log`.

The profiling scenario is opt-in through `LIZOR_DESKTOP_SCENARIO`, only attaches to a desktop-child launch, and exits that child after 35 seconds. Normal launches do not activate it. Stage logging is separately opt-in through `CYAN_DESKTOP_PROFILE=1`.

## Remaining cost

The overlay still renders and synchronously reads back the full union rectangle. Widely separated pets pay for the empty pixels between them; shared window scans and mesh buffers do not remove that cost. Split overlays, social-status serialization, and broader reflection changes remain separate work. No predation or feeding behavior was added in this pass.
