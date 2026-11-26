# Tutorial Starter

A three-step first-time tutorial and a two-rung hint, ready to wire onto an existing UIRoot:

1. **welcome**: a centred message on a dimmed screen; tap anywhere.
2. **play**: dims everything except the Play button; only the hole is clickable, with a pulse and a tapping hand.
3. **drag**: no dim; a hand drags from the piece to the slot until the game signals `sample.piece-placed`.

The hint (`sample.level1`) shows "look for the slot with the same colour" on the first press, then points at the slot.

## Use it
1. Assign `TutorialConfig` to your `UIFrameworkConfig.Tutorial`. Its material is the package's `TutorialCutout.mat`.
2. Add a `TutorialAnchor` to three objects and set their ids: `sample.play` (a Button), `sample.piece`, `sample.slot`.
   World objects (sprites) work too; give their anchor a camera, or leave it empty for `Camera.main`.
3. Add `TutorialStarterDriver` to any scene object, optionally with a hint Button. Call its `OnPiecePlaced()`
   from your drag code.
4. Press Play. `Tools > UIFramework > Tutorial > Debug Window` shows the running step and can force-start,
   skip, reset progress or pretend a target is missing.

Progress is saved per device: once finished or skipped, the tutorial does not show again. Reset it from the debug window.

## Good to know
- **Setup:**
  - The scene needs a `UIFrameworkLifetimeScope`.
  - The UIRoot canvas must be Screen Space - Overlay, which is what the installer builds; otherwise the module logs one error and stays off.
  - Taps are read through the Input System, so Player Settings > Active Input Handling must be "Input System Package" or "Both".
- **No cutout material** in the config means an error in the log and no dim or blocking (the bubble and hand still show).
- **An anchor on an inactive object** is not found. Its step waits for its target timeout, then skips (or ends, per `OnTargetMissing`).
- **A target lost while its step is on screen** (scrolled away, dragged, covered) does not use the step up.
  - The step hides and waits up to `WatchdogSeconds`, counting the time it already spent looking for its target.
    Its signal or predicate still completes it during that time.
  - Then it goes back to the queue at that same step and shows again once the target is back.
  - A second loss of the same step in the same run skips it, or ends the tutorial (saved as done) when
    `OnTargetMissing` is End.
  - The sample's `drag` step points at the piece, so keep the piece raycastable while it is dragged, or point the step at the slot.
- **Blocking steps** let only taps on the target through.
  - A drop outside the hole, or an action elsewhere, cannot happen, and the validator warns about both.
  - Back during a blocking step skips the whole tutorial, as the skip button does.
- **Progress rules:**
  - `CommitPolicy` OnStart saves the tutorial as done when it starts, so a run that is interrupted never replays.
  - Raising a definition's `Version` restarts only runs in progress. Players who finished it do not see it again.
- **Hints** use up `MaxShows` only when a rung actually appears. `RequestHint` returns false while a tutorial or hint runs, past the cap, or for an unknown lesson; disable or grey your button on false.

## Make it yours
- Assign a hand sprite (and bubble, skip sprites, a TMP font) in `TutorialConfig > Style`. The package ships no hand
  art, so without one a step with a hand shows only the pulse ring.
- Localize: register your own `ITutorialTextResolver` in your LifetimeScope; bubble texts and the skip label then
  pass through it as keys.
- In your game's EditMode tests, assert that
  `TutorialCatalogValidator.ValidateConfig(config, yourAnchorIds).Errors` is empty. The test asmdef must reference
  `Sinkii09.UIFramework.Editor.Tools`.
