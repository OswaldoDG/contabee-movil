using Contabee.Api.abstractions;
using Contabee.Api.Crm;
using ContaBeeMovil.Helpers;
using ContaBeeMovil.Services.Dev;
using ContaBeeMovil.Services.Device;
using ContaBeeMovil.Services.Notifications;

namespace ContaBeeMovil.Pages.Perfil;

[QueryProperty(nameof(CuentaFiscalIdStr), "cfid")]
[QueryProperty(nameof(RfcParam), "rfc")]
public partial class ResumenLicenciaRFCPage : ContentPage
{
    private readonly IServicioCrm _servicioCrm;
    private readonly IServicioLogs _logs;
    private readonly IServicioToast _toast;

    private Guid _cfid;
    private string _rfc = "—";
    private bool _cargado;

    public string CuentaFiscalIdStr
    {
        set => _cfid = Guid.TryParse(value, out var g) ? g : Guid.Empty;
    }

    public string RfcParam
    {
        set => _rfc = Uri.UnescapeDataString(value ?? "—");
    }

    public ResumenLicenciaRFCPage(IServicioCrm servicioCrm, IServicioLogs logs, IServicioToast toast)
    {
        InitializeComponent();
        _servicioCrm = servicioCrm;
        _logs = logs;
        _toast = toast;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (_cargado) return;
        _cargado = true;

        LblRfc.Text = _rfc;
        await CargarLicenciamientoAsync();
    }

    private async Task CargarLicenciamientoAsync()
    {
        // Lo último conocido se pinta al instante y se actualiza en silencio.
        var clave = CacheConsultas.Clave(CacheConsultas.Licencia, _cfid, "resumen");
        var guardada = AppState.Instance.Licenciamiento is { } actual && actual.CuentaFiscalId == _cfid
            ? actual
            : CacheConsultas.Leer<DtoLicenciamiento2>(clave)?.Datos;

        if (guardada != null)
            Pintar(guardada);
        SetLoading(guardada is null);

        var res = await _servicioCrm.GetLicenciamiento(_cfid);

        if (res.Ok && res.Payload != null)
        {
            var lic = res.Payload;
            _logs.Log($"[ResumenLicenciaRFC] OK → cfid={_cfid} Captura={lic.CreditosDisponibles} Colab={lic.CreditosColabDisponibles} Auto={lic.CreditosAutoDisponibles}");
            Pintar(lic);
            CacheConsultas.Guardar(clave, lic);
        }
        else
        {
            _logs.Warn($"[ResumenLicenciaRFC] ERROR → cfid={_cfid} HttpCode={res.HttpCode} Mensaje={res.Error?.Mensaje}");
            // 404: el RFC no tiene licencia, así que son 0 créditos. Cualquier otro error no
            // dice nada del saldo: se queda lo guardado, o "—" si no había.
            if (res.HttpCode == System.Net.HttpStatusCode.NotFound)
                Pintar(new DtoLicenciamiento2());
            else if (guardada is null)
                _ = _toast.MostrarAsync("No se pudieron consultar tus créditos", ToastIcono.Error);
        }

        SetLoading(false);
    }

    private void Pintar(DtoLicenciamiento2 lic)
    {
        LblCreditosCaptura.Text = lic.CreditosDisponibles.ToString();
        LblCreditosColab.Text   = lic.CreditosColabDisponibles.ToString();
        LblCreditosAuto.Text    = lic.CreditosAutoDisponibles.ToString();
    }

    private void SetLoading(bool cargando)
    {
        LoadingOverlay.IsVisible = cargando;
    }
}
