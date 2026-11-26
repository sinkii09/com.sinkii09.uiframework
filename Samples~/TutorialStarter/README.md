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

## Make it yours
- Assign a hand sprite (and bubble, skip sprites, a TMP font) in `TutorialConfig > Style`. The package ships no hand
  art, so without one a step with a hand shows only the pulse ring.
- Localize: register your own `ITutorialTextResolver` in your LifetimeScope; bubble texts and the skip label then
  pass through it as keys.
- In your game's EditMode tests, assert that
  `TutorialCatalogValidator.ValidateConfig(config, yourAnchorIds).Errors` is empty. The test asmdef must reference
  `Sinkii09.UIFramework.Editor.Tools`.
