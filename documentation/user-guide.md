# User Guide

RubyGraphCalculator shows how a signal turns into a spectrum. You build a signal as the sum of up
to 4 sine waves and see two charts at once: the sum on top and its spectrum below. Change a
number, and both charts are rebuilt.

## The main window

![Main window with two signals (440 Hz and 900 Hz) at 24000 Hz for 4 s: the parameter panel on the left, the Sum of signals and Spectrum charts on the right, the status bar at the bottom](img/main-window-example.png)

- **Left — the parameter panel:** **Common parameters**, the **+ Add signal** button, one card
  per signal (**Signal 1**, **Signal 2**, …) and the **Session** block. If the cards do not fit,
  the panel scrolls.
- **Top right — Sum of signals:** the sum of all signals over time.
- **Bottom right — Spectrum:** how strong each frequency is in the sum. The peaks are numbered,
  and the header lists them: here **1: 440.002 Hz · 1** and **2: 899.963 Hz · 0.965**.
- **Bottom — the status bar:** the state (**Ready**), the number of samples (**Samples: 96000** =
  24000 Hz × 4 s), the distance between spectrum points (**Spectrum step: 0.183 Hz**) and
  **Unsaved changes** when the screen differs from the saved session.

On the very first start there are no signals and both charts are empty.

## Common parameters

![The Common parameters block with the default values: Sample rate 10000 Hz, Duration 1 s](img/common-parameters.png)

These values apply to all signals, because the signals are added on one time grid.

| Field | Unit | Allowed values | Default |
|---|---|---|---|
| **Sample rate** | Hz | 1000 to 192000, a whole number | 10000 |
| **Duration** | s | 0.1 to 20 | 1 |

The sample rate is how many values per second are calculated. Half of it is the **Nyquist
frequency**: the highest frequency the spectrum can show (5000 Hz at the default 10000 Hz).
See [Frequencies above the Nyquist frequency](#frequencies-above-the-nyquist-frequency).

## Session buttons

![The Session block: Clear screen enabled, Delete saved session disabled because nothing is saved yet](img/session.png)

The **Session** block is at the bottom of the parameter panel.

- **Clear screen** removes all signal cards. **Sample rate** and **Duration** stay, and the
  saved session is not touched. It is enabled only when there is at least one card.
- **Delete saved session** deletes the saved session after you confirm
  "Delete the saved session? This cannot be undone." The screen is not touched. It is enabled
  only when a saved session exists.

How a session is saved: see [Save the session](#save-the-session).

## Add a signal

![The + Add signal button, highlighted, under the Common parameters block; both Session buttons are disabled on a first start](img/add-signal.png)

1. Click **+ Add signal**. A new card appears with working values: **Frequency** 440 Hz,
   **Amplitude** 1, **Phase** 0 °. The charts are calculated at once.
2. Add up to 4 signals. With 4 cards the button is disabled.

## Edit the signals

![Three signal cards, Signal 1 to Signal 3, each with 440 Hz, amplitude 1 and phase 0 in degrees](img/signals.png)

Each card has three fields:

| Field | Unit | Allowed values |
|---|---|---|
| **Frequency** | Hz | 40 to 30000 |
| **Amplitude** | — | 0.1 to 5 |
| **Phase** | **°** or **rad** | any number |

- Type a value and leave the field (click elsewhere or press Tab). If the value changed and is
  allowed, both charts are rebuilt. Leaving a field without changing it does nothing.
- Use a dot as the decimal separator: `0.5`, not `0,5`. An empty field becomes `0`.
- **Phase unit:** choose **°** (the default) or **rad** next to the phase field. Switching
  converts the number you typed to the other unit (450° → 7.854 rad) and does not rebuild the
  charts, because the angle stays the same. Switching back restores exactly what you typed.
- **Phase hint:** the phase field keeps what you typed. If that is more than a full turn or
  negative, a grey hint under the field shows the same angle between 0° and 360°: typing `450`
  shows **= 90.000°**, typing `-90` shows **= 270.000°**.
- **Remove a signal** with the **✕** button in the card header. The remaining cards are numbered
  again without gaps.

If a value is not allowed, a red message appears under the field and the charts keep the last
valid result until you fix it. See [Error messages](#error-messages).
<!-- TODO: screenshot: a signal card with a red error message under the Frequency field -->

## Sum of signals chart

![The Sum of signals chart for three 440 Hz signals with amplitude 1 and phase 0: a sine wave between −3 and 3 over the first 0.0114 s](img/sin-graphics.png)

The top chart shows the sum of all signals over time (**Time, s**) and its **Value**.

- It starts by showing 5 periods of the lowest frequency (or the whole signal if it is shorter).
  Here: 5 periods of 440 Hz ≈ 0.0114 s.
- The value axis is fixed at ± the sum of the amplitudes, so it does not jump when you change a
  phase. Three signals of amplitude 1 and phase 0 add up to one wave of amplitude 3.
- The sum is not scaled down: four signals of amplitude 5 can reach 20.
- Zoom and pan with the mouse. **Reset zoom** returns to the starting view.

## Spectrum chart

![The Spectrum chart for the same three signals: one peak numbered 1 at about 440 Hz with height 2.98; the header shows 1: 440.063 Hz · 2.98](img/spectr-graphic.png)

The bottom chart shows the **Amplitude** of each **Frequency, Hz** in the sum, from 0 Hz to the
Nyquist frequency (5000 Hz here).

- **Peaks:** up to 4 peaks are numbered on the chart, the highest first. The header lists each
  one as "number: frequency Hz · amplitude". Small bumps below 10 % of the highest peak are not
  counted.
- **Why 2.98 and not 3:** the spectrum has points only every **Spectrum step** (0.61 Hz at
  10000 Hz for 1 s). 440 Hz falls between two points, so the peak is shown at the nearest point
  (440.063 Hz) and is a little lower, and some energy spreads to the neighbouring points. This is
  expected, not an error. A frequency that falls exactly on a spectrum point gives the full height.
- Zoom in to see each spectrum point as a marker. **Reset zoom** returns to 0 Hz … Nyquist.

### Frequencies above the Nyquist frequency

A sampled signal cannot show frequencies above half the sample rate. If a signal's frequency is
higher, the simulator still calculates it, and a warning appears in **Common parameters**:

> Signal 3: 6000 Hz is above the Nyquist frequency (5000 Hz). In the spectrum it appears at 4000 Hz (aliasing).

**Worked example:** sample rate 10000 Hz, so the Nyquist frequency is 5000 Hz. A 6000 Hz signal
is 1000 Hz above it and appears mirrored 1000 Hz below it, at 4000 Hz. This effect is called
**aliasing**. Raise the sample rate above 12000 Hz and the peak moves to 6000 Hz and the warning
disappears.

If the frequency is exactly the Nyquist frequency, the warning is:

> Signal 1: 5000 Hz is exactly the Nyquist frequency. Its samples depend on the phase: at 0° they are all zero.

With only two samples per period, every sample hits the same points of the wave: at phase 0° the
zero crossings, at 90° the peaks.
<!-- TODO: screenshot: the Common parameters block with a Nyquist warning (e.g. 6000 Hz at 10000 Hz) and the spectrum peak at 4000 Hz -->

## While the charts are calculated

Long signals (up to 20 s at 192000 Hz) take a moment. While the calculation runs, the status bar
shows **Calculating…**, a progress bar and a **Cancel calculation** button; the fields and the
**+ Add signal** and **✕** buttons are disabled. After a cancel both charts are empty and your
values stay; the next change starts a new calculation. If a calculation fails, the status bar
shows **Calculation failed**.
<!-- TODO: screenshot: the status bar during a calculation, with Calculating… and Cancel calculation -->

## Save the session

![The Save the session? question with the buttons Yes, No and Cancel, shown when closing the window](img/save-session.png)

The simulator saves your parameters (sample rate, duration and, for each signal, frequency,
amplitude, phase as typed and its unit) when you close the window. The charts are not saved: on
the next start they are calculated again from the saved values.

When you close the window:

- If the screen differs from the saved session, it asks **Save the session?**
  - **Yes** saves and closes. If there are no signals, the saved session is deleted instead.
  - **No** closes and keeps the previously saved session.
  - **Cancel** keeps the window open.
- If nothing changed, or nothing is saved and the screen is empty, the window closes without a
  question.
- If a field shows an error, it asks **The window will close** (OK / Cancel) and does not save.
- During a calculation the window does not close: **Cancel the calculation first**.

Only one session is kept, in `%AppData%\RubyGraphCalculator\data`. On the next start it is loaded
and the charts are drawn at once. If the file is damaged, a message starting with "The saved
session could not be loaded" appears and the simulator starts with a clean screen.

## Error messages

| Message | Meaning | What to do |
|---|---|---|
| Use a dot as the decimal separator | The number contains a comma | Type `0.5`, not `0,5` |
| Enter a number | The text is not a number | Type digits, for example `440` or `1e3` |
| Enter a whole number | The sample rate has a fraction | Type a whole number, for example `44100` |
| Frequency must be between 40 and 30000 Hz | Frequency out of range | Type 40 to 30000 |
| Amplitude must be between 0.1 and 5 | Amplitude out of range | Type 0.1 to 5 |
| Sample rate must be between 1000 and 192000 Hz | Sample rate out of range | Type 1000 to 192000 |
| Duration must be between 0.1 and 20 s | Duration out of range | Type 0.1 to 20 |
| The session could not be saved: … | The file could not be written | Read the reason; the window stays open, close again after fixing it or answer **No** |
| The saved session could not be deleted: … | The file could not be deleted | Read the reason and try again |
