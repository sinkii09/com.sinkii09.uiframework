# Verification map — UIFramework

Every folder under `Runtime/` that holds .cs files has its own rows: the rules that must always hold there, and how
they are checked. `VerificationMapArchitectureTests` (EditMode) fails when a folder has no row, a `covered` row has no
test marked `[Invariant("<ID>")]`, a marked test points at an unknown ID, a new `pending` row appears, or a pending
folder gains a file without a new `covered`/`none` row. Baseline of the old debt: `verification-baseline.txt`
(protected; pending IDs may only be removed). How to write the tests: vault `UIFramework/Verification.md`.

- **Kind:** property (generated inputs) · stateful (random command sequences against a model) · example (fixed cases) · static (compile/architecture check).
- **Status:** covered · pending (baseline debt only) · none: <reason>.

| ID | Module | Invariant | Kind | Status |
|---|---|---|---|---|
| UIF-ROOT-00 | (root) | Assembly attributes only, no behaviour | static | none: AssemblyInfo.cs holds InternalsVisibleTo attributes only |
| UIF-AUDIO-00 | Audio | Invariants not listed yet (framework verification project) | example | pending |
| UIF-AUDIO-DATA-00 | Audio/Data | Invariants not listed yet (framework verification project) | example | pending |
| UIF-AUDIO-ENGINE-00 | Audio/Engine | Invariants not listed yet (framework verification project) | example | pending |
| UIF-AUDIO-UI-00 | Audio/UI | Invariants not listed yet (framework verification project) | example | pending |
| UIF-AUDIO-UNITY-00 | Audio/Unity | Invariants not listed yet (framework verification project) | example | pending |
| UIF-CONTROLS-COLLECTIONS-00 | Controls/Collections | Invariants not listed yet (framework verification project) | example | pending |
| UIF-CONTROLS-COLLECTIONS-01 | Controls/Collections | Through any rent/recycle/flush sequence every cell is live or pooled exactly once (no leak, no double recycle) | property | covered |
| UIF-CONTROLS-CORE-00 | Controls/Core | Invariants not listed yet (framework verification project) | example | pending |
| UIF-CONTROLS-TABS-00 | Controls/Tabs | Invariants not listed yet (framework verification project) | example | pending |
| UIF-CORE-ANIMATION-00 | Core/Animation | Invariants not listed yet (framework verification project) | example | pending |
| UIF-CORE-ANIMATION-PATTERNWIPE-00 | Core/Animation/PatternWipe | Invariants not listed yet (framework verification project) | example | pending |
| UIF-CORE-CONFIG-00 | Core/Config | Invariants not listed yet (framework verification project) | example | pending |
| UIF-CORE-DI-00 | Core/DI | Invariants not listed yet (framework verification project) | example | pending |
| UIF-CORE-EVENTS-00 | Core/Events | Invariants not listed yet (framework verification project) | example | pending |
| UIF-CORE-EVENTS-01 | Core/Events | NullSafeAreaProvider.SafeArea is the full-screen Rect(0, 0, Screen.width, Screen.height), never Rect.zero | example | covered |
| UIF-CORE-EVENTS-02 | Core/Events | NullSafeAreaProvider.OnChanged gives every subscriber exactly one value (SafeArea), then completes without error | example | covered |
| UIF-CORE-EVENTS-03 | Core/Events | SafeAreaProvider after Awake reports Screen.safeArea, and OnChanged replays that value once to each subscriber and stays open | example | covered |
| UIF-CORE-EVENTS-04 | Core/Events | Destroying a SafeAreaProvider completes OnChanged for existing subscribers, without error or an extra value | example | covered |
| UIF-CORE-EVENTS-05 | Core/Events | A SafeAreaProvider re-measure (OnRectTransformDimensionsChange) with Screen.safeArea unchanged keeps SafeArea equal to it and emits nothing on OnChanged | example | covered |
| UIF-CORE-INTERFACES-00 | Core/Interfaces | Invariants not listed yet (framework verification project) | example | pending |
| UIF-CORE-LIFECYCLE-00 | Core/Lifecycle | Invariants not listed yet (framework verification project) | example | pending |
| UIF-CORE-LIFECYCLE-STATES-00 | Core/Lifecycle/States | Invariants not listed yet (framework verification project) | example | pending |
| UIF-CORE-LOADING-00 | Core/Loading | Invariants not listed yet (framework verification project) | example | pending |
| UIF-CORE-MOBILE-00 | Core/Mobile | Invariants not listed yet (framework verification project) | example | pending |
| UIF-CORE-MVVM-00 | Core/MVVM | Invariants not listed yet (framework verification project) | example | pending |
| UIF-CORE-MVVM-01 | Core/MVVM | A failed view create rethrows its original exception to the creating caller and to every caller that joined it (a failing cleanup is logged, never swapped in), and UniTask never reports it as unobserved | example | covered |
| UIF-CORE-MVVM-02 | Core/MVVM | A create that fails at any step, the cached view's reset included, clears its in-flight entry, so later creates of that view type run | example | covered |
| UIF-CORE-NAVIGATION-00 | Core/Navigation | Invariants not listed yet (framework verification project) | example | pending |
| UIF-CORE-NOTIFICATION-00 | Core/Notification | Invariants not listed yet (framework verification project) | example | pending |
| UIF-CORE-PERSISTENCE-00 | Core/Persistence | Invariants not listed yet (framework verification project) | example | pending |
| UIF-CORE-PERSISTENCE-01 | Core/Persistence | `AutoSaveScheduler.FlushAsync` while a write of a key is in flight waits for that write without throwing, and a following flush writes the state marked meanwhile | example | covered |
| UIF-CORE-PERSISTENCE-02 | Core/Persistence | An in-flight autosave write that fails surfaces to the waiting `FlushAsync` and to Tick's logger, and leaves the key dirty so the retry lands | example | covered |
| UIF-CORE-RENDERING-00 | Core/Rendering | Invariants not listed yet (framework verification project) | example | pending |
| UIF-CORE-TOOLTIP-00 | Core/Tooltip | Invariants not listed yet (framework verification project) | example | pending |
| UIF-JUICE-00 | Juice | Invariants not listed yet (framework verification project) | example | pending |
| UIF-TESTING-01 | Testing | The same seed generates the same cases, so every failure is reproducible | property | covered |
| UIF-TESTING-02 | Testing | A failing property shrinks to a minimal case: ints to the boundary, lists to the fewest items, Map through its source | property | covered |
| UIF-TESTING-03 | Testing | A failing command sequence shrinks to the fewest steps and reports the steps that ran | stateful | covered |
| UIF-TESTING-04 | Testing | The map parser rejects bad IDs, duplicate IDs, unknown kinds and statuses | example | covered |
| UIF-TUTORIAL-DATA-00 | Tutorial/Data | Invariants not listed yet (framework verification project) | example | pending |
| UIF-TUTORIAL-ENGINE-00 | Tutorial/Engine | Invariants not listed yet (framework verification project) | example | pending |
| UIF-TUTORIAL-UNITY-00 | Tutorial/Unity | Invariants not listed yet (framework verification project) | example | pending |
| UIF-UTILITIES-00 | Utilities | Invariants not listed yet (framework verification project) | example | pending |
| UIF-UTILITIES-01 | Utilities | FormatTime(t) for t in [0, 359999] prints m:ss with two-digit seconds 00-59 and m*60+ss == floor(t); negative t prints 0:00 | property | covered |
| UIF-UTILITIES-02 | Utilities | FormatTimeLong(t) for t in [0, 359999] equals FormatTime(t) below one hour, else h:mm:ss with two-digit minutes and seconds and h*3600+mm*60+ss == floor(t) | property | covered |
| UIF-UTILITIES-03 | Utilities | FormatBadgeCount(count, cap) for cap in [1, 999] and count in [0, 2000] prints count when count <= cap, else {cap}+; default cap is 99 | property | covered |
