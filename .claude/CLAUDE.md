# Sinkii09 UI Framework — Claude context

Unity 6 UPM package (`com.sinkii09.uiframework`): reactive MVVM UI on VContainer (DI), UniTask (async), R3 (reactive),
DOTween Pro (animation). Consumed by game projects through a git tag pin (`…uiframework.git#vX.Y.Z`). This repo is
**public**: never commit secrets, personal paths, or names of private projects.

## Layout
| Folder | Holds |
|---|---|
| `Runtime/Core/` | Animation, Config, DI, Events, Interfaces, Lifecycle (game states), Loading, Mobile, MVVM (views, view models, factory), Navigation (`UINavigator`, back button), Notification, Persistence, Rendering, Tooltip |
| `Runtime/Controls/` | Collections (RecyclerView, cell pool), Core, Tabs |
| `Runtime/Audio/` | Data, Engine (pure), UI, Unity layer |
| `Runtime/Tutorial/` | Data, Engine (pure, re-entrant), Shaders, Unity layer |
| `Runtime/Juice/`, `Runtime/Utilities/`, `Runtime/Plugins/WebGL/` | feedback effects, helpers, WebGL bridge |
| `Runtime/Testing/` | `Sinkii09.UIFramework.Testing` (Editor-only test helper: `Gen`, `Property.ForAll`, `StatefulProperty.Check`, `[Invariant]`) |
| `Editor/` | Installer, Tools (Audio, Codegen, Inspectors, MenuItems, Templates, Tutorial, Wizards) |
| `Tests/Editor/` | EditMode tests (`Sinkii09.UIFramework.Tests.Editor`), incl. `Verification/` architecture tests |
| `Tests/Runtime/` | PlayMode tests (`Sinkii09.UIFramework.Tests`) |
| `Tests/Verification/` | `verification-map.md` (every Runtime folder's invariants) + `verification-baseline.txt` (frozen debt, protected) |
| `Samples~/` | importable samples (ignored by Unity until imported) |

## Knowledge base
The maintainer's Obsidian vault (`<vault-root>/UIFramework/`, index `00 - UIFramework MOC.md`) holds one note per area:
Core View Layer, ViewModel Layer, UINavigator, UIViewFactory & Scopes, GameLifecycleManager, Animation & Transitions,
Binding Extensions, DI Setup, Patterns, Known Gotchas, Verification, and per-system notes (Audio, Tutorial, Tooltip,
Notification, Persistence, Back Button, UI Controls, Juice & Feedback, View Policy & Caching, …).
In an interactive session, read the matching note before a change and update it in the same task. Unattended runs
cannot reach the vault: they rely on this file, the code and the tests.

## Rules that bite
- Pure logic lives in plain C# (Engine/Data folders); MonoBehaviours are thin. No business logic in `Awake`/`Start`.
- `async` methods end in `Async`, return `UniTask`; no `async void` except Unity event handlers. Honour cancellation tokens.
- No allocations in per-frame paths; no LINQ in hot paths.
- Every new file needs its Unity `.meta` committed (consumers install the package read-only; a file without `.meta` is ignored there).
- Public API changes are a red zone: keep backwards compatibility or note the break in `CHANGELOG.md`.
- Red zones (always the full plan → review → implement → review cycle): persistence, state machines, async ordering /
  re-entrancy, public API, IL2CPP/stripping-sensitive code (reflection, generics over value types).

## Verification
- Every Runtime folder has rows in `Tests/Verification/verification-map.md`. A rule over inputs → property test
  (`Property.ForAll`); order of events matters → stateful test (`StatefulProperty.Check`); one known case → example.
- Each covering test carries `[Invariant("<ID>")]`. `VerificationMapArchitectureTests` fails on a folder without rows,
  a `covered` row without a test, a test with an unknown ID, or a new `pending` row.
- Never edit `verification-baseline.txt` (pending IDs may only be removed, by the maintainer), never weaken a test
  (`[Ignore]`, `Assert.Pass`, deleting, moving a row to `none:`) to make something pass.
- `UIF_PBT_SEED=<n>` reproduces a property failure; `UIF_PBT_EXPLORE=1` uses fresh seeds.

## Testing
The package is tested inside a host Unity project that pins it with `file:` and lists it in `testables` (the host
supplies DOTween Pro and Feel, which cannot live in this public repo). EditMode runs with `-nographics`, PlayMode
without; never pass `-quit` with `-runTests`. Unattended runs get a fixed wrapper command in their task prompt.

## Git and releases
- Conventional commits: `feat(scope):`, `fix(scope):`, `test(scope):`, `refactor(scope):`, `docs(scope):`.
- Behaviour changes go under `## [Unreleased]` in `CHANGELOG.md`.
- Only the maintainer bumps `package.json` versions, tags `vX.Y.Z` and releases. Never tag, never push to `main`.
