---
name: doc-generator
description: Writes and updates RubyGraphCalculator documentation (C#, WPF, MVVM) in documentation/ plus the index in the root README.md, verified against the code and without changing it - user guide built around the existing screenshots, UI spec, architecture, Core and UI reference, how-to guides, index. Use when asked to document the project, write or update the user guide or describe its screenshots, describe the architecture, document Core math (angles, signals, FFT, spectrum, aliasing) or the ViewModels, or sync docs with the code, e.g. "document the project", "write the user guide", "describe the architecture", "update the docs". Not for explaining code in chat, writing features or tests, or Word/PDF output.
---

# doc-generator (RubyGraphCalculator)

Documents the simulator as it actually is. The code is the source of truth;
CLAUDE.md files, `documentation/ui-spec.md` and old docs are hints to verify.

Paths `scripts/`, `assets/`, `references/` are relative to this skill's
folder. Run scripts from the project root, for example
`python .claude/skills/doc-generator/scripts/map_project.py .`

## Ground rules
- All documents go into `documentation/`, except the index, which is the
  root `README.md`. Nothing else: not CLAUDE.md, no other docs folder.
  Never change program logic; don't touch `.cs`/`.xaml` files (no XML
  doc comments).
- Every fact (class and member names, parameters, ranges, defaults, units,
  commands, UI labels) must come from a file you opened. UI labels come
  from `.xaml`, not from the spec. Can't confirm it → write
  `<!-- TODO: verify -->`; a plausible invention is worse than a gap.
- Layout:
  - `README.md` (project root) — index of all documents (entry point);
    its links start with `documentation/`
  - `documentation/` holds everything else:
    - `user-guide.md` — end-user guide built around the screenshots in `img/`
    - `ui-spec.md` — the UI design spec (existing; update only on request)
    - `architecture.md` — projects, components, data flow, decisions
    - `reference/<area>.md` — Core and UI types, one file per area
    - `howto/<task>.md` — developer tasks, one task per file
    - `DOCS-CONFIG.md` — documentation settings
- If CLAUDE.md or `ui-spec.md` disagree with the code, document the
  code and list the mismatch in the report: it may be a bug.
- Don't document dead or duplicate code as part of the system; list it.
- You can't take screenshots. Describe only images that exist; when a
  step needs a new one, write `<!-- TODO: screenshot: what to capture -->`.

## User guide and its screenshots
`documentation/user-guide.md` already contains the screenshots
(`![...](img/*.png)`); they are the backbone of the guide.
- Keep every existing image link, in its existing order. Don't remove,
  rename, replace or move images; write the text around them.
- Open each image (Read tool) before writing about it: describe what it
  actually shows, and use the labels and values visible on it. Check those
  labels against `MainWindow.xaml`; if they differ (old screenshot), follow
  the xaml and report the image as outdated.
- Give each image a meaningful alt text instead of `img`, and put it under
  the heading of the task it illustrates.
- Images in `img/` not yet linked: use them where they fit, or list them
  in the report.

## Domain facts to check every time
These are project rules (root CLAUDE.md); confirm each in code before
writing it, and keep the wording consistent across all docs:
- Angles always carry a unit: the `Angle` type, never a bare number.
  Degrees are the UI default; the user can switch to radians.
- Sample rate is set by the user; default 10000 Hz.
- Frequency above Nyquist (sample rate / 2): the UI warns, the signal is
  still generated and the spectrum shows aliasing on purpose.
- Core has no UI or third-party math dependencies; UI → Core only.
Glossary: start from `references/glossary.md`; the project glossary lives
in `documentation/architecture.md`, add new terms there.

## Workflow
1. **Settings.** Read `documentation/DOCS-CONFIG.md`. If missing, read
   `references/config.md` and propose it after step 2.
2. **Explore.** Run `scripts/map_project.py`. Then read: the `.csproj`
   files, `Directory.Packages.props`, all CLAUDE.md files,
   `documentation/ui-spec.md`, `App.xaml(.cs)`, `MainWindow.xaml`, the ViewModels,
   and the Core folders (Angles, Signals, Spectrum, Trigonometry,
   Contracts). Tests show real usage and edge cases: use them for examples.
3. **Inventory.** For each existing doc and each image in
   `documentation/img/`: keep / update / missing / unused.
4. **Plan, then stop.** Show the files to create or update, one line each,
   plus the settings section if new. Wait for approval.
5. **Write** from `assets/` templates; drop sections that don't apply.
   Order (all under `documentation/`): `architecture.md` →
   `reference/*.md` → `howto/*.md` → `user-guide.md` (extend the existing
   file with `assets/user-guide.md` as a guide) → the root `README.md`
   last (the index links to the rest; template `assets/README.md`).
   Update the existing root `README.md`; never create `documentation/README.md`.
   Architecture explains *why*: look in CLAUDE.md files, comments and
   `git log`. No reason found → describe *what*, mark *why* as TODO.
6. **Verify.** Run `scripts/check_links.py README.md documentation` and fix broken
   links; review unused images. Re-check every name, range, default, label
   and command against the code. `git status` must show changes only in
   `README.md` and under `documentation/`.
7. **Report.** Files created/updated, TODOs (incl. screenshots needed),
   code/notes mismatches, suspected dead code. Update "Last documented".

## Git
Don't commit, push or open a PR: leave the changes in the working tree
for the user to review. Work on a task branch, never `main`.

## Style
- Reader and language come from the settings. User guide: plain words,
  UI labels in **bold** exactly as on screen, no class names. Developer
  docs: exact C# names in backticks with the file path.
- Shell examples use `powershell` fences with real commands only
  (`dotnet build`, `dotnet test`, `dotnet format`, `dotnet run --project ...`).
- Relative links. Units always written out (Hz, °, rad, s).

## Example
Bad:  "The phase is stored in degrees and normalized."
Good: "`Angle` (`RubyGraphCalculator.Core/Angles/Angle.cs`) stores radians
       and normalizes to [0°, 360°) on creation: `Angle.FromDegrees(450)`
       gives 90°."
