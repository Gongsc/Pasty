using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Media.Imaging;
using Pasty.Models;
using Pasty.Services;
using Windows.UI;

namespace Pasty.Views;

public sealed partial class MainWindow
{
    private readonly WindowStyle _style = new();
    private bool _applyingStyle;

    public void ApplyTheme(ElementTheme theme)
    {
        var previous = RootGrid.ActualTheme;
        bool changed;
        // 更换资源时只按最终主题刷新一次列表，保留选择、编辑和图片标注。
        _applyingStyle = true;
        try { changed = _style.Apply(RootGrid, theme); }
        finally { _applyingStyle = false; }
        if (changed) ArrangeStyle(App.Settings.UseWarmStyle);
        if (changed || previous != RootGrid.ActualTheme) RefreshTheme();
    }

    private void RefreshTheme()
    {
        UpdateThemeIcon();
        WindowThemeService.ApplyCaptionButtonColors(AppWindow, RootGrid.ActualTheme);
        s_highContrast = null;
        UpdateGroups();
    }

    private void ArrangeStyle(bool warm)
    {
        TitleStrip.BorderThickness = warm ? new Thickness(0, 0, 0, 1) : default;
        Logo.Width = Logo.Height = warm ? 30 : 22;
        Board.Fill = CachedBrush(warm ? Color.FromArgb(255, 226, 71, 14) : Color.FromArgb(255, 0, 103, 192));
        LogoClip.Fill = warm ? Board.Fill : CachedBrush(Color.FromArgb(255, 138, 151, 165));
        Wordmark.FontSize = warm ? 21 : 12;
        Wordmark.FontWeight = warm ? Microsoft.UI.Text.FontWeights.Bold : Microsoft.UI.Text.FontWeights.Normal;
        SettingsLabel.Visibility = warm ? Visibility.Collapsed : Visibility.Visible;
        Workspace.Padding = warm ? default : new Thickness(10, 4, 10, 10);
        HistoryWidth.Width = new GridLength(warm ? 380 : 340);
        HistoryPane.Padding = warm ? new Thickness(14, 10, 14, 6) : default;
        Divider.Margin = warm ? default : new Thickness(10, 6, 10, 6);
        Paper.Visibility = SearchIcon.Visibility = warm ? Visibility.Visible : Visibility.Collapsed;
        TypeFilters.BorderThickness = warm ? new Thickness(0, 0, 0, 1) : default;
        foreach (var tab in TypeFilters.Children.OfType<ToggleButton>())
        {
            if (warm)
            {
                tab.BorderThickness = new Thickness(0, 0, 0, 3);
                tab.CornerRadius = default;
                tab.Padding = new Thickness(2, 7, 2, 7);
                tab.FontWeight = Microsoft.UI.Text.FontWeights.SemiBold;
            }
            else
            {
                tab.ClearValue(Control.BorderThicknessProperty);
                tab.ClearValue(Control.CornerRadiusProperty);
                tab.ClearValue(Control.PaddingProperty);
                tab.ClearValue(Control.FontWeightProperty);
            }
        }

        if (warm)
        {
            SearchBox.Padding = new Thickness(36, 8, 8, 8);
            SearchBox.CornerRadius = new CornerRadius(9);
        }
        else
        {
            SearchBox.ClearValue(Control.PaddingProperty);
            SearchBox.ClearValue(Control.CornerRadiusProperty);
        }

        PreviewPane.Margin = warm ? new Thickness(20, 12, 20, 16) : new Thickness(4, 6, 0, 0);
        PreviewTitle.FontSize = warm ? 18 : 14;
        SaveImageLabel.Visibility = SettingsLabel.Visibility;
        SaveImageIcon.Glyph = warm ? "\uE896" : "\uE792";
        SaveImageIcon.FontSize = warm ? 16 : 13;
        foreach (var tool in ImageToolbar.Children.OfType<Button>().Append(SaveImageButton).Append(EditPreviewButton))
        {
            if (warm)
            {
                tool.Background = CachedBrush(Microsoft.UI.Colors.Transparent);
                tool.BorderThickness = default;
            }
            else
            {
                tool.ClearValue(Control.BackgroundProperty);
                tool.ClearValue(Control.BorderThicknessProperty);
            }
        }
        PreviewCard.BorderThickness = new Thickness(warm ? 0 : 1);
        PreviewCard.Padding = warm ? new Thickness(2, 8, 2, 8) : new Thickness(16, 12, 6, 12);
        PreviewTextBlock.FontSize = warm ? 15 : 13;
        PreviewTextBlock.LineHeight = warm ? 26 : 22;
        Footer.BorderThickness = warm ? new Thickness(0, 1, 0, 0) : default;
        Footer.Padding = warm ? new Thickness(0, 12, 0, 0) : default;
        Metadata.ColumnSpacing = warm ? 8 : 16;
        Metadata.Margin = warm ? new Thickness(0, 0, 10, 0) : default;

        // 移动原按钮，避免两套按钮分别维护编辑态、打码态和失效条目的禁用逻辑。
        foreach (var button in new[] { CopyButton, PasteButton })
        {
            if (warm)
            {
                PreviewActions.Children.Remove(button);
                FooterActions.Children.Add(button);
                button.MinWidth = 92;
                button.MinHeight = 40;
                button.CornerRadius = new CornerRadius(8);
            }
            else
            {
                FooterActions.Children.Remove(button);
                PreviewActions.Children.Insert(PreviewActions.Children.IndexOf(EditPreviewButton), button);
                button.ClearValue(FrameworkElement.MinWidthProperty);
                button.ClearValue(FrameworkElement.MinHeightProperty);
                button.ClearValue(Control.CornerRadiusProperty);
            }
        }
        Grid.SetRow(ImageTools, warm ? 1 : 0);
        Grid.SetRow(ImageViewport, warm ? 0 : 1);
        ImageTop.Height = warm ? new GridLength(1, GridUnitType.Star) : GridLength.Auto;
        ImageBottom.Height = warm ? GridLength.Auto : new GridLength(1, GridUnitType.Star);
        ImageToolbar.HorizontalAlignment = warm ? HorizontalAlignment.Center : HorizontalAlignment.Left;
        ImagePreviewHost.Margin = warm ? default : new Thickness(0, 0, 10, 0);
    }

    public static Visibility WarmVisibility() => App.Settings.UseWarmStyle ? Visibility.Visible : Visibility.Collapsed;
    public static string HeaderGlyph(string title) => title == Localization.Get("PinnedHeader") ? "\uE718" : "\uE823";
    public static string HeaderTitle(string title) => App.Settings.UseWarmStyle ? title.TrimStart('☆', ' ') : title;
    public static double HeaderSize() => App.Settings.UseWarmStyle ? 14 : 12;
    public static double RowSize() => App.Settings.UseWarmStyle ? 14 : 12.5;

    public static BitmapImage? Thumbnail(string? path, PasteReadiness readiness)
    {
        // 由图片加载器异步解码可见行的小图，不在 UI 线程额外探测磁盘。
        if (!App.Settings.UseWarmStyle || readiness != PasteReadiness.Direct ||
            !Uri.TryCreate(path, UriKind.Absolute, out var uri) || !uri.IsFile) return null;
        return new BitmapImage { DecodePixelWidth = 56, UriSource = uri };
    }
}
