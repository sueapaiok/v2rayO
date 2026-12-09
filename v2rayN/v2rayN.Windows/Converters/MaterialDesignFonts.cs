using System.Windows.Media;

namespace v2rayN.Converters;

public class MaterialDesignFonts
{
    public static FontFamily MyFont { get; }

    static MaterialDesignFonts()
    {
        try
        {
            var fontFamily = ConfigTextHandler.Config.UiItem.CurrentFontFamily;
            if (fontFamily.IsNotEmpty())
            {
                var fontPath = Utils.GetFontsPath();
                MyFont = new FontFamily(new Uri(@$"file:///{fontPath}\"), $"./#{fontFamily}");
            }
        }
        catch
        {
        }
        // Same font the design renders with (Noto Sans SC), falling back to Microsoft YaHei UI.
        MyFont ??= new FontFamily("Noto Sans SC, Microsoft YaHei UI, Microsoft YaHei");
    }
}
