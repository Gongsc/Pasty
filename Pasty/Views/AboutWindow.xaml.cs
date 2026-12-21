using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media.Imaging;
using Pasty.Services;
using Windows.System;

namespace Pasty.Views;

public sealed partial class AboutWindow : Window
{
    private Uri? _latestReleaseUri;

    public AboutWindow()
    {
        InitializeComponent();
        Title = Localization.Get("AboutTitle");
        ExtendsContentIntoTitleBar = true;
        AppWindow.SetIcon(App.IconPath);
        SetTitleBar(AppTitleBar);
        WindowThemeService.ApplyCaptionButtonColors(AppWindow, RootGrid.ActualTheme);
        RootGrid.ActualThemeChanged += (s, e) =>
            WindowThemeService.ApplyCaptionButtonColors(AppWindow, RootGrid.ActualTheme);

        AboutIcon.Source = new BitmapImage(new Uri(App.IconPath));
        VersionText.Text = Localization.Format("Version", App.Version);
    }

    private readonly WindowStyle _style = new();
    public void ApplyTheme(ElementTheme theme)
    {
        if (!_style.Apply(RootGrid, theme)) return;
        bool mono = WindowStyle.IsShadcn;
        MonoBrand.Visibility = mono ? Visibility.Visible : Visibility.Collapsed;
        AboutIcon.Visibility = mono ? Visibility.Collapsed : Visibility.Visible;
        Heading.FontSize = mono ? 16 : 12;
        Heading.FontWeight = mono ? Microsoft.UI.Text.FontWeights.SemiBold : Microsoft.UI.Text.FontWeights.Normal;
        AboutCard.CornerRadius = new CornerRadius(mono ? 8 : 10);
        if (mono)
            CheckUpdateButton.Style = (Style)Application.Current.Resources["AccentButtonStyle"];
        else
            CheckUpdateButton.ClearValue(FrameworkElement.StyleProperty);
    }

    private async void ProjectLink_Click(object sender, RoutedEventArgs e)
        => await Launcher.LaunchUriAsync(UpdateService.ProjectUri);

    private async void CheckUpdate_Click(object sender, RoutedEventArgs e)
    {
        CheckUpdateButton.IsEnabled = false;
        DownloadButton.Visibility = Visibility.Collapsed;
        UpdateProgress.IsActive = true;
        UpdateStatus.Text = Localization.Get("Checking");
        try
        {
            var result = await UpdateService.CheckAsync();
            _latestReleaseUri = result.ReleaseUri;
            if (result.HasUpdate)
            {
                UpdateStatus.Text = Localization.Format("UpdateFound", result.LatestVersion);
                DownloadButton.Visibility = Visibility.Visible;
            }
            else
            {
                UpdateStatus.Text = Localization.Format("UpToDate", result.LatestVersion);
            }
        }
        catch (Exception ex)
        {
            UpdateStatus.Text = Localization.Get("UpdateFailed");
            Trace.Log($"检查更新失败: {ex.Message}");
        }
        finally
        {
            UpdateProgress.IsActive = false;
            CheckUpdateButton.IsEnabled = true;
        }
    }

    private async void Download_Click(object sender, RoutedEventArgs e)
    {
        if (_latestReleaseUri != null) await Launcher.LaunchUriAsync(_latestReleaseUri);
    }
}
