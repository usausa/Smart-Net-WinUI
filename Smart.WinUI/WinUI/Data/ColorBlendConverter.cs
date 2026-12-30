namespace Smart.WinUI.Data;

using Microsoft.UI.Xaml.Data;

using Windows.UI;

#pragma warning disable IDE0032
public sealed partial class ColorBlendConverter : IValueConverter
{
    private double ratio;

    public Color Color { get; set; }

    public double Ratio
    {
        get => ratio;
        set
        {
            if ((value < 0d) || (value > 1d))
            {
                throw new ArgumentOutOfRangeException(nameof(value));
            }

            ratio = value;
        }
    }

    public object? Convert(object? value, Type targetType, object? parameter, string? language)
    {
        if (value is not Color color)
        {
            return null;
        }

        var a = Math.Min((byte)Math.Round(color.A + ((Color.A - color.A) * ratio)), (byte)255);
        var r = Math.Min((byte)Math.Round(color.R + ((Color.R - color.R) * ratio)), (byte)255);
        var g = Math.Min((byte)Math.Round(color.G + ((Color.G - color.G) * ratio)), (byte)255);
        var b = Math.Min((byte)Math.Round(color.B + ((Color.B - color.B) * ratio)), (byte)255);
        return Color.FromArgb(a, r, g, b);
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, string? language)
    {
        throw new NotSupportedException();
    }
}
