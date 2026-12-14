# How to run the tests and the CI checks locally

**Goal:** know before pushing that CI (`.github/workflows/ci.yml`) will pass.
**Prerequisites:** the project builds ([Build and run](build-and-run.md)).

The project rules (root `CLAUDE.md`) require `dotnet test` to pass before every commit.

## Steps

1. Run all tests (`RubyGraphCalculator.Core.Tests` and `RubyGraphCalculator.UI.Tests`, NUnit):

   ```powershell
   dotnet test
   ```

2. Check the formatting (CI fails if `dotnet format` would change anything):

   ```powershell
   dotnet format --verify-no-changes
   ```

   To fix the formatting instead, run `dotnet format`.

3. Check that Core does not use `Math` trigonometric functions. CI runs this check because the
   tests compare `Trig.Sin` with `Math.Sin`, so an implementation that calls `Math.Sin` would pass
   every test:

   ```powershell
   Get-ChildItem -Path RubyGraphCalculator.Core -Recurse -Filter *.cs | Where-Object { $_.FullName -notmatch '[\\/](bin|obj)[\\/]' } | Select-String -Pattern '\bMathF?\.(Sin|Cos|Tan|Asin|Acos|Atan|Atan2|SinCos|Sinh|Cosh|Tanh)\s*\(|using\s+static\s+System\.MathF?\s*;'
   ```

   No output means the check passes.

## What CI runs

On every push to any branch, on `windows-latest`:

1. The `Math` trigonometry check from step 3.
2. `dotnet restore`
3. `dotnet build --no-restore --configuration Release -warnaserror -p:BuildNumber=<run number>`
4. `dotnet test --no-build --configuration Release --logger "trx" --results-directory TestResults`
5. `dotnet format --verify-no-changes --no-restore`
6. Upload of the `.trx` test results as the `test-results` artifact (always, even after a failure).

## Check the result

`dotnet test` ends with a "Passed!" line for each test project and `Failed: 0`.

## Troubleshooting

| Symptom | Cause | Fix |
|---|---|---|
| CI fails only at "Upload test results" with `ECONNRESET` | A temporary network error between the runner and GitHub | Re-run the failed job; the code is not the cause |
| CI build fails but the local `dotnet build` passes | CI uses `-warnaserror` in Release | Run the Release build from [Build and run](build-and-run.md), step 3, and fix the warnings |
| "Verify formatting" fails | Code not formatted | Run `dotnet format` and commit the result |

## Related

- Test conventions: `RubyGraphCalculator.Core.Tests/CLAUDE.md`, `RubyGraphCalculator.UI.Tests/CLAUDE.md`
- [Architecture: key decisions](../architecture.md#key-decisions)
