using CommunityToolkit.Maui;
using Microsoft.Maui.Controls.Shapes;

namespace ContaBeeMovil.Helpers;

public static class UIHelpers
{
    private static readonly System.Globalization.CultureInfo _culturaEs = new("es-MX");

    /// <summary>
    /// Convierte un texto (típicamente en MAYÚSCULAS del SAT) a PascalCase/Title Case:
    /// primera letra de cada palabra en mayúscula y el resto en minúscula.
    /// Ej: "JUAN PÉREZ GARCÍA" → "Juan Pérez García".
    /// </summary>
    public static string ToPascalCase(string? texto)
    {
        if (string.IsNullOrWhiteSpace(texto)) return texto ?? string.Empty;
        // ToTitleCase deja intactas las palabras ya en MAYÚSCULAS, por eso se baja a minúsculas primero.
        return _culturaEs.TextInfo.ToTitleCase(texto.ToLower(_culturaEs));
    }

    public static Color GetColor(string key)
    {
        if (Application.Current?.Resources.TryGetValue(key, out var value) == true)
        {
            if (value is AppThemeColor themeColor)
            {
                var isDark = Application.Current.RequestedTheme == AppTheme.Dark;
                return isDark ? themeColor.Dark : themeColor.Light;
            }
        }

        return Colors.Transparent;
    }

    /// <summary>
    /// Asigna un color de los estilos que cambia solo con el tema. <see cref="GetColor"/> da el
    /// valor del momento y se queda fijo.
    /// </summary>
    public static void AsignarColor(BindableObject control, BindableProperty propiedad, string clave)
    {
        if (Application.Current?.Resources.TryGetValue(clave, out var valor) == true && valor is AppThemeColor color)
            control.SetAppThemeColor(propiedad, color.Light, color.Dark);
    }

    /// <summary>Pone un estilo de AppStyles.xaml a un control que ya tiene otro.</summary>
    public static void AsignarEstilo(VisualElement control, string clave)
    {
        if (Application.Current?.Resources.TryGetValue(clave, out var valor) == true && valor is Style estilo)
            control.Style = estilo;
    }

    /// <summary>Pinta un filtro de lista: oscuro si está filtrando, del color de la tarjeta si no.</summary>
    public static void EncenderFiltro(Border fondo, Label contenido, bool encendido)
    {
        AsignarColor(fondo, VisualElement.BackgroundColorProperty, encendido ? "PrimaryText" : "CardBackground");
        AsignarColor(contenido, Label.TextColorProperty, encendido ? "Background" : "PrimaryText");
    }

    /// <summary>Ancho común de las ventanas (estilo TarjetaPopup): 88% de la pantalla, hasta 500.</summary>
    public static void AjustarAnchoPopup(View contenedor)
    {
        var pantalla = DeviceDisplay.MainDisplayInfo;
        contenedor.WidthRequest = Math.Min(pantalla.Width / pantalla.Density * 0.88, 500);
    }

    /// <summary>Alto máximo de una ventana con ScrollView: 40 libres arriba y abajo.</summary>
    public static void LimitarAltoPopup(View contenedor)
    {
        var pantalla = DeviceDisplay.MainDisplayInfo;
        contenedor.MaximumHeightRequest = pantalla.Height / pantalla.Density - 80;
    }

    public static Border CrearItemSeleccionable(string texto, bool seleccionado, Action alSeleccionar)
    {
        var label = new Label
        {
            Text              = texto,
            FontAttributes    = FontAttributes.Bold,
            FontSize          = 15,
            HorizontalOptions = LayoutOptions.Center,
            TextColor         = seleccionado ? GetColor("OnPrimary") : GetColor("SecondaryText"),
        };

        var borde = new Border
        {
            BackgroundColor = seleccionado ? GetColor("Primary") : GetColor("Alternate"),
            StrokeThickness = 0,
            StrokeShape     = new RoundRectangle { CornerRadius = 12 },
            Padding         = new Thickness(16, 14),
            Content         = label,
        };

        var tap = new TapGestureRecognizer();
        tap.Tapped += (_, _) => alSeleccionar();
        borde.GestureRecognizers.Add(tap);

        return borde;
    }
}
