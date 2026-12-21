using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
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
        if (changed) ArrangeStyle();
        if (changed || previous != RootGrid.ActualTheme) RefreshTheme();
    }

    private void RefreshTheme()
    {
        UpdateThemeIcon();
        WindowThemeService.ApplyCaptionButtonColors(AppWindow, RootGrid.ActualTheme);
        s_highContrast = null;
        UpdateGroups();
    }

    private void ArrangeStyle()
    {
        bool split = WindowStyle.UsesSplitLayout;
        bool mono = WindowStyle.IsShadcn;
        MonoBrand.Visibility = FilterTrack.Visibility = ReturnIcon.Visibility = mono ? Visibility.Visible : Visibility.Collapsed;
        Logo.Visibility = PasteIcon.Visibility = EditLabel.Visibility = mono ? Visibility.Collapsed : Visibility.Visible;
        TextFilterLetter.Visibility = MonoBrand.Visibility;
        TextFilterIcon.Visibility = Logo.Visibility;
        TitleDivider.Visibility = SplitVisibility();
        Logo.Width = Logo.Height = split ? 30 : 22;
        Board.Fill = CachedBrush(split ? Color.FromArgb(255, 226, 71, 14) : Color.FromArgb(255, 0, 103, 192));
        LogoClip.Fill = split ? Board.Fill : CachedBrush(Color.FromArgb(255, 138, 151, 165));
        Wordmark.FontSize = split ? 21 : 12;
        Wordmark.FontWeight = split ? Microsoft.UI.Text.FontWeights.Bold : Microsoft.UI.Text.FontWeights.Normal;
        Workspace.Padding = split ? default : new Thickness(10, 4, 10, 10);
        HistoryWidth.Width = new GridLength(split ? 380 : 340);
        HistoryPane.Padding = split ? new Thickness(14, 10, 14, 6) : default;
        Divider.Margin = split ? default : new Thickness(10, 6, 10, 6);
        Paper.Visibility = SearchIcon.Visibility = split ? Visibility.Visible : Visibility.Collapsed;
        TypeFilters.Padding = mono ? new Thickness(4) : default;
        TypeFilters.ColumnSpacing = mono ? 2 : 5;
        TypeFilters.BorderThickness = split && !mono ? new Thickness(0, 0, 0, 1) : default;
        foreach (var tab in TypeFilters.Children.OfType<ToggleButton>())
        {
            if (split)
            {
                tab.BorderThickness = mono ? new Thickness(1) : new Thickness(0, 0, 0, 3);
                tab.CornerRadius = mono ? new CornerRadius(6) : default;
                tab.Padding = new Thickness(2, 7, 2, 7);
            }
            else
            {
                tab.ClearValue(Control.BorderThicknessProperty);
                tab.ClearValue(Control.CornerRadiusProperty);
                tab.ClearValue(Control.PaddingProperty);
            }
        }

        if (split)
        {
            SearchBox.Padding = new Thickness(36, 8, 8, 8);
            SearchBox.CornerRadius = new CornerRadius(9);
        }
        else
        {
            SearchBox.ClearValue(Control.PaddingProperty);
            SearchBox.ClearValue(Control.CornerRadiusProperty);
        }

        PreviewPane.Margin = split ? new Thickness(20, 12, 20, 16) : new Thickness(4, 6, 0, 0);
        PreviewTitle.FontSize = mono ? 20 : split ? 18 : 14;
        PreviewTitle.FontWeight = mono ? Microsoft.UI.Text.FontWeights.Bold : Microsoft.UI.Text.FontWeights.SemiBold;
        if (!mono) ImageSurface.CornerRadius = default;
        ImageToolbar.BorderThickness = new Thickness(mono ? 1 : 0);
        ImageToolbar.Padding = mono ? new Thickness(5, 3, 5, 3) : default;
        ImageToolbar.Spacing = mono ? 3 : 6;
        FitSeparator.Visibility = UndoSeparator.Visibility = MonoBrand.Visibility;
        FitImage.ContentTemplate = mono ? (DataTemplate)RootGrid.Resources["FitIconTemplate"] : null;
        UndoMark.ContentTemplate = mono ? (DataTemplate)RootGrid.Resources["UndoIconTemplate"] : null;
        ToolTipService.SetToolTip(FitImage, mono ? FitImage.Content : null);
        ToolTipService.SetToolTip(UndoMark, mono ? UndoMark.Content : null);
        MarkTool.Visibility = mono ? Visibility.Collapsed : Visibility.Visible;
        MarkMenuButton.Visibility = mono ? Visibility.Visible : Visibility.Collapsed;
        if (mono) UpdateMarkMenu();
        SaveImageLabel.Visibility = split ? Visibility.Collapsed : Visibility.Visible;
        SaveImageIcon.Glyph = split ? "\uE896" : "\uE792";
        SaveImageIcon.FontSize = split ? 16 : 13;
        foreach (var tool in new[] { PinPreview, DeletePreview, SaveImageButton, EditPreviewButton })
        {
            if (mono)
            {
                tool.CornerRadius = new CornerRadius(7);
                tool.MinWidth = 40;
                tool.MinHeight = 34;
            }
            else
            {
                tool.ClearValue(Control.CornerRadiusProperty);
                tool.ClearValue(FrameworkElement.MinWidthProperty);
                tool.ClearValue(FrameworkElement.MinHeightProperty);
            }
            SetFlatButton(tool, split && !mono);
        }
        foreach (var button in ImageToolbar.Children.OfType<Button>()) SetFlatButton(button, split);
        PreviewCard.BorderThickness = new Thickness(split ? 0 : 1);
        PreviewCard.Padding = split ? new Thickness(2, 8, 2, 8) : new Thickness(16, 12, 6, 12);
        PreviewTextBlock.FontSize = split ? 15 : 13;
        PreviewTextBlock.LineHeight = split ? 26 : 22;
        Footer.BorderThickness = split ? new Thickness(0, 1, 0, 0) : default;
        Footer.Padding = split ? new Thickness(0, 12, 0, 0) : default;
        Metadata.ColumnSpacing = split ? 8 : 16;
        Metadata.Margin = split ? new Thickness(0, 0, 10, 0) : default;

        // 移动原按钮，避免两套按钮分别维护编辑态、打码态和失效条目的禁用逻辑。
        foreach (var button in new[] { CopyButton, PasteButton })
        {
            if (split)
            {
                // 两套分栏风格共用底栏，互切时按钮已在目标容器中。
                if (button.Parent != FooterActions)
                {
                    PreviewActions.Children.Remove(button);
                    FooterActions.Children.Add(button);
                }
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
        Grid.SetRow(ImageTools, split ? 1 : 0);
        Grid.SetRow(ImageViewport, split ? 0 : 1);
        ImageTop.Height = split ? new GridLength(1, GridUnitType.Star) : GridLength.Auto;
        ImageBottom.Height = split ? GridLength.Auto : new GridLength(1, GridUnitType.Star);
        ImageToolbar.HorizontalAlignment = split ? HorizontalAlignment.Center : HorizontalAlignment.Left;
        ImagePreviewHost.Margin = split ? default : new Thickness(0, 0, 10, 0);
    }

    private static void SetFlatButton(Button button, bool flat)
    {
        if (flat)
        {
            button.Background = CachedBrush(Microsoft.UI.Colors.Transparent);
            button.BorderThickness = default;
        }
        else
        {
            button.ClearValue(Control.BackgroundProperty);
            button.ClearValue(Control.BorderThicknessProperty);
        }
    }

    public static Thickness MarkMargin() => WindowStyle.IsShadcn ? new Thickness(0, 7, 0, 7) : new Thickness(0, 1, 0, 1);
    public static string? RowDetails(string meta) => WindowStyle.IsShadcn ? meta : null;
    public static VerticalAlignment RowAlignment() => WindowStyle.IsShadcn ? VerticalAlignment.Center : VerticalAlignment.Top;
    public static int RowLines() => WindowStyle.IsShadcn ? 1 : 2;
    public static Visibility MetaVisibility(PasteReadiness readiness) =>
        WindowStyle.IsShadcn && readiness != PasteReadiness.Unavailable ? Visibility.Collapsed : Visibility.Visible;
    public static Visibility TimeVisibility() => WindowStyle.IsShadcn ? Visibility.Visible : Visibility.Collapsed;
    public static Visibility ActionsVisibility() => WindowStyle.IsShadcn ? Visibility.Collapsed : Visibility.Visible;
    public static string RowTimeText(DateTime date) => WindowStyle.IsShadcn
        ? date.ToString(date.Date == DateTime.Today ? "HH:mm" : "MM-dd") : string.Empty;

    // 紧凑列表平时只显示时间，指针经过时仍可直接使用行内按钮。
    private static void ShowRowActions(object sender, bool show)
    {
        if (!WindowStyle.IsShadcn || sender is not Grid row) return;
        if (row.FindName("RowActions") is StackPanel actions && row.FindName("RowTime") is TextBlock time)
        {
            actions.Visibility = show ? Visibility.Visible : Visibility.Collapsed;
            time.Visibility = show ? Visibility.Collapsed : Visibility.Visible;
        }
    }

    private void Row_PointerEntered(object sender, PointerRoutedEventArgs e) => ShowRowActions(sender, true);
    private void Row_PointerExited(object sender, PointerRoutedEventArgs e) => ShowRowActions(sender, false);
    // 键盘焦点先落在 ListViewItem，模板内的按钮还处于折叠状态，需从容器响应焦点。
    private void ItemsList_ContainerContentChanging(ListViewBase sender, ContainerContentChangingEventArgs args)
    {
        var item = args.ItemContainer;
        item.GotFocus -= Row_GotFocus;
        item.LosingFocus -= Row_LosingFocus;
        if (WindowStyle.IsShadcn && !args.InRecycleQueue && args.Item is ClipItem)
        {
            item.GotFocus += Row_GotFocus;
            item.LosingFocus += Row_LosingFocus;
        }
    }

    private void Row_GotFocus(object sender, RoutedEventArgs e)
    {
        if (sender is ListViewItem { FocusState: FocusState.Keyboard, ContentTemplateRoot: Grid row })
            ShowRowActions(row, true);
    }

    private void Row_LosingFocus(UIElement sender, LosingFocusEventArgs e)
    {
        if (sender is not ListViewItem { ContentTemplateRoot: Grid row }) return;
        // 行内按钮之间换焦点时，整组按钮必须保持可见。
        for (var next = e.NewFocusedElement; next != null; next = VisualTreeHelper.GetParent(next))
            if (next == sender) return;
        ShowRowActions(row, false);
    }

    public static Visibility SplitVisibility() => WindowStyle.UsesSplitLayout ? Visibility.Visible : Visibility.Collapsed;
    public static string HeaderGlyph(string title) => title == Localization.Get("PinnedHeader") ? "\uE718" : "\uE823";
    public static string HeaderTitle(string title) => WindowStyle.UsesSplitLayout ? title.TrimStart('☆', ' ') : title;
    public static double HeaderSize() => WindowStyle.UsesSplitLayout ? 14 : 12;
    public static double RowSize() => WindowStyle.UsesSplitLayout ? 14 : 12.5;

    public static BitmapImage? Thumbnail(string? path, PasteReadiness readiness)
    {
        // 由图片加载器异步解码可见行的小图，不在 UI 线程额外探测磁盘。
        if (!WindowStyle.UsesSplitLayout || readiness != PasteReadiness.Direct ||
            !Uri.TryCreate(path, UriKind.Absolute, out var uri) || !uri.IsFile) return null;
        return new BitmapImage { DecodePixelWidth = 56, UriSource = uri };
    }
}
