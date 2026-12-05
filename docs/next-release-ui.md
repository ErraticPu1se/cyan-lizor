# Next release panel (local review)

This release includes Cyan and White, up to three independently configured pets, social attention, and optional non-lethal fighting. Feeding remains disabled.

## Panel layout

The fixed two-column window keeps the animated appearance preview, view angle, appearance ID, name, and explicit preset saving on the left. The right side shows settings, My pets, or Presets; closing a drawer restores settings. Species selection opens a bounded vertical scroll list. The footer retains Pause/Resume, Start/Stop, and Quit.

Clicking a preset loads an isolated preview immediately; its separate Add button adds that preset directly. Add to My pets beneath a browsing preview adds a custom appearance. My pets owns selection and the pet count, shows Running/Paused/Stopped status, and offers Add from presets or Add current preview. Successful additions open My pets and highlight the new instance. The old top selection dropdown is removed. Saved presets change only through Save as new or Update preset. Duplicate appearance IDs remain independent instances. Extra pets remain session-only.

Preview selections default to overhead. The image fills its bordered panel and the camera frames the selected lizard automatically, with padding for animation. Framing stays fixed during animation and adapts to panel resizing. Desktop size remains independent. Global mute does not overwrite individual sound settings.

## Code map

- `UI/PreviewApp.PanelLayout.cs`: layout, settings, species list, and drawer controls.
- `UI/PreviewApp.Browser.cs`: isolated preset browsing, explicit saving, and automatic preview framing.
- `UI/PreviewApp.ReleasePanel.cs`: live selection and configuration.
- `Presentation/SpriteMeshView.cs`: visible sprite bounds used for preview framing.
- `Editor/Tests/ReleasePanelChecks.cs`: browsing isolation, cap, preset preservation, framing, overhead defaults, and mute checks.

The build uses next-release-local as a temporary version. These UI changes have not been committed or pushed.
