using RubyGraphCalculator.UI.ViewModels;

namespace RubyGraphCalculator.UI.Tests.ViewModels;

[TestFixture]
public sealed class ViewModelBaseTests
{
    private sealed class TestViewModel : ViewModelBase
    {
        private double _amplitude = 1.0;
        private string? _name;

        public bool LastResult { get; private set; }

        public double Amplitude
        {
            get => _amplitude;
            set => LastResult = SetProperty(ref _amplitude, value);
        }

        public string? Name
        {
            get => _name;
            set => LastResult = SetProperty(ref _name, value);
        }

        // SetErrors and ClearErrors are protected: these wrappers let the tests call them.
        public void ReportErrors(string propertyName, IEnumerable<string> errors) =>
            SetErrors(propertyName, errors);

        public void RemoveErrors(string propertyName) => ClearErrors(propertyName);
    }

    /// <summary>Collects the property names reported by ErrorsChanged.</summary>
    private static List<string?> RecordErrorChanges(ViewModelBase viewModel)
    {
        var names = new List<string?>();
        viewModel.ErrorsChanged += (_, e) => names.Add(e.PropertyName);
        return names;
    }

    private static List<string> ErrorsOf(ViewModelBase viewModel, string propertyName) =>
        viewModel.GetErrors(propertyName).Cast<string>().ToList();

    /// <summary>Collects the names of the properties reported by PropertyChanged.</summary>
    private static List<string?> RecordChanges(ViewModelBase viewModel)
    {
        var names = new List<string?>();
        viewModel.PropertyChanged += (_, e) => names.Add(e.PropertyName);
        return names;
    }

    // Value changes

    [Test]
    public void SetProperty_DifferentValue_RaisesPropertyChangedOnceWithPropertyName()
    {
        var viewModel = new TestViewModel();
        var changes = RecordChanges(viewModel);

        viewModel.Amplitude = 2.5;

        Assert.That(changes, Is.EqualTo(new[] { nameof(TestViewModel.Amplitude) }));
    }

    // Without subscribers: the event must not be raised through a null reference.
    [Test]
    public void SetProperty_DifferentValue_ReturnsTrueAndStoresValue()
    {
        var viewModel = new TestViewModel();

        viewModel.Amplitude = 2.5;

        Assert.Multiple(() =>
        {
            Assert.That(viewModel.LastResult, Is.True);
            Assert.That(viewModel.Amplitude, Is.EqualTo(2.5));
        });
    }

    [Test]
    public void SetProperty_DifferentValue_SenderIsViewModel()
    {
        var viewModel = new TestViewModel();
        object? sender = null;
        viewModel.PropertyChanged += (s, _) => sender = s;

        viewModel.Amplitude = 2.5;

        Assert.That(sender, Is.SameAs(viewModel));
    }

    // A binding reads the property when the event arrives, so the value must be stored before that.
    [Test]
    public void SetProperty_DifferentValue_HandlerSeesNewValue()
    {
        var viewModel = new TestViewModel();
        var seen = 0.0;
        viewModel.PropertyChanged += (_, _) => seen = viewModel.Amplitude;

        viewModel.Amplitude = 2.5;

        Assert.That(seen, Is.EqualTo(2.5));
    }

    [TestCase(null, "a")]
    [TestCase("a", null)]
    [TestCase("a", "b")]
    public void SetProperty_DifferentReference_RaisesPropertyChangedAndReturnsTrue(string? before, string? after)
    {
        var viewModel = new TestViewModel { Name = before };
        var changes = RecordChanges(viewModel);

        viewModel.Name = after;

        Assert.Multiple(() =>
        {
            Assert.That(changes, Is.EqualTo(new[] { nameof(TestViewModel.Name) }));
            Assert.That(viewModel.LastResult, Is.True);
            Assert.That(viewModel.Name, Is.EqualTo(after));
        });
    }

    // Value stays the same

    [Test]
    public void SetProperty_SameValue_DoesNotRaiseAndReturnsFalse()
    {
        var viewModel = new TestViewModel { Amplitude = 2.5 };
        var changes = RecordChanges(viewModel);

        viewModel.Amplitude = 2.5;

        Assert.Multiple(() =>
        {
            Assert.That(changes, Is.Empty);
            Assert.That(viewModel.LastResult, Is.False);
            Assert.That(viewModel.Amplitude, Is.EqualTo(2.5));
        });
    }

    [Test]
    public void SetProperty_NullToNull_DoesNotRaiseAndReturnsFalse()
    {
        var viewModel = new TestViewModel();
        var changes = RecordChanges(viewModel);

        viewModel.Name = null;

        Assert.Multiple(() =>
        {
            Assert.That(changes, Is.Empty);
            Assert.That(viewModel.LastResult, Is.False);
        });
    }

    // Equal strings are the same value even when they are different objects.
    [Test]
    public void SetProperty_EqualStringInAnotherObject_DoesNotRaiseAndReturnsFalse()
    {
        var viewModel = new TestViewModel { Name = "signal" };
        var changes = RecordChanges(viewModel);

        viewModel.Name = new string("signal".ToCharArray());

        Assert.Multiple(() =>
        {
            Assert.That(changes, Is.Empty);
            Assert.That(viewModel.LastResult, Is.False);
        });
    }

    // Input errors (INotifyDataErrorInfo)

    [Test]
    public void SetErrors_ReturnsErrorsAndHasErrorsAndRaisesErrorsChanged()
    {
        var viewModel = new TestViewModel();
        var changes = RecordErrorChanges(viewModel);

        viewModel.ReportErrors(nameof(TestViewModel.Amplitude), ["Enter a number"]);

        Assert.Multiple(() =>
        {
            Assert.That(ErrorsOf(viewModel, nameof(TestViewModel.Amplitude)),
                Is.EqualTo(new[] { "Enter a number" }));
            Assert.That(viewModel.HasErrors, Is.True);
            Assert.That(changes, Is.EqualTo(new[] { nameof(TestViewModel.Amplitude) }));
        });
    }

    [Test]
    public void ClearErrors_PropertyWithErrors_RemovesErrorsAndRaisesErrorsChanged()
    {
        var viewModel = new TestViewModel();
        viewModel.ReportErrors(nameof(TestViewModel.Amplitude), ["Enter a number"]);
        var changes = RecordErrorChanges(viewModel);

        viewModel.RemoveErrors(nameof(TestViewModel.Amplitude));

        Assert.Multiple(() =>
        {
            Assert.That(ErrorsOf(viewModel, nameof(TestViewModel.Amplitude)), Is.Empty);
            Assert.That(viewModel.HasErrors, Is.False);
            Assert.That(changes, Is.EqualTo(new[] { nameof(TestViewModel.Amplitude) }));
        });
    }

    [Test]
    public void ClearErrors_PropertyWithoutErrors_DoesNotRaiseErrorsChanged()
    {
        var viewModel = new TestViewModel();
        var changes = RecordErrorChanges(viewModel);

        viewModel.RemoveErrors(nameof(TestViewModel.Amplitude));

        Assert.Multiple(() =>
        {
            Assert.That(changes, Is.Empty);
            Assert.That(viewModel.HasErrors, Is.False);
        });
    }

    [Test]
    public void ClearErrors_OneOfTwoProperties_KeepsErrorsOfTheOther()
    {
        var viewModel = new TestViewModel();
        viewModel.ReportErrors(nameof(TestViewModel.Amplitude), ["Enter a number"]);
        viewModel.ReportErrors(nameof(TestViewModel.Name), ["Name is required"]);

        viewModel.RemoveErrors(nameof(TestViewModel.Amplitude));

        Assert.Multiple(() =>
        {
            Assert.That(ErrorsOf(viewModel, nameof(TestViewModel.Amplitude)), Is.Empty);
            Assert.That(ErrorsOf(viewModel, nameof(TestViewModel.Name)),
                Is.EqualTo(new[] { "Name is required" }));
            Assert.That(viewModel.HasErrors, Is.True);
        });
    }

    [Test]
    public void SetErrors_EmptyList_BehavesLikeClearErrors()
    {
        var viewModel = new TestViewModel();
        viewModel.ReportErrors(nameof(TestViewModel.Amplitude), ["Enter a number"]);
        var changes = RecordErrorChanges(viewModel);

        viewModel.ReportErrors(nameof(TestViewModel.Amplitude), []);

        Assert.Multiple(() =>
        {
            Assert.That(ErrorsOf(viewModel, nameof(TestViewModel.Amplitude)), Is.Empty);
            Assert.That(viewModel.HasErrors, Is.False);
            Assert.That(changes, Is.EqualTo(new[] { nameof(TestViewModel.Amplitude) }));
        });
    }

    [Test]
    public void SetErrors_EmptyListForPropertyWithoutErrors_DoesNotRaiseErrorsChanged()
    {
        var viewModel = new TestViewModel();
        var changes = RecordErrorChanges(viewModel);

        viewModel.ReportErrors(nameof(TestViewModel.Amplitude), []);

        Assert.Multiple(() =>
        {
            Assert.That(changes, Is.Empty);
            Assert.That(viewModel.HasErrors, Is.False);
        });
    }

    [Test]
    public void GetErrors_PropertyWithoutErrors_ReturnsEmptyNotNull()
    {
        var viewModel = new TestViewModel();

        var errors = viewModel.GetErrors(nameof(TestViewModel.Amplitude));

        Assert.That(errors, Is.Not.Null.And.Empty);
    }

    // A binding reads GetErrors when ErrorsChanged arrives, so the errors must be stored before that.
    [Test]
    public void SetErrors_ErrorsChangedHandler_SeesNewErrors()
    {
        var viewModel = new TestViewModel();
        var seen = new List<string>();
        viewModel.ErrorsChanged += (_, e) => seen = ErrorsOf(viewModel, e.PropertyName!);

        viewModel.ReportErrors(nameof(TestViewModel.Amplitude), ["Enter a number"]);

        Assert.That(seen, Is.EqualTo(new[] { "Enter a number" }));
    }

    [Test]
    public void SetErrors_SecondCallForSameProperty_ReplacesErrors()
    {
        var viewModel = new TestViewModel();
        viewModel.ReportErrors(nameof(TestViewModel.Amplitude), ["Enter a number"]);

        viewModel.ReportErrors(nameof(TestViewModel.Amplitude), ["Use a dot as the decimal separator"]);

        Assert.That(ErrorsOf(viewModel, nameof(TestViewModel.Amplitude)),
            Is.EqualTo(new[] { "Use a dot as the decimal separator" }));
    }

    [TestCase(null)]
    [TestCase("")]
    public void GetErrors_NullOrEmptyPropertyName_ReturnsEmptyNotNull(string? propertyName)
    {
        var viewModel = new TestViewModel();
        viewModel.ReportErrors(nameof(TestViewModel.Amplitude), ["Enter a number"]);

        var errors = viewModel.GetErrors(propertyName);

        Assert.That(errors, Is.Not.Null.And.Empty);
    }
}
