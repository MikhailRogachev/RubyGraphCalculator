# Glossary

One term per concept across all docs. Each entry names where it lives in code;
re-check the source before relying on an entry, and add new terms here.

| Term | Meaning | Code |
|---|---|---|
| Angle | Phase value that always carries its unit; stored in radians, normalized to [0°, 360°) | `Core/Angles/Angle.cs` |
| Degrees / radians | The two angle units; degrees are the UI default | `Angle.FromDegrees`, `Angle.FromRadians` |
| Signal (UI) | One sine wave the user adds: frequency, amplitude, phase | `UI/ViewModels/SignalViewModel.cs` |
| Sine component | The Core form of one sine wave | `Core/Signals/SineComponent.cs` |
| Sum of signals | Sampled sum of all components on one time grid (top chart) | `Core/Signals/Signal.cs`, `SignalGenerator.cs` |
| Sample rate | Samples per second (Hz), common to all signals; UI default 10000 Hz | `MainViewModel.DefaultSampleRate`, `SignalLimits` |
| Duration | Length of the generated signal in seconds | `SignalLimits.MinDuration` / `MaxDuration` |
| Nyquist frequency | Sample rate / 2; the highest frequency shown in the spectrum | `AmplitudeSpectrum.NyquistFrequency`, `Aliasing` |
| Aliasing | A frequency above Nyquist appears mirrored below it | `Core/Spectrum/Aliasing.cs` |
| Spectrum | Amplitude per frequency from 0 Hz to Nyquist (bottom chart) | `Core/Spectrum/AmplitudeSpectrum.cs` |
| FFT | The transform that turns the sampled sum into the spectrum (own implementation) | `Core/Spectrum/Fft.cs` |
| Peak | A local maximum in the spectrum, labeled on the chart | `PeakFinder`, `SpectrumPeak`, `UI/ViewModels/PeakLabel.cs` |
| Limits | Allowed ranges of the inputs, all bounds inclusive | `Core/Contracts/SignalLimits.cs`, `SignalValidator` |
| Session | Saved signals and common parameters, restored on next launch | `UI/Services/ISessionStore.cs`, `JsonSessionStore.cs` |

`Core/` = `RubyGraphCalculator.Core/`, `UI/` = `RubyGraphCalculator.UI/`.
