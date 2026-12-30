using System.Collections.ObjectModel;
using System.ComponentModel;
using CommunityToolkit.Maui;
using CommunityToolkit.Maui.Extensions;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Contabee.Api.abstractions;
using ContaBeeMovil.Services.Dev;
using ContaBeeMovil.Services.Device;
using ContaBeeMovil.Services.Notifications;
using ContaBeeMovil.Views;

namespace ContaBeeMovil.Pages.Reportes;

/// <summary>
/// Lista de reportes pedidos para la cuenta fiscal actual: descarga, pedir de nuevo y
/// actualización automática cada 60 s mientras haya reportes pendientes.
/// </summary>
public partial class ReportesViewModel(
    IServicioTranscript transcript,
    IServicioToast toast,
    IServicioLogs logs) : ObservableObject
{
    private static readonly TimeSpan IntervaloActualizacion = TimeSpan.FromSeconds(60);
    private const string MensajeNoDisponible = "Este reporte ya no está disponible. Pídelo de nuevo.";

    private static readonly PopupOptions OpcionesCargando = new()
    {
        PageOverlayColor = Color.FromArgb("#66000000"),
        CanBeDismissedByTappingOutsideOfPopup = false
    };

    private IDispatcherTimer? _timer;
    private bool _cargando;
    private bool _recargaPendiente;

    // Cuenta fiscal de las filas que se ven; las acciones sobre filas de otra cuenta se ignoran.
    private Guid? _cuentaMostrada;

    // Los popups del Toolkit son modales: al cerrarse vuelve a correr OnAppearing.
    // Sin esta bandera, cerrar el selector sin elegir lo volvería a abrir sin fin.
    private bool _selectorOfrecido;

    public ObservableCollection<FilaReporte> Filas { get; } = [];

    [ObservableProperty] private bool estaCargando;
    [ObservableProperty] private bool estaRefrescando;
    [ObservableProperty] private bool sinReportes;
    [ObservableProperty] private bool noCargo;

    /// <summary>Lo llama la página en OnAppearing.</summary>
    public void Activar()
    {
        AppState.Instance.PropertyChanged -= OnAppStateChanged;
        AppState.Instance.PropertyChanged += OnAppStateChanged;

        // Mientras un popup (modal) estaba abierto no escuchábamos AppState: la cuenta pudo cambiar.
        SincronizarCuenta();

        _timer ??= CrearTimer();
        _timer.Start();

        _ = CargarAsync();
    }

    /// <summary>Lo llama la página en OnDisappearing: nada sigue corriendo en segundo plano.</summary>
    public void Desactivar()
    {
        AppState.Instance.PropertyChanged -= OnAppStateChanged;
        _timer?.Stop();
    }

    private IDispatcherTimer CrearTimer()
    {
        var timer = Application.Current!.Dispatcher.CreateTimer();
        timer.Interval = IntervaloActualizacion;
        timer.Tick += async (_, _) =>
        {
            if (Filas.Any(f => f.EstaPendiente)) await RecargarAsync(silencioso: true);
        };
        return timer;
    }

    private void OnAppStateChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(AppState.CuentaFiscalActual)) return;

        MainThread.BeginInvokeOnMainThread(() =>
        {
            SincronizarCuenta();
            _ = CargarAsync();
        });
    }

    private void SincronizarCuenta()
    {
        if (AppState.Instance.CuentaFiscalActual?.CuentaFiscalId == _cuentaMostrada) return;

        Filas.Clear();
        SinReportes = NoCargo = false;
        _cuentaMostrada = null;
    }

    private bool EsDeLaCuentaMostrada(Guid cuentaFiscalId) => _cuentaMostrada == cuentaFiscalId;

    [RelayCommand]
    private async Task CargarAsync() => await RecargarAsync(silencioso: false);

    private async Task RecargarAsync(bool silencioso)
    {
        if (_cargando)
        {
            _recargaPendiente = true;
            return;
        }

        var cuenta = AppState.Instance.CuentaFiscalActual;
        if (cuenta is null)
        {
            EstaRefrescando = false;
            if (!_selectorOfrecido && AppState.Instance.CuentasFiscales is { Count: > 0 })
            {
                _selectorOfrecido = true;
                await Shell.Current.CurrentPage.ShowPopupAsync(new CuentaFiscalSelectorPopup());
            }
            return;
        }

        _cargando = true;
        if (!silencioso && Filas.Count == 0)
        {
            SinReportes = NoCargo = false;
            EstaCargando = true;
        }

        try
        {
            var r = await transcript.ListarReportesAsync(cuenta.CuentaFiscalId);

            // La cuenta cambió mientras respondía: esta respuesta ya no es de la pantalla.
            if (AppState.Instance.CuentaFiscalActual?.CuentaFiscalId != cuenta.CuentaFiscalId)
            {
                _recargaPendiente = true;
                return;
            }

            if (r.Ok)
            {
                var ahora = DateTime.Now;
                Filas.Clear();
                // Una fila por mes: "Pedir de nuevo" crea otra solicitud en el back y aquí solo
                // interesa la más reciente de cada periodo. Lo más nuevo arriba.
                var ultimas = (r.Payload ?? [])
                    .GroupBy(s => (s.Ano, s.Mes))
                    .Select(g => g.MaxBy(s => s.Fecha)!)
                    .OrderByDescending(s => s.Fecha);
                foreach (var s in ultimas) Filas.Add(new FilaReporte(s, ahora));
                _cuentaMostrada = cuenta.CuentaFiscalId;
                SinReportes = Filas.Count == 0;
            }
            else
            {
                logs.Warn($"[Reportes] Lista {r.HttpCode} {r.Error?.Codigo}: {r.Error?.Mensaje}");
                NoCargo = Filas.Count == 0;
                // El toast no se espera: el indicador de recarga seguiría girando mientras se ve.
                if (!silencioso && !NoCargo)
                    _ = toast.MostrarAsync(r.Error?.Mensaje ?? "No pudimos cargar tus reportes.", ToastIcono.Error);
            }
        }
        finally
        {
            _cargando = false;
            EstaCargando = false;
            EstaRefrescando = false;
        }

        if (_recargaPendiente)
        {
            _recargaPendiente = false;
            await RecargarAsync(silencioso);
        }
    }

    [RelayCommand]
    private async Task DescargarAsync(FilaReporte fila)
    {
        var cuenta = AppState.Instance.CuentaFiscalActual;
        if (cuenta is null || fila.EstaOcupada || !EsDeLaCuentaMostrada(cuenta.CuentaFiscalId)) return;

        fila.EstaOcupada = true;
        var overlay = new CargandoPopup();
        bool overlayVisible = false;
        try
        {
            _ = Shell.Current.CurrentPage.ShowPopupAsync(overlay, OpcionesCargando, CancellationToken.None);
            overlayVisible = true;

            var enlace = await transcript.EnlaceReporteAsync(cuenta.CuentaFiscalId, fila.Id);
            if (!enlace.Ok || string.IsNullOrEmpty(enlace.Payload?.Url))
            {
                logs.Warn($"[Reportes] Enlace {fila.Id} {enlace.HttpCode} {enlace.Error?.Codigo}: {enlace.Error?.Mensaje}");
                await CerrarAsync();
                await toast.MostrarAsync(enlace.Error?.Mensaje ?? MensajeNoDisponible, ToastIcono.Error);
                return;
            }

            var bytes = await transcript.DescargarReporteAsync(enlace.Payload.Url);
            if (bytes is null)
            {
                logs.Warn($"[Reportes] Descarga {fila.Id} sin contenido");
                await CerrarAsync();
                await toast.MostrarAsync(MensajeNoDisponible, ToastIcono.Error);
                return;
            }

            var ruta = Path.Combine(FileSystem.CacheDirectory, ReglasReporte.NombreArchivo(fila.Ano, fila.Mes));
            await File.WriteAllBytesAsync(ruta, bytes);

            await CerrarAsync();
            await Share.Default.RequestAsync(new ShareFileRequest
            {
                Title = $"Reporte {fila.Titulo}",
                File = new ShareFile(ruta)
            });
        }
        catch (Exception ex)
        {
            logs.Error($"[Reportes] Descargar {fila.Id}: {ex}");
            await CerrarAsync();
            await toast.MostrarAsync("No pudimos descargar el reporte. Intenta más tarde.", ToastIcono.Error);
        }
        finally
        {
            await CerrarAsync();
            fila.EstaOcupada = false;
        }

        async Task CerrarAsync()
        {
            if (!overlayVisible) return;
            overlayVisible = false;
            try { await overlay.CloseAsync(); } catch { /* cierre best-effort */ }
        }
    }

    [RelayCommand]
    private async Task PedirDeNuevoAsync(FilaReporte fila)
    {
        var cuenta = AppState.Instance.CuentaFiscalActual;
        if (cuenta is null || fila.EstaOcupada || !EsDeLaCuentaMostrada(cuenta.CuentaFiscalId)) return;

        fila.EstaOcupada = true;
        try
        {
            var r = await transcript.PedirReporteAsync(cuenta.CuentaFiscalId, fila.Ano, fila.Mes, fila.Correos);
            if (r.Ok)
            {
                // Primero la lista (la fila sube con su fecha nueva); el toast no se espera.
                await RecargarAsync(silencioso: true);
                _ = toast.MostrarAsync($"Tu reporte de {fila.Titulo} está en cola.");
            }
            else
            {
                logs.Warn($"[Reportes] Pedir de nuevo {fila.Id} {r.HttpCode} {r.Error?.Codigo}: {r.Error?.Mensaje}");
                await toast.MostrarAsync(r.Error?.Mensaje ?? "No pudimos pedir el reporte.", ToastIcono.Error);
            }
        }
        finally
        {
            fila.EstaOcupada = false;
        }
    }
}
