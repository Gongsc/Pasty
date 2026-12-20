using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace Pasty.Views;

/// <summary>每个窗口单独挂载配色，让系统亮暗变化仍由 ThemeResource 处理。</summary>
internal sealed class WindowStyle
{
    private ResourceDictionary? _palette;

    public bool Apply(Grid root, ElementTheme theme)
    {
        var warm = App.Settings.UseWarmStyle;
        var changed = warm != (_palette != null);
        if (changed)
        {
            // 根节点在资源字典挂载前就解析了背景，显式更换样式保证首次显示也能正确取色。
            root.Style = (Style)Application.Current.Resources[warm ? "WarmPageStyle" : "ClassicPageStyle"];
            var dictionaries = root.Resources.MergedDictionaries;
            if (warm)
            {
                _palette = new ResourceDictionary { Source = new Uri("ms-appx:///Views/Warm.xaml") };
                dictionaries.Add(_palette);
            }
            else
            {
                dictionaries.Remove(_palette!);
                _palette = null;
            }

            // 单独换字典不会让已创建的控件重新解析 ThemeResource。
            // 在同一轮布局前刷新子树，随后恢复用户选择的颜色模式。
            root.RequestedTheme = root.ActualTheme == ElementTheme.Dark ? ElementTheme.Light : ElementTheme.Dark;
        }
        root.RequestedTheme = theme;
        return changed;
    }
}
