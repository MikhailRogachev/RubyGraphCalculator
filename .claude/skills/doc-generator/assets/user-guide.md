<!--
TEMPLATE: end-user guide (Diátaxis: tutorial + how-to) → documentation/user-guide.md.
The file already exists and already links the screenshots below, in this order.
Extend it, don't replace it: keep every image link and its order, replace the alt text
"img" with a meaningful one, and write the text around each image after opening it.
Reader: a student learning signals and spectra, not a programmer: no class names.
Every label in **bold** is copied from the .xaml (Content, Header, Text, Title).
Every range and default is copied from SignalLimits / MainViewModel and given with its unit.
A step that needs a picture that doesn't exist → an HTML comment
"TODO: screenshot: what to capture" at that place.
-->
# User Guide

{One or two sentences: what the simulator teaches (a sum of sine waves and its spectrum).}

## The main window

![{alt: what main-window-example.png shows}](img/main-window-example.png)

{Parameter panel, "Sum of signals" chart, "Spectrum" chart, status bar: one line each,
as visible on the screenshot.}

## Common parameters

![{alt}](img/common-parameters.png)

| Field | Unit | Range | Default |
|---|---|---|---|
| **{Sample rate label}** | Hz | {min}–{max} | {default} |
| **{Duration label}** | s | {min}–{max} | {default} |

## Session

![{alt}](img/session.png)

{The session buttons shown on the screenshot and what each does.}

## Add a signal

![{alt}](img/add-signal.png)

1. Click **{+ Add signal}**. {What appears; the limit of signals.}
2. Enter **{Frequency}**, **{Amplitude}**, **{Phase}**. {Ranges with units.}
3. Choose the phase unit: **°** or **rad**. {Default; what switching does.}

## Several signals

![{alt}](img/signals.png)

{Numbering of cards, removing a card, validation messages.}

## Sum of signals chart

![{alt}](img/sin-graphics.png)

{What the axes show; values visible on the screenshot.}

## Spectrum chart

![{alt}](img/spectr-graphic.png)

{Peaks and their labels, the Nyquist frequency, what the axes show.}

### Frequencies above the Nyquist frequency

{The warning the user sees (exact text), why the signal is still drawn, where the
alias appears in the spectrum. A worked example with real numbers.}

## Save the session

![{alt}](img/save-session.png)

{Save, load, clear, delete; what happens on close with unsaved changes.}

## Error messages

| Message | Meaning | What to do |
|---|---|---|
| {exact text from RangeErrorMessages / the view model} | {meaning} | {fix} |
