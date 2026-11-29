# Full Game Recompilation & Optimization Roadmap (Linux First, Android Ready)

Target game build: `CrushCorp_Alpha_v0.2.1e` (Unity `6000.3.6f1`, Mono `netstandard2.1`, URP, DOTS/Entities + Burst, RayFire, MagicaClothV2)  
Workspace: `/home/kouzen/Documents/RecompCrushCorp`

## Current Baseline (Completed)

- [x] Installed folder-local reverse-engineering toolchain (`rea-agents@6.10.1`, `ilspycmd@11.2.0.10050`, `AssetRipper@2.0.0`) and system `.NET 10 SDK` (`dotnet-sdk 10.0.14.sdk114-2`), documented in `SESSION_INSTALLS.md`.
- [x] Decompiled `Assembly-CSharp.dll` into `recomp-src/Assembly-CSharp/` (`672` `.cs` files) and resolved standalone compilation issues (`0 Error(s)` via `dotnet build`), including replacing `shlwapi.dll!StrCmpLogicalW` with pure C# natural sorting in `PerfectOrder/SaveLoadMenu.cs`.
- [x] Built hybrid Rust native plugin `native/crush_native/` (`libcrush_native.so` on Linux x64; `cargo test` 6/6 passed) with C ABI exports for natural sorting, save-slot parsing, and planar mesh slicing (`FractureContext`).
- [x] Built `RecompCrushCorp.Core`, headless `RecompCrushCorp.Cli`, Unity P/Invoke bridge (`unity-bridge/CrushNativePlugin.cs`), and xUnit suite (`dotnet test` 17/17 passed).
- [x] Configured GitHub Actions CI (`.github/workflows/ci.yml`) and Unity build template (`.github/workflows/unity-build.yml`) on `Notko-dump/RecompCrushCorp`.

---

## Phase 1 — AssetRipper Export & Scene/Plugin Audit

- [ ] Verify sufficient disk headroom before running full asset export (recommended >= 25 GB free if keeping `Alpha_v0.2.1e/` alongside Unity `Library/`, or remove `Alpha_v0.2.1e/` after export verification).
- [ ] Run `.agents/tools/assetripper-2.0.0/AssetRipper.GUI.Free --headless --port <port>` on `Alpha_v0.2.1e/` to export `Assets/`, `Packages/`, and `ProjectSettings/` into a clean Unity project folder (e.g., `unity-project/`).
- [ ] Audit exported scenes (`level0`–`level3`), `StreamingAssets/ContentArchives/` (`335.6 MB` DOTS SubScene archive), and `StreamingAssets/aa/` (`Addressables` catalog).
- [ ] Inspect all `25` `RayFire` call sites in `recomp-src/Assembly-CSharp/` and `RFLib_DotNet_2018.dll` usage to list every `RFLib_CNative_2018.dll` P/Invoke actually invoked at runtime (`Sl_Compute`, `Cl_Compute`, `SetInputMesh`, etc.).
- [ ] Verify whether `Unity.XR` / `UnityEngine.XR` (`15` / `76` files) is active gameplay or optional/removable for desktop Linux & mobile Android builds.

## Phase 2 — Unity Project Reconstruction & Package/Shader Recovery

- [ ] Align `Packages/manifest.json` to Unity `6000.3.6f1` packages (`com.unity.entities`, `com.unity.entities.graphics`, `com.unity.burst`, `com.unity.render-pipelines.universal`, `com.unity.inputsystem`, `com.unity.cinemachine`, `com.unity.addressables`, `com.unity.animation.rigging`, `com.unity.ugui`).
- [ ] Run package GUID repair (`PackageCorrector`) so scene/prefab component references resolve to official Unity packages without `Missing Script`.
- [ ] Integrate decompiled `recomp-src/Assembly-CSharp/` scripts into `unity-project/Assets/Scripts/` while preserving original `.meta` GUIDs and excluding decompiled DOTS codegen files (`AssemblyTypeRegistry.cs`, `__JobReflectionRegistrationOutput__*.cs`, `__codegen__*` attributes) so Unity `6000.3.6f1` regenerates DOTS & Burst code cleanly.
- [ ] Restore URP shaders/materials and rebuild TextMeshPro dynamic font atlases (`FixDynamicFonts` editor utility) if broken by AssetRipper export.

## Phase 3 — Rust Hybrid Native Layer (`crush_native`) Completion

- [ ] Expand `native/crush_native/src/mesh_fracture.rs` to export vertex/index buffers back to managed C# (`crush_fracture_copy_front_mesh`, `crush_fracture_copy_back_mesh`, UV/normal interpolation, and optional multi-cut / Voronoi cell partitioning).
- [ ] Build a clean managed adapter replacing `RFLib_CNative_2018.dll` (`55` Windows-only P/Invokes) so `RayFireAssembly` / `DestructionBuilding` calls route through `CrushNativePlugin` (`crush_native`) on Linux, Android, and Windows without `DllNotFoundException`.
- [ ] Compile and verify `crush_native` for both targets:
  - Linux x64: `cargo build --release --manifest-path native/crush_native/Cargo.toml` -> `Plugins/x86_64/libcrush_native.so`
  - Android ARM64 (prep): `cargo ndk -t arm64-v8a -o unity-project/Assets/Plugins/Android build --release --manifest-path native/crush_native/Cargo.toml` -> `libcrush_native.so`
- [ ] Add Rust + C# FFI regression tests for every newly exported mesh buffer and fracture function.

## Phase 4 — Lightweight Optimization Pass (Disk, RAM, CPU, GPU)

Target: reduce the `6.2 GB` shipped Alpha footprint (`sharedassets*.resS` ~`4.3 GB`, `sharedassets*.assets` ~`1.17 GB`, `.resource` ~`276 MB`) and stabilize frame times.

- [ ] **Textures**: Cap default Max Size (`1024`–`2048` for Linux, `512`–`1024` for Android), enable mipmap streaming, and apply **BC7/Crunch** (Linux) and **ASTC** (Android).
- [ ] **Audio**: Re-encode large clips in `.resource` to **Vorbis** (quality `0.5`–`0.7`) with `Streaming` load type for ambient/BGM tracks.
- [ ] **Mesh & Package Pruning**: Enable mesh compression, strip unused packages (`Unity.RenderPipelines.HighDefinition` if unused, `Autodesk.Fbx` runtime bloat, optional `XR` modules on non-VR builds), and enable **Managed Stripping Level** (`Minimal` -> `Medium` after testing reflection/DOTS).
- [ ] **Scene & Streaming**: Split oversized `sharedassets0` (`~3.19 GB`) into Addressables/SubScenes loaded on demand per level.
- [ ] **Runtime CPU/GPU Tuning**:
  - Enable **IL2CPP** + **Burst AOT** for native code performance.
  - Cap active **RayFire** fragment counts, enforce pooling + short debris lifetimes.
  - Distance-cull or reduce solver iterations for **MagicaClothV2**.
  - Add Low/Medium/High **URP** presets (shadow map resolution, cascades, MSAA, post-processing toggles) and LOD groups.
- [ ] **Build Compression**: Use `LZ4HC` for smaller distribution size with fast decompression.

## Phase 5 — Linux Build & Full Verification (`StandaloneLinux64`)

- [ ] Switch repository visibility / asset hosting policy before CI Unity builds: keep copyrighted Unity project & exported assets in a **private** repo or private release/storage (never commit copyrighted assets to a public repo).
- [ ] Add `UNITY_LICENSE` (`.ulf`) secret to GitHub repository settings for `game-ci/unity-builder`.
- [ ] Run `.github/workflows/unity-build.yml` with `target_platform: StandaloneLinux64` and fix any Unity import/shader/Burst errors iteratively via CI logs.
- [ ] Verify all automated & runtime checks on Linux:
  - `cargo test` (all Rust unit tests pass)
  - `dotnet test RecompCrushCorp.sln` (all managed + FFI + CLI tests pass)
  - `RecompCrushCorp.Cli audit-build <linux-build-dir> --strict --json` (`WindowsOnlyBlockers: []`, `IsPortableWithoutNativeReplacements: true`)
  - `RecompCrushCorp.Cli audit-source <scripts-dir> --strict --json` (`IsCrossPlatformReady: true`)
  - Runtime smoke test on Linux: launch binary, load `level0`–`level3` + DOTS SubScene, verify audio/rendering (Vulkan), RayFire destruction via `libcrush_native.so`, MagicaClothV2, and save/load natural sorting.

## Phase 6 — Android Preparation & ARM64 Build (`Android`)

- [ ] Compile `libcrush_native.so` for `arm64-v8a` via `cargo-ndk` and configure Unity `.meta` import settings (`Android` + `ARM64`).
- [ ] Add touch / on-screen virtual controls and mobile camera sensitivity bindings in `Unity.InputSystem` alongside existing keyboard/mouse bindings.
- [ ] Apply Android URP quality tier + ASTC texture overrides + Vulkan/GLES3 graphics API configuration (`64-bit ARM64`, `IL2CPP`, `Min SDK` >= Android 10 / API 29 recommended for Vulkan + Entities).
- [ ] Run `.github/workflows/unity-build.yml` with `target_platform: Android` to produce `.apk` / `.aab` artifacts.
- [ ] Verify APK on physical Android device via `adb` (`install`, launch `level0`–`level3`, inspect `logcat` for zero `DllNotFoundException`, shader errors, or OOM crashes, and check thermal/FPS stability).
