# PKForge iOS Port — Progress

Shared state for every agent working on the iOS port. **Read this before starting, update it before finishing.**

- Plan and rationale: [ios-port-plan.md](ios-port-plan.md)
- Project instructions: [`../AGENTS.md`](../AGENTS.md)
- Branch: `ios-port` — commit after each change or feature
- Last updated: 2026-12-04

## How to use this file

1. **Claim before you work.** Set the task's `Owner` to your agent name and `State` to `wip`, add a row to [Work log](#work-log), and commit that change on its own so a second agent sees the claim rather than starting the same task.
2. **One task per claim.** Do not hold two claims at once, and do not work on a task another agent owns.
3. **Append, don't rewrite.** New work-log entries go at the bottom. Never delete another agent's entry or renumber anything.
4. **Update the state** (`todo` → `wip` → `done` / `blocked`) and add the exit-criterion evidence when you finish.
5. **Concurrent edits:** this file is the only shared file. Keep each edit small and self-contained; if a write conflicts, re-read and reapply your single row rather than overwriting the file.
6. Keep prose in the [Work log](#work-log) rather than adding new sections.

### States

| State | Meaning |
|---|---|
| `todo` | Not started, free to claim |
| `wip` | Owned by the named agent, in progress |
| `blocked` | Owned, cannot proceed — say why in the work log |
| `done` | Exit criterion met and evidenced |
| `dropped` | Deliberately out of scope (see plan) |

**There is no local iOS build.** Windows cannot compile, AOT or sign the iOS target; `.github/workflows/ios.yml` on `macos-latest` is the only gate. Nothing iOS-side is "verified" until that job produces an IPA, and nothing behavioural is verified until it runs on the device.

## Overall status

| Phase | State | Owner | Exit criterion met |
|---|---|---|---|
| 0 — Prove the pipeline | `wip` | buffy | **no** — infrastructure landed, no IPA yet (needs Phase 1) |
| 1 — Multi-target cleanly | `todo` | — | no |
| 2 — Storage and save round-trip | `todo` | — | no |
| 3 — Save discovery | `todo` | — | no |
| 4 — Input, audio and layout | `todo` | — | no |
| 5 — AOT, trimming and startup | `todo` | — | no |
| 6 — Device verification | `todo` | — | no |

A phase is `done` only when every task in it is `done`.

---

## Phase 0 — Prove the pipeline

**Exit:** the IPA installs and launches in LiveContainer and reaches Home without crashing.

| # | Task | State | Owner | Evidence / notes |
|---|---|---|---|---|
| 0.1 | `net10.0-ios` TFM behind a condition | `done` | buffy | `TargetFrameworks` switched by `IncludeIosTarget`; per-TFM `RuntimeIdentifiers`; `SupportedOSPlatformVersion` 15.0; `AndroidLinkDescription` scoped to Android |
| 0.2 | `Platforms/iOS/` scaffolding | `done` | buffy | `AppDelegate.cs`, `Program.cs`, `Info.plist` (device family, orientations, `UIFileSharingEnabled`, `LSSupportsOpeningDocumentsInPlace`) |
| 0.3 | Stubs for the six services | `done` | buffy | `IosSaveFileAccess`, `IosDocumentPicker`, `IosFolderPicker`, `IosFolderFileAccess`, `IosMusicPlayer`, `IosEmulatorDetectionService`, `IosSecondaryDisplayHost`; registered under `#elif IOS` in `MauiProgram.cs` |
| 0.4 | `macos-latest` job producing an unsigned IPA | `done` | buffy | `.github/workflows/ios.yml`; publishes with `BuildIpa=true`, falls back to zipping `.app` into `Payload/` |
| 0.4a | Unblock the shared-code reference to `Platforms.Android.MusicPlayer` | `done` | buffy | `App.cs`: property and its three lifecycle calls guarded by `#if ANDROID` |
| 0.5 | IPA installs in LiveContainer and reaches Home | `blocked` | — | Needs an IPA. The iOS compile currently stops at the 18 unguarded files (Phase 1) |
| 0.6 | First CI run of `ios.yml` | `todo` | — | Expected to fail at Phase 1's files; record the first real error here |

**Known state:** the branch has not been compiled for either target. No .NET workloads are installed on the development machine, so nothing was built locally. CI is the first real check.

## Phase 1 — Multi-target cleanly

**Exit:** the CI job produces an IPA, and the Android APK is unchanged in behaviour.

Per-file guards, one task each — claim individually so two agents never edit the same file. See the plan's guard list for the API in use and the intended treatment.

| # | File | State | Owner |
|---|---|---|---|
| 1.1 | `Services/AppLog.cs` | `todo` | — |
| 1.2 | `Services/PerfTrace.cs` | `todo` | — |
| 1.3 | `Services/PaintClock.cs` | `todo` | — |
| 1.4 | `Services/VsyncLoop.cs` | `todo` | — |
| 1.5 | `Services/CryService.cs` | `todo` | — |
| 1.6 | `Services/GameSound.cs` | `todo` | — |
| 1.7 | `Services/WalkerSteps.cs` | `todo` | — |
| 1.8 | `Services/WalkerClosedCounting.cs` | `todo` | — |
| 1.9 | `Services/AchievementService.cs` | `todo` | — |
| 1.10 | `Services/AppDataTransfer.cs` | `todo` | — |
| 1.11 | `Services/AppUpdateService.cs` | `todo` | — |
| 1.12 | `Views/CapsuleSkin.cs` | `todo` | — |
| 1.13 | `Views/WidgetMenu.cs` | `todo` | — |
| 1.14 | `Views/HomePage.cs` | `todo` | — |
| 1.15 | `Views/PokeparkPage.cs` | `todo` | — |
| 1.16 | `Views/Kit.cs` | `todo` | — |
| 1.17 | `Views/BadAppleEgg.cs` | `todo` | — |
| 1.18 | `App.cs` (soft-input config + `Trace`) | `todo` | — |

Supporting tasks:

| # | Task | State | Owner | Notes |
|---|---|---|---|---|
| 1.19 | Check the `DiagnosticBuild` block for Android-only properties | `todo` | — | `EmbedAssembliesIntoApk`, `AndroidStoreUncompressedFileExtensions` |
| 1.20 | Remove the widgets from the iOS build path | `todo` | — | Guard the trio + `WidgetMenu` entry |
| 1.21 | First green IPA from `ios.yml` | `todo` | — | Record the run URL |

## Phase 2 — Storage and save round-trip

**Exit:** open a save from Files, edit one Pokémon, write back, emulator loads it.

| # | Task | State | Owner | Notes |
|---|---|---|---|---|
| 2.1 | `IosSaveFileAccess` over `NSFileManager` | `todo` | — | Temp file in the same directory, then replace |
| 2.2 | `IosDocumentPicker` | `todo` | — | `UIDocumentPickerViewController`, security scope |
| 2.3 | Round-trip a real save end to end | `todo` | — | Restore points and `SafeSaveWriter` must work unchanged |

## Phase 3 — Save discovery

**Exit:** automatic detection finds saves for at least two emulators in LiveContainer.

| # | Task | State | Owner | Notes |
|---|---|---|---|---|
| 3.1 | **Probe A2/A3** | `todo` | — | Blocking: enumerate `Data/Application/*/Documents` from inside a guest and confirm returned paths are real |
| 3.2 | `IosFolderPicker` / `IosFolderFileAccess` | `todo` | — | Bookmark only for folders outside LiveContainer |
| 3.3 | `IosEmulatorDetectionService` walking guest containers | `todo` | — | Reuse `EmulatorSaveHeuristics`, `ThreeDsSaveLayout`, `SaveNoise` unchanged |
| 3.4 | Verify detection for two emulators | `todo` | — | Record emulator names and versions |

## Phase 4 — Input, audio and layout

**Exit:** all ~144 view files render on iPhone and iPad with no Android-only path.

| # | Task | State | Owner | Notes |
|---|---|---|---|---|
| 4.1 | Gamepad routing via `GCController` | `todo` | — | Replaces `KeyEvent` + hat-repeat; largest item |
| 4.2 | `VsyncLoop` → `CADisplayLink` | `todo` | — | |
| 4.3 | Audio: `IosMusicPlayer`, `CryService`, `GameSound` | `todo` | — | `AVAudioPlayer` / `AVAudioSession` |
| 4.4 | `CapsuleSkin` iOS handler, or default styling | `todo` | — | |
| 4.5 | Safe areas, fonts, `UiScaleSetting`, `StatusToast` | `todo` | — | No `Toast`; reuse the Skia overlay |
| 4.6 | Render pass over all view files | `todo` | — | Evidence: list of screens checked |

## Phase 5 — AOT, trimming and startup

**Exit:** acceptable cold start, no `MissingMethodException` through legality/bank/editor.

| # | Task | State | Owner | Notes |
|---|---|---|---|---|
| 5.1 | Release AOT and trim configuration | `todo` | — | |
| 5.2 | Linker descriptors for PKHeX.Core / AutoMod | `todo` | — | |
| 5.3 | Scope `TreatWarningsAsErrors` per-TFM for linker warnings | `todo` | — | Comment why; never weaken shared projects |
| 5.4 | Measure cold start with `PerfTrace` | `todo` | — | Record the number, not "acceptable" |
| 5.5 | Smoke-test legalize, transfer, bank deposit under trimming | `todo` | — | Where missing metadata surfaces |

## Phase 6 — Device verification

**Exit:** the plan's feature table signed off on device.

| # | Task | State | Owner | Notes |
|---|---|---|---|---|
| 6.1 | Device test matrix below | `todo` | — | Pass/fail per row |
| 6.2 | Restore points, QR export/import | `todo` | — | |
| 6.3 | Mystery gift injection, cross-gen transfer | `todo` | — | Real saves |
| 6.4 | Pokéwalker steps via `CMPedometer`, incl. closed-app history | `todo` | — | |
| 6.5 | Feature sign-off against the parity table | `todo` | — | |

---

## Device test matrix

Fill in on the target device once an IPA exists. Record device, iOS version and LiveContainer version with the results.

| # | Check | Assumption | State | Result |
|---|---|---|---|---|
| D1 | App launches under LiveContainer and reaches Home | A5 | `todo` | — |
| D2 | Bank entry survives relaunch | A4 | `todo` | — |
| D3 | Enumerate `Data/Application/*/Documents` from inside a guest | A2/A3 | `todo` | — |
| D4 | Save discovery for emulator #1 | A1 | `todo` | — |
| D5 | Save discovery for emulator #2 | A1 | `todo` | — |
| D6 | Open, edit, write back, emulator loads the save | — | `todo` | — |
| D7 | Restore point created before a write, and restorable | — | `todo` | — |
| D8 | Legalize (AutoMod) under trimming | risk 3 | `todo` | — |
| D9 | Cross-generation transfer | risk 3 | `todo` | — |
| D10 | Mystery gift injection | — | `todo` | — |
| D11 | Gamepad: menus, boxes, editor | risk 5 | `todo` | — |
| D12 | Layout: iPhone portrait, iPhone landscape, iPad | risk 6 | `todo` | — |
| D13 | Cold start time | risk 4 | `todo` | — |
| D14 | QR export/import | — | `todo` | — |
| D15 | Pokéwalker steps, including while the app was closed | — | `todo` | — |

---

## Upstream merge log

The port started from `main`. Track every merge or rebase, and note upstream features that arrived Android-only and still need porting.

| Date | From | Conflicts | Android-only features that now need porting |
|---|---|---|---|
| 2026-12-04 | `main` at branch creation | — | Baseline; nothing outstanding |

## Dropped — do not implement

| Item | Why |
|---|---|
| Home-screen widgets (`HomeWidgets`, `PokeparkWidget`, `LiveParkWidget`, `WidgetHost`, `AppShortcuts`) | LiveContainer cannot register app extensions |
| Dual-screen / `ISecondaryDisplayHost` behaviour | Single-screen decision; no-op implementation only |
| `AppUpdateService` | Rebuild and reinstall instead |

## Open questions

Record decisions here when an assumption is settled, so later agents do not re-litigate.

| # | Question | Status | Answer |
|---|---|---|---|
| Q1 | Does a trimmed AOT MAUI app run under LiveContainer? | open | — |
| Q2 | Do LiveContainer's hooks leave foreign absolute paths alone? | open | — |
| Q3 | Is trimming survivable for PKHeX.Core and AutoMod? | open | — |
| Q4 | Which emulators expose saves usefully inside LiveContainer? | open | — |
| Q5 | Does `dotnet publish -p:BuildIpa=true` still pack an IPA on the current SDK, or is the `Payload/` fallback needed every time? | open | — |
| Q6 | Does the iOS target need `TrimMode` overrides before it will start? | open | — |

---

## Work log

Append-only, newest at the bottom. One row per claim, state change or finding.

| Date | Agent | Task | What happened |
|---|---|---|---|
| 2026-12-04 | planning | — | Plan written. Nothing implemented; every task `todo`. |
| 2026-12-04 | buffy | 0.1–0.4a | Branch `ios-port` created. iOS TFM added behind `IncludeIosTarget`; `Platforms/iOS/` scaffolding and seven service stubs added; `MauiProgram` registers them under `#elif IOS`; `App.cs` music references guarded; `.github/workflows/ios.yml` added. Verified: csproj and Info.plist are well-formed XML, `ios.yml` parses as YAML. **Not verified: nothing was compiled** — no .NET workloads are installed on this machine, and the iOS target cannot build on Windows in any case. |
| 2026-12-04 | buffy | 0.5 | Left `blocked`: the iOS compile stops at the 18 unguarded files, so no IPA exists yet. Phase 1 is the unblocker. |
