# RecompCrushCorp

Headless auditing, portability CLI, automated test suite, and GitHub Actions CI/CD scaffolding for reverse engineering and cross-platform recompilation research targeting Unity `6000.3.6f1` Mono builds.

## Structure

- `src/RecompCrushCorp.Core/` — Cross-platform utilities and static auditors:
  - `NaturalSortComparer`: pure-C# natural filename ordering replacing Windows `shlwapi.dll!StrCmpLogicalW`.
  - `SaveSlotParser`: `SaveData<index>` slot filename parser and sorter.
  - `BuildAuditor`: Unity build directory backend, version, size, and Windows-only native plugin scanner.
  - `SourceAuditor`: C# source scanner for Windows P/Invoke boundaries and DOTS compiler-generated artifacts.
- `src/RecompCrushCorp.Cli/` — Headless CLI wrapper around `RecompCrushCorp.Core`.
- `tests/RecompCrushCorp.Tests/` — xUnit test suite (`dotnet test`).
- `.github/workflows/ci.yml` — Automated headless .NET 10 build, xUnit tests, and CLI smoke tests.
- `.github/workflows/unity-build.yml` — Manual `workflow_dispatch` template for Unity `6000.3.6f1` builds (`StandaloneLinux64` / `Android`) via `game-ci/unity-builder`.
- `SESSION_INSTALLS.md` — Recorded toolchain and workspace setup notes.

## Usage

Run all tests locally:

```bash
dotnet test RecompCrushCorp.sln
```

Run the headless CLI:

```bash
dotnet run --project src/RecompCrushCorp.Cli -- --help
dotnet run --project src/RecompCrushCorp.Cli -- natural-sort --json SaveData10 SaveData2 SaveData1
dotnet run --project src/RecompCrushCorp.Cli -- audit-build /path/to/game/build --json
dotnet run --project src/RecompCrushCorp.Cli -- audit-source /path/to/decompiled/src --json
```
