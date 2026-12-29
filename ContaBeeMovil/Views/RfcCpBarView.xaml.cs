using CommunityToolkit.Maui.Extensions;
using CommunityToolkit.Maui.Views;
using Contabee.Api.Crm;
using ContaBeeMovil.Helpers;
using ContaBeeMovil.Services.Device;

namespace ContaBeeMovil.Views;

public partial class RfcCpBarView : ContentView
{
    public RfcCpBarView()
    {
        InitializeComponent();
        ActualizarDatos();

        AppState.Instance.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName is nameof(AppState.CuentaFiscalActual)
                               or nameof(AppState.MostrarNombreFiscal)
                               or nameof(AppState.DireccionFiscalActual))
                MainThread.BeginInvokeOnMainThread(ActualizarDatos);
            else if (e.PropertyName == nameof(AppState.EstaActualizandoCF))
                MainThread.BeginInvokeOnMainThread(ActualizarSpinner);
        };
    }

    /// <summary>Para alinear la barra con una página de otro margen. El aviso sin cuenta fiscal va de lado a lado.</summary>
    public Thickness MargenBarra
    {
        set => Barra.Margin = value;
    }

    private void ActualizarSpinner()
    {
        bool actualizando     = AppState.Instance.EstaActualizandoCF;
        SpinnerRfc.IsRunning  = actualizando;
        SpinnerRfc.IsVisible  = actualizando;
        LabelRfc.IsVisible    = !actualizando;
    }

    private void ActualizarDatos()
    {
        // Sin cuenta fiscal activa → ocultamos el selector RFC/CP; el BannerCuentaFiscalView
        // embebido gestiona su propia visibilidad y muestra el aviso correspondiente.
        bool sinCuenta = AppState.Instance.CuentaFiscalActual is null;
        Barra.IsVisible = !sinCuenta;
        if (sinCuenta) return;

        var cuenta = AppState.Instance.CuentaFiscalActual;

        var dir = AppState.Instance.DireccionFiscalActual
                  ?? cuenta?.DireccionesFiscales?.FirstOrDefault();

        LabelRfc.Text = GetTextoRfc(cuenta);
        LabelCp.Text = string.IsNullOrWhiteSpace(dir?.CodigoPostal) ? "?" : dir.CodigoPostal;
    }

    private static string GetTextoRfc(AsociacionCuentaFiscalCompleta? cuenta)
    {
        if (cuenta == null) return "?";

        if (AppState.Instance.MostrarNombreFiscal)
        {
            var nombre = cuenta.CuentaFiscal?.Nombre;
            return string.IsNullOrWhiteSpace(nombre) ? "?" : UIHelpers.ToPascalCase(nombre);
        }
        return string.IsNullOrWhiteSpace(cuenta.Rfc) ? "?" : cuenta.Rfc;
    }

    private async void OnRfcButtonTapped(object? sender, TappedEventArgs e)
    {
        var page = Shell.Current as Page ?? Application.Current!.Windows[0].Page!;
        await page.ShowPopupAsync(new CuentaFiscalSelectorPopup());
    }

    private async void OnCpButtonTapped(object? sender, TappedEventArgs e)
    {
        var page = Shell.Current as Page ?? Application.Current!.Windows[0].Page!;
        await page.ShowPopupAsync(new DireccionFiscalSelectorPopup());
    }
}
