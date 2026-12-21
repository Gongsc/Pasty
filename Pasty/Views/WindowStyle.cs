using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Pasty.Models;

namespace Pasty.Views;

/// <summary>每个窗口单独挂载配色，让系统亮暗变化仍由 ThemeResource 处理。</summary>
internal sealed class WindowStyle
{
    private ResourceDictionary? _palette;
    private InterfaceStyle _current = InterfaceStyle.WinUI;

    public static bool IsShadcn => App.Settings.Style == InterfaceStyle.Shadcn;
    public static bool UsesSplitLayout => App.Settings.Style != InterfaceStyle.WinUI;

    public bool Apply(Grid root, ElementTheme theme)
    {
        var style = App.Settings.Style;
        bool changed = style != _current;
        if (changed)
        {
            // 根背景在挂载字典前就已解析，单独切换样式，保证首次显示也使用目标配色。
            var pageStyle = style == InterfaceStyle.WinUI ? "ClassicPageStyle" : $"{style}PageStyle";
            var palette = style == InterfaceStyle.WinUI ? null : new ResourceDictionary
            {
                Source = new Uri($"ms-appx:///Views/{style}.xaml")
            };
            var dictionaries = root.Resources.MergedDictionaries;
            if (_palette != null) dictionaries.Remove(_palette);
            if (palette != null) dictionaries.Add(palette);
            root.Style = (Style)Application.Current.Resources[pageStyle];
            _palette = palette;
            _current = style;

            // 单独换字典不会让已创建的控件重新解析 ThemeResource。
            // 在同一轮布局前刷新子树，随后恢复用户选择的颜色模式。
            root.RequestedTheme = root.ActualTheme == ElementTheme.Dark ? ElementTheme.Light : ElementTheme.Dark;
        }
        root.RequestedTheme = theme;
        return changed;
    }
}
