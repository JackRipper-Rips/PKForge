# AGENTS.md

Instructions for coding agents working on PKForge. Read this before changing anything.

## What this is

PKForge is a Pokémon save editor and cross-generation bank for Android, tuned for dual-screen handhelds. It is built on [PKHeX.Core](https://github.com/kwsch/PKHeX) with the Auto Legality Mod compiled in, so legalizing works fully offline on device.

`external/PKHeX` and `external/PKHeX-Plugins` are **pinned git submodules**. `PKForge.AutoMod` compiles the upstream AutoMod sources against the pinned `PKHeX.Core` so both always share one engine revision.

## Branch and commits

**All iOS port work happens on the `ios-port` branch.** Check it out before touching anything, and do not commit port work to `main`.

**Two remotes, and they are not interchangeable:**

| Remote | Repository | Use |
|---|---|---|
| `origin` | [`JackRipper-Rips/PKForge`](https://github.com/JackRipper-Rips/PKForge) — the fork | **Push here, and pull this branch's own history from here.** `ios-port` lives on this remote |
| `upstream` | [`sofianeelhor/PKForge`](https://github.com/sofianeelhor/PKForge) — the original project | **Fetch only.** This is where the other project's new work arrives; never push to it |

```bash
git remote -v                        # origin = the fork, upstream = the original
git checkout ios-port
git pull --rebase origin ios-port    # this branch's own commits, from the fork
git fetch upstream                   # the original project's new work, read-only
```

So: **pull and rebase the port from `origin`; pull upstream's changes from `upstream`.** The fork's `main` exists to mirror `upstream/main`. `origin` is the source of truth for everything the port has touched, `upstream` for everything it has not.

**Commit after each change or feature — do not accumulate a large uncommitted tree.** A phase is many commits: the TFM change, each guard, each service, each workflow edit. One logical change per commit, with a message that says why it was needed.

```bash
git add -A && git commit -m "$(cat <<'EOF'
Guard VsyncLoop behind the platform boundary

The scheduler is Choreographer on Android and CADisplayLink on iOS; the
port needs one seam for both.
EOF
)"
```

Do not push, force-push, merge into `main` or open a pull request unless you were asked to. Do not rewrite history another agent may be building on.

### Merging upstream

The original project keeps moving while the port is developed, and this branch started from upstream's `main`. Expect divergence:

- **Rebase or merge from `upstream/main` regularly** — `git fetch upstream && git rebase upstream/main` — and resolve conflicts with intent rather than mechanically. Never rebase onto the fork's `main`, which only mirrors upstream and may be older. When `upstream/main` changes a file the port has guarded, keep both behaviours: the new Android code inside the guard, and the iOS side still compiling.
- **New upstream features probably need porting.** A feature added to `upstream/main` arrives Android-only. It is not "the port is broken" — it is a task: add it to `docs/ios-port-progress.md` and handle it in the phase that owns that area.
- **Never drop an upstream change to make the iOS build pass.** If a new Android-only dependency makes the iOS target fail, record it as a known gap instead.

## Build and test

Requirements: .NET 10 SDK, the `maui-android` workload, Android SDK (API 36). `global.json` pins the SDK to 10.0.404: the iOS workload set and the CI runner's Xcode have to agree exactly, and letting a newer SDK win silently changes which iOS pack is used (see the note at the top of `.github/workflows/ios.yml`).

```bash
git submodule update --init --recursive
dotnet test tests/PKForge.Domain.Tests/PKForge.Domain.Tests.csproj
dotnet test tests/PKForge.Engine.Tests/PKForge.Engine.Tests.csproj
dotnet build src/PKForge.App/PKForge.App.csproj -f net10.0-android
```

`.github/workflows/build.yml` is the reference for a clean Android build; match it rather than inventing commands.

**Android does not have to stay green on this branch.** The port deliberately changes shared files, and a red Android build is expected while the guards are being converted. What matters instead:

- Run the Domain and Engine tests after touching `Domain`, `Engine` or `Infrastructure` — they are platform-neutral and must always pass.
- Keep every change *portable*: prefer an interface or an `#if` over deleting behaviour, so the branch can be merged back.
- Say in the commit message when a change is known to break Android, and record it in the progress file.

### iOS builds cannot be verified on Windows

The .NET iOS toolchain requires macOS. On a Windows machine there is no way to compile the iOS target — the `ios` workload installs but its compiler, AOT and code-signing steps are Apple's and macOS-only. The only real check is the CI job:

```bash
gh workflow run ios.yml            # or push to ios-port
```

Until that job is green, treat every iOS-side change as unverified. Do not describe iOS behaviour as working because it compiles in your head, and never report "builds" for the iOS target unless CI produced an IPA.

## Layout and where code belongs

| Project | Target | Role |
|---|---|---|
| `src/PKForge.Domain` | `net10.0` | Contracts and DTOs. No engine, no platform |
| `src/PKForge.Engine` | `net10.0` | Adapters over pinned PKHeX.Core |
| `src/PKForge.AutoMod` | `net10.0` | Shim compiling PKHeX-Plugins AutoMod sources |
| `src/PKForge.Infrastructure` | `net10.0` | Bank, backups, atomic save writer |
| `src/PKForge.Chrome` | `net10.0` | Design system: tokens and painters, pure Skia |
| `src/PKForge.App` | `net10.0-android` (default) / `net10.0-ios` (opt-in) | MAUI app, SkiaSharp UI, gamepad, second screen |

Rules:

- `Domain`, `Engine`, `Infrastructure` and `Chrome` must never reference a platform API. If you need one, add an interface to `Domain` and implement it in `Platforms/`.
- Platform-specific code lives in `src/PKForge.App/Platforms/<Platform>/` and is registered in `MauiProgram.cs` inside an `#if`/`#elif`.
- Code in `App/Services` or `App/Views` that needs a platform API must be behind a Domain interface or an `#if`.
- **Never edit anything under `external/`.** Both submodules are pinned and upstream is deliberately unmodified.
- Save-writing code is safety-critical. `SafeSaveWriter` validates, then writes a restore point, then commits. Do not bypass it, reorder it, or add a path that writes a save without it.

### The iOS target is opt-in

`PKForge.App.csproj` targets Android by default. The iOS target appears only with the property:

```bash
dotnet build src/PKForge.App/PKForge.App.csproj -p:IncludeIosTarget=true
```

Do not make `net10.0-ios` unconditional: Windows developers without the workload could then not restore or build at all.

## Conventions

- `TreatWarningsAsErrors` is on repo-wide (`Directory.Build.props`). Fix warnings; do not add suppressions to get a build through. Scoping it per-TFM for iOS linker warnings is the one allowed exception, and only with a comment saying why.
- No XAML. UI is C# plus SkiaSharp (`SKCanvasView`), drawn by painters in `PKForge.Chrome`.
- File-scoped namespaces; primary constructors where a class only stores its dependencies.
- XML doc comments explain *why* a rule or special case exists, not what the code does.
- Comments in this codebase are unusually load-bearing — they record hardware quirks, format edge cases and bug references. Match that standard, and do not delete a comment you do not understand.

## The iOS port

Everything about it is documented — read these first.

- Plan, phases, API mapping, risks: [`docs/ios-port-plan.md`](docs/ios-port-plan.md)
- Shared progress state: [`docs/ios-port-progress.md`](docs/ios-port-progress.md)

Rules for port work:

1. **Read the plan before starting.** Do not re-derive the strategy; it is settled, including what is deliberately out of scope.
2. **Claim your task** in the progress file before working, and update it before you finish. Other agents are working in the same repo — an unclaimed task is one someone else may already be doing.
3. **Do not implement** home-screen widgets, Live Activities, any app extension, dual-screen support, or `AppUpdateService`. LiveContainer cannot register app extensions, so widgets are impossible, not merely deferred.
4. **Keep the shared projects platform-free.** Port work belongs in `Platforms/iOS/`, in `#if` guards, or behind a new Domain interface — never in `Domain`/`Engine`/`Chrome`.
5. **Verify the LiveContainer assumptions empirically** before building on them. A2/A3 (foreign absolute paths, hook redirection) are the riskiest; a probe is cheap and an assumption is not.

## Reporting

When you finish a task, record in the progress work log: what you changed, how you verified it, and anything you found that contradicts the plan. Be specific — "builds" is not evidence that behaviour works, and a claim you did not check is worse than an admitted gap.

If you discover something that changes the plan, edit the plan and say so in the log rather than silently diverging.
