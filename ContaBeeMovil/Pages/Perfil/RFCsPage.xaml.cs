using Contabee.Api;
using Contabee.Api.abstractions;
using Contabee.Api.Crm;
using ContaBeeMovil.Helpers;
using ContaBeeMovil.Services;
using ContaBeeMovil.Services.Dev;
using ContaBeeMovil.Services.Device;
using System.Windows.Input;

namespace ContaBeeMovil.Pages.Perfil;

public partial class RFCsPage : ContentPage
{
    private readonly IServicioCrm _servicioCrm;
    private readonly IServicioSesion _servicioSesion;
    private readonly IServicioAlerta _servicioAlerta;
    private readonly IServicioLogs _logs;
    private bool _autoNavegado;

    public RFCsPage(IServicioCrm servicioCrm, IServicioSesion servicioSesion, IServicioAlerta servicioAlerta, IServicioLogs logs)
    {
        InitializeComponent();
        _servicioCrm = servicioCrm;
        _servicioSesion = servicioSesion;
        _servicioAlerta = servicioAlerta;
        _logs = logs;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        // Esperar a que termine la animación de navegación antes de poblar la lista.
        // Sin esto, Android deja un artifact gris encima del CollectionView.
        await Task.Delay(250);

        CargarCuentas();

        var cuentas = AppState.Instance.CuentasFiscales;
        if (!_autoNavegado && cuentas != null && cuentas.Count == 0 && !AppState.Instance.ModoOffline)
        {
            _autoNavegado = true;
            await AbrirRegistrar();
        }
    }

    private void CargarCuentas()
    {
        var info      = DeviceDisplay.MainDisplayInfo;
        double density  = info.Density > 0 ? info.Density : 1;
        double cardWidth  = (info.Width / density) - 32; // margen de 16 a cada lado de la lista
        double swipeWidth = cardWidth * 0.75;

        var cuentas = AppState.Instance.CuentasFiscales ?? new List<AsociacionCuentaFiscalCompleta>();
        ListaCuentas.ItemsSource = cuentas.Select(c => new CuentaItem
        {
            Nombre         = c.CuentaFiscal?.Nombre ?? string.Empty,
            Rfc            = c.Rfc ?? "—",
            Regimen        = ObtenerDescripcionRegimen(c.CuentaFiscal?.ClaveRegimenFiscal ?? c.ClaveRegimenFiscal),
            SwipeItemWidth = swipeWidth,
            // Solo se puede eliminar (swipe) una cuenta de la que eres titular (primaria).
            // En cuentas secundarias el botón de swipe queda oculto.
            PuedeEliminar  = c.TipoCuenta == TipoCuenta.Primaria,
            EsPrimaria      = c.TipoCuenta == TipoCuenta.Primaria,
            DeleteCommand  = new Command(async () => await ConfirmarEliminar(c)),
            Abrir          = () => AbrirEdicion(c),
            CuentaFiscalId  = c.CuentaFiscalId,
        }).ToList();
    }

    private static string ObtenerDescripcionRegimen(string? clave)
    {
        if (string.IsNullOrEmpty(clave)) return "Sin régimen";
        var regimen = RegimenFiscalProvider.GetRegimenFiscal(null)
            .FirstOrDefault(r => r.Codigo == clave);
        return regimen?.Descripcion ?? clave;
    }

    private async void BtnAgregar_Clicked(object? sender, TappedEventArgs e)
    {
        if (AppState.Instance.ModoOffline)
        {
            await _servicioAlerta.MostrarAsync("Sin conexión", "Esta función requiere internet.", verBotonCancelar: false, confirmarText: "Aceptar");
            return;
        }

        try { await IconoCargando.EjecutarAsync(sender, AbrirRegistrar); }
        catch (Exception ex)
        {
            _logs.Log($"[RFCsPage] {ex.GetType().Name}: {ex.Message}");
            await _servicioAlerta.MostrarAsync("Error", "Ocurrió un error inesperado.", verBotonCancelar: false, confirmarText: "OK");
        }
    }

    private async void OnCuentaTapped(object? sender, TappedEventArgs e)
    {
        if ((sender as BindableObject)?.BindingContext is CuentaItem { EsPrimaria: true } cuenta)
            await IconoCargando.EjecutarAsync(sender, cuenta.Abrir);
    }

    private async Task AbrirRegistrar()
    {
        await Shell.Current.GoToAsync(nameof(RegistrarRFCsPage));
    }

    private async Task AbrirEdicion(AsociacionCuentaFiscalCompleta cuenta)
    {
        if (AppState.Instance.ModoOffline)
        {
            await _servicioAlerta.MostrarAsync("Sin conexión", "Esta función requiere internet.", verBotonCancelar: false, confirmarText: "Aceptar");
            return;
        }

        var page = MauiProgram.Services.GetService(typeof(ManualRegistroPage)) as ManualRegistroPage;
        if (page is null)
        {
            await _servicioAlerta.MostrarAsync("Error", "No se pudo abrir la edición de la cuenta fiscal.", verBotonCancelar: false, confirmarText: "OK");
            return;
        }

        page.ConfigurarEdicion(cuenta);
        await Navigation.PushAsync(page);
    }

    private async Task ConfirmarEliminar(AsociacionCuentaFiscalCompleta cuenta)
    {
        if (AppState.Instance.ModoOffline)
        {
            await _servicioAlerta.MostrarAsync("Sin conexión", "Esta función requiere internet.", verBotonCancelar: false, confirmarText: "Aceptar");
            return;
        }

        if (cuenta.TipoCuenta != TipoCuenta.Primaria)
        {
            await _servicioAlerta.MostrarAsync(
                "No permitido",
                "Solo puedes eliminar cuentas fiscales de las que eres titular.",
                verBotonCancelar: false,
                confirmarText: "OK");
            return;
        }

        bool confirmar = await _servicioAlerta.MostrarAsync(
            "Eliminar",
            "Eliminar la cuenta fiscal es un proceso irreversible ¿Desea continuar?",
            confirmarText: "Si", cancelarText: "Cancelar");

        if (!confirmar) return;

        SetLoading(true);

        Contabee.Api.Respuesta respuesta;
        if (cuenta.TipoCuenta==TipoCuenta.Primaria)
            respuesta = await _servicioCrm.EliminarCuentaFiscal(cuenta.CuentaFiscalId.ToString());
        else
            respuesta = await _servicioCrm.EliminarAsociacionFiscal(cuenta.Id);

        if (respuesta.Ok)
        {
            var actualizadas = await _servicioCrm.GetAsociacionesFiscales();
            if (actualizadas.Ok && actualizadas.Payload != null)
                _servicioSesion.AplicarCuentasFiscales(actualizadas.Payload);
            SetLoading(false);
            CargarCuentas();
        }
        else
        {
            SetLoading(false);
            var mensaje = respuesta.Error?.Mensaje ?? "Error al eliminar la cuenta fiscal.";
            await _servicioAlerta.MostrarAsync("Error", mensaje, verBotonCancelar: false, confirmarText: "OK");
        }
    }

    private async void RefreshCuentas_Refreshing(object? sender, EventArgs e)
    {
        if (AppState.Instance.ModoOffline)
        {
            RefreshCuentas.IsRefreshing = false;
            return;
        }

        try
        {
            var resultado = await _servicioCrm.GetAsociacionesFiscales();
            if (resultado.Ok && resultado.Payload != null)
            {
                // Reconcilia la lista fresca con la cuenta seleccionada:
                //  - lista vacía            → limpia cuenta actual (y dirección, vía setter)
                //  - actual ya no está      → selecciona la primera de la lista
                //  - actual sigue presente  → la refresca con la versión del servidor
                _servicioSesion.AplicarCuentasFiscales(resultado.Payload);
                CargarCuentas();
            }
        }
        catch (Exception ex)
        {
            _logs.Log($"[RFCsPage] Refresh: {ex.GetType().Name}: {ex.Message}");
        }
        finally
        {
            RefreshCuentas.IsRefreshing = false;
        }
    }

    private void SetLoading(bool isLoading)
    {
        LoadingOverlay.IsVisible = isLoading;
        BtnAgregar.IsEnabled = !isLoading;
    }

    private class CuentaItem
    {
        public string Nombre { get; init; } = "";
        public string Rfc { get; init; } = "";
        public string Regimen { get; init; } = "";
        public double SwipeItemWidth { get; init; }
        public bool PuedeEliminar { get; init; } = true;
        public Guid CuentaFiscalId { get; init; }
        public ICommand DeleteCommand { get; init; } = null!;
        public bool EsPrimaria { get; init; }
        public bool EsSecundaria => !EsPrimaria;
        public Func<Task> Abrir { get; init; } = null!;
        public bool TieneNombre => !string.IsNullOrWhiteSpace(Nombre);
    }
}
