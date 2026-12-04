using RubyGraphCalculator.UI.Commands;

namespace RubyGraphCalculator.UI.Tests.Commands;

[TestFixture]
public sealed class RelayCommandTests
{
    // Constructor

    [Test]
    public void Constructor_NullExecute_ThrowsArgumentNullException()
    {
        Assert.That(() => new RelayCommand(null!), Throws.ArgumentNullException);
    }

    [Test]
    public void Constructor_NullExecuteWithCanExecute_ThrowsArgumentNullException()
    {
        Assert.That(() => new RelayCommand(null!, () => true), Throws.ArgumentNullException);
    }

    [Test]
    public void Constructor_DoesNotCallExecute()
    {
        var calls = 0;

        _ = new RelayCommand(() => calls++);

        Assert.That(calls, Is.EqualTo(0));
    }

    // Execute

    [TestCase(null)]
    [TestCase("parameter")]
    public void Execute_CallsActionOnce(object? parameter)
    {
        var calls = 0;
        var command = new RelayCommand(() => calls++);

        command.Execute(parameter);

        Assert.That(calls, Is.EqualTo(1));
    }

    // CanExecute

    [TestCase(null)]
    [TestCase("parameter")]
    public void CanExecute_WithoutFunction_IsTrue(object? parameter)
    {
        var command = new RelayCommand(() => { });

        Assert.That(command.CanExecute(parameter), Is.True);
    }

    [TestCase(true)]
    [TestCase(false)]
    public void CanExecute_WithFunction_ReturnsItsResult(bool expected)
    {
        var command = new RelayCommand(() => { }, () => expected);

        Assert.That(command.CanExecute(null), Is.EqualTo(expected));
    }

    // The function is asked every time: the result must not be cached.
    [Test]
    public void CanExecute_WithFunction_FollowsItsChanges()
    {
        var enabled = false;
        var command = new RelayCommand(() => { }, () => enabled);

        var before = command.CanExecute(null);
        enabled = true;
        var after = command.CanExecute(null);

        Assert.Multiple(() =>
        {
            Assert.That(before, Is.False);
            Assert.That(after, Is.True);
        });
    }

    // RaiseCanExecuteChanged

    [Test]
    public void RaiseCanExecuteChanged_RaisesCanExecuteChangedOnceWithCommandAsSender()
    {
        var command = new RelayCommand(() => { });
        var senders = new List<object?>();
        command.CanExecuteChanged += (sender, _) => senders.Add(sender);

        command.RaiseCanExecuteChanged();

        Assert.Multiple(() =>
        {
            Assert.That(senders, Has.Count.EqualTo(1));
            Assert.That(senders, Has.All.SameAs(command));
        });
    }

    [Test]
    public void RaiseCanExecuteChanged_WithoutSubscribers_DoesNotThrow()
    {
        var command = new RelayCommand(() => { });

        Assert.That(command.RaiseCanExecuteChanged, Throws.Nothing);
    }

    [Test]
    public void RaiseCanExecuteChanged_AfterUnsubscribe_DoesNotCallHandler()
    {
        var command = new RelayCommand(() => { });
        var calls = 0;
        EventHandler handler = (_, _) => calls++;
        command.CanExecuteChanged += handler;
        command.CanExecuteChanged -= handler;

        command.RaiseCanExecuteChanged();

        Assert.That(calls, Is.EqualTo(0));
    }
}
