using System.Globalization;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media;

namespace SCRAPX.Infrastructure;

/// <summary>
/// Превращает ключ ресурса («Icon.Graphics») в геометрию из Themes/Icons.xaml.
/// Благодаря этому ViewModel хранит только ключ, а иконки меняются без правки кода.
/// </summary>
[ValueConversion(typeof(string), typeof(Geometry))]
public sealed class ResourceKeyToGeometryConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        => value is string key && Application.Current?.TryFindResource(key) is Geometry geometry
            ? geometry
            : null;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}
