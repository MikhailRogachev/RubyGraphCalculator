<!--
TEMPLATE: reference (Diátaxis: reference) → documentation/reference/{area}.md, one file per Core
folder (angles, signals, spectrum, trigonometry, contracts) or UI area (view-models, services).
Complete, precise, no storytelling. Names, signatures, defaults, ranges and exceptions are
copied from the code; existing /// <summary> comments are a good source, but check them
against the body. Public members only. Examples: from tests (*.Tests) or real call sites.
-->
# `{Namespace or area}`

`{RubyGraphCalculator.Core/Folder/}` — {one sentence: responsibility}.

## `{TypeName}` ({class | record | static class | interface | enum})

{What it is, one or two sentences.} File: `{path/File.cs}`.

### `{Member}({Type param, ...})`

{What it does.}

| Parameter | Type | Unit / range | Description |
|---|---|---|---|
| `{name}` | `{Angle | double | int}` | {Hz, s, °, rad; limits} | {meaning} |

**Returns:** `{type}` — {meaning}
**Throws:** `{ArgumentException}` when {condition}

```csharp
{short example, taken from a test or a real call site}
```

## Constants and limits

| Name | Value | Unit | Meaning |
|---|---|---|---|
| `{SignalLimits.MinFrequency}` | `{value}` | {Hz} | {meaning} |

## Related

- [Architecture](../architecture.md#{anchor})
- Tests: `{RubyGraphCalculator.Core.Tests/Folder/TypeTests.cs}`
