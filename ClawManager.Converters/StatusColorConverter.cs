using System;
using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;

namespace ClawManager.Converters;

public class StatusColorConverter : IValueConverter
{
	public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
	{
		string text = value?.ToString();
		if (!(text == "Running"))
		{
			if (text == "NotFound")
			{
				return new SolidColorBrush((Color)ColorConverter.ConvertFromString("#F38BA8"));
			}
			return new SolidColorBrush((Color)ColorConverter.ConvertFromString("#6C7086"));
		}
		return new SolidColorBrush((Color)ColorConverter.ConvertFromString("#A6E3A1"));
	}

	public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
	{
		throw new NotSupportedException();
	}
}
