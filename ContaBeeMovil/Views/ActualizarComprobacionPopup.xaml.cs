using CommunityToolkit.Maui.Views;
using Contabee.Api.Transcript;
using ContaBeeMovil.Helpers;
using ContaBeeMovil.Services;

namespace ContaBeeMovil.Views;

public partial class ActualizarComprobacionPopup : Popup
{
    public record ResultadoActualizar(decimal Monto, int PorcentajeComprobar, DateTime Cierre, string? Descripcion);

    private readonly Action<ResultadoActualizar?> _onResult;

    public ActualizarComprobacionPopup(Comprobacion comprobacion, string rfc, Action<ResultadoActualizar?> onResult)
    {
        InitializeComponent();
        _onResult = onResult;

        UIHelpers.AjustarAnchoPopup(ContenedorPopup);
        UIHelpers.LimitarAltoPopup(ContenedorPopup);

        LblCreacion.Text = comprobacion.Creacion.ToLocalTime().ToString("dd/MM/yyyy");
        PickerCierre.Date = comprobacion.Cierre?.LocalDateTime.Date;
        LblRfc.Text = string.IsNullOrWhiteSpace(rfc) ? "No disponible" : rfc;
        EntryMonto.Text = comprobacion.Monto.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture);
        LblComprobado.Text = comprobacion.MontoComprobado.ToString("C2");
        EntryPorcentaje.Text = comprobacion.PorcentajeCompropbar.ToString();
        EntryDescripcion.Text = comprobacion.Descripcion ?? string.Empty;
    }

    private async void OnCancelar(object sender, EventArgs e)
    {
        _onResult(null);
        await CloseAsync(CancellationToken.None);
    }

    private async void OnGuardar(object sender, EventArgs e)
    {
        if (!decimal.TryParse(EntryMonto.Text, out var monto) || monto < 0)
        {
            await AvisarValidacionAsync("Ingresa un monto válido.");
            return;
        }

        if (!int.TryParse(EntryPorcentaje.Text, out var porcentaje) || porcentaje < 0 || porcentaje > 100)
        {
            await AvisarValidacionAsync("Ingresa un porcentaje entre 0 y 100.");
            return;
        }

        // El servidor siempre guarda la fecha que recibe: sin elegirla, quedaría una que nadie puso.
        if (PickerCierre.Date is not { } cierre)
        {
            await AvisarValidacionAsync("Elige la fecha en que vence.");
            return;
        }

        _onResult(new ResultadoActualizar(monto, porcentaje, cierre, EntryDescripcion.Text?.Trim()));
        await CloseAsync(CancellationToken.None);
    }

    private static Task AvisarValidacionAsync(string mensaje)
        => App.Services.GetRequiredService<IServicioAlerta>()
            .MostrarAsync("Validación", mensaje, verBotonCancelar: false, confirmarText: "Aceptar");
}
