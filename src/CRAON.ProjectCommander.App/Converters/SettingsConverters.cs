using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;

namespace CRAON.ProjectCommander.App.Converters;

public class BoolToColorConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is bool isAvailable && isAvailable)
            return new SolidColorBrush(Color.FromRgb(39, 174, 96)); // Green
        return new SolidColorBrush(Color.FromRgb(231, 76, 60)); // Red
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}

public class BoolToStatusConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is bool isAvailable && isAvailable)
            return "NAT is available";
        return "NAT is not available";
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}

public class BoolToTestButtonTextConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is bool isTesting && isTesting)
            return "Testing...";
        return "Test Connection";
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}
