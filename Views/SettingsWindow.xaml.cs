using System.Windows;
using DesktopIconManager.Models;
using DesktopIconManager.Services;

namespace DesktopIconManager.Views;

public partial class SettingsWindow : Window
{
    private readonly AppConfig _config;
    private readonly BoxManager _manager;
    private bool _loading = true;

    public SettingsWindow(AppConfig config, BoxManager manager)
    {
        InitializeComponent();
        _config = config;
        _manager = manager;

        VersionText.Text = $"v{AppVersion.Current}";
        StartupCheck.IsChecked = StartupService.IsEnabled();
        OpacitySlider.Value = config.BoxOpacity;
        ConfigPathText.Text = $"Config: {new ConfigService().ConfigFilePath}";
        _loading = false;
    }

    private void StartupCheck_Changed(object sender, RoutedEventArgs e)
    {
        if (_loading)
        {
            return;
        }

        try
        {
            StartupService.SetEnabled(StartupCheck.IsChecked == true);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Startup", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void OpacitySlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_loading || _manager is null)
        {
            return;
        }

        _manager.ApplyOpacity(e.NewValue);
    }

    private void NewBox_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            _manager.CreateBox();
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "New Box", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void Close_Click(object sender, RoutedEventArgs e)
    {
        Close();
    }
}
