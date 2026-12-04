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
| 1 — Multi-target cleanly | `wip` | buffy | **no** — all 18 files guarded and structurally checked; no IPA yet (CI has not run) |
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
| 0.6 | First CI run of `ios.yml` | `done` | buffy | [Run 47255139098](https://github.com/JackRipper-Rips/PKForge/actions/runs/47255139098) on `macos-latest`: failed at the Xcode check, before any source file was compiled. Details in the work log |

**Known state:** the branch has not been compiled for either target. No .NET workloads are installed on the development machine, so nothing was built locally. CI is the first real check. Phase 1's guards have been checked for structural balance only — that is not a compile.

## Phase 1 — Multi-target cleanly

**Exit:** the CI job produces an IPA, and the Android APK is unchanged in behaviour.

Per-file guards, one task each — claim individually so two agents never edit the same file. See the plan's guard list for the API in use and the intended treatment.

| # | File | State | Owner | Treatment |
|---|---|---|---|---|
| 1.1 | `Services/AppLog.cs` | `done` | buffy | Already guarded from branch creation; verified, no change |
| 1.2 | `Services/PerfTrace.cs` | `done` | buffy | Already fully guarded; verified, no change |
| 1.3 | `Services/PaintClock.cs` | `done` | buffy | `On` is the Android value under `#if ANDROID`, `false` otherwise |
| 1.4 | `Services/VsyncLoop.cs` | `done` | buffy | Split: `Choreographer` on Android, dispatcher timer on iOS |
| 1.5 | `Services/CryService.cs` | `done` | buffy | Already guarded with `#else` stubs; verified, no change |
| 1.6 | `Services/GameSound.cs` | `done` | buffy | Rewritten: `SoundPool` behind `#if ANDROID`; iOS logs and stays silent |
| 1.7 | `Services/WalkerSteps.cs` | `done` | buffy | Already guarded with `#else` stubs; verified, no change |
| 1.8 | `Services/WalkerClosedCounting.cs` | `done` | buffy | Already guarded; verified, no change |
| 1.9 | `Services/AchievementService.cs` | `done` | buffy | Already guarded with `#else`; verified, no change |
| 1.10 | `Services/AppDataTransfer.cs` | `done` | buffy | `#if ANDROID` reads `SharedPreferences`; iOS returns none and warns on restore |
| 1.11 | `Services/AppUpdateService.cs` | `done` | buffy | `using Android.App` guarded; `CanInstallUpdates` false on iOS |
| 1.12 | `Views/CapsuleSkin.cs` | `done` | buffy | Android block already guarded; added the `#else` `Register()` so `MauiProgram` resolves |
| 1.13 | `Views/WidgetMenu.cs` | `done` | buffy | Preview render guarded; iOS draws the rows with no widget picture |
| 1.14 | `Views/HomePage.cs` | `done` | buffy | `BlockNativeFocus` and `AttachPress` guarded (iOS taps via a recognizer); two `Android.Util.Log` calls now go through `AppLog` |
| 1.15 | `Views/PokeparkPage.cs` | `done` | buffy | Already guarded; verified, no change |
| 1.16 | `Views/Kit.cs` | `done` | buffy | Already guarded; verified, no change |
| 1.17 | `Views/BadAppleEgg.cs` | `done` | buffy | Rewritten: song and music ducking guarded; iOS plays the picture on its own clock |
| 1.18 | `App.cs` (soft-input config + `Trace`) | `done` | buffy | `Trace` and `Music` already guarded; the soft-input call is cross-platform MAUI API; no change |
| 1.22 | `Views/MusicMenu.cs` | `done` | buffy | Found by the post-guard sweep: the `Platforms.Android.MusicPlayer` pattern match is guarded |
| 1.23 | `Views/SecondScreenBoxPage.cs` | `done` | buffy | Found by the sweep: `Java.Lang.Exception` in the dismiss catch moved into `IsDismissFailure`, guarded per platform |
| 1.24 | `Views/WidgetMenu.cs` (catch filter) | `done` | buffy | Found by the sweep: a second unguarded site, `Java.Lang.Exception` in `OfferOnceAsync`'s catch filter |
| 1.25 | `Platforms/iOS/Info.plist` — app icon set name | `todo` | — | **The first failure in the port's own files** (run 47259420494): `XSAppIconAssets` (line 38) points at `Assets.xcassets/appicon.appiconset`, but `MauiIcon` (csproj line 51) builds the set from `Resources/AppIcon/pkforge.png`, so the generated set is named `pkforge` and `actool` reports *no matching app icon set named "appicon"*. Point the plist at `Assets.xcassets/pkforge.appiconset`, or give the item `Link="Resources/AppIcon/appicon.png"`. Separately: the source is 180x180, and iOS wants a 1024 square source for the marketing icon — expect the next complaint there. |

Supporting tasks:

| # | Task | State | Owner | Notes |
|---|---|---|---|---|
| 1.19 | Check the `DiagnosticBuild` block for Android-only properties | `todo` | — | `EmbedAssembliesIntoApk`, `AndroidStoreUncompressedFileExtensions` |
| 1.20 | Remove the widgets from the iOS build path | `todo` | — | Guard the trio + `WidgetMenu` entry |
| 1.21 | First green IPA from `ios.yml` | `blocked` | buffy | The toolchain is now **solved** (run 47259420494): SDK 10.0.404 + workload set 10.0.401 (iOS 26.5.10318) + the image's default Xcode 26.6. Restore, all six library projects and the asset build run. It now stops in `actool` on a **port-owned** fault: no app icon set named `appicon` — see 1.25. |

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
| 2026-12-04 | buffy | 1.1–1.18 | All 18 files guarded. Nine already carried their guards from branch creation (`AppLog`, `PerfTrace`, `CryService`, `WalkerSteps`, `WalkerClosedCounting`, `AchievementService`, `PokeparkPage`, `Kit`, `App.cs`) and were only verified. Nine needed edits: `GameSound`, `VsyncLoop`, `PaintClock`, `BadAppleEgg`, `AppDataTransfer`, `AppUpdateService`, `CapsuleSkin`, `WidgetMenu`, `HomePage`. Behaviour is kept where the API allows: on iOS the easter egg plays silently on its own clock, the shelf taps through a recognizer, and the widget menu shows its rows without a preview. Verified: a throwaway checker confirmed every one of the 18 balances its braces, parens and brackets with `ANDROID` both defined and undefined. **Not verified: nothing was compiled** — still no workloads locally, and iOS cannot build on Windows. CI is the first real check. |
| 2026-12-04 | buffy | 1.22–1.24 | Rather than trust the 18-file list, a throwaway sweep stripped every `#if ANDROID` block from `src/PKForge.App` and re-scanned for Android references. It found three files the list missed: `MusicMenu.cs` (a `Platforms.Android.MusicPlayer` pattern match), `SecondScreenBoxPage.cs` and `WidgetMenu.cs` (`Java.Lang.Exception` inside catch filters, which cannot be guarded in place). All three are now guarded. The sweep now finds no unguarded Android reference outside `Platforms/Android`; its only remaining hit is a `HomePage` string literal that mentions `Android/data/` as guidance text, which compiles. The same sweep reports four untouched files as unbalanced with and without guards (`PokeparkDaycareService`, `BoxBrowserViewModel`, `EggEditor`, `MonSummaryView`), which is the checker's own lexing limit around interpolated strings, not a code fault. |
| 2026-12-04 | buffy | 1.21 attempt A | Selected `/Applications/Xcode_26.0.app` (run 47256373351): the step itself succeeded, but that app is an incomplete install — `xcrun` cannot find `actool` because `.../Xcode_26.0.app/.../MacOSX.sdk` does not exist. So option A cannot work on this image, whatever the pack wants. |
| 2026-12-04 | buffy | 1.21 → 1.25 | Run 47259420494 with the pinned toolchain (SDK 10.0.404, Xcode 26.6, iOS pack **26.5.10318**): restore, the six library projects and the asset step all ran, and the build then stopped in `actool` with `None of the input catalogs contained a matching stickers icon set, app icon set, or icon stack named "appicon"`. The cause is ours: `Platforms/iOS/Info.plist:38` declares `Assets.xcassets/appicon.appiconset` while `MauiIcon` names the generated set after its file (`pkforge`). Recorded as 1.25. **Caveat: this is an asset-name fault, not C#** — `actool` runs before the app's own compile, so Phase 1's guards are still unexercised. |
| 2026-12-04 | buffy | 1.21 root cause | The workflow asked for `dotnet-version: 10.0.x`, but the image's .NET 11 SDK won, so `dotnet workload install maui-ios` installed workload set 11.0.100.1 (iOS 27.2 manifests). A `net10.0-ios` target under that set still resolves the **iOS 26.0 pack**, hence the Xcode 26.0 demand. Pinned `global.json` to SDK 10.0.404 and the workload set to 10.0.401 (iOS 26.5.10318, which requires Xcode 26.6 — the image default). Added a step that prints `dotnet --version` and `xcodebuild -version` so the next reader sees the pairing instead of inferring it. |
| 2026-12-04 | buffy | 0.6 | `origin` is now `JackRipper-Rips/PKForge`; `sofianeelhor/PKForge` is kept as `upstream`. `ios-port` pushed, and `push:` triggered [ios.yml run 47255139098](https://github.com/JackRipper-Rips/PKForge/actions/runs/47255139098). It failed after 90 s at step 5 (`dotnet publish`) — **before compiling any source**: `error : This version of .NET for iOS (26.0.11017) requires Xcode 26.0. The current version of Xcode is 26.6.` from `Xamarin.Shared.Sdk.targets(2382,3)`. Restore and the six platform-free projects all built (`Domain`, `Infrastructure`, `Chrome`, `PKHeX.Core`, `AutoMod`, `Engine`); `PKForge.App` never reached the compiler. **So no file in `src/PKForge.App` is implicated, and none of Phase 1's guards have been exercised yet.** The file to blame is `.github/workflows/ios.yml`: it asks for whatever `macos-latest` happens to be running. |
| 2026-12-04 | buffy | 1.21 | `blocked` on that mismatch, not on the port. Nothing further can be learned about the guards until the job reaches the compiler. |
| 2026-12-04 | buffy | 1.20 | Partly done: `WidgetMenu`'s preview is guarded, so the menu renders without a widget picture on iOS. The widget trio (`HomeWidgets`, `PokeparkWidget`, `LiveParkWidget`, `WidgetHost`) still needs its own guard pass; left `todo`. |
