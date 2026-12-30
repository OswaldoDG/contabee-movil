using System.Collections.Concurrent;
using ContaBeeMovil.Helpers;

namespace ContaBeeMovil.Services.Notifications;

public enum ToastIcono { Info, Warning, Error }
public enum ToastPosicion { Top, Center, Bottom }

public interface IServicioToast
{
    Task MostrarAsync(
        string mensaje,
        ToastIcono icono = ToastIcono.Info,
        ToastPosicion posicion = ToastPosicion.Bottom,
        int duracionMs = 2000);
}

public class ServicioToast : IServicioToast
{
    private readonly SemaphoreSlim _semaphore = new(1, 1);

    // Avisos en pantalla o en espera: uno repetido se ignora, para que no se formen y sigan
    // saliendo en otras páginas.
    private readonly ConcurrentDictionary<string, byte> _pendientes = new();

    public async Task MostrarAsync(
        string mensaje,
        ToastIcono icono = ToastIcono.Info,
        ToastPosicion posicion = ToastPosicion.Bottom,
        int duracionMs = 3000)
    {
        if (!_pendientes.TryAdd(mensaje, 0)) return;

        await _semaphore.WaitAsync();
        try
        {
            await MainThread.InvokeOnMainThreadAsync(async () =>
            {
                var pagina = ObtenerPaginaActual();
                if (pagina == null) return;

                var cts = new CancellationTokenSource();
                var capaOverlay = ObtenerOCrearOverlay(pagina);
                var toast = ConstruirVista(mensaje, icono, posicion, cts);

                double entradaY = posicion switch
                {
                    ToastPosicion.Top => -80,
                    ToastPosicion.Bottom => 80,
                    _ => 0
                };

                toast.Opacity = 0;
                toast.TranslationY = entradaY;
                toast.InputTransparent = false;
                capaOverlay.Children.Add(toast);

                await Task.WhenAll(
                    toast.FadeToAsync(1, 280, Easing.CubicOut),
                    toast.TranslateToAsync(0, 0, 280, Easing.CubicOut)
                );

                try { await Task.Delay(duracionMs, cts.Token); }
                catch (TaskCanceledException) { }

                await Task.WhenAll(
                    toast.FadeToAsync(0, 220, Easing.CubicIn),
                    toast.TranslateToAsync(0, entradaY, 220, Easing.CubicIn)
                );

                if (capaOverlay.Children.Contains(toast))
                    capaOverlay.Children.Remove(toast);
            });
        }
        finally
        {
            _pendientes.TryRemove(mensaje, out _);
            _semaphore.Release();
        }
    }

    private static ContentPage? ObtenerPaginaActual()
    {
        var window = Application.Current?.Windows.FirstOrDefault();
        if (window?.Page == null) return null;

        var pagina = window.Page;

        if (pagina.Navigation?.ModalStack?.Count > 0)
            pagina = pagina.Navigation.ModalStack.Last();

        return pagina switch
        {
            NavigationPage nav => nav.CurrentPage as ContentPage,
            Shell shell => shell.CurrentPage as ContentPage,
            ContentPage cp => cp,
            _ => null
        };
    }

    private static Grid ObtenerOCrearOverlay(ContentPage pagina)
    {
        // Si el root ya es un Grid que contiene nuestra capa, reutilizarla
        if (pagina.Content is Grid gridRoot)
        {
            var existente = gridRoot.Children
                .OfType<Grid>()
                .FirstOrDefault(c => c.ClassId == "ToastOverlay_Layer");
            if (existente != null) return existente;

            // Agregar capa directamente al Grid existente sin re-parentizar su contenido
            var capa = new Grid
            {
                ClassId = "ToastOverlay_Layer",
                BackgroundColor = Colors.Transparent,
                InputTransparent = true,
                CascadeInputTransparent = false,
                HorizontalOptions = LayoutOptions.Fill,
                VerticalOptions = LayoutOptions.Fill,
            };
            int filas = Math.Max(gridRoot.RowDefinitions.Count, 1);
            int cols  = Math.Max(gridRoot.ColumnDefinitions.Count, 1);
            Grid.SetRow(capa, 0);
            Grid.SetColumn(capa, 0);
            Grid.SetRowSpan(capa, filas);
            Grid.SetColumnSpan(capa, cols);
            gridRoot.Children.Add(capa);
            return capa;
        }

        // Root no es Grid: envolver una sola vez y nunca restaurar
        var contenidoOriginal = pagina.Content;
        var raiz = new Grid { ClassId = "ToastOverlay_Root" };
        raiz.Children.Add(contenidoOriginal);

        var capaFallback = new Grid
        {
            ClassId = "ToastOverlay_Layer",
            BackgroundColor = Colors.Transparent,
            InputTransparent = true,
            CascadeInputTransparent = false,
        };
        raiz.Children.Add(capaFallback);
        pagina.Content = raiz;
        return capaFallback;
    }

    private static Border ConstruirVista(string mensaje, ToastIcono icono, ToastPosicion posicion, CancellationTokenSource cts)
    {
        var (verticalOptions, margin) = posicion switch
        {
            // Mismo margen a ambos lados (arriba y al centro quedaba cargado a la izquierda).
            ToastPosicion.Top    => (LayoutOptions.Start,  new Thickness(20, 50, 20, 0)),
            ToastPosicion.Center => (LayoutOptions.Center, new Thickness(20, 0, 20, 0)),
            ToastPosicion.Bottom => (LayoutOptions.End,    new Thickness(20, 5, 20, 12)),
            _                    => (LayoutOptions.Start,  new Thickness(20, 50, 20, 0))
        };

        var iconoLabel = new Label
        {
            Text = icono switch
            {
                ToastIcono.Error   => Fonts.FluentUIFilled.dismiss_circle_24_filled,
                ToastIcono.Warning => Fonts.FluentUIFilled.warning_24_filled,
                _                  => Fonts.FluentUIFilled.info_24_filled,
            },
        };
        UIHelpers.AsignarEstilo(iconoLabel, "Icono24");
        iconoLabel.FontFamily = Fonts.FluentUIFilled.FontFamily;
        // Arriba: con varias líneas acompaña a la primera en vez de flotar a media altura.
        iconoLabel.VerticalOptions = LayoutOptions.Start;
        iconoLabel.TextColor = UIHelpers.GetColor(icono switch
        {
            ToastIcono.Error   => "Error",
            ToastIcono.Warning => "Warning",
            _                  => "Success",
        });

        var mensajeLabel = new Label
        {
            Text = mensaje,
            MaxLines = 4,
            LineBreakMode = LineBreakMode.TailTruncation,
            VerticalOptions = LayoutOptions.Center,
        };
        UIHelpers.AsignarEstilo(mensajeLabel, "Body2Strong");

        var cerrarLabel = new Label { Text = Fonts.FluentUI.dismiss_20_regular };
        UIHelpers.AsignarEstilo(cerrarLabel, "Icono20");
        cerrarLabel.VerticalOptions = LayoutOptions.Start;
        cerrarLabel.TextColor = UIHelpers.GetColor("SecondaryText");

        var contenido = new Grid
        {
            ColumnDefinitions =
            {
                new ColumnDefinition { Width = GridLength.Auto },
                new ColumnDefinition { Width = GridLength.Star },
                new ColumnDefinition { Width = GridLength.Auto },
            },
            ColumnSpacing = 12,
        };
        contenido.Add(iconoLabel, 0, 0);
        contenido.Add(mensajeLabel, 1, 0);
        contenido.Add(cerrarLabel, 2, 0);

        var toast = new Border { Content = contenido };
        UIHelpers.AsignarEstilo(toast, "Toast");
        toast.Margin = margin;
        toast.VerticalOptions = verticalOptions;

        var tap = new TapGestureRecognizer();
        tap.Tapped += (_, _) => cts.Cancel();
        toast.GestureRecognizers.Add(tap);

        return toast;
    }
}
