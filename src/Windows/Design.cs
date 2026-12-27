global using Microsoft.UI.Xaml;
global using Microsoft.UI.Xaml.Controls;
global using Microsoft.UI.Xaml.Media;
global using Microsoft.UI.Xaml.Input;
global using Microsoft.UI.Xaml.Automation;
global using JitVault.Core;
global using H = Microsoft.UI.Xaml.HorizontalAlignment;
global using V = Microsoft.UI.Xaml.VerticalAlignment;
using Microsoft.UI.Xaml.Markup;
using Microsoft.UI.Xaml.Media.Animation;
using Microsoft.UI.Xaml.Shapes;
using Windows.UI.Text;

namespace JitVault.Desktop;

internal sealed partial class Shell
{
    private static SolidColorBrush Ink(uint rgb) => new(Windows.UI.Color.FromArgb(255,
        (byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb));
    private SolidColorBrush Paper => Ink(dark ? 0x101A24u : 0xF3F7FAu);
    private SolidColorBrush Surface => Ink(dark ? 0x162430u : 0xFFFFFFu);
    private SolidColorBrush Line => Ink(dark ? 0x2B3C49u : 0xDDE5E9u);
    private SolidColorBrush TextInk => Ink(dark ? 0xEDF7FCu : 0x102837u);
    private SolidColorBrush Muted => Ink(dark ? 0xA4B9C7u : 0x526C7Du);
    private SolidColorBrush Accent => Ink(dark ? 0x55EBF3u : 0x006E7Bu);
    private SolidColorBrush Tint => Ink(dark ? 0x153E49u : 0xD3F7F9u);
    private SolidColorBrush Danger => Ink(dark ? 0xFF9D9Du : 0xB02A3Cu);
    private static SolidColorBrush Cyan => Ink(0x4BE9F2);
    private SolidColorBrush BarFill => dark ? Navy : Ink(0xE5F2F6);
    private SolidColorBrush BarText => dark ? Ink(0xEDFAFF) : TextInk;
    private static SolidColorBrush Navy => Ink(0x092332);

    private TextBlock Label(string text, double size = 14, Brush? ink = null, int weight = 400) => new()
    {
        Text = text, FontSize = size, Foreground = ink ?? TextInk, FontWeight = new FontWeight((ushort)weight),
        FontFamily = new FontFamily("Segoe UI Variable Text, Malgun Gothic"),
        VerticalAlignment = V.Center, TextWrapping = TextWrapping.Wrap, IsTextSelectionEnabled = false
    };

    private TextBlock Eyebrow(string text, Brush? color = null)
    {
        var t = Label(text, 11, color ?? Muted, 650);
        t.CharacterSpacing = 130;
        return t;
    }

    private static StackPanel Stack(double gap, params UIElement[] children)
    {
        var panel = new StackPanel { Spacing = gap };
        foreach (var child in children) panel.Children.Add(child);
        return panel;
    }

    private static StackPanel Row(double gap, params UIElement[] children)
    {
        var panel = Stack(gap, children);
        panel.Orientation = Orientation.Horizontal;
        panel.VerticalAlignment = V.Center;
        return panel;
    }

    private static Grid Split(UIElement left, UIElement right, double gap = 12, double firstWidth = 0)
    {
        var grid = new Grid { ColumnSpacing = gap };
        var star = new GridLength(1, GridUnitType.Star);
        grid.ColumnDefinitions.Add(new() { Width = firstWidth == 0 ? star : new GridLength(firstWidth) });
        grid.ColumnDefinitions.Add(new() { Width = firstWidth == 0 ? GridLength.Auto : star });
        Grid.SetColumn((FrameworkElement)right, 1);
        grid.Children.Add(left);
        grid.Children.Add(right);
        return grid;
    }

    private static Grid Rows(UIElement head, UIElement body, UIElement? foot = null)
    {
        var grid = new Grid();
        grid.RowDefinitions.Add(new() { Height = GridLength.Auto });
        grid.RowDefinitions.Add(new() { Height = new GridLength(1, GridUnitType.Star) });
        Grid.SetRow((FrameworkElement)body, 1);
        grid.Children.Add(head);
        grid.Children.Add(body);
        if (foot != null)
        {
            grid.RowDefinitions.Add(new() { Height = GridLength.Auto });
            Grid.SetRow((FrameworkElement)foot, 2);
            grid.Children.Add(foot);
        }
        return grid;
    }

    private Border Card(UIElement child, double pad = 20) => new()
    {
        Child = child, Padding = new Thickness(pad), CornerRadius = new CornerRadius(16),
        Background = Surface, BorderThickness = new Thickness(1), BorderBrush = Line
    };

    private static ScrollViewer Scroll(UIElement content) => new()
    {
        Content = content, HorizontalScrollMode = ScrollMode.Disabled,
        HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled
    };

    private static readonly Dictionary<string, string> Paths = new()
    {
        ["lock"] = "M5 10H19V21H5Z M8 10V7A4 4 0 0 1 16 7V10 M12 14V17",
        ["key"] = "M14 4A6 6 0 1 1 12 14L5 21H2V17L9 10A6 6 0 0 1 14 4 M16 8L16 9",
        ["folder"] = "M2 18V5H9L12 8H21V11 M2 19L5 11H23L20 19Z",
        ["plus"] = "M12 4V20 M4 12H20",
        ["arrow"] = "M3 12H21 M14 5L21 12L14 19",
        ["back"] = "M21 12H3 M10 5L3 12L10 19",
        ["copy"] = "M8 8H20V21H8Z M4 16H3V3H15V4",
        ["edit"] = "M4 16L16 4L20 8L8 20H4Z M13 7L17 11",
        ["delete"] = "M3 6H21 M9 6V3H15V6 M6 6L7 21H17L18 6 M10 10V17 M14 10V17",
        ["backup"] = "M12 3V15 M7 10L12 15L17 10 M4 15V20H20V15",
        ["settings"] = "M3 7H8 M12 7H21 M3 17H13 M17 17H21 M8 5H12V9H8Z M13 15H17V19H13Z",
        ["dice"] = "M5 3H19Q21 3 21 5V19Q21 21 19 21H5Q3 21 3 19V5Q3 3 5 3 M8 8H8.5 M12 12H12.5 M16 16H16.5",
        ["time"] = "M12 3A9 9 0 1 1 11.99 3 M12 7V12L16 14",
        ["moon"] = "M10 3A9 9 0 1 0 21 14A9 9 0 0 1 10 3",
        ["sun"] = "M12 7A5 5 0 1 1 11.99 7 M12 2V4 M12 20V22 M2 12H4 M20 12H22 M5 5L6 6 M18 18L19 19 M5 19L6 18 M18 6L19 5",
        ["shield"] = "M12 2L21 6V11Q21 18 12 22Q3 18 3 11V6Z M8 11L11 14L16 9",
        ["search"] = "M10 3A7 7 0 1 1 9.99 3 M15 15L21 21",
        ["logo"] = "M1 3H6.5L12 14L17.5 3H23L13.5 21H10.5Z M9.5 3H14.5L12 8Z"
    };

    private static Viewbox Icon(string name, Brush brush, double size = 19)
    {
        var canvas = new Canvas { Width = 24, Height = 24 };
        var path = new Microsoft.UI.Xaml.Shapes.Path
        {
            Data = (Geometry)XamlBindingHelper.ConvertValue(typeof(Geometry), Paths[name]),
            StrokeThickness = 1.8, StrokeLineJoin = PenLineJoin.Round,
            StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round
        };
        if (name == "logo") path.Fill = brush;
        else path.Stroke = brush;
        canvas.Children.Add(path);
        return new Viewbox { Child = canvas, Width = size, Height = size, VerticalAlignment = V.Center };
    }

    private Button ButtonFor(string name, string symbol, Action action, string style = "", bool small = false)
    {
        bool primary = style == "primary", nav = style == "nav", active = style == "active";
        Brush ink = primary ? Navy : nav ? (dark ? Ink(0xC2D4DE) : Ink(0x344D5F)) : active ? Accent : style == "danger" ? Danger : TextInk;
        var panel = Row(10, Icon(symbol, ink));
        if (!small) panel.Children.Add(Label(name, 14, ink, 600));
        var button = new Button
        {
            Content = panel, Background = primary ? Cyan : active ? (dark ? Ink(0x114556) : Ink(0xB8ECF1)) :
                nav ? BarFill : Surface,
            CornerRadius = new CornerRadius(10), BorderThickness = new Thickness(primary || nav || active || small ? 0 : 1),
            BorderBrush = Line, MinHeight = primary ? 44 : 40, Padding = new Thickness(small ? 10 : 15, 9, small ? 10 : 15, 9),
            HorizontalAlignment = H.Stretch, HorizontalContentAlignment = nav || active ? H.Left : H.Center
        };
        if (small && !nav) button.Background = new SolidColorBrush(Microsoft.UI.Colors.Transparent);
        button.Resources["ButtonBackgroundPointerOver"] = primary ? Ink(0x86F5F7) : nav || active ? (dark ? Ink(0x163F51) : Ink(0xC8EDF3)) : Tint;
        button.Resources["ButtonBackgroundPressed"] = primary ? Ink(0x27CDD9) : nav || active ? (dark ? Ink(0x145463) : Ink(0xA9E1E8)) : Line;
        AutomationProperties.SetName(button, name);
        if (small) ToolTipService.SetToolTip(button, name);
        button.Click += (_, _) => action();
        return button;
    }

    private static void Fade(FrameworkElement element)
    {
        if (!new Windows.UI.ViewManagement.UISettings().AnimationsEnabled) return;
        var animation = new DoubleAnimation { From = 0.35, To = 1, Duration = TimeSpan.FromMilliseconds(165) };
        Storyboard.SetTarget(animation, element);
        Storyboard.SetTargetProperty(animation, "Opacity");
        var storyboard = new Storyboard();
        storyboard.Children.Add(animation);
        storyboard.Begin();
    }
}
