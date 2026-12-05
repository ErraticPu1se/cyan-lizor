# UI revision verification — 2026-11-26

## Centred resizing and author contact (UiRevision6, 2026-12-05)

Current source retains the all-pixel Fusion Pixel treatment requested by the user. The mixed-font UiRevision5 executable is historical. The new QA build target is `Builds/UiRevision6-final/Lizor.exe`, using the existing isolated `Lizor UI Checks` identity.

- The header, workspace and transport share a horizontally and vertically centred frame. The frame grows with the window up to 1600 x 1040 logical units. Outer horizontal margins vary continuously; widening cannot make the frame suddenly narrower at a margin breakpoint.
- Preview height uses the workspace's available height after reserving space for editor fields and actions. Browsing and expanded save choices reserve additional room. The preview grows on large windows and shrinks first on short ones, with scrolling retained when content cannot fit. Control and pixel-font sizes remain unchanged.
- About includes the user-provided author QQ group, `820706478`, localized as `作者QQ群：820706478` in Chinese, with a copy button and copied feedback. Existing GitHub contact entries remain available.
- Focused Unity checks cover centred bounds at 640 x 480, 1120 x 840, 1920 x 1080 and 2560 x 1440 with scale factors 1, 1.25, 1.5 and 2; continuous width growth; room for editor actions; and existing font glyph, localization, detection-edit and button-contrast regressions. `Builds/Checks/resize6-final-checks.log` reports the four `UI_*_PASSED` markers and exit code 0.
- The first UiRevision6 build passed (`Builds/Checks/resize6-built.log`) and its maximized 2560 x 1440 player was visually inspected: balanced outside margins, enlarged preview, and transport directly below the editor. Manual user input then took over the player, which was subsequently minimized. Normal/narrow/short layouts, QQ clipboard activation and other language views have not yet been manually verified in this pass. The final continuous-margin adjustment has automated coverage but needs another player inspection.

No simulation, preset persistence or release-package changes. The pre-existing staged baseline remains untouched. No browser/CSS design-kit gate is represented as verification of Unity IMGUI.

### Requested later: selectable colour themes

The user wants theme selection in application Settings, with the existing dark/cyan theme retained as an option. Their references show background, text/control and highlight colour settings. Keep pixel typography across themes, use the existing shared `PanelTheme` as the colour owner, and include the preview background and hover/focus/disabled/selected states when implementing theme changes. Named preset choices versus custom colour controls are still to be designed. Theme selection is not implemented in this revision.

## Pixel typography and rounded feedback (UiRevision4, historical)

Latest player: `Builds/UiRevision4/Lizor.exe`, using isolated `Lizor UI Checks` preferences. Earlier players and the tester ZIP are preserved. The sections below are historical records; this section supersedes their font description.

- Bundled unmodified Fusion Pixel 12px Proportional zh-Hans, upstream release 2026.11.10. English and Chinese share the same font. Unity imports embedded font data with HintedRaster rendering; atlas sampling is Point. This is an independent pixel font, not Rain World's bitmap atlas. [Upstream source and licensing](https://github.com/TakWolf/fusion-pixel-font).
- Shared sizes: titles 24, section headings 18, body/controls/fields 16, supporting text 14. Pixel glyph design does not imply an integer native-pixel mapping at every size or DPI.
- Replaced the square hover rectangle with a cached hollow rounded texture matching button corners. Removed the abrupt grey hover-fill transition. Text and outline brighten smoothly; decoration expands without changing layout/hit areas, contracts on activation, and also represents keyboard focus. Selection keeps its cyan fill; disabled buttons do not receive the outline.
- Font and component notices are source assets under `Assets/StreamingAssets/ThirdPartyNotices/FusionPixel` and were verified in the player output. About includes localized font attribution. No game or Windows font files are redistributed.
- This preview uses pixel text throughout the IMGUI panel. A mixed-font alternative was subsequently discussed with the user (pixel headings/controls, readable continuous text and inputs), but has not been implemented.

### Checks performed for this refinement

- Full pinned Unity suite: `CyanPreview.Editor.PreviewBuild.Verify`; `Builds/Checks/type4-verify.log`, `CYAN_PREVIEW_VERIFICATION_PASSED`.
- Windows player build: `CyanPreview.Editor.UiRevisionChecks.Windows`; `Builds/Checks/type4-build.log`, `UI_PLAYER_BUILD_PASSED`.
- Focused checks validate glyph coverage for the complete current translation table, embedding/raster configuration, shared typography roles, and transparent outline center/corners with intact edges. Existing localization, preference, layout, detection and appearance-generation regression checks also passed.
- Player inspected in English and Chinese: main preview, Settings/About, installation management, disabled controls, species choices, Chinese pet-name input, and Tab/Enter navigation. Keyboard activation of Browse new lizard succeeded; focus and hover showed matching rounded rims. Unicode input rendered correctly; this was not a native IME composition test.
- At approximately 588 x 530, vertical scrolling reached lower controls and Chinese About/notice text while the footer stayed visible. Normal-size English/Chinese layouts were inspected. Maximized layout was checked in UiRevision3, not repeated for this font refinement.
- `Builds/Checks/type4-player.log` contains no exception or IMGUI error after these checks. This pass did not repeat live Start/Stop/add/remove or setup error/preparation sequences; those were exercised in UiRevision3 and their application logic is unchanged.
- Original staged baseline remains 23 files, 997 insertions / 224 deletions. UI implementation, bundled font/notices and this record remain unstaged.

Remaining limits: native IME composition/candidate positioning, OS DPI/monitor-switch matrix, and native tray/context-menu typography were not manually tested in this refinement. Native menus retain their Windows-provided fonts. Bundling removes the current panel's dependency on installed CJK fonts, but does not guarantee every possible Unicode character in user-written names.

## Layout refinement (UiRevision3, historical)

Latest player: `Builds/UiRevision3/Lizor.exe`. This is an isolated QA player using the existing `Lizor UI Checks` product identity. `UiRevision2` and the original tester ZIP are preserved. The sections below this refinement record describe the earlier revision.

### Scope and review

Applied the installed UI/UX Pro Max responsive guidance and UX/UI Agent Skills redesign workflow, plus [Ponytail full](https://github.com/DietrichGebert/ponytail/blob/main/skills/ponytail/SKILL.md) and ECC coding standards. Inspected the current source and player before editing; the original handoff is historical. The UI kits have no Unity IMGUI adapter. Their HTML/CSS, browser and demo-kit gates are not applicable to this player and were not treated as Unity verification.

| Finding in UiRevision2 | Change |
| --- | --- |
| Footer disappears with page scrolling | Fixed header and transport strip; only the workspace scrolls |
| Narrow windows require horizontal scrolling | Stacked workspace, labels above inputs, vertical action groups at narrow widths |
| Secondary actions compete with the preview and Start | Shared quiet button style; selected controls retain cyan fill; comparison capture moved under Advanced |
| Primary hover/focus text becomes pale on cyan | Dark primary text remains legible throughout feedback; outline still brightens |
| Settings and About read as one long action list | Distinct sections, side by side on wide windows and stacked on narrow ones |
| Long row names and species options crowd their status/last option | Row heights measured from the actual localized text; species viewport includes button margins |
| Detection result outlives a user path edit | Editing clears stale status; a pending result cannot overwrite the edit or claim that edited path was found |

No pet simulation, appearance generation, preset save policy, roster persistence, feeding, sound behavior, or game-loading framework changes. Existing per-pet callbacks still own mutations. Start/Stop, Pause/Resume and Quit labels remain simple. All new work is unstaged; the original 23-file staged baseline remains intact.

### Typography and feedback

English uses locally installed Segoe UI with CJK fallback. Chinese prefers locally installed Noto Sans SC Medium, then Microsoft YaHei / Microsoft YaHei UI / SimHei. Fonts are cached for the panel lifetime and released on disposal. English font atlas sampling uses Point filtering, including after Unity rebuilds the dynamic atlas. This is a crisp rendering adaptation, not a reproduction of Rain World's baked bitmap fonts or a claim of pixel parity. No fonts or game font atlases are redistributed.

Shared buttons retain animated decoration with stable hit rectangles. Disabled controls skip keyboard focus; Tab and Enter were exercised in the player. Newly focused buttons request visibility through the enclosing IMGUI scroll view. Activation clears the old control ID because the action may replace it with another control (for example Add becoming Remove).

### Verification performed

- Full pinned Unity suite: `CyanPreview.Editor.PreviewBuild.Verify`, graphics enabled. Final source log: `Builds/Checks/layout3-verified.log`.
- Windows player build: `CyanPreview.Editor.UiRevisionChecks.Windows`. Final build log: `Builds/Checks/layout3-built.log`.
- Focused checks run as part of both: language fallback, Chinese-name serialization, preference preservation, panel bounds at 1 / 1.25 / 1.5 / 2 scale factors, primary-text contrast across hover/focus interpolation, and completed detection versus an intervening user edit. Primary text minimum calculated contrast is 11.06:1 for the tested fills; this is not a whole-interface accessibility certification.
- Player inspection across iterative builds: English and Chinese, Settings/About, installation management, maximized centered layout, approximately 588 x 530 short-window scrolling, and approximately 344-pixel-wide setup. Footer controls stayed visible; narrow content used vertical scrolling.
- Setup-only launch used the QA installation-management reset, leaving cached files intact. Invalid folder disabled Prepare, an invalid prepared-reference attempt produced a visible error, and real preparation showed disabled controls/progress and completed successfully.
- Start, Pause, Resume, live preset add, White generation/add, full three-pet roster, live removal, Stop, empty roster with disabled Start. Long Chinese text was entered while the UI was English; its preview heading and roster row rendered. This was Unicode input automation, not a native IME composition test.
- Existing real preset file and tester ZIP hashes are checked separately from QA data. No real preferences were cleared, no release package was rebuilt, and no other worktree was edited.
- Final executable smoke check: Tab/Enter opens Settings, editing the game path removes the stale detection message, long text fields remain single-line, both species options fit, and selecting the existing pet returns to its settings. `Builds/Checks/layout3-smoke.log` contains no exception or IMGUI layout error. The preview was left open with desktop pets stopped.

### Remaining limits

- OS scaling changes at 125 / 150 / 200 percent and monitor-switch behavior were not manually exercised. Numeric layout checks do not substitute for those visual tests.
- Native IME candidate positioning and composition remain unverified. Font availability on machines without CJK system fonts remains a deployment limitation.
- Native tray/context menus and audible output were not rechecked in this layout pass; their behavior was not changed here. No claim of exact Rain World font/animation parity.
- Earlier iteration logs are retained, including the deliberately triggered setup error. Use the final logs above for compile/build status.

## Git boundary

The pre-existing release baseline is staged: 23 files, 997 insertions and 224 deletions. It includes the independently authored cyan-generation work and its tests. UI revision edits and their new files are deliberately unstaged. No commit, push, packaging, or other-worktree edits were performed.

The tester ZIP remains unchanged: SHA-256 `2589b8b0e0ca9d48beb1f964ad52f28ec4e8f39f00047ac6903b6c4f4d4ed09a`.

## Implementation

- Centered maximum-width IMGUI layout; DPI-aware sizing; columns become stacked on narrower windows. The entire content and footer scroll together, with horizontal scrolling below the minimum usable content width.
- Dedicated setup view, Advanced prepared-reference controls, Settings installation management. Changing installation explicitly quits and clears only the selected reference path; existing cached files and presets remain intact.
- Application Settings separate from pet settings; runtime application version; About with repository-derived author, feedback URL, attribution and Apache-2.0 license link.
- Cached shared button decoration: interpolated outline/text feedback, outward hover expansion, mouse-press contraction, keyboard focus and Enter/Space activation. Filled selection remains separate from hover. No per-frame texture creation.
- English text keys provide the canonical English catalog/fallback, with a Simplified Chinese table. The additive `Lizor.Language.v1` preference does not rewrite presets or existing settings. Runtime desktop settings carry language to the child process for native menus. User names and appearance identifiers are not translated.
- Windows system font fallback uses Microsoft YaHei / Microsoft YaHei UI / SimHei / Arial. No font is redistributed. Chinese font availability is verified on this machine, not guaranteed on Windows installations lacking Chinese fonts.

The visual reference was the restrained outlined controls in the [Rain World options screenshot](https://www.pcgamingwiki.com/wiki/File:Rain_World_Options_Remix_Enabled.webp). Smooth cyan expansion is Lizor's adaptation; a static screenshot does not establish the game's animation timing.

## Automated verification

Pinned Unity 2020.3.45f1, graphics enabled, Mono backend unchanged.

- Full `CyanPreview.Editor.PreviewBuild.Verify`: includes the independent cyan body seed checks, shared resource ownership, duplicate appearance identities, presets, release-panel state/framing, sound/mute and existing simulation checks.
- New `UiRevisionChecks.Run`: Chinese translation, missing-key and unknown-language English fallback, deferred status switching without changing a name suffix, Chinese name serialization/validation, existing preference round trip, installed CJK glyph availability.
- `UiRevisionChecks.Windows`: separate Windows player at `Builds/UiRevision2/Lizor.exe`, product identity `Lizor UI Checks`, restored project product setting after build. It uses isolated QA preferences and preset storage. The development-only first build was replaced with a normal QA build.
- Logs: `Builds/Checks/ui-verified-final.log` and `Builds/Checks/ui-built-final.log`. Earlier inspection runs are retained separately. Existing edit-mode Destroy diagnostics appear in the full suite; its final success marker and process exit determine the result, not absence of all console diagnostics.

## Player checks actually performed

- English and Chinese Settings/About, language switching and persistence through repeated relaunches.
- Chinese text entry into the pet-name field and rendering of a long Chinese name. This used automated Unicode text entry, not an actual IME composition session.
- Setup-only view after resetting only the QA reference-path selection; invalid game path; missing-importer actionable error; real local asset preparation progress, disabled controls while preparing, successful transition to the editor.
- Prominent preview; centered maximized margins; narrow-window horizontal scrolling; vertical scrolling to the complete footer; English and Chinese display at the host's DPI.
- Tab focus decoration and Enter activation of Settings.
- Start, Pause, add a preset while the host is active, remove the extra pet, Stop, remove the last pet and disabled Start for an empty roster. Existing automated tests cover the three-pet cap and duplicate identities.
- Screenshot inspections caught and led to fixes for fixed-height text clipping, short-label column collapse, CJK button height and roster status height. The last Settings button width correction is compile/build checked; the earlier narrow top button was visibly wrapping.

## Remaining coverage and limitations

- No exhaustive 100/125/150/200% OS scaling matrix or monitor-switch test. Extremely narrow windows intentionally require horizontal scrolling.
- Native tray/context-menu translations are wired and compile checked, but not manually opened in the final player. A full three-pet roster was regression-tested rather than manually inspected in this revision.
- Windows IME composition/candidate positioning remains unverified; direct Chinese text input and stored-name round trip passed.
- Unrecognized runtime/OS/importer diagnostics and raw advanced body/personality data retain their original English details. Common setup/validation messages and UI controls are translated; the localization catalog can be extended without altering stored data.
- The QA player is not a new distributable release. The original tester ZIP was neither rebuilt nor overwritten.
