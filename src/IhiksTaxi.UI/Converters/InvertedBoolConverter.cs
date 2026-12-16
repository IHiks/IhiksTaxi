using System.Globalization;

namespace IhiksTaxi.UI.Converters;

public class InvertedBoolConverter : IValueConverter
{
	public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
		=> value is bool flag ? !flag : value!;

	public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
		=> value is bool flag ? !flag : value!;
}
