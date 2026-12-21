using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using Microsoft.UI.Xaml.Shapes;
using Pasty.Models;
using Pasty.Services;
using Windows.Foundation;

namespace Pasty.Views;

public sealed partial class MainWindow
{
    private string? _imagePath;
    private readonly List<ImageMark> _marks = new();
    private uint? _drawingPointer;
    private Point _start;
    private ImageMark? _draft;

    private void SetImageSource(string? path)
    {
        if (_imagePath == path) return;
        _imagePath = path;
        ClearMarks();
        ImageViewport.ChangeView(0, 0, 1, true);
        PreviewImage.Source = null;
        ImagePreviewHost.Visibility = path == null ? Visibility.Collapsed : Visibility.Visible;
        if (path == null) return;

        ImageTools.IsEnabled = false;
        var bitmap = new BitmapImage();
        bitmap.ImageOpened += (_, _) =>
        {
            if (PreviewImage.Source == bitmap) FitSurface();
        };
        bitmap.ImageFailed += (_, _) =>
        {
            if (PreviewImage.Source != bitmap) return;
            SetImageSource(null);
            EmptyHint.Text = Localization.Get("MissingImageHint");
            EmptyHint.Visibility = Visibility.Visible;
            SaveImageButton.IsEnabled = CopyButton.IsEnabled = PasteButton.IsEnabled = false;
        };
        PreviewImage.Source = bitmap;
        bitmap.UriSource = new Uri(path);
    }

    private void ImageViewport_SizeChanged(object sender, SizeChangedEventArgs e) => FitSurface();

    private void FitSurface()
    {
        if (PreviewImage.Source is not BitmapImage { PixelWidth: > 0, PixelHeight: > 0 } image ||
            ImageViewport.ActualWidth <= 0 || ImageViewport.ActualHeight <= 0) return;

        // 先把完整图片装进视口，再由 ScrollViewer 对图片和标注一起缩放。
        double scale = Math.Min(ImageViewport.ActualWidth / image.PixelWidth,
                                ImageViewport.ActualHeight / image.PixelHeight);
        ImageSurface.Width = image.PixelWidth * scale;
        ImageSurface.Height = image.PixelHeight * scale;
        ImageTools.IsEnabled = !_savingImage;
        UpdateZoom();
        DrawMarks();
    }

    private void ImageViewport_ViewChanged(object sender, ScrollViewerViewChangedEventArgs e) => UpdateZoom();

    private void UpdateZoom()
    {
        float zoom = ImageViewport.ZoomFactor;
        ZoomLabel.Text = $"{zoom * 100:0}%";
        ZoomOut.IsEnabled = zoom > ImageViewport.MinZoomFactor;
        ZoomIn.IsEnabled = zoom < ImageViewport.MaxZoomFactor;
    }

    private void Zoom_Click(object sender, RoutedEventArgs e)
    {
        var view = ImageViewport;
        float factor = ReferenceEquals(sender, FitImage) ? 1 :
            Math.Clamp(view.ZoomFactor * (ReferenceEquals(sender, ZoomIn) ? 1.5f : 1 / 1.5f), view.MinZoomFactor, view.MaxZoomFactor);
        double Center(double offset, double size, double viewport) =>
            Math.Max(0, (offset + Math.Min(viewport, size * view.ZoomFactor) / 2) * factor / view.ZoomFactor - viewport / 2);
        view.ChangeView(Center(view.HorizontalOffset, ImageSurface.Width, view.ActualWidth),
                        Center(view.VerticalOffset, ImageSurface.Height, view.ActualHeight), factor, true);
    }

    private void MarkTool_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (MarkLayer != null) MarkLayer.IsHitTestVisible = MarkTool.SelectedIndex > 0;
        if (WindowStyle.IsShadcn && MarkMenuButton?.Flyout != null) UpdateMarkMenu();
    }

    private void UpdateMarkMenu()
    {
        // 复用下拉框的本地化文案和选中项，切换风格时正在使用的标注工具不会变化。
        if (MarkMenuButton.Flyout == null)
        {
            var menu = new MenuFlyout();
            foreach (ComboBoxItem tool in MarkTool.Items)
            {
                var option = new ToggleMenuFlyoutItem { Text = (string)tool.Content };
                option.Click += (_, _) =>
                {
                    MarkTool.SelectedItem = tool;
                    option.IsChecked = true;
                };
                menu.Items.Add(option);
            }
            MarkMenuButton.Flyout = menu;
        }
        var items = ((MenuFlyout)MarkMenuButton.Flyout).Items;
        for (int i = 0; i < items.Count; i++)
            ((ToggleMenuFlyoutItem)items[i]).IsChecked = i == MarkTool.SelectedIndex;
        MarkMenuIcon.Visibility = MarkTool.SelectedIndex == 0 ? Visibility.Visible : Visibility.Collapsed;
        MaskIcon.Visibility = MarkTool.SelectedIndex == 1 ? Visibility.Visible : Visibility.Collapsed;
        RectangleIcon.Visibility = MarkTool.SelectedIndex == 2 ? Visibility.Visible : Visibility.Collapsed;
        EllipseIcon.Visibility = MarkTool.SelectedIndex == 3 ? Visibility.Visible : Visibility.Collapsed;
        // 标注时露出原图四角，确保边缘像素也能检查和打码。
        ImageSurface.CornerRadius = new CornerRadius(MarkTool.SelectedIndex == 0 ? 10 : 0);
        if (MarkTool.SelectedItem is ComboBoxItem selected)
        {
            ToolTipService.SetToolTip(MarkMenuButton, selected.Content);
            Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(MarkMenuButton, (string)selected.Content);
        }
    }

    private void Mark_Pressed(object sender, PointerRoutedEventArgs e)
    {
        var point = e.GetCurrentPoint(MarkLayer);
        if (_savingImage || MarkTool.SelectedIndex <= 0 || _drawingPointer != null || !point.Properties.IsLeftButtonPressed ||
            !MarkLayer.CapturePointer(e.Pointer)) return;
        _drawingPointer = e.Pointer.PointerId;
        _start = point.Position;
        e.Handled = true;
    }

    private void Mark_Moved(object sender, PointerRoutedEventArgs e)
    {
        if (_drawingPointer != e.Pointer.PointerId || PreviewImage.Source is not BitmapImage image) return;
        var end = e.GetCurrentPoint(MarkLayer).Position;
        var sx = image.PixelWidth / MarkLayer.ActualWidth;
        var sy = image.PixelHeight / MarkLayer.ActualHeight;
        int left = (int)Math.Floor(Math.Clamp(Math.Min(_start.X, end.X) * sx, 0, image.PixelWidth));
        int top = (int)Math.Floor(Math.Clamp(Math.Min(_start.Y, end.Y) * sy, 0, image.PixelHeight));
        int right = (int)Math.Ceiling(Math.Clamp(Math.Max(_start.X, end.X) * sx, 0, image.PixelWidth));
        int bottom = (int)Math.Ceiling(Math.Clamp(Math.Max(_start.Y, end.Y) * sy, 0, image.PixelHeight));
        int stroke = Math.Max(1, (int)Math.Round(3 * sx / ImageViewport.ZoomFactor));
        _draft = right > left && bottom > top && end != _start
            ? new ImageMark((MarkKind)MarkTool.SelectedIndex, left, top, right - left, bottom - top, stroke)
            : null;
        // 拖动时只更新最后的草稿，避免每次指针移动都重建所有图形。
        if (MarkLayer.Children.Count > _marks.Count) MarkLayer.Children.RemoveAt(_marks.Count);
        if (_draft is ImageMark draft) AddShape(draft);
        e.Handled = true;
    }

    private void Mark_Released(object sender, PointerRoutedEventArgs e)
    {
        if (_drawingPointer != e.Pointer.PointerId) return;
        Mark_Moved(sender, e);
        if (_draft is ImageMark mark) _marks.Add(mark);
        _drawingPointer = null;
        _draft = null;
        MarkLayer.ReleasePointerCapture(e.Pointer);
        UpdateMarkActions();
    }

    private void Mark_Canceled(object sender, PointerRoutedEventArgs e)
    {
        if (_drawingPointer != e.Pointer.PointerId) return;
        _drawingPointer = null;
        _draft = null;
        DrawMarks();
    }

    private void DrawMarks()
    {
        MarkLayer.Children.Clear();
        foreach (var mark in _marks) AddShape(mark);
        if (_draft is ImageMark draft) AddShape(draft);
    }

    private void AddShape(ImageMark mark)
    {
        if (PreviewImage.Source is not BitmapImage { PixelWidth: > 0 } image) return;
        double scale = ImageSurface.Width / image.PixelWidth;
        Shape shape = mark.Kind == MarkKind.Ellipse ? new Ellipse() : new Rectangle();
        shape.Width = mark.Width * scale;
        shape.Height = mark.Height * scale;
        Canvas.SetLeft(shape, mark.X * scale);
        Canvas.SetTop(shape, mark.Y * scale);
        if (mark.Kind == MarkKind.Mask)
            shape.Fill = new SolidColorBrush(Microsoft.UI.Colors.Black);
        else
        {
            var red = new SolidColorBrush(Windows.UI.Color.FromArgb(255, 235, 48, 55));
            if (Math.Min(mark.Width, mark.Height) <= 2 * mark.Stroke) shape.Fill = red;
            else
            {
                shape.Stroke = red;
                shape.StrokeThickness = mark.Stroke * scale;
            }
        }
        MarkLayer.Children.Add(shape);
    }

    private void ClearMarks()
    {
        _drawingPointer = null;
        MarkLayer.ReleasePointerCaptures();
        _draft = null;
        _marks.Clear();
        MarkTool.SelectedIndex = 0;
        MarkLayer.Children.Clear();
        UpdateMarkActions();
    }

    private void DiscardMarks_Click(object sender, RoutedEventArgs e) => ClearMarks();

    private void UndoMark_Click(object sender, RoutedEventArgs e)
    {
        if (_marks.Count == 0) return;
        _marks.RemoveAt(_marks.Count - 1);
        DrawMarks();
        UpdateMarkActions();
    }

    private void UpdateMarkActions()
    {
        // 标注尚未合成时隐藏原图的复制和粘贴，避免误发未打码的内容。
        bool editing = _marks.Count > 0;
        UndoMark.IsEnabled = editing;
        SaveCopyButton.Visibility = DiscardMarksButton.Visibility = editing ? Visibility.Visible : Visibility.Collapsed;
        CopyButton.Visibility = PasteButton.Visibility = editing ? Visibility.Collapsed : Visibility.Visible;
    }

    private void SetImageBusy(bool busy)
    {
        _savingImage = busy;
        SaveImageButton.IsEnabled = !busy && ItemsList.SelectedItem is ClipItem { Type: ClipType.Image, CanWriteToClipboard: true };
        SaveCopyButton.IsEnabled = DiscardMarksButton.IsEnabled = ImageTools.IsEnabled = !busy;
    }

    private async void SaveCopy_Click(object sender, RoutedEventArgs e)
    {
        if (_savingImage || _imagePath is not string path || _marks.Count == 0) return;
        SetImageBusy(true);
        try
        {
            var png = await ImageEditor.RenderAsync(path, _marks.ToArray());
            var copy = new ClipItem
            {
                Type = ClipType.Image,
                Source = "Pasty",
                ImagePath = await Task.Run(() => StorageService.SaveImage(png))
            };
            var saved = await App.ViewModel.AddOrUpdateAsync(copy);
            if (_imagePath == path)
            {
                ClearMarks();
                SelectItem(saved);
            }
        }
        catch (Exception)
        {
            await ShowImageErrorAsync();
        }
        finally
        {
            SetImageBusy(false);
        }
    }

    private async Task ShowImageErrorAsync()
    {
        var dialog = new ContentDialog
        {
            XamlRoot = RootGrid.XamlRoot,
            RequestedTheme = RootGrid.ActualTheme,
            Title = Localization.Get("SaveImageFailedTitle"),
            Content = Localization.Get("SaveImageFailed"),
            CloseButtonText = Localization.Get("Close"),
        };
        await dialog.ShowAsync();
    }
}
