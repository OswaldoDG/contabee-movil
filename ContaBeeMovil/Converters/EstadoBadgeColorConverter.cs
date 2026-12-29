using Contabee.Api.Transcript;
using ContaBeeMovil.Helpers;
using System.Globalization;

namespace ContaBeeMovil.Converters;

/// <summary>
/// Color de fondo del estado en la tarjeta de una factura: gris si está pendiente, amarillo si
/// terminó y rojo si falló. Los tres son iguales en claro y oscuro; por eso basta con leerlos una vez.
/// </summary>
public class EstadoBadgeColorConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        => UIHelpers.GetColor((value as ElementoPaginaCapturaDespliegue is { } item ? (int)item.Estado : 0) switch
        {
            5 => "Primary",
            6 => "ErrorRelleno",
            _ => "Pendiente"
        });

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotImplementedException();
}
