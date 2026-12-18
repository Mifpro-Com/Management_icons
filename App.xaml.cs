using System.Threading;
using System.Windows;
using DesktopIconManager.Interop;
using DesktopIconManager.Models;
using DesktopIconManager.Services;
using DesktopIconManager.Views;

namespace DesktopIconManager;

public partial class App : Application
{
    private Mutex? _mutex;
    private bool _ownsMutex;
    private ConfigService? _configService;
    private AppConfig? _config;
    private BoxManager? _boxManager;
    private TrayService? _tray;
    private HotkeyService? _hotkey;
    private SettingsWindow? _settings;

    protected override void OnStartup(StartupEventArgs e)
    {
        _mutex = new Mutex(true, @"Local\DesktopIconManager.SingleInstance", out bool createdNew);
        _ownsMutex = createdNew;

        if (!createdNew)
        {
            Shutdown();
            return;
        }

        base.OnStartup(e);
        ShutdownMode = ShutdownMode.OnExplicitShutdown;

        _configService = new ConfigService();
        var (config, loadError) = _configService.Load();
        _config = config;

        _boxManager = new BoxManager(_config, _configService);
        _boxManager.CreateAll();
        _boxManager.SyncFromDesktop();

        _tray = new TrayService(_boxManager, OpenSettings, ExitApplication);
        _tray.Initialize();

        _hotkey = new HotkeyService();
        _hotkey.Pressed += ShowBoxes;
        if (!_hotkey.Register(NativeMethods.MOD_CONTROL | NativeMethods.MOD_ALT, 0x49))
        {
            MessageBox.Show(
                "Hotkey Ctrl+Alt+I gagal didaftarkan (mungkin sudah dipakai aplikasi lain).",
                "Desktop Icon Manager",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
        }

        if (!string.IsNullOrEmpty(loadError))
        {
            MessageBox.Show(loadError, "Desktop Icon Manager", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void ShowBoxes()
    {
        try
        {
            System.IO.File.AppendAllText(
                System.IO.Path.Combine(System.IO.Path.GetTempPath(), "DesktopIconManager-hotkey.log"),
                $"{DateTime.Now:HH:mm:ss.fff} ShowBoxes fired{Environment.NewLine}");
        }
        catch
        {
            // Logging must never break the app.
        }

        // Bring the boxes to the front (and show them if hidden) when the hotkey is pressed.
        _boxManager?.ShowAndBringToFront();
    }

    private void OpenSettings()
    {
        if (_settings is { IsVisible: true })
        {
            _settings.Activate();
            return;
        }

        _settings = new SettingsWindow(_config!, _boxManager!);
        _settings.Closed += (_, _) => _settings = null;
        _settings.Show();
        _settings.Activate();
    }

    private void ExitApplication()
    {
        _boxManager?.SaveNow();
        Shutdown();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _hotkey?.Dispose();
        _tray?.Dispose();
        _boxManager?.Dispose();

        if (_ownsMutex)
        {
            try
            {
                _mutex?.ReleaseMutex();
            }
            catch (ApplicationException)
            {
                // Mutex was not owned by this thread; nothing to release.
            }
        }

        _mutex?.Dispose();
        base.OnExit(e);
    }
}
