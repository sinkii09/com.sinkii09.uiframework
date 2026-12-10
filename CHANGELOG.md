# Changelog

## [Unreleased]

### Fixed
- `AudioService`: the resident-bank ready timeout no longer fires during a cold Editor boot whose first frames take
  seconds each, when the bank lands a frame later (#10). `AudioConfig.ReadyTimeoutSeconds` now counts frame time with
  each frame's share capped at `MaxTickDeltaSeconds`, instead of realtime. A bank that never lands still releases
  `ReadyAsync` with the error, and a late bank still registers. The hold now lasts the configured seconds or
  `ReadyTimeoutSeconds / MaxTickDeltaSeconds` frames, whichever is longer (at the defaults, 5 s or 50 frames, so it
  stretches only below 10 fps). The error text changed from "after 5 s; continuing" to "after 5 s of frame time;
  continuing"; a `LogAssert` matching the old text must be updated.

## [3.14.3] - 2026-12-05

Test-only release.

### Tests
- `JuiceFeedbackTests`: the mid-squash, timeScale-0 and punch/flash tests waited a fixed realtime delay that could end
  inside one long batch-mode frame, before DOTween stepped the new tween, so
  `Press_DisabledMidSquash_RestoresAuthoredScale` failed its precondition on every batch run. They now wait until the
  value moves (3 s timeout, fails on timeout) and assert the tween is still running (#8).

## [3.14.2] - 2026-12-05

View factory failure fixes.

### Fixed
- `UIViewFactory`: a failed view create no longer logs a spurious unobserved `[Exception]` later. The pending source's
  fault was read only by callers that joined the create, so with no joiner UniTask's GC finalizer reported it and
  failed whichever Unity test was running then. The factory now reads it once; joiners still get the original
  exception (`UIF-CORE-MVVM-01`).
- `UIViewFactory`: a cleanup failure after a failed create (view scope `Dispose`, loader `UnloadAsync`) no longer
  replaces the create's own exception; it is logged with `Debug.LogException` and the original is rethrown
  (`UIF-CORE-MVVM-01`).
- `UIViewFactory`: a cached view whose reset (`Cleanup`) threw left its type in flight forever, so every later create
  of that view hung. The reset now runs inside the create's `try` (`UIF-CORE-MVVM-02`).

## [3.14.1] - 2026-12-03

Autosave checkpoint fix.

### Fixed
- `AutoSaveScheduler.FlushAsync` threw `InvalidOperationException` ("Already continuation registered") when it found a
  write already in flight: Tick's failure logger and the flush both awaited a `.Preserve()`d task, which accepts one
  awaiter while pending. The in-flight write is now a `UniTaskCompletionSource` task. A "mark dirty, flush twice"
  checkpoint made during an autosave write now lands at once instead of one debounce later
  (`UIF-CORE-PERSISTENCE-01`, `-02`).

### Tests
- `UIFormatUtilsTimeAndBadgeTests` locks down `FormatTime`, `FormatTimeLong` and `FormatBadgeCount` (`UIF-UTILITIES-01`..`03`).

## [3.14.0] - 2026-11-28

Verification pipeline: property-based and sequence tests, and a verification map that keeps every Runtime folder's
invariants listed and tested.

### Added
- **`Sinkii09.UIFramework.Testing`** (new asmdef, Editor-only so it never ships in players and still resolves when the package is not in `testables`; no dependencies):
  `Gen` (int, float, bool, elements, lists, choose, zip, map, all shrinkable), `Property.ForAll` (generated cases,
  shrink to the minimal failing case, stable per-test seed, `UIF_PBT_SEED` to reproduce, `UIF_PBT_EXPLORE=1` to hunt),
  `StatefulProperty.Check` + `StatefulCommand` (random command sequences against a model, shrunk to the fewest steps,
  failure shows the steps that ran), `[Invariant("<ID>")]`, `VerificationMap` parser, `InvariantIndex`.
- **`Tests/Verification/verification-map.md`** + `VerificationMapArchitectureTests`: every Runtime folder with code has
  rows; covered rows have `[Invariant]` tests and marked tests have rows; pending debt comes only from
  `verification-baseline.txt` (frozen 2026-11-28: 29 folders) and new files in a pending folder each need a new row.
- `CellPoolConservationTests.RandomisedRentRecycleFlush_ConservesEveryCell` is the first covered invariant
  (`UIF-CONTROLS-COLLECTIONS-01`).

## [3.13.0] - 2026-11-26

First-time tutorials and on-request hints. Opt in by assigning `UIFrameworkConfig.Tutorial`; without it
`NullTutorialService` is registered and nothing is built.

### Added
- **`ITutorialService`**: one tutorial at a time from a priority queue, started by `Signal(id, key?)`, limited by
  `SetContext(...)` and by predicates the game registers by id (`RegisterPredicate`). `RequestHint(lessonId)` shows
  the next rung of a hint, up to its `MaxShows` (counted when a rung appears, not when it is requested). Also `IsCompleted`, `SkipActive`, `ResetProgress`, `Enabled`,
  `ReducedMotion`.
- **The player always has a way out.** A step whose target never shows up (or sits under a disabled layer raycaster,
  or is not interactable) tries its fallback target and then skips or ends. A watchdog shows the skip button after
  `WatchdogSeconds`, and a blocking step always shows it. A context or screen change sends the run back to its safe
  step. A target lost while its step is on screen (scrolled away, dragged) does not use the step up: it waits up to
  `WatchdogSeconds` and then goes back to the queue at that step, once per run. Every game callback (predicate,
  analytics, text resolver, store) is guarded, so a throw ends the step instead
  of stranding the overlay. Timeouts use unscaled time, so `timeScale = 0` does not freeze them.
- **Data in ScriptableObjects** (`TutorialCatalog`, `TutorialDefinition`, `HintDefinition`): plain serializable
  steps, IL2CPP-safe. Each step can combine a dim, a coach-mark bubble, a ghost hand (tap or drag path) and a pulse,
  and is completed by a signal, a predicate, a tap or a timer.
- **Overlay**: its own root canvas (sorting order 285: above toasts, below the curtain and debug), a rounded-hole
  cutout shader (`TutorialCutout.mat`, referenced from `TutorialConfig`) and a hole that passes clicks only inside the
  target while a step blocks. UI `RectTransform` and world `Renderer`/`Collider2D` targets are tagged with
  `TutorialAnchor`.
- **Progress per device** (PlayerPrefs; `ITutorialProgressStore` to replace it): completed ids, the active run's
  safe step, hint counts. `CommitPolicy` OnEnd (default) or OnStart. Progress is saved at each safe step and on app
  pause or page hide. A changed definition `Version` restarts that tutorial from its first step.
- **Framework hooks**: during a blocking step Back skips the tutorial and toasts wait (`INotificationSuspender`).
  Seams for analytics (`ITutorialAnalytics`, `LogTutorialAnalytics`) and localization (`ITutorialTextResolver`).
- **Editor tools**: `TutorialCatalogValidator.Validate` / `ValidateConfig` for a game's EditMode test (it also warns
  about blocking steps that need more than a tap on the target: a drag, a signal, a predicate), and
  `Tools > UIFramework > Tutorial` (Validate Selected Catalog, Debug Window: force start at a step, skip, reset
  progress, simulate a missing target, reduced motion).
- The **Tutorial Starter** sample.

### Fixed
- **`BackButtonRouter` could not be injected.** `RegisterEntryPoint` mapped only its `IInitializable`/`IDisposable`
  interfaces, so `[Inject] BackButtonRouter` failed to resolve. It is now also registered `AsSelf()`.
  `IBackButtonRouter` is still not implemented or registered.

### Known limitations
- No hand art ships with the package. Without `TutorialConfig.Style.HandSprite`, a step with a hand shows only the
  pulse ring.
- The module needs a UIRoot canvas in Screen Space Overlay, which is what the installer builds. Otherwise it logs
  one error and stays off.
- Not yet checked on a device: the Android hardware back button, and whether WebGL progress survives a tab closed
  right after a step. Tests cover the back routing. The store calls `PlayerPrefs.Save()` after every write, which on
  WebGL flushes to IndexedDB.
- A run resumed after a lost target checks only that its target is back, not the rest of the game state.
- A queued run whose target never comes back stays queued and probes for it each frame.

## [3.12.0] - 2026-10-31

UI audio. Opt in by assigning `UIFrameworkConfig.Audio`; without it `NullAudioService` is registered and
nothing changes.

### Added
- **`IAudioService`**: a pure C# engine behind an AudioSource pool. Per-event, per-group and global
  voice limits, reserved voices, steal policies, cooldowns, start delays, an equal-power music
  crossfade, ducking, and 0 B per `Play`. Ref-counted `SoundBank` loading through `IAssetLoader`.
  Pause by reason (hidden, paused, unfocused). A WebGL audio-context gate that drops SFX until the
  first gesture and queues music. Device-wide Music/Sfx toggles in `AudioPreferences`.
- **`AppLifecycleSignals.OnVisibleAsObservable`**: fires when the page becomes visible again on WebGL.
- **`UIButtonSound`** (Default | Custom | Silent): plays the theme's ButtonClick/Toggle cue, or a
  custom one. It resolves the service through its parent view, so rows spawned at runtime work. A
  toggle whose value is set from code stays silent.
- **Navigator cues**: a push plays the view's show cue and a pop its hide cue. The default is the
  theme's PopupShow/PopupHide on the Popup layer and silent elsewhere. Each view can override this
  (`_showSound`/`_hideSound`: Default, None or Custom). Stack clears and views pushed by a state's
  `OnEnterAsync` stay silent.
- **`UISoundTheme`**, assigned to `AudioConfig.Theme` and exposed as `IAudioService.Theme`.
- **`SoundRef`**: an inspector picker of event paths.
- **Editor tools:**
  - `SoundValidator.Validate(root)`, for a game's EditMode test;
  - per-game `SoundIds.g.cs` codegen (`SoundIdsCodegenSettings`, `Tools > UIFramework > Audio`);
  - a SoundEvent context menu **Rename Path…** that rewrites every `SoundRef`;
  - **Sound Events From Selected Clips**.
- The **Audio UI Starter** sample.

### Changed
- `UINavigator` takes an optional trailing `IAudioService`. `UIViewBase` gets it through a second
  `[Inject]` method. **A hand-built VContainer container that injects views or the navigator must
  register `IAudioService`**, for example `NullAudioService`. `UIFrameworkLifetimeScope` already does.
- The Resource Counter quick-create adds a `UIButtonSound`.

### Known limitations
- A popup pushed inside a state's `OnEnterAsync` plays no show cue (state changes are silent).
- A push declined at max navigation depth has already played its show cue.
- The validator scans prefabs, not scenes.

## [3.11.0] - 2026-10-26

Idle-game numbers, WebGL saves that survive closing the tab, and a portrait column on wide screens.
All additive: existing int/long, save and UIRoot behaviour is unchanged unless you opt in.

### Added
- **`UIFormatUtils.FormatIdle(double)`** — "999", "1.23K", "45.6M", "789T", then "1.00aa" (1e15),
  "ab" … "zz". Three significant digits, truncated so a value never shows the next tier early
  (999,999 is "999K"). Tolerant of decimal noise (1150 prints "1.15K", not "1.14K"). NaN prints "0"
  and logs once; infinity prints "∞".
- **`ResourceCounter.SetAmount(double)` / `SetValues(double, double)`** — idle-formatted readouts. The
  int `Current`/`Max` text is unchanged, and setting either switches back to it.
- **`RollingNumberLabel.SetValue(double)`**, `ValueDouble`, `DisplayedValueDouble` — rolls in idle
  notation, with a duration based on the relative change. `int`/`long` arguments still use the long
  overload. Switching overloads snaps instead of rolling.
- **WebGL save on page hide** — `AppLifecycleSignals.OnHiddenAsObservable` fires synchronously inside
  the browser's `visibilitychange` (hidden) / `pagehide` event; `AutoSaveScheduler` runs its
  synchronous flush there, as it does on app pause.
- **WebGL storage flush** — every successful save or delete requests an `FS.syncfs` to IndexedDB
  (coalesced, never awaited), and the page-hide path forces one. A sync whose callback never returns
  (tab frozen, bfcache) is written off when the page is shown again. A completed save is now handed to
  IndexedDB rather than left in memory. Hosts should turn `autoSyncPersistentDataPath` off.
- **`UIRootSetup._maxAspect`** + `IsLetterboxed` — on screens wider than the cap (e.g. 0.5625 = 9:16)
  the UI becomes a centred column inside the safe area; a `ScaleWithScreenSize` scaler matches height
  while capped. 0 (default) = off.
- **SafeArea panel** — the installer now builds `UIRoot → SafeArea → layers` with `UIRootSetup`
  wired. **Existing projects: run `Tools > UIFramework > Upgrade UIRoot Layers`** to move their
  layers under a `SafeArea` panel (idempotent; refuses hierarchies it does not recognise).

### Fixed
- `UIRootSetup` was never injected unless listed in `autoInjectGameObjects`, so adding it threw a
  NullReferenceException in `Start`. The scope now injects it.
- UIRoots built by the installer ignored device notches (no safe-area panel existed).

### Known limitations
- The world camera is not letterboxed; the framework draws no side bars.
- Following a browser resize needs a `SafeAreaProvider` on the UIRoot.
- No save can survive a hard browser kill before IndexedDB commits its transaction.

## [3.10.0] - 2026-10-24

A short effect wherever the player clicks or taps, drawn above the UI. Set up in one click.

### Added
- **`TapEffectSpawner`** (Juice). Put it on a UI object under a Canvas and assign an effect (a prefab,
  or an inactive child used as a template). Every mouse-left press, primary touch, or pen tip shows the
  effect at the pointer. It listens with one `InputAction` on `<Pointer>/press`, so it never blocks or
  consumes a click. Effects come from a small ring (`_maxEffects`, default 8); a burst past it restarts
  the oldest. `Play(Vector2 screenPosition)` lets game code show one too.
  - **Restart contract:** the spawner switches the effect off and on again. Anything that plays on
    enable works: `TapRipple`, a ParticleSystem with Play On Awake (set Stop Action = Disable), an
    Animator. The effect should switch itself off when it ends.
  - Missing Canvas, missing effect, or an **active** scene template logs an error in `Start` instead of
    failing silently (an active template plays its own ripple once and every copy inherits its end scale).
- **`TapRipple`** — the ready-made look: grows from 0.3× to 1× while fading a CanvasGroup out
  (0.35 s, unscaled time, so it plays in a pause menu), then switches itself off.
- **`GameObject > UI > UIFramework > Tap Effect`** — creates a root overlay canvas (sorting order 500,
  above every UIRoot layer, no GraphicRaycaster) with a wired `Ripple` template using Unity's
  built-in circle sprite. No package art.

### Known limitations
- Primary pointer only (no effect per finger).
- If a parent is disabled mid-ripple, that ripple replays once when the parent comes back.
- Two spawners in loaded scenes show two effects per tap.
- With Input System update mode = FixedUpdate, no input is processed while `timeScale = 0`, so no ripples.
- Screen Space Overlay / Camera canvases only.

## [3.9.1] - 2026-10-19

Resident views saved inactive now show on their first show. No API change.

### Fixed
- **A resident view saved inactive switched itself off inside its own first show.**
  `TransitionOverlayView`, `NotificationHostView` and `TooltipViewBase` deactivate themselves in `Awake`
  so a view saved active never flashes on the first frame. A view saved inactive has not woken yet, so
  its `Awake` ran inside the very `SetActive(true)` that was showing it and turned it straight back off.
  Nothing was logged. The symptoms:
  - Overlay: the first transition of every session showed no curtain.
  - Notification host: the first toasts were bound on an inactive host and never drawn.
  - Tooltip: the first tooltip was bound and positioned while inactive, so its layout size was stale.

  Every framework path that activates a view to show it now goes through one internal method
  (`UIViewBase.ActivateForShow`). The pre-hide is skipped when `Awake` runs inside that call. The
  callers that own alpha now write it after activating, because a view that has never woken has no
  cached `CanvasGroup` yet. Saving these views active or inactive both work now.
- **The boot rejection error now names its likely cause.** When `StartAsync`'s `BootState` transition is
  `Rejected`, the error now says that something navigated before `StartAsync` (typically a raw
  `ShowAsync` from an `IInitializable` bootstrap). It also says to enter the first state with
  `EnqueueStateChange<T>()`, which waits for boot. The `BootState` comment says the same. The message
  prefix is unchanged.

## [3.9.0] - 2026-10-19

Two presentation pieces graduate from a game into the framework: a diagonal tile-wipe transition for
full-screen curtains, and a component that plays one Animator state on demand. Additive only — nothing
existing changed.

### Added
- **`PatternWipeTransition`** (`Create > UIFramework > Transitions > Pattern Wipe`) — a `UITransition`
  that drives a `PatternWipeSurface` under the view. `Mode.Cover` (use as Show): tiles grow on a
  diagonal sweep until the screen is hidden. `Mode.Reveal` (use as Hide): they shrink away on the same
  sweep. The start pose is written when the tween is created, so the previous run never shows for a
  frame. `RestoreOnCancel` restores the covered pose `(cover 1, reveal 0)` in both modes, because the
  animator puts alpha back to 1 after a cancelled show or hide. With no surface under the view it logs
  an error and returns an empty `Sequence`. Built for `TransitionOverlayView`.
- **`PatternWipeSurface`** — goes on the full-screen curtain `Image`. It owns a per-instance copy of
  the wipe material (the shared asset is never written) and exposes `SetPose(cover, reveal)`. A wrong
  material is reported once; a packed or cropped sprite or Preserve Aspect gets a warning, because the
  mesh UV must span the screen.
- **Shader `UIFramework/UI/Pattern Wipe`** (uGUI, any render pipeline): the Image's sprite × colour
  is the curtain; `_PatternTex`, `_PatternReverse`, `_Rows`, `_GridRotation`, `_Angle`, `_Spread` and
  `_Softness` shape the wipe. Pattern-Diamond is the Editor default for newly created materials (not a
  runtime fallback). Stencil and `RectMask2D` clipping work as in UI/Default.
- **5 pattern textures** (Diamond, Dot, Square, Star, Stripe) from mob-sakai's Coffee.UIEffect, under
  its MIT licence, which ships beside them (`UIEffect-LICENSE.txt`). They are imported uncompressed with
  no mipmaps; the BC4 originals produce blocky edges.
- **`OneShotAnimator`** (`Runtime/Juice`) — plays one Animator state once and keeps the Animator **off**
  at rest. An enabled Animator rewrites its bound properties every frame, which on UI dirties the
  graphic. API: `Play()`, `Play(string state)`, `PlayAsync(CancellationToken)`, `Complete()` (snap to
  the end pose: a "skip") and `IsPlaying`. Serialized: `_state` (default `"Play"`), `_layer`,
  `_playOnEnable` and `_unscaledTime` (default on). How a run ends:
  - It ends when the state reaches normalizedTime 1, the Animator moves to another state, or other
    code disables the Animator. A looping state stops after its first cycle.
  - A disable mid-run comes back on the end pose rather than frozen half-way.
  - `Play` while the object is inactive or disabled plays as soon as it is enabled.
  - Awake forces `cullingMode = AlwaysAnimate`.
  - `PlayAsync` completes when its run ends for any reason: finished, restarted, disabled, `Complete`,
    or destroyed. That includes an object destroyed without ever being active. Cancelling the token
    abandons only the wait; the animation keeps playing.
  - A missing controller, layer or state is reported once per instance, and the Animator stays off.
- **Sample "Shine Reveal"** — a diagonal shine sweep and flash, authored as an AnimationClip on Coffee
  `UIEffect` fields and played by `OneShotAnimator`. **Requires Coffee.UIEffect.** Unlike the code-only
  Recycler View List sample, it ships its `.meta` files, because the scene, prefab, controller and clip
  link to each other by GUID.

### Migration (projects that had local copies)
- TheEnd's `PatternWipe.*` and `ShineReveal.ShineRevealPlayer` became `Sinkii09.UIFramework.*`. The
  package files carry the same GUIDs (`ShineRevealPlayer.cs`'s GUID now belongs to
  `OneShotAnimator.cs`), so existing scenes, prefabs, materials and transition assets keep their
  references.
- Delete the local copies **before** the package resolves. Two assets with one GUID make Unity mint a
  new GUID for one of them, and its references break silently.
- Serialized field names are unchanged (`_mode`, `_playOnEnable`).

## [3.8.0] - 2026-10-18

A prefetch hook for `RecyclerView`: the consumer learns which indices are about to be bound, so it
can warm its own cache before a cell needs the data. Off by default — existing views are unchanged.

### Added
- **`RecyclerView.SetPrefetchHandler(onPrefetch, onCancelPrefetch = null)`** — both callbacks take
  `(firstIndex, count)`, an ascending run. `onPrefetch` announces the items within
  `PrefetchDistance` beyond the realized window, on the side the window last moved; `onCancelPrefetch`
  withdraws announced items that are no longer wanted (the list reversed, jumped, or the band shrank).
  Every announced index ends in exactly one of two ways: the cell provider is called for it (the bind
  takes the hint over and the view never cancels it afterwards — even if the provider throws), or it
  is cancelled. Only newly entered indices are announced; at rest there are no calls. Grids announce
  whole rows. Callbacks run inside the busy guard (a mutating call from one is refused) and are
  caught and logged — a hint never breaks the list. `null` turns prefetch off and cancels what is
  outstanding; calling it again re-announces. Callable before `Awake`; destroying the view cancels.
- **`RecyclerViewSettings.PrefetchDistance`** (serialized, `[Min(0)]`, default `0` = off; offset-space
  units measured from the realized window, which already reaches `CreateDistance` past the viewport).
  `Validate()` rejects negative and non-finite values. Read-only `RecyclerView.PrefetchDistance`.
- **`RecyclerView.ScrollVelocity`** — signed scroll speed in offset-space units/s, positive toward
  later items in every `ScrollDirection`. It is the ScrollRect's own velocity: `0` with inertia off,
  for mouse-wheel steps and programmatic jumps; `0` before initialization and after destruction. Use
  it to hold off loads during a hard fling.
### Changed
- **Inspector: the RecyclerView `Settings` block is grouped** under headers that carry the unit and
  the rule — `Cells · px`, `Grid · 1 = plain list`, `Cell window · px past viewport · Recycle > Create`,
  `Pool`, `Prefetch · px · 0 = off`. `Create Distance` now sits above `Recycle Distance` (serialized
  by name; existing assets keep their values).
- `RecyclerViewSettings` tooltips rewritten to say what each value controls, its unit and the visible
  effect of raising it; the design rationale they used to carry moved into code comments. An EditMode
  test fails if a serialized setting has no tooltip.

### Notes
- `SetItemCount`, `SetCellProvider` and `RefreshAll` cancel every outstanding hint and the next pump
  re-announces (the data behind an index may have changed). Layout changes (`SetCrossAxisCount`,
  `SetItemSizeProvider`, `RefreshSizes`) do not reset — the diff cancels only what leaves the band.
- Direction is read from the window's own movement, so it inherits the create/recycle hysteresis
  instead of flipping on scroll jitter. At the list's ends it is decided outright.
- A disabled view keeps its outstanding hints until it is re-enabled or destroyed.

## [3.7.0] - 2026-10-18

RecyclerView hardening, and first-class support for cells whose content loads asynchronously.

### Added
- **`RecyclerCell.BindCancellationToken`** — cancelled the moment the cell stops representing its
  item: scrolled out, re-bound by `RefreshIndex` / `RefreshAll` / `SetItemCount`, or the view is
  destroyed. Pass it to async work started in Bind (a sprite, an avatar) and drop a result whose
  token was cancelled — that closes the "load finished after the cell moved on" race. Created on
  first read, one per bind; cells that never read it allocate nothing. Already cancelled outside a
  bind and inside `OnRecycled`. Main thread only.
- `RecyclerCell` documents the async recipe: reset visuals synchronously in Bind (a cell re-rented in
  the same frame is still on screen with the previous picture), load with the token, check a
  synchronous cache first, never verify a late result by `Index`.
- `ScrollToIndex` called before initialization, or while the list is empty, is kept and applied once
  it can be; a later request replaces it.

### Fixed
- **A provider that threw after `RentCell` leaked an active cell** — left on screen at a stale
  position, tracked by nothing. From `Update` it repeated every frame: the pool drained, then one
  `Instantiate` per frame. The rented cell is now handed back. Likewise `RentCell<T>` for a prefab that
  is not a `T` (now checked against the prefab, before renting) and a provider returning a different
  cell than the one it rented (now refused).
- **Re-entrancy holes.** `RefreshIndex` ran the provider unguarded, every mutating method ran
  `OnRecycled` unguarded, and `ForEachShownCell` switched the pump's guard off when called from inside
  a provider. One busy guard now covers every consumer callback; a mutating call from any of them is
  refused with an error, as calls from the pump already were.
- **`OnRecycled` throwing** aborted the recycle, leaving a ghost cell and a half-finished bulk
  release. It is now logged and the cell is pooled regardless.
- **A failing `RefreshIndex`** left a permanent hole in the middle of the window (the window only
  grows at its ends) — and a ghost when the provider had re-rented the old cell. The tail from the
  failed slot is released; the next pump regrows it.
- **A throw mid-pump** (e.g. during a reseed) left every staged cell active at its old position. The
  pump now always flushes.
- **`SetItemCount` with a throwing size provider** changed the count but not the layout table, so
  every later pump indexed past the table. Count and table are adopted together, only on success.
- **Calls before `Awake`** (a list inside a still-inactive panel): `SetItemCount` left the content
  rect at its authored size for good, `ScrollToIndex` / `SetItemCount(resetPosition: true)` threw.
  **Calls after destruction** (an awaited load finishing late) threw; they are now ignored.
- **`SetCellProvider` on a live view** left cells bound by the previous provider on screen until they
  scrolled out; they are re-bound.
- **Fast flings rendered an empty leading edge.** The window was computed in `Update`, but ScrollRect
  moves the content in its `LateUpdate`, so each frame rendered a window built for the previous
  position; once a frame travelled further than `CreateDistance` (a hard fling on a 30 fps device,
  any frame hitch) the edge was blank. The view now also pumps from `ScrollRect.onValueChanged`.
- Cell prefab slots are validated at initialization: an empty slot or a prefab without a
  `RectTransform` throws there, not at the first bind that happens to reach it.

### Changed
- `OnRecycled` exceptions no longer reach the caller of the mutating method; they are logged.
  `OnRecycled` must be idempotent — a provider failing inside `RefreshIndex` can recycle the same cell
  twice with no bind in between.
- Mutating calls from `OnRecycled`, from a `RefreshIndex` provider, or after `ForEachShownCell` inside
  a provider are refused (error logged) instead of executed.
- `SetCellProvider` re-binds the cells on screen.
- `RecyclerCell.Index` is valid inside the provider and the cell's Bind (it was -1 until the provider
  returned).
- The size provider runs while `ItemCount` still reports the previous count; take the range from
  your own data.
- The content rect is sized at initialization (0 for an empty list) rather than keeping its authored
  size until the first `SetItemCount`.
- While scrolling the view pumps up to twice per frame. Calling `onValueChanged.RemoveAllListeners()`
  on its ScrollRect removes the view's own listener and brings the fling gap back.
- Internal: `RecyclerView.Guard.cs` (busy guard) and `RecyclerView.Scroll.cs` (scrolling + parked
  request) split out. Five new PlayMode suites (exception safety, re-entrancy, lifetime, bind token,
  scroll timing).

### Known limitations
- Every refresh (`SetItemCount`, `RefreshAll`, `RefreshSizes`) still recycles and re-binds every
  visible cell, and cells may land on different indices — async content needs a synchronous cache to
  avoid a placeholder flash on refresh.

## [3.6.0] - 2026-10-17

### Added
- **`UIViewBase.PlayOwnedAsync(Tween, ct)`** — the recommended way to play custom choreography in
  `OnShowAsync`/`OnHideAsync`. Links the tween to the view, targets it at the view (a `DOKill` on a
  child or root transform cannot cancel it), runs unscaled, cancels on `ct` or view destruction, and
  returns immediately for an already-dead tween instead of hanging. Replaces any `OnComplete`/`OnKill`
  already set on the tween.
- **`UIViewBase.AcceptsInput`** (protected virtual, default `true`) — views that must never take
  raycasts return `false`; the framework keeps them non-blocking from `Awake` and on every
  Show/Hide exit. `TooltipViewBase` and `NotificationHostView` override it (sealed).
- Dev-build warning when a tooltip uses a `SlideTransition` (directly or inside a `SequenceTransition`).

### Fixed
- **Scale/Slide show transitions played invisible after any hide.** The hide left alpha at 0 and
  neither transition touches alpha, so the view animated unseen and popped in at the end.
  `DOTweenUIAnimator` now sets alpha to 1 before building the show tween.
- **A `DOKill` on a view root cancelled its show.** Bare `DOScale`/`DOAnchorPos` transition tweens
  targeted the root transform, so `PunchFeedback`/`PressScaleFeedback` (or any `DOKill(transform)`)
  killed them and the view was hidden as if cancelled. Transition tweens now `SetTarget(view)`.
- **A cancelled hide re-enabled input.** `interactable`/`blocksRaycasts` now stay false; the view is
  deactivated anyway and the next show unlocks input after `OnShowAsync`.
- **`TabIndicator` froze in pause menus.** Now unscaled time, and linked to the indicator object.

### Changed
- **Custom `UITransition` show tweens must set their own start alpha** (e.g. `DOFade(1, d).From(0)`).
  A show tween that fades to 1 without `From` used to inherit the 0 a hide left behind; it now starts
  at 1 and appears instantly. All built-in transitions already do this.
- Juice components on a `UIViewBase` root now log a warning: transitions own a view root's scale.
- Internal de-duplication, no behaviour change: `DOTweenUIAnimator` show/hide share one path;
  `TooltipViewBase`/`NotificationHostView` no longer override `ShowAsync`/`HideAsync`; juice
  kill-and-restore lives in `JuiceScale.KillAndRestore`; scale transitions share `ResetScale`.
- The runtime test assembly now references `DOTween.dll`.

### Known limitations
- `SequenceTransition` of `[Scale, Fade]`: the Fade leg's `From(0)` applies when the sequence is
  built, so the Scale leg still plays at alpha 0. Use `ZoomOutFadeTransition` or `PopTransition`.
- `SlideTransition` assumes the view root is authored at `anchoredPosition` 0, and is not supported on
  tooltips (`TooltipPositioner` owns their position).

## [3.5.0] - 2026-10-15

### Added
- **Juice building blocks** (`Runtime/Juice/`) — additive, no existing API changed.
  - `PressScaleFeedback` — squash on pointer-down, `OutBack` spring on release. Tracks pointer IDs
    (hover-exit without a press is a no-op; multitouch holds until the last finger lifts), ignores
    non-interactable `Selectable`s, unscaled time so it answers in a `timeScale = 0` pause menu.
  - `PunchFeedback` — `PunchScale`, `Squash`, `Flash(Color)`. Scale and colour are independent
    kill-and-restore channels, so a flash never cuts a punch. Base colour captured when idle, at
    flash start, so game recolours survive. Safe to call before `Awake`.
  - `RollingNumberLabel` — a TMP number that rolls to its new value. Rolls from the displayed value
    (interrupt-safe), interpolates a 0..1 progress in `double` (exact above 2^24, where a float
    tween lands on the wrong number), instant for the first value and while inactive. Must be the
    label's only writer.
  - `JuiceSequences` — `PreparePopIn` / `PlayStaggerPopInAsync(owner, items, ct)` / `RestorePopIn`.
    Returns `UniTask`, not a raw `Sequence`: links and awaits internally, restores on cancel.
- **`PopTransition`** — `UITransition` with an `OutBack` overshoot pop + fade in, and a shorter
  shrink + fade out. Fades alpha itself (the animator only snaps alpha after the tween).

### Design rules shipped with it
- Every component restores to a **captured** base, never `Vector3.one`/a literal, and restores in
  `OnDisable` (`SetLink` kills on destroy, not on disable).
- **One scale driver per transform.** Base-scale capture refuses near-zero and warns — the usual
  cause is a pop-in or transition scaling the same object.

## [3.4.0] - 2026-09-20

### Added
- **Multi-column grids in `RecyclerView`** — `SetCrossAxisCount(n)`, or `Cross Axis Count` on the
  settings block. `1` is the default and a view left there behaves exactly as it did before: the
  single-column path takes the identical calls with the identical arguments, a branch rather than a
  generalisation.

  The API does not otherwise change. Cells stay **1:1 with item indices**, the provider contract is
  untouched, and `ShownIndices` is still one contiguous ascending run — a grid is the same list
  folded, with item `i` at row `i / n`, column `i % n`.

  Built as **flat index + derived column**, not as rows-as-the-recycled-unit. Row-grouping is the
  usual way to bolt a grid onto a 1-D scroller, and it would have broken five public contracts at
  once — `RentCell`'s one-cell-per-bind rule, `cell.Index`, `CellPool.Recycle`, `ShownIndices` and
  `RefreshIndex` — while making a runtime column change a full re-bucketing rather than a relayout.
  `GridOffsets` therefore **wraps** a table built over rows, owning nothing but the index
  arithmetic, so every offset, size and binary search is code that was already proven.

  Columns are **fractional anchors**, not widths: there is no viewport-resize hook in this control,
  so anchors let a width change re-lay the columns out with no code at all. `CrossSpacing` insets
  each cell — a full gap between columns, half of one outside the first and last.

  With a size provider installed, a row's height is the **tallest item in that row**. The provider
  stays per-item in both modes, so a caller never has to know whether the view is currently a grid;
  at one column it is passed through untouched rather than wrapped.

### Fixed
- **`RecycleWindow.MaxIterationsFor` now counts cells, not strides.** A stride is one row while the
  pump realises one cell per iteration, so a grid's budget was short by exactly the column count and
  the pump logged an error and abandoned the tick, taking several frames and an error apiece to fill
  a window it should have filled in one. The new `itemsPerStride` argument comes from the offset
  table rather than the caller, because the table is what knows the packing. The four-argument
  overload remains and is the `itemsPerStride: 1` case.
- **The trailing row is realised in full.** Every item in a row shares one offset, so the create band
  was satisfied by that row's first cell and the rest of the row was never created. Invisible at the
  default create distance, where the stranded row sits below the viewport — on screen as soon as
  `CreateDistance < CellSize`.
- **`IItemOffsets.IndexAt` is documented as the FIRST index of its stride**, not the greatest index
  at or before the offset. The two coincide for a list and differ in a grid, where the greatest is
  the row's *last* item; reseeding from there would strand the rest of the row, because the pump only
  grows its window outward from the anchor.


## [3.3.0] - 2026-09-20

The data foundation: nothing in a consuming game could survive being backgrounded, a damaged save
crashed at boot, and reward toasts rendered underneath the overlay that raised them. Also the loader
could not express "load this asset", which blocks content packs.

Additive throughout. No member was added to any existing public interface, `LoadAsync` keeps its
exact contract and exception types, and no external implementation breaks — every new capability is a
separate interface, because a service that cannot do the thing should not implement it.

### Added
- **`IAssetLoader`** — loads an asset by itself (ScriptableObject, Sprite, TextAsset, AudioClip).
  `IUILoader` is a *prefab* loader: its `where T : Component` constraint makes anything else
  inexpressible, which is not a missing feature but the wrong type. Both loaders implement both
  interfaces and register as **one instance**, because an Addressables key owns exactly one handle and
  two loader objects would keep two ref-count ledgers for it.
  The method is `LoadAssetAsync` rather than an overload: generic constraints are not part of a
  method signature in C#, so the same name on both interfaces is CS0111 on any class implementing both.
- **Autosave.** `AppLifecycleSignals` (a sealed component the root scope adds to its own GameObject)
  plus `IAutoSaveScheduler`, which coalesces marks into one write — `ISaveService` rewrites the whole
  JSON payload per save, so marking on every field change would rewrite the player's entire progress
  per field. Debounce plus a max-latency cap, both on `UIFrameworkConfig`; `0` disables it entirely
  and registers nothing, so resolving the scheduler then fails loudly.
- **`ISynchronousSaveService` / `ISynchronousStorageBackend`** — the pause flush.
  `OnApplicationPause` cannot be awaited and the player loop stops when it returns, so the async path
  is unusable there: `SaveAsync` awaits a per-key semaphore whose holder resumes on that loop, and
  blocking the main thread for it deadlocks the app on the way out. `TrySaveSync` probes the gate with
  a **zero timeout and never waits**.
- **`SaveRecoveryCoordinator` + `ISaveRecoveryPrompt`** — a damaged save can now offer the player a
  choice instead of crashing at boot. Corruption is recognised by an **allow-list** of
  `JsonException`; everything else propagates untouched, because `JsonSaveService` awaits
  `ReadAsync` outside its try block and a momentarily locked file arrives here as a raw `IOException`.
  Answering "start fresh" to that would delete an intact save and its backup.
- **`SaveRecoveryNotifier`** — `OnSaveRecoveredAsObservable` has existed since the backup system
  shipped with nothing subscribed, so a successful recovery was silent and read to players as
  unexplained lost progress. Now it raises a toast. Consumes the new `ISaveRecoveryEvents`, so it
  follows a substituted save service instead of listening to an instance nobody writes through.
- **`INotificationSuspender`** — holds the toast queue back while something covers it.
  `Notification` sits below `Overlay`, so a reward toast raised during a full-screen animation was
  shown to nobody. This generalises the curtain handling the service already had rather than adding a
  parallel concept. Suspending also freezes the lifetime that normally guarantees an entry
  terminates, which is safe only because a suspension **expires** and is then dropped outright.
  `NullNotificationService` implements it too, so the `using` block is identical in a project with no
  notification host.
- **`Tools/UIFramework/Create Logic Assembly`** — generates an engine-free `*.Logic` assembly, its
  EditMode test assembly, and csproj files that run the same sources under `dotnet test` without
  opening Unity. Two variants, because getting them backwards is silent: editor-only tools versus
  code that ships with the game.

### Changed
- `AddressablesUILoader` caches handles by `(address, type)` rather than address alone. One address
  can legitimately be loaded as `Texture2D` and as `Sprite`, each with its own handle; address-only
  keying either refused the second load or overwrote and leaked the first. `UnloadAsync` releases
  every type held for an address, and a load that loses a concurrent race now releases its own handle
  instead of dropping it retained.
- `ResourcesUILoader.UnloadAsync` is still a no-op, but the comment saying Resources reference-counts
  was simply false — assets stay until `Resources.UnloadUnusedAssets()`. Noted, because it means
  unloading a content pack frees nothing under Resources and frees immediately under Addressables.
- The root scope's persistence registrations moved into a `partial`
  (`UIFrameworkLifetimeScope.Persistence.cs`). Registration order is unchanged, which matters because
  VContainer resolves duplicates last-wins.

### Fixed
- **A save issued just before the app was backgrounded could be lost on mobile.** There were no
  application-lifecycle hooks anywhere in `Runtime/`. The vault note on this recommended putting them
  on `GameLifecycleManager`, which is a POCO and cannot receive a Unity message at all; they also
  cannot go on `UIFrameworkLifetimeScope`, because Unity dispatches by name against the most-derived
  type and a game subclass declaring `OnApplicationPause` would hide it silently.

## [3.2.0] - 2026-09-19

Persistence redesign. The save system **did not work on WebGL at all** — and failed in the worst
possible way, hanging forever with no exception — so this makes it work there, adds the migration
engine and slots both prior sprints deferred, and fixes a pre-existing bug where recovering from a
backup destroyed the last good copy on the very next save.

Additive: no interface member was added, migration semantics are backward compatible, and no external
implementation breaks.

### Fixed
- **WebGL saves hung forever.** `UniTask.RunOnThreadPool` never resumes there — it does not throw, it
  simply never completes. All six I/O paths in `LocalFileStorageBackend` now dispatch through a
  private helper that runs inline on WebGL. Measured on a real build: `File.Replace`, `File.Move` and
  `Directory.GetFiles` all work on IDBFS, on Chromium and iOS Safari alike, so there is no second
  backend — threading was the only thing broken.
- **Recovering from a backup threw away the lifeline.** After a successful recovery the primary was
  still corrupt, and the next ordinary save rotated it into the backup slot, destroying the last good
  copy. Recovery now writes the recovered bytes back over the primary, guarded against a racing save
  (re-read and compare) and a racing delete (absence means skip, never resurrect).
- **A transient storage failure was treated as corruption** by the reference consumer, which reset
  progress and re-enabled saving — overwriting an intact but momentarily unreadable save.

### Added
- **Per-key schema versions and a migration engine.** `ISaveMigration` + `SaveMigrationRegistry`,
  registered per save key during container configuration. Chains run read-only at load time and are
  never written back mid-chain, so a chain that fails halfway cannot corrupt the file.
  The current version is **derived from the chain**, never declared: a single global version stamped
  unconditionally meant one game bumping it would stamp the new number onto every other game's
  unchanged data.
- `SaveMigrationException`, excluded from ordinary backup recovery for the same reason
  `SaveSchemaVersionException` is — a failed chain means the code is wrong, not the data.
- **First-class save slots.** `ISaveSlotContext` decorates the storage key (`{key}` for slot 0,
  `{key}.s{n}` beyond), so the *generic* overloads honour slots too — they resolve their key inside
  the service, where no wrapper could ever have reached them. Slot 0 is the undecorated key, so every
  existing save is slot 0 and loads unchanged.
- `JsonSaveService.OnSaveRecoveredAsObservable`, reporting whether the damaged primary was repaired.
  On the concrete class rather than `ISaveService`: adding an interface member breaks implementers and
  would have forced a major version.

### Changed
- `IStorageBackend.WriteAsync`'s contract now states its durability guarantee explicitly, including
  the WebGL residual: the bytes reach IDBFS, but the engine-owned flush to IndexedDB is asynchronous
  and **no C# API can await it**. Measured survival of a forced browser kill and a session boundary;
  write-then-close-tab-within-a-second remains unproven.
- `JsonSaveService` split — `SaveKeyResolver` (key rules) and `SaveBackupRecovery` (recovery policy).

### Deliberately not built
- **`FlushAsync`.** Both implementations would be no-ops once `WriteAsync` is durable, it would have
  had zero callers, and it alone would have forced a major version. Worse, its presence tells the next
  backend author "`WriteAsync` may buffer" — the exact inference the tightened contract forbids. It is
  the recorded extension point for a future batching backend.
- **A separate WebGL storage backend, and a `RegisterPersistence` DI hook.** Measurement killed the
  first; VContainer's last-wins registration already provides the second.
- **An autosave scheduler / debounce policy.** Saves are already write-through, so the plan's policy
  amounted to adding a debounce nobody asked for and then a switch to disable it on WebGL.
- **A `.jslib` wrapper over `FS.syncfs`** to close the IDBFS flush window. Named as a future extension
  point; unbuilt because nothing needs it yet. Do not build on `JS_FileSystem_Sync()` — Unity has
  deprecated it.


## [3.1.0] - 2026-09-19

Generate a View's `[SerializeField]` declarations from its prefab. Editor-only and additive —
no `Runtime/` file changed, and every existing View still compiles untouched.

### Added
- **Prefab → View binding codegen** in `Tools/UIFramework/Create View + ViewModel`. Point it at a
  prefab, tick the `(child, component)` pairs to bind, and it writes `{View}.Bindings.g.cs`: a
  regenerable partial holding only the field declarations. `{View}.cs` is never touched.
- **Candidate checklist** with a component-priority table deciding what is default-ticked (framework
  controls > TMP > selectables > graphics), a **Show all components** escape hatch, and a
  **Descend into nested prefabs** toggle (off by default — a field generated from inside another
  prefab breaks silently when that prefab changes).
- **Manifest header** (`field | childPath | type` + the prefab GUID) carried in the generated file.
  It restores the previous selection on the next scan, and it is the **authority on field names**:
  a name once emitted for a `(childPath, type)` pair is never reallocated to anything else.
- `BindingManifest.PairKey` — the single definition of a binding's identity, pipe-escaped so a
  GameObject named `a | b` cannot alias onto another binding.

### Changed
- `UIViewTemplate.txt` now emits `public partial class`, so new Views can host a generated partial.
  **Existing Views need `partial` added by hand** before the generator will write for them; it
  refuses rather than editing your file, and names the exact edit.

### Guards
- Refuses unless exactly one `{View}.cs` exists and declares `partial class {View}`.
- Refuses to overwrite a `.g.cs` that does not carry the generator's marker. The marker is matched by
  prefix, so a future format bump cannot orphan files written by this version.
- Output lands next to the **located** `{View}.cs`, never the wizard's folder field — a partial split
  across two assemblies does not compile.
- Rejects `..`, rooted and UNC paths, anything outside `Assets/` or `Packages/`, names that are not
  legal C# identifiers, and C# keywords.
- File-system errors surface as a message in the wizard instead of an exception out of `OnGUI`.
- A manifest describing a different prefab is surfaced as a warning rather than silently ignored.
- Refuses if two selected children resolve to the same field name — sibling GameObjects may share a
  name, and two identical declarations would make the generated file itself fail to compile.

### Notes
- The generator **declares** fields; assigning them in the Inspector is still manual by design.
- Renaming a bound child changes its path, so that one binding gets a fresh field name and loses its
  assignment. Every other binding keeps its name and its wiring.
- Emission is deterministic with explicit `\n`, so regenerating an unchanged prefab produces a
  byte-identical file and no diff.

## [3.0.0] - 2026-09-02

Frame-coalesced bindings and a render suspend switch. **Breaking**: two binding helpers change
their default delivery timing. No signature changes — every existing call site still compiles.

### Added
- **`UIRenderScheduler`** — the UI's own frame clock, an R3 `FrameProvider` pumped from a single
  work item on `UnityFrameProvider.PostLateUpdate`. Unity renders after that point, so a value
  written during `Update` is still flushed and drawn in the same frame.
- **`UIBindMode`** (`Coalesced` / `Immediate`) as an optional last parameter on every one-way
  binding helper, so any default can be overridden per call site.
- **`IUIRenderScheduler.Suspend()`** — refcounted, `IDisposable`-scoped suspension. While
  suspended nothing is pumped and the scheduler's frame counter is frozen; on resume every
  coalesced binding applies its newest value exactly once. Intended for a bulk simulation window
  (offline catch-up, fast-forward). **Marked EXPERIMENTAL** — it ships with no in-tree consumer,
  so its shape may change in a minor release.
- **`IsSuspended` / `SuspendedFrames`**, so a game can implement its own liveness policy.
- Config: `MaxSuspendedFrames` (600, ≈10s at 60fps; `0` disables).

### Changed — BREAKING
- **`BindToText` and `BindToFillAmount` now coalesce by default**: at most one write per rendered
  frame, carrying the newest value. Intermediate values within a frame are dropped.
  **Pass `UIBindMode.Immediate` to restore the previous behaviour.**
- The **first** value of every binding still applies **synchronously**, so an async-created view
  never displays a frame of unbound state. Only subsequent values coalesce.

Every other binding stays immediate, following one rule — **display paths coalesce, input paths do
not**:

| Helper | Default | Why |
|---|---|---|
| `BindToText`, `BindToFillAmount` | Coalesced | pure display |
| `BindToActive` | Immediate | a coalesced `SetActive(false)` leaves the object raycastable for the rest of the frame |
| `BindToInteractable` | Immediate | a one-frame-late `interactable = false` leaves a button clickable |
| `BindToAlpha` | Immediate | alpha is the property `DOTweenUIAnimator` animates; coalescing changes which writer wins |
| `BindTo<TValue,TTarget>` | Immediate | the setter is arbitrary caller code, and coalescing drops intermediates |
| `BindTwoWay` (both legs) | Immediate | its `text != v` guard evaluated at flush time would overwrite text the user typed that frame, and move the caret |

### Migration
Most projects need no changes. Two things to check:
- **Set-then-read layout.** Reading `preferredWidth`, or driving `LayoutRebuilder` / a
  content-size fitter immediately after a bound write, now sees stale geometry. Use
  `UIBindMode.Immediate` there.
- **Tests asserting synchronously after `.Value =`** keep working: the scheduler arrives via a
  static hook set by `UIFrameworkLifetimeScope`, and **a null scheduler degrades to immediate**, so
  tests that build a `ContainerBuilder` rather than a full scope see the pre-3.0.0 behaviour.

### Behaviour notes
- **Bindings are bounded under suspension; foreign R3 operators are not.** A coalesced binding
  stores one pending value however many arrive. An operator registered on `Frames` keeps its own
  semantics — `ObserveOn(Frames)` in particular buffers *every* value and drains them all on
  resume, so a long suspension floods when it ends.
- **The framework never calls `Suspend()` itself, deliberately.** It is not wired into scene loads
  or transitions: the scene load runs inside `LoadingState` while that state's own view is on
  screen, and the transition curtain may be `NullTransitionOverlay` (which draws nothing) or
  semi-transparent, so the framework cannot know that suspending is safe. That call belongs to
  game code.
- A leaked `Suspend()` handle freezes the UI permanently. Exceeding `MaxSuspendedFrames` logs one
  `Debug.LogError` per episode and **does not** force-resume — the framework cannot distinguish a
  leak from a legitimately long catch-up.
- `R3`'s `ThrottleFirstLastFrame` is deliberately **not** used: in R3 1.3.1 it emits `default(T)`
  immediately after a legitimate value once a prior window has closed, which in a binding shows as
  a score label flashing "0" or a fill bar snapping to empty.

## [2.2.0] - 2026-09-02

Notification / toast service. Additive — no existing signature changed. **One migration step is
required for existing projects**, see below.

### Added
- **`INotificationService`** (`Notify` / `Dismiss` / `DismissAll` / `ActiveCount`) with
  `NotificationService` and a `NullNotificationService` fallback, registered the same way as the
  tooltip service: the real one when a `NotificationHostView` exists in the scene, the Null-Object
  otherwise. Registration is unconditional either way, because VContainer ignores C# optional
  parameter defaults.
- **Identity-keyed merging.** Requests sharing a `NotificationKey` (Category + Id) edit one toast
  instead of stacking: quantity accumulates, the dismiss timer restarts, and priority rises to the
  higher of the two but never falls. Five pickups of the same item show as one row.
- **`NotificationPriority`** (`Normal` / `Important` / `Error`) ordering the waiting queue.
- **`NotificationHostView`** + **`NotificationItemView`** — a resident, scene-owned host holding a
  small reused set of rows. Like tooltips, these are deliberately not navigation views.
- **`UILayer.Notification`**, between `Tooltip` and `Overlay`: above modals so a toast is not
  occluded, below the loading curtain so it can never draw over a transition.
- Config: `NotificationDurationSeconds` (4), `NotificationMaxLifetimeSeconds` (15),
  `NotificationMaxVisible` (3), `NotificationFadeSeconds` (0.2).

### Changed
- **`UILayer` now has explicit, spaced values** (`HUD = 0, Screen = 100, Popup = 200,
  Tooltip = 250, Notification = 275, Overlay = 300, Debug = 400`). Previously they were implicit
  ordinals, so every insert renumbered everything after it — tolerable only because no `UILayer`
  value is ever serialized. The spacing retires that hazard permanently. The numbers match each
  layer's canvas sortOrder for readability; nothing reads `(int)UILayer` as a sortOrder.
  *If a project persisted a `UILayer` ordinal anywhere outside this package, re-check it.*
- `GameLifecycleManager` is unaffected; no navigation behaviour changed.

### Migration — required for projects created before 2.2.0
`UIRootLayerRefs` serialises by field name, so an existing UIRoot deserialises `Notification` as
**null**, and layer wiring fails silently on a null transform. Run
**`Tools/UIFramework/Upgrade UIRoot Layers`** once. Until then the service falls back to the
`Overlay` layer and logs one error naming that command — toasts will work, but will draw over the
loading curtain. Note the upgrader skips prefab **variants** and only scans **open** scenes.

### Behaviour notes
- Visibility is **sticky**: once a toast is on screen it holds its slot until it expires or is
  dismissed. An arrival never displaces it, at any priority — priority decides which *waiting*
  notification is promoted when a slot frees.
- The dismiss timer runs only while a toast is visible, and pauses behind the loading curtain.
  `NotificationMaxLifetimeSeconds` never pauses and is never reset by a merge: it is the guarantee
  that an entry terminates, so a notification repeating faster than its duration stays dismissible.
- The entry list is the source of truth and advances whether or not any view exists, so a destroyed
  host or an un-migrated UIRoot degrades what is drawn, never whether the queue drains.
- The host never takes raycasts. Toasts are display-only in this version — no click-to-dismiss.


## [2.1.0] - 2026-09-02

Navigation queue. Additive — no existing signature or behaviour changed, no migration needed.

### Added
- **`GameLifecycleManager.EnqueueStateChange<T>` / `EnqueueRestart` / `EnqueueSceneLoad<TNext>`** —
  queued, fire-and-forget counterparts to the awaitable entry points. They run immediately if the
  manager is idle, and otherwise after the in-flight transition finishes, instead of being refused.

  v2.0.0 made refusal *visible*; this makes it *avoidable* for callers that cannot wait. The
  awaitable methods still refuse while a transition is running — correct for a caller awaiting a
  result — but that silently discarded code-driven navigation races: a win condition and a timeout
  firing in the same frame, a collision or timer changing state mid-transition. Note this is not
  primarily a button-spam fix: `TransitionOverlayView` blocks raycasts once its show animation
  completes, so UI input cannot reach a button for most of a transition anyway.

- **`NavigationRequestQueue`** — single-consumer FIFO, main-thread only. `GameLifecycleManager`
  only; `UINavigator` is deliberately not a participant, because the manager calls into the
  navigator and a shared queue would deadlock immediately.

- **`GameLifecycleManager` now implements `IDisposable`.** VContainer disposes singleton entry
  points, so scope teardown drops every pending request and cancels the one in flight.

### Behaviour
- Duplicate collapsing: a pending request with the same identity *and* the same
  `CancellationToken` collapses into the existing one. Identity is (kind, target type, scene name),
  so two scene loads of different scenes never collapse. Tokens must match too — keeping only the
  older item would let its cancellation drop a second caller's still-live request. A caller minting
  a fresh token source per call therefore never collapses.
- Queue depth is capped at 8; over-cap requests are dropped with a warning.
- A queued request that runs but does not report `Completed` logs a `Debug.LogError`.
- A disposed `CancellationTokenSource` does **not** cancel a queued request — a disposed source's
  token reads as never-cancelled. Cancel the token; do not merely dispose it.

### Notes
- **The `Enqueue*` methods return `void` deliberately, and that is the safety mechanism.** A queued
  request runs after the current one, so a caller running *inside* the current one — a state's
  `OnEnterAsync`, a view's `OnHideAsync` during the stack clear, a ViewModel teardown — would block
  the queue forever if it could await its own request. That hazard cannot be detected: UniTask does
  not flow `ExecutionContext`, so `AsyncLocal` cannot identify a request's causal chain, and every
  flag wide enough to catch it is also wide enough to reject nearly every request. Returning `void`
  removes the await handle, so the deadlock is not expressible through the API. It does not remove
  the underlying dependency — waiting on a queued request's *observable effects* deadlocks equally.
- `NavigationResult.Cancelled` is still deliberately absent. With a `void` API there is no result
  channel, so the member would be unobservable.


## [2.0.0] - 2026-09-02

Navigation reports refusal. **Breaking**: navigation entry points changed return type.

### Changed
- **Every guarded navigation entry point now returns `NavigationResult { Completed, Rejected }`**
  instead of a bare `UniTask`. Affects `IUINavigator.ShowAsync` (both overloads), `HideAsync`,
  `PopAsync`, `CloseAllAsync`, and `GameLifecycleManager.ChangeStateAsync`,
  `LoadSceneAndChangeStateAsync`, `RestartCurrentStateAsync`.

  Navigation guards drop requests that arrive while another transition is running, but returned a
  `UniTask` that completed normally — so an awaiting caller could not distinguish "the view is on
  screen" from "your request was discarded", and went on to update its own state as though the
  navigation had happened. Two guards refused with **no log at all**: `HideAsync`'s transitioning
  check and `RestartCurrentStateAsync`'s null-current-state check (reachable whenever a Retry button
  is wired up before `StartAsync` — the symptom was a button that did nothing, silently).

  `Rejected` also covers two refusals that are not guards and are easy to miss, because the call
  looks like it succeeded: a push declined by `UIFrameworkConfig.MaxNavigationDepth`, and a pop on
  an empty stack. Both previously reported success.

### Migration
`await nav.ShowAsync<T>();` still compiles — awaiting and discarding a `UniTask<T>` is legal — and so
does `.Forget()`. What breaks is **returning the task directly** from a `UniTask`-returning method:

```csharp
// before — no longer compiles: UniTask<NavigationResult> does not convert to UniTask
public UniTask OnEnterAsync(CancellationToken ct = default)
    => _navigator.ShowAsync<MyView>(ct);

// after
public async UniTask OnEnterAsync(CancellationToken ct = default)
    => await _navigator.ShowAsync<MyView>(ct);
```

Implementers of `IUINavigator` also break, but there are normally none — the framework ships the
only implementation.

### Notes
- **Cancellation semantics are unchanged.** An operation cancelled in flight still throws
  `OperationCanceledException`; there is deliberately no `Cancelled` member.
- `GameLifecycleManager.StartAsync` keeps its `UniTask` signature (`IAsyncStartable` cannot return a
  value) and logs a `Debug.LogError` if the boot transition is refused, rather than leaving the game
  on an empty stack with only a warning.
- `RestartCurrentStateAsync` logs an error but still reports `Completed` if its internal
  `CloseAllAsync` is refused. Aborting there would be worse: `OnExitAsync` has already run, so
  bailing out leaves the state exited but never re-entered.

## [1.9.0] - 2026-09-02

Fail-fast view validation. Additive — no existing signature changed, no migration needed.

### Added
- **`UIViewValidator`** — reports every unassigned `[SerializeField]` `UnityEngine.Object` reference
  on a view in a single error naming the fields, with the view as the log context so clicking the
  message pings it in the Hierarchy. Runs from `UIViewBase.Awake`. Previously a missing Inspector
  reference surfaced as a `NullReferenceException` three frames later from inside a binding lambda,
  where the stack trace points at framework code rather than at the prefab that is actually wrong.
  Editor and development builds only: the call sites are stripped by `[Conditional]` and the body
  plus all static state compile away in a release player.
- **`[UIOptional]`** — exempts a serialized field where null is *meaningful* (an optional
  transition, an icon some skins omit). Applied to `UIViewBase._showTransition`/`_hideTransition`.
  A field that is merely "usually assigned" is not optional; leaving it unmarked is what makes the
  report worth reading.

### Notes
- Scope is deliberately narrow. Collections of references (`Image[]`, `List<Button>`) and nested
  `[Serializable]` types are **not** inspected — an empty collection is usually legitimate, and
  reporting it would train the reader to ignore the message. `readonly` fields are skipped too:
  Unity never serializes them, so the Inspector could not fix one.
- Destroyed objects are caught as well as nulls — the comparison uses Unity's overloaded `==`.
- Reported **once per view type per session**, not once per instance.
- `UIViewBase.Awake` is `protected virtual`, so a derived view that overrides it without calling
  `base.Awake()` skips validation. `UIViewFactory` repeats the call on the creation path as a
  backstop no override can bypass; scene-placed views (transition overlay, tooltips) rely on the
  `Awake` call alone.

## [1.8.0] - 2026-09-01

Async lifetime utilities. Three additive pieces sharing one theme: **async work started from UI
must have a defined owner, a defined cancellation point, and a defined restore-on-exit.** No
existing signature changed; no migration needed.

### Added
- **`ViewModelBase.ShowToken`** — the token half of `_showDisposables`. Cancelled when the view
  hides, replaced with a fresh one on the next show. Pass it to any async work started from
  `OnShow()`. Until now a ViewModel had a per-show *disposable bag* but no per-show *cancellation*,
  so a countdown or a fetch begun in `OnShow()` ran until the ViewModel itself was disposed — which
  for a cached view may be never. Views were already covered (`OnShowAsync`/`OnHideAsync` receive a
  `ct`); this closes the ViewModel side.
- **`UIBindingExtensions.BindButtonAsync`** — button click → `Func<CancellationToken, UniTask>`,
  with a re-entrancy guard and the same automatic listener removal as `BindButton`. The house style
  was a synchronous `UnityAction` firing `.Forget()`, and nothing stopped the second and third press
  from launching that many concurrent operations. `UINavigator`'s `_isTransitioning` guard does not
  help — it protects navigation only, and only by silently dropping the call.
  `disableWhileRunning` defaults to **false**: the guard is what makes this correct, greying the
  button out is cosmetic, and it is the only mode that conflicts with `BindToInteractable` on the
  same button.

### Notes
Three traps this is built against, none of which produce a compiler diagnostic:

- **`CancellationTokenSource.Token` throws `ObjectDisposedException` after `Dispose()`.** `ShowToken`
  returns `new CancellationToken(true)` once the ViewModel is disposed rather than touching the
  dead source — work started against a dead ViewModel should stop, not run against `None`.
- **`Cancel()` runs its registrations synchronously and rethrows them wrapped.** An exception from
  someone else's continuation must not abort `NotifyHide` and skip the teardown, or every per-show
  subscription leaks. Both the cancel *and* the bag disposal are contained: the CTS swap lives in a
  `finally`, because a throw on the way through would otherwise strand the ViewModel on a cancelled
  token **forever** — every later show silently no-opping all gated work. That is reachable, not
  theoretical: `Button.onClick.RemoveListener` throws `MissingReferenceException` once the Button is
  destroyed, and `BindButtonAsync` registers exactly that disposable.
- **The swapped-out source must be disposed, but only after the field is swapped.** Disposing it
  earlier makes `ShowToken` throw for anything `OnHide()` calls; not disposing it at all keeps its
  registrations — and any linked source built from it — rooted for the ViewModel's whole life.

`TabIndicator`'s bare `DOKill()` gained a comment, not a change: it is correct today because it
tweens `anchoredPosition` only and every `MoveTo` writes a fresh target, and it silently becomes a
corruption site the moment anyone adds a scale or colour tween there.

### Tested against
- Unity 6000.4.0f1 — EditMode 267 passed, PlayMode 205 passed

## [1.7.0] - 2026-08-31

Tooltips: a resident, single-instance tooltip owned by the framework, driven by a small trigger
component. Four input sources, two content models. Opt-in — a project with no tooltip view in its
scene gets `NullTooltipService` and behaves exactly as before.

**Existing projects must run `Tools/UIFramework/Upgrade UIRoot Layers` once.** See Migration below.

### Added
- **`ITooltipService` / `TooltipService`** — owns the one tooltip: which view is up, what it is
  anchored to, and the timing state machine `Idle → Pending → Shown → Grace → Idle` with an instant
  re-show window (sweeping across a grid shows immediately rather than re-waiting the dwell). It is
  deliberately **not** a navigation view: `UINavigator`'s `_isTransitioning` guard silently drops
  concurrent calls, and back-button and `MaxNavigationDepth` semantics are all wrong for something
  that fires ten times a second. It follows `TransitionOverlayView`'s residency model instead —
  extends `UIViewBase`, not `UIView<T>`, so `UIViewRegistry.AutoRegister` never sees it.
  The machine advances in `Tick()` off `Time.unscaledDeltaTime`, not by awaiting `UniTask.Delay`, so
  tooltips still appear while the game is paused at `timeScale = 0`.
- **`TooltipViewBase` / `TooltipView` / `TooltipContent`** — the built-in composable-sections
  tooltip (title, icon, body, variable-length stat lines, footer), every section optional. Subclass
  `TooltipViewBase` and set its `_viewKey` for a project-specific look; a payload's `ViewKey` picks
  the view, and null or empty routes to the built-in one.
- **`TooltipTrigger`** (`Runtime/Controls/Core/`) — mouse hover, mouse click, gamepad/keyboard
  focus, and touch long-press. Payload comes from an `ITooltipSource` on the widget, queried at show
  time so a value changed since bind is current; failing that, from serialized inline title/body, so
  a static hint needs no extra component. `NotifyContentChanged()` releases the tooltip when a
  pooled cell is rebound in place.
- **`Tools/UIFramework/Upgrade UIRoot Layers`** — adds missing layer children to an existing UIRoot
  and wires the `_layers` references. Idempotent; skips prefab variants; also scans open scenes.
  This also fixes a long-standing gap: the installer wizard created the layer GameObjects but
  **never assigned `_layers` at all**, for any of the layers.
- Five `UIFrameworkConfig` fields: `TooltipShowDelaySeconds`, `TooltipHideGraceSeconds`,
  `TooltipReShowWindowSeconds`, `TooltipLongPressSeconds`, `TooltipLongPressMoveCancelPixels`.

### Changed
- **`UILayer` gained a `Tooltip` member, inserted between `Popup` and `Overlay`** (sortOrder 250) —
  above popups so tooltips work inside modal dialogs, below `Overlay` so they can never draw over a
  loading curtain. The ordinal is load-bearing (`UIRootLayerRefs.BlockLayersBelow` compares
  `(int)layer`), so this renumbers `Overlay` and `Debug`. It is safe only because no `UILayer` value
  is serialized anywhere — every use is a code-level `override Layer => UILayer.X`. **Verify that
  again before inserting another member.**
- `UINavigator` takes a trailing-optional `ITooltipService` and calls `HideImmediate()` in
  `ShowAsync`, `ShowAsync<T,TArgs>`, `CloseAllAsync` and `ChangeStateAsync`. Layer blocking only
  toggles raycasters and never touches visibility, so without this a tooltip outlives the screen
  that raised it. Trailing-optional purely for **source** compatibility, exactly as `UIBackdrop` is:
  VContainer ignores C# default parameter values, so a hand-built container must still register one.
- `Editor.Tools` asmdef now references `Unity.ugui`.

### Migration
`UIRootLayerRefs` serialises by field *name*, so an existing UIRoot deserialises `Tooltip` as
**null** — and `SetLayerInteractable` returns *silently* on a null transform, making the failure
invisible. Run `Tools/UIFramework/Upgrade UIRoot Layers` once per project. If the layer is still
missing at runtime the service falls back to the `Overlay` layer and logs one error naming the
command, so tooltips degrade rather than vanish.

### Notes
Four traps this implementation is built against, each of which compiled clean:
`UIViewBase.ShowAsync` re-enables `blocksRaycasts` after every show (a tooltip that takes raycasts
strobes under the cursor, so it is re-asserted after both show and hide);
`LayoutRebuilder.ForceRebuildLayoutImmediate` is a no-op on an inactive GameObject (bind and measure
before activating and every appearance is sized against the *previous* payload);
`UIViewBase.HideAsync` deactivates the GameObject in both its normal and its cancellation path, so
view animations are **serialized rather than cancelled**; and a show that bails out must tear the
current tooltip down rather than merely reset state, or it strands one on screen with the anchor
watchdog switched off.

### Tested against
- Unity 6000.4.0f1 — EditMode 257 passed, PlayMode 198 passed


## [1.6.0] - 2026-08-29

Per-view policy, and the three production concerns a long session forces you to solve: cache
eviction, modal backdrops, preloading. **Everything defaults OFF** — a project that upgrades and
changes nothing behaves identically, and no public interface changed.

### Added
- **`UIViewPolicyConfig`** (`Create > UIFramework > View Policy Config`) — per-view `Resident` /
  `NeedsBackdrop` / `PreloadOnBoot` flags, plus `UIViewPolicyResolver` to resolve them. Assign it on
  `UIFrameworkLifetimeScope`; leaving it empty means framework defaults for every view. Entries are
  keyed by the view's **load key** (its `[UIViewKey]` value, else the class name) because a
  ScriptableObject cannot serialize a `Type` — declaring policy under the class name of a view that
  carries `[UIViewKey]` therefore does nothing, so boot-time validation warns on any key matching no
  registered view.
- **Timed cache eviction** — `UIViewCacheSweeper` periodically destroys views idle past
  `UIFrameworkConfig.ViewCacheGraceSeconds` (`0` = disabled, the default). Previously
  `UIViewFactory._cache` only ever grew: every view a player opened held its GameObject and its
  loader handle for the whole session. A view is evicted only when it is not pending, not on the
  navigation stack, not `Resident`, not visible, not active, and idle past the grace period.
- **`UIBackdrop`** — one reusable dimming `Image` parked directly beneath any view whose policy sets
  `NeedsBackdrop`, so popup prefabs stop hand-rolling their own. Colour from
  `UIFrameworkConfig.BackdropColor`. Driven by `UINavigator.RefreshLayerBlocking`, i.e. the same
  authority as layer blocking.
- **`UIViewPreloader`** — warms views marked `PreloadOnBoot` so their first `ShowAsync` doesn't pay
  the asset load, the `Instantiate` or the layer reparent. Nothing preloads automatically; call
  `PreloadAllAsync()` from your own boot sequence. `PreloadOnBoot` implies `Resident`, or the sweeper
  would destroy exactly what preload warmed. Note it does **not** save the child scope or the
  ViewModel — those are rebuilt on first show, so keep ViewModel constructors free of side effects.
- **`UIViewKeys.For(Type)`** — single source of the load-key derivation. `UIViewFactory.GetKey` and
  `UIViewRegistry.AutoRegister` previously implemented the same rule independently, with nothing
  keeping them in agreement.

### Fixed
- **`UINavigator.ShowAsync` could leave layer blocking applied for a view that was never pushed.**
  `NavigationStack.PushAsync` *warns and returns* at `MaxNavigationDepth` rather than throwing, so
  the pre-push refresh was left describing a view nobody could see or close. It now re-derives from
  the real top of stack whenever the push did not land, and its `catch` refreshes before rethrowing.
  Previously an invisible raycaster mis-toggle; with a backdrop it would have been a full-screen
  softlock.
- **A view deactivated by a failed hide no longer raises a backdrop.** `UIViewBase.HideAsync`
  deactivates then rethrows, and `NavigationStack.PopAsync` propagates before removing, so a view
  whose hide animation threw is briefly deactivated *and* still top of stack.

### Changed
- `builder.Register<IUIViewFactory, UIViewFactory>` now carries `.AsSelf()`, so the concrete type
  resolves to the same singleton for the sweeper and preloader.

## [1.5.0] - 2026-08-23

RecyclerView Phase 2 — variable cell size.

### Added
- **`RecyclerView.SetItemSizeProvider(Func<int, float>)`** — per-index cell sizes along the scroll
  axis. Sizes are **declared, never measured**: the view asks before it binds, so the content extent
  and every cell position are exact from the first frame and the list never shifts under the user to
  correct an estimate. The trade is that a cell may not size itself; the editor-only measurement
  check reports one that tries. Pass `null` to return to the uniform `RecyclerViewSettings.CellSize`.
- **`RecyclerView.RefreshSizes()`** — re-asks the provider for every index and re-lays out, keeping
  the scroll position. Call it after changing whatever state the provider reads (an expanded row, a
  re-measured message). There is deliberately **no per-index size setter**: the provider is the single
  source of truth, so an override stored beside it would be silently discarded by the next
  `SetItemCount`, and one keyed by index would outlive the item it was meant for as soon as the
  list's contents shifted. Keep the size in your own data and re-ask.
- Internal `IItemOffsets` with `UniformOffsets` and `PrefixSumOffsets` implementations. The window's
  decision core needed no change — `RecycleWindow.Decide`/`NeedsReseed` already compared offsets
  rather than stride — so this replaces the offset *supply*, not the recycling logic.

### Fixed
- **A pooled cell kept the size of whichever index first instantiated it.** `ContentLayout.ConfigureCell`
  ran once per `Instantiate`, which was correct while every cell was the same size. Sizing is now
  applied per bind, in both bind paths.
- **`Rebind` never wrote a size at all**, so `RefreshIndex` on a multi-prefab list rendered the
  refreshed cell at whatever size its replacement carried out of the pool. Invisible to any
  single-prefab test.
- **The content rect was only ever rebuilt by `SetItemCount`.** Under uniform sizing count was the
  only thing that could move an offset; it no longer is, so both new mutators rebuild it along with
  every live cell's cached offset.
- `RecycleWindow.MaxIterationsFor` now takes the list's **smallest stride** rather than a single
  uniform one. A list of 200px rows carrying one 4px separator converges at the rate of the 4px row,
  and averaging would reproduce the fixed-cap defect this replaced: a bound that is usually generous
  and occasionally, silently, short.
- Reentrancy: a size provider that mutates the list is now refused. The provider runs outside the
  pump, so the pump's own guard did not cover it.
- `CellHandle.MeasuredSize` renamed `DeclaredSize` — it has never held a measurement.

## [1.4.1] - 2026-08-18

### Fixed
- **Removed three orphaned `.meta` files whose folders no longer exist**, which made every consuming
  project log a warning on import: `Runtime/Core/Pooling.meta` (left behind when the pool system was
  removed), `Runtime/Resources.meta` and `Runtime/Resources/UIFramework.meta` (empty folders the
  package never shipped anything into). Git cannot store an empty directory, so on a fresh clone
  Unity found each `.meta` without its folder, recreated the folder, and warned — once per consumer,
  every import. Nothing in `Runtime/` or `Editor/` referenced either path.

  No API or behaviour change; `Resources.Load` searches every `Resources` folder in the project, so
  an empty one in the package contributed nothing.

## [1.4.0] - 2026-08-18

RecyclerView Phase 1. The suite written alongside it had never been executed; running it surfaced 18
failures (all test-side) and a review found one CRITICAL in the runtime, fixed below. Verified at
EditMode 62/62 and PlayMode 90/90, with 19 new integration tests covering the ~530 LOC that
previously had none. Plan: `plans/260818-2139-recycler-view-phase1-completion/` in the consuming
project.

### Added
- **`RecyclerView`** (`Runtime/Controls/Collections/`) — a recycling list whose live cell count
  tracks the viewport rather than the data: 10,000 items realise ~11 cells. Written to replace
  SuperScrollView rather than wrap it. Phase 1 assumes a uniform, declared cell size; variable
  sizing is phase 2. Ships with a two-tier pool (a cell recycled off the head is reusable at the
  tail in the same frame with no `SetActive` round-trip and no `Instantiate`), reseed-on-jump, and
  four scroll directions collapsed into one code path.
  - `RecycleWindow` is a pure static decision function — no Unity types, no state — so termination
    is proved by EditMode tests rather than bounded by a bail-out counter.
  - Provider contract is enforced, not trusted: the cell must come from `RentCell`, exactly one per
    call, and never `null`. Each violation silently corrupts the window otherwise.
- Quick-create menu item `GameObject > UI > UIFramework > Recycler View`.
- Sample `Samples~/RecyclerViewList` — a 50,000-row leaderboard consumer.

### Fixed
- **`RecycleWindow`'s iteration cap was a fixed 64 that ordinary configurations exceeded.** A reseed
  grows the window one cell per iteration, so the work scales with how many cells fit in the
  viewport plus a create band at each end — a 1920px-tall viewport with 30px rows needs ~77. Past
  the cap the pump logged an error and abandoned the tick, leaving a permanently under-filled list
  and a per-frame error flood. Replaced with `RecycleWindow.MaxIterationsFor`, derived from the
  geometry at pump time.
- `SetCellProvider` now pumps, so installing the provider after `SetItemCount` no longer leaves the
  list blank until the next `Update()`.
- `RentCell` now refuses the two contract violations that used to leak a cell silently: being called
  outside the provider, and being called twice for one index (only the returned cell is tracked).
- A provider that rented a cell and then returned `null` leaked that cell permanently; it is now
  returned to the pool before the contract violation throws.
- `RefreshIndex` on a provider that throws no longer strands a staged cell that the shown-window
  still references — the slot is dropped and the next pump refills it.
- `ScrollToIndex` and `ForEachShownCell` now carry the same reentrancy guard as the other public
  mutators, so a call from inside a cell provider is refused loudly instead of corrupting the window.

### Docs
- `ScrollAxis.ViewportStart` was documented as the inverse of `ToLocal`. It is the **negative**:
  `ToLocal` places cells inside the content root, `ViewportStart` reads the content root's own
  position, and the content travels the opposite way to reveal later items. The wrong doc had
  already produced 8 wrong tests.


## [1.3.0] - 2026-08-02

Animation/transition subsystem audit — 1 CRITICAL + 2 WARNING findings, each closed with dedicated
regression tests, verified by reverting each fix in isolation and confirming its test goes red
before restoring it (one revert surfaced a genuine additional gap in the initial fix — see the
`interactable`/`blocksRaycasts` note below — caught before this release, not after). Plan:
`plans/260802-1358-animation-transition-hardening/plan.md` in this repo.

### BREAKING
- **`ILoadingContext.OnLoaded` removed; `Set()` no longer takes an `onLoaded` callback.** The old
  pattern — `_loadingContext.Set(scene, ct => _lifecycle.ChangeStateAsync<GameplayState>(ct))`,
  invoked by `LoadingState.OnEnterAsync` after the scene loaded — deadlocked: the callback ran
  nested inside `GameLifecycleManager.ChangeStateAsync<LoadingState>`'s still-`true`
  `_isTransitioning`, so the nested call silently no-op'd against GLM's own reentrancy guard. The
  state machine ended up permanently stuck on `LoadingState`, even though the outer call reported
  success. No known consumer had wired this pattern up yet. **Migration:** replace
  `_loadingContext.Set(scene, ct => _lifecycle.ChangeStateAsync<TNext>(ct))` +
  `_lifecycle.ChangeStateAsync<LoadingState>(ct)` with a single
  `_lifecycle.LoadSceneAndChangeStateAsync<TNext>(scene, ct)` call.

### Added
- `GameLifecycleManager.LoadSceneAndChangeStateAsync<TNext>(sceneName, ct)` — loads a scene via
  `LoadingState` then transitions directly into `TNext`, both steps composed as sequential sibling
  calls (not nested) under one overlay/guard window, avoiding the deadlock above by construction.

### Fixed
- **A view could be clicked before its own `OnShowAsync` setup finished.** `DOTweenUIAnimator` used
  to restore `CanvasGroup.interactable`/`blocksRaycasts = true` itself — immediately on tween
  completion, or synchronously (before `OnShowAsync` even started) when no `_showTransition` was
  assigned. `UIViewBase.ShowAsync` is now the sole owner of restoring them to `true`, and only after
  `OnShowAsync` completes. (The null-transition branch needed an explicit `interactable = false`
  added too — without it, a freshly-added `CanvasGroup` defaults to `interactable = true` via
  Unity's own component default, so the view would have stayed clickable for the view's entire
  `OnShowAsync`, not just briefly; caught by the regression test itself during implementation.)
- **`CanvasGroup.alpha` could get stuck at 0 when mixing transition types.** `FadeTransition`/
  `ZoomOutFadeTransition` drive alpha themselves and happened to land correctly, but
  `ScaleTransition`/`SlideTransition` never touched alpha at all — assigning e.g. a Fade hide with a
  Scale show on the same view left alpha stuck at 0 after the first hide, forever (the view scales
  back into place on the next show but stays invisible). `DOTweenUIAnimator` now unconditionally
  normalizes `alpha` to 1 (show) / 0 (hide) after any successful transition, regardless of type.

## [1.2.1] - 2026-08-02

Phase 2 of the 2026-08-01 consolidated audit — the "crash / data-loss prevention" cluster (C4, C5,
and a `UIViewRegistry` reflection-swallow finding), deferred from the v1.2.0 correctness cluster.
All three are backwards-compatible; no public API removed. Full findings:
`plans/reports/code-review-260801-2110-uiframework-consolidated.md` in the consuming project;
implementation plan: `plans/260802-1122-hardening-cluster/plan.md` in this repo.

### Fixed
- **`ViewViewModelCreatorWizard` no longer silently overwrites existing files.** Re-running the
  View/ViewModel generator with a name colliding with an existing (possibly hand-edited) file now
  shows a confirmation dialog naming exactly which file(s) would be overwritten; Cancel aborts
  writing either file, so the pair never ends up half-regenerated.
- **`ISafeAreaProvider` has a Null-Object fallback.** A scene missing a `SafeAreaProvider`
  component used to crash VContainer resolution instead of degrading gracefully. It now falls back
  to a full-screen `NullSafeAreaProvider` (mirrors the existing `ITransitionOverlay`/
  `NullTransitionOverlay` pattern), with a `Debug.LogWarning` instead of a hard error.
- **`UIViewRegistry.AutoRegister` no longer silently drops an entire assembly's views on a partial
  reflection failure.** A bare `catch { continue; }` around `Assembly.GetTypes()` treated any
  `ReflectionTypeLoadException` (common under IL2CPP stripping) as "skip this whole assembly,"
  discarding types that loaded fine along with the ones that didn't, with zero diagnostic. Now
  catches `ReflectionTypeLoadException` specifically, recovers the loadable types via
  `ex.Types.Where(t => t != null)`, and logs a warning naming the assembly and failure count.
- **`Editor.Tools` assembly now actually compiles.** Unrelated latent bug found while implementing
  the above: `com.sinkii09.uiframework.editor.tools.asmdef` had `defineConstraints` for
  `SINKII09_UNITASK`/`SINKII09_R3`/`SINKII09_VCONTAINER` but no matching `versionDefines` block to
  define them — permanently unsatisfiable constraints, so Unity silently excluded the whole
  assembly (both setup wizards, the View/ViewModel generator, the custom inspector, all menu
  items) from compilation in every consuming project, with no error anywhere. Fixed by adding the
  same `versionDefines` block already used by the runtime and test assemblies.

### Added
- `Tests/Editor/` — new Editor-only test assembly (`Sinkii09.UIFramework.Tests.Editor`) for
  `ViewViewModelCreatorWizard` coverage, since it depends on the Editor-only `Editor.Tools`
  assembly and the main `Tests/Runtime` assembly isn't platform-restricted.

## [1.2.0] - 2026-08-01

A 4-way parallel adversarial review of the whole framework (101 files) re-verified every CRITICAL
finding the 2026-06-20 review claimed fixed, plus a fresh pass over code added since. 4 of 9 old
fixes turned out to be only partial (the fix landed on one of two parallel code paths, not both);
5 new CRITICALs were found. This release closes the "Phase 1 — correctness" cluster: 5 findings
(C1/C2/C3/P1/P2), each closed with a dedicated regression test, verified by reverting each fix in
isolation and confirming its test goes red before restoring it. Full findings:
`plans/reports/code-review-260801-2110-uiframework-consolidated.md` in the consuming project.

### BREAKING
- **`IUINavigator.ChangeStateAsync<TState>` removed from the public interface.** It now lives as an
  `internal` method on the concrete `UINavigator` class, reachable only by `GameLifecycleManager`
  (which now depends on the concrete `UINavigator` type, not the interface, specifically to reach
  it). State transitions go through `GameLifecycleManager.ChangeStateAsync<T>()` for a different
  state, or `RestartCurrentStateAsync()` for same-state re-entry (e.g. Retry). `IUINavigator.ResetState()`
  is unchanged and still public. **Migration:** any direct `_navigator.ChangeStateAsync<T>()` call
  in consuming code must become `_lifecycle.ChangeStateAsync<T>()` (different state) or
  `_lifecycle.RestartCurrentStateAsync()` (same state — a plain `ChangeStateAsync` call on the
  current state now hits the state machine's same-state guard and silently no-ops).
- **`GameLifecycleManager`-driven and `UINavigator`-driven state transitions now run the previous
  state's `OnExitAsync`.** Previously `UINavigator.ChangeStateAsync` called
  `IUIStateMachine.ResetState()` before every transition, which nulled the current-state pointer and
  made the state machine skip `OnExitAsync` entirely — silently dropping any non-view cleanup a
  state performed there (`Time.timeScale` restore, subscription disposal, spawned-object teardown).
  If a custom `IGameState`/`IViewState` has cleanup in `OnExitAsync` that appeared to never run
  before, it will start running now — audit before upgrading.
- **A cancelled `IUIView.ShowAsync` now throws `OperationCanceledException` instead of returning
  normally.** `NavigationStack` no longer pushes a never-shown view onto the stack as a hidden
  phantom entry. If any code relied on a cancelled `ShowAsync` silently "succeeding" (including via
  `.Forget()`), it will now see the exception propagate — wrap with
  `try/catch (OperationCanceledException)` at the call site if needed. `HideAsync` is deliberately
  **not** changed — it still swallows cancellation, since `NavigationStack.PopAsync` already treats
  a cancelled hide as "hidden, remove from stack," and rethrowing there would strand an invisible
  view instead.
- **The type-erased `UIViewFactory.CreateAsync` overload now binds the created view in DI under its
  concrete type**, matching the generic overload (was `UIViewBase` on this path only). A ViewModel
  injecting `UIViewBase` directly (uncommon) must switch to the concrete view type.

### Fixed
- **Duplicate view instantiation on the default auto-registration path.** `UIViewFactory` carried
  two parallel ~90-line creation implementations; the 2026-06-20 in-flight dedup fix (`_pending`)
  only covered the manual `Register<>()` path. `UINavigator` calls the *other* (type-erased) path
  for every auto-registered view, so the dedup guard was dead on the framework's default navigation
  path for over a month. Both overloads (plus the `TArgs` overload) now delegate to one
  `CreateCoreAsync`, closing the race for every caller. Also closes the Addressables
  handle-release race for `AddressablesUILoader`, whose only in-framework caller is this factory.
- **`GameLifecycleManager` bypassed `UINavigator` entirely**, calling `IUIStateMachine.ChangeStateAsync`
  directly — making the navigator's nav-stack-clearing dead code for every GLM-driven transition,
  and leaving `UINavigator._isTransitioning` unable to protect against a concurrent direct-navigator
  call landing mid-transition. Confirmed causing real inconsistency in the consuming project: one
  feature routed through `GameLifecycleManager` correctly, another called the navigator directly —
  two features on incompatible navigation paths. Fixed by routing every GLM transition through the
  (now internal) `UINavigator.ChangeStateAsync`.
- **Transition cancel-restore never actually ran, for any built-in transition, ever.**
  `TweenExtensions.AwaitAsync` calls `tween.OnComplete(...).OnKill(...)` on every awaited tween —
  DOTween's setters *replace*, not chain, so the `.OnKill(...)` restore callback each transition
  installed at tween-creation time was silently overwritten the moment the tween was awaited (always).
  A cancelled Show/Hide could leave `transform.localScale`/`anchoredPosition` at an arbitrary
  mid-tween value. Fixed by moving restore-on-cancel out of any tween callback entirely, into
  `DOTweenUIAnimator`'s own `catch (OperationCanceledException)` blocks (which already restore
  `CanvasGroup.alpha` for the same failure mode) via a new `UITransition.RestoreOnCancel(view)`
  virtual hook.
- **`UIStateMachine`'s cancellation-path rollback still double-exited a state.** The 2026-06-20 fix
  covered the general-exception branch (`_currentState = exitCompleted ? null : previous`) but the
  `OperationCanceledException` branch still unconditionally rolled back to `previous` — reintroducing
  a double-`OnExitAsync` on the next transition specifically when cancellation landed after
  `OnExitAsync` had already completed. Both branches now share the same rule.

### Added
- `UITransition.RestoreOnCancel(UIViewBase view)` — virtual hook for transform restore-on-cancel.
  Must stay stateless (transitions are shared `ScriptableObject` assets across views).

### Changed
- 20 new regression tests (`Tests/Runtime/`), one per finding above plus supporting cases —
  `UIViewFactoryConcurrencyTests`, `UINavigatorStateRoutingTests`, `TransitionCancelRestoreTests`,
  `ViewCancellationTests`, `UIStateMachineTests`. Each fix was individually reverted and its test
  confirmed to fail before the fix was restored — no vacuous tests in this set.

## [1.1.0] - 2026-08-01

### Added
- Save/load persistence system: `ISaveService`/`JsonSaveService` (Newtonsoft.Json, atomic-write, per-key re-entrancy guarded) + `IStorageBackend`/`LocalFileStorageBackend` (the storage swap seam — local disk today, cloud-swappable later). `SaveAsync<T>(data)`/`LoadAsync<T>()` with key defaulting to `typeof(T).Name`; missing save returns `null`, corrupt save throws. R3 `OnSaveStarted/Completed/FailedAsObservable` events. Registered as singletons in `UIFrameworkLifetimeScope`. Adds `com.unity.nuget.newtonsoft-json` as a `package.json` dependency (already resolved transitively via Addressables in every known consumer — zero install burden).
- Key-less `ExistsAsync<T>()`/`DeleteAsync<T>()` overloads, so a consumer using the default `typeof(T).Name` key never has to hardcode the key string anywhere. Note `T` cannot be inferred: write `ExistsAsync<PlayerData>()`, not `ExistsAsync()`.
- `SaveSchemaVersionException` — thrown when a save file's schema version is newer than the running build supports.
- First test assembly for the framework (`Tests/Runtime`, PlayMode): tests covering save/load round-trip with a `Dictionary<,>` field, the known corruption modes, backup recovery, schema-version enforcement, the R3 event contract and disposal semantics. One corruption mode remains undetectable by design and is documented in `SaveEnvelopeCodec` (a structurally valid envelope holding a different type's payload). Consumers must add `"testables": ["com.sinkii09.uiframework"]` to their `manifest.json` to run them.
- Reliability hardening for the persistence system: `LocalFileStorageBackend` now sweeps orphaned `.tmp` files (left by a crash mid-write in a prior session) once on construction, and maintains a single rolling `<key>.json.bak` backup on every overwrite via `File.Replace`'s backup parameter. `JsonSaveService.LoadAsync<T>` transparently recovers from the backup (with a `Debug.LogWarning`) if the primary save exists but fails to deserialize; `DeleteAsync` removes the backup too, so deleted keys don't leak a `.bak` behind them.
- `ResourceCounter` control (`Runtime/Controls/Core/`) — icon + "current/max" label + button, joins the `Badge`/`IconLabel`/`ProgressBar` `UIControlBase` family. Button click exposed as `OnClickedAsObservable` (R3), same outward-event convention as `Draggable`/`DropZone`.
- `GameObject/UI/UIFramework/*` quick-create menu items (`Editor/Tools/MenuItems/CreateUIControlMenuItems.cs`) for `Badge`, `Icon Label`, `Progress Bar`, `Resource Counter` — pre-wired hierarchy + private field wiring, auto-creates a `Canvas`/`EventSystem` if the scene has none, matching Unity's own `GameObject > UI > Button` UX.

### Fixed
- **Silent save loss in `LoadAsync<T>`.** Newtonsoft only throws for *malformed* JSON — a present-but-wrong-shaped file (`{}`, `"null"`, empty, or a newer schema) deserialized to a null payload, which the service reported as "no save yet". The caller would start fresh and the next `SaveAsync` rotated the last good backup out, destroying the save with no log or exception. A present file that is not a valid envelope is now corruption: backup recovery is attempted, and if that fails it throws. Missing-file is the only path that still returns `null`.
- **`SchemaVersion` was written but never read**, so the envelope's forward-insurance bought nothing — the first schema change would have silently taken the path above. It is now enforced on load: newer than the running build throws `SaveSchemaVersionException` (and deliberately does *not* fall back to the backup, which is the player's own older progress); older logs a warning and loads as-is. There is still no migration engine, only the check.
- **A cancelled save left `OnSaveStarted` with no terminal event**, so a "Saving…" indicator bound to Started/Completed would hang forever. `OnSaveFailed` now also fires on cancellation, carrying the `OperationCanceledException`. On that path the event may arrive off the main thread — use `ObserveOnMainThread()` before touching UI.
- `LocalFileStorageBackend.ExistsAsync` performed synchronous main-thread file I/O and ignored its `CancellationToken`, contradicting the class's own "all file I/O runs off-thread" contract. All four operations now run on the thread pool and observe cancellation uniformly.
- `package.json` was missing a `com.unity.inputsystem` dependency entry despite `Runtime` hard-referencing `Unity.InputSystem` since 1.0.0 — added (also now required by the new `Editor.Tools` menu items).

### Changed
- **Breaking (but unreleased):** `SaveAsync` now throws `ArgumentNullException` on null data instead of writing a null payload — use `DeleteAsync` to remove a key. This is what makes a null payload on disk an unambiguous corruption signal at load time. The persistence system had no released consumers, so nothing existing can break.
- `JsonSaveService` implements `IDisposable` (VContainer disposes it on scope teardown, completing the three R3 subjects). `ISaveService` deliberately does *not* declare it. Publishing after disposal is a safe no-op, so an in-flight save at teardown completes silently rather than throwing.
- Saves serialize compactly in builds (`Formatting.None`) and stay indented in the editor — roughly half the file size and parse cost on device, unchanged readability while developing.

## [1.0.0] - 2026-05-31

### Added
- Initial release
- R3 Reactive MVVM (UIViewBase, ViewModelBase, R3 bindings)
- Navigation system (UINavigator, NavigationStack, UIStateMachine)
- Async loading and object pooling
- DOTween Pro transitions + Feel juicy UI integration
- VContainer DI integration with layered Canvas (UIRoot)
- Game lifecycle manager (AppStateMachine, SceneLoader)
- UI controls (tabs, safe area)
- Editor wizard for project scaffolding

### Tested against
- Unity 6000.4.0f1
- VContainer 1.18.0
- R3 1.3.1
- UniTask 2.5.11
- Addressables 2.6.0
- DOTween Pro (latest Asset Store)
- Feel / MoreMountains (latest)
