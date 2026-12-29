using Contabee.Api.abstractions;
using ContaBeeMovil.Helpers;
using ContaBeeMovil.Pages.Dev;
using ContaBeeMovil.Services;
using ContaBeeMovil.Services.Dev;
using ContaBeeMovil.Services.Device;
using ContaBeeMovil.Services.Notifications;

namespace ContaBeeMovil.Pages.AcercaDe;

public partial class AcercaDePage : ContentPage
{
    private readonly IServicioSalud _servicioSalud;
    private readonly IServicioTranscript _servicioTranscript;
    private readonly IServicioSesion _servicioSesion;
    private readonly IServicioModoDeveloper _modoDeveloper;
    private readonly IServicioToast _servicioToast;
    private readonly IServicioActualizacion _servicioActualizacion;
    private CancellationTokenSource? _ctsCargaActual;
    private bool _verificandoActualizacion;
    private int _tapCount = 0;

    public AcercaDePage(IServicioSalud servicioSalud, IServicioTranscript servicioTranscript, IServicioSesion servicioSesion, IServicioModoDeveloper modoDeveloper, IServicioToast servicioToast, IServicioActualizacion servicioActualizacion)
    {
        InitializeComponent();
        _servicioSalud = servicioSalud;
        _servicioTranscript = servicioTranscript;
        _servicioSesion = servicioSesion;
        _modoDeveloper = modoDeveloper;
        _servicioToast = servicioToast;
        _servicioActualizacion = servicioActualizacion;
        LabelVersion.Text = $"Versión {AppInfo.VersionString}";
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        _tapCount = 0;
        TarjetaMuestra.IsVisible = AppState.Instance.EsDev;
        ActualizarInternet();
        Connectivity.ConnectivityChanged += OnConectividadCambiada;
        await VerificarServiciosAsync();
        await CargarInstantaneosAsync();
        _ = CargarDatosSesionAsync();
    }

    private async Task CargarDatosSesionAsync()
    {
        var idDispositivo = await _servicioSesion.LeeIdDeDispositivo();

        FilaDispositivo.Detalle = string.IsNullOrWhiteSpace(idDispositivo) ? "No disponible" : idDispositivo;
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        Connectivity.ConnectivityChanged -= OnConectividadCambiada;
        _ctsCargaActual?.Cancel();
    }

    private async void OnBuscarActualizacionTapped(object? sender, TappedEventArgs e)
    {
        // Doble tap mientras la consulta sigue viva: se ignora.
        if (_verificandoActualizacion)
            return;

        _verificandoActualizacion = true;
        IconoActualizacion.IsVisible = false;
        LoaderActualizacion.IsVisible = true;

        var resultado = await _servicioActualizacion.VerificarManualAsync();

        LoaderActualizacion.IsVisible = false;
        IconoActualizacion.IsVisible = true;
        _verificandoActualizacion = false;

        // Con actualización disponible el propio servicio ya mostró el aviso,
        // así que aquí solo se avisa cuando NO hubo popup que ver.
        switch (resultado)
        {
            case ResultadoChequeoManual.Actualizado:
                await _servicioToast.MostrarAsync($"Ya tienes la última versión ({AppInfo.VersionString})", ToastIcono.Info, ToastPosicion.Bottom);
                break;
            case ResultadoChequeoManual.SinConexion:
                await _servicioToast.MostrarAsync("Sin conexión a internet", ToastIcono.Warning, ToastPosicion.Bottom);
                break;
            case ResultadoChequeoManual.NoDisponible:
                await _servicioToast.MostrarAsync("No se pudo verificar la versión, intenta más tarde", ToastIcono.Warning, ToastPosicion.Bottom);
                break;
        }
    }

    private async void OnVersionTapped(object? sender, TappedEventArgs e)
    {
        if (AppState.Instance.EsDev)
        {
            _tapCount++;
            if (_tapCount % 2 == 0)
                await _servicioToast.MostrarAsync("Modo Desarrollador ya activo", ToastIcono.Info, ToastPosicion.Bottom);
            return;
        }

        _tapCount++;

        if (_tapCount >= 10)
        {
            _modoDeveloper.Activar();
            TarjetaMuestra.IsVisible = true;
            await _servicioToast.MostrarAsync("Modo Desarrollador activado", ToastIcono.Info, ToastPosicion.Bottom, duracionMs: 1000);
            _tapCount = 0;
        }
    }

    private async void OnLogsTapped(object? sender, TappedEventArgs e)
    {
        var page = MauiProgram.Services.GetRequiredService<LogsPage>();
        await Navigation.PushAsync(page);
    }

    private async void OnMuestraTapped(object? sender, TappedEventArgs e)
        => await Navigation.PushAsync(MauiProgram.Services.GetRequiredService<MuestraPage>());

    private void OnConectividadCambiada(object? sender, ConnectivityChangedEventArgs e)
        => MainThread.BeginInvokeOnMainThread(ActualizarInternet);

    private void ActualizarInternet()
    {
        bool conectado = Connectivity.Current.NetworkAccess == NetworkAccess.Internet;
        AplicarIconoEstado(IconoInternet, conectado);
    }

    private async Task VerificarServiciosAsync()
    {
        LoaderServicios.IsVisible = true;
        IconoServicios.IsVisible = false;

        bool ok = await _servicioSalud.VerificarServiciosAsync();

        LoaderServicios.IsVisible = false;
        IconoServicios.IsVisible = true;
        AplicarIconoEstado(IconoServicios, ok);
    }

    private async Task CargarInstantaneosAsync()
    {
        LoaderCargaActual.IsVisible = true;
        LabelCargaActual.IsVisible = false;

        _ctsCargaActual = new CancellationTokenSource();
        var respuesta = await _servicioTranscript.ObtenerInstantaneosAsync(_ctsCargaActual.Token);

        LoaderCargaActual.IsVisible = false;
        LabelCargaActual.IsVisible = true;

        var pendientes = respuesta.Ok ? respuesta.Payload?.Pendientes : null;
        LabelCargaActual.Text = pendientes?.ToString() ?? "--";
        UIHelpers.AsignarColor(LabelCargaActual, Label.TextColorProperty, pendientes is null ? "SecondaryText" : "Error");
    }

    private void AplicarIconoEstado(Label icono, bool ok)
    {
        icono.Text = ok ? FluentUIFilled.checkmark_circle_20_filled : FluentUIFilled.dismiss_circle_20_filled;
        UIHelpers.AsignarColor(icono, Label.TextColorProperty, ok ? "Success" : "Error");
    }
}
