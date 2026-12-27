using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace FotosCelular.App;

/// <summary>Troca verdadeiro por falso; em propriedades de visibilidade, mostra quando o valor é falso.</summary>
public sealed class ConversorInverso : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) =>
        targetType == typeof(Visibility)
            ? value is true ? Visibility.Collapsed : Visibility.Visible
            : value is not true;

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => value is not true;
}
