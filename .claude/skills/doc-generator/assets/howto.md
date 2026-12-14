<!--
TEMPLATE: developer how-to (Diátaxis: how-to) → documentation/howto/{task}.md, one task per file.
Examples: build and run, run the tests, add a Core calculation with its tests, add a field
to the signal card. Commands must exist (root CLAUDE.md "Commands", .csproj, global.json).
Project rules from CLAUDE.md (branch per task, dotnet test before commit, PR via gh) apply.
No theory here: link to the architecture instead.
-->
# How to {do the task}

**Goal:** {what the reader will have at the end}
**Prerequisites:** {.NET SDK version from global.json, Windows 10 2004+ for the UI, ...}

## Steps

1. {Action}

   ```powershell
   {real command, e.g. dotnet test}
   ```

2. {Action}

## Check the result

{Expected output, test count, window that opens.}

## Troubleshooting

| Symptom | Cause | Fix |
|---|---|---|
| {error message} | {cause} | {fix} |
