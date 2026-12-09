using System.Windows.Media;

namespace v2rayN.Converters;

/// <summary>Delay pill colors from the design: green under 300 ms, orange above, red on timeout. Parameter "bg" or "fg".</summary>
public class DelayPillConverter : IValueConverter
{
    private static readonly SolidColorBrush GoodBg = Freeze(Color.FromRgb(0xE3, 0xF2, 0xEA));
    private static readonly SolidColorBrush GoodFg = Freeze(Color.FromRgb(0x14, 0x6C, 0x42));
    private static readonly SolidColorBrush SlowBg = Freeze(Color.FromRgb(0xFB, 0xEF, 0xDC));
    private static readonly SolidColorBrush SlowFg = Freeze(Color.FromRgb(0x8A, 0x4E, 0x00));
    private static readonly SolidColorBrush BadBg = Freeze(Color.FromRgb(0xFB, 0xE4, 0xE4));
    private static readonly SolidColorBrush BadFg = Freeze(Color.FromRgb(0xB4, 0x23, 0x23));

    private static SolidColorBrush Freeze(Color c)
    {
        var b = new SolidColorBrush(c);
        b.Freeze();
        return b;
    }

    public object Convert(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
    {
        var bg = (parameter as string) == "bg";
        var delay = value?.ToString().ToInt() ?? 0;
        return delay switch
        {
            <= 0 => bg ? BadBg : BadFg,
            < 300 => bg ? GoodBg : GoodFg,
            _ => bg ? SlowBg : SlowFg
        };
    }

    public object? ConvertBack(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture) => null;
}
