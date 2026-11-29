# RecompCrushCorp

Hybrid **Rust + C# (.NET / Unity 6)** native plugin, headless auditing CLI, automated test suite, and GitHub Actions CI/CD scaffolding for cross-platform reverse engineering and recompilation targeting Unity `6000.3.6f1` Mono builds.

## Structure

- `native/crush_native/` — Cross-platform Rust native plugin (`libcrush_native.so` / `crush_native.dll`) exposing C ABI functions:
  - `crush_native_abi_version`: ABI version check.
  - `crush_natural_compare_utf8`: cross-platform replacement for Windows `shlwapi.dll!StrCmpLogicalW`.
  - `crush_parse_save_slot_index`: `SaveData<index>` slot filename parser.
  - `crush_fracture_*`: planar triangle mesh slicing engine (`FractureContext`) serving as a portable native foundation to replace Windows-only `RFLib_CNative_2018.dll`.
- `src/RecompCrushCorp.Core/` — Managed C# library, `NativeBridge` FFI resolver, and static auditors (`BuildAuditor`, `SourceAuditor`, `UnityExportAuditor`, `NaturalSortComparer`, `SaveSlotParser`).
- `src/RecompCrushCorp.Cli/` — Headless CLI wrapper around `RecompCrushCorp.Core` and `crush_native`.
- `unity-bridge/` — Drop-in Unity runtime P/Invoke wrapper (`CrushNativePlugin.cs`), Unity Editor asset optimizer/validator (`Editor/CrushUnityOptimizer.cs`), batchmode builder (`Editor/CrushBuildCli.cs`), and baseline `Packages/manifest.json` + `ProjectSettings/ProjectVersion.txt` (`6000.3.6f1`).
- `tests/RecompCrushCorp.Tests/` — xUnit test suite covering managed logic, FFI parity, planar mesh slicing, and CLI commands.
- `.github/workflows/ci.yml` — Automated Rust (`cargo test` + `cargo build --release`) and .NET 10 (`dotnet test` + FFI CLI smoke checks) workflow.
- `.github/workflows/unity-build.yml` — Manual `workflow_dispatch` template for Unity `6000.3.6f1` builds (`StandaloneLinux64` / `Android`) via `game-ci/unity-builder`.
- `SESSION_INSTALLS.md` — Recorded toolchain and workspace setup notes.

## Usage

Build and test the Rust native plugin:

```bash
cargo test --manifest-path native/crush_native/Cargo.toml
cargo build --release --manifest-path native/crush_native/Cargo.toml
```

Run all .NET + Rust FFI tests locally:

```bash
dotnet test RecompCrushCorp.sln --configuration Release
```

Run the headless CLI:

```bash
dotnet run --project src/RecompCrushCorp.Cli -- --help
dotnet run --project src/RecompCrushCorp.Cli -- native-info --strict --json
dotnet run --project src/RecompCrushCorp.Cli -- fracture-demo --json
dotnet run --project src/RecompCrushCorp.Cli -- audit-build /path/to/game/build --json
dotnet run --project src/RecompCrushCorp.Cli -- audit-source /path/to/decompiled/src --json
dotnet run --project src/RecompCrushCorp.Cli -- audit-unity-export /path/to/unity-export --json
```
