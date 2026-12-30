using Microsoft.Maui.Controls.Shapes;
using Contenedor = Microsoft.Maui.Controls.Layout;

namespace ContaBeeMovil.Helpers;

/// <summary>
/// Cambia el ícono de lo que se tocó por un indicador de carga mientras se abre una pantalla.
/// Para un botón con texto que espera al servidor, usa <see cref="Views.BotonCargando"/>.
/// </summary>
public static class IconoCargando
{
    private static readonly HashSet<object> _enCurso = [];

    /// <param name="tocado">El control que recibió el toque; el ícono es su primera etiqueta con fuente FluentUI.</param>
    public static async Task EjecutarAsync(object? tocado, Func<Task> accion)
    {
        if (tocado is null) { await accion(); return; }
        if (!_enCurso.Add(tocado)) return; // segundo toque mientras abre

        var restaurar = MostrarIndicador(tocado);
        try
        {
            // Construir una pantalla ocupa el hilo principal: sin esta pausa, el indicador no alcanza a pintarse.
            await Task.Delay(50);
            await accion();
        }
        finally
        {
            restaurar?.Invoke();
            _enCurso.Remove(tocado);
        }
    }

    private static Action? MostrarIndicador(object tocado)
    {
        var icono = (tocado as IVisualTreeElement)?.GetVisualTreeDescendants().OfType<Label>()
            .FirstOrDefault(l => l.FontFamily?.StartsWith("FluentUI") == true && l.IsVisible);
        if (icono is null) return null;

        var indicador = CrearIndicador(icono);

        switch (icono.Parent)
        {
            case Border borde:
                borde.Content = indicador;
                return () => borde.Content = icono;

            case Contenedor contenedor:
                Grid.SetRow(indicador, Grid.GetRow(icono));
                Grid.SetColumn(indicador, Grid.GetColumn(icono));
                contenedor[contenedor.IndexOf(icono)] = indicador;
                return () => contenedor[contenedor.IndexOf(indicador)] = icono;

            default:
                return null;
        }
    }

    private static View CrearIndicador(Label icono)
    {
        var tamano = icono.FontSize;
        var contenido = new Grid
        {
            WidthRequest      = tamano,
            HeightRequest     = tamano,
            HorizontalOptions = icono.HorizontalOptions,
            VerticalOptions   = LayoutOptions.Center,
        };
#if ANDROID
        // Con el hilo principal ocupado, Android no repite la animación y a los 1.3 s la deja en blanco.
        // Este aro fijo queda a la vista; sus medidas son las del indicador de Android (radio 19 y trazo 4 de 48).
        contenido.Add(new Ellipse
        {
            Stroke            = new SolidColorBrush(icono.TextColor),
            StrokeThickness   = tamano * 4 / 48,
            Opacity           = 0.3,
            WidthRequest      = tamano * 42 / 48,
            HeightRequest     = tamano * 42 / 48,
            HorizontalOptions = LayoutOptions.Center,
            VerticalOptions   = LayoutOptions.Center,
        });
#endif
        contenido.Add(new ActivityIndicator { IsRunning = true, Color = icono.TextColor });
        return contenido;
    }
}
