using ContaBeeMovil.Helpers;
using Contabee.Api.abstractions;
using Contabee.Api.Crm;
using ContaBeeMovil.Services.Device;
using ContaBeeMovil.Services.Notifications;
using ContaBeeMovil.Views;

namespace ContaBeeMovil.Pages.Perfil;

public partial class MiCuentaPage : ContentPage
{
    private readonly IServicioSesion _servicioSesion;
    private readonly IServicioCrm _servicioCrm;
    private readonly IServicioToast _servicioToast;

    public MiCuentaPage()
    {
        _servicioSesion = MauiProgram.Services.GetRequiredService<IServicioSesion>();
        _servicioCrm = MauiProgram.Services.GetRequiredService<IServicioCrm>();
        _servicioToast = MauiProgram.Services.GetRequiredService<IServicioToast>();
        InitializeComponent();
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        var noEsLoginLess = !AppState.Instance.EsLoginLess;
        CardCambiarContrasena.IsVisible = noEsLoginLess;
        CardEliminarCuenta.IsVisible    = noEsLoginLess;
        DangerZone.IsVisible = noEsLoginLess;

        // Puede haber cambiado solo (paso automático a completo) desde la última vez.
        _sincronizandoModoSimple = true;
        ModoSimpleSwitch.IsToggled = AppState.Instance.ModoSimple;
        _sincronizandoModoSimple = false;

        _ = CargarDatosSesionAsync();
        _ = CargarCompartirCreditosAsync();
    }

    private bool _sincronizandoModoSimple;

    private async void OnModoSimpleToggled(object? sender, ToggledEventArgs e)
    {
        if (_sincronizandoModoSimple || AppState.Instance.ModoSimple == e.Value) return;

        AppState.Instance.ModoSimple = e.Value;
        if (!e.Value) return;

        // Al activarlo: deja ver el switch moverse y regresa al Inicio, donde ya se ven solo
        // las pestañas del modo simple (MainTabbedPage cambia a Inicio al activarse).
        await Task.Delay(250);
        await Shell.Current.GoToAsync("..");
    }

    private bool _sincronizandoCompartir;

    /// <summary>
    /// Muestra la opción solo a quien es primario de dos o más RFC activos y la pinta con el valor del servidor.
    /// </summary>
    private async Task CargarCompartirCreditosAsync()
    {
        var primarias = AppState.Instance.CuentasFiscales?
            .Where(c => c.TipoCuenta == TipoCuenta.Primaria && c.Activa)
            .OrderBy(c => c.FechaAsociacion)
            .ToList() ?? [];

        if (primarias.Count < 2)
        {
            CardCompartirCreditos.IsVisible = false;
            return;
        }

        // Se consulta el RFC propio más antiguo: el actual puede ser de otro primario o haberse agregado después de compartir.
        var licencia = await _servicioCrm.GetLicenciamiento(primarias[0].CuentaFiscalId);
        if (!licencia.Ok) return;

        PintarCompartir(licencia.Payload?.CreditosCompartidos?.Captura == true);
        CardCompartirCreditos.IsVisible = true;
    }

    private void PintarCompartir(bool activo)
    {
        _sincronizandoCompartir = true;
        CompartirCreditosSwitch.IsToggled = activo;
        _sincronizandoCompartir = false;
    }

    private async void OnCompartirCreditosToggled(object? sender, ToggledEventArgs e)
    {
        if (_sincronizandoCompartir) return;

        CompartirCreditosSwitch.IsEnabled = false;
        try
        {
            var respuesta = await _servicioCrm.CompartirCreditos(e.Value);
            if (!respuesta.Ok)
            {
                PintarCompartir(!e.Value);
                await _servicioToast.MostrarAsync("No se pudo guardar el cambio. Intenta de nuevo.", ToastIcono.Error);
                return;
            }

            await _servicioSesion.GetLicenciaAsync();
            await _servicioToast.MostrarAsync(e.Value ? "Tus RFC ahora comparten créditos." : "Cada RFC usa sus propios créditos.", ToastIcono.Info);
        }
        finally
        {
            CompartirCreditosSwitch.IsEnabled = true;
        }
    }

    private async Task CargarDatosSesionAsync()
    {
        var correo = await _servicioSesion.LeeEmailAsync();
        var idDispositivo = await _servicioSesion.LeeIdDeDispositivo();

        FilaCorreo.Detalle = string.IsNullOrWhiteSpace(correo) ? "No disponible" : correo;
        FilaDispositivo.Detalle = string.IsNullOrWhiteSpace(idDispositivo) ? "No disponible" : idDispositivo;
    }

    private async void OnCambiarContrasenaClicked(object sender, TappedEventArgs e)
    {
        await IconoCargando.EjecutarAsync(sender, () => Shell.Current.GoToAsync(nameof(CambiarContrasenaPage)));
    }

    private async void OnAvisoPrivacidadClicked(object sender, TappedEventArgs e)
    {
        await IconoCargando.EjecutarAsync(sender, async () =>
            await Navigation.PushModalAsync(await VisorHtmlPage.DesdeArchivoAsync("Aviso de privacidad", "privacidad.html")));
    }

    private async void OnTerminosServicioClicked(object sender, TappedEventArgs e)
    {
        await IconoCargando.EjecutarAsync(sender, async () =>
            await Navigation.PushModalAsync(await VisorHtmlPage.DesdeArchivoAsync("Términos del servicio", "tos.html")));
    }

    private async void OnEliminarCuentaClicked(object sender, TappedEventArgs e)
    {
        await IconoCargando.EjecutarAsync(sender, () => Shell.Current.GoToAsync(nameof(EliminarCuentaPage)));
    }
}
