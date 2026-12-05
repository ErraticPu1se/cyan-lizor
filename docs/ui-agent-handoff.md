# Lizor UI continuation handoff

Prepared 2026-11-26. Read this before changing code. The user's immediate priority is UI usability and layout, not pet motion or new features.

## 1. Task and boundaries

The user requested this handoff for another agent. No further UI fixes were implemented while writing it. Discuss the proposed UI plan with the user before broad changes; the latest tester feedback has been discussed but not yet implemented.

Continue in the existing dirty RELEASE worktree. Preserve presets, preferences, behavior, and unrelated edits. Do not commit, push, merge, publish, or overwrite the existing tester ZIP unless explicitly asked. The user likes to write their own commit messages and wants file/function/line links for reviewing code.

Use the repository AGENTS.md, ECC coding standards and Ponytail full workflow. Read the skills, make the smallest complete change, test real invariants, and visually check the player. Do not introduce unnecessary abstractions, dependencies, or implementation details into the user interface.

## 2. Workspace and Git state (verified at handoff)

- Repository: https://github.com/ErraticPu1se/cyan-lizor
- Working release project: `C:/Users/13945/stuff/code/RainworldMod/LizorRelease`
- Branch: `release`, HEAD `b9f1877`, tracking `origin/release` at the same commit. Current UI work is NOT committed.
- Main worktree: `C:/Users/13945/stuff/code/RainworldMod/LizorMain`, HEAD `e757742` (user merged PR #9 earlier).
- Windows development: `C:/Users/13945/stuff/code/RainworldMod/CyanLizardDesktopPet`, branch `windows-development`, HEAD `e938df5`.
- Development has user-STAGED changes in `Assets/CyanPreview/Species/WhiteSpecies.cs` and `Assets/CyanPreview/UI/PreviewApp.cs`. Do not touch these or stage them with release work.
- Earlier `preview/ui-refinement` work was explicitly discarded by the user. Do not merge/revive it. Some old notes in build folders originated there and were replaced when packaging.
- Current tool cwd is `C:/Users/13945/OneDrive/Documents/ChatGPT/rain world mod`, NOT the release project. Release project is outside current writable roots; use approved elevated shell commands for writes/builds. Plain Git calls sometimes report “must be run in a work tree” under the restricted context; elevated calls in the release worktree work.
- The .git directory is shared across worktrees. Avoid reset/clean/stash/rebase operations that could lose existing work.

Current release modified tracked files:

```
Assets/CyanPreview/App/CompanionPreferences.cs
Assets/CyanPreview/App/DesktopApp.cs
Assets/CyanPreview/App/DesktopPet.cs
Assets/CyanPreview/Editor/PreviewBuild.cs
Assets/CyanPreview/Editor/Tests/ReleasePanelChecks.cs
Assets/CyanPreview/Platform/WindowsTray.cs
Assets/CyanPreview/Presentation/SpriteMeshView.cs
Assets/CyanPreview/UI/PanelTheme.cs
Assets/CyanPreview/UI/PreviewApp.Multiple.cs
Assets/CyanPreview/UI/PreviewApp.ReleasePanel.cs
Assets/CyanPreview/UI/PreviewApp.cs
ProjectSettings/ProjectSettings.asset
docs/next-release-ui.md
docs/verification.md
```

Untracked source files (KEEP):

```
Assets/CyanPreview/UI/PreviewApp.Browser.cs + .meta
Assets/CyanPreview/UI/PreviewApp.PanelLayout.cs + .meta
Assets/CyanPreview/Editor/CyanBodyGeneration.cs + .meta
Assets/CyanPreview/Editor/Tests/CyanBodyGenerationChecks.cs + .meta
```

The CyanBodyGeneration work and corresponding verification notes arrived independently during this work. Preserve it; do not claim it as part of the UI changes. Recheck status before acting because the user/other agents may edit concurrently.

## 3. Current product and release

Windows Unity app, named Lizor; tray icon says Liz. Uses locally prepared Rain World reference data. Current required game version is 1.11.8. Do not bundle game assemblies, extracted sprites, local reference caches, or personal settings.

Current release supports Cyan and White, up to three independent pets, social attention, optional non-lethal fighting, per-pet settings, presets, cursor interactions, window attachment, climbing modes, and tray controls. White camouflage/tongue and Cyan propulsion already exist. Do not change simulation for this UI task.

Feeding remains DISABLED in release. Shared feeding-related internals still exist for development and other dependencies, but `DesktopApp.Feeding.cs` -> `BeginFeeding()` is intentionally a no-op and no Feed UI should be exposed. Do not remove shared dependencies blindly.

Latest local tester artifact:

`C:/Users/13945/stuff/code/RainworldMod/LizorRelease/Builds/Lizor-0.3.0-preview.1-win-x64.zip`

- Embedded build version: `0.3.0-preview.1`.
- Approximately 45.0 MiB ZIP / 82.1 MiB extracted; 181 files.
- SHA256: `2589b8b0e0ca9d48beb1f964ad52f28ec4e8f39f00047ac6903b6c4f4d4ed09a`.
- Adjacent `.zip.sha256` is an optional checksum, not the app. Windows Explorer hides the ZIP extension by default, which confused the user.
- Fresh Unity export, includes existing importer, licenses/notices, current package README and preview notes. Archive CRC and required entries verified; excluded game data/settings.
- Not published or pushed. Three users are testing it.
- Keep this artifact reproducible as the received tester build; use a new preview suffix for a new externally distributed fix, after agreement.

## 4. Implemented UI behavior (preserve semantics)

Dark charcoal/cyan theme. Two columns: left preview/editor, right settings or My pets/Presets drawers. Closing a drawer restores settings.

- The confusing top live-pet dropdown was removed entirely.
- Left heading is Preview while browsing, otherwise the selected live pet's name.
- Species picker expands into a bounded vertical scrolling list (future species support).
- Clicking a preset immediately previews it in a separate ReferenceBridge; no Load into preview confirmation.
- A separate Add button on each preset directly adds that preset.
- Add to My pets beneath a browsing preview adds custom species/ID/settings.
- My pets owns roster selection and the count, shows name/species/ID and Running/Paused/Stopped, and offers Add from presets / Add current preview / Browse new lizard.
- Add current preview appears only when browsing, not while editing an existing pet.
- Successful additions open My pets, select the new independent pet, and scroll toward the added row.
- Same appearance ID can be added repeatedly, each with a distinct application key.
- Start launches the configured roster. Adding while running is propagated through existing settings updates. Extra pets are SESSION-ONLY; saving presets is explicit. Do not accidentally implement roster persistence.
- Footer labels remain Pause/Resume, Start/Stop, Quit. User explicitly rejected “Pause all / Start all”.
- Save preset exposes Save as new / Update. Browsing or adding must not overwrite saved presets or startup selection.
- Global mute is independent of individual pet sound toggles and is an additive preference.
- Preview zoom was removed. The camera fits the chosen lizard with stable padding; it does not zoom with each animation frame. Render texture follows the panel aspect and fills its inner rectangle. Desktop size is independent.
- Selections default to overhead (`depth=0`). View-angle slider and Overhead reset remain.

Important framing fix: Rain World hides a sprite at x=-10000 without disabling it. `SpriteMeshView.VisibleBounds()` excludes that parked sprite (local x <= -9999), otherwise camera fit shrinks the actual pet to a speck. Preserve the regression for BOTH Cyan and White.

## 5. Code map and connections

Paths below are relative to `C:/Users/13945/stuff/code/RainworldMod/LizorRelease`. All PreviewApp partial files share namespace CyanPreview and class PreviewApp. Line numbers are a starting point; recheck after edits.

- `Assets/CyanPreview/UI/PreviewApp.cs`
  - `Start()` line 52: single-instance guard, migrations/preferences, window creation, cameras/reference/tray initialization.
  - line 68: `Screen.SetResolution(min(1120, screenWidth-24), min(840, screenHeight-80), Windowed)`.
  - `RefreshPreview()`: pose/draw ShownPreview, refresh SpriteMeshView, capture bounds once per selected bridge.
  - `Update()`: settings synchronization with desktop host; preview animation throttled to 30 FPS; pauses/hidden panel avoid preview work.
  - `OnGUI()` line 238: applies PanelTheme skin and calls DrawPanel.
  - `DrawSetup()` line 252: current nested setup card, game folder/Browse/detect/import and exposed prepared-reference controls.
  - `ImportReference()`: runs packaged Tools/CyanReferenceImporter.exe; creates local assets under persistentDataPath.
  - persistence and resource cleanup live here too; preserve disposal order.
- `UI/PreviewApp.PanelLayout.cs`
  - `DrawPanel()` line 8: top positions, two columns, drawers/footer, GUI scaling.
  - `DrawPreviewEditor()` line 61: preview rectangle, angle, ID/name, save/add.
  - `DrawSettings()`: per-pet settings, advanced details, sample call.
  - `DrawPetRoster()` line 166 and `DrawPetRow()`: roster/actions/status.
  - `DrawPresetDrawer()` line 193: filters, immediate preview and direct Add.
  - `DrawReleaseFooter()` line 227: fixed-height footer causing clipping risk.
- `UI/PreviewApp.Browser.cs`: browsing state, ShownPreview, DraftApplied, LoadPresetPreview (returns success), CanAddPreview, AddPresetToPets, SaveDraftPreset, FitPreview (line 84).
- `UI/PreviewApp.ReleasePanel.cs`: SelectedLivePet, SelectLivePet, ApplyLiveControls/ID, SaveLivePreset, ChooseDraftSpecies, AddDraftPet, SpeciesListHeight.
- `UI/PreviewApp.Multiple.cs`: primaryPresent, extraPets, DesktopConfiguration, RemoveActivePet. Roster entries become host settings; zero-roster shutdown uses a fallback message but UI blocks Start with no pets.
- `UI/PreviewApp.Presets.cs` and `App/PetPresets.cs`: existing preset store, migration/validation, startup selection. Be especially careful with compatibility.
- `UI/PanelTheme.cs`: shared cached GUIStyle/textures. Current label font14, button13, small text smaller. Do not allocate theme textures each frame.
- `Presentation/SpriteMeshView.cs`: shared rendering adapter; VisibleBounds line139. Avoid altering desktop rendering just to change UI.
- `RainWorld/ReferenceContext.cs` and `ReferenceBridge.cs`: one shared reference context, per-pet bridges; Unity/reflection operations on main thread. Preview must not mutate live simulation objects.
- `App/DesktopApp.cs`, `App/DesktopPet.cs`: host state and per-pet configuration. Configure(config, paused, muted) -> Audio.Enabled = config.sound && !paused && !muted.
- `Platform/WindowsTray.cs`: tray menu, reopening panel, global sound control.
- `Platform/SingleInstance.cs`: named Win32 mutex shared across versions.
- `App/GameInstallation.cs`: detection, normalization, setup validity/start blockers.
- `Editor/PreviewBuild.cs`: build version, window defaults, Windows build entry point, full Verify suite.
- `Editor/Tests/ReleasePanelChecks.cs`: focused UI-state and framing regressions.

Flow: GUI event -> PreviewApp selection/draft/roster -> DesktopConfiguration -> desktop host settings -> per-pet Configure/motion/audio. Rendering the editor preview uses a separate bridge and SpriteMeshView. Saved preset updates occur only through explicit save actions.

## 6. Tester feedback: UI is the immediate priority

User shared Chinese screenshots. Concrete feedback:

1. Too many nested boxes/borders; setup appears as “boxes inside boxes”.
2. Unnecessary small explanatory text; confusing disabled-looking controls and ambiguous visual hierarchy.
3. Crowded controls in some regions, huge purposeless blank areas elsewhere.
4. Small typography; poor outer margins when maximized, content stretches edge-to-edge.
5. Footer text is visibly clipped (start blocker and attribution), cannot be recovered by dragging.
6. Similar options are not clearly grouped.
7. Settings/options entry is not obvious. Tester mentioned a language option if available; language support is NOT currently agreed scope.
8. A divider looked draggable but was not. Tester suggested a resize cursor; do NOT show one without implementing resizing. Adjustable columns are not agreed yet.
9. Palette was praised; retain dark grey/cyan rather than another visual redesign.
10. Need visible app version, update notes, author/contact/feedback entry for nontechnical testers.

Known code contributors:

- DrawPanel uses `scale=min(1,Screen.width/900f)`: small windows shrink everything; larger windows keep tiny fonts while columns expand indefinitely.
- Width uses `(width-48)*.59f`, no max content width/centering.
- Footer reserves fixed 80 units while buttons, wrapped start blocker and attribution can exceed it.
- DrawSetup adds a Card inside the already bordered left area and displays the full pet shell before setup is useful.
- Theme Small/button fonts are too small for some displays; fixed heights need to account for wrapping/scaling.

## 7. Proposed next plan (discussed, NOT implemented)

Recommended order:

1. Fix clipping and responsive sizing. Center a maximum-width content area with consistent outer margins. Allocate footer height from actual content/wrapping instead of fixed assumptions. Test maximized and constrained laptop sizes and DPI scaling.
2. Separate first-time setup from the full pet-management shell. Simple game-folder/Browse, short detection/result text, one Prepare assets action, and progress/actionable errors. Hide irrelevant pet controls until ready. Put manual prepared-reference controls under Advanced, not primary setup.
3. Refine hierarchy/grouping: larger readable text, spacing/dividers instead of nested cards, restrained borders. Remove duplicate explanations, retain actionable failure/disabled-state explanations.
4. Add a visible Settings entry for app-wide options and installation management; keep per-pet behavior/size with selected pet.
5. Settings -> About Lizor: version from Application.version, concise What's new, Report a problem opening GitHub Issues, author/profile, Rain World attribution/licenses. Small readable version by title also proposed. Copy version info could include app/OS/display info without personal paths, but this is a proposal, not implemented.

Do not rewrite the UI framework or migrate to another UI stack merely to fix these problems. No automatic telemetry, feedback backend, language implementation, or isolated parallel-version mode has been authorized.

## 8. Other reports: don't confuse them with UI fixes

Sound: one tester said calls were very quiet. No intentional gain change was made, but global-mute routing WAS changed. Actual cause unconfirmed. Compare sample call with same species/ID and mixer volume after fully quitting each version. Do not arbitrarily boost all sounds.

Old/new version behavior: tester confirmed trying to launch 0.2.x while 0.3.0 was already running, even from separate folders. This is expected single-instance behavior, NOT evidence of overwritten ZIP folders. `SingleInstance` defaults to mutex `Local\ErraticPu1se.Lizor.Controller`; startup restores existing window and quits the new process. Fully Quit Lizor from tray before switching versions. Do not remove the guard: versions share settings. Isolated test mode was only discussed as a possible future option.

## 9. Preserve settings and local data

- Saved presets: `C:/Users/13945/AppData/LocalLow/ErraticPu1se/Lizor/saved-pets.v1.json`.
- Last verified SHA256: `69E15798E9EC38D8B378E378A546D37A2ABDDAE883DAD099FB4E804DB27C454E` (check new baseline; user may legitimately change it).
- Primary was Cyan “big fluffy tail”, ID3616, size1.5. White preset “experiment”, ID24556. Do not restore an older snapshot over user changes.
- PlayerPrefs registry: `HKCU:/Software/ErraticPu1se/Lizor`, includes CompanionPreferences.v1, ReferenceCache, LastId, etc.
- `muteAll` is additive/default false; preserve individual sound settings.
- local-data is ignored and may be a shared junction. Never delete or package it.
- For first-run testing, use isolated/temp settings or controlled test injection; don't clear the user's real registry/preset/cache to simulate a new user.

## 10. Verification and build workflow

Unity: `C:/Program Files/Unity/Hub/Editor/2020.3.45f1/Editor/Unity.exe`.
Python: `C:/Users/13945/AppData/Local/Programs/Python/Python313/python.exe` (use `-X utf8`).

Run with explicit release project path and log file:

```
Unity.exe -batchmode -quit -projectPath <release-project> -executeMethod CyanPreview.Editor.ReleasePanelChecks.Verify -logFile <focused-log>
Unity.exe -batchmode -quit -projectPath <release-project> -executeMethod CyanPreview.Editor.PreviewBuild.Verify -logFile <full-log>
Unity.exe -batchmode -quit -projectPath <release-project> -executeMethod CyanPreview.Editor.PreviewBuild.Windows -logFile <build-log>
```

Do NOT use -nographics for full Verify: shader coverage tests need graphics. A no-graphics run falsely failed the head-glow falloff test; rerunning with graphics passed.

Unity executable launch may return immediately with shell exit0 while a child editor is still running. Check the log completion and actual editor process before starting another editor. Unity Hub's `unity.exe serve` is unrelated. Don't kill it.

Before rebuilding, quit the preview through Quit Lizor (closing the window may only hide it in tray). Otherwise Unity reports “Failed to prepare target build directory”. Non-elevated Get-Process sometimes failed to see the running Lizor; elevated Get-CimInstance correctly showed it. Never assume absence from visible windows means stopped. Don't terminate unrelated Unity processes.

Current executable: `<release-project>/Builds/LizorWindows/Lizor.exe`.

Logs under `<release-project>/Builds/Checks/`:
- `preview-fit-tests-graphics.log`: full Verify passed before the final parked-sprite and roster refinements.
- `fit-fixed-tests.log`: targeted Cyan/White framing checks passed after parked-sprite fix.
- `roster-flow-tests.log`: latest targeted UI checks passed after roster changes.
- `roster-flow-build.log`, `roster-flow-player.log`: build passed, runtime log clean during UI inspection.
- `030-package-build-final.log`: versioned fresh Windows build passed.
- Failed attempt logs are retained too; don't mistake them for latest success.

Coverage includes isolated browsing, duplicate identity, cap, removal, explicit save/update, unchanged preset file, independent mute, preview aspect, no animation-driven texture realloc/zoom, overhead reset, parked sprites, direct preset add, invalid preset no-op, new entry selected and My pets shown.

Visual checks: Cyan and White fit/overhead and immediate preset preview verified; new My pets/preset Add controls visible. User took over during newest navigation smoke test; do not claim all live-add flows were manually exercised. First-run/maximized/DPI layout was NOT adequately tested and is the central gap now.

For next UI revision test: clean setup/no game, detected/invalid folder, import progress/failure, prepared state, empty roster/full roster, Cyan/White, long names/status/errors, windowed/maximized/narrow/short windows, 100/125/150/200% scaling where feasible. Check keyboard focus/tab access, scroll reachability and footer wrapping. Retest start/stop/add/remove with a running host when those paths change.

## 11. Packaging and tools caveats

`Tools/package.ps1` expects Builds/Importer and Builds/ImporterNotices; these are absent in this release worktree. Existing player Tools/CyanReferenceImporter.exe and ThirdPartyNotices were retained from the earlier tested bundle. Do not silently drop them.

Last package was created by local helper:
`C:/Users/13945/OneDrive/Documents/ChatGPT/rain world mod/package_030.py`.
It checks successful build log, writes package-only README/notes, validates required/forbidden entries, creates ZIP, tests CRC, and emits SHA256. It hardcodes the 0.3.0-preview.1 filename: do NOT rerun it blindly when making a later preview. Repository README was intentionally NOT rewritten for this local package. Other helper scripts in that cwd are one-shot edit scripts, not a reusable build pipeline; rerunning them may overwrite changes.

`docs/next-release-ui.md` summarizes current behavior but its last sentence still says next-release-local; actual build version is now 0.3.0-preview.1. Fix stale notes when working on release docs.

Computer use: use the current CUA tool APIs. When user input is detected, stop clicking and let them test. Reobserve state rather than fighting their input. Follow current completion-marker instructions when switching away from CUA. Prefer native Quit over forcibly killing app. Check returned tool docs after compaction/reset.

## 12. Reference images

Mockups folder: `C:/Users/13945/stuff/code/RainworldMod/liztemp/`:
- LIZOR desktop app with cyan lizard-1.png
- LIZOR presets with cyan lizard preview.png
- My pets drawer with cyan lizard.png

Tester screenshots (may be temporary; inspect before relying on availability):
`C:/Users/13945/AppData/Local/Temp/`
- codex-clipboard-16ee6eb2-02ee-4d3d-8bec-2601caad5e1d.png
- codex-clipboard-4a3d0a04-c3c2-4665-b10e-ed6359ec5af3.png
- codex-clipboard-8e06830a-7d00-43ab-aae4-afb41c5b3152.png
- codex-clipboard-70aee998-35b0-41a4-9a74-4ffd104ffc4a.png
- codex-clipboard-84680cc6-c7dd-4c1b-af44-3e3bf8bc78fe.png
- codex-clipboard-5c4c1f52-839e-44bb-8552-83e155802426.png (About/version feedback)
- codex-clipboard-865262d3-4c49-45e6-8147-65c16a9cca6a.png (sound/version report)

## Suggested first response from the next agent

Confirm you are in the dirty release worktree, summarize the UI priorities, and propose starting with first-time setup and responsive layout. Ask only for a meaningful design choice that remains unresolved. Do not start by rewriting pet AI, committing all files, clearing settings, or publishing the existing build.
