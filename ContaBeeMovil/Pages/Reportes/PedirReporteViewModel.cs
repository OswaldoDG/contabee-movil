using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Contabee.Api.abstractions;
using ContaBeeMovil.Helpers;
using ContaBeeMovil.Services.Dev;
using ContaBeeMovil.Services.Device;
using ContaBeeMovil.Services.Notifications;

namespace ContaBeeMovil.Pages.Reportes;

/// <summary>
/// Formulario para pedir el reporte mensual de capturas. Query opcional: ano, mes, origen=facturacion.
/// </summary>
public partial class PedirReporteViewModel(
    IServicioTranscript transcript,
    IServicioSesion sesion,
    IServicioToast toast,
    IServicioLogs logs) : ObservableObject, IQueryAttributable
{
    private const string OrigenFacturacion = "facturacion";
    private const string CodigoDuplicado = "PROCESOAUTO_DUPLICADO";

    private bool _inicializado;
    private string? _origen;

    public ObservableCollection<OpcionAno> Anos { get; } = [];
    public ObservableCollection<OpcionMes> Meses { get; } =
        new(Enumerable.Range(1, 12).Select(m => new OpcionMes(m)));
    public ObservableCollection<string> Correos { get; } = [];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TextoBoton))]
    private int anoSeleccionado;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TextoBoton))]
    private int mesSeleccionado;

    [ObservableProperty] private string nuevoCorreo = string.Empty;
    [ObservableProperty] private string? mensajeError;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(PedirCommand))]
    private bool estaEnviando;

    public string TextoBoton => MesSeleccionado is >= 1 and <= 12
        ? $"Pedir reporte de {ReglasReporte.NombreMes(MesSeleccionado)[..3]} {AnoSeleccionado}"
        : "Pedir reporte";

    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        var hoy = ReglasReporte.HoyMexico(DateTime.UtcNow);
        int ano = hoy.Year, mes = hoy.Month;

        if (query.TryGetValue("ano", out var a) && int.TryParse(a?.ToString(), out var qa)
            && query.TryGetValue("mes", out var m) && int.TryParse(m?.ToString(), out var qm)
            && ReglasReporte.EsPeriodoValido(qa, qm, DateTime.UtcNow))
        {
            ano = qa;
            mes = qm;
        }

        _origen = query.TryGetValue("origen", out var o) ? o?.ToString() : null;

        Anos.Clear();
        for (int i = ReglasReporte.AnoInicial; i <= hoy.Year; i++) Anos.Add(new OpcionAno(i));

        MesSeleccionado = mes;
        ElegirAno(ano);
    }

    /// <summary>Una sola vez: pone el correo del usuario si lo tenemos.</summary>
    public async Task InicializarAsync()
    {
        if (_inicializado) return;
        _inicializado = true;

        if (Anos.Count == 0) ApplyQueryAttributes(new Dictionary<string, object>());

        try
        {
            var correo = await sesion.LeeEmailAsync();
            if (!string.IsNullOrWhiteSpace(correo) && Correos.Count == 0) Correos.Add(correo.Trim());
        }
        catch (Exception ex)
        {
            // Sin el correo guardado el formulario sigue sirviendo: el usuario lo escribe.
            logs.Warn($"[PedirReporte] No se pudo leer el correo guardado: {ex.Message}");
        }
    }

    [RelayCommand]
    private void ElegirAno(int ano)
    {
        AnoSeleccionado = ano;
        foreach (var a in Anos) a.Seleccionado = a.Ano == ano;

        // En el año actual solo hasta el mes en curso (hora de México).
        var hoy = ReglasReporte.HoyMexico(DateTime.UtcNow);
        int ultimoMes = ano == hoy.Year ? hoy.Month : 12;
        foreach (var m in Meses) m.Habilitado = m.Mes <= ultimoMes;

        ElegirMes(Math.Clamp(MesSeleccionado, 1, ultimoMes));
    }

    [RelayCommand]
    private void ElegirMes(int mes)
    {
        if (Meses[mes - 1].Habilitado is false) return;
        MesSeleccionado = mes;
        foreach (var m in Meses) m.Seleccionado = m.Mes == mes;
        MensajeError = null;
    }

    [RelayCommand]
    private void AgregarCorreo()
    {
        var correo = NuevoCorreo.Trim();
        if (correo.Length == 0) return;

        if (!CorreosInvitacion.EsValido(correo))
        {
            MensajeError = $"El correo '{correo}' no es válido.";
            return;
        }
        if (Correos.Any(c => string.Equals(c, correo, StringComparison.OrdinalIgnoreCase)))
        {
            MensajeError = $"El correo '{correo}' está repetido.";
            return;
        }

        Correos.Add(correo);
        NuevoCorreo = string.Empty;
        MensajeError = null;
    }

    [RelayCommand]
    private void QuitarCorreo(string correo) => Correos.Remove(correo);

    private bool PuedePedir() => !EstaEnviando;

    [RelayCommand(CanExecute = nameof(PuedePedir))]
    private async Task PedirAsync()
    {
        MensajeError = null;

        // Un correo escrito sin tocar "+" también cuenta: si no, el reporte saldría sin él.
        AgregarCorreo();
        if (MensajeError is not null) return;

        var cuenta = AppState.Instance.CuentaFiscalActual;
        if (cuenta is null)
        {
            await toast.MostrarAsync("Elige una cuenta fiscal.", ToastIcono.Warning);
            return;
        }

        var error = ReglasReporte.ValidarCorreos(Correos);
        if (error is not null)
        {
            MensajeError = error;
            return;
        }

        int ano = AnoSeleccionado, mes = MesSeleccionado;
        if (!ReglasReporte.EsPeriodoValido(ano, mes, DateTime.UtcNow))
        {
            MensajeError = "Elige un mes entre enero de 2025 y el mes actual.";
            return;
        }

        EstaEnviando = true;
        try
        {
            var r = await transcript.PedirReporteAsync(cuenta.CuentaFiscalId, ano, mes, Correos.Select(c => c.Trim()).ToList());
            if (r.Ok)
            {
                await toast.MostrarAsync($"Tu reporte de {ReglasReporte.NombreMes(mes)} {ano} está en cola.");
                await Shell.Current.GoToAsync(_origen == OrigenFacturacion ? $"../{nameof(ReportesPage)}" : "..");
                return;
            }

            logs.Warn($"[PedirReporte] {r.HttpCode} {r.Error?.Codigo}: {r.Error?.Mensaje}");
            if (r.Error?.Codigo == CodigoDuplicado)
                MensajeError = r.Error.Mensaje;
            else
                await toast.MostrarAsync(r.Error?.Mensaje ?? "No pudimos pedir el reporte.", ToastIcono.Error);
        }
        finally
        {
            EstaEnviando = false;
        }
    }
}
