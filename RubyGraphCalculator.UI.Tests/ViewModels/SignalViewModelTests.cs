using RubyGraphCalculator.Core.Angles;
using RubyGraphCalculator.UI.Services;
using RubyGraphCalculator.UI.ViewModels;

namespace RubyGraphCalculator.UI.Tests.ViewModels;

[TestFixture]
public sealed class SignalViewModelTests
{
    private const double Tolerance = 1e-9;

    private const string Frequency = nameof(SignalViewModel.FrequencyText);
    private const string Amplitude = nameof(SignalViewModel.AmplitudeText);
    private const string Phase = nameof(SignalViewModel.PhaseText);

    private static SignalViewModel CreateCard() => new(_ => { });

    /// <summary>Sets a text field, as the binding does when the user leaves it.</summary>
    private static void SetText(SignalViewModel card, string field, string text)
    {
        switch (field)
        {
            case Frequency:
                card.FrequencyText = text;
                break;
            case Amplitude:
                card.AmplitudeText = text;
                break;
            case Phase:
                card.PhaseText = text;
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(field), field, "Unknown field.");
        }
    }

    private static string GetText(SignalViewModel card, string field) => field switch
    {
        Frequency => card.FrequencyText,
        Amplitude => card.AmplitudeText,
        Phase => card.PhaseText,
        _ => throw new ArgumentOutOfRangeException(nameof(field), field, "Unknown field."),
    };

    private static List<string> ErrorsOf(SignalViewModel card, string field) =>
        card.GetErrors(field).Cast<string>().ToList();

    /// <summary>Counts how many times ValueCommitted is raised.</summary>
    private sealed class CommitCounter
    {
        public CommitCounter(SignalViewModel card)
        {
            card.ValueCommitted += (_, _) => Count++;
        }

        public int Count { get; private set; }
    }

    // Defaults

    [Test]
    public void NewCard_HasDefaultTexts()
    {
        var card = CreateCard();

        Assert.Multiple(() =>
        {
            Assert.That(card.FrequencyText, Is.EqualTo("440"));
            Assert.That(card.AmplitudeText, Is.EqualTo("1"));
            Assert.That(card.PhaseText, Is.EqualTo("0"));
        });
    }

    [Test]
    public void NewCard_PhaseIsInDegrees()
    {
        var card = CreateCard();

        Assert.Multiple(() =>
        {
            Assert.That(card.IsPhaseInDegrees, Is.True);
            Assert.That(card.IsPhaseInRadians, Is.False);
        });
    }

    [Test]
    public void NewCard_HasNoErrors()
    {
        var card = CreateCard();

        Assert.That(card.HasErrors, Is.False);
    }

    [Test]
    public void NewCard_PhaseHintIsEmpty()
    {
        var card = CreateCard();

        Assert.That(card.PhaseHint, Is.EqualTo(string.Empty));
    }

    [Test]
    public void NewCard_ToComponent_Returns440Hz1Amplitude0Degrees()
    {
        var card = CreateCard();

        var component = card.ToComponent();

        Assert.That(component, Is.Not.Null);
        Assert.Multiple(() =>
        {
            Assert.That(component!.Frequency, Is.EqualTo(440.0));
            Assert.That(component.Amplitude, Is.EqualTo(1.0));
            Assert.That(component.Phase.Degrees, Is.EqualTo(0.0));
        });
    }

    // Input errors (step 1: is the text a number)

    [TestCase(Frequency)]
    [TestCase(Amplitude)]
    [TestCase(Phase)]
    public void SetText_Comma_ReportsDotSeparatorError(string field)
    {
        var card = CreateCard();

        SetText(card, field, "0,5");

        Assert.That(ErrorsOf(card, field), Is.EqualTo(new[] { "Use a dot as the decimal separator" }));
    }

    [TestCase(Frequency, "abc")]
    [TestCase(Frequency, "NaN")]
    [TestCase(Frequency, "Infinity")]
    [TestCase(Amplitude, "abc")]
    [TestCase(Amplitude, "NaN")]
    [TestCase(Amplitude, "Infinity")]
    [TestCase(Phase, "abc")]
    [TestCase(Phase, "NaN")]
    [TestCase(Phase, "Infinity")]
    public void SetText_NotANumber_ReportsEnterANumber(string field, string text)
    {
        var card = CreateCard();

        SetText(card, field, text);

        Assert.That(ErrorsOf(card, field), Is.EqualTo(new[] { "Enter a number" }));
    }

    [Test]
    public void FrequencyText_ExponentForm_IsValid()
    {
        var card = CreateCard();

        card.FrequencyText = "1e3";

        Assert.That(ErrorsOf(card, Frequency), Is.Empty);
    }

    [TestCase(Frequency)]
    [TestCase(Amplitude)]
    [TestCase(Phase)]
    public void SetText_InvalidText_KeepsTheText(string field)
    {
        var card = CreateCard();

        SetText(card, field, "abc");

        Assert.That(GetText(card, field), Is.EqualTo("abc"));
    }

    // Empty field counts as 0

    [TestCase(Frequency)]
    [TestCase(Amplitude)]
    [TestCase(Phase)]
    public void SetText_Empty_TextBecomesZero(string field)
    {
        var card = CreateCard();

        SetText(card, field, string.Empty);

        Assert.That(GetText(card, field), Is.EqualTo("0"));
    }

    [Test]
    public void PhaseText_Empty_IsValid()
    {
        var card = CreateCard();

        card.PhaseText = string.Empty;

        Assert.That(ErrorsOf(card, Phase), Is.Empty);
    }

    [Test]
    public void AmplitudeText_Empty_ReportsRangeError()
    {
        var card = CreateCard();

        card.AmplitudeText = string.Empty;

        Assert.That(ErrorsOf(card, Amplitude), Is.EqualTo(new[] { "Amplitude must be between 0.1 and 5" }));
    }

    // Range errors (step 2: SignalValidator)

    [TestCase("30")]
    [TestCase("30001")]
    public void FrequencyText_OutOfRange_ReportsRangeError(string text)
    {
        var card = CreateCard();

        card.FrequencyText = text;

        Assert.That(ErrorsOf(card, Frequency), Is.EqualTo(new[] { "Frequency must be between 40 and 30000 Hz" }));
    }

    [TestCase("0.05")]
    [TestCase("6")]
    public void AmplitudeText_OutOfRange_ReportsRangeError(string text)
    {
        var card = CreateCard();

        card.AmplitudeText = text;

        Assert.That(ErrorsOf(card, Amplitude), Is.EqualTo(new[] { "Amplitude must be between 0.1 and 5" }));
    }

    [TestCase("40")]
    [TestCase("30000")]
    public void FrequencyText_OnBound_IsValid(string text)
    {
        var card = CreateCard();

        card.FrequencyText = text;

        Assert.That(ErrorsOf(card, Frequency), Is.Empty);
    }

    [TestCase(Frequency, "30", "500")]
    [TestCase(Frequency, "abc", "500")]
    [TestCase(Amplitude, "6", "2")]
    [TestCase(Phase, "abc", "45")]
    public void SetText_CorrectedAfterError_ClearsError(string field, string invalid, string valid)
    {
        var card = CreateCard();
        SetText(card, field, invalid);

        SetText(card, field, valid);

        Assert.Multiple(() =>
        {
            Assert.That(ErrorsOf(card, field), Is.Empty);
            Assert.That(card.HasErrors, Is.False);
        });
    }

    // Phase hint (degrees)

    [TestCase("450", "= 90.000°")]
    [TestCase("360", "= 0.000°")]
    [TestCase("-90", "= 270.000°")]
    [TestCase("90", "")]
    [TestCase("-0", "")]
    public void PhaseText_InDegrees_ShowsHintOnlyWhenNormalizedValueDiffers(string text, string expectedHint)
    {
        var card = CreateCard();

        card.PhaseText = text;

        Assert.That(card.PhaseHint, Is.EqualTo(expectedHint));
    }

    // Phase unit switch

    [Test]
    public void SwitchToRadians_ConvertsTextWithoutNormalizing()
    {
        var card = CreateCard();
        card.PhaseText = "450";

        card.IsPhaseInRadians = true;

        Assert.That(card.PhaseText, Is.EqualTo("7.854"));
    }

    [Test]
    public void SwitchToRadians_HintShowsNormalizedRadians()
    {
        var card = CreateCard();
        card.PhaseText = "450";

        card.IsPhaseInRadians = true;

        Assert.That(card.PhaseHint, Is.EqualTo("= 1.571 rad"));
    }

    [Test]
    public void SwitchToRadiansAndBack_RestoresEnteredText()
    {
        var card = CreateCard();
        card.PhaseText = "450";
        card.IsPhaseInRadians = true;

        card.IsPhaseInDegrees = true;

        Assert.That(card.PhaseText, Is.EqualTo("450"));
    }

    [Test]
    public void SwitchToRadians_ToComponentKeepsExactAngle()
    {
        var card = CreateCard();
        card.PhaseText = "450";

        card.IsPhaseInRadians = true;
        var component = card.ToComponent();

        Assert.That(component, Is.Not.Null);
        Assert.That(component!.Phase.Radians, Is.EqualTo(Angle.FromDegrees(450).Radians));
    }

    [Test]
    public void EditInRadians_ThenSwitchToDegrees_ConvertsNewValue()
    {
        var card = CreateCard();
        card.IsPhaseInRadians = true;
        card.PhaseText = "1";

        card.IsPhaseInDegrees = true;

        Assert.That(card.PhaseText, Is.EqualTo("57.296"));
    }

    [Test]
    public void EditInRadians_ToComponentUsesRadians()
    {
        var card = CreateCard();
        card.IsPhaseInRadians = true;

        card.PhaseText = "1";
        var component = card.ToComponent();

        Assert.That(component, Is.Not.Null);
        Assert.That(component!.Phase.Radians, Is.EqualTo(1.0).Within(Tolerance));
    }

    [Test]
    public void SwitchUnit_WithInvalidPhase_KeepsText()
    {
        var card = CreateCard();
        card.PhaseText = "abc";

        card.IsPhaseInRadians = true;

        Assert.That(card.PhaseText, Is.EqualTo("abc"));
    }

    [Test]
    public void SwitchUnit_WithInvalidPhase_KeepsError()
    {
        var card = CreateCard();
        card.PhaseText = "abc";

        card.IsPhaseInRadians = true;

        Assert.That(ErrorsOf(card, Phase), Is.EqualTo(new[] { "Enter a number" }));
    }

    [TestCase(true, true, false, true)]
    [TestCase(true, false, true, false)]
    [TestCase(false, true, true, false)]
    [TestCase(false, false, false, true)]
    public void SetUnitProperty_OtherPropertyIsOpposite(
        bool setRadians, bool value, bool expectedDegrees, bool expectedRadians)
    {
        var card = CreateCard();

        if (setRadians)
        {
            card.IsPhaseInRadians = value;
        }
        else
        {
            card.IsPhaseInDegrees = value;
        }

        Assert.Multiple(() =>
        {
            Assert.That(card.IsPhaseInDegrees, Is.EqualTo(expectedDegrees));
            Assert.That(card.IsPhaseInRadians, Is.EqualTo(expectedRadians));
        });
    }

    [Test]
    public void SwitchUnitBackAndForth_DoesNotRaiseValueCommitted()
    {
        var card = CreateCard();
        card.PhaseText = "450";
        var counter = new CommitCounter(card);

        card.IsPhaseInRadians = true;
        card.IsPhaseInDegrees = true;

        Assert.That(counter.Count, Is.EqualTo(0));
    }

    // ValueCommitted

    [TestCase(Frequency, "500")]
    [TestCase(Amplitude, "2")]
    [TestCase(Phase, "45")]
    public void SetText_ValidChangedValue_RaisesValueCommittedOnce(string field, string text)
    {
        var card = CreateCard();
        var counter = new CommitCounter(card);

        SetText(card, field, text);

        Assert.That(counter.Count, Is.EqualTo(1));
    }

    [TestCase(Frequency, "30")]
    [TestCase(Frequency, "abc")]
    [TestCase(Amplitude, "6")]
    [TestCase(Phase, "abc")]
    public void SetText_InvalidValue_DoesNotRaiseValueCommitted(string field, string text)
    {
        var card = CreateCard();
        var counter = new CommitCounter(card);

        SetText(card, field, text);

        Assert.That(counter.Count, Is.EqualTo(0));
    }

    [Test]
    public void FrequencyText_SameValueDifferentText_DoesNotRaiseValueCommitted()
    {
        var card = CreateCard();
        var counter = new CommitCounter(card);

        card.FrequencyText = "440.0";

        Assert.That(counter.Count, Is.EqualTo(0));
    }

    [Test]
    public void FrequencyText_InvalidThenLastValidValue_DoesNotRaiseValueCommitted()
    {
        var card = CreateCard();
        var counter = new CommitCounter(card);

        card.FrequencyText = "abc";
        card.FrequencyText = "440";

        Assert.That(counter.Count, Is.EqualTo(0));
    }

    [Test]
    public void FrequencyText_InvalidThenNewValidValue_RaisesValueCommittedOnce()
    {
        var card = CreateCard();
        var counter = new CommitCounter(card);

        card.FrequencyText = "abc";
        card.FrequencyText = "500";

        Assert.That(counter.Count, Is.EqualTo(1));
    }

    // ValueCommitted for the phase compares the normalized angle

    [TestCase("0", "360")]
    [TestCase("90", "450")]
    public void PhaseText_SameNormalizedAngle_DoesNotRaiseValueCommitted(string first, string second)
    {
        var card = CreateCard();
        card.PhaseText = first;
        var counter = new CommitCounter(card);

        card.PhaseText = second;

        Assert.That(counter.Count, Is.EqualTo(0));
    }

    [Test]
    public void PhaseText_DifferentNormalizedAngle_RaisesValueCommittedOnce()
    {
        var card = CreateCard();
        card.PhaseText = "90";
        var counter = new CommitCounter(card);

        card.PhaseText = "450.5";

        Assert.That(counter.Count, Is.EqualTo(1));
    }

    [Test]
    public void PhaseText_Invalid_PhaseHintIsEmpty()
    {
        var card = CreateCard();

        card.PhaseText = "abc";

        Assert.That(card.PhaseHint, Is.EqualTo(string.Empty));
    }

    // ToComponent

    [TestCase(Frequency)]
    [TestCase(Amplitude)]
    [TestCase(Phase)]
    public void ToComponent_FieldHasError_ReturnsNull(string field)
    {
        var card = CreateCard();
        SetText(card, field, "abc");

        var component = card.ToComponent();

        Assert.That(component, Is.Null);
    }

    [Test]
    public void ToComponent_AfterEdits_ReturnsEnteredValues()
    {
        var card = CreateCard();
        card.FrequencyText = "1000";
        card.AmplitudeText = "2.5";
        card.PhaseText = "450";

        var component = card.ToComponent();

        Assert.That(component, Is.Not.Null);
        Assert.Multiple(() =>
        {
            Assert.That(component!.Frequency, Is.EqualTo(1000.0));
            Assert.That(component.Amplitude, Is.EqualTo(2.5));
            Assert.That(component.Phase.Degrees, Is.EqualTo(90.0).Within(Tolerance));
        });
    }

    // Remove

    [Test]
    public void RemoveCommand_Execute_CallsActionWithThisCard()
    {
        var removed = new List<SignalViewModel>();
        var card = new SignalViewModel(removed.Add);

        card.RemoveCommand.Execute(null);

        Assert.That(removed, Is.EqualTo(new[] { card }));
    }

    [Test]
    public void Constructor_NullAction_ThrowsArgumentNullException()
    {
        Assert.That(() => new SignalViewModel(null!), Throws.ArgumentNullException);
    }

    [Test]
    public void RemoveCommand_WithoutCanRemove_IsAlwaysEnabled()
    {
        var card = new SignalViewModel(_ => { });

        Assert.That(card.RemoveCommand.CanExecute(null), Is.True);
    }

    [Test]
    public void RemoveCommand_CanRemoveReturnsFalse_IsDisabled()
    {
        var card = new SignalViewModel(_ => { }, () => false);

        Assert.That(card.RemoveCommand.CanExecute(null), Is.False);
    }

    [Test]
    public void RemoveCommand_CanExecuteFollowsCanRemove()
    {
        var canRemove = true;
        var card = new SignalViewModel(_ => { }, () => canRemove);
        var enabledBefore = card.RemoveCommand.CanExecute(null);

        canRemove = false;

        Assert.Multiple(() =>
        {
            Assert.That(enabledBefore, Is.True);
            Assert.That(card.RemoveCommand.CanExecute(null), Is.False);
        });
    }

    // Number and title

    [Test]
    public void SetNumber_TitleShowsNumber()
    {
        var card = CreateCard();

        card.Number = 2;

        Assert.That(card.Title, Is.EqualTo("Signal 2"));
    }

    [Test]
    public void SetNumber_RaisesPropertyChangedForTitle()
    {
        var card = CreateCard();
        var changes = new List<string?>();
        card.PropertyChanged += (_, e) => changes.Add(e.PropertyName);

        card.Number = 2;

        Assert.That(changes, Does.Contain(nameof(SignalViewModel.Title)));
    }

    // Change notification

    /// <summary>Collects the names of the properties reported by PropertyChanged.</summary>
    private static List<string?> RecordChanges(SignalViewModel card)
    {
        var names = new List<string?>();
        card.PropertyChanged += (_, e) => names.Add(e.PropertyName);
        return names;
    }

    // The phase field already shows "0": the text box still holds "" and must be told to show "0" again.
    [TestCase(Frequency)]
    [TestCase(Amplitude)]
    [TestCase(Phase)]
    public void SetText_Empty_RaisesPropertyChangedForField(string field)
    {
        var card = CreateCard();
        var changes = RecordChanges(card);

        SetText(card, field, string.Empty);

        Assert.That(changes, Does.Contain(field));
    }

    [Test]
    public void SwitchUnit_RaisesPropertyChangedForPhaseProperties()
    {
        var card = CreateCard();
        card.PhaseText = "450";
        var changes = RecordChanges(card);

        card.IsPhaseInRadians = true;

        Assert.That(changes, Is.SupersetOf(new[]
        {
            nameof(SignalViewModel.PhaseText),
            nameof(SignalViewModel.PhaseHint),
            nameof(SignalViewModel.IsPhaseInDegrees),
            nameof(SignalViewModel.IsPhaseInRadians),
        }));
    }

    [Test]
    public void SetPhaseText_RaisesPropertyChangedForPhaseHint()
    {
        var card = CreateCard();
        var changes = RecordChanges(card);

        card.PhaseText = "450";

        Assert.That(changes, Does.Contain(nameof(SignalViewModel.PhaseHint)));
    }

    // Radio buttons write both properties, in either order.
    [TestCase(true)]
    [TestCase(false)]
    public void SwitchToRadians_BothRadioButtonsWritten_ConvertsOnce(bool radiansFirst)
    {
        var card = CreateCard();
        card.PhaseText = "450";

        if (radiansFirst)
        {
            card.IsPhaseInRadians = true;
            card.IsPhaseInDegrees = false;
        }
        else
        {
            card.IsPhaseInDegrees = false;
            card.IsPhaseInRadians = true;
        }

        Assert.That(card.PhaseText, Is.EqualTo("7.854"));
    }

    [TestCase(true)]
    [TestCase(false)]
    public void SetAlreadySelectedUnit_RaisesNothing(bool setDegrees)
    {
        var card = CreateCard();
        card.PhaseText = "450";
        var changes = RecordChanges(card);

        if (setDegrees)
        {
            card.IsPhaseInDegrees = true;
        }
        else
        {
            card.IsPhaseInRadians = false;
        }

        Assert.That(changes, Is.Empty);
    }

    [TestCase(true)]
    [TestCase(false)]
    public void SetAlreadySelectedUnit_ChangesNothing(bool setDegrees)
    {
        var card = CreateCard();
        card.PhaseText = "450";

        if (setDegrees)
        {
            card.IsPhaseInDegrees = true;
        }
        else
        {
            card.IsPhaseInRadians = false;
        }

        Assert.Multiple(() =>
        {
            Assert.That(card.PhaseText, Is.EqualTo("450"));
            Assert.That(card.PhaseHint, Is.EqualTo("= 90.000°"));
            Assert.That(card.IsPhaseInDegrees, Is.True);
            Assert.That(card.IsPhaseInRadians, Is.False);
        });
    }

    // Phase hint (radians)

    [TestCase("1", "")]
    [TestCase("-1", "= 5.283 rad")]
    [TestCase("7", "= 0.717 rad")]
    public void PhaseText_InRadians_ShowsHintOnlyWhenNormalizedValueDiffers(string text, string expectedHint)
    {
        var card = CreateCard();
        card.IsPhaseInRadians = true;

        card.PhaseText = text;

        Assert.That(card.PhaseHint, Is.EqualTo(expectedHint));
    }

    // ===== Session state =====

    [Test]
    public void GetState_NewCard_DefaultTexts()
    {
        var card = CreateCard();

        Assert.That(card.GetState(), Is.EqualTo(new SignalState("440", "1", "0", false, false)));
    }

    [Test]
    public void GetState_450DegreesShownInRadians_SavedAsEntered()
    {
        var card = CreateCard();
        card.PhaseText = "450";
        card.IsPhaseInRadians = true;

        Assert.That(card.GetState(), Is.EqualTo(new SignalState("440", "1", "450", false, true)));
    }

    [Test]
    public void GetState_TextsAsTyped()
    {
        var card = CreateCard();
        card.FrequencyText = "1e3";
        card.AmplitudeText = "2.50";

        Assert.That(card.GetState(), Is.EqualTo(new SignalState("1e3", "2.50", "0", false, false)));
    }

    [Test]
    public void Restore_450DegreesShownInRadians_ShowsRadiansAndSwitchesBackTo450()
    {
        var card = CreateCard();

        card.Restore(new SignalState("440", "1", "450", false, true));

        Assert.Multiple(() =>
        {
            Assert.That(card.IsPhaseInRadians, Is.True);
            Assert.That(card.PhaseText, Is.EqualTo("7.854"));
        });

        card.IsPhaseInDegrees = true;

        Assert.That(card.PhaseText, Is.EqualTo("450"));
    }

    [Test]
    public void Restore_RadiansShownInDegrees_ShowsDegreesAndSwitchesBack()
    {
        var card = CreateCard();

        card.Restore(new SignalState("440", "1", "1.5", true, false));

        Assert.Multiple(() =>
        {
            Assert.That(card.IsPhaseInDegrees, Is.True);
            Assert.That(card.PhaseText, Is.EqualTo("85.944"));
        });

        card.IsPhaseInRadians = true;

        Assert.That(card.PhaseText, Is.EqualTo("1.5"));
    }

    [Test]
    public void Restore_SetsTextsAndComponent()
    {
        var card = CreateCard();

        card.Restore(new SignalState("1e3", "2.5", "90", false, false));

        var component = card.ToComponent();
        Assert.Multiple(() =>
        {
            Assert.That(card.FrequencyText, Is.EqualTo("1e3"));
            Assert.That(card.AmplitudeText, Is.EqualTo("2.5"));
            Assert.That(card.PhaseText, Is.EqualTo("90"));
            Assert.That(card.IsPhaseInDegrees, Is.True);
            Assert.That(component, Is.Not.Null);
            Assert.That(component!.Frequency, Is.EqualTo(1000.0).Within(Tolerance));
            Assert.That(component.Amplitude, Is.EqualTo(2.5).Within(Tolerance));
            Assert.That(component.Phase.Degrees, Is.EqualTo(90.0).Within(Tolerance));
        });
    }

    [Test]
    public void Restore_ThenGetState_SameState()
    {
        var card = CreateCard();
        var state = new SignalState("1e3", "0.5", "1.5", true, false);

        card.Restore(state);

        Assert.That(card.GetState(), Is.EqualTo(new SignalState("1e3", "0.5", "1.5", true, false)));
    }

    [Test]
    public void Restore_RaisesNoValueCommitted()
    {
        var card = CreateCard();
        var counter = new CommitCounter(card);

        card.Restore(new SignalState("1000", "2.5", "450", false, true));

        Assert.That(counter.Count, Is.EqualTo(0));
    }

    [Test]
    public void Restore_InvalidText_ErrorShown()
    {
        var card = CreateCard();

        card.Restore(new SignalState("abc", "1", "0", false, false));

        Assert.Multiple(() =>
        {
            Assert.That(card.FrequencyText, Is.EqualTo("abc"));
            Assert.That(ErrorsOf(card, Frequency), Is.EqualTo(new[] { "Enter a number" }));
            Assert.That(card.HasErrors, Is.True);
            Assert.That(card.ToComponent(), Is.Null);
        });
    }
}
