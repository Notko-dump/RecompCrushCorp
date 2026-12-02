# Session Installations & Setup Notes

Recorded on: 2026-11-30  
Workspace: `/home/kouzen/Documents/RecompCrushCorp`

## 1. System Packages (`pacman`, system-wide)

Installed via `sudo -n pacman -S --needed --noconfirm dotnet-sdk` on Arch Linux:

| Package | Version | Installed Size | Notes |
| --- | --- | --- | --- |
| `dotnet-sdk` | `10.0.14.sdk114-2` | 358.11 MiB | Verified `dotnet --version` -> `10.0.114` |
| `dotnet-runtime` | `10.0.14.sdk114-2` | (dependency) | Included in 4-package transaction (483.09 MiB total installed) |
| `dotnet-targeting-pack` | `10.0.14.sdk114-2` | (dependency) | Included in 4-package transaction |
| `dotnet-host` | `10.0.14.sdk114-2` | (dependency) | Included in 4-package transaction |

## 2. Folder-Local Tools & Plugins (`.agents/`, scoped to this workspace only)

| Tool / Package | Pinned Version | Source | Local Path | Notes |
| --- | --- | --- | --- | --- |
| `rea-agents` | `6.10.1` | npm (`rea-agents@6.10.1`) | `.agents/rea-runtime/package.json` | 30 packages added; optional `frida@17.23.2` install script skipped by npm `allowScripts`. |
| REA Antigravity Plugin | `6.10.1` | Bundled from `rea-agents@6.10.1` | `.agents/plugins/rea/` | `plugin.json`, `mcp_config.json` (uses `/usr/bin/node` `v26.13.1`), `skills/reverse-engineer-anything/` (`SKILL.md` v63). Validated with `agy plugin validate`. |
| `ilspycmd` | `11.2.0.10050` | NuGet (`dotnet tool install`) | `.agents/tools/dotnet-tools/ilspycmd` | `ICSharpCode.Decompiler: 11.2.0.10050`. Verified with `--version`. |
| `AssetRipper` (`AssetRipper.GUI.Free`) | `2.0.0` | GitHub Releases (`AssetRipper/AssetRipper`) | `.agents/tools/assetripper-2.0.0/` | Verified SHA-256 `6f5d4352d36795b944243eb3ec790ec37dbca6d6756e52605bc8616e042d384e`. Verified CLI `--help`. |

## 3. Target Build Artifact Prepared in Workspace

- Extracted `CrushCorp_Alpha_v0.2.1 (Mirror).7z` (`2,128,902,929` bytes) into `Alpha_v0.2.1e/` (23 folders, 268 files, `6,679,758,576` bytes total), then removed the `.7z` archive and emptied Trash.
- Verified stack via REA (`inspect_managed_artifact` & `inspect_managed_native_boundaries`):
  - Unity `6000.3.6f1` Mono (`netstandard 2.1`, URP, `Unity.Entities` / DOTS, `Unity.Burst`, `Unity.InputSystem` `1.18.0.0`, `RayFireAssembly` + `RFLib_DotNet_2018` -> `RFLib_CNative_2018.dll`, `MagicaClothV2`).

## 4. User-Space Tools (`~/.local/`)

- `Unity Hub` `3.21.0` extracted from official `unityhub_3.21.0_amd64.deb` (SHA-256 `b90d3e38ecfac7b3cc5954b298cc8beec915250a4cb0038bb50781ee1fce0e25`) into `~/.local/opt/unityhub/` with symlink at `~/.local/bin/unityhub`.

## 5. Current Host Notes

- Remaining disk space on `/`: `12G` free (`59G` / `74G` used).
- `gh` CLI accounts logged in: `kouzen-neo` (active) and `Notko-dump` (inactive).
