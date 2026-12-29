using ContaBeeMovil.Helpers;
using ContaBeeMovil.Services.Device;

namespace ContaBeeMovil.Views;

public partial class ResumenLicenciaPopup : CommunityToolkit.Maui.Views.Popup
{
    public ResumenLicenciaPopup()
    {
        InitializeComponent();
        UIHelpers.AjustarAnchoPopup(ContenedorPopup);
        CargarDatos();
    }

    private void CargarDatos()
    {
        var cuenta = AppState.Instance.CuentaFiscalActual;
        var lic    = AppState.Instance.Licenciamiento;

        LblRfc.Text = cuenta?.Rfc ?? "—";

        SaldoCaptura.Cantidad = lic?.CreditosDisponibles      ?? 0;
        SaldoColab.Cantidad   = lic?.CreditosColabDisponibles ?? 0;
        SaldoAuto.Cantidad    = lic?.CreditosAutoDisponibles  ?? 0;
    }

    private async void OnCerrar(object sender, EventArgs e) => await CloseAsync(CancellationToken.None);
}
