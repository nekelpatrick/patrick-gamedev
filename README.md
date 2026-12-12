# patrick-gamedev

Workspace for Patrick's Unity game: design docs, agent rules, git and build tooling, and later the
Unity project itself in `game/`.

## Status

Pre-production. The Unity project is not created yet, and genre and art style are undecided until
the GDD settles them. The active milestone is in `docs/PROGRESS.md`.

## First time on this machine

```powershell
powershell -ExecutionPolicy Bypass -File tools\setup-git.ps1
powershell -ExecutionPolicy Bypass -File tools\doctor.ps1
```

`setup-git.ps1` runs `git lfs install` and sets `core.longpaths` (both write your global git config),
then registers the UnityYAMLMerge merge driver for this repo only. `doctor.ps1` changes nothing: it
prints what is installed and exits 1 if a required tool is missing. Headless Unity runs also need a
signed-in Unity Hub; see Unity licensing in `docs/DEV.md`.

## Layout

The folder layout and the rules for agents are in `CLAUDE.md`.

## Docs

| File | What |
|---|---|
| `CLAUDE.md` | agent rules and folder layout |
| `docs/PROGRESS.md` | milestones and current state (single source of truth) |
| `docs/GDD.md` | game design doc, decisions pending |
| `docs/DEV.md` | environment, versions, install paths, tool commands |
| `docs/TOOLING.md` | agent tooling: MCP servers, C# language server, docs lookup, art tools, debugging |
| `docs/references/` | notes on reference games |
| `docs/practices/` | writing rules; `narrative/` holds the voice references for in-game text |
