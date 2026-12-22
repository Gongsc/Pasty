using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Pasty.Services;
using Windows.Graphics;
using WinRT.Interop;

namespace Pasty.Views;

/// <summary>由 WinUI 3 绘制的托盘右键菜单窗口。</summary>
public sealed partial class TrayMenuWindow : Window
{
    private const int MenuWidth = 184;

    private readonly Action _open;
    private readonly Action _settings;
    private readonly Action _about;
    private readonly Action _exit;
    private readonly IntPtr _hwnd;

    public TrayMenuWindow(Action open, Action settings, Action about, Action exit)
    {
        InitializeComponent();
        _open = open;
        _settings = settings;
        _about = about;
        _exit = exit;
        _hwnd = WindowNative.GetWindowHandle(this);

        Title = "Pasty";
        AppWindow.IsShownInSwitchers = false;
        var presenter = OverlappedPresenter.CreateForContextMenu();
        presenter.SetBorderAndTitleBar(false, false);
        AppWindow.SetPresenter(presenter);
        Activated += (_, e) =>
        {
            if (e.WindowActivationState == WindowActivationState.Deactivated) Close();
        };
    }

    private readonly WindowStyle _style = new();
    public void ApplyTheme(ElementTheme theme) => _style.Apply(RootGrid, theme);

    public void ShowAtCursor()
    {
        Win32.GetCursorPos(out var cursor);
        var area = DisplayArea.GetFromPoint(new PointInt32(cursor.X, cursor.Y), DisplayAreaFallback.Nearest);

        // 先移到目标屏幕再取 DPI；多屏缩放不一致时，窗口此后得到的才是目标屏的比例。
        AppWindow.Move(new PointInt32(cursor.X, cursor.Y));
        var scale = Win32.GetDpiForWindow(_hwnd) / 96.0;
        if (scale <= 0) scale = 1;
        var anchor = new PointInt32(cursor.X, cursor.Y);
        PlaceMenu(anchor, area.WorkArea, scale);
        // 首次挂载到 XamlRoot 后才按目标 DPI 对每行取整，分数缩放时重新量一次。
        RootGrid.Loaded += (_, _) => PlaceMenu(anchor, area.WorkArea, scale);
        AppWindow.Show(activateWindow: true);
        Activate();
        Win32.ForceForeground(_hwnd);
        OpenItem.Focus(FocusState.Programmatic);
    }

    private void PlaceMenu(PointInt32 cursor, RectInt32 workArea, double scale)
    {
        MenuSurface.Measure(new Windows.Foundation.Size(double.PositiveInfinity, double.PositiveInfinity));
        var size = new SizeInt32(
            (int)Math.Ceiling(Math.Max(MenuWidth, MenuSurface.DesiredSize.Width) * scale),
            (int)Math.Ceiling(MenuSurface.DesiredSize.Height * scale));
        // 托盘通常在工作区下方，因此优先向左上展开；任务栏置顶或置左时会夹回工作区内。
        var x = FitInto(cursor.X - size.Width, workArea.X, workArea.Width, size.Width);
        var y = FitInto(cursor.Y - size.Height, workArea.Y, workArea.Height, size.Height);
        AppWindow.MoveAndResize(new RectInt32(x, y, size.Width, size.Height));
        // XAML 圆角只裁剪卡片，外层 HWND 的矩形底色也必须一并裁掉。
        Win32.RoundWindow(_hwnd, size.Width, size.Height, (int)Math.Round(MenuSurface.CornerRadius.TopLeft * scale));
    }

    private static int FitInto(int desired, int origin, int extent, int size)
        => extent <= size ? origin : Math.Clamp(desired, origin, origin + extent - size);

    private void RootGrid_KeyDown(object sender, Microsoft.UI.Xaml.Input.KeyRoutedEventArgs e)
    {
        if (e.Key != Windows.System.VirtualKey.Escape) return;
        e.Handled = true;
        Close();
    }

    private void Open_Click(object sender, RoutedEventArgs e)
    {
        Close();
        _open();
    }

    private void Settings_Click(object sender, RoutedEventArgs e)
    {
        Close();
        _settings();
    }

    private void About_Click(object sender, RoutedEventArgs e)
    {
        Close();
        _about();
    }

    private void Exit_Click(object sender, RoutedEventArgs e)
    {
        Close();
        _exit();
    }
}
