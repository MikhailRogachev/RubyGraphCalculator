<!--
TEMPLATE: architecture (Diátaxis: explanation) → documentation/architecture.md. Written FIRST:
it sets the vocabulary (see references/glossary.md) for all other docs.
The value is the WHY. Look for reasons in the CLAUDE.md files (root and per project),
code comments and `git log`. No reason found → describe what, add an HTML comment
"TODO: why?" instead of inventing one.
-->
# Architecture

## Overview

{3–5 sentences: what the simulator does, the four projects, and how one user edit
flows from a field to both charts.}

```mermaid
flowchart LR
    View[MainWindow.xaml] --> VM[ViewModels]
    VM --> Svc[Services]
    Svc --> Core[RubyGraphCalculator.Core]
```

## Projects

| Project | Target framework | Responsibility | References |
|---|---|---|---|
| `{RubyGraphCalculator.Core}` | `{from .csproj}` | {one line} | {none} |

## Components

### {Component} (`{RubyGraphCalculator.X/Folder/}`)

- **Responsibility:** {one sentence}
- **Depends on:** {…}
- **Used by:** {…}
- **Details:** [reference](reference/{component}.md)

## Data flow

{Main scenario step by step, with real types and members: field input → validation →
signal generation → FFT → spectrum and peaks → chart behaviors.}

## Key decisions

| Decision | Why | Source |
|---|---|---|
| {e.g. own FFT, no math NuGet packages in Core} | {reason} | {CLAUDE.md / commit / comment} |

## Glossary

The project glossary: one term per concept, used by every document. Start from the
skill's references/glossary.md and re-check each entry in code.

| Term | Meaning in this project | Code |
|---|---|---|
| {term} | {definition} | `{Type}` |
