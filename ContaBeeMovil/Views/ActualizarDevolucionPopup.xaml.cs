using CommunityToolkit.Maui.Views;
using Contabee.Api.Transcript;
using ContaBeeMovil.Helpers;

namespace ContaBeeMovil.Views;

public partial class ActualizarDevolucionPopup : Popup
{
    public record ResultadoActualizar(string? Descripcion);

    private readonly Action<ResultadoActualizar?> _onResult;

    public ActualizarDevolucionPopup(Devolucion devolucion, string rfc, Action<ResultadoActualizar?> onResult)
    {
        InitializeComponent();
        _onResult = onResult;

        UIHelpers.AjustarAnchoPopup(ContenedorPopup);
        UIHelpers.LimitarAltoPopup(ContenedorPopup);

        LblEstado.Text = EstadoReembolso.Texto(devolucion.Estado);
        LblCreacion.Text = devolucion.Creacion.ToLocalTime().ToString("dd/MM/yyyy");
        LblRfc.Text = string.IsNullOrWhiteSpace(rfc) ? "No disponible" : rfc;
        EntryDescripcion.Text = devolucion.Descripcion ?? string.Empty;
    }

    private async void OnCancelar(object sender, EventArgs e)
    {
        _onResult(null);
        await CloseAsync(CancellationToken.None);
    }

    private async void OnGuardar(object sender, EventArgs e)
    {
        _onResult(new ResultadoActualizar(EntryDescripcion.Text?.Trim()));
        await CloseAsync(CancellationToken.None);
    }
}
