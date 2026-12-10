# Lizor 0.3.0 - Windows x64

Developed by Cris.

Extract the entire ZIP into a new folder and run Lizor.exe. Keep all included files together. Quit an older Lizor from its tray menu before updating. Saved presets and preferences are stored separately from the application folder.

An installed copy of Rain World v1.11.8 is required. The game does not need to be running. Select its installation and choose Prepare local game assets when prompted. Unity Hub and Python are not required for the packaged application.

## Your pets

- Choose Cyan, White, or Blue while browsing a new lizard. Apply an appearance ID, then add the preview to My pets.
- Add up to three pets, including separate pets with the same appearance ID. Extra pets are session-only; save presets to keep their appearances.
- Select a pet to adjust its size, roaming, climbing and sound. Start launches the roster; Pause freezes it; Stop removes it from the desktop without clearing the roster.
- In Presets, drag the horizontal species filter bar to reach each species.
- Closing the panel keeps Lizor in the tray. Use Quit to exit fully.

## Changes in 0.3.0

- Blue species support with its own movement, jaw timing, short tongue and original appearance-seeded personality.
- Encounters begin within a personality-adjusted distance of roughly five body lengths, excluding the tail. Yielding rivals retreat and encounters require cooldown and separation before restarting.
- Blue's fear builds from proximity and pursuit. Bravery and nervousness affect its response; escape routes retain safe targets and avoid moving toward the threat where possible.
- With Allow fighting enabled, Cyan has a small preference to hunt Blue. A successful capture can be carried into the den; the same Blue returns from the top of the screen ten simulated seconds after consumption. Pause freezes the timer, and disabling fighting cancels hunting and restores hidden prey.
- Reusable rendering buffers and one shared desktop-window scan per frame reduce work with multiple pets.
- Occasional normal calls can now occur during calm roaming and settling, as well as idle; happy responses retain their separate clip and cooldown.
- Updated English species filtering, developer credit, and settings controls. Fighting-test and licenses-and-attribution buttons are removed.

Manual food offering is not enabled in this release. Desktop encounters remain nonlethal. Long-duration behavior and the subjective feel of fear and pursuit still benefit from playtesting.

Report problems at https://github.com/ErraticPu1se/cyan-lizor/issues.

Lizor is an unofficial fan project. Rain World belongs to Videocult and Akupara Games. Game assemblies, graphics, sounds, and prepared reference caches are not included. Source license and dependency notices are included in the package.
