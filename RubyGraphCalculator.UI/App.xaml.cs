using System.IO;
using System.Windows;
using System.Windows.Threading;
using RubyGraphCalculator.UI.Services;
using RubyGraphCalculator.UI.ViewModels;
using RubyGraphCalculator.UI.Views;
using Serilog;
using Serilog.Events;

namespace RubyGraphCalculator.UI;

/// <summary>
/// Interaction logic for App.xaml
/// </summary>
public partial class App : Application
{
    private const int RetainedLogFiles = 7;

    /// <summary>
    /// The composition root (there is no StartupUri): configures Serilog, then creates the calculation service,
    /// the main ViewModel and the main window, and shows the window. No DI container.
    /// </summary>
    protected override void OnStartup(StartupEventArgs e)
    {
        ConfigureLogging();

        DispatcherUnhandledException += OnDispatcherUnhandledException;
        AppDomain.CurrentDomain.UnhandledException += OnUnhandledException;

        Log.Information("Application started");

        base.OnStartup(e);

        var service = new SignalAnalysisService();
        var store = new JsonSessionStore(Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "RubyGraphCalculator",
            "data"));
        var viewModel = new MainViewModel(
            service, Log.ForContext<MainViewModel>(), store, new MessageBoxDialogService());
        var window = new MainWindow { DataContext = viewModel };
        window.Show();

        // After Show: a load error message is then owned by the visible window.
        viewModel.LoadSession();
    }

    /// <inheritdoc />
    protected override void OnExit(ExitEventArgs e)
    {
        Log.Information("Application exited with code {ExitCode}", e.ApplicationExitCode);

        base.OnExit(e);

        Log.CloseAndFlush();
    }

    private static void ConfigureLogging()
    {
        var logFolder = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "RubyGraphCalculator",
            "logs");
        Directory.CreateDirectory(logFolder);

        Log.Logger = new LoggerConfiguration()
            .MinimumLevel.Debug()
            .WriteTo.File(
                // The date is inserted before the extension: log-20260131.txt.
                Path.Combine(logFolder, "log-.txt"),
                restrictedToMinimumLevel: LogEventLevel.Information,
                rollingInterval: RollingInterval.Day,
                retainedFileCountLimit: RetainedLogFiles)
            .WriteTo.Debug(restrictedToMinimumLevel: LogEventLevel.Debug)
            .CreateLogger();
    }

    // The exception is only logged, not marked as handled: the application still terminates,
    // because its state is unknown.
    private static void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e) =>
        Log.Error(e.Exception, "Unhandled exception on the UI thread");

    // Exceptions of all threads. OnExit is not called after a crash, so the log is flushed here.
    private static void OnUnhandledException(object sender, UnhandledExceptionEventArgs e)
    {
        Log.Fatal(
            e.ExceptionObject as Exception,
            "Unhandled exception, the application is terminating: {IsTerminating}",
            e.IsTerminating);

        Log.CloseAndFlush();
    }
}
