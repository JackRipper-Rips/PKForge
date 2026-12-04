# PKForge iOS Port Plan

**Status:** Phase 0 landed. The iOS target exists and builds in CI; it does not compile yet because 18 files still call Android APIs (Phase 1).
**Branch:** `ios-port`
**Progress tracker:** [ios-port-progress.md](ios-port-progress.md)
**Scope:** a personal, sideloaded iOS/iPadOS build of PKForge, installed via LiveContainer.
**Out of scope:** App Store distribution, dual-screen support, home-screen widgets.

---

## Verdict

Feasible, and the architecture is already shaped for it. PKForge splits along exactly the seam a port needs: the save engine, legality, bank, infrastructure and design system are pure .NET with no platform coupling, and every platform-specific capability already sits behind a Domain interface.

Three things need real work: **18 platform guards**, **six service implementations**, and the **input/compositor layer**. Everything else is execution.

## Decisions this plan rests on

| Decision | Consequence |
|---|---|
| No App Store; personal use only | GPLv3 obligations never trigger, because there is no distribution. Modifying PKHeX.Core locally is fine, and no CLA or relicensing question arises. No App Review, so guideline 5.2 IP risk is moot. |
| Single screen only | Dual-screen support is dropped. `ISecondaryDisplayHost.IsAvailable == false` already degrades correctly — the codebase was written for single-screen devices. |
| Installed via LiveContainer | All guest apps share LiveContainer's sandbox, so emulator saves are reachable by absolute path. This removes the hardest iOS blocker. |
| Widgets dropped | LiveContainer cannot register app extensions, and WidgetKit widgets are app extensions. Not a trade-off — a platform impossibility. |
| Built on Windows | Source compiles on a `macos-latest` CI runner; the IPA is signed and installed on Windows. No Mac is owned or needed. |

## Branch and commit policy

All port work happens on **`ios-port`**, never on `main`.

- **Commit after each change or feature.** A phase is many commits, not one: the TFM switch, each guard, each service, each workflow edit.
- **Do not push or merge to `main`** unless asked. Do not rewrite history another agent may be building on.
- **Expect to merge from `main`.** The original project keeps moving; new upstream features arrive Android-only and are tasks for the phase that owns that area, not regressions. Never drop an upstream change just to make the iOS build pass — record it as a known gap.
- Android does not have to stay green on this branch, but every change should stay *mergeable*: prefer an interface or an `#if` over deleting Android behaviour.

## What already ports untouched

| Project | Lines | Platform coupling |
|---|---|---|
| `PKForge.Domain` | 25,625 | none |
| `PKForge.Engine` (+ pinned PKHeX.Core, AutoMod compiled from source) | 39,079 | none |
| `PKForge.Infrastructure` | 4,596 | none |
| `PKForge.Chrome` (design system, pure Skia) | 22,285 | none |
| `PKForge.App` views/services | ~61,000 | incidental |

~91.6k of 157k lines have zero platform coupling. The app has **no XAML** — all UI is C# plus SkiaSharp (131 `SKCanvasView`s across 59 files). `SkiaSharp` 3.116.1, `ZXing.Net` 0.16.10 and `CommunityToolkit.Mvvm` 8.4.0 all support iOS, and the 53 MB of `MauiAsset` content carries over as-is.

A positive AOT signal: no `Reflection.Emit`, `Expression.Compile`, `Assembly.Load` or `dynamic` anywhere in `src` or in `PKHeX.Core`. iOS forbids JIT, so this is the usual cause of port failures and it is absent here.

## Feature parity

Everything works on iOS except widgets, given the single-screen decision.

| Feature | Status |
|---|---|
| Editor, one-tap legalize, cross-gen transfers, bank, living dex, autopilot, mystery gifts, bag, item bank, trainer, RNG, batch edit, breeding, Pokédex, Nuzlocke, battle tools, 94 achievements, 50+ themes, saves/snapshots/Hall of Fame, Showdown + QR, ROM hacks, HaX/Hardcore, restore points, Poképark logic | Ports as-is |
| Dual-screen second panel | Dropped by decision |
| Home-screen widgets | **Dropped — impossible under LiveContainer** |
| Pokéwalker step counting | Works. `CMPedometer` returns historical step data, so steps taken while the app was closed are still recoverable. The notification and step LCD go away. |
| Gamepad | Works via `GCController` (MFI / PS / Xbox controllers). Android key-event routing must be rewritten. |
| Emulator save discovery | Works, because both apps share LiveContainer's sandbox. |
| Self-update | Removed. You rebuild and reinstall. |

---

## How the build works

The .NET iOS build cannot run on Windows: Microsoft's own docs state that MAUI iOS builds require Apple's build tools, which only run on a Mac. The `ios` workload does install on win-x64 and ships a `microsoft.ios.windows.sdk` pack, but that pack is the Windows-side driver for forwarding a build to a remote Mac over SSH — not a local toolchain. There is no arm64-ios AOT cross-compiler for Windows.

The reusable insight from `NXNativeWindows` is the *second* half of that workflow, which already works on the owner's machine and is identical for a MAUI app: **build an unsigned IPA elsewhere, then sign and install it on Windows.** NXNative's `macho_sign.py` and `xcrun.py` are not useful here — they replace macOS tools at the subprocess boundary for a natively `clang`-compiled Mach-O, which a MAUI app is not.

The target is opt-in so a Windows checkout still restores and builds:

```xml
<!-- src/PKForge.App/PKForge.App.csproj -->
<TargetFrameworks>net10.0-android</TargetFrameworks>
<TargetFrameworks Condition="'$(IncludeIosTarget)' == 'true'">net10.0-ios</TargetFrameworks>
```

```bash
# macOS only
dotnet publish src/PKForge.App/PKForge.App.csproj \
  -f net10.0-ios -c Release \
  -p:IncludeIosTarget=true -p:RuntimeIdentifier=ios-arm64 \
  -p:BuildIpa=true -p:EnableCodeSigning=false
```

`.github/workflows/ios.yml` runs exactly this on `macos-latest` and uploads `PKForge-ios-unsigned.ipa`, falling back to zipping the `.app` into `Payload/` if the SDK does not pack an IPA itself.

### Verifying the iOS build

**There is no local verification on Windows.** The iOS target cannot be compiled, linked, AOT'd or signed there. The CI job is the only gate:

```bash
gh workflow run ios.yml      # or: git push origin ios-port
```

Consequences to keep in mind:

- Treat every iOS-side change as **unverified** until CI is green.
- Never report "the iOS build works" from a successful edit; only from an IPA produced by CI and, for behaviour, from running it on the device.
- Also note: **LiveContainer runs JIT-less**, so always publish `Release` (Mono full-AOT). A Debug build leans on the interpreter and will not run there.
- Keep custom entitlements empty. LiveContainer does not apply guest entitlements, and a free Apple ID's App ID cannot grant them, so signing fails. PKForge needs none.

---

## Phase plan

Ordered, each phase with an exit criterion. Estimates assume one developer fluent in this codebase. **Total ~9–12 weeks solo** — an estimate, not a measurement.

### Phase 0 — Prove the pipeline (~2 days) — infrastructure landed

The point is to learn whether a trimmed, AOT'd MAUI app from this codebase runs at all under LiveContainer, before investing in behaviour.

Landed on `ios-port`:

| Change | Purpose |
|---|---|
| `PKForge.App.csproj`: `TargetFrameworks` switched by `IncludeIosTarget`; per-TFM `RuntimeIdentifiers`; `SupportedOSPlatformVersion` 15.0; `AndroidLinkDescription` scoped to Android | The iOS target, without breaking Windows checkouts |
| `Platforms/iOS/AppDelegate.cs`, `Program.cs` | MAUI entry point: `UIApplication.Main` → `AppDelegate` → `MauiProgram.CreateMauiApp()` |
| `Platforms/iOS/Info.plist` | Device family, orientations, `UIFileSharingEnabled`, `LSSupportsOpeningDocumentsInPlace` |
| `Platforms/iOS/Ios*.cs` (7 stubs) | The six services registered under `#elif IOS`, so the DI graph resolves and the app can boot |
| `MauiProgram.cs`: `#elif IOS` block | Registration of the iOS implementations |
| `App.cs`: `#if ANDROID` around the concrete `MusicPlayer` property and its three lifecycle calls | Shared code stops naming an Android-only type |
| `.github/workflows/ios.yml` | The only way this branch produces an IPA |

**Exit:** the IPA installs and launches in LiveContainer and reaches Home without crashing.

**Status: blocked on Phase 1** — the iOS compile stops at the 18 unguarded files, so no IPA exists yet. Likely first casualties, in order: `Services/GameSound.cs`, `Services/CryService.cs`, `Services/VsyncLoop.cs`, the `Views/*` set.

### Phase 1 — Multi-target cleanly (~1 week)

- Guard the 18 files in the list below.
- Move Android-only csproj items behind the TFM condition (started: `AndroidLinkDescription`; check the `DiagnosticBuild` block).
- Keep `TreatWarningsAsErrors` strict for the shared projects.

**Exit:** the CI job produces an IPA, and the Android APK is unchanged in behaviour.

### Phase 2 — Storage and a save round-trip (~1.5 weeks)

- `ISaveFileAccess`: relative to `NSFileManager` with plain absolute paths; write to a temp file in the same directory, then replace, so a failed write cannot truncate a save.
- `IDocumentPicker`: `UIDocumentPickerViewController`, honouring security scope for Files/iCloud.
- `SafeSaveWriter`, backups and restore points are untouched — they work on bytes and paths already.

**Exit:** open a save from Files, edit one Pokémon, write it back, and have the emulator load the edited save.

### Phase 3 — Save discovery (~1.5 weeks)

- Probe A2/A3 **before** writing the scanner.
- `IFolderPicker` / `IFolderFileAccess`: path-based; bookmark only for folders outside LiveContainer.
- `IEmulatorDetectionService`: walk `Data/Application/*/Documents`, then reuse `EmulatorSaveHeuristics`, `ThreeDsSaveLayout`, `SaveNoise` and the prune lists unchanged. The Android scanner's SAF plumbing is the only part that does not transfer.

**Exit:** automatic detection finds saves for at least two emulators running inside LiveContainer.

### Phase 4 — Input, audio and layout (~2–3 weeks)

The largest phase and the least mechanical, because it is not behind interfaces.

- Gamepad: rewrite `KeyEvent` routing and hat-repeat against `GCController`.
- `VsyncLoop`: `Choreographer` → `CADisplayLink`.
- `IMusicPlayer` / `CryService` / `GameSound`: `MediaPlayer` and `AudioManager` → `AVAudioPlayer` / `AVAudioSession`.
- `CapsuleSkin`: Android MAUI handler → iOS handler, or accept default button styling.
- Safe-area insets, font loading, `UiScaleSetting` and `StatusToast` (no `Toast` on iOS).
- `AppConfiguration` soft-input mode is Android-only and has no iOS equivalent.

**Exit:** all ~144 view files render correctly on iPhone and iPad without hitting Android-only paths.

### Phase 5 — AOT, trimming and startup (~1–2 weeks)

- Full Release AOT and trim; add linker descriptors where PKHeX.Core or AutoMod need them.
- Scope `TreatWarningsAsErrors` per-TFM: linker warnings will otherwise fail the iOS build.
- Measure cold start using the existing `PerfTrace` (`start.maui-program`, `start.app-ctor`). Record the number.

**Exit:** acceptable cold start on the target device, and no `MissingMethodException` reachable through legality, bank or editor paths.

### Phase 6 — Device verification (~1–2 weeks)

- Work the risk list below, recording pass/fail per item.
- Verify restore points, QR export/import, mystery gift injection and cross-gen transfer against real saves.

**Exit:** the feature table above is signed off on device.

---

## Android → iOS API map

What each concern becomes. This is the reference for Phases 1–4.

| Concern | Android | iOS |
|---|---|---|
| Read/write a file | `ContentResolver` + SAF document URI | `NSFileManager`, absolute path |
| Folder grant | `ACTION_OPEN_DOCUMENT_TREE` + persistable URI permission | `UIDocumentPickerViewController` + security-scoped bookmark |
| Pick a file | `ACTION_OPEN_DOCUMENT` | `UIDocumentPickerViewController` |
| Atomic write | temp stream + rename through the provider | temp file in the same directory + replace |
| Frame scheduling | `Choreographer` (`VsyncLoop`) | `CADisplayLink` |
| Monotonic clock | `SystemClock.ElapsedRealtime` | `Stopwatch` / `mach_absolute_time` |
| Audio playback | `MediaPlayer`, `AudioManager` | `AVAudioPlayer`, `AVAudioSession` |
| Step counting | `SensorManager` step counter + foreground service | `CMPedometer`, including historical queries |
| Gamepad | `KeyEvent` on `Activity` | `GCController` / `GCKeyboard` |
| Second screen | `DisplayManager` + presentation | none — `IsAvailable => false` |
| Home-screen widgets | `AppWidget` + `RemoteViews` | WidgetKit — impossible under LiveContainer |
| Self-update | `PackageInstaller` | none; rebuild and reinstall |
| App shortcuts | `ShortcutManager` | `UIApplicationShortcutItems` (static only) |
| Device info for reports | `Build.MANUFACTURER/MODEL/VERSION` | `UIDevice` |
| Transient message | `Android.Widget.Toast` | the existing Skia-drawn `StatusToast` |

---

## The 18 platform guards

Files that call Android APIs outside `Platforms/Android`. Each needs `#if ANDROID` or an interface extraction before the iOS target compiles.

### Services (11)

| File | Android API in use | Treatment |
|---|---|---|
| `Services/AppLog.cs` | `Build.Manufacturer/Model/VERSION`, `DisplayManager` | Device info behind a small interface, or `#if ANDROID` |
| `Services/PerfTrace.cs` | `SystemClock.ElapsedRealtime`, `Process.StartElapsedRealtime` | Timing abstraction → `Stopwatch` / `mach_absolute_time` |
| `Services/PaintClock.cs` | Android clock/uptime | Same timing abstraction |
| `Services/VsyncLoop.cs` | `Android.Views`, `Choreographer` | Interface → `CADisplayLink` |
| `Services/CryService.cs` | `Context.AudioService`, `AudioManager` | `#if ANDROID`, else `AVAudioSession` |
| `Services/GameSound.cs` | Android audio APIs | `#if ANDROID`, else `AVAudioPlayer` |
| `Services/WalkerSteps.cs` | `SensorManager`, step counter/detector | Interface → `CMPedometer` |
| `Services/WalkerClosedCounting.cs` | `WalkerStepService.Sync`, `POST_NOTIFICATIONS` | `#if ANDROID`; iOS uses pedometer history |
| `Services/AchievementService.cs` | `SystemClock.ElapsedRealtime` (walker boot) | Timing abstraction |
| `Services/AppDataTransfer.cs` | `SharedPreferences`, `FileCreationMode` | Per-platform implementation |
| `Services/AppUpdateService.cs` | `PackageInstaller`, `PendingIntent`, APK install | `#if ANDROID` around the whole file; no-op on iOS |

### Views (6)

| File | Android API in use | Treatment |
|---|---|---|
| `Views/CapsuleSkin.cs` | `Android.Graphics.Drawables`, `MauiMaterialButton`, `Android.Widget.Button` | `#if ANDROID`; iOS handler or default styling |
| `Views/WidgetMenu.cs` | `Application.Context` (widget host) | `#if ANDROID`; hide the menu entry on iOS |
| `Views/HomePage.cs` | Android intents / second screen | `#if ANDROID` |
| `Views/PokeparkPage.cs` | Android-specific call | `#if ANDROID` |
| `Views/Kit.cs` | Android helpers | `#if ANDROID` |
| `Views/BadAppleEgg.cs` | Android media playback | `#if ANDROID`, or replace with `AVPlayer` |

### App (1)

| File | Android API in use | Treatment |
|---|---|---|
| `App.cs` | `Android.Util.Log` in `Trace`, `AndroidSpecific.SetWindowSoftInputModeAdjust`, concrete `MusicPlayer` | **Done:** concrete `MusicPlayer` guarded; the rest in Phase 1 |

There are 27 `#if ANDROID` regions already present, mostly inside `Platforms/Android`, so the pattern is established.

---

## The six platform services

Seven DI registrations in `MauiProgram.cs`, grouped into six things to implement (`IFolderPicker` and `IFolderFileAccess` are a pair). All six have a registered iOS implementation today — stubs, except the secondary-display host, which is correct as-is.

| # | Interface | Android implementation | iOS class | iOS implementation notes |
|---|---|---|---|---|
| 1 | `ISaveFileAccess` | `AndroidSafFileAccess` (50) | `IosSaveFileAccess` | `NSFileManager` on absolute paths; temp-then-replace for atomicity. `documentId` is already an opaque string, so no interface change. **Phase 2** |
| 2 | `IDocumentPicker` | `AndroidDocumentPicker` (130) | `IosDocumentPicker` | `UIDocumentPickerViewController`; call `StartAccessingSecurityScopedResource` for external files. **Phase 2** |
| 3 | `IFolderPicker` + `IFolderFileAccess` | `AndroidFolderPicker` (60) + `AndroidFolderFileAccess` (308) | `IosFolderPicker` + `IosFolderFileAccess` | Path-based folder access; security-scoped bookmark only for folders outside LiveContainer. **Phase 3** |
| 4 | `IMusicPlayer` | `Platforms.Android.MusicPlayer` (306) | `IosMusicPlayer` | `AVAudioPlayer` + `AVAudioSession` category; `App.cs` must keep using the interface, not the concrete type. **Phase 4** |
| 5 | `IEmulatorDetectionService` | `AndroidEmulatorScanner` (620) | `IosEmulatorDetectionService` | `NSFileManager` walk over `Data/Application/*/Documents`; reuse the Domain heuristics unchanged. **Phase 3** |
| 6 | `ISecondaryDisplayHost` | `AndroidSecondaryDisplayHost` (`MainActivity.cs`) | `IosSecondaryDisplayHost` | No-op, `IsAvailable => false`. **Complete** — the interface was written for this case |

Not behind an interface and therefore tracked separately in Phase 4: gamepad/`KeyEvent` routing and the second-screen display code in `MainActivity.cs` (799 lines), `CapsuleSkin`'s MAUI handler, and the widget trio (`HomeWidgets` 835, `PokeparkWidget` 355, `LiveParkWidget` 251, `WidgetHost` 135, `AppShortcuts` 124) — the last of these is dropped, not ported.

---

## LiveContainer assumptions

LiveContainer's own documentation states: *"Guest app containers are not sandboxed. This means one guest app can access other guest apps' data"*, and *"Containers share the same sandbox."* iOS enforces the sandbox per process, and every guest runs inside LiveContainer's process (standard mode) or its `LiveProcess` extension (multitask mode, iOS 16+) — so all guests share LiveContainer's sandbox and entitlements.

Per-app "containers" are directories, not security boundaries:

```
<LiveContainer>/Documents/Data/Application/<UUID>/
├── Documents/            ← app documents, where saves live
├── Library/              ← preferences, caches
├── LCAppGroup/
├── tmp/                  ← symlink to host tmp
└── LCContainerInfo.plist
```

Shared apps instead live under `<AppGroup>/LiveContainer/Shared/Data/<UUID>/`.

| # | Assumption | Consequence if wrong | How to verify |
|---|---|---|---|
| A1 | **The emulator is also installed inside LiveContainer.** | An App Store or normally-signed emulator has a real separate sandbox that nothing in LiveContainer can reach. Save discovery fails entirely. | Check the emulator was installed as a LiveContainer guest, not via the App Store. |
| A2 | Absolute paths to another guest's container are readable and writable. | Discovery and write-back both fail. | Probe: list `Data/Application/*/Documents` from inside a guest app. |
| A3 | LiveContainer's file hooks do not rewrite paths outside the guest's own home. | The scanner could have foreign paths silently redirected. Riskiest assumption, because the hooks exist precisely to redirect file access. | Same probe as A2, checking returned paths are the real ones. |
| A4 | `HOME` / `NSHomeDirectory()` resolve to the guest's container, so `FileSystem.AppDataDirectory` (bank, backups, indexes) lands in the right place and persists across launches. | Bank and restore points could be written somewhere unexpected and appear to vanish. | Create a bank entry, relaunch, confirm it is still there. |
| A5 | A Release, AOT-compiled .NET app `dlopen`s and runs correctly as a guest. | Nothing runs at all. LiveContainer patches dyld state and re-hosts the entry point, which is unusual for a .NET runtime. | Phase 0 exit criterion. |
| A6 | No entitlements are required. | Guest entitlements are not applied by LiveContainer, and a free Apple ID cannot grant them, so the app would not sign or would misbehave. | Confirm the IPA signs with an empty entitlement set. |
| A7 | No app extensions are needed. | Widgets are exactly this, and they are out. | By construction. |

Unchanged discipline: **do not write a save while the emulator has it open.** LiveContainer's multitask mode will run both, and the emulator will overwrite the edit on exit. This matches the existing Android behaviour.

A useful consequence: because the whole container is reachable, the port does **not** need security-scoped bookmarks for the main path. The document picker is only for saves coming from Files or iCloud, which sit outside the container.

---

## Dropped: home-screen widgets

LiveContainer's documented limitations include:

> **App extensions aren't supported.** They cannot be registered because LiveContainer is sandboxed, SpringBoard doesn't know what apps are installed in LiveContainer, and they take up App ID.

WidgetKit widgets are app extensions. There is therefore no version of this feature that works here — not full, not reduced, not a static image. This supersedes the earlier assessment, where a static snapshot rendered from Skia into an App Group seemed like a possible compromise: that compromise is also unavailable.

**Action:** do not port `HomeWidgets`, `PokeparkWidget`, `LiveParkWidget`, `WidgetHost` or `AppShortcuts`. Guard them out and hide their UI entry points (`WidgetMenu`). `WalkerStepService`'s notification and LCD go with them.

---

## Open risks to verify on a real device

Ordered by how much they would invalidate the plan.

1. **Does a trimmed, AOT'd MAUI app run under LiveContainer at all?** (A5) If not, the entire approach collapses. Verify as soon as Phase 1 produces an IPA.
2. **Does the file hook leave foreign absolute paths alone?** (A3) If it rewrites them, discovery needs a different strategy — likely enumerating through the guest's own view of the path, or reading container metadata. Probe before building the scanner.
3. **Is AOT/trimming survivable for PKHeX.Core and AutoMod?** Large, data-heavy libraries; missing metadata surfaces at runtime as `MissingMethodException` deep in legality checks, not at build time. Mitigate with linker descriptors and a smoke test covering legalize, transfer and bank deposit.
4. **Cold start.** A 157k-line app with 53 MB of assets on iOS full-AOT. The existing `PerfTrace` gives a baseline; treat a multi-second start as a problem to solve, not a given.
5. **Gamepad routing parity.** `MainActivity`'s `KeyEvent` and hat-repeat logic is bespoke; `GCController` has a different event model and no equivalent of Android key-codes. Expect menu behaviour differences.
6. **Layout across iPhone and iPad.** The app is tuned for a wide landscape handheld. Safe areas, Dynamic Island, and the absence of Android's resize-on-keyboard handling all need attention; `UiScaleSetting` adapts to window size but is untested at phone dimensions.
7. **Emulator-specific save discovery.** Each iOS emulator stores saves differently and some expose only their own Documents root. Verify per emulator rather than assuming the Android layouts transfer.
8. **LiveContainer's own fragility.** It is third-party, AGPLv3, and targets iOS versions Apple actively breaks. Save discovery rests on it. Acceptable for a personal app; an iOS update can strand the build.
9. **7-day certificate expiry** with a free Apple ID. Operational rather than technical; SideStore mitigates it.

---

## Deliberately not done

- App Store distribution, App Review, provisioning beyond personal signing.
- Widgets, Live Activities, and any app extension.
- Dual-screen / second-display support.
- Self-update (`AppUpdateService` is removed, not ported).
- Anything resembling a rewrite of the engine, bank or design system — they are reused as-is.
