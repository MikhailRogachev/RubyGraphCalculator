# `RubyGraphCalculator.Core.Angles` and `RubyGraphCalculator.Core.Trigonometry`

`RubyGraphCalculator.Core/Angles/` and `RubyGraphCalculator.Core/Trigonometry/` — angles with an
explicit unit, and sine/cosine computed without `System.Math` trigonometric functions.

## `Angle` (sealed class)

An angle with an explicit unit. File: `RubyGraphCalculator.Core/Angles/Angle.cs`.
Stored in radians and normalized on creation to [0, 2π) (= [0°, 360°)) by removing full turns.
The result is never 360° (2π) and never −0. There is no public constructor.

### Properties

| Property | Type | Range | Description |
|---|---|---|---|
| `Radians` | `double` | [0, 2π) | The stored value |
| `Degrees` | `double` | [0°, 360°) | Computed from `Radians` |

### `FromDegrees(double degrees)`

Creates an angle from degrees. Full turns are removed in degrees first, then the value is
converted to radians, so whole-degree angles are normalized exactly (−36000° → 0°).

**Returns:** `Angle`
**Throws:** `ArgumentException` when `degrees` is NaN or infinity.

| Input | `Degrees` |
|---|---|
| 450 | 90 |
| −90 | 270 |
| −450 | 270 |
| 720 | 0 |

### `FromRadians(double radians)`

Creates an angle from radians, removing full turns.

**Returns:** `Angle`
**Throws:** `ArgumentException` when `radians` is NaN or infinity.

### `DegreesToRadians(double degrees)` / `RadiansToDegrees(double radians)` (static)

Plain unit conversions **without** normalization (450 → 7.853981…, −90 → −1.570796…).
NaN and infinity are returned unchanged; never throws. The signal card uses them when the user
switches the phase unit, so the entered value is kept as entered.

```csharp
var phase = Angle.FromDegrees(450);         // phase.Degrees == 90
var shown = Angle.DegreesToRadians(450);    // 7.853981…, not normalized
```

## `Trig` (static class)

File: `RubyGraphCalculator.Core/Trigonometry/Trig.cs`.

### `Sin(Angle angle)`

Reduces the angle from [0, 2π) to [0, π/2] with the symmetries sin(π − x) = sin x,
sin(π + x) = −sin x, sin(2π − x) = −sin x, then sums the Taylor series
x − x³/3! + x⁵/5! − … until the next term no longer changes the sum (at most 30 terms).

**Returns:** `double`
**Throws:** `ArgumentNullException` when `angle` is null.

### `Cos(Angle angle)`

Computed as sin(x + π/2) through `Sin`.

**Returns:** `double`
**Throws:** `ArgumentNullException` when `angle` is null.

```csharp
var value = Trig.Sin(Angle.FromDegrees(30));   // 0.5 (within 1e-9)
```

Core never calls `Math.Sin`, `Math.Cos` or other `Math` trigonometric functions; CI checks this
(see [Run the tests and checks](../howto/run-tests.md)). Tests use `Math.Sin` only as a reference.

## Related

- [Architecture: Angles](../architecture.md#angles-rubygraphcalculatorcoreangles)
- Tests: `RubyGraphCalculator.Core.Tests/Angles/AngleTests.cs`, `RubyGraphCalculator.Core.Tests/Trigonometry/TrigTests.cs`
