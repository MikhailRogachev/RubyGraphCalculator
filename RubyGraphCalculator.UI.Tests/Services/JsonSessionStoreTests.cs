using RubyGraphCalculator.UI.Services;

namespace RubyGraphCalculator.UI.Tests.Services;

// Real files in a new temporary folder per test, deleted in TearDown.
[TestFixture]
public sealed class JsonSessionStoreTests
{
    private const string FileName = "session.json";

    private string _folder = string.Empty;

    private string FilePath => Path.Combine(_folder, FileName);

    [SetUp]
    public void SetUp()
    {
        _folder = Path.Combine(Path.GetTempPath(), "RubyGraphCalculator.UI.Tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_folder);
    }

    [TearDown]
    public void TearDown()
    {
        if (Directory.Exists(_folder))
        {
            Directory.Delete(_folder, recursive: true);
        }
    }

    // Texts as typed: "1e3" and "450" must come back unchanged; every combination of the phase unit flags.
    private static SessionData Sample() =>
        new(
            1,
            "44100",
            "0.25",
            [
                new SignalState("1e3", "2.5", "450", false, true),
                new SignalState("440", "1", "3.14159", true, true),
                new SignalState("30000", "0.5", "-90", false, false),
                new SignalState("12.5", "1e-2", "1.5", true, false),
            ]);

    private static void AssertSame(SessionData actual, SessionData expected)
    {
        Assert.That(actual.Version, Is.EqualTo(expected.Version));
        Assert.That(actual.SampleRateText, Is.EqualTo(expected.SampleRateText));
        Assert.That(actual.DurationText, Is.EqualTo(expected.DurationText));
        Assert.That(actual.Signals, Has.Count.EqualTo(expected.Signals.Count));

        for (var i = 0; i < expected.Signals.Count; i++)
        {
            Assert.That(actual.Signals[i], Is.EqualTo(expected.Signals[i]), $"Signal {i + 1}");
        }
    }

    // ===== No file =====

    [Test]
    public void Load_NoFile_DataAndErrorNull()
    {
        var store = new JsonSessionStore(_folder);

        var result = store.Load();

        Assert.That(result.Data, Is.Null);
        Assert.That(result.Error, Is.Null);
    }

    [Test]
    public void Exists_NoFile_False()
    {
        var store = new JsonSessionStore(_folder);

        Assert.That(store.Exists, Is.False);
    }

    // ===== Round trip =====

    [Test]
    public void SaveThenLoad_NewStore_SameData()
    {
        new JsonSessionStore(_folder).Save(Sample());

        var result = new JsonSessionStore(_folder).Load();

        Assert.That(result.Error, Is.Null);
        Assert.That(result.Data, Is.Not.Null);
        AssertSame(result.Data!, Sample());
    }

    [Test]
    public void SaveThenLoad_FieldsAsTyped_Unchanged()
    {
        new JsonSessionStore(_folder).Save(Sample());

        var data = new JsonSessionStore(_folder).Load().Data!;

        Assert.That(data.Version, Is.EqualTo(1));
        Assert.That(data.SampleRateText, Is.EqualTo("44100"));
        Assert.That(data.DurationText, Is.EqualTo("0.25"));
        Assert.That(data.Signals[0].FrequencyText, Is.EqualTo("1e3"));
        Assert.That(data.Signals[0].AmplitudeText, Is.EqualTo("2.5"));
        Assert.That(data.Signals[0].PhaseText, Is.EqualTo("450"));
        Assert.That(data.Signals[0].IsPhaseEnteredInRadians, Is.False);
        Assert.That(data.Signals[0].IsPhaseShownInRadians, Is.True);
        Assert.That(data.Signals[1].IsPhaseEnteredInRadians, Is.True);
        Assert.That(data.Signals[1].IsPhaseShownInRadians, Is.True);
        Assert.That(data.Signals[2].IsPhaseEnteredInRadians, Is.False);
        Assert.That(data.Signals[2].IsPhaseShownInRadians, Is.False);
        Assert.That(data.Signals[3].AmplitudeText, Is.EqualTo("1e-2"));
        Assert.That(data.Signals[3].IsPhaseEnteredInRadians, Is.True);
        Assert.That(data.Signals[3].IsPhaseShownInRadians, Is.False);
    }

    [Test]
    public void SaveThenLoad_EmptySession_SameData()
    {
        var empty = new SessionData(1, "10000", "1", []);
        new JsonSessionStore(_folder).Save(empty);

        var result = new JsonSessionStore(_folder).Load();

        Assert.That(result.Error, Is.Null);
        Assert.That(result.Data, Is.Not.Null);
        AssertSame(result.Data!, new SessionData(1, "10000", "1", []));
    }

    // ===== File format =====

    [Test]
    public void Save_WritesVersion1()
    {
        new JsonSessionStore(_folder).Save(Sample());

        var text = File.ReadAllText(FilePath);

        Assert.That(text, Does.Contain("\"version\": 1"));
    }

    [TestCase("\"sampleRateText\"")]
    [TestCase("\"durationText\"")]
    [TestCase("\"signals\"")]
    [TestCase("\"frequencyText\"")]
    [TestCase("\"amplitudeText\"")]
    [TestCase("\"phaseText\"")]
    [TestCase("\"isPhaseEnteredInRadians\"")]
    [TestCase("\"isPhaseShownInRadians\"")]
    public void Save_CamelCaseNames(string name)
    {
        new JsonSessionStore(_folder).Save(Sample());

        var text = File.ReadAllText(FilePath);

        Assert.That(text, Does.Contain(name));
    }

    [TestCase("\"Version\"")]
    [TestCase("\"SampleRateText\"")]
    [TestCase("\"Signals\"")]
    [TestCase("\"FrequencyText\"")]
    public void Save_NoPascalCaseNames(string name)
    {
        new JsonSessionStore(_folder).Save(Sample());

        var text = File.ReadAllText(FilePath);

        Assert.That(text, Does.Not.Contain(name));
    }

    // ===== Folder and files =====

    [Test]
    public void Save_MissingFolder_Created()
    {
        var nested = Path.Combine(_folder, "AppData", "data");
        var store = new JsonSessionStore(nested);

        store.Save(Sample());

        Assert.That(File.Exists(Path.Combine(nested, "session.json")), Is.True);
    }

    [Test]
    public void Save_Twice_OnlySessionJsonLeft()
    {
        var store = new JsonSessionStore(_folder);

        store.Save(Sample());
        store.Save(new SessionData(1, "10000", "1", []));

        var names = Directory.GetFiles(_folder).Select(Path.GetFileName).ToArray();
        Assert.That(names, Is.EqualTo(new[] { "session.json" }));
    }

    [Test]
    public void Save_Twice_LastOneLoaded()
    {
        var store = new JsonSessionStore(_folder);

        store.Save(Sample());
        store.Save(new SessionData(1, "8000", "2", [new SignalState("50", "3", "0", false, false)]));

        AssertSame(
            new JsonSessionStore(_folder).Load().Data!,
            new SessionData(1, "8000", "2", [new SignalState("50", "3", "0", false, false)]));
    }

    // ===== Exists and Delete =====

    [Test]
    public void Exists_AfterSave_True()
    {
        var store = new JsonSessionStore(_folder);

        store.Save(Sample());

        Assert.That(store.Exists, Is.True);
    }

    [Test]
    public void Exists_AfterDelete_False()
    {
        var store = new JsonSessionStore(_folder);
        store.Save(Sample());

        store.Delete();

        Assert.That(store.Exists, Is.False);
        Assert.That(File.Exists(FilePath), Is.False);
    }

    [Test]
    public void Delete_NoFile_DoesNotThrow()
    {
        var store = new JsonSessionStore(_folder);

        Assert.That(() => store.Delete(), Throws.Nothing);
    }

    [Test]
    public void Delete_MissingFolder_DoesNotThrow()
    {
        var store = new JsonSessionStore(Path.Combine(_folder, "missing"));

        Assert.That(() => store.Delete(), Throws.Nothing);
    }

    // ===== Damaged files =====

    // Broken JSON, an empty file, an unsupported version, a JSON value that is not an object.
    [TestCase("{ \"version\": 1, \"sampleRateText\": ")]
    [TestCase("")]
    [TestCase("{ \"version\": 2, \"sampleRateText\": \"10000\", \"durationText\": \"1\", \"signals\": [] }")]
    [TestCase("[1, 2, 3]")]
    [TestCase("\"session\"")]
    public void Load_DamagedFile_ErrorSetDataNull(string content)
    {
        File.WriteAllText(FilePath, content);
        var store = new JsonSessionStore(_folder);

        SessionLoadResult? result = null;
        Assert.That(() => result = store.Load(), Throws.Nothing);

        Assert.That(result!.Data, Is.Null);
        Assert.That(result.Error, Is.Not.Null.And.Not.Empty);
    }

    // Valid JSON, but incomplete: only the version; a null text; signals missing; signals null;
    // a null signal; a signal without its phase text.
    [TestCase("{ \"version\": 1 }")]
    [TestCase("{ \"version\": 1, \"sampleRateText\": null, \"durationText\": \"1\", \"signals\": [] }")]
    [TestCase("{ \"version\": 1, \"sampleRateText\": \"10000\", \"durationText\": \"1\" }")]
    [TestCase("{ \"version\": 1, \"sampleRateText\": \"10000\", \"durationText\": \"1\", \"signals\": null }")]
    [TestCase("{ \"version\": 1, \"sampleRateText\": \"10000\", \"durationText\": \"1\", \"signals\": [null] }")]
    [TestCase(
        "{ \"version\": 1, \"sampleRateText\": \"10000\", \"durationText\": \"1\", \"signals\": [ "
        + "{ \"frequencyText\": \"440\", \"amplitudeText\": \"1\", "
        + "\"isPhaseEnteredInRadians\": false, \"isPhaseShownInRadians\": false } ] }")]
    public void Load_IncompleteFile_ErrorSetDataNull(string content)
    {
        File.WriteAllText(FilePath, content);
        var store = new JsonSessionStore(_folder);

        SessionLoadResult? result = null;
        Assert.That(() => result = store.Load(), Throws.Nothing);

        Assert.That(result!.Data, Is.Null);
        Assert.That(result.Error, Is.Not.Null.And.Not.Empty);
    }

    [Test]
    public void Load_FileLocked_ErrorSetDataNull()
    {
        var store = new JsonSessionStore(_folder);
        store.Save(Sample());

        SessionLoadResult? result = null;
        using (new FileStream(FilePath, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
        {
            Assert.That(() => result = store.Load(), Throws.Nothing);
        }

        Assert.That(result!.Data, Is.Null);
        Assert.That(result.Error, Is.Not.Null.And.Not.Empty);
    }

    // ===== Signal count =====

    private static string FileWithSignals(int count)
    {
        var signal =
            "{ \"frequencyText\": \"440\", \"amplitudeText\": \"1\", \"phaseText\": \"0\", "
            + "\"isPhaseEnteredInRadians\": false, \"isPhaseShownInRadians\": false }";
        var signals = string.Join(", ", Enumerable.Repeat(signal, count));

        return "{ \"version\": 1, \"sampleRateText\": \"10000\", \"durationText\": \"1\", \"signals\": [ "
            + signals + " ] }";
    }

    [Test]
    public void Load_FiveSignals_ErrorSetDataNull()
    {
        File.WriteAllText(FilePath, FileWithSignals(5));
        var store = new JsonSessionStore(_folder);

        SessionLoadResult? result = null;
        Assert.That(() => result = store.Load(), Throws.Nothing);

        Assert.That(result!.Data, Is.Null);
        Assert.That(result.Error, Is.Not.Null.And.Not.Empty);
    }

    [TestCase(4)]
    [TestCase(0)]
    public void Load_AtMostFourSignals_Loaded(int count)
    {
        File.WriteAllText(FilePath, FileWithSignals(count));
        var store = new JsonSessionStore(_folder);

        var result = store.Load();

        Assert.That(result.Error, Is.Null);
        Assert.That(result.Data, Is.Not.Null);
        Assert.That(result.Data!.Signals, Has.Count.EqualTo(count));
    }

    // ===== Arguments =====

    [Test]
    public void Constructor_NullFolder_Throws()
    {
        Assert.That(() => new JsonSessionStore(null!), Throws.ArgumentNullException);
    }

    [Test]
    public void Save_Null_Throws()
    {
        var store = new JsonSessionStore(_folder);

        Assert.That(() => store.Save(null!), Throws.ArgumentNullException);
    }
}
