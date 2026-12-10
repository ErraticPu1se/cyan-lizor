# Performance optimization handoff

Completed on 2026-12-09: see [measured results and reproduction commands](performance-results.md). The notes below describe the pre-optimization starting point.

Work in `C:\Users\13945\stuff\code\RainworldMod\LizorRelease`. Read AGENTS.md. Preserve all existing uncommitted work. Blue-lizard support and combat/retreat work were added after the observation below; coordinate ownership and Unity build runs before editing shared files.

Start with two changes:

1. In SpriteMeshView.Refresh, reuse vertex/color/index buffers, cache renderer references, and retain topology until it changes. Preserve sprite order, visibility, alpha, UV updates, and dynamic cosmetics. Reflection metadata is already cached in ReferenceContext.
2. Capture desktop windows once per frame in screen coordinates, then transform the shared snapshot for each pet's scale. DesktopApp.RefreshWindows currently calls native.Snapshot separately for each pet. Preserve moving/resized/closed-window attachment behavior and responsiveness.

Repair measurement coverage first: DesktopFrameProfile defines Windows and Frame stages but current callers do not record them. Add useful social/contact timing and distinguish per-pet call averages from total frame cost. Do not interpret missing timing scopes as zero cost.

Secondary candidates: reuse 40 Hz social-status objects (published at 5 Hz); construct/serialize settings only on change; avoid full redraws while paused; profile the shared overlay rectangle when pets are far apart. DesktopAlphaRenderer synchronously reads back, converts, and copies the full union rectangle, including empty space between pets. Separate overlays are a larger follow-up requiring rendering/input verification.

## Observation before blue support

Running CombatMovement7, cyan + white, both 1.5 scale, roaming/fighting enabled. CPU/RAM and GPU sampled in separate 30-second windows on 2026-12-09; no app interaction during sampling.

| Resource | Mean | Peak |
|---|---:|---:|
| CPU, normalized over 16 logical processors | 5.77% | 6.38% |
| Summed working sets | 401.1 MiB | 402.3 MiB |
| Private committed memory | 713.8 MiB | 714.9 MiB |
| Busiest GPU engine, combined across processes | 2.03% | 2.50% |
| Dedicated GPU memory | 145.7 MiB | 148.6 MiB |
| Shared GPU memory | 24.2 MiB | 24.8 MiB |

Desktop child: 3.85% CPU / 217.7 MiB working set. Controller: 1.92% CPU / 183.5 MiB. Working-set sums can double-count shared pages; private commit is not resident RAM. This was an observational sample, not a deterministic benchmark or leak test. Remeasure the current code before optimizing; do not use the older sample as a matched baseline for BlueSpecies1.

Keep simulation timing, deterministic appearance, input, and rendering intact. Run relevant regression checks, full PreviewBuild.Verify, and a Windows player build. Compare equivalent warmed-up scenarios before/after, including panel visibility, pet count/species/scale, nearby versus separated pets, and idle versus fighting. Report measured changes and limitations; do not promise savings from static inspection alone.
